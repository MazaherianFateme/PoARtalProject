using UnityEngine;

public class RuntimeRoomBuilder : MonoBehaviour
{
    [Header("Room Parts")]
    public Transform floor;
    public Transform frontWall;
    public Transform leftWall;
    public Transform rightWall;
    public Transform backWall;
    public Transform ceiling;

    [Header("Boundary References")]
    public BoundaryManager boundaryManager;
    public Transform headCamera;

    [Header("Room Settings")]
    public float roomWidth = 2f;
    public float roomHeight = 3f;
    public float roomDepth = 2f;

    [Header("Thickness")]
    public float wallThickness = 0.05f;
    public float floorThickness = 0.2f;

    [Header("Boundary Settings")]
    public float boundaryMargin = 0.10f;
    public float minimumRoomSize = 0.8f;

    [Header("Fallback Settings")]
    public float fallbackWidth = 2f;
    public float fallbackDepth = 2f;
    public float fallbackFloorY = 0f;

    [Header("Runtime Status")]
    public bool roomGenerated;
    public bool usingFallback;

    public bool BuildDynamicRoom()
    {
        roomGenerated = false;

        if (!ValidateReferences())
            return false;

        Vector3[] points;

        if (boundaryManager.TryGetWorldBoundary(
            out points))
        {
            if (BuildFromBoundary(points))
                return true;

            Debug.LogWarning(
                "ROOM | No suitable rectangle found");

            return false;
        }

        BuildFallbackRoom();
        return roomGenerated;
    }

    private bool BuildFromBoundary(Vector3[] points)
    {
        if (points == null || points.Length < 3)
            return false;

        Vector2[] polygon = new Vector2[points.Length];

        float floorY = 0f;

        for (int i = 0; i < points.Length; i++)
        {
            polygon[i] = new Vector2(
                points[i].x,
                points[i].z);

            floorY += points[i].y;
        }

        floorY /= points.Length;

        Vector2 center = new Vector2(
            headCamera.position.x,
            headCamera.position.z);

        if (!IsInsidePolygon(center, polygon))
            return false;

        float bestArea = 0f;
        float bestWidth = 0f;
        float bestDepth = 0f;

        Quaternion bestRotation = Quaternion.identity;

        for (int i = 0; i < polygon.Length; i++)
        {
            Vector2 edge =
                polygon[(i + 1) % polygon.Length]
                - polygon[i];

            if (edge.sqrMagnitude < 0.0001f)
                continue;

            float angle = Mathf.Atan2(
                edge.x, edge.y) * Mathf.Rad2Deg;

            Quaternion rotation =
                Quaternion.Euler(0f, angle, 0f);

            Vector3 right3 = rotation * Vector3.right;
            Vector3 forward3 = rotation * Vector3.forward;

            Vector2 right = new Vector2(
                right3.x, right3.z);

            Vector2 forward = new Vector2(
                forward3.x, forward3.z);

            float maxHalfWidth = float.MaxValue;
            float maxHalfDepth = float.MaxValue;

            float minX = float.MaxValue;
            float maxX = float.MinValue;
            float minZ = float.MaxValue;
            float maxZ = float.MinValue;

            foreach (Vector2 point in polygon)
            {
                Vector2 offset = point - center;

                float x = Vector2.Dot(offset, right);
                float z = Vector2.Dot(offset, forward);

                minX = Mathf.Min(minX, x);
                maxX = Mathf.Max(maxX, x);
                minZ = Mathf.Min(minZ, z);
                maxZ = Mathf.Max(maxZ, z);
            }

            maxHalfWidth = Mathf.Min(-minX, maxX);
            maxHalfDepth = Mathf.Min(-minZ, maxZ);

            float padding =
                boundaryMargin + wallThickness / 2f;

            for (int w = 1; w <= 20; w++)
            {
                float halfWidth =
                    maxHalfWidth * w / 20f - padding;

                if (halfWidth * 2f < minimumRoomSize)
                    continue;

                for (int d = 1; d <= 20; d++)
                {
                    float halfDepth =
                        maxHalfDepth * d / 20f - padding;

                    if (halfDepth * 2f < minimumRoomSize)
                        continue;

                    float area =
                        halfWidth * halfDepth * 4f;

                    if (area <= bestArea)
                        continue;

                    if (!RectangleFits(
                        center,
                        right,
                        forward,
                        halfWidth + padding,
                        halfDepth + padding,
                        polygon))
                    {
                        continue;
                    }

                    bestArea = area;
                    bestWidth = halfWidth * 2f;
                    bestDepth = halfDepth * 2f;
                    bestRotation = rotation;
                }
            }
        }

        if (bestArea <= 0f)
            return false;

        roomWidth = bestWidth;
        roomDepth = bestDepth;

        Vector3 roomCenter = new Vector3(
            center.x,
            floorY,
            center.y);

        ApplyRoomGeometry(roomCenter, bestRotation);

        usingFallback = false;
        roomGenerated = true;

        Debug.Log(
            $"ROOM | Boundary Room: " +
            $"{roomWidth:F2} x " +
            $"{roomHeight:F2} x " +
            $"{roomDepth:F2} m");

        return true;
    }

