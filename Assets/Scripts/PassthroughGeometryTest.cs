
using UnityEngine;
using UnityEngine.XR;
using Unity.XR.OpenXR.Features.PICOSupport;

using InputDevice = UnityEngine.XR.InputDevice;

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
    public float floorY = 0f;

    private enum Mode
    {
        Calibration,
        AugmentedVirtuality
    }

    private Mode currentMode;
    private bool lastAButton;
    private bool passthroughActive;

    private void Start()
    {
        if (virtualEnvironment == null ||
            solidWall == null ||
            wallWithOpening == null ||
            rectanglePreview == null ||
            rectangleDrawer == null ||
            runtimeWallOpening == null ||
            runtimeRoomBuilder == null ||
            headCamera == null)
        {
            Debug.LogError("PORTAR | Missing references");
            enabled = false;
            return;
        }

        virtualEnvironment.SetActive(false);
        rectanglePreview.SetActive(false);
        rectangleDrawer.enabled = false;

        passthroughActive =
            PassthroughFeature.EnableSeeThroughManual(true);

        Debug.Log(
            "PORTAR | Passthrough enabled: " +
            passthroughActive
        );

        if (!passthroughActive)
        {
            enabled = false;
            return;
        }

        BeginCalibration();
    }

    private void BeginCalibration()
    {
        currentMode = Mode.Calibration;

        virtualEnvironment.SetActive(false);
        solidWall.SetActive(false);
        wallWithOpening.SetActive(false);
        rectanglePreview.SetActive(false);

        rectangleDrawer.enabled = true;

        Debug.Log("PORTAR | Calibration started");
    }

    private void Update()
    {
        if (!passthroughActive)
            return;

        InputDevice controller =
            InputDevices.GetDeviceAtXRNode(
                XRNode.RightHand
            );

        if (!controller.isValid)
            return;

        bool aPressed = false;

        controller.TryGetFeatureValue(
            CommonUsages.primaryButton,
            out aPressed
        );

        if (aPressed &&
            !lastAButton &&
            currentMode == Mode.Calibration)
        {
            ConfirmSelection();
        }

        lastAButton = aPressed;
    }

    private void ConfirmSelection()
    {
        if (!rectangleDrawer.HasRectangle ||
            !rectanglePreview.activeInHierarchy)
        {
            Debug.LogWarning(
                "PORTAR | Draw a valid rectangle first"
            );

            return;
        }

        bool roomGenerated =
            runtimeRoomBuilder.BuildRoom(
                rectanglePreview.transform,
                headCamera,
                floorY
            );

        if (!roomGenerated)
            return;

        bool openingGenerated =
            runtimeWallOpening.GenerateOpening(
                rectanglePreview.transform,
                runtimeRoomBuilder
            );

        if (!openingGenerated)
            return;

        rectangleDrawer.enabled = false;

        rectanglePreview.SetActive(false);
        solidWall.SetActive(false);

        wallWithOpening.SetActive(true);
        virtualEnvironment.SetActive(true);

        currentMode = Mode.AugmentedVirtuality;

        Debug.Log(
            "PORTAR | Augmented Virtuality started"
        );
    }

    private void OnApplicationPause(bool paused)
    {
        if (!paused && passthroughActive)
        {
            passthroughActive =
                PassthroughFeature.EnableSeeThroughManual(
                    true
                );
        }
    }

    private void OnDestroy()
    {
        if (passthroughActive)
        {
            PassthroughFeature.EnableSeeThroughManual(false);
        }
    }
}
