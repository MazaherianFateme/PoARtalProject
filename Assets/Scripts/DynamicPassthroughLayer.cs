
using UnityEngine;
using UnityEngine.Rendering;
using Unity.XR.OpenXR.Features.PICOSupport;

public class DynamicPassthroughLayer : LayerBase
{
    private int meshId;
    private Vector3[] vertices;
    private int[] triangles;

    private bool supported;
    private bool meshCreated;

    private void Awake()
    {
        base.Awake();

        meshId = ID;

        Debug.Log(
            "DYNAMIC PORTAL | Awake ID: " + meshId
        );
    }

    private void Start()
    {
        MeshFilter meshFilter =
            GetComponent<MeshFilter>();

        if (meshFilter == null ||
            meshFilter.sharedMesh == null)
        {
            Debug.LogError(
                "DYNAMIC PORTAL | MeshFilter missing!"
            );
            return;
        }

        Mesh mesh = meshFilter.sharedMesh;

        vertices = mesh.vertices;
        triangles = mesh.triangles;

        supported =
            PassthroughFeature.IsPassthroughSupported();

        Debug.Log(
            "DYNAMIC PORTAL | Supported: " + supported
        );
    }

    private void OnEnable()
    {
        // Correct callback for URP.
        RenderPipelineManager.endCameraRendering +=
            OnEndCameraRendering;
    }

    private void OnDisable()
    {
        RenderPipelineManager.endCameraRendering -=
            OnEndCameraRendering;
    }

    private void Update()
    {
        if (!supported || vertices == null)
            return;

        if (!meshCreated)
        {
            GeometryInstanceTransform geometryTransform =
                new GeometryInstanceTransform();

            UpdateCoords();

            GetCurrentTransform(
                ref geometryTransform
            );

            meshCreated =
                PassthroughFeature.CreateTriangleMesh(
                    meshId,
                    vertices,
                    triangles,
                    geometryTransform
                );

            if (meshCreated)
            {
                Debug.Log(
                    "DYNAMIC PORTAL | Mesh created!"
                );
            }
        }
    }

    private void OnEndCameraRendering(
        ScriptableRenderContext context,
        Camera cam)
    {
        if (!meshCreated)
            return;

        GeometryInstanceTransform geometryTransform =
            new GeometryInstanceTransform();

        UpdateCoords();

        GetCurrentTransform(
            ref geometryTransform
        );

        PassthroughFeature.UpdateMeshTransform(
            meshId,
            geometryTransform
        );

        if (Time.frameCount % 120 == 0)
        {
            Debug.Log(
                "DYNAMIC PORTAL | Transform updated"
            );
        }
    }

    private void OnApplicationPause(bool pause)
    {
        if (pause)
        {
            PassthroughFeature.PassthroughPause();
        }
        else
        {
            PassthroughFeature.PassthroughStart();
        }
    }
}
