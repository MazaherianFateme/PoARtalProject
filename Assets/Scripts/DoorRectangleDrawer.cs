
using UnityEngine;
using UnityEngine.XR;

using InputDevice = UnityEngine.XR.InputDevice;

public class DoorRectangleDrawer : MonoBehaviour
{
    [Header("References")]
    public Transform controllerRay;
    public Transform headCamera;
    public GameObject rectanglePreview;

    [Header("Drawing Settings")]
    public float drawingDistance = 2f;
    public float minSize = 0.05f;
    public float triggerThreshold = 0.7f;

    private Plane drawingPlane;
    private Vector3 firstCorner;
    private Quaternion planeRotation;

    private bool isDrawing = false;
    private bool wasPressed = false;
    private bool validRectangle = false;

    public bool HasRectangle =>
        validRectangle && !isDrawing;

    public float maxRayDistance = 5f;

    private void Update()
    {
        if (controllerRay == null ||
            headCamera == null ||
            rectanglePreview == null)
        {
            return;
        }

        // Get the real PICO right controller.
        InputDevice rightController =
            InputDevices.GetDeviceAtXRNode(
                XRNode.RightHand
            );

        if (!rightController.isValid)
        {
            if (isDrawing)
                FinishDrawing();

            wasPressed = false;
            return;
        }

        bool pressed = false;
        float triggerValue = 0f;

        if (rightController.TryGetFeatureValue(
            CommonUsages.trigger,
            out triggerValue))
        {
            pressed = triggerValue > triggerThreshold;
        }
        else
        {
            rightController.TryGetFeatureValue(
                CommonUsages.triggerButton,
                out pressed
            );
        }

        // Trigger just pressed.
        if (pressed && !wasPressed)
        {
            Debug.Log("DRAW | Trigger PRESSED");
            BeginDrawing();
        }

        // Trigger held.
        if (pressed && isDrawing)
        {
            UpdateDrawing();
        }

        // Trigger released.
        if (!pressed && wasPressed)
        {
            Debug.Log("DRAW | Trigger RELEASED");
            FinishDrawing();
        }

        wasPressed = pressed;
    }

    private void BeginDrawing()
    {
        // Horizontal direction of the user's head.
        Vector3 normal = headCamera.forward;
        normal.y = 0f;

        if (normal.sqrMagnitude < 0.001f)
        {
            Debug.LogWarning(
                "DRAW | Invalid head direction"
            );
            return;
        }

        normal.Normalize();

        // First point is directly on controller ray.
        firstCorner =
            controllerRay.position +
            controllerRay.forward.normalized *
            drawingDistance;

        // Drawing plane passes through first corner.
        drawingPlane = new Plane(
            normal,
            firstCorner
        );

        // Quad faces the user.
        planeRotation =
            Quaternion.LookRotation(-normal);

        isDrawing = true;
        validRectangle = false;

        // Make the preview visible immediately.
        Transform preview = rectanglePreview.transform;

        preview.position = firstCorner;
        preview.rotation = planeRotation;
        preview.localScale = new Vector3(
            0.02f,
            0.02f,
            1f
        );

        rectanglePreview.SetActive(true);

        Debug.Log(
            "DRAW | Started at: " + firstCorner
        );
    }

    private void UpdateDrawing()
    {
        if (!GetRayPoint(out Vector3 secondCorner))
        {
            if (Time.frameCount % 60 == 0)
            {
                Debug.LogWarning(
                    "DRAW | Ray not intersecting plane"
                );
            }

            return;
        }

        // Convert movement into plane-local coordinates.
        Vector3 offset =
            Quaternion.Inverse(planeRotation) *
            (secondCorner - firstCorner);

        float width = Mathf.Abs(offset.x);
        float height = Mathf.Abs(offset.y);

        // Keep the preview visible while dragging.
        float displayWidth = Mathf.Max(width, 0.02f);
        float displayHeight = Mathf.Max(height, 0.02f);

        Vector3 localCenter = new Vector3(
            offset.x * 0.5f,
            offset.y * 0.5f,
            0f
        );

        Transform preview = rectanglePreview.transform;

        preview.position =
            firstCorner +
            planeRotation * localCenter;

        preview.rotation = planeRotation;

        preview.localScale = new Vector3(
            displayWidth,
            displayHeight,
            1f
        );

        validRectangle =
            width >= minSize &&
            height >= minSize;

        if (Time.frameCount % 60 == 0)
        {
            Debug.Log(
                "DRAW | Width: " +
                width.ToString("F2") +
                " Height: " +
                height.ToString("F2")
            );
        }
    }

    private void FinishDrawing()
    {
        if (!isDrawing)
            return;

        isDrawing = false;

        if (validRectangle)
        {
            Debug.Log(
                "DRAW | Rectangle completed. Size: " +
                rectanglePreview.transform.localScale
            );
        }
        else
        {
            rectanglePreview.SetActive(false);

            Debug.LogWarning(
                "DRAW | Rectangle too small or invalid"
            );
        }
    }


    private bool GetRayPoint(out Vector3 point)
    {
        Ray ray = new Ray(
            controllerRay.position,
            controllerRay.forward
        );

        if (drawingPlane.Raycast(ray, out float distance)
            && distance > 0f
            && distance <= maxRayDistance)
        {
            point = ray.GetPoint(distance);
            return true;
        }

        point = Vector3.zero;
        return false;
    }

}
