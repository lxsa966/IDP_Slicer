using UnityEngine;
using UnityEngine.XR;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

// Muss auf einem dauerhaft aktiven GameObject liegen, nicht auf dem Canvas.
public class VRMenuToggle : MonoBehaviour
{
    [Header("Menue")]
    [SerializeField] private GameObject vrMenuRoot;
    [SerializeField] private PrintBedPositionController printBedPosition;
    [SerializeField] private SlicingManager slicingManager;

    [Header("Controller")]
    [Tooltip("X-Taste am linken Quest-Controller (Primary Button).")]
    [SerializeField] private XRNode controllerHand = XRNode.LeftHand;

    private bool lastButtonPressed;
    private VRMenuDrag menuDrag;

    private void Start()
    {
        if (vrMenuRoot == null || !(vrMenuRoot.transform is RectTransform menu))
            return;

        var handle = new GameObject("Menü verschieben", typeof(RectTransform), typeof(Image), typeof(VRMenuDrag));
        VRModelLibrary.SetRect((RectTransform)handle.transform, menu, 0, 352, 410, 44);
        handle.GetComponent<Image>().color = new Color32(27, 105, 150, 255);
        VRModelLibrary.CreateLabel(handle.transform, "Menü verschieben · Trigger halten", 0, 0, 390, 42);
        menuDrag = handle.GetComponent<VRMenuDrag>();
        menuDrag.Initialize(menu);
    }

    private void Update()
    {
        bool pressed = false;

        // Eindeutige XR-Typen verhindern Namenskonflikte mit dem Input System.
        UnityEngine.XR.InputDevice device =
            UnityEngine.XR.InputDevices.GetDeviceAtXRNode(controllerHand);

        if (device.isValid)
        {
            device.TryGetFeatureValue(
                UnityEngine.XR.CommonUsages.primaryButton,
                out pressed
            );
        }

        // Einmal pro Tastendruck umschalten (nicht in jedem Frame).
        bool toggleRequested = pressed && !lastButtonPressed;
        lastButtonPressed = pressed;

#if UNITY_EDITOR
        // Test im Unity-Editor: M-Taste.
        if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame)
        {
            toggleRequested = true;
        }
#endif

        if (toggleRequested)
        {
            ToggleMenu();
        }
    }

    public void ToggleMenu()
    {
        if (vrMenuRoot == null)
        {
            Debug.LogWarning("VRMenuToggle: VR Menu Root ist nicht zugewiesen.");
            return;
        }

        bool opening = !vrMenuRoot.activeSelf;
        if (opening && vrMenuRoot.transform is RectTransform menu)
        {
            if (printBedPosition != null)
            {
                printBedPosition.PlaceMenu(menu);
                menuDrag?.RestorePosition();
            }
        }

        SetMenuOpen(opening);
    }

    public void CloseMenu()
    {
        SetMenuOpen(false);
    }

    private void SetMenuOpen(bool open)
    {
        if (vrMenuRoot == null)
            return;

        if (slicingManager == null && open)
            slicingManager = FindAnyObjectByType<SlicingManager>();

        if (slicingManager != null)
            slicingManager.SetContoursSuppressed(open);

        vrMenuRoot.SetActive(open);
    }
}
