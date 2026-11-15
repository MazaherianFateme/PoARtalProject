
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class DoorPortalDrawer : MonoBehaviour
{
    [Header("References")]
    public Transform controllerRay;
    public Transform headCamera;
    public Transform doorPortal;
    public InputActionProperty triggerAction;

    [Header("Drawing Settings")]
    public float drawingDistance = 2f;

    private Plane drawingPlane;
    private Vector3 firstCorner;
    private Quaternion portalRotation;

    private bool drawing;
    private bool lastPressed;

    // Runs automatically when the application starts.
    private void Start()
    {
        Debug.Log("PORTAL TEST | Script started");

        if (doorPortal == null)
        {
            Debug.LogError(
                "PORTAL TEST | DoorPortal is NULL"
            );
            return;
        }

        StartCoroutine(TestPortalScale());
    }

    // Automatically changes the portal width.
    private IEnumerator TestPortalScale()
    {
        Vector3 originalScale = doorPortal.localScale;

        Debug.Log("PORTAL TEST | Starting scale test");

        for (int i = 0; i < 5; i++)
        {
            float newWidth = 0.5f + i * 0.3f;

            doorPortal.localScale = new Vector3(
                newWidth,
                1.5f,
                1f
            );

            Debug.Log(
                "PORTAL TEST | Scale changed to: " +
                doorPortal.localScale
            );

            yield return new WaitForSeconds(1f);
        }

        doorPortal.localScale = originalScale;

        Debug.Log("PORTAL TEST | Finished");
    }

    private void Update()
    {
        if (controllerRay == null ||
            headCamera == null ||
            doorPortal == null ||
            triggerAction.action == null)
        {
            return;
        }

        float triggerValue =
            triggerAction.action.ReadValue<float>();

        bool pressed = triggerValue > 0.7f;

        if (Time.frameCount % 90 == 0)
        {
            Debug.Log(
                "PORTAL DEBUG | " +
                "Action Enabled: " +
                triggerAction.action.enabled +
                " | Trigger Value: " +
                triggerValue
            );
        }

        bool justPressed = pressed && !lastPressed;
        bool justReleased = !pressed && lastPressed;

        lastPressed = pressed;

        if (justPressed)
        {
            Debug.Log("PORTAL TRIGGER PRESSED");

            Vector3 normal = headCamera.forward;
            normal.y = 0f;

            if (normal.sqrMagnitude < 0.001f)
                return;

            normal.Normalize();

            Vector3 planeCenter =
                headCamera.position +
                normal * drawingDistance;

            drawingPlane = new Plane(
                normal,
                planeCenter
            );

            portalRotation =
                Quaternion.LookRotation(-normal);

            if (GetRayPoint(out firstCorner))
            {
                drawing = true;

                Debug.Log(
                    "PORTAL DEBUG | Drawing START"
                );
            }
            else
            {
                Debug.Log(
                    "PORTAL DEBUG | Ray missed drawing plane"
                );
            }
        }

        if (drawing && pressed)
        {
            if (GetRayPoint(out Vector3 secondCorner))
            {
                UpdatePortal(secondCorner);
            }
        }

        if (drawing && justReleased)
        {
            drawing = false;

            Debug.Log(
                "PORTAL DEBUG | Drawing END"
            );
        }
    }

    private bool GetRayPoint(out Vector3 point)
    {
        Ray ray = new Ray(
            controllerRay.position,
            controllerRay.forward
        );

        if (drawingPlane.Raycast(
            ray,
            out float distance
        ) && distance > 0f)
        {
            point = ray.GetPoint(distance);
            return true;
        }

        point = Vector3.zero;
        return false;
    }

    private void UpdatePortal(Vector3 secondCorner)
    {
        Vector3 localOffset =
            Quaternion.Inverse(portalRotation) *
            (secondCorner - firstCorner);

        float width = Mathf.Max(
            0.01f,
            Mathf.Abs(localOffset.x)
        );

        float height = Mathf.Max(
            0.01f,
            Mathf.Abs(localOffset.y)
        );

        Vector3 center =
            firstCorner +
            portalRotation *
            new Vector3(
                localOffset.x * 0.5f,
                localOffset.y * 0.5f,
                0f
            );

        doorPortal.position = center;
        doorPortal.rotation = portalRotation;

        doorPortal.localScale = new Vector3(
            width,
            height,
            1f
        );

        if (Time.frameCount % 30 == 0)
        {
            Debug.Log(
                "PORTAL SIZE | Width: " +
                width.ToString("F2") +
                " | Height: " +
                height.ToString("F2")
            );
        }
    }
}
