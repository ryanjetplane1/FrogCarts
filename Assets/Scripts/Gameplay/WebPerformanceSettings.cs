using UnityEngine;
using UnityEngine.Rendering;

public class WebPerformanceSettings : MonoBehaviour
{
    public RenderPipelineAsset webPipeline;
    public float AverageFramesPerSecond { get; private set; }
    double warmupEnds;
    double sampleStarted;
    int sampledFrames;
    bool logged;
    void Awake()
    {
        if (Application.platform != RuntimePlatform.WebGLPlayer) return;
        warmupEnds = Time.realtimeSinceStartupAsDouble + 5f;
        if (webPipeline != null) QualitySettings.renderPipeline = webPipeline;
        QualitySettings.shadowDistance = 24f;
        QualitySettings.shadowCascades = 1;
        QualitySettings.shadows = ShadowQuality.HardOnly;
        QualitySettings.antiAliasing = 0;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
        // Keep physics at its tested fixed step; interpolation supplies smooth render frames.
        Time.maximumDeltaTime = 0.1f;
    }
    void Update()
    {
        if (Application.platform != RuntimePlatform.WebGLPlayer || logged) return;
        double now = Time.realtimeSinceStartupAsDouble;
        if (now < warmupEnds) return;
        if (sampleStarted <= 0) sampleStarted = now;
        sampledFrames++;
        double elapsed = now - sampleStarted;
        if (elapsed < 5f) return;
        AverageFramesPerSecond = sampledFrames / (float)elapsed;
        logged = true;
        Debug.Log("Frog Cart Web ready; measured " + AverageFramesPerSecond.ToString("0.0") +
            " FPS over " + elapsed.ToString("0.0") + " seconds after warmup.");
    }
}
