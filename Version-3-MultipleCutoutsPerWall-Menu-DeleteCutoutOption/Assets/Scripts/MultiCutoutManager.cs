using System.Collections.Generic;
using UnityEngine;

public class MultiCutoutManager : MonoBehaviour
{
    [Header("Room Walls")]
    public Transform frontWall;
    public Transform leftWall;
    public Transform rightWall;
    public Transform backWall;

    [Header("Generated Geometry")]
    public Transform generatedWalls;

    [Header("Runtime Status")]
    public bool initialized;
    public int totalCutouts;
    public int frontWallCutouts;
    public int leftWallCutouts;
    public int rightWallCutouts;
    public int backWallCutouts;

    public class WallData
    {
        public Transform originalWall;

        public Vector3 center;
        public Vector3 normal;
        public Vector3 right;

        public float width;
        public float height;
        public float thickness;

        public Material originalMaterial;

        public GameObject generatedRoot;

        public List<Rect> cutouts =
            new List<Rect>();
    }

    private readonly Dictionary<Transform, WallData>
        walls = new Dictionary<Transform, WallData>();

    public bool Initialize()
    {
        if (initialized)
            return true;

        if (frontWall == null ||
            leftWall == null ||
            rightWall == null ||
            backWall == null ||
            generatedWalls == null)
        {
            Debug.LogError(
                "MULTI CUTOUT | Missing references");

            return false;
        }

        walls.Clear();

        if (!RegisterWall(frontWall) ||
            !RegisterWall(leftWall) ||
            !RegisterWall(rightWall) ||
            !RegisterWall(backWall))
        {
            walls.Clear();
            return false;
        }

        initialized = true;

        UpdateCutoutCounts();

        Debug.Log(
            "MULTI CUTOUT | Four walls initialized");

        return true;
    }

    private bool RegisterWall(Transform wall)
    {
        BoxCollider box =
            wall.GetComponent<BoxCollider>();

        Renderer renderer =
            wall.GetComponent<Renderer>();

        if (box == null ||
            renderer == null ||
            renderer.sharedMaterial == null)
        {
            Debug.LogError(
                "MULTI CUTOUT | Invalid wall: " +
                wall.name);

            return false;
        }

        Vector3 scale = wall.lossyScale;

        float sizeX = Mathf.Abs(
            box.size.x * scale.x);

        float sizeY = Mathf.Abs(
            box.size.y * scale.y);

        float sizeZ = Mathf.Abs(
            box.size.z * scale.z);

        Vector3 center =
            wall.TransformPoint(box.center);

        bool thinAlongX = sizeX < sizeZ;

        Vector3 normal = thinAlongX
            ? wall.right
            : wall.forward;

        Vector3 roomCenter =
            generatedWalls.position;

        if (Vector3.Dot(
                normal,
                roomCenter - center) < 0f)
        {
            normal = -normal;
        }

        WallData data = new WallData();

        data.originalWall = wall;
        data.center = center;
        data.normal = normal.normalized;

        data.right = Vector3.Cross(
            Vector3.up,
            data.normal).normalized;

        data.width = thinAlongX
            ? sizeZ
            : sizeX;

        data.height = sizeY;

        data.thickness = thinAlongX
            ? sizeX
            : sizeZ;

        data.originalMaterial =
            renderer.sharedMaterial;

        walls.Add(wall, data);

        Debug.Log(
            "MULTI CUTOUT | Registered: " +
            wall.name);

        return true;
    }

