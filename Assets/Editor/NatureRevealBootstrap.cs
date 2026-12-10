using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
internal static class NatureRevealBootstrap
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";
    private const string MaterialPath = "Assets/Materials";
    private const string MutexName = "Local\\Codex_NatureReveal_InitialBuild_60006";
    private const int BuildVersion = 2;
    private static bool scheduled;

    static NatureRevealBootstrap()
    {
        if (scheduled)
            return;
        scheduled = true;
        EditorApplication.delayCall += BuildIfNeeded;
    }

    private static void BuildIfNeeded()
    {
        if (EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode ||
            !File.Exists(Path.Combine(Application.dataPath, "Scenes/SampleScene.unity")))
            return;

        bool acquired = false;
        using (var mutex = new Mutex(false, MutexName))
        {
            try { acquired = mutex.WaitOne(0); }
            catch (AbandonedMutexException) { acquired = true; }
            if (!acquired)
                return;

            try
            {
                var preferenceKey = "NatureReveal_BuildVersion_" + Application.dataPath;
                if (EditorPrefs.GetInt(preferenceKey, 0) >= BuildVersion)
                    return;

                var current = EditorSceneManager.GetActiveScene();
                var scene = current.path == ScenePath
                    ? current
                    : EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

                ConfigureLayers();
                EnsureFolder("Assets/Materials");
                EnsureFolder("Assets/Materials/Generated");
                EnsureFolder("Assets/Models");
                EnsureFolder("Assets/Models/Generated");
                ConfigureRenderers();
                EnsureLowPolyMeshes();
                BuildScene(scene);
                AssetDatabase.SaveAssets();
                EditorSceneManager.SaveScene(scene);
                EditorPrefs.SetInt(preferenceKey, BuildVersion);
                Debug.Log("NatureReveal starter scene created. Press Play and explore the golden field markers.");
            }
            finally
            {
                mutex.ReleaseMutex();
            }
        }
    }

    private static void ConfigureLayers()
    {
        var asset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (asset == null || asset.Length == 0)
            return;
        var serialized = new SerializedObject(asset[0]);
        var layers = serialized.FindProperty("layers");
        if (layers != null && layers.arraySize > 9)
        {
            layers.GetArrayElementAtIndex(8).stringValue = "Revealing";
            layers.GetArrayElementAtIndex(9).stringValue = "Revealed";
        }

        var tags = serialized.FindProperty("tags");
        if (tags != null)
        {
            bool hasPlayer = false;
            for (int i = 0; i < tags.arraySize; i++)
                if (tags.GetArrayElementAtIndex(i).stringValue == "Player") hasPlayer = true;
            if (!hasPlayer)
            {
                tags.InsertArrayElementAtIndex(tags.arraySize);
                tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = "Player";
            }
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(asset[0]);
    }

    private static void ConfigureRenderers()
    {
        var hiddenShader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/RevealFullscreenBlur.shader");
        if (hiddenShader == null)
            hiddenShader = Shader.Find("NatureReveal/Stencil Masked Pixelation");
        if (hiddenShader == null)
            return;

        var hiddenMaterial = MakeBlurMaterial("Assets/Materials/M_RevealBlur_Hidden.mat", hiddenShader, 0);
        var revealingMaterial = MakeBlurMaterial("Assets/Materials/M_RevealBlur_Revealing.mat", hiddenShader, 2);
        ConfigureRenderer("Assets/Settings/PC_Renderer.asset", hiddenMaterial, revealingMaterial);
        ConfigureRenderer("Assets/Settings/Mobile_Renderer.asset", hiddenMaterial, revealingMaterial);
    }

    private static Material MakeBlurMaterial(string path, Shader shader, int stencilRef)
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        material.shader = shader;
        material.SetFloat("_StencilRef", stencilRef);
        material.SetFloat("_BlurRadius", 16f); // Serialized property retained as the pixel block size.
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void ConfigureRenderer(string path, Material hidden, Material revealing)
    {
        var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
        if (renderer == null)
            return;

        var rendererSettings = new SerializedObject(renderer);
        var mode = rendererSettings.FindProperty("m_RenderingMode");
        if (mode != null)
            mode.intValue = 0; // Forward: URP Deferred reserves stencil bits.
        rendererSettings.ApplyModifiedPropertiesWithoutUndo();

        RenameFeature(renderer, "Blur Hidden", "Pixelate Hidden");
        RenameFeature(renderer, "Blur Revealing", "Pixelate Revealing");
        if (!HasFeature(renderer, "Mark Revealed"))
            AddFeature(renderer, MakeMaskFeature("Mark Revealed", 9, 1));
        if (!HasFeature(renderer, "Mark Revealing"))
            AddFeature(renderer, MakeMaskFeature("Mark Revealing", 8, 2));
        if (!HasFeature(renderer, "Pixelate Hidden"))
            AddFeature(renderer, MakeBlurFeature("Pixelate Hidden", hidden));
        if (!HasFeature(renderer, "Pixelate Revealing"))
            AddFeature(renderer, MakeBlurFeature("Pixelate Revealing", revealing));
        renderer.SetDirty();
        EditorUtility.SetDirty(renderer);
    }

    private static bool HasFeature(ScriptableRendererData renderer, string featureName)
    {
        foreach (var feature in renderer.rendererFeatures)
            if (feature != null && feature.name == featureName)
                return true;
        return false;
    }

    private static void RenameFeature(ScriptableRendererData renderer, string oldName, string newName)
    {
        foreach (var feature in renderer.rendererFeatures)
        {
            if (feature == null || feature.name != oldName)
                continue;
            feature.name = newName;
            EditorUtility.SetDirty(feature);
            EditorUtility.SetDirty(renderer);
        }
    }

    private static void AddFeature(ScriptableRendererData renderer, ScriptableRendererFeature feature)
    {
        feature.hideFlags = HideFlags.HideInHierarchy;
        AssetDatabase.AddObjectToAsset(feature, renderer);
        renderer.rendererFeatures.Add(feature);
        feature.Create();
        EditorUtility.SetDirty(feature);
    }

    private static RenderObjects MakeMaskFeature(string featureName, int layer, int stencil)
    {
        var feature = ScriptableObject.CreateInstance<RenderObjects>();
        feature.name = featureName;
        var settings = feature.settings;
        settings.passTag = featureName;
        settings.Event = RenderPassEvent.AfterRenderingOpaques;
        settings.filterSettings.RenderQueueType = RenderQueueType.Opaque;
        settings.filterSettings.LayerMask = 1 << layer;
        settings.overrideMode = RenderObjects.RenderObjectsSettings.OverrideMaterialMode.None;
        settings.overrideDepthState = true;
        settings.enableWrite = false;
        settings.depthCompareFunction = CompareFunction.Equal;
        settings.stencilSettings.overrideStencilState = true;
        settings.stencilSettings.stencilReference = stencil;
        settings.stencilSettings.stencilCompareFunction = CompareFunction.Always;
        settings.stencilSettings.passOperation = StencilOp.Replace;
        settings.stencilSettings.failOperation = StencilOp.Keep;
        settings.stencilSettings.zFailOperation = StencilOp.Keep;
        return feature;
    }

    private static FullScreenPassRendererFeature MakeBlurFeature(string featureName, Material material)
    {
        var feature = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>();
        feature.name = featureName;
        feature.passMaterial = material;
        feature.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingPostProcessing;
        feature.requirements = ScriptableRenderPassInput.None;
        feature.fetchColorBuffer = true;
        feature.bindDepthStencilAttachment = true;
        feature.passIndex = 0;
        return feature;
    }

    private static void BuildScene(Scene scene)
    {
        foreach (var root in scene.GetRootGameObjects())
            if (root.name != "Main Camera" && root.name != "Directional Light" && root.name != "Global Volume")
                UnityEngine.Object.DestroyImmediate(root);

        var world = new GameObject("NatureRevealWorld");
        var grass = CreateMaterial("M_Meadow", Palette.Forest, 0.02f);
        var path = CreateMaterial("M_SandstonePath", Palette.Hex("#B89D6A"), 0.02f);
        var bark = CreateMaterial("M_WarmBark", Palette.Bark, 0.08f);
        var leaves = CreateMaterial("M_OakLeaves", Palette.Moss, 0.12f);
        var deepLeaves = CreateMaterial("M_DeepLeaves", Palette.DeepLeaf, 0.1f);
        var pond = CreateMaterial("M_PondWater", Palette.Water, 0.78f);
        var petal = CreateMaterial("M_Wildflower", Palette.Flower, 0.12f);
        var bird = CreateMaterial("M_Kingfisher", Palette.Hex("#397DA0"), 0.22f);
        var cream = CreateMaterial("M_Cream", Palette.Hex("#F1E6C9"), 0.12f);
        var marker = CreateMaterial("M_DiscoveryGold", Palette.Discovery, 0.12f);
        var pine = CreateMaterial("M_Pine", Palette.Hex("#315E4B"), 0.08f);
        var pineLight = CreateMaterial("M_PineLight", Palette.Hex("#527B55"), 0.1f);
        var rock = CreateMaterial("M_RiverStone", Palette.Hex("#79877A"), 0.08f);
        marker.EnableKeyword("_EMISSION");
        marker.SetColor("_EmissionColor", Palette.Discovery * 1.5f);

        CreatePrimitive("Meadow ground", PrimitiveType.Plane, world.transform,
            new Vector3(0f, -0.08f, 1f), new Vector3(5f, 1f, 4.4f), grass);
        CreatePrimitive("Pond", PrimitiveType.Sphere, world.transform,
            new Vector3(7f, -0.03f, 8.5f), new Vector3(7f, 0.12f, 5.1f), pond, false);
        CreateTrail(world.transform, path);
        CreateNaturalBackdrop(world.transform, bark, pine, pineLight, leaves, deepLeaves, rock, petal);
        CreateBackgroundOak(world.transform, new Vector3(-12f, 0f, 12f), bark, deepLeaves, 0.78f);
        CreateBackgroundOak(world.transform, new Vector3(12f, 0f, 14f), bark, leaves, 0.68f);
        CreateBackgroundOak(world.transform, new Vector3(-13f, 0f, -1f), bark, leaves, 0.58f);

        CreateOakDiscovery(world.transform, bark, leaves, deepLeaves);
        CreateBirdDiscovery(world.transform, bark, bird, cream);
        CreateButterflyDiscovery(world.transform, petal, deepLeaves, cream);
        CreateKoiDiscovery(world.transform, pond, Palette.Hex("#E78D5D"), cream);

        CreateMarker("Study the oak", new Vector3(-6f, 0f, -0.4f), "oak_01", marker);
        CreateMarker("Study the kingfisher", new Vector3(4f, 0f, -1f), "kingfisher_01", marker);
        CreateMarker("Study the butterfly", new Vector3(-1f, 0f, 6f), "butterfly_01", marker);
        CreateMarker("Study the koi", new Vector3(7f, 0f, 4.8f), "koi_01", marker);

        ConfigureCameraAndLight();
        var player = CreatePlayer();
        var rig = GameObject.Find("Main Camera")?.GetComponent<ExplorerCamera>();
        if (rig != null) rig.SetTarget(player.transform);
        CreateHud();
        var manager = new GameObject("RevealManager");
        manager.AddComponent<RevealManager>();

        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = player;
    }

    private static Material CreateMaterial(string name, Color color, float smoothness)
    {
        var path = MaterialPath + "/Generated/" + name + ".mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
            return existing;
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");
        var material = new Material(shader) { name = name };
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
        if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static GameObject CreatePrimitive(string name, PrimitiveType type, Transform parent,
        Vector3 position, Vector3 scale, Material material, bool keepCollider = true)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = scale;
        var renderer = go.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.On;
        renderer.receiveShadows = true;
        var filter = go.GetComponent<MeshFilter>();
        if (filter != null && type == PrimitiveType.Sphere && lowPolySphere != null)
            filter.sharedMesh = lowPolySphere;
        else if (filter != null && type == PrimitiveType.Cylinder && lowPolyCylinder != null)
            filter.sharedMesh = lowPolyCylinder;
        if (!keepCollider)
        {
            var collider = go.GetComponent<Collider>();
            if (collider != null) UnityEngine.Object.DestroyImmediate(collider);
        }
        return go;
    }

    private static GameObject CreateRevealRoot(string name, string id, Vector3 position)
    {
        var root = new GameObject(name);
        root.transform.position = position;
        var revealable = root.AddComponent<Revealable>();
        var serialized = new SerializedObject(revealable);
        serialized.FindProperty("revealId").stringValue = id;
        serialized.FindProperty("startRevealed").boolValue = false;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        return root;
    }

    private static void CreateBackgroundOak(Transform parent, Vector3 position, Material bark, Material leaf, float size)
    {
        var root = new GameObject("Soft-focus background oak");
        root.transform.SetParent(parent, false);
        root.transform.localPosition = position;
        CreatePrimitive("Trunk", PrimitiveType.Cylinder, root.transform,
            new Vector3(0f, 2.0f * size, 0f), new Vector3(0.48f * size, 2.0f * size, 0.48f * size), bark, false);
        CreatePrimitive("Canopy", PrimitiveType.Sphere, root.transform,
            new Vector3(0f, 4.4f * size, 0f), new Vector3(2.25f * size, 1.85f * size, 2.05f * size), leaf, false);
        CreatePrimitive("Canopy side", PrimitiveType.Sphere, root.transform,
            new Vector3(1.1f * size, 3.9f * size, 0.1f), new Vector3(1.35f * size, 1.2f * size, 1.45f * size), leaf, false);
    }

    private static void CreateOakDiscovery(Transform parent, Material bark, Material leaf, Material deepLeaf)
    {
        var root = CreateRevealRoot("Discovery • Old oak", "oak_01", new Vector3(-6f, 0f, 2f));
        root.transform.SetParent(parent, true);
        CreatePrimitive("Warm trunk", PrimitiveType.Cylinder, root.transform,
            new Vector3(0f, 2.0f, 0f), new Vector3(0.72f, 2.0f, 0.72f), bark, false);
        CreatePrimitive("Tall crown", PrimitiveType.Sphere, root.transform,
            new Vector3(0f, 4.6f, 0f), new Vector3(3.6f, 2.45f, 3.1f), leaf, false);
        CreatePrimitive("Low crown left", PrimitiveType.Sphere, root.transform,
            new Vector3(-1.65f, 3.7f, 0.05f), new Vector3(2.0f, 1.55f, 2.0f), deepLeaf, false);
        CreatePrimitive("Low crown right", PrimitiveType.Sphere, root.transform,
            new Vector3(1.65f, 3.8f, 0.25f), new Vector3(2.0f, 1.7f, 1.9f), leaf, false);
        CreateWildflower(root.transform, new Vector3(1.8f, 0.35f, -0.7f), Palette.Hex("#E9A17E"));
        CreateWildflower(root.transform, new Vector3(-2.1f, 0.3f, 0.5f), Palette.Hex("#E9D18B"));
    }

    private static void CreateBirdDiscovery(Transform parent, Material bark, Material blue, Material cream)
    {
        var perch = new GameObject("Kingfisher lookout");
        perch.transform.SetParent(parent, false);
        perch.transform.localPosition = new Vector3(4f, 0f, 2f);
        CreatePrimitive("Perch trunk", PrimitiveType.Cylinder, perch.transform,
            new Vector3(0f, 2.2f, 0f), new Vector3(0.28f, 2.2f, 0.3f), bark, false);
        CreatePrimitive("Branch", PrimitiveType.Cylinder, perch.transform,
            new Vector3(0.35f, 3.75f, 0f), new Vector3(0.18f, 1.0f, 0.18f), bark, false).transform.localRotation = Quaternion.Euler(0f, 0f, 72f);
        var root = CreateRevealRoot("Discovery • Kingfisher", "kingfisher_01", new Vector3(4.35f, 4.1f, 2f));
        root.transform.SetParent(parent, true);
        CreatePrimitive("Blue body", PrimitiveType.Sphere, root.transform, Vector3.zero,
            new Vector3(0.62f, 0.42f, 0.92f), blue, false);
        CreatePrimitive("Cream chest", PrimitiveType.Sphere, root.transform, new Vector3(0f, -0.1f, 0.18f),
            new Vector3(0.42f, 0.29f, 0.49f), cream, false);
        CreatePrimitive("Head", PrimitiveType.Sphere, root.transform, new Vector3(0f, 0.42f, 0.45f),
            new Vector3(0.48f, 0.45f, 0.48f), blue, false);
        CreatePrimitive("Beak", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.36f, 0.84f),
            new Vector3(0.16f, 0.48f, 0.16f), PaletteMaterial("M_DiscoveryGold"), false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
    }

    private static void CreateButterflyDiscovery(Transform parent, Material petal, Material body, Material cream)
    {
        var root = CreateRevealRoot("Discovery • Blue butterfly", "butterfly_01", new Vector3(-1f, 1.55f, 8f));
        root.transform.SetParent(parent, true);
        CreatePrimitive("Flower stem", PrimitiveType.Cylinder, root.transform,
            new Vector3(0f, -1.05f, 0f), new Vector3(0.06f, 1.0f, 0.06f), PaletteMaterial("M_DeepLeaves"), false);
        CreatePrimitive("Flower head", PrimitiveType.Sphere, root.transform,
            new Vector3(0f, -0.15f, 0f), new Vector3(0.72f, 0.18f, 0.72f), petal, false);
        CreatePrimitive("Butterfly body", PrimitiveType.Capsule, root.transform,
            new Vector3(0f, 0.75f, 0f), new Vector3(0.12f, 0.55f, 0.13f), body, false);
        CreatePrimitive("Wing left", PrimitiveType.Sphere, root.transform,
            new Vector3(-0.34f, 0.83f, 0f), new Vector3(0.56f, 0.54f, 0.12f), PaletteMaterial("M_Kingfisher"), false).transform.localRotation = Quaternion.Euler(0f, 0f, -19f);
        CreatePrimitive("Wing right", PrimitiveType.Sphere, root.transform,
            new Vector3(0.34f, 0.83f, 0f), new Vector3(0.56f, 0.54f, 0.12f), PaletteMaterial("M_Kingfisher"), false).transform.localRotation = Quaternion.Euler(0f, 0f, 19f);
        CreatePrimitive("Wing spot left", PrimitiveType.Sphere, root.transform,
            new Vector3(-0.34f, 0.83f, 0.075f), new Vector3(0.19f, 0.2f, 0.06f), cream, false);
        CreatePrimitive("Wing spot right", PrimitiveType.Sphere, root.transform,
            new Vector3(0.34f, 0.83f, 0.075f), new Vector3(0.19f, 0.2f, 0.06f), cream, false);
    }

    private static void CreateKoiDiscovery(Transform parent, Material water, Color koi, Material cream)
    {
        var root = CreateRevealRoot("Discovery • Pond koi", "koi_01", new Vector3(7f, 0.23f, 8.5f));
        root.transform.SetParent(parent, true);
        CreatePrimitive("Koi body", PrimitiveType.Sphere, root.transform,
            new Vector3(0f, 0f, 0f), new Vector3(0.48f, 0.28f, 1.1f), CreateMaterial("M_Koi", koi, 0.2f), false);
        CreatePrimitive("Koi cream patch", PrimitiveType.Sphere, root.transform,
            new Vector3(0f, 0.13f, 0.2f), new Vector3(0.39f, 0.12f, 0.47f), cream, false);
        CreatePrimitive("Tail", PrimitiveType.Cylinder, root.transform,
            new Vector3(0f, 0f, -0.82f), new Vector3(0.42f, 0.12f, 0.3f), CreateMaterial("M_Koi", koi, 0.2f), false).transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        CreatePrimitive("Pond reed", PrimitiveType.Cylinder, root.transform,
            new Vector3(1.05f, 0.42f, -0.2f), new Vector3(0.035f, 0.48f, 0.035f), PaletteMaterial("M_DeepLeaves"), false);
        CreatePrimitive("Lily pad", PrimitiveType.Sphere, root.transform,
            new Vector3(1.12f, 0.04f, 0.48f), new Vector3(0.48f, 0.06f, 0.35f), PaletteMaterial("M_OakLeaves"), false);
    }

    private static void CreateWildflower(Transform parent, Vector3 local, Color color)
    {
        var stemMaterial = PaletteMaterial("M_DeepLeaves");
        var flowerMaterial = CreateMaterial("M_Flower_" + ColorUtility.ToHtmlStringRGB(color), color, 0.15f);
        CreatePrimitive("Stem", PrimitiveType.Cylinder, parent, local + Vector3.up * 0.35f,
            new Vector3(0.035f, 0.35f, 0.035f), stemMaterial, false);
        CreatePrimitive("Bloom", PrimitiveType.Sphere, parent, local + Vector3.up * 0.78f,
            new Vector3(0.28f, 0.22f, 0.28f), flowerMaterial, false);
    }

    private static void CreateTrail(Transform parent, Material material)
    {
        for (int i = 0; i < 9; i++)
        {
            var z = -12f + i * 3.4f;
            var x = Mathf.Sin(i * 0.53f) * 1.3f;
            var tile = CreatePrimitive("Meandering trail", PrimitiveType.Cube, parent,
                new Vector3(x, -0.018f, z), new Vector3(3.2f, 0.035f, 3.8f), material, false);
            tile.transform.localRotation = Quaternion.Euler(0f, (i % 2 == 0 ? 8f : -7f), 0f);
        }
    }

    private static Mesh lowPolySphere;
    private static Mesh lowPolyCylinder;
    private static Mesh lowPolyCone;

    private static void EnsureLowPolyMeshes()
    {
        lowPolySphere = GetOrCreateMesh("Assets/Models/Generated/LowPoly_Icosphere.asset", BuildIcosphere());
        lowPolyCylinder = GetOrCreateMesh("Assets/Models/Generated/LowPoly_OctagonalCylinder.asset", BuildCylinder(8));
        lowPolyCone = GetOrCreateMesh("Assets/Models/Generated/LowPoly_HexCone.asset", BuildCone(6));
    }

    private static Mesh GetOrCreateMesh(string path, Mesh generated)
    {
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null)
        {
            UnityEngine.Object.DestroyImmediate(generated);
            return existing;
        }
        generated.name = Path.GetFileNameWithoutExtension(path);
        AssetDatabase.CreateAsset(generated, path);
        return generated;
    }

    private static Mesh BuildIcosphere()
    {
        float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
        var points = new[]
        {
            new Vector3(-1,t,0), new Vector3(1,t,0), new Vector3(-1,-t,0), new Vector3(1,-t,0),
            new Vector3(0,-1,t), new Vector3(0,1,t), new Vector3(0,-1,-t), new Vector3(0,1,-t),
            new Vector3(t,0,-1), new Vector3(t,0,1), new Vector3(-t,0,-1), new Vector3(-t,0,1)
        };
        var faces = new[]
        {
            0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11,
            1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
            3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9,
            4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
        };
        var vertices = new List<Vector3>(faces.Length);
        var indices = new List<int>(faces.Length);
        for (int i = 0; i < faces.Length; i++)
        {
            vertices.Add(points[faces[i]].normalized);
            indices.Add(i);
        }
        var mesh = new Mesh { name = "LowPoly Icosphere" };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(indices, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Mesh BuildCylinder(int sides)
    {
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        for (int i = 0; i < sides; i++)
        {
            float a0 = i * Mathf.PI * 2f / sides;
            float a1 = (i + 1) * Mathf.PI * 2f / sides;
            var b0 = new Vector3(Mathf.Cos(a0), -1f, Mathf.Sin(a0));
            var b1 = new Vector3(Mathf.Cos(a1), -1f, Mathf.Sin(a1));
            var t0 = new Vector3(b0.x, 1f, b0.z);
            var t1 = new Vector3(b1.x, 1f, b1.z);
            int start = vertices.Count;
            vertices.Add(b0); vertices.Add(t0); vertices.Add(t1); vertices.Add(b1);
            triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });

            start = vertices.Count;
            vertices.Add(Vector3.up); vertices.Add(t1); vertices.Add(t0);
            triangles.AddRange(new[] { start, start + 1, start + 2 });
            start = vertices.Count;
            vertices.Add(Vector3.down); vertices.Add(b0); vertices.Add(b1);
            triangles.AddRange(new[] { start, start + 1, start + 2 });
        }
        var mesh = new Mesh { name = "LowPoly Octagonal Cylinder" };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Mesh BuildCone(int sides)
    {
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        var tip = new Vector3(0f, 1f, 0f);
        for (int i = 0; i < sides; i++)
        {
            float a0 = i * Mathf.PI * 2f / sides;
            float a1 = (i + 1) * Mathf.PI * 2f / sides;
            var p0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
            var p1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
            int start = vertices.Count;
            vertices.Add(p0); vertices.Add(tip); vertices.Add(p1);
            triangles.AddRange(new[] { start, start + 1, start + 2 });
            start = vertices.Count;
            vertices.Add(Vector3.zero); vertices.Add(p0); vertices.Add(p1);
            triangles.AddRange(new[] { start, start + 1, start + 2 });
        }
        var mesh = new Mesh { name = "LowPoly Hex Cone" };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void CreateLowPolyCone(string name, Transform parent, Vector3 position,
        Vector3 scale, Material material)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = scale;
        go.GetComponent<MeshFilter>().sharedMesh = lowPolyCone;
        var renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.On;
        renderer.receiveShadows = true;
    }

    private static void CreateNaturalBackdrop(Transform parent, Material bark, Material pine,
        Material pineLight, Material leaf, Material deepLeaf, Material rock, Material flowers)
    {
        var trees = new[]
        {
            new Vector3(-19f,0f,-7f), new Vector3(-21f,0f,2f), new Vector3(-18f,0f,15f),
            new Vector3(-11f,0f,20f), new Vector3(-2f,0f,21f), new Vector3(8f,0f,20f),
            new Vector3(17f,0f,17f), new Vector3(21f,0f,9f), new Vector3(20f,0f,-1f),
            new Vector3(17f,0f,-8f), new Vector3(-17f,0f,-13f), new Vector3(16f,0f,-13f)
        };
        for (int i = 0; i < trees.Length; i++)
        {
            float size = 0.8f + (i % 4) * 0.13f;
            var tree = new GameObject("Faceted pine " + (i + 1).ToString("00"));
            tree.transform.SetParent(parent, false);
            tree.transform.localPosition = trees[i];
            CreatePrimitive("Eight-sided trunk", PrimitiveType.Cylinder, tree.transform,
                new Vector3(0f, 0.9f * size, 0f), new Vector3(0.24f * size, 0.9f * size, 0.24f * size), bark, false);
            CreateLowPolyCone("Lower boughs", tree.transform, new Vector3(0f, 0.75f * size, 0f),
                new Vector3(1.22f * size, 1.55f * size, 1.22f * size), i % 3 == 0 ? pineLight : pine);
            CreateLowPolyCone("Middle boughs", tree.transform, new Vector3(0f, 1.45f * size, 0f),
                new Vector3(0.94f * size, 1.52f * size, 0.94f * size), i % 2 == 0 ? pine : leaf);
            CreateLowPolyCone("Top boughs", tree.transform, new Vector3(0f, 2.2f * size, 0f),
                new Vector3(0.64f * size, 1.3f * size, 0.64f * size), i % 4 == 0 ? pineLight : deepLeaf);
        }

        var rocks = new[]
        {
            new Vector3(-11f,0.16f,1f), new Vector3(12f,0.12f,1f), new Vector3(-14f,0.18f,8f),
            new Vector3(13f,0.16f,12f), new Vector3(10f,0.12f,5f), new Vector3(-10f,0.13f,12f),
            new Vector3(-17f,0.1f,-4f), new Vector3(16f,0.1f,-5f)
        };
        for (int i = 0; i < rocks.Length; i++)
            CreatePrimitive("Faceted river stone", PrimitiveType.Sphere, parent, rocks[i],
                new Vector3(0.6f + (i % 3) * 0.16f, 0.35f + (i % 2) * 0.1f, 0.5f), rock, false);

        for (int i = 0; i < 10; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            float z = -10f + i * 2.7f;
            var bush = CreatePrimitive("Low-poly fern clump", PrimitiveType.Sphere, parent,
                new Vector3(side * (12f + (i % 3)), 0.34f, z),
                new Vector3(1.5f, 0.68f, 1.15f), i % 2 == 0 ? leaf : deepLeaf, false);
            bush.transform.localRotation = Quaternion.Euler(0f, i * 23f, 0f);
        }
    }

    private static void CreateMarker(string title, Vector3 position, string revealId, Material material)
    {
        var marker = new GameObject("Field marker • " + title);
        marker.transform.position = position;
        marker.layer = 9;
        var sphere = CreatePrimitive("Golden light", PrimitiveType.Sphere, marker.transform,
            new Vector3(0f, 0.38f, 0f), new Vector3(0.5f, 0.5f, 0.5f), material, false);
        sphere.transform.localScale = new Vector3(0.48f, 0.48f, 0.48f);
        sphere.layer = marker.layer;
        var trigger = marker.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 1.9f;
        var triggerBody = marker.AddComponent<Rigidbody>();
        triggerBody.isKinematic = true;
        triggerBody.useGravity = false;
        var component = marker.AddComponent<RevealTrigger>();
        component.SetRevealIds(revealId);
        var light = marker.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = Palette.Discovery;
        light.intensity = 0.5f;
        light.range = 3.0f;
        light.shadows = LightShadows.None;
    }

    private static Material PaletteMaterial(string name)
    {
        var path = MaterialPath + "/Generated/" + name + ".mat";
        return AssetDatabase.LoadAssetAtPath<Material>(path);
    }

    private static GameObject CreatePlayer()
    {
        var player = new GameObject("Field researcher");
        player.tag = "Player";
        player.layer = 9;
        player.transform.position = new Vector3(0f, 0f, -11f);
        var controller = player.AddComponent<CharacterController>();
        controller.height = 1.7f;
        controller.radius = 0.34f;
        controller.center = new Vector3(0f, 0.85f, 0f);
        controller.stepOffset = 0.3f;
        CreatePrimitive("Field coat", PrimitiveType.Capsule, player.transform,
            new Vector3(0f, 0.9f, 0f), new Vector3(0.58f, 0.88f, 0.58f), CreateMaterial("M_FieldCoat", Palette.Hex("#D8B777"), 0.1f), false);
        CreatePrimitive("Head", PrimitiveType.Sphere, player.transform,
            new Vector3(0f, 1.68f, 0.06f), new Vector3(0.43f, 0.42f, 0.43f), CreateMaterial("M_FieldHat", Palette.Hex("#536B59"), 0.08f), false);
        CreatePrimitive("Field hat brim", PrimitiveType.Cylinder, player.transform,
            new Vector3(0f, 1.76f, 0.06f), new Vector3(0.36f, 0.04f, 0.36f), CreateMaterial("M_FieldHat", Palette.Hex("#536B59"), 0.08f), false);
        foreach (Transform child in player.transform)
            child.gameObject.layer = player.layer;
        player.AddComponent<ExplorerMover>();
        return player;
    }

    private static void ConfigureCameraAndLight()
    {
        var cameraObject = GameObject.Find("Main Camera");
        if (cameraObject == null)
        {
            cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
        }
        var camera = cameraObject.GetComponent<Camera>();
        camera.fieldOfView = 58f;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 90f;
        camera.backgroundColor = Palette.Hex("#C1D5C4");
        camera.clearFlags = CameraClearFlags.Skybox;
        cameraObject.transform.position = new Vector3(0f, 4.2f, -18f);
        cameraObject.transform.rotation = Quaternion.Euler(17f, 0f, 0f);
        var additional = cameraObject.GetComponent<UniversalAdditionalCameraData>();
        if (additional == null) additional = cameraObject.AddComponent<UniversalAdditionalCameraData>();
        additional.renderPostProcessing = true;
        var follow = cameraObject.GetComponent<ExplorerCamera>();
        if (follow == null) follow = cameraObject.AddComponent<ExplorerCamera>();

        var sunObject = GameObject.Find("Directional Light");
        if (sunObject == null)
        {
            sunObject = new GameObject("Directional Light");
            sunObject.AddComponent<Light>();
        }
        var sun = sunObject.GetComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = Palette.Hex("#FFF0D5");
        sun.intensity = 1.2f;
        sun.shadows = LightShadows.Soft;
        sunObject.transform.rotation = Quaternion.Euler(42f, -32f, 0f);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Palette.Hex("#AFC7C6");
        RenderSettings.ambientEquatorColor = Palette.Hex("#91A78D");
        RenderSettings.ambientGroundColor = Palette.Hex("#495A47");
        RenderSettings.fog = true;
        RenderSettings.fogColor = Palette.Hex("#AFC5BC");
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.003f;

    }

    private static void CreateHud()
    {
        var canvasObject = new GameObject("Field notes HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600f, 900f);
        scaler.matchWidthOrHeight = 0.5f;

        var panelObject = new GameObject("Field notes panel", typeof(RectTransform), typeof(Image));
        panelObject.transform.SetParent(canvasObject.transform, false);
        var panelRect = panelObject.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0f, 1f);
        panelRect.anchorMax = new Vector2(0f, 1f);
        panelRect.pivot = new Vector2(0f, 1f);
        panelRect.anchoredPosition = new Vector2(28f, -28f);
        panelRect.sizeDelta = new Vector2(470f, 142f);
        panelObject.GetComponent<Image>().color = new Color(0.09f, 0.16f, 0.13f, 0.86f);

        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var title = MakeHudText("Objective", panelObject.transform, font, 22, Palette.Hex("#F3CE74"),
            new Vector2(20f, -16f), new Vector2(430f, 66f), TextAnchor.UpperLeft);
        title.fontStyle = FontStyle.Bold;
        title.text = "FIELD NOTES  0 / 4\nWalk into a golden marker to study a discovery.";
        var notes = MakeHudText("Discoveries", panelObject.transform, font, 16, Palette.Hex("#F0EAD8"),
            new Vector2(20f, -88f), new Vector2(430f, 43f), TextAnchor.UpperLeft);
        notes.text = "WASD / arrows  ·  Explore";

        var hud = canvasObject.AddComponent<ExplorerHud>();
        hud.Setup(title, notes);
    }

    private static Text MakeHudText(string name, Transform parent, Font font, int size, Color color,
        Vector2 position, Vector2 dimensions, TextAnchor alignment)
    {
        var textObject = new GameObject(name, typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(parent, false);
        var rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = dimensions;
        var text = textObject.GetComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    private static void EnsureFolder(string path)
    {
        var fullPath = Path.Combine(Directory.GetCurrentDirectory(), path);
        if (!Directory.Exists(fullPath))
            AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace('\\', '/'), Path.GetFileName(path));
    }
}
