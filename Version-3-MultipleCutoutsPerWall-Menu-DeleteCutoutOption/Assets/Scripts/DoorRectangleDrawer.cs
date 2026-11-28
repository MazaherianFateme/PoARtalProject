using UnityEngine;
using UnityEngine.XR;

public class DoorRectangleDrawer : MonoBehaviour
{
    [Header("References")]
    public Transform controllerRay;
    public Transform headCamera;
    public GameObject rectanglePreview;

    [Header("Drawing Settings")]
    public LayerMask drawableWallLayer;
    public float minSize = 0.05f;
    public float triggerThreshold = 0.7f;
    public float maxRayDistance = 10f;
    public float surfaceOffset = 0.005f;

    [Header("Runtime Status")]
    public bool isDrawing;
    public bool validRectangle;
    public Transform selectedWall;
    public float rectangleWidth;
    public float rectangleHeight;

    private bool wasPressed;

    private Plane drawingPlane;
    private Vector3 surfaceCenter;
    private Vector3 surfaceNormal;
    private Vector3 surfaceRight;
    private Vector3 surfaceUp;

    private float wallWidth;
    private float wallHeight;

    private Vector2 firstCorner;
    private Vector2 secondCorner;

    public bool HasRectangle =>
        validRectangle && !isDrawing;

    public Transform SelectedWall => selectedWall;

    public Vector2 RectangleMin =>
        Vector2.Min(firstCorner, secondCorner);

    public Vector2 RectangleMax =>
        Vector2.Max(firstCorner, secondCorner);

    public Vector3 SurfaceCenter => surfaceCenter;
    public Vector3 SurfaceNormal => surfaceNormal;
    public Vector3 SurfaceRight => surfaceRight;

    private void Update()
    {
        InputDevice controller =
            InputDevices.GetDeviceAtXRNode(
                XRNode.RightHand);

        if (!controller.isValid)
        {
            if (isDrawing)
                ClearSelection();

            wasPressed = false;
            return;
        }

        bool pressed = false;

        if (controller.TryGetFeatureValue(
            CommonUsages.trigger,
            out float triggerValue))
        {
            pressed =
                triggerValue >= triggerThreshold;
        }
        else
        {
            controller.TryGetFeatureValue(
                CommonUsages.triggerButton,
                out pressed);
        }

        if (pressed && !wasPressed)
        {
            BeginDrawing();
        }
        else if (pressed && isDrawing)
        {
            UpdateDrawing();
        }
        else if (!pressed && wasPressed && isDrawing)
        {
            FinishDrawing();
        }

        wasPressed = pressed;
    }

    private void BeginDrawing()
    {
        if (controllerRay == null ||
            headCamera == null ||
            rectanglePreview == null)
        {
            Debug.LogError(
                "DRAW | Missing references");

            return;
        }

        Ray ray = new Ray(
            controllerRay.position,
            controllerRay.forward);

        if (!Physics.Raycast(
            ray,
            out RaycastHit hit,
            maxRayDistance,
            drawableWallLayer,
            QueryTriggerInteraction.Ignore))
        {
            Debug.Log("DRAW | No wall selected");
            return;
        }

        BoxCollider wallCollider =
            hit.collider as BoxCollider;

        if (wallCollider == null)
            return;

        Vector3 normal = hit.normal.normalized;

        // Ignore top and bottom faces
        if (Mathf.Abs(Vector3.Dot(
            normal, Vector3.up)) > 0.1f)
        {
            return;
        }

        Transform wall = wallCollider.transform;

        Vector3 size = wallCollider.size;
        Vector3 scale = wall.lossyScale;

        float sizeX = Mathf.Abs(size.x * scale.x);
        float sizeY = Mathf.Abs(size.y * scale.y);
        float sizeZ = Mathf.Abs(size.z * scale.z);

        bool thinAlongX = sizeX < sizeZ;

        Vector3 expectedNormal = thinAlongX
            ? wall.right
            : wall.forward;

        // Ignore narrow side faces
        if (Mathf.Abs(Vector3.Dot(
            normal, expectedNormal)) < 0.95f)
        {
            return;
        }

        // Only accept the face toward the user
        if (Vector3.Dot(
            normal,
            headCamera.position - hit.point) <= 0f)
        {
            return;
        }

        ClearSelection();

        selectedWall = wall;

        surfaceNormal = normal;
        surfaceUp = Vector3.up;

        surfaceRight = Vector3.Cross(
            surfaceUp,
            surfaceNormal).normalized;

        wallWidth = thinAlongX ? sizeZ : sizeX;
        wallHeight = sizeY;

        Vector3 wallCenter =
            wall.TransformPoint(wallCollider.center);

        surfaceCenter = wallCenter +
            surfaceNormal * Vector3.Dot(
                hit.point - wallCenter,
                surfaceNormal);

        drawingPlane = new Plane(
            surfaceNormal,
            surfaceCenter);

        firstCorner = ClampToWall(
            WorldToSurface(hit.point));

        secondCorner = firstCorner;

        isDrawing = true;
        validRectangle = false;

        rectanglePreview.SetActive(true);

        UpdatePreview();

        Debug.Log(
            "DRAW | Selected wall: " +
            selectedWall.name);
    }

