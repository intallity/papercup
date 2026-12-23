using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[RequireComponent(typeof(Camera))]
public sealed class RetroResolution : MonoBehaviour
{
    [SerializeField, Range(240, 720)] int verticalPixels = 400;
    UniversalRenderPipelineAsset runtimePipeline;
    RenderPipelineAsset previousPipeline;
    int previousHeight;

    void OnEnable()
    {
        if (GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset source) return;
        previousPipeline = QualitySettings.renderPipeline;
        runtimePipeline = Instantiate(source);
        runtimePipeline.msaaSampleCount = 1;
        runtimePipeline.upscalingFilter = UpscalingFilterSelection.Point;
        ApplyResolution();
        QualitySettings.renderPipeline = runtimePipeline;
    }

    void Update()
    {
        if (runtimePipeline && previousHeight != Screen.height) ApplyResolution();
    }

    void ApplyResolution()
    {
        previousHeight = Screen.height;
        runtimePipeline.renderScale = Mathf.Clamp(verticalPixels / (float)Mathf.Max(1, previousHeight), .1f, 1f);
    }

    void OnDisable()
    {
        if (!runtimePipeline) return;
        if (QualitySettings.renderPipeline == runtimePipeline) QualitySettings.renderPipeline = previousPipeline;
        Destroy(runtimePipeline);
    }
}