    public bool AddCutout(
        DoorRectangleDrawer drawer)
    {
        if (!initialized ||
            drawer == null ||
            !drawer.HasRectangle)
        {
            return false;
        }

        if (!walls.TryGetValue(
                drawer.SelectedWall,
                out WallData data))
        {
            Debug.LogWarning(
                "MULTI CUTOUT | Unknown wall");

            return false;
        }

        Vector2 min = drawer.RectangleMin;
        Vector2 max = drawer.RectangleMax;

        if (Vector3.Dot(
                drawer.SurfaceRight,
                data.right) < 0f)
        {
            float oldMinX = min.x;

            min.x = -max.x;
            max.x = -oldMinX;
        }

        float xMin = Mathf.Clamp(
            min.x,
            -data.width / 2f,
            data.width / 2f);

        float xMax = Mathf.Clamp(
            max.x,
            -data.width / 2f,
            data.width / 2f);

        float yMin = Mathf.Clamp(
            min.y,
            -data.height / 2f,
            data.height / 2f);

        float yMax = Mathf.Clamp(
            max.y,
            -data.height / 2f,
            data.height / 2f);

        if (xMax - xMin < 0.05f ||
            yMax - yMin < 0.05f)
        {
            return false;
        }

        Rect cutout = Rect.MinMaxRect(
            xMin,
            yMin,
            xMax,
            yMax);

        data.cutouts.Add(cutout);

        UpdateCutoutCounts();

        Debug.Log(
            $"MULTI CUTOUT | Added to " +
            $"{data.originalWall.name}. " +
            $"Total: {totalCutouts}");

        return true;
    }