    private void UpdateDrawing()
    {
        Ray ray = new Ray(
            controllerRay.position,
            controllerRay.forward);

        if (!drawingPlane.Raycast(
            ray, out float distance))
        {
            return;
        }

        if (distance <= 0f ||
            distance > maxRayDistance)
        {
            return;
        }

        Vector3 point = ray.GetPoint(distance);

        secondCorner = ClampToWall(
            WorldToSurface(point));

        UpdatePreview();
    }

    private Vector2 WorldToSurface(Vector3 point)
    {
        Vector3 offset = point - surfaceCenter;

        return new Vector2(
            Vector3.Dot(offset, surfaceRight),
            Vector3.Dot(offset, surfaceUp));
    }

    private Vector2 ClampToWall(Vector2 point)
    {
        return new Vector2(
            Mathf.Clamp(
                point.x,
                -wallWidth / 2f,
                wallWidth / 2f),

            Mathf.Clamp(
                point.y,
                -wallHeight / 2f,
                wallHeight / 2f));
    }

    private void UpdatePreview()
    {
        Vector2 min = RectangleMin;
        Vector2 max = RectangleMax;

        rectangleWidth = max.x - min.x;
        rectangleHeight = max.y - min.y;

        Vector2 center = (min + max) / 2f;

        Vector3 worldCenter =
            surfaceCenter +
            surfaceRight * center.x +
            surfaceUp * center.y +
            surfaceNormal * surfaceOffset;

        rectanglePreview.transform.position =
            worldCenter;

        rectanglePreview.transform.rotation =
            Quaternion.LookRotation(
                surfaceNormal,
                surfaceUp);

        rectanglePreview.transform.localScale =
            new Vector3(
                Mathf.Max(rectangleWidth, 0.002f),
                Mathf.Max(rectangleHeight, 0.002f),
                1f);

        validRectangle =
            rectangleWidth >= minSize &&
            rectangleHeight >= minSize;
    }

    private void FinishDrawing()
    {
        isDrawing = false;

        if (!validRectangle)
        {
            ClearSelection();
            return;
        }

        Debug.Log(
            $"DRAW | Rectangle ready on " +
            $"{selectedWall.name}: " +
            $"{rectangleWidth:F2} x " +
            $"{rectangleHeight:F2} m");
    }

    public void ClearSelection()
    {
        isDrawing = false;
        validRectangle = false;

        selectedWall = null;

        rectangleWidth = 0f;
        rectangleHeight = 0f;

        firstCorner = Vector2.zero;
        secondCorner = Vector2.zero;

        if (rectanglePreview != null)
            rectanglePreview.SetActive(false);
    }

    private void OnDisable()
    {
        ClearSelection();
        wasPressed = false;
    }
}