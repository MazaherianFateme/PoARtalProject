
using UnityEngine;

public class RuntimeRoomBuilder : MonoBehaviour
{
    [Header("Room Parts")]
    public Transform floor;
    public Transform leftWall;
    public Transform rightWall;
    public Transform backWall;
    public Transform ceiling;

    [Header("Room Settings")]
    public float roomWidth = 5f;
    public float roomHeight = 3f;
    public float roomDepth = 5f;

    [Header("Thickness")]
    public float wallThickness = 0.05f;
    public float floorThickness = 0.2f;

    public bool BuildRoom(
        Transform opening,
        Transform headCamera,
        float floorY)
    {
        if (opening == null ||
            headCamera == null ||
            floor == null ||
            leftWall == null ||
            rightWall == null ||
            backWall == null ||
            ceiling == null)
        {
            Debug.LogError("ROOM | Missing references");
            return false;
        }

        Vector3 roomForward = opening.forward;

        roomForward.y = 0f;
        roomForward.Normalize();

        Vector3 toUser =
            headCamera.position - opening.position;

        if (Vector3.Dot(roomForward, toUser) < 0f)
        {
            roomForward = -roomForward;
        }

        Quaternion roomRotation =
            Quaternion.LookRotation(roomForward);

        Vector3 roomOrigin = new Vector3(
            opening.position.x,
            floorY,
            opening.position.z
        );

        Vector3 localUser =
            Quaternion.Inverse(roomRotation) *
            (headCamera.position - roomOrigin);

        float doorWidth =
            Mathf.Abs(opening.lossyScale.x);

        float doorHeight =
            Mathf.Abs(opening.lossyScale.y);

        float doorBottom =
            opening.position.y - doorHeight / 2f;

        float doorTop =
            opening.position.y + doorHeight / 2f;

        if (doorWidth >= roomWidth ||
            doorBottom < floorY - 0.01f ||
            doorTop > floorY + roomHeight)
        {
            Debug.LogWarning(
                "ROOM | Opening outside room bounds"
            );
            return false;
        }

        if (Mathf.Abs(localUser.x) >= roomWidth / 2f ||
            localUser.z <= 0f ||
            localUser.z >= roomDepth ||
            localUser.y <= 0f ||
            localUser.y >= roomHeight)
        {
            Debug.LogWarning(
                "ROOM | User outside virtual room"
            );
            return false;
        }

        transform.SetPositionAndRotation(
            roomOrigin,
            roomRotation
        );

        SetPart(
            floor,
            new Vector3(
                0f,
                -floorThickness / 2f,
                roomDepth / 2f
            ),
            new Vector3(
                roomWidth + wallThickness,
                floorThickness,
                roomDepth + wallThickness
            )
        );

        SetPart(
            leftWall,
            new Vector3(
                -roomWidth / 2f,
                roomHeight / 2f,
                roomDepth / 2f
            ),
            new Vector3(
                wallThickness,
                roomHeight,
                roomDepth + wallThickness
            )
        );

        SetPart(
            rightWall,
            new Vector3(
                roomWidth / 2f,
                roomHeight / 2f,
                roomDepth / 2f
            ),
            new Vector3(
                wallThickness,
                roomHeight,
                roomDepth + wallThickness
            )
        );

        SetPart(
            backWall,
            new Vector3(
                0f,
                roomHeight / 2f,
                roomDepth
            ),
            new Vector3(
                roomWidth + wallThickness,
                roomHeight,
                wallThickness
            )
        );

        SetPart(
            ceiling,
            new Vector3(
                0f,
                roomHeight + wallThickness / 2f,
                roomDepth / 2f
            ),
            new Vector3(
                roomWidth + wallThickness,
                wallThickness,
                roomDepth + wallThickness
            )
        );

        Debug.Log("ROOM | Virtual room generated");

        return true;
    }

    private void SetPart(
        Transform part,
        Vector3 position,
        Vector3 scale)
    {
        part.localPosition = position;
        part.localRotation = Quaternion.identity;
        part.localScale = scale;
    }
}
