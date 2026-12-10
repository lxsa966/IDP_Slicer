using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[DefaultExecutionOrder(100)]
public class PrintSupports : MonoBehaviour
{
    private const float Mm = 0.001f;
    private const float BedTolerance = 0.15f * Mm;

    [SerializeField] private PrintBedManager bedManager;
    [SerializeField] private SlicingManager slicingManager;
    [SerializeField] private Shader surfaceShader;

    private bool expanded;
    private bool showSupports;
    private float angle = 45f;
    private float spacing = 8f;
    private float thickness = 3f;
    private float gap = 0.25f;

    private struct Column
    {
        public Vector2 Position;
        public float Height;
    }

    private struct SurfaceHit
    {
        public float Height;
        public float DownwardNormal;
    }

    private readonly List<Column> columns = new List<Column>();
    private readonly List<Vector3> meshVertices = new List<Vector3>();
    private readonly List<int> meshIndices = new List<int>();
    private static readonly int[] BoxTriangles =
    {
        0, 2, 1, 0, 3, 2, 4, 5, 6, 4, 6, 7,
        0, 1, 5, 0, 5, 4, 1, 2, 6, 1, 6, 5,
        2, 3, 7, 2, 7, 6, 3, 0, 4, 3, 4, 7
    };

    private GameObject preview;
    private Mesh mesh;
    private Material material;
    private GUIStyle panelStyle;
    private GUIStyle titleStyle;
    private GameObject previousModel;
    private Matrix4x4 previousPose;
    private Vector2 previousBedSize;
    private float previousPlane;
    private int previousMode = -1;
    private bool dirty = true;

    public bool ShowSupports { get => showSupports; set => showSupports = value; }
    public int ColumnCount => columns.Count;
    public float Angle { get => angle; set { angle = Mathf.Round(value); dirty = true; } }
    public float Spacing
    {
        get => spacing;
        set
        {
            spacing = Mathf.Round(value);
            thickness = Mathf.Min(thickness, MaxThickness);
            dirty = true;
        }
    }
    public float MaxThickness => Mathf.Min(8f, spacing * 0.8f);
    public float Thickness { get => thickness; set { thickness = Mathf.Clamp(Mathf.Round(value * 10f) / 10f, 1f, MaxThickness); dirty = true; } }
    public float Gap { get => gap; set { gap = Mathf.Round(value * 20f) / 20f; dirty = true; } }

    private void LateUpdate()
    {
        GameObject model = bedManager.currentModel;
        Transform bed = bedManager.printBed;
        if (!showSupports || model == null || bed == null)
        {
            if (preview != null)
                preview.SetActive(false);
            return;
        }

        if (preview == null)
            CreatePreview();

        // Store geometry in unscaled bed coordinates so moving the bed need not regenerate it.
        preview.transform.SetPositionAndRotation(bed.position, bed.rotation);
        Matrix4x4 pose = preview.transform.worldToLocalMatrix * model.transform.localToWorldMatrix;
        Vector2 size = new Vector2(bedManager.bedWidth, bedManager.bedDepth) * Mm;
        bool rebuild = dirty || model != previousModel || !SamePose(previousPose, pose) || size != previousBedSize;
        if (rebuild)
        {
            GenerateColumns(model, size);
            previousModel = model;
            previousPose = pose;
            previousBedSize = size;
            dirty = false;
        }

        int mode = slicingManager.viewMode;
        float plane = mode == 0 ? 0f : slicingManager.GetPlaneY() - bed.position.y;
        if (rebuild || mode != previousMode || !Mathf.Approximately(plane, previousPlane))
        {
            UpdateMesh(mode, plane);
            previousMode = mode;
            previousPlane = plane;
        }
        preview.SetActive(mesh.vertexCount > 0);
    }

    private void CreatePreview()
    {
        preview = new GameObject("Vorschau der Stützstrukturen", typeof(MeshFilter), typeof(MeshRenderer));
        preview.transform.SetParent(transform, false);
        mesh = new Mesh { name = "Stützstrukturen", indexFormat = IndexFormat.UInt32 };
        mesh.MarkDynamic();
        preview.GetComponent<MeshFilter>().sharedMesh = mesh;
        material = new Material(surfaceShader);
        material.SetColor("_BaseColor", new Color32(194, 127, 232, 255));
        var renderer = preview.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
    }

