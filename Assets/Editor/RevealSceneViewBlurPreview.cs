#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[InitializeOnLoad]
internal static class RevealSceneViewBlurPreview
{
    private const string MenuPath = "Tools/Nature Reveal/Scene View Pixelation Preview";
    private const string PreferenceKey = "NatureReveal.SceneViewBlurPreviewEnabled";
    private const string ShaderFlag = "_RevealSceneViewBypass";

    static RevealSceneViewBlurPreview()
    {
        RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
        RenderPipelineManager.endCameraRendering -= OnEndCameraRendering;
        RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
        RenderPipelineManager.endCameraRendering += OnEndCameraRendering;
        EditorApplication.delayCall += RenameRendererFeatureLabels;
    }

    [MenuItem(MenuPath)]
    private static void ToggleSceneViewPreview()
    {
        bool enabled = !EditorPrefs.GetBool(PreferenceKey, false);
        EditorPrefs.SetBool(PreferenceKey, enabled);
        SceneView.RepaintAll();
        Debug.Log(enabled
            ? "Nature Reveal: pixelation preview enabled in the Scene view."
            : "Nature Reveal: pixelation preview disabled in the Scene view.");
    }

    [MenuItem(MenuPath, true)]
    private static bool ValidateToggleSceneViewPreview()
    {
        Menu.SetChecked(MenuPath, EditorPrefs.GetBool(PreferenceKey, false));
        return true;
    }

    private static void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
    {
        bool bypassBlur = camera != null &&
                          camera.cameraType == CameraType.SceneView &&
                          !EditorPrefs.GetBool(PreferenceKey, false);
        Shader.SetGlobalFloat(ShaderFlag, bypassBlur ? 1f : 0f);
    }

    private static void OnEndCameraRendering(ScriptableRenderContext context, Camera camera)
    {
        Shader.SetGlobalFloat(ShaderFlag, 0f);
    }

    private static void RenameRendererFeatureLabels()
    {
        string[] rendererPaths =
        {
            "Assets/Settings/PC_Renderer.asset",
            "Assets/Settings/Mobile_Renderer.asset"
        };

        bool changed = false;
        foreach (string path in rendererPaths)
        {
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
            if (renderer == null) continue;

            foreach (var feature in renderer.rendererFeatures)
            {
                if (feature == null) continue;
                if (feature.name == "Blur Hidden")
                {
                    feature.name = "Pixelate Hidden";
                    EditorUtility.SetDirty(feature);
                    changed = true;
                }
                else if (feature.name == "Blur Revealing")
                {
                    feature.name = "Pixelate Revealing";
                    EditorUtility.SetDirty(feature);
                    changed = true;
                }
            }

            if (changed)
                EditorUtility.SetDirty(renderer);
        }

        if (changed)
            AssetDatabase.SaveAssets();
    }
}
#endif
