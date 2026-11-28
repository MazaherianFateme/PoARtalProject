using UnityEngine;
using UnityEngine.XR;
using UnityEngine.UI;

public class HybridMenuManager : MonoBehaviour
{
    [Header("References")]
    public GameObject mainMenuCanvas;
    public Transform headCamera;
    public PassthroughGeometryTest modeManager;

    [Header("Menu Buttons")]
    public Button realViewButton;
    public Button selectionButton;
    public Button virtualRoomButton;

    [Header("Menu Position")]
    public float menuDistance = 0.7f;
    public float verticalOffset = 0f;
    public float wallClearance = 0.05f;
    public float minimumMenuDistance = 0.15f;

    [Header("Runtime Status")]
    public bool isMenuOpen;
    public float actualMenuDistance;

    private bool lastYButton;
    private Vector3 originalCanvasScale;
    private RectTransform canvasRect;

    private void Start()
    {
        if (!ValidateReferences())
        {
            enabled = false;
            return;
        }

        canvasRect =
            mainMenuCanvas.GetComponent<RectTransform>();

        originalCanvasScale =
            mainMenuCanvas.transform.localScale;

        realViewButton.onClick.AddListener(
            SelectRealView);

        selectionButton.onClick.AddListener(
            SelectRealWorldAreas);

        virtualRoomButton.onClick.AddListener(
            SelectVirtualRoom);

        CloseMenu();
    }

    private void Update()
    {
        InputDevice leftController =
            InputDevices.GetDeviceAtXRNode(
                XRNode.LeftHand);

        bool yPressed = false;

        if (leftController.isValid)
        {
            leftController.TryGetFeatureValue(
                CommonUsages.secondaryButton,
                out yPressed);
        }

        bool yJustPressed =
            yPressed && !lastYButton;

        lastYButton = yPressed;

        if (isMenuOpen &&
            !modeManager.CanOpenMenu())
        {
            CloseMenu();
            return;
        }

        if (yJustPressed)
        {
            ToggleMenu();
        }
    }

    public void ToggleMenu()
    {
        if (isMenuOpen)
        {
            CloseMenu();
        }
        else
        {
            OpenMenu();
        }
    }

    public void OpenMenu()
    {
        if (!modeManager.CanOpenMenu())
            return;

        Vector3 forward =
            Vector3.ProjectOnPlane(
                headCamera.forward,
                Vector3.up);

        if (forward.sqrMagnitude < 0.001f)
            return;

        forward.Normalize();

        Vector3 right =
            Vector3.Cross(
                Vector3.up,
                forward).normalized;

        float distance = menuDistance;

        bool roomVisible =
            modeManager.roomReady &&
            modeManager.virtualEnvironment.activeInHierarchy;

        if (roomVisible)
        {
            distance = CalculateMenuDistance(
                forward,
                right);

            if (distance < minimumMenuDistance)
            {
                Debug.LogWarning(
                    "MENU | Not enough space. " +
                    "Look away from the wall.");

                return;
            }
        }

        actualMenuDistance = distance;

        float scaleFactor =
            distance / menuDistance;

        mainMenuCanvas.transform.localScale =
            originalCanvasScale * scaleFactor;

        Vector3 menuPosition =
            headCamera.position +
            forward * distance +
            Vector3.up * verticalOffset;

        if (roomVisible)
        {
            RuntimeRoomBuilder room =
                modeManager.runtimeRoomBuilder;

            float halfHeight =
                canvasRect.rect.height *
                Mathf.Abs(originalCanvasScale.y) *
                scaleFactor * 0.5f;

            float floorY =
                room.transform.position.y;

            menuPosition.y = Mathf.Clamp(
                menuPosition.y,
                floorY + halfHeight + wallClearance,
                floorY + room.roomHeight -
                halfHeight - wallClearance);
        }

        Quaternion menuRotation =
            Quaternion.LookRotation(
                forward,
                Vector3.up);

        mainMenuCanvas.transform.SetPositionAndRotation(
            menuPosition,
            menuRotation);

        selectionButton.interactable =
            modeManager.roomReady;

        virtualRoomButton.interactable =
            modeManager.roomReady;

        realViewButton.interactable = true;

        modeManager.SetMenuOpen(true);

        mainMenuCanvas.SetActive(true);

        isMenuOpen = true;

        Debug.Log(
            $"MENU | Opened | Distance: " +
            $"{actualMenuDistance:F2} m");
    }

