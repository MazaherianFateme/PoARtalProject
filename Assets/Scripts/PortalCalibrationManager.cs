
using UnityEngine;
using Unity.XR.OpenXR.Features.PICOSupport;

public class PortalCalibrationManager : MonoBehaviour
{
    [Header("References")]
    public GameObject doorPortal;
    public GameObject virtualEnvironment;

    private bool fullPassthroughActive;

    private void Start()
    {
        BeginCalibration();
    }

    public void BeginCalibration()
    {
        // Projected portal must not be active.
        if (doorPortal != null)
            doorPortal.SetActive(false);

        // Hide VR environment, but keep XR Origin active.
        if (virtualEnvironment != null)
            virtualEnvironment.SetActive(false);

        fullPassthroughActive =
            PassthroughFeature.EnableSeeThroughManual(true);

        Debug.Log(
            "CALIBRATION | Full Passthrough: " +
            fullPassthroughActive
        );
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused && fullPassthroughActive)
        {
            PassthroughFeature.EnableSeeThroughManual(false);
        }
        else if (!paused && fullPassthroughActive)
        {
            PassthroughFeature.EnableSeeThroughManual(true);
        }
    }

    private void OnDestroy()
    {
        if (fullPassthroughActive)
            PassthroughFeature.EnableSeeThroughManual(false);
    }
}
