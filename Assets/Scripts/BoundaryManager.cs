
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

[RequireComponent(typeof(LineRenderer))]
public class BoundaryManager : MonoBehaviour
{
    [Header("References")]
    public Transform trackingOrigin;
    public LineRenderer boundaryLine;

    [Header("Debug Settings")]
    public bool showBoundary = true;
    public float lineHeight = 0.03f;
    public float refreshInterval = 2f;

    [Header("Boundary Data - Runtime")]
    public bool boundaryAvailable;
    public int pointCount;
    public float boundaryWidth;
    public float boundaryDepth;
    public Vector3 boundaryCenter;

    private float nextRefreshTime;

    private readonly List<XRInputSubsystem> subsystems =
        new List<XRInputSubsystem>();

    private readonly List<Vector3> boundaryPoints =
        new List<Vector3>();

    private void Start()
    {
        if (boundaryLine == null)
            boundaryLine = GetComponent<LineRenderer>();

        boundaryLine.useWorldSpace = true;
        boundaryLine.loop = true;
        boundaryLine.startWidth = 0.025f;
        boundaryLine.endWidth = 0.025f;
        boundaryLine.startColor = Color.green;
        boundaryLine.endColor = Color.green;
        boundaryLine.positionCount = 0;
        boundaryLine.enabled = false;
    }

    private void Update()
    {
        if (Time.unscaledTime < nextRefreshTime)
            return;

        nextRefreshTime =
            Time.unscaledTime + refreshInterval;

        ReadBoundary();
    }

    public void ReadBoundary()
    {
        if (trackingOrigin == null)
        {
            Debug.LogWarning(
                "BOUNDARY | Missing Tracking Origin"
            );

            ClearBoundary();
            return;
        }

        subsystems.Clear();

        SubsystemManager.GetSubsystems(subsystems);

        foreach (XRInputSubsystem subsystem in subsystems)
        {
            if (!subsystem.running)
                continue;

            boundaryPoints.Clear();

            bool success =
                subsystem.TryGetBoundaryPoints(
                    boundaryPoints
                );

            if (success && boundaryPoints.Count >= 3)
            {
                boundaryAvailable = true;
                pointCount = boundaryPoints.Count;

                CalculateBounds();
                DrawBoundary();

                Debug.Log(
                    $"BOUNDARY | Available: {pointCount} points"
                );

                Debug.Log(
                    $"BOUNDARY | Width: {boundaryWidth:F2} m"
                );

                Debug.Log(
                    $"BOUNDARY | Depth: {boundaryDepth:F2} m"
                );

                Debug.Log(
                    $"BOUNDARY | Center: {boundaryCenter}"
                );

                Debug.Log(
                    "BOUNDARY | Tracking Mode: " +
                    subsystem.GetTrackingOriginMode()
                );

                return;
            }
        }

        ClearBoundary();

        Debug.LogWarning(
            "BOUNDARY | No boundary data available"
        );
    }

    private void CalculateBounds()
    {
        Bounds bounds = new Bounds(
            boundaryPoints[0],
            Vector3.zero
        );

        foreach (Vector3 point in boundaryPoints)
        {
            bounds.Encapsulate(point);
        }

        boundaryWidth = bounds.size.x;
        boundaryDepth = bounds.size.z;

        boundaryCenter =
            trackingOrigin.TransformPoint(bounds.center);
    }

    private void DrawBoundary()
    {
        boundaryLine.enabled = showBoundary;

        boundaryLine.positionCount =
            boundaryPoints.Count;

        for (int i = 0; i < boundaryPoints.Count; i++)
        {
            Vector3 point = boundaryPoints[i];

            Vector3 worldPoint =
                trackingOrigin.TransformPoint(point);

            worldPoint.y += lineHeight;

            boundaryLine.SetPosition(i, worldPoint);
        }
    }

    private void ClearBoundary()
    {
        boundaryAvailable = false;
        pointCount = 0;
        boundaryWidth = 0f;
        boundaryDepth = 0f;
        boundaryCenter = Vector3.zero;

        boundaryPoints.Clear();

        boundaryLine.positionCount = 0;
        boundaryLine.enabled = false;
    }

    public bool TryGetWorldBoundary(
    out Vector3[] worldPoints)
    {
        worldPoints = new Vector3[0];

        if (!boundaryAvailable ||
            trackingOrigin == null ||
            boundaryPoints.Count < 3)
        {
            return false;
        }

        worldPoints = new Vector3[boundaryPoints.Count];

        for (int i = 0; i < boundaryPoints.Count; i++)
        {
            worldPoints[i] =
                trackingOrigin.TransformPoint(
                    boundaryPoints[i]
                );
        }

        return true;
    }
}
