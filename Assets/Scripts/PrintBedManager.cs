using UnityEngine;

public class PrintBedManager : MonoBehaviour
{
    [Header("Druckbett")]
    public Transform printBed;

    [Header("Druckbettgroesse in mm")]
    public float bedWidth = 200f;
    public float bedDepth = 200f;

    [Header("Aktuelles Modell")]
    public GameObject currentModel;

    private const float MmToMeters = 0.001f;
    private const float ModelFootprintFraction = 0.7f;

    // Das Modell bleibt bewusst ausserhalb der skalierten Unity-Plane.
    // Wir uebertragen nur die Bewegung und Drehung des Druckbetts.
    private Vector3 previousBedPosition;
    private Quaternion previousBedRotation;
    private GameObject trackedModel;
    private bool hasPreviousPose;

    private void Start()
    {
        UpdatePrintBed();
        CenterModel();
        RememberCurrentPose();
    }

    public void UpdatePrintBed()
    {
        if (printBed == null)
            return;

        // Eine Unity-Plane hat lokal eine Groesse von 10 x 10 Einheiten.
        printBed.localScale = new Vector3(
            bedWidth * MmToMeters / 10f,
            1f,
            bedDepth * MmToMeters / 10f
        );
    }

    public float GetModelFitScale(Vector3 modelSize)
    {
        if (bedWidth <= 0f || bedDepth <= 0f)
            return 1f;

        float widthFraction = modelSize.x / (bedWidth * MmToMeters);
        float depthFraction = modelSize.z / (bedDepth * MmToMeters);
        float limitingFraction = Mathf.Max(widthFraction, depthFraction);

        return limitingFraction > 0f && !float.IsInfinity(limitingFraction)
            ? ModelFootprintFraction / limitingFraction
            : 1f;
    }

    public void CenterModel()
    {
        if (currentModel == null || printBed == null)
            return;

        Renderer[] renderers = currentModel.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
            return;

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        // Wie bisher: Modell mittig auf die aktuelle Bettposition stellen.
        // Die Ausrichtung am Bett bleibt bei waagerechtem Druckbett korrekt.
        Vector3 offset = new Vector3(
            printBed.position.x - bounds.center.x,
            printBed.position.y - bounds.min.y,
            printBed.position.z - bounds.center.z
        );
        currentModel.transform.position += offset;

        // Nach dem Modellwechsel nicht eine alte Bewegung erneut anwenden.
        RememberCurrentPose();
    }

    private void LateUpdate()
    {
        if (printBed == null)
        {
            hasPreviousPose = false;
            trackedModel = null;
            return;
        }

        if (!hasPreviousPose || trackedModel != currentModel)
        {
            RememberCurrentPose();
            return;
        }

        if (currentModel != null)
        {
            Vector3 newBedPosition = printBed.position;
            Quaternion newBedRotation = printBed.rotation;
            Quaternion rotationDelta = newBedRotation * Quaternion.Inverse(previousBedRotation);

            // Gleiche Starrkoerperbewegung fuer Bett und Modell, ohne
            // die extreme Skalierung der Plane an das Modell zu vererben.
            Vector3 modelOffset = currentModel.transform.position - previousBedPosition;
            currentModel.transform.position = newBedPosition + rotationDelta * modelOffset;
            currentModel.transform.rotation = rotationDelta * currentModel.transform.rotation;
        }

        RememberCurrentPose();
    }

    private void RememberCurrentPose()
    {
        if (printBed == null)
        {
            hasPreviousPose = false;
            return;
        }

        previousBedPosition = printBed.position;
        previousBedRotation = printBed.rotation;
        trackedModel = currentModel;
        hasPreviousPose = true;
    }
}
