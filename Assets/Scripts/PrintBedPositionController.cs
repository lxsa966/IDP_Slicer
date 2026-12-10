using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PrintBedPositionController : MonoBehaviour
{
    [SerializeField] private Transform viewerCamera;
    [SerializeField] private PrintBedManager bedManager;
    [SerializeField] private Slider distanceSlider;
    [SerializeField] private Slider heightSlider;
    [SerializeField] private TMP_Text distanceLabel;
    [SerializeField] private TMP_Text heightLabel;

    private const float MenuDepth = 0.60f;
    private const float MenuDrop = 0.23f;
    private const float MenuClearance = 0.08f;
    private const float MinimumDistance = 0.85f;
    private const float MinimumBedHeight = 0.85f;
    private RectTransform placementMenu;
    private Vector3 placementOrigin;
    private Vector3 placementForward;

    private static readonly CultureInfo DisplayCulture = CultureInfo.GetCultureInfo("de-DE");

    private void Start()
    {
        if (distanceSlider != null)
            SetDistance(distanceSlider.value);

        if (heightSlider != null && heightSlider.minValue < MinimumBedHeight)
        {
            heightSlider.maxValue = Mathf.Max(heightSlider.maxValue, MinimumBedHeight);
            heightSlider.minValue = MinimumBedHeight;
        }

        SetHeight(transform.position.y);
    }

    public void PlaceMenu(RectTransform menu)
    {
        Transform viewer = Viewer;
        if (viewer == null)
            return;

        Vector3 forward = HorizontalForward(viewer);
        Vector3 right = Vector3.Cross(Vector3.up, forward);
        menu.SetPositionAndRotation(viewer.position + forward * MenuDepth - Vector3.up * MenuDrop,
            Quaternion.LookRotation(forward, Vector3.up));
        placementMenu = menu;
        placementOrigin = viewer.position;
        placementForward = forward;

        float radius = BedRadius;
        float minimum = Mathf.Max(MinimumDistance, MenuDepth + radius + MenuClearance);
        if (distanceSlider != null && minimum > distanceSlider.minValue)
        {
            distanceSlider.maxValue = Mathf.Max(distanceSlider.maxValue, minimum);
            distanceSlider.minValue = minimum;
        }

        // Keep the entire vertical adjustment range clear, even if the viewer has moved since the last adjustment.
        Vector3 offset = transform.position - viewer.position;
        float depth = Vector3.Dot(offset, forward);
        float lateral = Mathf.Abs(Vector3.Dot(offset, right));
        float halfMenuWidth = menu.rect.width * Mathf.Abs(menu.lossyScale.x) * 0.5f;
        if (depth >= -radius && depth < minimum && lateral <= halfMenuWidth + radius)
            SetDistanceFrom(viewer.position, forward, minimum);
    }

    public void SetDistance(float distanceMeters)
    {
        if (placementMenu != null && placementMenu.gameObject.activeInHierarchy)
        {
            SetDistanceFrom(placementOrigin, placementForward, distanceMeters);
            return;
        }

        Transform viewer = Viewer;
        if (viewer != null)
            SetDistanceFrom(viewer.position, HorizontalForward(viewer), distanceMeters);
    }

    private Transform Viewer => viewerCamera != null ? viewerCamera : Camera.main?.transform;

    private float BedRadius => bedManager == null
        ? 0.15f
        : new Vector2(bedManager.bedWidth, bedManager.bedDepth).magnitude * 0.0005f;

    private static Vector3 HorizontalForward(Transform viewer)
    {
        Vector3 forward = Vector3.ProjectOnPlane(viewer.forward, Vector3.up);
        if (forward.sqrMagnitude < 0.0001f)
            forward = Vector3.Cross(viewer.right, Vector3.up);

        return forward.normalized;
    }

    private void SetDistanceFrom(Vector3 origin, Vector3 forward, float distanceMeters)
    {
        distanceMeters = Mathf.Max(distanceMeters, MinimumDistance, MenuDepth + BedRadius + MenuClearance);
        if (distanceSlider != null)
            distanceSlider.SetValueWithoutNotify(distanceMeters);

        Vector3 target = origin + forward * distanceMeters;
        transform.position = new Vector3(target.x, transform.position.y, target.z);
        if (distanceLabel != null)
            distanceLabel.text = "Abstand " + FormatMeters(distanceMeters);
    }

    public void SetHeight(float heightMeters)
    {
        heightMeters = Mathf.Max(MinimumBedHeight, heightMeters);
        if (heightSlider != null)
        {
            heightMeters = Mathf.Clamp(heightMeters, heightSlider.minValue, heightSlider.maxValue);
            heightSlider.SetValueWithoutNotify(heightMeters);
        }

        Vector3 position = transform.position;
        position.y = heightMeters;
        transform.position = position;

        if (heightLabel != null)
            heightLabel.text = "Höhe " + FormatMeters(heightMeters);
    }

    private static string FormatMeters(float value)
    {
        return value.ToString("F2", DisplayCulture) + " m";
    }
}
