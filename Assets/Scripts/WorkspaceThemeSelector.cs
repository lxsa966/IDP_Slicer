using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

public class WorkspaceThemeSelector : MonoBehaviour
{
    [SerializeField] private GameObject editorSimulator;
    [SerializeField] private Camera viewerCamera;
    [SerializeField] private Shader environmentShader;
    [SerializeField] private Texture2D universityLogo;
    [SerializeField] private GameObject[] workspaceObjects;
    [SerializeField] private VRMenuToggle menuController;

    private GameObject selection;
    private WorkspaceEnvironment environment;

    private void Awake()
    {
#if UNITY_EDITOR
        if (editorSimulator != null && !UnityEngine.XR.XRSettings.isDeviceActive)
            editorSimulator.SetActive(true);
#endif
        foreach (GameObject workspaceObject in workspaceObjects)
            workspaceObject.SetActive(false);

        menuController.enabled = false;
    }

    private void Start()
    {
        selection = new GameObject("Arbeitsumgebung wählen", typeof(RectTransform), typeof(Canvas),
            typeof(GraphicRaycaster), typeof(TrackedDeviceGraphicRaycaster));
        var canvas = selection.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = viewerCamera;

        var rect = (RectTransform)selection.transform;
        rect.sizeDelta = new Vector2(1000, 440);
        rect.localScale = Vector3.one * 0.0017f;

        var screen = AddRect(rect, "Hintergrund", 0, 0, 1000, 440);
        var background = screen.gameObject.AddComponent<Image>();
        background.color = new Color32(13, 21, 30, 255);
        background.raycastTarget = false;

        AddText(rect, "Arbeitsumgebung wählen", 0, 135, 920, 68, 45, FontStyles.Bold);
        AddTheme(rect, WorkspaceTheme.Industrial, -316, "Industrial-Look", "Werkhalle mit Stahlträgern", new Color32(248, 174, 71, 255));
        AddTheme(rect, WorkspaceTheme.Science, 0, "Science-Look", "Labor mit kühlem Licht", new Color32(99, 217, 236, 255));
        AddTheme(rect, WorkspaceTheme.Nature, 316, "Nature-Theme", "Waldlichtung im Freien", new Color32(164, 221, 139, 255));
        PlaceSelection(rect);
    }

    private void PlaceSelection(RectTransform rect)
    {
        Transform viewer = viewerCamera.transform;
        Vector3 forward = Vector3.ProjectOnPlane(viewer.forward, Vector3.up);
        if (forward.sqrMagnitude < 0.01f)
            forward = Vector3.Cross(viewer.right, Vector3.up);

        forward.Normalize();
        rect.SetPositionAndRotation(viewer.position + forward * 1.75f - Vector3.up * 0.12f,
            Quaternion.LookRotation(forward, Vector3.up));
    }

    private void Update()
    {
        if (selection == null || Keyboard.current == null)
            return;

        if (Keyboard.current.digit1Key.wasPressedThisFrame)
            Choose(WorkspaceTheme.Industrial);
        else if (Keyboard.current.digit2Key.wasPressedThisFrame)
            Choose(WorkspaceTheme.Science);
        else if (Keyboard.current.digit3Key.wasPressedThisFrame)
            Choose(WorkspaceTheme.Nature);
    }

    private void AddTheme(RectTransform parent, WorkspaceTheme theme, float x, string title, string description, Color accent)
    {
        RectTransform card = AddRect(parent, title, x, -34, 292, 214);
        var image = card.gameObject.AddComponent<Image>();
        image.color = new Color32(31, 47, 61, 255);
        var button = card.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.highlightedColor = accent;
        colors.selectedColor = accent;
        button.colors = colors;
        button.onClick.AddListener(() => Choose(theme));

        var stripe = AddRect(card, "Akzent", 0, 104, 292, 6).gameObject.AddComponent<Image>();
        stripe.color = accent;
        stripe.raycastTarget = false;

        AddText(card, title, 0, 23, 270, 51, 31, FontStyles.Bold).color = accent;
        AddText(card, description, 0, -31, 274, 55, 22, FontStyles.Normal);
    }

    private void Choose(WorkspaceTheme theme)
    {
        if (selection == null)
            return;

        selection.SetActive(false);
        Destroy(selection);
        selection = null;

        environment = new WorkspaceEnvironment(theme, transform, environmentShader, universityLogo);
        if (theme == WorkspaceTheme.Nature)
        {
            viewerCamera.clearFlags = CameraClearFlags.SolidColor;
            viewerCamera.backgroundColor = new Color32(166, 204, 220, 255);
        }

        foreach (GameObject workspaceObject in workspaceObjects)
            workspaceObject.SetActive(true);

        menuController.enabled = true;
    }

    private static RectTransform AddRect(Transform parent, string name, float x, float y, float w, float h)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.sizeDelta = new Vector2(w, h);
        rect.anchoredPosition = new Vector2(x, y);
        return rect;
    }

    private static TMP_Text AddText(Transform parent, string text, float x, float y, float w, float h, float size, FontStyles style)
    {
        var label = AddRect(parent, text, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = size;
        label.fontStyle = style;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color32(233, 242, 244, 255);
        label.raycastTarget = false;
        return label;
    }

    private void OnDestroy()
    {
        if (selection != null)
            Destroy(selection);

        environment?.Dispose();
    }
}
