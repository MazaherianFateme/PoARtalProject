using System.Collections.Generic;
using UnityEngine;

public class RoomTransparencyManager : MonoBehaviour
{
    [Header("References")]
    public GameObject virtualEnvironment;
    public Material selectionMaterial;

    [Header("Excluded Geometry")]
    public Transform generatedWalls;
    public Transform legacyWallWithOpening;

    public enum RoomMode
    {
        RealView,
        Selection,
        VirtualRoom
    }

    [Header("Runtime Status")]
    public RoomMode currentMode;
    public bool initialized;

    private Renderer[] roomRenderers;

    private readonly Dictionary<Renderer, Material[]>
        originalMaterials =
        new Dictionary<Renderer, Material[]>();

    public bool Initialize()
    {
        if (initialized)
            return true;

        if (virtualEnvironment == null ||
            selectionMaterial == null ||
            generatedWalls == null ||
            legacyWallWithOpening == null)
        {
            Debug.LogError(
                "TRANSPARENCY | Missing references");

            return false;
        }

        Renderer[] allRenderers =
            virtualEnvironment
            .GetComponentsInChildren<Renderer>(true);

        List<Renderer> filteredRenderers =
            new List<Renderer>();

        originalMaterials.Clear();

        foreach (Renderer r in allRenderers)
        {
            if (r.transform.IsChildOf(generatedWalls) ||
                r.transform.IsChildOf(legacyWallWithOpening))
            {
                continue;
            }

            filteredRenderers.Add(r);

            originalMaterials[r] =
                r.sharedMaterials;
        }

        roomRenderers =
            filteredRenderers.ToArray();

        initialized = true;

        Debug.Log(
            $"TRANSPARENCY | Initialized: " +
            $"{roomRenderers.Length} original renderers");

        return true;
    }

    public void ShowRealView()
    {
        if (!Initialize())
            return;

        foreach (Renderer roomRenderer in roomRenderers)
        {
            if (roomRenderer == null)
                continue;

            roomRenderer.enabled = false;
        }

        currentMode = RoomMode.RealView;

        Debug.Log("MODE | Real View");
    }

    public void ShowSelectionMode()
    {
        if (!Initialize())
            return;

        foreach (Renderer roomRenderer in roomRenderers)
        {
            if (roomRenderer == null)
                continue;

            Material[] materials =
                new Material[
                    originalMaterials[roomRenderer].Length
                ];

            for (int i = 0; i < materials.Length; i++)
            {
                materials[i] = selectionMaterial;
            }

            roomRenderer.sharedMaterials = materials;
            roomRenderer.enabled = true;
        }

        currentMode = RoomMode.Selection;

        Debug.Log("MODE | Selection");
    }

    public void ShowVirtualRoom()
    {
        if (!Initialize())
            return;

        foreach (Renderer roomRenderer in roomRenderers)
        {
            if (roomRenderer == null)
                continue;

            roomRenderer.sharedMaterials =
                originalMaterials[roomRenderer];

            roomRenderer.enabled = true;
        }

        currentMode = RoomMode.VirtualRoom;

        Debug.Log("MODE | Virtual Room");
    }
}