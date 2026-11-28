using System.Collections;
using UnityEngine;
using UnityEngine.XR;
using Unity.XR.OpenXR.Features.PICOSupport;

public class PassthroughGeometryTest : MonoBehaviour
{
    [Header("Environment")]
    public GameObject virtualEnvironment;
    public GameObject wallWithOpening;

    [Header("Calibration")]
    public GameObject rectanglePreview;
    public DoorRectangleDrawer rectangleDrawer;

    [Header("Multiple Cutouts")]
    public MultiCutoutManager multiCutoutManager;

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

    [Header("Menu Status")]
    public bool menuOpen;
    public bool waitingForTriggerRelease;

    private bool lastAButton;

    private bool lastBButton;

    private bool applicationPaused;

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

        float startTime =
            Time.realtimeSinceStartup;

        while (Time.realtimeSinceStartup -
               startTime < boundaryWaitTimeout)
        {
            if (IsHeadTracked())
            {
                boundaryManager.ReadBoundary();

                if (boundaryManager.boundaryAvailable)
                    break;
            }

            yield return
                new WaitForSecondsRealtime(0.5f);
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

        if (!multiCutoutManager.Initialize())
        {
            currentMode = PortARMode.RealView;
            yield break;
        }

        if (!transparencyManager.Initialize())
        {
            currentMode = PortARMode.RealView;
            yield break;
        }

        roomReady = true;

        if (!applicationPaused)
        {
            EnterVirtualRoom();
        }
        else
        {
            currentMode = PortARMode.RealView;
        }
    }

    private void Update()
    {
        InputDevice rightController =
            InputDevices.GetDeviceAtXRNode(
                XRNode.RightHand);

        bool aPressed = false;
        bool bPressed = false;

        if (rightController.isValid)
        {
            rightController.TryGetFeatureValue(
                CommonUsages.primaryButton,
                out aPressed);

            rightController.TryGetFeatureValue(
                CommonUsages.secondaryButton,
                out bPressed);
        }

        bool aJustPressed =
            aPressed && !lastAButton;

        bool bJustPressed =
            bPressed && !lastBButton;

        lastAButton = aPressed;
        lastBButton = bPressed;

        if (!passthroughActive ||
            !roomReady ||
            applicationPaused)
        {
            return;
        }

        if (menuOpen)
            return;

        if (currentMode ==
            PortARMode.AugmentedVirtuality)
        {
            if (bJustPressed)
            {
                RemoveSelectedCutout();
            }

            return;
        }

        if (currentMode != PortARMode.Selection)
            return;

        if (waitingForTriggerRelease)
        {
            if (IsTriggerReleased(rightController))
            {
                waitingForTriggerRelease = false;

                rectangleDrawer.enabled = true;

                Debug.Log(
                    "PORTAR | Drawing enabled");
            }

            return;
        }

        if (aJustPressed &&
            rectangleDrawer.enabled)
        {
            ConfirmSelection();
        }
    }

    public bool CanOpenMenu()
    {
        return enabled &&
               passthroughActive &&
               !applicationPaused &&
               currentMode != PortARMode.Initializing &&
               IsHeadTracked();
    }

    public void SetMenuOpen(bool open)
    {
        menuOpen = open;

        if (open)
        {
            rectangleDrawer.enabled = false;
            rectangleDrawer.ClearSelection();

            waitingForTriggerRelease = false;
        }
        else
        {
            if (roomReady &&
                passthroughActive &&
                !applicationPaused &&
                currentMode == PortARMode.Selection)
            {
                rectangleDrawer.enabled = false;
                waitingForTriggerRelease = true;
            }
        }
    }

    public void EnterRealView()
    {
        if (!passthroughActive ||
            applicationPaused)
        {
            return;
        }

        rectangleDrawer.enabled = false;
        rectangleDrawer.ClearSelection();

        waitingForTriggerRelease = false;

        virtualEnvironment.SetActive(false);

        currentMode = PortARMode.RealView;

        Debug.Log("PORTAR | Real View");
    }

