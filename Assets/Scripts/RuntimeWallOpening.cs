using UnityEngine;

public class RuntimeWallOpening : MonoBehaviour
{
    [Header("Wall Parts")]
    public Transform wallLeft;
    public Transform wallRight;
    public Transform wallTop;
    public Transform wallBottom;

    [Header("Runtime Status")]
    public Transform originalWall;
    public bool openingGenerated;

    public bool GenerateOpening(
        DoorRectangleDrawer drawer)
    {
        if (drawer == null ||
            !drawer.HasRectangle ||
            drawer.SelectedWall == null ||
            wallLeft == null ||
            wallRight == null ||
            wallTop == null ||
            wallBottom == null)
        {
            Debug.LogWarning(
                "OPENING | Invalid selection or references");

            return false;
        }

        Transform selectedWall = drawer.SelectedWall;

        BoxCollider box =
            selectedWall.GetComponent<BoxCollider>();

        if (box == null)
            return false;

        Vector3 scale = selectedWall.lossyScale;

        float sizeX = Mathf.Abs(
            box.size.x * scale.x);

        float sizeY = Mathf.Abs(
            box.size.y * scale.y);

        float sizeZ = Mathf.Abs(
            box.size.z * scale.z);

        float width = Mathf.Max(sizeX, sizeZ);
        float height = sizeY;
        float thickness = Mathf.Min(sizeX, sizeZ);

        Vector2 min = drawer.RectangleMin;
        Vector2 max = drawer.RectangleMax;

        float openingWidth = max.x - min.x;
        float openingHeight = max.y - min.y;

        if (openingWidth < 0.05f ||
            openingHeight < 0.05f)
        {
            return false;
        }

        if (min.x < -width / 2f - 0.001f ||
            max.x > width / 2f + 0.001f ||
            min.y < -height / 2f - 0.001f ||
            max.y > height / 2f + 0.001f)
        {
            Debug.LogWarning(
                "OPENING | Rectangle outside wall");

            return false;
        }

        ResetOpening();

        originalWall = selectedWall;

        Vector3 wallCenter =
            box.transform.TransformPoint(box.center);

        transform.SetPositionAndRotation(
            wallCenter,
            Quaternion.LookRotation(
                drawer.SurfaceNormal,
                Vector3.up));

        transform.localScale = Vector3.one;

        float leftWidth = min.x + width / 2f;
        float rightWidth = width / 2f - max.x;

        float topHeight = height / 2f - max.y;
        float bottomHeight = min.y + height / 2f;

        float openingCenterX =
            (min.x + max.x) / 2f;

        SetPart(
            wallLeft,
            new Vector3(
                -width / 2f + leftWidth / 2f,
                0f,
                0f),
            new Vector3(
                leftWidth,
                height,
                thickness));

        SetPart(
            wallRight,
            new Vector3(
                width / 2f - rightWidth / 2f,
                0f,
                0f),
            new Vector3(
                rightWidth,
                height,
                thickness));

        SetPart(
            wallTop,
            new Vector3(
                openingCenterX,
                max.y + topHeight / 2f,
                0f),
            new Vector3(
                openingWidth,
                topHeight,
                thickness));

        SetPart(
            wallBottom,
            new Vector3(
                openingCenterX,
                min.y - bottomHeight / 2f,
                0f),
            new Vector3(
                openingWidth,
                bottomHeight,
                thickness));

        originalWall.gameObject.SetActive(false);

        gameObject.SetActive(true);

        openingGenerated = true;

        Debug.Log(
            $"OPENING | Generated on " +
            $"{originalWall.name}: " +
            $"{openingWidth:F2} x " +
            $"{openingHeight:F2} m");

        return true;
    }

    private void SetPart(
        Transform part,
        Vector3 position,
        Vector3 scale)
    {
        part.localPosition = position;
        part.localRotation = Quaternion.identity;

        part.localScale = new Vector3(
            Mathf.Max(0f, scale.x),
            Mathf.Max(0f, scale.y),
            Mathf.Max(0f, scale.z));

        part.gameObject.SetActive(
            scale.x > 0.0001f &&
            scale.y > 0.0001f &&
            scale.z > 0.0001f);
    }

    public void ResetOpening()
    {
        if (originalWall != null)
        {
            originalWall.gameObject.SetActive(true);
        }

        originalWall = null;
        openingGenerated = false;

        gameObject.SetActive(false);
    }
}