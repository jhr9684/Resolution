using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class NuthatchSceneSetup
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";
    private const string AppliedKeyPrefix = "NatureReveal_NuthatchSetup_v1_";
    private static bool waiting;

    static NuthatchSceneSetup()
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
        var old = GameObject.Find("Discovery • Eurasian Nuthatch");
        if (old != null) Object.DestroyImmediate(old);

        var trunks = FindTreeTrunks();
        if (trunks.Count < 2)
        {
            Debug.LogError("Nuthatch setup could not find enough tree trunks in SampleScene.");
            return;
        }

        var root = new GameObject("Discovery • Eurasian Nuthatch");
        root.transform.SetParent(world.transform, false);
        root.transform.position = new Vector3(-6f, 3.7f, 3f);
        var back = Mat("M_NuthatchBlueGrey", new Color(0.34f, 0.43f, 0.51f), 0.22f);
        var wing = Mat("M_NuthatchWingSlate", new Color(0.23f, 0.31f, 0.38f), 0.2f);
        var pale = Mat("M_NuthatchWarmWhite", new Color(0.87f, 0.82f, 0.72f), 0.16f);
        var buff = Mat("M_NuthatchBuffFlank", new Color(0.76f, 0.55f, 0.36f), 0.16f);
        var mask = Mat("M_NuthatchEyeStripe", new Color(0.06f, 0.07f, 0.075f), 0.2f);
        var beakMat = Mat("M_NuthatchBeak", new Color(0.22f, 0.20f, 0.17f), 0.16f);
        var footMat = Mat("M_NuthatchFeet", new Color(0.30f, 0.25f, 0.20f), 0.12f);
        var eyeMat = Mat("M_NuthatchEye", new Color(0.018f, 0.016f, 0.014f), 0.42f);
        var glint = Mat("M_NuthatchEyeGlint", new Color(0.96f, 0.91f, 0.79f), 0.25f);

        Part(root.transform, "Blue grey back", PrimitiveType.Sphere, new Vector3(0f, 0f, 0f), new Vector3(0.68f, 0.54f, 0.92f), back);
        Part(root.transform, "Warm pale belly", PrimitiveType.Sphere, new Vector3(0f, -0.18f, 0.12f), new Vector3(0.56f, 0.34f, 0.68f), pale);
        Part(root.transform, "Rust buff flank", PrimitiveType.Sphere, new Vector3(0f, -0.23f, -0.15f), new Vector3(0.56f, 0.28f, 0.55f), buff);
        var head = new GameObject("Nuthatch head").transform;
        head.SetParent(root.transform, false);
        head.localPosition = new Vector3(0f, 0.18f, 0.48f);
        Part(head, "Crown", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.56f, 0.47f, 0.55f), back);
        Part(head, "White cheek", PrimitiveType.Sphere, new Vector3(0f, -0.11f, 0.22f), new Vector3(0.43f, 0.25f, 0.37f), pale);
        Part(head, "Beak", PrimitiveType.Capsule, new Vector3(0f, -0.02f, 0.48f), new Vector3(0.12f, 0.19f, 0.12f), beakMat).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * 0.235f;
            var stripe = Part(head, side < 0 ? "Left eye stripe" : "Right eye stripe", PrimitiveType.Sphere,
                new Vector3(x, 0.065f, 0.19f), new Vector3(0.17f, 0.105f, 0.33f), mask);
            stripe.transform.localRotation = Quaternion.Euler(0f, side * -10f, 0f);
            Part(head, side < 0 ? "Left dark eye" : "Right dark eye", PrimitiveType.Sphere,
                new Vector3(x * 1.08f, 0.085f, 0.34f), new Vector3(0.072f, 0.076f, 0.065f), eyeMat);
            Part(head, side < 0 ? "Left eye glint" : "Right eye glint", PrimitiveType.Sphere,
                new Vector3(x * 1.08f + 0.018f, 0.105f, 0.388f), Vector3.one * 0.022f, glint);
        }

        var leftWing = MakeWing(root.transform, "Left folded wing", -1f, wing, back);
        var rightWing = MakeWing(root.transform, "Right folded wing", 1f, wing, back);
        var tail = Part(root.transform, "Short blue grey tail", PrimitiveType.Capsule,
            new Vector3(0f, -0.02f, -0.63f), new Vector3(0.12f, 0.31f, 0.11f), back);
        tail.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        var feet = new Transform[2];
        for (int i = 0; i < 2; i++)
        {
            float x = i == 0 ? -0.16f : 0.16f;
            var foot = new GameObject(i == 0 ? "Left gripping foot" : "Right gripping foot").transform;
            foot.SetParent(root.transform, false);
            foot.localPosition = new Vector3(x, -0.25f, 0.14f);
            feet[i] = foot;
            Part(foot, "Leg", PrimitiveType.Capsule, new Vector3(0f, -0.06f, 0f), new Vector3(0.055f, 0.14f, 0.055f), footMat);
            for (int toe = -1; toe <= 1; toe++)
                Part(foot, "Curved toe " + (toe + 2), PrimitiveType.Capsule,
                    new Vector3(toe * 0.055f, -0.13f, 0.06f), new Vector3(0.034f, 0.085f, 0.038f), footMat);
        }

        var revealable = root.AddComponent<Revealable>();
        var revealData = new SerializedObject(revealable);
        revealData.FindProperty("revealId").stringValue = "nuthatch_01";
        revealData.FindProperty("startRevealed").boolValue = false;
        revealData.ApplyModifiedPropertiesWithoutUndo();
        var forager = root.AddComponent<NuthatchForager>();
        var data = new SerializedObject(forager);
        var treeArray = data.FindProperty("treeTrunks");
        treeArray.arraySize = trunks.Count;
        for (int i = 0; i < trunks.Count; i++) treeArray.GetArrayElementAtIndex(i).objectReferenceValue = trunks[i];
        data.FindProperty("head").objectReferenceValue = head;
        data.FindProperty("leftWing").objectReferenceValue = leftWing;
        data.FindProperty("rightWing").objectReferenceValue = rightWing;
        var feetArray = data.FindProperty("feet");
        feetArray.arraySize = feet.Length;
        for (int i = 0; i < feet.Length; i++) feetArray.GetArrayElementAtIndex(i).objectReferenceValue = feet[i];
        data.ApplyModifiedPropertiesWithoutUndo();

        var hudObject = GameObject.Find("Field notes HUD");
        var hud = hudObject != null ? hudObject.GetComponent<ExplorerHud>() : null;
        if (hud != null)
        {
            var hudData = new SerializedObject(hud);
            var objectives = hudData.FindProperty("objectiveIds");
            bool contains = false;
            for (int i = 0; i < objectives.arraySize; i++)
                if (objectives.GetArrayElementAtIndex(i).stringValue == "nuthatch_01") contains = true;
            if (!contains)
            {
                objectives.InsertArrayElementAtIndex(objectives.arraySize);
                objectives.GetArrayElementAtIndex(objectives.arraySize - 1).stringValue = "nuthatch_01";
            }
            hudData.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        EditorPrefs.SetInt(key, 1);
        Debug.Log("Eurasian nuthatch added: tree-to-tree flight, upside-down trunk foraging, and player-flee response.");
    }

    private static List<Transform> FindTreeTrunks()
    {
        var result = new List<Transform>();
        var oak = GameObject.Find("Discovery • Old oak");
        if (oak != null)
        {
            var trunk = oak.transform.Find("Warm trunk");
            if (trunk != null) result.Add(trunk);
        }
        var all = GameObject.FindObjectsByType<Transform>(FindObjectsSortMode.None);
        foreach (var item in all)
        {
            if (item == null || item.name != "Soft-focus background oak") continue;
            var trunk = item.Find("Trunk");
            if (trunk != null && !result.Contains(trunk)) result.Add(trunk);
        }
        return result;
    }

    private static Transform MakeWing(Transform parent, string name, float side, Material main, Material feather)
    {
        var wingRoot = new GameObject(name).transform;
        wingRoot.SetParent(parent, false);
        wingRoot.localPosition = new Vector3(side * 0.25f, 0.07f, -0.08f);
        Part(wingRoot, "Slate wing cover", PrimitiveType.Sphere, new Vector3(side * 0.13f, 0f, -0.04f),
            new Vector3(0.35f, 0.17f, 0.60f), main);
        for (int i = 0; i < 3; i++)
        {
            var featherPart = Part(wingRoot, "Layered flight feather " + (i + 1), PrimitiveType.Capsule,
                new Vector3(side * (0.17f + i * 0.06f), -0.018f, -0.23f - i * 0.1f),
                new Vector3(0.045f, 0.24f - i * 0.03f, 0.05f), feather);
            featherPart.transform.localRotation = Quaternion.Euler(0f, side * 13f, side * -9f);
        }
        return wingRoot;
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

