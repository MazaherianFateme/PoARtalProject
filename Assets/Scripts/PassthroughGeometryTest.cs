using System.Collections;
using UnityEngine;
using UnityEngine.XR;
using Unity.XR.OpenXR.Features.PICOSupport;

public class PassthroughGeometryTest : MonoBehaviour
{
    [Header("Environment")]
    public GameObject virtualEnvironment;
    public GameObject solidWall;
    public GameObject wallWithOpening;

    [Header("Calibration")]
    public GameObject rectanglePreview;
    public DoorRectangleDrawer rectangleDrawer;
    public RuntimeWallOpening runtimeWallOpening;

    [Header("Room Builder")]
    public RuntimeRoomBuilder runtimeRoomBuilder;
    public Transform headCamera;

    [Header("Boundary")]
    public BoundaryManager boundaryManager;
    public float boundaryWaitTimeout = 10f;

    [Header("Transparency")]
    public RoomTransparencyManager transparencyManager;

    public enum PortARMode
    {
        Initializing,
        RealView,
        VirtualRoom,
        Selection,
        AugmentedVirtuality
    }

    [Header("Runtime Status")]
    public PortARMode currentMode;
    public bool passthroughActive;
    public bool roomReady;
    public bool usingFallback;

    private bool lastYButton;
    private bool lastAButton;

    private IEnumerator Start()
    {
        currentMode = PortARMode.Initializing;

        if (!ValidateReferences())
        {
            enabled = false;
            yield break;
        }

        virtualEnvironment.SetActive(false);
        rectanglePreview.SetActive(false);
        rectangleDrawer.enabled = false;
        wallWithOpening.SetActive(false);

        passthroughActive =
            PassthroughFeature.EnableSeeThroughManual(true);

        Debug.Log(
            "PORTAR | Passthrough enabled: " +
            passthroughActive);

        if (!passthroughActive)
        {
            Debug.LogError(
                "PORTAR | Passthrough failed");

            yield break;
        }

        float startTime = Time.realtimeSinceStartup;

        while (Time.realtimeSinceStartup - startTime
               < boundaryWaitTimeout)
        {
            if (IsHeadTracked())
            {
                boundaryManager.ReadBoundary();

                if (boundaryManager.boundaryAvailable)
                    break;
            }

            yield return new WaitForSecondsRealtime(0.5f);
        }

        if (!IsHeadTracked())
        {
            currentMode = PortARMode.RealView;

            Debug.LogWarning(
                "PORTAR | Head tracking unavailable");

            yield break;
        }

        boundaryManager.ReadBoundary();

        bool generated =
            runtimeRoomBuilder.BuildDynamicRoom();

        if (!generated)
        {
            currentMode = PortARMode.RealView;

            Debug.LogWarning(
                "PORTAR | Room generation failed");

            yield break;
        }

        usingFallback =
            runtimeRoomBuilder.usingFallback;

        if (usingFallback)
        {
            Debug.Log(
                "PORTAR | Fallback Room active");
        }
        else
        {
            Debug.Log(
                "PORTAR | Boundary-based Room active");
        }

        solidWall.SetActive(true);
        wallWithOpening.SetActive(false);

        if (!transparencyManager.Initialize())
        {
            currentMode = PortARMode.RealView;
            yield break;
        }

        roomReady = true;

        EnterVirtualRoom();
    }

    private void Update()
    {
        if (!passthroughActive || !roomReady)
            return;

        InputDevice leftController =
            InputDevices.GetDeviceAtXRNode(
                XRNode.LeftHand);

        InputDevice rightController =
            InputDevices.GetDeviceAtXRNode(
                XRNode.RightHand);

        bool yPressed = false;
        bool aPressed = false;

        if (leftController.isValid)
        {
            leftController.TryGetFeatureValue(
                CommonUsages.secondaryButton,
                out yPressed);
        }

        if (rightController.isValid)
        {
            rightController.TryGetFeatureValue(
                CommonUsages.primaryButton,
                out aPressed);
        }

        if (yPressed && !lastYButton)
        {
            if (currentMode == PortARMode.VirtualRoom ||
                currentMode == PortARMode.AugmentedVirtuality)
            {
                EnterSelectionMode();
            }
        }

        if (aPressed && !lastAButton)
        {
            if (currentMode == PortARMode.Selection)
            {
                ConfirmSelection();
            }
        }

        lastYButton = yPressed;
        lastAButton = aPressed;
    }

    private void EnterVirtualRoom()
    {
        rectangleDrawer.enabled = false;
        rectangleDrawer.ClearSelection();

        runtimeWallOpening.ResetOpening();

        transparencyManager.ShowVirtualRoom();

        virtualEnvironment.SetActive(true);

        currentMode = PortARMode.VirtualRoom;

        Debug.Log("PORTAR | Virtual Room");
    }

    private void EnterSelectionMode()
    {
        runtimeWallOpening.ResetOpening();

        rectangleDrawer.ClearSelection();

        transparencyManager.ShowSelectionMode();

        rectangleDrawer.enabled = true;

        currentMode = PortARMode.Selection;

        Debug.Log("PORTAR | Selection Mode");
    }

    private void ConfirmSelection()
    {
        if (!rectangleDrawer.HasRectangle)
        {
            Debug.LogWarning(
                "PORTAR | Draw a valid rectangle first");

            return;
        }

        bool openingGenerated =
            runtimeWallOpening.GenerateOpening(
                rectangleDrawer);

        if (!openingGenerated)
        {
            Debug.LogWarning(
                "PORTAR | Opening generation failed");

            return;
        }

        rectangleDrawer.enabled = false;
        rectangleDrawer.ClearSelection();

        transparencyManager.ShowVirtualRoom();

        currentMode = PortARMode.AugmentedVirtuality;

        Debug.Log(
            "PORTAR | Augmented Virtuality started");
    }

    private bool IsHeadTracked()
    {
        InputDevice head =
            InputDevices.GetDeviceAtXRNode(
                XRNode.Head);

        if (!head.isValid)
            return false;

        return head.TryGetFeatureValue(
            CommonUsages.isTracked,
            out bool tracked) && tracked;
    }

    private bool ValidateReferences()
    {
        if (virtualEnvironment == null ||
            solidWall == null ||
            wallWithOpening == null ||
            rectanglePreview == null ||
            rectangleDrawer == null ||
            runtimeWallOpening == null ||
            runtimeRoomBuilder == null ||
            headCamera == null ||
            boundaryManager == null ||
            transparencyManager == null)
        {
            Debug.LogError(
                "PORTAR | Missing references");

            return false;
        }

        return true;
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused)
        {
            roomReady = false;
            rectangleDrawer.enabled = false;
            virtualEnvironment.SetActive(false);

            currentMode = PortARMode.RealView;
        }
        else if (passthroughActive)
        {
            passthroughActive =
                PassthroughFeature.EnableSeeThroughManual(
                    true);

            Debug.Log(
                "PORTAR | Resumed in real view");
        }
    }

    private void OnDestroy()
    {
        if (passthroughActive)
        {
            PassthroughFeature.EnableSeeThroughManual(
                false);
        }
    }
}