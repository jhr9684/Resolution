using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class RobinSceneSetup
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";
    private const string ModelPath = "Assets/Models/EurasianRobin/eurasian robin_free.fbx";
    private const string ColorPath = "Assets/Models/EurasianRobin/UV1_eurasianrobin_color.png";
    private const string NormalPath = "Assets/Models/EurasianRobin/UV1_eurasianrobin_normal.png";
    private const string SetupKeyPrefix = "NatureReveal_RobinSceneSetup_";
    private static bool waiting;

    static RobinSceneSetup()
    {
        EditorApplication.delayCall += ApplyWhenReady;
        EditorSceneManager.activeSceneChangedInEditMode += OnSceneChanged;
    }

    private static void OnSceneChanged(Scene previous, Scene next)
    {
        if (next.path == ScenePath)
            EditorApplication.delayCall += ApplyWhenReady;
    }

    private static void ApplyWhenReady()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            if (!waiting)
            {
                waiting = true;
                EditorApplication.update += WaitForEditor;
            }
            return;
        }

        if (SceneManager.GetActiveScene().path != ScenePath)
            return;

        var key = SetupKeyPrefix + Application.dataPath;
        if (EditorPrefs.GetInt(key, 0) >= 1)
            return;

        var original = GameObject.Find("Discovery • Kingfisher");
        if (original == null) original = GameObject.Find("Discovery • Eurasian robin");
        var marker = GameObject.Find("Field marker • Study the kingfisher");
        var hudObject = GameObject.Find("Field notes HUD");
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (original == null || marker == null || model == null)
        {
            Debug.LogError("Robin setup is waiting for the existing bird, field marker, and imported robin model.");
            return;
        }

        ConfigureNormalMap();
        var robinMaterial = CreateRobinMaterial();
        var parent = original.transform.parent;
        var targetPosition = parent != null
            ? parent.TransformPoint(original.transform.localPosition)
            : original.transform.position;
        var targetRotation = original.transform.rotation;
        var originalScale = original.transform.localScale;
        var layer = original.layer;
        Object.DestroyImmediate(original);

        var robin = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
        robin.name = "Discovery • Eurasian robin";
        robin.transform.position = Vector3.zero;
        robin.transform.rotation = targetRotation;
        robin.transform.localScale = Vector3.one;

        var renderers = robin.GetComponentsInChildren<Renderer>(true);
        foreach (var renderer in renderers)
        {
            var materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++) materials[i] = robinMaterial;
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
        }

        var bounds = GetCombinedBounds(renderers);
        float sourceHeight = bounds.size.y;
        float scale = sourceHeight > 0.001f ? 0.82f / sourceHeight : 1f;
        robin.transform.localScale = Vector3.one * scale;
        var centerOffset = bounds.center * scale;
        robin.transform.position = targetPosition - centerOffset;
        robin.transform.localScale = Vector3.Scale(robin.transform.localScale, originalScale);
        SetLayerRecursively(robin, layer);

        var revealable = robin.GetComponent<Revealable>() ?? robin.AddComponent<Revealable>();
        var revealData = new SerializedObject(revealable);
        revealData.FindProperty("revealId").stringValue = "robin_01";
        revealData.FindProperty("startRevealed").boolValue = false;
        revealData.ApplyModifiedPropertiesWithoutUndo();

        marker.name = "Field marker • Study the Eurasian robin";
        var trigger = marker.GetComponent<RevealTrigger>();
        if (trigger != null)
        {
            var triggerData = new SerializedObject(trigger);
            var ids = triggerData.FindProperty("revealIds");
            ids.arraySize = 1;
            ids.GetArrayElementAtIndex(0).stringValue = "robin_01";
            triggerData.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(trigger);
        }

        if (hudObject != null)
        {
            var hud = hudObject.GetComponent<ExplorerHud>();
            if (hud != null)
            {
                var hudData = new SerializedObject(hud);
                var ids = hudData.FindProperty("objectiveIds");
                if (ids != null && ids.arraySize > 1)
                {
                    ids.GetArrayElementAtIndex(1).stringValue = "robin_01";
                    hudData.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(hud);
                }
            }
        }

        EditorUtility.SetDirty(robin);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        EditorPrefs.SetInt(key, 1);
        Debug.Log("Eurasian robin model is placed on the existing lookout and linked to the robin discovery marker.");
    }

    private static void WaitForEditor()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        EditorApplication.update -= WaitForEditor;
        waiting = false;
        ApplyWhenReady();
    }

    private static void ConfigureNormalMap()
    {
        var importer = AssetImporter.GetAtPath(NormalPath) as TextureImporter;
        if (importer == null || importer.textureType == TextureImporterType.NormalMap)
            return;
        importer.textureType = TextureImporterType.NormalMap;
        importer.SaveAndReimport();
    }

    private static Material CreateRobinMaterial()
    {
        const string materialPath = "Assets/Models/EurasianRobin/M_EurasianRobin_URP.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            material = new Material(shader) { name = "M_EurasianRobin_URP" };
            AssetDatabase.CreateAsset(material, materialPath);
        }

        var color = AssetDatabase.LoadAssetAtPath<Texture2D>(ColorPath);
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(NormalPath);
        if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", color);
        if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", color);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
        if (material.HasProperty("_Color")) material.SetColor("_Color", Color.white);
        if (material.HasProperty("_BumpMap"))
        {
            material.SetTexture("_BumpMap", normal);
            material.EnableKeyword("_NORMALMAP");
        }
        if (material.HasProperty("_BumpScale")) material.SetFloat("_BumpScale", 0.8f);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.28f);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Bounds GetCombinedBounds(Renderer[] renderers)
    {
        if (renderers == null || renderers.Length == 0)
            return new Bounds(Vector3.zero, Vector3.one);
        var bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    private static void SetLayerRecursively(GameObject root, int layer)
    {
        root.layer = layer;
        foreach (Transform child in root.transform)
            SetLayerRecursively(child.gameObject, layer);
    }
}
