using System.Collections.Generic;
using UnityEngine;

public class RoomTransparencyManager : MonoBehaviour
{
    [Header("References")]
    public GameObject virtualEnvironment;
    public Material selectionMaterial;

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
            selectionMaterial == null)
        {
            Debug.LogError(
                "TRANSPARENCY | Missing references");

            return false;
        }

        roomRenderers =
            virtualEnvironment
            .GetComponentsInChildren<Renderer>(true);

        originalMaterials.Clear();

        foreach (Renderer roomRenderer in roomRenderers)
        {
            originalMaterials[roomRenderer] =
                roomRenderer.sharedMaterials;
        }

        initialized = true;

        Debug.Log(
            $"TRANSPARENCY | Initialized: " +
            $"{roomRenderers.Length} renderers");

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