
using UnityEngine;
using UnityEngine.InputSystem;

public class CutoutRayDetector : MonoBehaviour
{
    [Header("Ray Settings")]
    [SerializeField] private float maxDistance = 10f;
    [SerializeField] private LayerMask cutoutSurface;
    [SerializeField] private InputActionReference triggerInput;

    [Header("Cutout Settings")]
    [SerializeField] private Transform selectionWall;
    [SerializeField] private Transform cutoutPreview;
    [SerializeField] private float surfaceOffset = 0.02f;

    private bool isSelecting;
    private Vector3 startPoint;
    private Vector3 currentPoint;

    void Start()
    {
        if (cutoutPreview != null)
            cutoutPreview.gameObject.SetActive(false);
    }

    void Update()
    {
        if (triggerInput == null ||
            triggerInput.action == null ||
            selectionWall == null ||
            cutoutPreview == null)
            return;

        Ray ray = new Ray(transform.position, transform.forward);

        bool hasHit = Physics.Raycast(
            ray,
            out RaycastHit hit,
            maxDistance,
            cutoutSurface
        );

        if (hasHit && hit.transform == selectionWall)
        {
            Debug.DrawLine(ray.origin, hit.point, Color.green);
        }
        else
        {
            hasHit = false;
        }

        InputAction trigger = triggerInput.action;

        // 1. Start selection
        if (trigger.WasPressedThisFrame() && hasHit)
        {
            isSelecting = true;
            startPoint = selectionWall.InverseTransformPoint(hit.point);
            currentPoint = startPoint;

            cutoutPreview.gameObject.SetActive(true);

            UpdateRectangle();

            Debug.Log("Selection START");
        }

        // 2. Update rectangle while dragging
        if (isSelecting && trigger.IsPressed() && hasHit)
        {
            currentPoint = selectionWall.InverseTransformPoint(hit.point);
            UpdateRectangle();
        }

        // 3. Finish selection
        if (isSelecting && trigger.WasReleasedThisFrame())
        {
            isSelecting = false;
            UpdateRectangle();

            Debug.Log("Selection END - Rectangle created!");
        }
    }

    void UpdateRectangle()
    {
        float minX = Mathf.Min(startPoint.x, currentPoint.x);
        float maxX = Mathf.Max(startPoint.x, currentPoint.x);

        float minY = Mathf.Min(startPoint.y, currentPoint.y);
        float maxY = Mathf.Max(startPoint.y, currentPoint.y);

        float centerX = (minX + maxX) / 2f;
        float centerY = (minY + maxY) / 2f;

        float width = Mathf.Max(
            (maxX - minX) * Mathf.Abs(selectionWall.lossyScale.x),
            0.01f
        );

        float height = Mathf.Max(
            (maxY - minY) * Mathf.Abs(selectionWall.lossyScale.y),
            0.01f
        );

        // Front face of the cube wall is at local Z = -0.5.
        Vector3 center = selectionWall.TransformPoint(
            new Vector3(centerX, centerY, -0.5f)
        );

        cutoutPreview.position =
            center - selectionWall.forward * surfaceOffset;


        cutoutPreview.rotation =
            Quaternion.LookRotation(selectionWall.forward,
                                    selectionWall.up);


        cutoutPreview.localScale =
            new Vector3(width, height, 1f);
    }
}
