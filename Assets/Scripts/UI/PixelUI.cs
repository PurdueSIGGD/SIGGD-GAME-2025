using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Gives the UI the same low-res, point-filtered look as the world (RetroRenderFeature).
/// Screen Space - Overlay canvases are drawn after URP's renderer features, so they never got
/// pixelated. This moves every root overlay canvas onto an overlay camera that is stacked on top of
/// the main camera and uses the PixelUI renderer, whose own RetroRenderFeature pixelates the UI.
/// If there's no usable main camera (e.g. mid scene load) the canvases go back to plain overlay,
/// so UI never disappears. Starts by itself; no scene setup needed.
/// </summary>
public class PixelUI : MonoBehaviour
{
    static PixelUI instance;

    PixelUISettings settings;
    Camera uiCam;
    Camera baseCam;
    readonly HashSet<Canvas> converted = new HashSet<Canvas>();
    readonly List<Canvas> scratch = new List<Canvas>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        var s = Resources.Load<PixelUISettings>("PixelUISettings");
        if (s == null || !s.enabled || s.rendererIndex < 0) return;
        if (GraphicsSettings.currentRenderPipeline != s.pipeline) return;

        var go = new GameObject("PixelUI");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<PixelUI>();
        instance.Init(s);
    }

    /// <summary>Turn the pixelated UI camera off/on, e.g. around a save screenshot so the HUD isn't captured.</summary>
    public static void SetCameraEnabled(bool on)
    {
        if (instance != null && instance.uiCam != null) instance.uiCam.enabled = on;
    }

    void Init(PixelUISettings s)
    {
        settings = s;
        var camGo = new GameObject("PixelUI Camera");
        camGo.transform.SetParent(transform, false);
        uiCam = camGo.AddComponent<Camera>();
        uiCam.cullingMask = 1 << s.uiLayer;
        uiCam.nearClipPlane = 0.01f;
        uiCam.farClipPlane = s.planeDistance + 10f;
        var data = uiCam.GetUniversalAdditionalCameraData();
        data.renderType = CameraRenderType.Overlay;
        data.SetRenderer(s.rendererIndex);
        data.renderPostProcessing = false;
        data.renderShadows = false;
    }

    void LateUpdate()
    {
        bool active = AttachToBase();

        scratch.Clear();
        foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) scratch.Add(c);
        foreach (var c in scratch)
        {
            if (!IsRoot(c)) continue;
            if (active && c.renderMode == RenderMode.ScreenSpaceOverlay) ToCamera(c);
            else if (converted.Contains(c))
            {
                if (!active) ToOverlay(c);
                else if (c.worldCamera != uiCam) c.worldCamera = uiCam;
            }
        }
        converted.RemoveWhere(c => c == null);
    }

    bool AttachToBase()
    {
        var main = Camera.main;
        if (main != baseCam)
        {
            if (baseCam != null)
            {
                var old = baseCam.GetUniversalAdditionalCameraData();
                if (old != null) old.cameraStack.Remove(uiCam);
            }
            baseCam = null;
            if (main != null && main != uiCam)
            {
                var d = main.GetUniversalAdditionalCameraData();
                if (d != null && d.renderType == CameraRenderType.Base)
                {
                    if (!d.cameraStack.Contains(uiCam)) d.cameraStack.Add(uiCam);
                    baseCam = main;
                }
            }
        }
        return baseCam != null && baseCam.isActiveAndEnabled;
    }

    void ToCamera(Canvas c)
    {
        c.renderMode = RenderMode.ScreenSpaceCamera;
        c.worldCamera = uiCam;
        c.planeDistance = settings.planeDistance;
        SetLayer(c.transform, settings.uiLayer);
        converted.Add(c);
    }

    void ToOverlay(Canvas c)
    {
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        converted.Remove(c);
    }

    static bool IsRoot(Canvas c)
    {
        var p = c.transform.parent;
        return p == null || p.GetComponentInParent<Canvas>(true) == null;
    }

    static void SetLayer(Transform t, int layer)
    {
        if (t.gameObject.layer != layer) t.gameObject.layer = layer;
        for (int i = 0; i < t.childCount; i++) SetLayer(t.GetChild(i), layer);
    }
}
