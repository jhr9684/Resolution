using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class RaccoonDogSceneSetup
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";
    private const string AppliedKeyPrefix = "NatureReveal_RaccoonDogSetup_v1_";
    private static bool waiting;

    static RaccoonDogSceneSetup()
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
        var world = GameObject.Find("NatureRevealWorld");
        if (world == null) return;
        var old = GameObject.Find("Discovery • Raccoon Dog");
        if (old != null) Object.DestroyImmediate(old);

        var root = new GameObject("Discovery • Raccoon Dog");
        root.transform.SetParent(world.transform, false);
        root.transform.position = new Vector3(9f, 0f, -3f);

        var fur = MakeMaterial("M_RaccoonDogFur", new Color(0.39f, 0.35f, 0.29f), 0.16f);
        var dark = MakeMaterial("M_RaccoonDogMask", new Color(0.12f, 0.12f, 0.105f), 0.12f);
        var cream = MakeMaterial("M_RaccoonDogCream", new Color(0.78f, 0.72f, 0.61f), 0.13f);
        var paws = MakeMaterial("M_RaccoonDogPaws", new Color(0.24f, 0.22f, 0.19f), 0.12f);
        var tailMaterial = MakeMaterial("M_RaccoonDogTailSolid", new Color(0.27f, 0.24f, 0.20f), 0.12f);
        var nose = MakeMaterial("M_RaccoonDogNose", new Color(0.055f, 0.05f, 0.045f), 0.34f);
        var eye = MakeMaterial("M_RaccoonDogEyes", new Color(0.018f, 0.017f, 0.015f), 0.4f);
        var shine = MakeMaterial("M_RaccoonDogEyeShine", new Color(0.95f, 0.9f, 0.76f), 0.3f);

        Part(root.transform, "Soft rounded body", PrimitiveType.Sphere, new Vector3(0f, 0.64f, 0f), new Vector3(1.16f, 0.78f, 0.82f), fur);
        Part(root.transform, "Shoulder ruff", PrimitiveType.Sphere, new Vector3(0f, 0.76f, 0.38f), new Vector3(0.84f, 0.66f, 0.62f), cream);
        var head = new GameObject("Head and scenting nose").transform;
        head.SetParent(root.transform, false);
        head.localPosition = new Vector3(0f, 0.94f, 0.56f);
        Part(head, "Head", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.73f, 0.68f, 0.67f), fur);
        Part(head, "Dark eye mask", PrimitiveType.Sphere, new Vector3(0f, 0.045f, 0.275f), new Vector3(0.62f, 0.31f, 0.26f), dark);
        Part(head, "Cream muzzle", PrimitiveType.Sphere, new Vector3(0f, -0.22f, 0.46f), new Vector3(0.37f, 0.22f, 0.28f), cream);
        Part(head, "Nose", PrimitiveType.Sphere, new Vector3(0f, -0.12f, 0.66f), new Vector3(0.13f, 0.085f, 0.10f), nose);
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * 0.22f;
            Part(head, side < 0 ? "Left eye" : "Right eye", PrimitiveType.Sphere, new Vector3(x, 0.065f, 0.48f), new Vector3(0.083f, 0.105f, 0.065f), eye);
            Part(head, side < 0 ? "Left eye glint" : "Right eye glint", PrimitiveType.Sphere, new Vector3(x + 0.018f, 0.095f, 0.532f), Vector3.one * 0.025f, shine);
            Part(head, side < 0 ? "Left round ear" : "Right round ear", PrimitiveType.Sphere, new Vector3(side * 0.43f, 0.34f, 0.02f), new Vector3(0.27f, 0.29f, 0.22f), dark);
            Part(head, side < 0 ? "Left ear fur" : "Right ear fur", PrimitiveType.Sphere, new Vector3(side * 0.43f, 0.33f, 0.105f), new Vector3(0.16f, 0.18f, 0.13f), cream);
        }

        var tail = new GameObject("Single-color bushy tail").transform;
        tail.SetParent(root.transform, false);
        tail.localPosition = new Vector3(0f, 0.76f, -0.46f);
        Part(tail, "Tail base", PrimitiveType.Sphere, new Vector3(0f, -0.02f, -0.30f), new Vector3(0.44f, 0.40f, 0.64f), tailMaterial);
        Part(tail, "Tail middle", PrimitiveType.Sphere, new Vector3(0f, -0.15f, -0.66f), new Vector3(0.40f, 0.37f, 0.62f), tailMaterial);
        Part(tail, "Tail rounded tip", PrimitiveType.Sphere, new Vector3(0f, -0.26f, -0.96f), new Vector3(0.36f, 0.33f, 0.42f), tailMaterial);

        var legs = new Transform[4];
        int index = 0;
        for (int z = 0; z < 2; z++)
        for (int x = 0; x < 2; x++)
        {
            var leg = new GameObject((x == 0 ? "Left" : "Right") + (z == 0 ? " foreleg" : " hindleg")).transform;
            leg.SetParent(root.transform, false);
            leg.localPosition = new Vector3(x == 0 ? -0.39f : 0.39f, 0.38f, z == 0 ? 0.34f : -0.36f);
            legs[index++] = leg;
            Part(leg, "Fur leg", PrimitiveType.Capsule, new Vector3(0f, -0.11f, 0f), new Vector3(0.21f, 0.23f, 0.21f), fur);
            Part(leg, "Dark paw", PrimitiveType.Sphere, new Vector3(0f, -0.34f, 0.06f), new Vector3(0.23f, 0.12f, 0.25f), paws);
        }

        var capsule = root.AddComponent<CharacterController>();
        capsule.height = 1.12f;
        capsule.radius = 0.43f;
        capsule.center = new Vector3(0f, 0.56f, 0.02f);
        capsule.stepOffset = 0.18f;
        capsule.slopeLimit = 40f;
        var revealable = root.AddComponent<Revealable>();
        var revealSerialized = new SerializedObject(revealable);
        revealSerialized.FindProperty("revealId").stringValue = "raccoon_dog_01";
        revealSerialized.FindProperty("startRevealed").boolValue = false;
        revealSerialized.ApplyModifiedPropertiesWithoutUndo();

        var roamer = root.AddComponent<RaccoonDogRoamer>();
        var serialized = new SerializedObject(roamer);
        serialized.FindProperty("head").objectReferenceValue = head;
        serialized.FindProperty("tail").objectReferenceValue = tail;
        serialized.FindProperty("body").objectReferenceValue = root.transform.Find("Soft rounded body");
        var legProperty = serialized.FindProperty("legs");
        legProperty.arraySize = legs.Length;
        for (int i = 0; i < legs.Length; i++) legProperty.GetArrayElementAtIndex(i).objectReferenceValue = legs[i];
        serialized.FindProperty("roamCenter").vector2Value = new Vector2(8f, -3f);
        serialized.FindProperty("roamHalfSize").vector2Value = new Vector2(5.5f, 6.5f);
        serialized.ApplyModifiedPropertiesWithoutUndo();

        var hudObject = GameObject.Find("Field notes HUD");
        if (hudObject != null)
        {
            var hud = hudObject.GetComponent<ExplorerHud>();
            if (hud != null)
            {
                var hudSerialized = new SerializedObject(hud);
                var objectives = hudSerialized.FindProperty("objectiveIds");
                bool containsRaccoonDog = false;
                for (int i = 0; i < objectives.arraySize; i++)
                    if (objectives.GetArrayElementAtIndex(i).stringValue == "raccoon_dog_01") containsRaccoonDog = true;
                if (!containsRaccoonDog)
                {
                    objectives.InsertArrayElementAtIndex(objectives.arraySize);
                    objectives.GetArrayElementAtIndex(objectives.arraySize - 1).stringValue = "raccoon_dog_01";
                }
                hudSerialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        EditorPrefs.SetInt(key, 1);
        Debug.Log("Raccoon dog added with single-color tail, sniffing pace changes, player-alert behavior, and field guide entry.");
    }

    private static void WaitForEditor()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        EditorApplication.update -= WaitForEditor;
        waiting = false;
        TryApply();
    }

    private static Material MakeMaterial(string name, Color color, float smoothness)
    {
        const string folder = "Assets/Materials/Generated";
        string path = folder + "/" + name + ".mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader) { name = name };
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static GameObject Part(Transform parent, string name, PrimitiveType type,
        Vector3 localPosition, Vector3 localScale, Material material)
    {
        var part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = localScale;
        part.GetComponent<Renderer>().sharedMaterial = material;
        var collider = part.GetComponent<Collider>();
        if (collider != null) Object.DestroyImmediate(collider);
        return part;
    }
}


