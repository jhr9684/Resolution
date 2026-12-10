using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class AstronautSceneSetup
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";
    private const string AppliedKeyPrefix = "NatureReveal_AstronautSetup_v2_";
    private const string SuitRootName = "Astronaut Suit";
    private static bool waitingForEditor;

    static AstronautSceneSetup()
    {
        EditorApplication.delayCall += TryApply;
        EditorSceneManager.activeSceneChangedInEditMode += OnActiveSceneChanged;
    }

    private static void OnActiveSceneChanged(Scene previous, Scene next)
    {
        if (next.path == ScenePath)
            EditorApplication.delayCall += TryApply;
    }

    private static void TryApply()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            if (!waitingForEditor)
            {
                waitingForEditor = true;
                EditorApplication.update += WaitForEditor;
            }
            return;
        }

        if (SceneManager.GetActiveScene().path != ScenePath)
            return;

        var key = AppliedKeyPrefix + Application.dataPath;
        if (EditorPrefs.GetInt(key, 0) >= 1)
            return;

        var player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
            player = GameObject.Find("Field researcher");
        if (player == null)
        {
            Debug.LogError("Astronaut setup could not find the Player in SampleScene.");
            return;
        }

        BuildAstronaut(player);
        var cameraObject = GameObject.FindWithTag("MainCamera");
        if (cameraObject != null)
        {
            var cameraRig = cameraObject.GetComponent<ExplorerCamera>();
            if (cameraRig == null) cameraRig = cameraObject.AddComponent<ExplorerCamera>();
            cameraRig.SetTarget(player.transform);
        }

        AssetDatabase.SaveAssets();
        var scene = SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        EditorPrefs.SetInt(key, 1);
        Debug.Log("Space-suited alien player and Q camera controls are ready in SampleScene.");
    }

    private static void WaitForEditor()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        EditorApplication.update -= WaitForEditor;
        waitingForEditor = false;
        TryApply();
    }

    private static void BuildAstronaut(GameObject player)
    {
        player.name = "Space Explorer";
        player.tag = "Player";
        var character = player.GetComponent<CharacterController>();
        if (character == null) character = player.AddComponent<CharacterController>();
        character.height = 2.5f;
        character.radius = 0.4f;
        character.center = new Vector3(0f, 1.25f, 0f);
        character.stepOffset = 0.28f;

        var oldSuit = player.transform.Find(SuitRootName);
        if (oldSuit != null) Object.DestroyImmediate(oldSuit.gameObject);
        DestroyChild(player.transform, "Field coat");
        DestroyChild(player.transform, "Head");
        DestroyChild(player.transform, "Field hat brim");

        var suit = new GameObject(SuitRootName);
        suit.transform.SetParent(player.transform, false);

        var white = MakeMaterial("M_AstronautSuit", new Color(0.94f, 0.92f, 0.86f), 0.22f);
        var trim = MakeMaterial("M_AstronautTrim", new Color(0.24f, 0.25f, 0.23f), 0.3f);
        var glass = MakeMaterial("M_AstronautVisor", new Color(0.035f, 0.045f, 0.05f), 0.78f);
        var orange = MakeMaterial("M_AstronautSignal", new Color(0.96f, 0.25f, 0.055f), 0.28f);
        var blue = MakeMaterial("M_AstronautButtonBlue", new Color(0.04f, 0.42f, 0.82f), 0.32f);
        var yellow = MakeMaterial("M_AstronautButtonYellow", new Color(1f, 0.62f, 0.06f), 0.3f);
        var red = MakeMaterial("M_AstronautButtonRed", new Color(0.86f, 0.09f, 0.055f), 0.3f);
        var patchGreen = MakeMaterial("M_AstronautPatch", new Color(0.16f, 0.47f, 0.24f), 0.2f);

        Shape(suit.transform, "Pressure suit", PrimitiveType.Capsule, new Vector3(0f, 1.18f, 0f),
            new Vector3(0.72f, 0.78f, 0.53f), Quaternion.identity, white);
        Shape(suit.transform, "Neck seal", PrimitiveType.Cylinder, new Vector3(0f, 1.67f, 0f),
            new Vector3(0.39f, 0.07f, 0.39f), Quaternion.identity, trim);
        Shape(suit.transform, "Life support pack", PrimitiveType.Cube, new Vector3(0f, 1.2f, -0.43f),
            new Vector3(0.66f, 0.82f, 0.34f), Quaternion.identity, white);
        Shape(suit.transform, "Pack side trim", PrimitiveType.Cube, new Vector3(0f, 1.2f, -0.61f),
            new Vector3(0.5f, 0.58f, 0.04f), Quaternion.identity, trim);
        Shape(suit.transform, "Pack status light", PrimitiveType.Cube, new Vector3(0f, 1.43f, -0.64f),
            new Vector3(0.22f, 0.08f, 0.025f), Quaternion.identity, orange);

        Shape(suit.transform, "Left shoulder", PrimitiveType.Sphere, new Vector3(-0.4f, 1.47f, 0f),
            new Vector3(0.39f, 0.39f, 0.39f), Quaternion.identity, white);
        Shape(suit.transform, "Right shoulder", PrimitiveType.Sphere, new Vector3(0.4f, 1.47f, 0f),
            new Vector3(0.39f, 0.39f, 0.39f), Quaternion.identity, white);
        Shape(suit.transform, "Left upper arm", PrimitiveType.Capsule, new Vector3(-0.5f, 1.07f, 0.02f),
            new Vector3(0.28f, 0.43f, 0.28f), Quaternion.Euler(0f, 0f, -8f), white);
        Shape(suit.transform, "Right upper arm", PrimitiveType.Capsule, new Vector3(0.5f, 1.07f, 0.02f),
            new Vector3(0.28f, 0.43f, 0.28f), Quaternion.Euler(0f, 0f, 8f), white);
        Shape(suit.transform, "Left wrist cuff", PrimitiveType.Cylinder, new Vector3(-0.53f, 0.68f, 0.03f),
            new Vector3(0.16f, 0.09f, 0.16f), Quaternion.Euler(0f, 0f, 90f), trim);
        Shape(suit.transform, "Right wrist cuff", PrimitiveType.Cylinder, new Vector3(0.53f, 0.68f, 0.03f),
            new Vector3(0.16f, 0.09f, 0.16f), Quaternion.Euler(0f, 0f, 90f), trim);
        Shape(suit.transform, "Left glove", PrimitiveType.Sphere, new Vector3(-0.54f, 0.51f, 0.05f),
            new Vector3(0.27f, 0.26f, 0.28f), Quaternion.identity, white);
        Shape(suit.transform, "Right glove", PrimitiveType.Sphere, new Vector3(0.54f, 0.51f, 0.05f),
            new Vector3(0.27f, 0.26f, 0.28f), Quaternion.identity, white);

        Shape(suit.transform, "Left leg", PrimitiveType.Capsule, new Vector3(-0.2f, 0.42f, 0f),
            new Vector3(0.31f, 0.42f, 0.32f), Quaternion.identity, white);
        Shape(suit.transform, "Right leg", PrimitiveType.Capsule, new Vector3(0.2f, 0.42f, 0f),
            new Vector3(0.31f, 0.42f, 0.32f), Quaternion.identity, white);
        Shape(suit.transform, "Left boot", PrimitiveType.Cube, new Vector3(-0.2f, 0.13f, 0.09f),
            new Vector3(0.37f, 0.2f, 0.48f), Quaternion.identity, white);
        Shape(suit.transform, "Right boot", PrimitiveType.Cube, new Vector3(0.2f, 0.13f, 0.09f),
            new Vector3(0.37f, 0.2f, 0.48f), Quaternion.identity, white);
        Shape(suit.transform, "Left boot sole", PrimitiveType.Cube, new Vector3(-0.2f, 0.055f, 0.09f),
            new Vector3(0.37f, 0.065f, 0.48f), Quaternion.identity, trim);
        Shape(suit.transform, "Right boot sole", PrimitiveType.Cube, new Vector3(0.2f, 0.055f, 0.09f),
            new Vector3(0.37f, 0.065f, 0.48f), Quaternion.identity, trim);

        Shape(suit.transform, "Helmet shell", PrimitiveType.Sphere, new Vector3(0f, 2.04f, 0f),
            new Vector3(1.02f, 1.02f, 0.92f), Quaternion.identity, white);
        Shape(suit.transform, "Helmet neck ring", PrimitiveType.Cylinder, new Vector3(0f, 1.68f, 0f),
            new Vector3(0.46f, 0.07f, 0.46f), Quaternion.identity, trim);
        Shape(suit.transform, "Visor rim", PrimitiveType.Sphere, new Vector3(0f, 2.04f, 0.38f),
            new Vector3(0.76f, 0.62f, 0.3f), Quaternion.identity, trim);
        Shape(suit.transform, "Dark panoramic visor", PrimitiveType.Sphere, new Vector3(0f, 2.055f, 0.45f),
            new Vector3(0.66f, 0.53f, 0.28f), Quaternion.identity, glass);
        Shape(suit.transform, "Left helmet hinge", PrimitiveType.Cylinder, new Vector3(-0.49f, 2.04f, 0.02f),
            new Vector3(0.15f, 0.2f, 0.2f), Quaternion.Euler(0f, 0f, 90f), trim);
        Shape(suit.transform, "Right helmet hinge", PrimitiveType.Cylinder, new Vector3(0.49f, 2.04f, 0.02f),
            new Vector3(0.15f, 0.2f, 0.2f), Quaternion.Euler(0f, 0f, 90f), trim);
        Shape(suit.transform, "Left helmet ear cap", PrimitiveType.Cylinder, new Vector3(-0.57f, 2.04f, 0.02f),
            new Vector3(0.1f, 0.16f, 0.16f), Quaternion.Euler(0f, 0f, 90f), white);
        Shape(suit.transform, "Right helmet ear cap", PrimitiveType.Cylinder, new Vector3(0.57f, 2.04f, 0.02f),
            new Vector3(0.1f, 0.16f, 0.16f), Quaternion.Euler(0f, 0f, 90f), white);

        Shape(suit.transform, "Chest console", PrimitiveType.Cube, new Vector3(0f, 1.37f, 0.31f),
            new Vector3(0.43f, 0.33f, 0.12f), Quaternion.identity, trim);
        Shape(suit.transform, "Console screen", PrimitiveType.Cube, new Vector3(-0.1f, 1.43f, 0.38f),
            new Vector3(0.16f, 0.09f, 0.025f), Quaternion.identity, patchGreen);
        Shape(suit.transform, "Blue console button", PrimitiveType.Sphere, new Vector3(0.12f, 1.43f, 0.39f),
            new Vector3(0.075f, 0.075f, 0.05f), Quaternion.identity, blue);
        Shape(suit.transform, "Yellow console button", PrimitiveType.Sphere, new Vector3(-0.12f, 1.29f, 0.39f),
            new Vector3(0.07f, 0.07f, 0.05f), Quaternion.identity, yellow);
        Shape(suit.transform, "Red console button", PrimitiveType.Sphere, new Vector3(0f, 1.29f, 0.39f),
            new Vector3(0.07f, 0.07f, 0.05f), Quaternion.identity, red);

        TubeSegment(suit.transform, "Orange oxygen hose 1", new Vector3(0.19f, 1.5f, 0.4f), new Vector3(0.37f, 1.59f, 0.43f), 0.075f, orange);
        TubeSegment(suit.transform, "Orange oxygen hose 2", new Vector3(0.37f, 1.59f, 0.43f), new Vector3(0.56f, 1.51f, 0.4f), 0.075f, orange);
        TubeSegment(suit.transform, "Orange oxygen hose 3", new Vector3(0.56f, 1.51f, 0.4f), new Vector3(0.6f, 1.3f, 0.36f), 0.075f, orange);
        TubeSegment(suit.transform, "Orange oxygen hose 4", new Vector3(0.6f, 1.3f, 0.36f), new Vector3(0.51f, 1.12f, 0.3f), 0.075f, orange);

        Shape(suit.transform, "Right sleeve mission patch", PrimitiveType.Cube, new Vector3(0.63f, 1.29f, 0.13f),
            new Vector3(0.13f, 0.2f, 0.035f), Quaternion.Euler(0f, 0f, -8f), patchGreen);
        Shape(suit.transform, "Patch emblem", PrimitiveType.Sphere, new Vector3(0.63f, 1.3f, 0.155f),
            new Vector3(0.07f, 0.07f, 0.025f), Quaternion.identity, yellow);

        var mover = player.GetComponent<ExplorerMover>();
        if (mover == null) player.AddComponent<ExplorerMover>();
        SetLayerRecursively(player, player.layer);
    }

    private static void TubeSegment(Transform parent, string name, Vector3 start, Vector3 end, float radius, Material material)
    {
        Vector3 delta = end - start;
        Shape(parent, name, PrimitiveType.Capsule, (start + end) * 0.5f,
            new Vector3(radius * 2f, delta.magnitude * 0.5f + radius, radius * 2f),
            Quaternion.FromToRotation(Vector3.up, delta.normalized), material);
    }
    private static void Shape(Transform parent, string name, PrimitiveType primitive, Vector3 position,
        Vector3 scale, Quaternion rotation, Material material)
    {
        var item = GameObject.CreatePrimitive(primitive);
        item.name = name;
        item.transform.SetParent(parent, false);
        item.transform.localPosition = position;
        item.transform.localScale = scale;
        item.transform.localRotation = rotation;
        var collider = item.GetComponent<Collider>();
        if (collider != null) Object.DestroyImmediate(collider);
        var renderer = item.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.On;
        renderer.receiveShadows = true;
    }

    private static Material MakeMaterial(string name, Color color, float smoothness, bool transparent = false)
    {
        var path = "Assets/Materials/Generated/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            material = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }

        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
        if (transparent && material.HasProperty("_Surface"))
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_ZWrite", 0f);
            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
        }
        else if (!transparent)
        {
            if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 0f);
            if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 1f);
            if (material.HasProperty("_SrcBlend")) material.SetInt("_SrcBlend", (int)BlendMode.One);
            if (material.HasProperty("_DstBlend")) material.SetInt("_DstBlend", (int)BlendMode.Zero);
            if (material.HasProperty("_SrcBlendAlpha")) material.SetInt("_SrcBlendAlpha", (int)BlendMode.One);
            if (material.HasProperty("_DstBlendAlpha")) material.SetInt("_DstBlendAlpha", (int)BlendMode.Zero);
            material.SetOverrideTag("RenderType", "Opaque");
            material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Geometry;
        }
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void DestroyChild(Transform parent, string childName)
    {
        var child = parent.Find(childName);
        if (child != null) Object.DestroyImmediate(child.gameObject);
    }

    private static void SetLayerRecursively(GameObject root, int layer)
    {
        root.layer = layer;
        foreach (Transform child in root.transform)
            SetLayerRecursively(child.gameObject, layer);
    }
}
