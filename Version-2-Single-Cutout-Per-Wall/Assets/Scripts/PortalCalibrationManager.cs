
using System.Collections;
using UnityEngine;
using UnityEngine.XR;
using Unity.XR.OpenXR.Features.PICOSupport;

using InputDevice = UnityEngine.XR.InputDevice;

public class PortalCalibrationManager : MonoBehaviour
{
    [Header("References")]
    public GameObject doorPortal;
    public GameObject rectanglePreview;
    public GameObject virtualEnvironment;
    public DoorRectangleDrawer rectangleDrawer;

    [Header("Transition Settings")]
    public int transitionFrames = 3;

    private enum PortalMode
    {
        Calibration,
        Switching,
        VirtualReality
    }

    private PortalMode currentMode;
    private bool lastAButton;
    private bool fullPassthroughActive;

    private void Start()
    {
        BeginCalibration();
    }

    private void Update()
    {
        if (currentMode != PortalMode.Calibration)
            return;

        InputDevice controller =
            InputDevices.GetDeviceAtXRNode(
                XRNode.RightHand
            );

        bool aPressed = false;

        if (controller.isValid)
        {
            controller.TryGetFeatureValue(
                CommonUsages.primaryButton,
                out aPressed
            );
        }

        if (aPressed && !lastAButton)
        {
            ConfirmRectangle();
        }

        lastAButton = aPressed;
    }

    public void BeginCalibration()
    {
        currentMode = PortalMode.Calibration;
        lastAButton = false;

        // Hide the final projected passthrough.
        if (doorPortal != null)
            doorPortal.SetActive(false);

        // Hide the VR environment.
        if (virtualEnvironment != null)
            virtualEnvironment.SetActive(false);

        if (rectanglePreview != null)
            rectanglePreview.SetActive(false);

        if (rectangleDrawer != null)
            rectangleDrawer.enabled = true;

        fullPassthroughActive =
            PassthroughFeature.EnableSeeThroughManual(true);

        Debug.Log(
            "PORTAL | Calibration mode: " +
            fullPassthroughActive
        );
    }

    private void ConfirmRectangle()
    {
        if (rectangleDrawer == null ||
            !rectangleDrawer.HasRectangle)
        {
            Debug.LogWarning(
                "PORTAL | Draw a rectangle first!"
            );
            return;
        }

        if (doorPortal == null ||
            rectanglePreview == null)
        {
            Debug.LogError(
                "PORTAL | Missing references!"
            );
            return;
        }

        StartCoroutine(SwitchToVR());
    }



    private IEnumerator SwitchToVR()
    {
        currentMode = PortalMode.Switching;

        // Stop drawing after pressing A.
        rectangleDrawer.enabled = false;

        // Preserve the selected rectangle's transform.
        Transform source = rectanglePreview.transform;
        Transform target = doorPortal.transform;

        target.position = source.position;
        target.rotation = source.rotation;
        target.localScale = source.localScale;

        Debug.Log(
            "PORTAL | Position: " + target.position +
            " | Size: " + target.localScale
        );

        // Disable full passthrough.
        bool disabled =
            PassthroughFeature.EnableSeeThroughManual(false);

        if (!disabled)
        {
            Debug.LogError(
                "PORTAL | Failed to disable full passthrough"
            );

            rectangleDrawer.enabled = true;
            currentMode = PortalMode.Calibration;
            yield break;
        }

        fullPassthroughActive = false;

        // Wait before entering VR.
        int frames = Mathf.Max(1, transitionFrames);

        for (int i = 0; i < frames; i++)
            yield return null;

        //// Show the VR environment.
        //if (virtualEnvironment != null)
        //    virtualEnvironment.SetActive(true);

        //// Keep the green rectangle visible in VR.
        //rectanglePreview.SetActive(true);

        //// Do not activate the projected passthrough.
        //if (doorPortal != null)
        //    doorPortal.SetActive(false);

        //currentMode = PortalMode.VirtualReality;

        //Debug.Log("PORTAL | VR MODE - GREEN PLANE VISIBLE");
        // Show the VR environment.
        if (virtualEnvironment != null)
            virtualEnvironment.SetActive(true);

        // Show the green rectangle again.
        if (rectanglePreview != null)
            rectanglePreview.SetActive(true);

        // Disable the passthrough portal temporarily.
        if (doorPortal != null)
            doorPortal.SetActive(false);

        currentMode = PortalMode.VirtualReality;

        Debug.Log("PORTAL | VR MODE - PORTAL ACTIVE");
    }



    private void OnApplicationPause(bool paused)
    {
        if (!paused &&
            currentMode == PortalMode.Calibration &&
            fullPassthroughActive)
        {
            PassthroughFeature.EnableSeeThroughManual(true);
        }
    }

    private void OnDestroy()
    {
        if (fullPassthroughActive)
        {
            PassthroughFeature.EnableSeeThroughManual(false);
        }
    }
}