    private bool RectangleFits(
        Vector2 center,
        Vector2 right,
        Vector2 forward,
        float halfWidth,
        float halfDepth,
        Vector2[] polygon)
    {
        Vector2[] corners =
        {
            center - right * halfWidth
                   - forward * halfDepth,

            center + right * halfWidth
                   - forward * halfDepth,

            center + right * halfWidth
                   + forward * halfDepth,

            center - right * halfWidth
                   + forward * halfDepth
        };

        foreach (Vector2 corner in corners)
        {
            if (!IsInsidePolygon(corner, polygon))
                return false;
        }

        for (int i = 0; i < 4; i++)
        {
            Vector2 a = corners[i];
            Vector2 b = corners[(i + 1) % 4];

            for (int j = 0; j < polygon.Length; j++)
            {
                Vector2 c = polygon[j];
                Vector2 d =
                    polygon[(j + 1) % polygon.Length];

                if (SegmentsIntersect(a, b, c, d))
                    return false;
            }
        }

        return true;
    }

    private bool IsInsidePolygon(
        Vector2 point,
        Vector2[] polygon)
    {
        bool inside = false;

        for (int i = 0, j = polygon.Length - 1;
             i < polygon.Length;
             j = i++)
        {
            Vector2 a = polygon[i];
            Vector2 b = polygon[j];

            if ((a.y > point.y) != (b.y > point.y))
            {
                float x = (b.x - a.x)
                    * (point.y - a.y)
                    / (b.y - a.y) + a.x;

                if (point.x < x)
                    inside = !inside;
            }
        }

        return inside;
    }

    private float Cross(Vector2 a, Vector2 b)
    {
        return a.x * b.y - a.y * b.x;
    }

    private bool OnSegment(
        Vector2 a, Vector2 b, Vector2 p)
    {
        const float epsilon = 0.00001f;

        return
            Mathf.Abs(Cross(b - a, p - a)) < epsilon &&
            Vector2.Dot(p - a, p - b) <= epsilon;
    }

    private bool SegmentsIntersect(
        Vector2 a,
        Vector2 b,
        Vector2 c,
        Vector2 d)
    {
        float c1 = Cross(b - a, c - a);
        float c2 = Cross(b - a, d - a);
        float c3 = Cross(d - c, a - c);
        float c4 = Cross(d - c, b - c);

        if (OnSegment(a, b, c) ||
            OnSegment(a, b, d) ||
            OnSegment(c, d, a) ||
            OnSegment(c, d, b))
        {
            return true;
        }

        return
            ((c1 > 0f && c2 < 0f) ||
             (c1 < 0f && c2 > 0f)) &&
            ((c3 > 0f && c4 < 0f) ||
             (c3 < 0f && c4 > 0f));
    }

    private void BuildFallbackRoom()
    {
        roomWidth = fallbackWidth;
        roomDepth = fallbackDepth;

        Vector3 center = headCamera.position;
        center.y = fallbackFloorY;

        Quaternion rotation = Quaternion.Euler(
            0f,
            headCamera.eulerAngles.y,
            0f);

        ApplyRoomGeometry(center, rotation);

        usingFallback = true;
        roomGenerated = true;

        Debug.LogWarning(
            "ROOM | Using visual fallback room");
    }

    private void ApplyRoomGeometry(
        Vector3 center,
        Quaternion rotation)
    {
        transform.SetPositionAndRotation(
            center, rotation);

        float halfWidth = roomWidth / 2f;
        float halfDepth = roomDepth / 2f;
        float halfHeight = roomHeight / 2f;

        SetPart(
            floor,
            new Vector3(0, -floorThickness / 2f, 0),
            new Vector3(
                roomWidth + wallThickness,
                floorThickness,
                roomDepth + wallThickness));

        SetPart(
            frontWall,
            new Vector3(0, halfHeight, halfDepth),
            new Vector3(
                roomWidth + wallThickness,
                roomHeight,
                wallThickness));

        SetPart(
            backWall,
            new Vector3(0, halfHeight, -halfDepth),
            new Vector3(
                roomWidth + wallThickness,
                roomHeight,
                wallThickness));

        SetPart(
            leftWall,
            new Vector3(-halfWidth, halfHeight, 0),
            new Vector3(
                wallThickness,
                roomHeight,
                roomDepth + wallThickness));

        SetPart(
            rightWall,
            new Vector3(halfWidth, halfHeight, 0),
            new Vector3(
                wallThickness,
                roomHeight,
                roomDepth + wallThickness));

        SetPart(
            ceiling,
            new Vector3(
                0,
                roomHeight + wallThickness / 2f,
                0),
            new Vector3(
                roomWidth + wallThickness,
                wallThickness,
                roomDepth + wallThickness));
    }

    private void SetPart(
        Transform part,
        Vector3 position,
        Vector3 scale)
    {
        part.localPosition = position;
        part.localRotation = Quaternion.identity;
        part.localScale = scale;

        part.gameObject.SetActive(true);
    }

    private bool ValidateReferences()
    {
        if (floor == null ||
            frontWall == null ||
            leftWall == null ||
            rightWall == null ||
            backWall == null ||
            ceiling == null ||
            boundaryManager == null ||
            headCamera == null)
        {
            Debug.LogError(
                "ROOM | Missing references");

            return false;
        }

        return true;
    }

    // Temporary compatibility with the old manager.
    public bool BuildRoom(
        Transform opening,
        Transform camera,
        float floorY)
    {
        Debug.LogWarning(
            "ROOM | Legacy room builder disabled");

        return false;
    }
}