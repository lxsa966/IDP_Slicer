using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Rendering;

// Keinen weiteren STLImporter anlegen: vorhandene Datei vollständig ersetzen.
public class STLImporter : MonoBehaviour
{
    [Header("Startmodell (Name inklusive Dateiendung)")]
    public string fileName = "cubic V2.STL";

    [Header("Verknuepfungen")]
    public PrintBedManager bedManager;
    public SlicingManager slicingManager;
    public GameObject testModel;

    [Header("Darstellung")]
    public Color modelColor = new Color(0.23f, 0.64f, 0.96f);

    private GameObject importedModel;
    // Speichert das Material, das diesem Importer gehoert.
    // Nicht das aktuell angezeigte Material des Renderers zerstoeren:
    // im 3D-Aufbau ist das eventuell das SliceClip-Material!
    private Material importedMaterial;
    private bool loading;
    private (string Name, bool IsCustom, Action<bool> Completed)? pendingModel;

    public static string CustomStlFolder
    {
        get
        {
            string root = Application.persistentDataPath;
#if UNITY_EDITOR || UNITY_STANDALONE
            string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (!string.IsNullOrEmpty(documents))
                root = documents;
#endif
            return Path.Combine(root, "Eigene STL für LayerLab_VR");
        }
    }
    private const float MmToMeters = 0.001f;

    private void Start()
    {
        LoadModel(fileName);
    }

    public void LoadModel(string selectedFile)
    {
        if (string.IsNullOrWhiteSpace(selectedFile))
            return;

        // Nur reine Dateinamen aus der eigenen Modellbibliothek erlauben.
        if (Path.GetFileName(selectedFile) != selectedFile)
        {
            Debug.LogError("Ungueltiger Dateiname: " + selectedFile);
            return;
        }
        QueueModel(selectedFile, false, null);
    }

    public void LoadCustomStl(string selectedFile, Action<bool> completed)
    {
        if (string.IsNullOrWhiteSpace(selectedFile) ||
            Path.GetFileName(selectedFile) != selectedFile ||
            !string.Equals(Path.GetExtension(selectedFile), ".stl", StringComparison.OrdinalIgnoreCase))
        {
            completed?.Invoke(false);
            return;
        }

        QueueModel(selectedFile, true, completed);
    }

    private void QueueModel(string selectedFile, bool isCustom, Action<bool> completed)
    {
        var replaced = pendingModel;
        pendingModel = (selectedFile, isCustom, completed);
        replaced?.Completed?.Invoke(false);
        if (!loading)
            StartCoroutine(LoadPendingModels());
    }

    private IEnumerator LoadPendingModels()
    {
        loading = true;
        while (pendingModel != null)
        {
            var model = pendingModel.Value;
            pendingModel = null;
            yield return LoadModelRoutine(model.Name, model.IsCustom, model.Completed);
        }
        loading = false;
    }