    private float CalculateMenuDistance(
        Vector3 forward,
        Vector3 right)
    {
        RuntimeRoomBuilder room =
            modeManager.runtimeRoomBuilder;

        float halfWidth =
            room.roomWidth * 0.5f -
            room.wallThickness * 0.5f -
            wallClearance;

        float halfDepth =
            room.roomDepth * 0.5f -
            room.wallThickness * 0.5f -
            wallClearance;

        Vector3 localHead =
            room.transform.InverseTransformPoint(
                headCamera.position);

        if (Mathf.Abs(localHead.x) >= halfWidth ||
            Mathf.Abs(localHead.z) >= halfDepth)
        {
            return 0f;
        }

        float canvasHalfWidth =
            canvasRect.rect.width *
            Mathf.Abs(originalCanvasScale.x) *
            0.5f;

        float widthRatio =
            canvasHalfWidth / menuDistance;

        float distance = menuDistance;

        for (int i = -1; i <= 1; i++)
        {
            Vector3 direction =
                forward +
                right * widthRatio * i;

            Vector3 localDirection =
                room.transform.InverseTransformDirection(
                    direction);

            if (localDirection.x > 0.0001f)
            {
                distance = Mathf.Min(
                    distance,
                    (halfWidth - localHead.x) /
                    localDirection.x);
            }
            else if (localDirection.x < -0.0001f)
            {
                distance = Mathf.Min(
                    distance,
                    (-halfWidth - localHead.x) /
                    localDirection.x);
            }

            if (localDirection.z > 0.0001f)
            {
                distance = Mathf.Min(
                    distance,
                    (halfDepth - localHead.z) /
                    localDirection.z);
            }
            else if (localDirection.z < -0.0001f)
            {
                distance = Mathf.Min(
                    distance,
                    (-halfDepth - localHead.z) /
                    localDirection.z);
            }
        }

        return Mathf.Max(0f, distance);
    }

    public void CloseMenu()
    {
        if (mainMenuCanvas != null)
        {
            mainMenuCanvas.SetActive(false);
        }

        isMenuOpen = false;

        if (modeManager != null &&
            modeManager.menuOpen)
        {
            modeManager.SetMenuOpen(false);
        }

        Debug.Log("MENU | Closed");
    }

    public void SelectRealView()
    {
        modeManager.EnterRealView();
        CloseMenu();
    }

    public void SelectRealWorldAreas()
    {
        modeManager.EnterSelectionMode();
        CloseMenu();
    }

    public void SelectVirtualRoom()
    {
        modeManager.EnterVirtualRoom();
        CloseMenu();
    }

    private bool ValidateReferences()
    {
        if (mainMenuCanvas == null ||
            headCamera == null ||
            modeManager == null ||
            realViewButton == null ||
            selectionButton == null ||
            virtualRoomButton == null ||
            menuDistance <= 0f ||
            mainMenuCanvas.GetComponent<RectTransform>() == null)
        {
            Debug.LogError(
                "MENU | Missing or invalid references");

            return false;
        }

        return true;
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused)
        {
            CloseMenu();
        }
    }

    private void OnDestroy()
    {
        if (realViewButton != null)
        {
            realViewButton.onClick.RemoveListener(
                SelectRealView);
        }

        if (selectionButton != null)
        {
            selectionButton.onClick.RemoveListener(
                SelectRealWorldAreas);
        }

        if (virtualRoomButton != null)
        {
            virtualRoomButton.onClick.RemoveListener(
                SelectVirtualRoom);
        }
    }
}