#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// One-shot follow-up to the hex glass restyle: fixes button scale and label styling, re-renders previews,
// then deletes itself.
[InitializeOnLoad]
public static class ApplyHexGlassUIFix
{
    const string EscapePath = "Assets/Prefabs/UI/EscapeMenu.prefab";
    const string PopupPath = "Assets/Prefabs/UI/TutorialPopup.prefab";
    const string SelfPath = "Assets/Editor/ApplyHexGlassUIFix.cs";
    const string OutDir = @"C:\Users\simon\AppData\Local\Temp\claude\41469d710b9bc9b4\48c6c29a-2fc4-4deb-9325-69f5746a8505\scratchpad";

    static ApplyHexGlassUIFix()
    {
        if (SessionState.GetBool("ApplyHexGlassUIFix.ran", false)) return;
        SessionState.SetBool("ApplyHexGlassUIFix.ran", true);
        EditorApplication.delayCall += RunAndRemove;
    }

    static void RunAndRemove()
    {
        var log = new System.Text.StringBuilder();
        try
        {
            var root = PrefabUtility.LoadPrefabContents(EscapePath);
            try
            {
                foreach (Transform t in root.transform)
                {
                    if (t.name != "Layout Group" || t.Find("Inventory") == null) continue;
                    t.localScale = Vector3.one;
                    foreach (Transform btn in t)
                    {
                        var label = btn.GetComponentInChildren<TMP_Text>(true);
                        if (label == null) continue;
                        label.enableAutoSizing = false;
                        label.fontSize = 40;
                        label.fontStyle = FontStyles.Bold;
                        log.AppendLine("escape label: " + btn.name);
                    }
                }
                PrefabUtility.SaveAsPrefabAsset(root, EscapePath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }

            var popup = PrefabUtility.LoadPrefabContents(PopupPath);
            try
            {
                var label = popup.transform.Find("Panel/CloseButton").GetComponentInChildren<TMP_Text>(true);
                label.fontStyle = FontStyles.Bold;
                label.fontSize = 38;
                PrefabUtility.SaveAsPrefabAsset(popup, PopupPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(popup); }

            AssetDatabase.SaveAssets();
            Preview(EscapePath, "hexglass_escape2.png", go => { });
            Preview(PopupPath, "hexglass_popup2.png", go =>
            {
                go.transform.Find("Panel/Title").GetComponent<TMP_Text>().text = "Sprinting";
                go.transform.Find("Panel/Body").GetComponent<TMP_Text>().text =
                    "Hold <b>Shift</b> to sprint. Sprinting drains stamina, so keep an eye on the bar in the corner of your screen.";
            });
            log.AppendLine("OK");
        }
        catch (System.Exception e)
        {
            log.AppendLine("FAILED: " + e);
            Debug.LogException(e);
        }
        finally
        {
            File.WriteAllText(Path.Combine(OutDir, "hexglass_fix.log"), log.ToString());
            AssetDatabase.DeleteAsset(SelfPath);
        }
    }

    static void Preview(string prefabPath, string file, System.Action<GameObject> setup)
    {
        var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath), scene);
        var camGo = new GameObject("PreviewCam");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
        var cam = camGo.AddComponent<Camera>();
        cam.scene = scene;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.25f, 0.35f, 0.3f);
        var rt = new RenderTexture(1920, 1080, 24);
        cam.targetTexture = rt;
        try
        {
            setup(go);
            var canvas = go.GetComponentInChildren<Canvas>(true);
            canvas.enabled = true;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5;
            Canvas.ForceUpdateCanvases();
            foreach (var t in go.GetComponentsInChildren<TMP_Text>()) t.ForceMeshUpdate();
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(OutDir, file), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
        finally
        {
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
        }
    }
}
#endif
