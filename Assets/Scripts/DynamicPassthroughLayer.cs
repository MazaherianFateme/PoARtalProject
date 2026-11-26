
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

    public bool IsMeshCreated => meshCreated;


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
        if (!supported || vertices == null || triangles == null)
        {
            if (Time.frameCount % 120 == 0)
            {
                Debug.LogWarning(
                    "PORTAL DEBUG | Not ready. Supported: " +
                    supported +
                    " | Vertices: " + (vertices?.Length ?? 0) +
                    " | Triangles: " + (triangles?.Length ?? 0)
                );
            }

            return;
        }

        if (meshCreated)
            return;

        GeometryInstanceTransform geometryTransform =
            new GeometryInstanceTransform();

        UpdateCoords();
        GetCurrentTransform(ref geometryTransform);

        meshCreated = PassthroughFeature.CreateTriangleMesh(
            meshId,
            vertices,
            triangles,
            geometryTransform
        );

        // Log periodically rather than flooding Android Logcat.
        if (meshCreated || Time.frameCount % 120 == 0)
        {
            Debug.Log(
                "PORTAL DEBUG | Mesh ID: " + meshId +
                " | Created: " + meshCreated +
                " | Vertices: " + vertices.Length +
                " | Triangles: " + triangles.Length +
                " | Position: " + transform.position +
                " | Rotation: " + transform.eulerAngles +
                " | Scale: " + transform.lossyScale
            );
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
