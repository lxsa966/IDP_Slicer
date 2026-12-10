using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class VRWorkspaceControls : MonoBehaviour
{
    [SerializeField] private Button modelLibraryButton;
    [SerializeField] private GameObject modelLibraryPanel;
    [SerializeField] private ModelTransformUI modelControls;
    [SerializeField] private SlicingManager slicing;
    [SerializeField] private PrintSupports supports;

    private sealed class Page
    {
        public GameObject Root;
        public readonly List<Action> Refresh = new List<Action>();
    }

    private Page selected;
    private Page slicePage;
    private bool syncing;

    private void Start()
    {
        Transform parent = modelLibraryPanel.transform.parent;
        Page modelPage = CreatePage(parent, "Modellsteuerung");
        BuildModelPage(modelPage);
        slicePage = CreatePage(parent, "Schichtvorschau");
        BuildSlicePage(slicePage);
        Page supportPage = CreatePage(parent, "Stützstrukturen");
        BuildSupportPage(supportPage);

        VRModelLibrary.CreateButton(parent, "Modellsteuerung", -184, 137, 176, () => TogglePage(modelPage), 46);
        VRModelLibrary.CreateButton(parent, "Schichtvorschau", 0, 137, 176, () => TogglePage(slicePage), 46);
        VRModelLibrary.CreateButton(parent, "Stützstrukturen", 184, 137, 176, () => TogglePage(supportPage), 46);
        modelLibraryButton.onClick.AddListener(ClosePage);
    }

    private void Update()
    {
        if (selected == null)
            return;

        syncing = true;
        foreach (Action refresh in selected.Refresh)
            refresh();
        syncing = false;
    }

    private void TogglePage(Page page)
    {
        bool open = selected != page;
        ClosePage();
        modelLibraryPanel.SetActive(false);
        if (!open)
            return;

        selected = page;
        selected.Root.SetActive(true);
        slicing.SetPreviewControlsVisible(selected == slicePage);
        Update();
    }

    private void OnEnable()
    {
        if (slicing != null)
            slicing.SetPreviewControlsVisible(selected != null && selected == slicePage);
    }

    private void OnDisable()
    {
        if (slicing != null)
            slicing.SetPreviewControlsVisible(false);
    }

    private void ClosePage()
    {
        if (selected == null)
            return;

        selected.Root.SetActive(false);
        selected = null;
        slicing.SetPreviewControlsVisible(false);
    }

    private static Page CreatePage(Transform parent, string title)
    {
        var root = new GameObject(title, typeof(RectTransform), typeof(Image));
        VRModelLibrary.SetRect((RectTransform)root.transform, parent, 0, -122, 552, 424);
        var image = root.GetComponent<Image>();
        image.color = new Color32(16, 29, 43, 251);
        image.raycastTarget = false;
        TMP_Text heading = VRModelLibrary.CreateLabel(root.transform, title, 0, 182, 510, 43);
        heading.fontSizeMax = 28;
        heading.fontStyle = FontStyles.Bold;
        heading.color = new Color32(141, 216, 250, 255);
        root.SetActive(false);
        return new Page { Root = root };
    }

    private void BuildModelPage(Page page)
    {
        string[] axes = { "X", "Y", "Z" };
        for (int i = 0; i < axes.Length; i++)
        {
            int axis = i;
            float y = 110 - i * 86;
            float min = i == 1 ? 0f : -modelControls.maxHorizontalOffsetMm;
            float max = i == 1 ? modelControls.maxHeightMm : modelControls.maxHorizontalOffsetMm;
            AddSlider(page, $"Position {axes[i]}", " mm", -129, y, 237, min, () => max,
                () => modelControls.OffsetMm[axis], value => modelControls.SetOffsetMm(axis, value),
                enabled: () => modelControls.HasModel);
            AddSlider(page, $"Rotation {axes[i]}", "°", 129, y, 237, 0, () => 360,
                () => modelControls.RotationDegrees[axis], value => modelControls.SetRotationDegrees(axis, value),
                enabled: () => modelControls.HasModel);
        }

        Button reset = VRModelLibrary.CreateButton(page.Root.transform, "Position und Rotation zurücksetzen",
            0, -164, 430, modelControls.ResetTransform, 46);
        page.Refresh.Add(() => reset.interactable = modelControls.HasModel);
    }

    private void BuildSlicePage(Page page)
    {
        Transform parent = page.Root.transform;
        var modeButtons = new Button[3];
        string[] modes = { "Gesamt + Schnitt", "3D-Aufbau", "2D-Schnitt" };
        for (int i = 0; i < modes.Length; i++)
        {
            int mode = i;
            modeButtons[i] = VRModelLibrary.CreateButton(parent, modes[i], (i - 1) * 167, 112, 160,
                () => slicing.SetViewMode(mode), 48);
        }

        AddToggle(page, () => slicing.showContours, slicing.SetShowContours, 46, "Schnittlinien", 460);
        VRModelLibrary.CreateLabel(parent, "Im 2D-Schnitt bleibt die Kontur sichtbar.", 0, 8, 510, 28);
        VRModelLibrary.CreateLabel(parent, "Schichthöhe", -174, -47, 150, 43);

        float[] heights = { 0.2f, 0.5f, 1f, 2f };
        var heightButtons = new Button[heights.Length];
        for (int i = 0; i < heights.Length; i++)
        {
            float height = heights[i];
            heightButtons[i] = VRModelLibrary.CreateButton(parent, $"{height:0.0} mm", -58 + i * 89, -47, 84,
                () => slicing.SetLayerHeight(height), 43);
        }

        TMP_Text status = VRModelLibrary.CreateLabel(parent, "", 0, -100, 510, 30);
        AddSlider(page, "Schicht", "", 0, -159, 489, 1, () => Mathf.Max(1, slicing.LayerCount),
            () => slicing.SelectedLayer + 1, value => slicing.SetLayer(value - 1), whole: true,
            enabled: () => slicing.LayerCount > 1);
        page.Refresh.Add(() =>
        {
            status.text = slicing.LayerStatus;
            for (int i = 0; i < modeButtons.Length; i++)
                SetSelected(modeButtons[i], slicing.viewMode == i);
            for (int i = 0; i < heightButtons.Length; i++)
                SetSelected(heightButtons[i], Mathf.Approximately(slicing.layerHeightMm, heights[i]));
        });
    }

    private void BuildSupportPage(Page page)
    {
        AddToggle(page, () => supports.ShowSupports, value => supports.ShowSupports = value, 114, "Stützvorschau", 460);
        AddSlider(page, "Überhangwinkel", "°", -129, 25, 237, 15, () => 75,
            () => supports.Angle, value => supports.Angle = value, whole: true);
        AddSlider(page, "Rasterabstand", " mm", 129, 25, 237, 4, () => 20,
            () => supports.Spacing, value => supports.Spacing = value, whole: true);
        AddSlider(page, "Stützenbreite", " mm", -129, -64, 237, 1, () => supports.MaxThickness,
            () => supports.Thickness, value => supports.Thickness = value);
        AddSlider(page, "Abstand zum Modell", " mm", 129, -64, 237, 0, () => 2,
            () => supports.Gap, value => supports.Gap = value);

        TMP_Text status = VRModelLibrary.CreateLabel(page.Root.transform, "", 0, -154, 510, 40);
        page.Refresh.Add(() => status.text = supports.ShowSupports
            ? $"{supports.ColumnCount} Stützen ab Druckbett" : "Stützvorschau ist ausgeschaltet");
    }

    private static void AddToggle(Page page, Func<bool> read, Action<bool> write, float y, string title, float width)
    {
        Button button = VRModelLibrary.CreateButton(page.Root.transform, "", 0, y, width, () => write(!read()), 46);
        TMP_Text label = button.GetComponentInChildren<TMP_Text>();
        page.Refresh.Add(() =>
        {
            bool enabled = read();
            label.text = title + (enabled ? " · Ein" : " · Aus");
            SetSelected(button, enabled);
        });
    }

    private static void SetSelected(Button button, bool selected)
    {
        button.image.color = selected ? new Color32(29, 93, 124, 255) : new Color32(33, 51, 77, 255);
    }

    private void AddSlider(Page page, string caption, string unit, float x, float y, float width, float min,
        Func<float> max, Func<float> read, Action<float> write, bool whole = false, Func<bool> enabled = null)
    {
        Transform parent = page.Root.transform;
        TMP_Text label = VRModelLibrary.CreateLabel(parent, "", x, y + 26, width, 31);
        var obj = new GameObject(caption, typeof(RectTransform), typeof(Image), typeof(Slider));
        VRModelLibrary.SetRect((RectTransform)obj.transform, parent, x, y - 10, width, 38);
        var touchArea = obj.GetComponent<Image>();
        touchArea.color = new Color32(23, 41, 58, 255);

        AddImage(obj.transform, "Spur", width - 28, 8, new Color32(66, 104, 123, 255));
        var handleArea = (RectTransform)new GameObject("Griffbereich", typeof(RectTransform)).transform;
        VRModelLibrary.SetRect(handleArea, obj.transform, 0, 0, width - 28, 38);
        Image handle = AddImage(handleArea, "Griff", 26, 34, new Color32(117, 207, 240, 255));

        Slider slider = obj.GetComponent<Slider>();
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.minValue = min;
        slider.maxValue = max();
        slider.wholeNumbers = whole;
        slider.SetValueWithoutNotify(read());
        slider.onValueChanged.AddListener(value =>
        {
            if (!syncing)
                write(value);
        });

        page.Refresh.Add(() =>
        {
            float value = read();
            float limit = max();
            if (!Mathf.Approximately(slider.maxValue, limit))
                slider.maxValue = limit;

            slider.interactable = enabled == null || enabled();
            slider.SetValueWithoutNotify(value);
            label.text = $"{caption} · {value:0.##}{unit}";
        });
    }

    private static Image AddImage(Transform parent, string name, float width, float height, Color color)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        VRModelLibrary.SetRect((RectTransform)obj.transform, parent, 0, 0, width, height);
        var image = obj.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }
}
