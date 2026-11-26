
using UnityEngine;

public class RuntimeWallOpening : MonoBehaviour
{
    [Header("Wall Parts")]
    public Transform wallLeft;
    public Transform wallRight;
    public Transform wallTop;
    public Transform wallBottom;

    public bool GenerateOpening(
        Transform rectangle,
        RuntimeRoomBuilder room)
    {
        if (rectangle == null ||
            room == null ||
            wallLeft == null ||
            wallRight == null ||
            wallTop == null ||
            wallBottom == null)
        {
            Debug.LogError("OPENING | Missing references");
            return false;
        }

        float width =
            Mathf.Abs(rectangle.lossyScale.x);

        float height =
            Mathf.Abs(rectangle.lossyScale.y);

        float roomWidth = room.roomWidth;
        float roomHeight = room.roomHeight;
        float thickness = room.wallThickness;

        float floorY = room.transform.position.y;

        float doorBottom =
            rectangle.position.y - height / 2f - floorY;

        float doorTop =
            rectangle.position.y + height / 2f - floorY;

        if (width < 0.05f ||
            height < 0.05f ||
            width >= roomWidth ||
            doorBottom < -0.01f ||
            doorTop > roomHeight)
        {
            Debug.LogWarning(
                "OPENING | Invalid opening dimensions"
            );

            return false;
        }

        doorBottom = Mathf.Max(0f, doorBottom);

        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
        transform.localScale = Vector3.one;

        float sideWidth =
            (roomWidth - width) / 2f;

        float topHeight =
            roomHeight - doorTop;

        float bottomHeight =
            doorBottom;

        SetWallPart(
            wallLeft,
            new Vector3(
                -(width + sideWidth) / 2f,
                roomHeight / 2f,
                0f
            ),
            new Vector3(
                sideWidth,
                roomHeight,
                thickness
            )
        );

        SetWallPart(
            wallRight,
            new Vector3(
                (width + sideWidth) / 2f,
                roomHeight / 2f,
                0f
            ),
            new Vector3(
                sideWidth,
                roomHeight,
                thickness
            )
        );

        SetWallPart(
            wallTop,
            new Vector3(
                0f,
                doorTop + topHeight / 2f,
                0f
            ),
            new Vector3(
                width,
                topHeight,
                thickness
            )
        );

        SetWallPart(
            wallBottom,
            new Vector3(
                0f,
                bottomHeight / 2f,
                0f
            ),
            new Vector3(
                width,
                bottomHeight,
                thickness
            )
        );

        Debug.Log(
            $"OPENING | Generated: {width:F2} x {height:F2} m"
        );

        return true;
    }

    private void SetWallPart(
        Transform part,
        Vector3 position,
        Vector3 scale)
    {
        part.localPosition = position;
        part.localRotation = Quaternion.identity;
        part.localScale = scale;

        part.gameObject.SetActive(
            scale.x > 0.0001f &&
            scale.y > 0.0001f &&
            scale.z > 0.0001f
        );
    }
}
