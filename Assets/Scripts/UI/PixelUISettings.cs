using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Settings for <see cref="PixelUI"/>. Lives at Resources/PixelUISettings.asset and is written by
/// Tools > HUD > Setup Pixel UI. The pixel grid size itself is on the PixelUI_Renderer asset
/// (its RetroRenderFeature target width/height).
/// </summary>
public class PixelUISettings : ScriptableObject
{
    public bool enabled = true;
    [Tooltip("Pipeline asset that holds the PixelUI renderer. PixelUI stays off under any other pipeline (e.g. the Mobile quality level).")]
    public RenderPipelineAsset pipeline;
    [Tooltip("Index of PixelUI_Renderer in that pipeline asset's renderer list.")]
    public int rendererIndex = -1;
    public int uiLayer = 5;
    public float planeDistance = 1f;
}