    private void GenerateColumns(GameObject model, Vector2 bedSize)
    {
        columns.Clear();
        float pitch = spacing * Mm;
        float radius = thickness * Mm * 0.5f;
        int countX = Mathf.FloorToInt((bedSize.x - 2f * radius) / pitch) + 1;
        int countZ = Mathf.FloorToInt((bedSize.y - 2f * radius) / pitch) + 1;
        if (countX <= 0 || countZ <= 0)
            return;

        Vector2 origin = new Vector2(1 - countX, 1 - countZ) * (pitch * 0.5f);
        var hits = new SurfaceHit[countX * countZ * 5];
        for (int i = 0; i < hits.Length; i++)
            hits[i].Height = float.PositiveInfinity;

        // Sample each column at its center and corners. The lowest hit blocks any surface above it.
        Vector2[] samples =
        {
            Vector2.zero, new Vector2(-radius, -radius), new Vector2(-radius, radius),
            new Vector2(radius, -radius), new Vector2(radius, radius)
        };
        Matrix4x4 worldToBed = preview.transform.worldToLocalMatrix;
        foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>())
        {
            Mesh source = filter.sharedMesh;
            if (source == null || !source.isReadable)
                continue;

            Matrix4x4 localToBed = worldToBed * filter.transform.localToWorldMatrix;
            Vector3[] vertices = source.vertices;
            for (int i = 0; i < vertices.Length; i++)
                vertices[i] = localToBed.MultiplyPoint3x4(vertices[i]);

            float winding = localToBed.determinant < 0f ? -1f : 1f;
            for (int submesh = 0; submesh < source.subMeshCount; submesh++)
            {
                if (source.GetTopology(submesh) != MeshTopology.Triangles)
                    continue;
                int[] triangles = source.GetTriangles(submesh);
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    Vector3 a = vertices[triangles[i]];
                    Vector3 b = vertices[triangles[i + 1]];
                    Vector3 c = vertices[triangles[i + 2]];
                    RecordSurface(a, b - a, c - a, winding, origin, pitch, radius, countX, countZ, samples, hits);
                }
            }
        }

        float limit = Mathf.Cos(angle * Mathf.Deg2Rad);
        for (int z = 0; z < countZ; z++)
            for (int x = 0; x < countX; x++)
            {
                int first = (z * countX + x) * samples.Length;
                SurfaceHit center = hits[first];
                if (center.DownwardNormal < limit)
                    continue;

                float height = center.Height;
                for (int i = 1; i < samples.Length; i++)
                    height = Mathf.Min(height, hits[first + i].Height);

                height -= gap * Mm;
                if (height > BedTolerance)
                    columns.Add(new Column { Position = origin + new Vector2(x, z) * pitch, Height = height });
            }
    }

    private static void RecordSurface(Vector3 a, Vector3 ab, Vector3 ac, float winding, Vector2 origin,
        float pitch, float radius, int countX, int countZ, Vector2[] samples, SurfaceHit[] hits)
    {
        Vector3 b = a + ab;
        Vector3 c = a + ac;
        if (Mathf.Max(a.y, Mathf.Max(b.y, c.y)) < -BedTolerance)
            return;

        Vector3 normal = Vector3.Cross(ab, ac);
        float determinant = -normal.y;
        if (Mathf.Abs(determinant) < 1e-12f)
            return;

        int minX = Mathf.Max(0, Mathf.CeilToInt((Mathf.Min(a.x, Mathf.Min(b.x, c.x)) - radius - origin.x) / pitch));
        int maxX = Mathf.Min(countX - 1, Mathf.FloorToInt((Mathf.Max(a.x, Mathf.Max(b.x, c.x)) + radius - origin.x) / pitch));
        int minZ = Mathf.Max(0, Mathf.CeilToInt((Mathf.Min(a.z, Mathf.Min(b.z, c.z)) - radius - origin.y) / pitch));
        int maxZ = Mathf.Min(countZ - 1, Mathf.FloorToInt((Mathf.Max(a.z, Mathf.Max(b.z, c.z)) + radius - origin.y) / pitch));
        if (minX > maxX || minZ > maxZ)
            return;

        float downward = determinant * winding / normal.magnitude;
        for (int z = minZ; z <= maxZ; z++)
            for (int x = minX; x <= maxX; x++)
            {
                Vector2 center = origin + new Vector2(x, z) * pitch;
                int first = (z * countX + x) * samples.Length;
                for (int i = 0; i < samples.Length; i++)
                {
                    Vector2 point = center + samples[i];
                    float dx = point.x - a.x;
                    float dz = point.y - a.z;
                    float u = (dx * ac.z - dz * ac.x) / determinant;
                    float v = (ab.x * dz - ab.z * dx) / determinant;
                    if (u < -0.00001f || v < -0.00001f || u + v > 1.00001f)
                        continue;

                    float y = a.y + u * ab.y + v * ac.y;
                    int index = first + i;
                    if (y >= -BedTolerance &&
                        (y < hits[index].Height || (y == hits[index].Height && downward > hits[index].DownwardNormal)))
                        hits[index] = new SurfaceHit { Height = y, DownwardNormal = downward };
                }
            }
    }

    private void UpdateMesh(int mode, float plane)
    {
        meshVertices.Clear();
        meshIndices.Clear();
        float radius = thickness * Mm * 0.5f;
        foreach (Column column in columns)
        {
            float bottom = mode == 2 ? Mathf.Max(0f, plane - 0.12f * Mm) : 0f;
            float top = mode == 0 ? column.Height : Mathf.Min(column.Height, plane);
            if (mode == 2 && column.Height < plane)
                continue;
            if (top <= bottom)
                continue;

            AddBox(column.Position, radius, bottom, top);
        }

        mesh.Clear();
        mesh.SetVertices(meshVertices);
        mesh.SetTriangles(meshIndices, 0);
        mesh.RecalculateNormals();
    }

    private void AddBox(Vector2 center, float radius, float bottom, float top)
    {
        int first = meshVertices.Count;
        float left = center.x - radius;
        float right = center.x + radius;
        float back = center.y - radius;
        float front = center.y + radius;
        meshVertices.Add(new Vector3(left, bottom, back));
        meshVertices.Add(new Vector3(left, bottom, front));
        meshVertices.Add(new Vector3(right, bottom, front));
        meshVertices.Add(new Vector3(right, bottom, back));
        meshVertices.Add(new Vector3(left, top, back));
        meshVertices.Add(new Vector3(left, top, front));
        meshVertices.Add(new Vector3(right, top, front));
        meshVertices.Add(new Vector3(right, top, back));
        foreach (int index in BoxTriangles)
            meshIndices.Add(first + index);
    }

    private static bool SamePose(Matrix4x4 a, Matrix4x4 b)
    {
        for (int i = 0; i < 16; i++)
            if (Mathf.Abs(a[i] - b[i]) > 0.00001f)
                return false;
        return true;
    }

    private void OnGUI()
    {
        if (UnityEngine.XR.XRSettings.isDeviceActive)
            return;

        if (panelStyle == null)
        {
            panelStyle = new GUIStyle(GUI.skin.box);
            panelStyle.normal.background = Texture2D.whiteTexture;
            titleStyle = new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold };
            titleStyle.normal.textColor = new Color(0.45f, 0.8f, 1f);
        }

        var rect = new Rect(12f, 44f, expanded ? 310f : 240f, expanded ? 242f : 38f);
        Color savedColor = GUI.color;
        GUI.color = new Color(0.09f, 0.13f, 0.21f, 0.97f);
        GUI.Box(rect, GUIContent.none, panelStyle);
        GUI.color = savedColor;
        if (GUI.Button(new Rect(rect.x + 8f, rect.y + 6f, rect.width - 16f, 26f),
            expanded ? "▼  LayerLab | Stützstrukturen" : "▶  LayerLab | Stützstrukturen", titleStyle))
        {
            expanded = !expanded;
            return;
        }
        if (!expanded)
            return;

        GUILayout.BeginArea(new Rect(rect.x + 12f, rect.y + 38f, rect.width - 24f, rect.height - 42f));
        showSupports = GUILayout.Toggle(showSupports, "Stützvorschau aktivieren");
        using (new GUILayout.VerticalScope())
        {
            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && showSupports;
            dirty |= DrawSlider("Überhang zur Waagerechten", ref angle, 15f, 75f, 1f, "°");
            dirty |= DrawSlider("Rasterabstand", ref spacing, 4f, 20f, 1f, " mm");
            dirty |= DrawSlider("Stützenbreite", ref thickness, 1f, Mathf.Min(8f, spacing * 0.8f), 0.1f, " mm");
            dirty |= DrawSlider("Abstand zum Modell", ref gap, 0f, 2f, 0.05f, " mm");
            GUI.enabled = wasEnabled;
        }
        if (showSupports)
            GUILayout.Label(bedManager.currentModel == null ? "Kein Modell geladen." : $"{columns.Count} Stützen ab Druckbett");
        GUILayout.EndArea();
    }

    private static bool DrawSlider(string caption, ref float value, float min, float max, float step, string unit)
    {
        GUILayout.Label($"{caption}: {value:0.##}{unit}");
        float next = GUILayout.HorizontalSlider(value, min, max);
        next = Mathf.Clamp(Mathf.Round(next / step) * step, min, max);
        if (Mathf.Approximately(next, value))
            return false;

        value = next;
        return true;
    }

    private void OnDisable()
    {
        if (preview != null)
            preview.SetActive(false);
    }

    private void OnDestroy()
    {
        if (mesh != null)
            Destroy(mesh);
        if (material != null)
            Destroy(material);
    }
}