    public bool RemoveCutoutAtRay(
    Ray ray,
    float maxDistance = 10f)
    {
        if (!initialized || totalCutouts == 0)
            return false;

        WallData targetWall = null;

        Vector2 targetPoint = Vector2.zero;

        float closestDistance = maxDistance;

        foreach (WallData data in walls.Values)
        {
            if (Vector3.Dot(
                    ray.direction,
                    data.normal) >= -0.0001f)
            {
                continue;
            }

            Vector3 surfaceCenter =
                data.center +
                data.normal *
                (data.thickness * 0.5f);

            Plane wallPlane = new Plane(
                data.normal,
                surfaceCenter);

            if (!wallPlane.Raycast(
                    ray,
                    out float distance))
            {
                continue;
            }

            if (distance <= 0f ||
                distance >= closestDistance)
            {
                continue;
            }

            Vector3 hitPoint =
                ray.GetPoint(distance);

            Vector3 offset =
                hitPoint - surfaceCenter;

            Vector2 localPoint = new Vector2(
                Vector3.Dot(offset, data.right),
                Vector3.Dot(offset, Vector3.up));

            if (Mathf.Abs(localPoint.x) >
                    data.width * 0.5f ||
                Mathf.Abs(localPoint.y) >
                    data.height * 0.5f)
            {
                continue;
            }

            closestDistance = distance;
            targetWall = data;
            targetPoint = localPoint;
        }

        if (targetWall == null)
            return false;

        if (Physics.Raycast(
                ray,
                out RaycastHit hit,
                closestDistance - 0.001f,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        for (int i = targetWall.cutouts.Count - 1;
             i >= 0;
             i--)
        {
            if (!targetWall.cutouts[i].Contains(
                    targetPoint))
            {
                continue;
            }

            targetWall.cutouts.RemoveAt(i);

            UpdateCutoutCounts();

            RebuildWall(targetWall);

            ShowGeneratedWalls();

            Debug.Log(
                $"MULTI CUTOUT | Removed from " +
                $"{targetWall.originalWall.name}. " +
                $"Remaining: {totalCutouts}");

            return true;
        }

        return false;
    }

    public bool RebuildAllWalls()
    {
        if (!initialized)
            return false;

        foreach (WallData data in walls.Values)
        {
            RebuildWall(data);
        }

        Debug.Log(
            "MULTI CUTOUT | All walls rebuilt");

        return true;
    }

    private void RebuildWall(WallData data)
    {
        if (data.generatedRoot != null)
        {
            data.generatedRoot.SetActive(false);
            Destroy(data.generatedRoot);
            data.generatedRoot = null;
        }

        if (data.cutouts.Count == 0)
        {
            data.originalWall.gameObject.SetActive(true);
            return;
        }

        GameObject root = new GameObject(
            data.originalWall.name + "_Generated");

        root.transform.SetParent(
            generatedWalls,
            false);

        root.transform.SetPositionAndRotation(
            data.center,
            Quaternion.LookRotation(
                data.normal,
                Vector3.up));

        root.transform.localScale = Vector3.one;

        root.layer = 0;

        data.generatedRoot = root;

        List<float> xCoordinates =
            new List<float>();

        List<float> yCoordinates =
            new List<float>();

        xCoordinates.Add(-data.width / 2f);
        xCoordinates.Add(data.width / 2f);

        yCoordinates.Add(-data.height / 2f);
        yCoordinates.Add(data.height / 2f);

        foreach (Rect cutout in data.cutouts)
        {
            xCoordinates.Add(cutout.xMin);
            xCoordinates.Add(cutout.xMax);

            yCoordinates.Add(cutout.yMin);
            yCoordinates.Add(cutout.yMax);
        }

        xCoordinates.Sort();
        yCoordinates.Sort();

        int partIndex = 0;

        for (int x = 0;
             x < xCoordinates.Count - 1;
             x++)
        {
            for (int y = 0;
                 y < yCoordinates.Count - 1;
                 y++)
            {
                float xMin = xCoordinates[x];
                float xMax = xCoordinates[x + 1];

                float yMin = yCoordinates[y];
                float yMax = yCoordinates[y + 1];

                float width = xMax - xMin;
                float height = yMax - yMin;

                if (width <= 0.00001f ||
                    height <= 0.00001f)
                {
                    continue;
                }

                Vector2 center = new Vector2(
                    (xMin + xMax) / 2f,
                    (yMin + yMax) / 2f);

                if (IsInsideCutout(center, data))
                    continue;

                CreateWallPart(
                    data,
                    center,
                    width,
                    height,
                    partIndex);

                partIndex++;
            }
        }

        data.originalWall.gameObject.SetActive(false);

        Debug.Log(
            $"MULTI CUTOUT | " +
            $"{data.originalWall.name}: " +
            $"{data.cutouts.Count} cutouts, " +
            $"{partIndex} wall parts");
    }

    private bool IsInsideCutout(
        Vector2 point,
        WallData data)
    {
        foreach (Rect cutout in data.cutouts)
        {
            if (cutout.Contains(point))
                return true;
        }

        return false;
    }

    private void CreateWallPart(
        WallData data,
        Vector2 center,
        float width,
        float height,
        int index)
    {
        GameObject part =
            GameObject.CreatePrimitive(
                PrimitiveType.Cube);

        part.name =
            $"WallPart_{index:D3}";

        part.transform.SetParent(
            data.generatedRoot.transform,
            false);

        part.transform.localPosition =
            new Vector3(
                center.x,
                center.y,
                0f);

        part.transform.localRotation =
            Quaternion.identity;

        part.transform.localScale =
            new Vector3(
                width,
                height,
                data.thickness);

        part.layer = 0;

        Renderer renderer =
            part.GetComponent<Renderer>();

        renderer.sharedMaterial =
            data.originalMaterial;
    }


    public void ShowOriginalWalls()
    {
        if (!initialized)
            return;

        foreach (WallData data in walls.Values)
        {
            if (data.generatedRoot != null)
            {
                data.generatedRoot.SetActive(false);
            }

            data.originalWall.gameObject.SetActive(true);
        }

        Debug.Log(
            "MULTI CUTOUT | Original walls visible");
    }

    public void ShowGeneratedWalls()
    {
        if (!initialized)
            return;

        foreach (WallData data in walls.Values)
        {
            bool hasGeneratedWall =
                data.cutouts.Count > 0 &&
                data.generatedRoot != null;

            data.originalWall.gameObject.SetActive(
                !hasGeneratedWall);

            if (data.generatedRoot != null)
            {
                data.generatedRoot.SetActive(
                    hasGeneratedWall);
            }
        }

        Debug.Log(
            "MULTI CUTOUT | Generated walls visible");
    }
    private int GetCutoutCount(Transform wall)
    {
        if (wall != null &&
            walls.TryGetValue(
                wall,
                out WallData data))
        {
            return data.cutouts.Count;
        }

        return 0;
    }

    private void UpdateCutoutCounts()
    {
        frontWallCutouts =
            GetCutoutCount(frontWall);

        leftWallCutouts =
            GetCutoutCount(leftWall);

        rightWallCutouts =
            GetCutoutCount(rightWall);

        backWallCutouts =
            GetCutoutCount(backWall);

        totalCutouts =
            frontWallCutouts +
            leftWallCutouts +
            rightWallCutouts +
            backWallCutouts;
    }
}