    public void EnterVirtualRoom()
    {
        if (!roomReady ||
            !passthroughActive ||
            applicationPaused)
        {
            return;
        }

        rectangleDrawer.enabled = false;
        rectangleDrawer.ClearSelection();

        waitingForTriggerRelease = false;

        transparencyManager.ShowVirtualRoom();

        if (multiCutoutManager.totalCutouts > 0)
        {
            multiCutoutManager.ShowGeneratedWalls();

            currentMode =
                PortARMode.AugmentedVirtuality;
        }
        else
        {
            multiCutoutManager.ShowOriginalWalls();

            currentMode =
                PortARMode.VirtualRoom;
        }

        virtualEnvironment.SetActive(true);

        Debug.Log(
            $"PORTAR | {currentMode} | " +
            $"Total Cutouts: " +
            $"{multiCutoutManager.totalCutouts}");
    }

    public void EnterSelectionMode()
    {
        if (!roomReady ||
            !passthroughActive ||
            applicationPaused)
        {
            return;
        }

        rectangleDrawer.enabled = false;
        rectangleDrawer.ClearSelection();

        multiCutoutManager.ShowOriginalWalls();

        transparencyManager.ShowSelectionMode();

        virtualEnvironment.SetActive(true);

        currentMode = PortARMode.Selection;

        waitingForTriggerRelease = true;

        Debug.Log(
            "PORTAR | Selection Mode");
    }

    private void ConfirmSelection()
    {
        if (menuOpen ||
            waitingForTriggerRelease)
        {
            return;
        }

        if (!rectangleDrawer.HasRectangle)
        {
            Debug.LogWarning(
                "PORTAR | Draw a valid rectangle first");

            return;
        }

        bool cutoutAdded =
            multiCutoutManager.AddCutout(
                rectangleDrawer);

        if (!cutoutAdded)
        {
            Debug.LogWarning(
                "PORTAR | Cutout could not be added");

            return;
        }

        bool wallsRebuilt =
            multiCutoutManager.RebuildAllWalls();

        if (!wallsRebuilt)
        {
            Debug.LogWarning(
                "PORTAR | Wall generation failed");

            return;
        }

        EnterVirtualRoom();
    }

    private void RemoveSelectedCutout()
    {
        if (menuOpen ||
            currentMode !=
            PortARMode.AugmentedVirtuality)
        {
            return;
        }

        Transform controllerRay =
            rectangleDrawer.controllerRay;

        if (controllerRay == null)
        {
            Debug.LogWarning(
                "PORTAR | Controller ray missing");

            return;
        }

        Ray ray = new Ray(
            controllerRay.position,
            controllerRay.forward);

        bool removed =
            multiCutoutManager.RemoveCutoutAtRay(
                ray,
                rectangleDrawer.maxRayDistance);

        if (!removed)
        {
            Debug.Log(
                "PORTAR | No cutout targeted");

            return;
        }

        if (multiCutoutManager.totalCutouts == 0)
        {
            currentMode =
                PortARMode.VirtualRoom;
        }
        else
        {
            currentMode =
                PortARMode.AugmentedVirtuality;
        }

        Debug.Log(
            $"PORTAR | Cutout removed | " +
            $"Remaining: " +
            $"{multiCutoutManager.totalCutouts}");
    }

    private bool IsTriggerReleased(
        InputDevice controller)
    {
        if (!controller.isValid)
            return false;

        if (controller.TryGetFeatureValue(
            CommonUsages.trigger,
            out float triggerValue))
        {
            return triggerValue <= 0.1f;
        }

        if (controller.TryGetFeatureValue(
            CommonUsages.triggerButton,
            out bool triggerPressed))
        {
            return !triggerPressed;
        }

        return false;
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
            wallWithOpening == null ||
            rectanglePreview == null ||
            rectangleDrawer == null ||
            multiCutoutManager == null ||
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
        applicationPaused = paused;

        if (paused)
        {
            menuOpen = false;
            waitingForTriggerRelease = false;

            if (rectangleDrawer != null)
            {
                rectangleDrawer.enabled = false;
            }

            if (virtualEnvironment != null)
            {
                virtualEnvironment.SetActive(false);
            }

            if (currentMode != PortARMode.Initializing)
            {
                currentMode = PortARMode.RealView;
            }
        }
        else if (passthroughActive)
        {
            passthroughActive =
                PassthroughFeature
                .EnableSeeThroughManual(true);

            Debug.Log(
                "PORTAR | Resumed in real view");
        }
    }

    private void OnDestroy()
    {
        if (passthroughActive)
        {
            PassthroughFeature
                .EnableSeeThroughManual(false);
        }
    }
}