    private IEnumerator LoadModelRoutine(string selectedFile, bool isCustom, Action<bool> completed)
    {
        string path = isCustom
            ? new Uri(Path.Combine(CustomStlFolder, selectedFile)).AbsoluteUri
            : GetBundledModelUri(selectedFile);
        Debug.Log("Modelldatei: " + path);

        using (UnityWebRequest request = UnityWebRequest.Get(path))
        {
            yield return request.SendWebRequest();
            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("Laden fehlgeschlagen: " + selectedFile + " | " + request.error);
                completed?.Invoke(false);
                yield break;
            }

            Mesh mesh = null;
            bool succeeded = false;
            try
            {
                byte[] bytes = request.downloadHandler.data;
                string extension = Path.GetExtension(selectedFile).ToLowerInvariant();
                if (extension == ".stl") mesh = ParseSTL(bytes);
                else if (extension == ".obj") mesh = ParseOBJ(bytes);
                else throw new Exception("Nur STL und OBJ werden unterstuetzt.");

                ReplaceModel(mesh, selectedFile);
                if (!isCustom)
                    fileName = selectedFile;
                Debug.Log("Geladen: " + selectedFile + " | Dreiecke: " + mesh.GetIndexCount(0) / 3);
                succeeded = true;
            }
            catch (Exception ex)
            {
                if (mesh != null) Destroy(mesh);
                Debug.LogError("Importfehler: " + selectedFile + " | " + ex.Message);
            }
            completed?.Invoke(succeeded);
        }
    }

    private static string GetBundledModelUri(string selectedFile)
    {
#if UNITY_EDITOR || UNITY_STANDALONE
        return new Uri(Path.GetFullPath(Path.Combine(Application.streamingAssetsPath, selectedFile))).AbsoluteUri;
#else
        return Application.streamingAssetsPath.TrimEnd('/') + "/" + Uri.EscapeDataString(selectedFile);
#endif
    }

    private void ReplaceModel(Mesh mesh, string selectedFile)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
            throw new Exception("URP Unlit Shader nicht gefunden.");

        GameObject newObject = new GameObject("Import: " + selectedFile);
        newObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        if (bedManager != null)
            newObject.transform.localScale = Vector3.one * bedManager.GetModelFitScale(mesh.bounds.size);

        Material newMaterial = new Material(shader);
        newMaterial.color = modelColor;
        newObject.AddComponent<MeshRenderer>().sharedMaterial = newMaterial;

        GameObject oldObject = importedModel;
        Material oldMaterial = importedMaterial;
        importedModel = newObject;
        importedMaterial = newMaterial;

        if (testModel != null) testModel.SetActive(false);

        if (bedManager != null)
        {
            bedManager.currentModel = newObject;
            bedManager.CenterModel();

            // Erst jetzt ist das Modell korrekt positioniert.
            // Der SlicingManager soll seine alten Renderer-Zustaende
            // zuruecksetzen und den 3D-Aufbau neu initialisieren.
            if (slicingManager != null && slicingManager.isActiveAndEnabled)
                slicingManager.ReloadCurrentModel();
            else
                Debug.LogWarning("STLImporter: Kein aktiver SlicingManager zugewiesen. " +
                                 "Bitte im Inspector das aktive Objekt verknuepfen.");
        }
        else Debug.LogWarning("PrintBedManager nicht zugewiesen.");

        if (oldObject != null)
        {
            MeshFilter oldFilter = oldObject.GetComponent<MeshFilter>();
            if (oldFilter != null && oldFilter.sharedMesh != null)
                Destroy(oldFilter.sharedMesh);

            // WICHTIG: Nicht oldRenderer.sharedMaterial zerstoeren!
            // Das kann im 3D-Aufbau das gemeinsame SliceClip-Material sein.
            if (oldMaterial != null)
                Destroy(oldMaterial);

            Destroy(oldObject);
        }

        Debug.Log("STLImporter: Modellwechsel abgeschlossen: " + selectedFile);
    }

    private Mesh ParseSTL(byte[] data)
    {
        // Binary STL headers may also start with "solid". Check the file length first.
        if (data.Length >= 84 && 84L + 50L * BitConverter.ToUInt32(data, 80) == data.Length)
            return ParseBinarySTL(data);

        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        using (var reader = new StreamReader(new MemoryStream(data)))
        {
            string header = reader.ReadLine()?.TrimStart();
            if (header == null || !header.StartsWith("solid", StringComparison.OrdinalIgnoreCase))
                throw new FormatException("Keine gültige STL-Datei.");

            string line;
            int facetVertices = 0;
            bool inFacet = false;
            while ((line = reader.ReadLine()) != null)
            {
                string[] tokens = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                if (tokens.Length == 0)
                    continue;

                switch (tokens[0].ToLowerInvariant())
                {
                    case "facet":
                        if (inFacet || triangles.Count >= 3000000)
                            throw new FormatException("Ungültige STL-Facette oder mehr als 1 Mio. Dreiecke.");
                        inFacet = true;
                        facetVertices = 0;
                        break;
                    case "vertex":
                        if (!inFacet || facetVertices >= 3 || tokens.Length != 4)
                            throw new FormatException("Ungültiger STL-Vertex.");
                        triangles.Add(vertices.Count);
                        vertices.Add(ConvertToUnity(
                            float.Parse(tokens[1], CultureInfo.InvariantCulture),
                            float.Parse(tokens[2], CultureInfo.InvariantCulture),
                            float.Parse(tokens[3], CultureInfo.InvariantCulture)));
                        facetVertices++;
                        break;
                    case "endfacet":
                        if (!inFacet || facetVertices != 3)
                            throw new FormatException("Eine STL-Facette benötigt drei Vertices.");
                        inFacet = false;
                        break;
                }
            }

            if (inFacet || triangles.Count == 0)
                throw new FormatException("STL enthält keine vollständigen Dreiecke.");
        }

        return BuildMesh(vertices.ToArray(), triangles.ToArray());
    }

    private Mesh ParseBinarySTL(byte[] data)
    {
        if (data == null || data.Length < 84) throw new Exception("STL zu klein.");
        using (MemoryStream stream = new MemoryStream(data))
        using (BinaryReader reader = new BinaryReader(stream))
        {
            reader.ReadBytes(80);
            uint count = reader.ReadUInt32();
            if (84L + 50L * count != data.Length)
                throw new Exception("Keine binaere STL-Datei oder unvollstaendig.");
            if (count == 0) throw new FormatException("STL enthält keine Dreiecke.");
            if (count > 1000000) throw new Exception("Mehr als 1 Mio. Dreiecke.");
            Vector3[] vertices = new Vector3[(int)count * 3];
            int[] triangles = new int[(int)count * 3];
            for (int i = 0; i < count; i++)
            {
                reader.ReadBytes(12); // Normale
                for (int k = 0; k < 3; k++)
                {
                    float x = reader.ReadSingle();
                    float y = reader.ReadSingle();
                    float z = reader.ReadSingle();
                    int n = i * 3 + k;
                    vertices[n] = ConvertToUnity(x, y, z);
                    triangles[n] = n;
                }
                reader.ReadUInt16();
            }
            return BuildMesh(vertices, triangles);
        }
    }

    private Mesh ParseOBJ(byte[] bytes)
    {
        // Dieser Parser unterstuetzt v/f, v/vt, v//vn, v/vt/vn,
        // positive/negative Indizes und Polygone (Fan-Triangulierung).
        List<Vector3> vertices = new List<Vector3>();
        List<int> triangles = new List<int>();
        CultureInfo culture = CultureInfo.InvariantCulture;
        using (StringReader reader = new StringReader(Encoding.UTF8.GetString(bytes)))
        {
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                line = line.Trim();
                if (line.StartsWith("v ", StringComparison.Ordinal))
                {
                    string[] tokens = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                    if (tokens.Length < 4) throw new Exception("OBJ-Vertex ungueltig.");
                    vertices.Add(ConvertToUnity(
                        float.Parse(tokens[1], culture),
                        float.Parse(tokens[2], culture),
                        float.Parse(tokens[3], culture)));
                }
                else if (line.StartsWith("f ", StringComparison.Ordinal))
                {
                    string[] tokens = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                    if (tokens.Length < 4) continue;
                    int first = ParseVertexIndex(tokens[1], vertices.Count);
                    int previous = ParseVertexIndex(tokens[2], vertices.Count);
                    for (int i = 3; i < tokens.Length; i++)
                    {
                        int next = ParseVertexIndex(tokens[i], vertices.Count);
                        triangles.Add(first);
                        triangles.Add(previous);
                        triangles.Add(next);
                        previous = next;
                    }
                }
            }
        }
        if (vertices.Count == 0 || triangles.Count == 0)
            throw new Exception("OBJ enthaelt keine verwertbaren Vertices/Faces.");
        if (triangles.Count / 3 > 1000000)
            throw new Exception("Mehr als 1 Mio. Dreiecke.");
        return BuildMesh(vertices.ToArray(), triangles.ToArray());
    }

    private static int ParseVertexIndex(string token, int vertexCount)
    {
        string[] parts = token.Split('/');
        int index = int.Parse(parts[0], CultureInfo.InvariantCulture);
        int result = index > 0 ? index - 1 : vertexCount + index;
        if (index == 0 || result < 0 || result >= vertexCount)
            throw new Exception("Ungueltiger OBJ-Face-Index: " + token);
        return result;
    }

    private static Vector3 ConvertToUnity(float x, float y, float z)
    {
        if (float.IsNaN(x) || float.IsInfinity(x) ||
            float.IsNaN(y) || float.IsInfinity(y) ||
            float.IsNaN(z) || float.IsInfinity(z))
            throw new FormatException("Koordinaten müssen endlich sein.");

        // Modelle werden als Millimeter und Z-up interpretiert.
        return new Vector3(x, z, -y) * MmToMeters;
    }

    private static Mesh BuildMesh(Vector3[] vertices, int[] triangles)
    {
        Mesh mesh = new Mesh();
        mesh.indexFormat = IndexFormat.UInt32;
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
