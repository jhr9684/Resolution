using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

[InitializeOnLoad]
internal static class OpeningCutsceneSetup
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";
    private const string AppliedKeyPrefix = "NatureReveal_OpeningCutscene_v1_";
    private static bool waiting;

    static OpeningCutsceneSetup()
    {
        EditorApplication.delayCall += TryApply;
        EditorSceneManager.activeSceneChangedInEditMode += OnActiveSceneChanged;
    }

    private static void OnActiveSceneChanged(Scene previous, Scene next)
    {
        if (next.path == ScenePath) EditorApplication.delayCall += TryApply;
    }

    private static void TryApply()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            if (!waiting) { waiting = true; EditorApplication.update += WaitForEditor; }
            return;
        }
        if (SceneManager.GetActiveScene().path != ScenePath) return;
        string key = AppliedKeyPrefix + Application.dataPath;
        if (EditorPrefs.GetInt(key, 0) > 0) return;

        var playerObject = GameObject.FindGameObjectWithTag("Player");
        var cameraObject = GameObject.FindWithTag("MainCamera");
        if (playerObject == null || cameraObject == null) return;
        var old = GameObject.Find("Opening Cutscene");
        if (old != null) Object.DestroyImmediate(old);

        var shipRoot = new GameObject("Scout Ship");
        shipRoot.transform.SetPositionAndRotation(playerObject.transform.position, Quaternion.identity);
        var body = Mat("M_ScoutHull", new Color(0.30f, 0.39f, 0.37f), 0.35f);
        var cream = Mat("M_ScoutCeramic", new Color(0.82f, 0.78f, 0.66f), 0.3f);
        var glass = Mat("M_ScoutGlass", new Color(0.035f, 0.08f, 0.10f), 0.78f);
        var glow = Mat("M_ScoutLandingLights", new Color(0.36f, 0.78f, 0.73f), 0.25f);
        glow.EnableKeyword("_EMISSION");
        if (glow.HasProperty("_EmissionColor")) glow.SetColor("_EmissionColor", new Color(0.18f, 1f, 0.83f) * 2f);

        Part(shipRoot.transform, "Saucer lower hull", PrimitiveType.Cylinder, new Vector3(0f, 0.78f, 0f), new Vector3(5f, 0.30f, 6.2f), body, false);
        Part(shipRoot.transform, "Saucer top ring", PrimitiveType.Cylinder, new Vector3(0f, 1.00f, 0f), new Vector3(3.8f, 0.19f, 4.8f), cream, false);
        Part(shipRoot.transform, "Cabin shell", PrimitiveType.Sphere, new Vector3(0f, 1.52f, 0.38f), new Vector3(2.05f, 1.32f, 2.25f), glass, false);
        Part(shipRoot.transform, "Cabin crown", PrimitiveType.Sphere, new Vector3(0f, 2.00f, 0.54f), new Vector3(1.5f, 0.82f, 1.55f), cream, false);
        Part(shipRoot.transform, "Cabin viewing glass", PrimitiveType.Sphere, new Vector3(0f, 1.70f, 1.15f), new Vector3(1.56f, 1.02f, 0.48f), glass, false);
        Part(shipRoot.transform, "Rear hatch", PrimitiveType.Cube, new Vector3(0f, 0.67f, -2.55f), new Vector3(1.55f, 0.14f, 1.55f), cream, false);
        var ramp = Part(shipRoot.transform, "Hatch ramp", PrimitiveType.Cube, new Vector3(0f, 0.48f, -2.98f), new Vector3(1.5f, 0.12f, 1.25f), cream, false);
        ramp.transform.localPosition = new Vector3(0f, 0.47f, -2.98f);
        Part(shipRoot.transform, "Left landing strut", PrimitiveType.Cylinder, new Vector3(-1.45f, 0.13f, -1.9f), new Vector3(0.13f, 0.75f, 0.13f), body, false).transform.localRotation = Quaternion.Euler(0f, 0f, -23f);
        Part(shipRoot.transform, "Right landing strut", PrimitiveType.Cylinder, new Vector3(1.45f, 0.13f, -1.9f), new Vector3(0.13f, 0.75f, 0.13f), body, false).transform.localRotation = Quaternion.Euler(0f, 0f, 23f);
        Part(shipRoot.transform, "Front landing strut", PrimitiveType.Cylinder, new Vector3(0f, 0.13f, 2.35f), new Vector3(0.13f, 0.75f, 0.13f), body, false);
        Part(shipRoot.transform, "Engine glow", PrimitiveType.Sphere, new Vector3(0f, 0.47f, 0f), new Vector3(1.05f, 0.20f, 1.2f), glow, false);
        for (int i = 0; i < 8; i++)
        {
            float angle = i * Mathf.PI / 4f;
            var pos = new Vector3(Mathf.Sin(angle) * 2.15f, 0.98f, Mathf.Cos(angle) * 2.55f);
            Part(shipRoot.transform, "Landing light " + (i + 1), PrimitiveType.Sphere, pos, Vector3.one * 0.18f, glow, false);
        }

        int revealedLayer = LayerMask.NameToLayer("Revealed");
        if (revealedLayer >= 0) SetLayerRecursively(shipRoot, revealedLayer);
        var cutsceneRoot = new GameObject("Opening Cutscene");
        var cutscene = cutsceneRoot.AddComponent<OpeningCutscene>();
        var serialized = new SerializedObject(cutscene);
        serialized.FindProperty("player").objectReferenceValue = playerObject.transform;
        serialized.FindProperty("ship").objectReferenceValue = shipRoot.transform;
        serialized.FindProperty("ramp").objectReferenceValue = ramp.transform;
        serialized.FindProperty("viewCamera").objectReferenceValue = cameraObject.GetComponent<Camera>();
        serialized.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        EditorPrefs.SetInt(key, 1);
        Debug.Log("Opening cutscene installed: scout ship landing, cabin view, explorer exit, blurred forest reveal.");
    }

    private static void WaitForEditor()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        EditorApplication.update -= WaitForEditor;
        waiting = false;
        TryApply();
    }

    private static Material Mat(string name, Color color, float smoothness)
    {
        const string folder = "Assets/Materials/Generated";
        if (!AssetDatabase.IsValidFolder(folder))
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
            AssetDatabase.CreateFolder("Assets/Materials", "Generated");
        }
        string path = folder + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        material = new Material(shader) { name = name };
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static GameObject Part(Transform parent, string name, PrimitiveType type, Vector3 localPosition,
        Vector3 localScale, Material material, bool collider)
    {
        var part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = localScale;
        part.GetComponent<Renderer>().sharedMaterial = material;
        if (!collider)
        {
            var c = part.GetComponent<Collider>();
            if (c != null) Object.DestroyImmediate(c);
        }
        return part;
    }

    private static void SetLayerRecursively(GameObject target, int layer)
    {
        target.layer = layer;
        foreach (Transform child in target.transform) SetLayerRecursively(child.gameObject, layer);
    }
}



