using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class VRModelLibrary : MonoBehaviour
{
    [Header("VR-Oberfläche")]
    [SerializeField] private Button loadModelButton;
    [SerializeField] private GameObject modelListPanel;
    [SerializeField] private VRMenuToggle menuController;

    [Header("Modellimport")]
    [SerializeField] private STLImporter stlImporter;

    [Header("Verfügbare Modelle")]
    [SerializeField] private string[] modelFiles =
    {
        "cubic V2.STL",
        "cfc cc V2.STL",
        "body_centered_cubic_50mm.obj",
        "diamond_3mm.obj",
        "gyroid_3mm.obj"
    };

    [Header("Modellauswahl")]
    public UnityEvent<string> onModelSelected;

    private const int FilesPerPage = 5;
    private GameObject bundledView;
    private GameObject customView;
    private readonly Button[] customButtons = new Button[FilesPerPage];
    private readonly TMP_Text[] customLabels = new TMP_Text[FilesPerPage];
    private Button previousPage;
    private Button nextPage;
    private TMP_Text customStatus;
    private string[] customFiles = Array.Empty<string>();
    private int page;
    private bool importingCustom;

    private void Start()
    {
        if (loadModelButton == null || modelListPanel == null || stlImporter == null)
        {
            Debug.LogError("VRModelLibrary: UI- oder Import-Referenzen fehlen.");
            return;
        }

        bundledView = CreateView("Mitgelieferte Modelle");
        for (int i = 0; i < modelFiles.Length; i++)
        {
            string file = modelFiles[i];
            CreateButton(bundledView.transform, file, 0, 163 - i * 61, 520, () => SelectModel(file));
        }

        CreateButton(bundledView.transform, "Hier eigene STL hinzufügen", 0, -142, 520, ShowCustomFiles);
        CreateCustomView();
        modelListPanel.SetActive(false);
        loadModelButton.onClick.AddListener(ToggleLibrary);
    }

    public void ToggleLibrary()
    {
        if (modelListPanel == null || bundledView == null)
            return;

        bool open = !modelListPanel.activeSelf;
        if (open)
            ShowBundledFiles();

        modelListPanel.SetActive(open);
    }

    private void CreateCustomView()
    {
        customView = CreateView("Eigene STL für LayerLab_VR");
        for (int i = 0; i < FilesPerPage; i++)
        {
            int index = i;
            customButtons[i] = CreateButton(customView.transform, "", 0, 163 - i * 61, 520,
                () => SelectCustomFile(index));
            customLabels[i] = customButtons[i].GetComponentInChildren<TMP_Text>();
        }

        previousPage = CreateButton(customView.transform, "‹", -206, -142, 96, () => ChangePage(-1));
        CreateButton(customView.transform, "Zurück", -84, -142, 128, ShowBundledFiles);
        CreateButton(customView.transform, "Neu laden", 55, -142, 128, ShowCustomFiles);
        nextPage = CreateButton(customView.transform, "›", 206, -142, 96, () => ChangePage(1));
        customStatus = CreateLabel(customView.transform, "", 0, -186, 520, 38);
        customView.SetActive(false);
    }

    private void ShowBundledFiles()
    {
        customView.SetActive(false);
        bundledView.SetActive(true);
    }

    private void ShowCustomFiles()
    {
        bundledView.SetActive(false);
        customView.SetActive(true);
        page = 0;
        string error = null;

        try
        {
            string folder = STLImporter.CustomStlFolder;
            Directory.CreateDirectory(folder);
            customFiles = Directory.EnumerateFiles(folder)
                .Where(path => string.Equals(Path.GetExtension(path), ".stl", StringComparison.OrdinalIgnoreCase))
                .Select(Path.GetFileName)
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                .ToArray();
            Debug.Log("Ordner für eigene STL-Dateien: " + folder);
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        {
            customFiles = Array.Empty<string>();
            error = "Der STL-Ordner konnte nicht geöffnet werden.";
            Debug.LogWarning(error + " " + ex.Message);
        }

        UpdateCustomPage();
        if (error != null)
            customStatus.text = error;
    }

    private void ChangePage(int offset)
    {
        page += offset;
        UpdateCustomPage();
    }

    private void UpdateCustomPage()
    {
        for (int i = 0; i < FilesPerPage; i++)
        {
            int fileIndex = page * FilesPerPage + i;
            bool visible = fileIndex < customFiles.Length;
            customButtons[i].gameObject.SetActive(visible);
            customButtons[i].interactable = !importingCustom;
            if (visible)
                customLabels[i].text = customFiles[fileIndex];
        }

        int pageCount = (customFiles.Length + FilesPerPage - 1) / FilesPerPage;
        previousPage.interactable = page > 0;
        nextPage.interactable = page + 1 < pageCount;
        customStatus.text = importingCustom ? "STL wird geladen …"
            : pageCount == 0 ? "Keine STL-Dateien in „Eigene STL für LayerLab_VR“."
            : $"Seite {page + 1} / {pageCount}";
    }

    private void SelectCustomFile(int index)
    {
        importingCustom = true;
        UpdateCustomPage();
        stlImporter.LoadCustomStl(customFiles[page * FilesPerPage + index], success =>
        {
            importingCustom = false;
            UpdateCustomPage();
            if (!success)
                customStatus.text = "STL konnte nicht geladen werden.";
            else if (customView.activeInHierarchy)
                CloseLibrary();
        });
    }

    public void SelectModel(string fileName)
    {
        if (stlImporter == null)
            return;

        stlImporter.LoadModel(fileName);
        CloseLibrary();
    }

    private void CloseLibrary()
    {
        modelListPanel.SetActive(false);
        if (menuController != null)
            menuController.CloseMenu();
    }

    private GameObject CreateView(string name)
    {
        var view = new GameObject(name, typeof(RectTransform));
        var rect = (RectTransform)view.transform;
        rect.SetParent(modelListPanel.transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return view;
    }

    internal static Button CreateButton(Transform parent, string caption, float x, float y, float width, UnityAction click, float height = 53f)
    {
        var obj = new GameObject(caption, typeof(RectTransform), typeof(Image), typeof(Button));
        SetRect((RectTransform)obj.transform, parent, x, y, width, height);
        var image = obj.GetComponent<Image>();
        image.color = new Color(0.13f, 0.20f, 0.30f);
        var button = obj.GetComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(0.30f, 0.65f, 1f);
        colors.pressedColor = new Color(0.15f, 0.45f, 0.85f);
        colors.selectedColor = colors.highlightedColor;
        button.colors = colors;
        button.onClick.AddListener(click);
        CreateLabel(obj.transform, caption, 0, 0, width - 12, height);
        return button;
    }

    internal static TMP_Text CreateLabel(Transform parent, string caption, float x, float y, float width, float height)
    {
        var obj = new GameObject("Text", typeof(TextMeshProUGUI));
        var label = obj.GetComponent<TextMeshProUGUI>();
        SetRect(label.rectTransform, parent, x, y, width, height);
        label.text = caption;
        label.alignment = TextAlignmentOptions.Center;
        label.enableAutoSizing = true;
        label.fontSizeMin = 12;
        label.fontSizeMax = 22;
        label.raycastTarget = false;
        label.richText = false;
        label.overflowMode = TextOverflowModes.Ellipsis;
        return label;
    }

    internal static void SetRect(RectTransform rect, Transform parent, float x, float y, float width, float height)
    {
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
    }
}
