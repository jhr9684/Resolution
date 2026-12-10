#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using sc.terrain.vegetationspawner;

[InitializeOnLoad]
internal static class NatureRevealVegetationSetup
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";
    private const string DataPath = "Assets/VegetationSpawner/Generated/NatureReveal_VegetationTerrain.asset";
    private const string TerrainMaskGrassPath = "Assets/VegetationSpawner/Generated/TL_GrassMask.terrainlayer";
    private const string TerrainMaskTreesPath = "Assets/VegetationSpawner/Generated/TL_TreeMask.terrainlayer";
    private const string TerrainMaskBarePath = "Assets/VegetationSpawner/Generated/TL_BareMask.terrainlayer";
    private const string GrassPrefabPath = "Assets/Polytope Studio/Lowpoly_Demos/Environment_Free/Helpers/PT_Grass_02_v2.prefab";
    private const string PinePrefabPath = "Assets/Polytope Studio/Lowpoly_Environments/Prefabs/Trees/PT_Pine_Tree_03_green.prefab";
    private const string BroadleafPrefabPath = "Assets/Polytope Studio/Lowpoly_Environments/Prefabs/Trees/PT_Fruit_Tree_01_green.prefab";
    private const string GrassTexturePath = "Assets/Polytope Studio/Lowpoly_Environments/Sources/Textures/PT_Ground_Grass_Green_01.png";
    private const string PreferenceKeyPrefix = "NatureReveal.VegetationSetup.";

    static NatureRevealVegetationSetup()
    {
        EditorApplication.delayCall += BuildIfNeeded;
    }

    private static void BuildIfNeeded()
    {
        if (EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        string preferenceKey = PreferenceKeyPrefix + Application.dataPath;
        if (EditorPrefs.GetBool(preferenceKey, false))
            return;

        EditorPrefs.SetBool(preferenceKey, true);
        Scene originalActive = SceneManager.GetActiveScene();
        Scene targetScene = SceneManager.GetSceneByPath(ScenePath);
        bool openedAdditively = !targetScene.IsValid() || !targetScene.isLoaded;

        try
        {
            if (openedAdditively)
                targetScene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(targetScene);

            if (GameObject.Find("Vegetation Spawner • Meadow") != null)
            {
                Debug.Log("Nature Reveal vegetation setup already exists; no duplicates were added.");
                return;
            }

            BuildVegetation(targetScene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(targetScene);
            Debug.Log("Nature Reveal vegetation generated with Vegetation Spawner: grass and additional low-poly trees.");
        }
        catch (Exception exception)
        {
            EditorPrefs.SetBool(preferenceKey, false);
            Debug.LogException(exception);
        }
        finally
        {
            if (openedAdditively && targetScene.IsValid() && targetScene.isLoaded)
            {
                if (originalActive.IsValid() && originalActive.isLoaded)
                    SceneManager.SetActiveScene(originalActive);
                EditorSceneManager.CloseScene(targetScene, false);
            }
        }
    }

    private static void BuildVegetation(Scene scene)
    {
        var grassPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GrassPrefabPath);
        var pinePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PinePrefabPath);
        var broadleafPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BroadleafPrefabPath);
        var grassTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(GrassTexturePath);
        if (grassPrefab == null || pinePrefab == null || broadleafPrefab == null || grassTexture == null)
            throw new InvalidOperationException("A vegetation prefab or grass texture was not found. Check the imported Low Poly Nature assets.");

        var world = GameObject.Find("NatureRevealWorld");
        if (world == null)
            throw new InvalidOperationException("NatureRevealWorld was not found in SampleScene.");

        TerrainData terrainData = AssetDatabase.LoadAssetAtPath<TerrainData>(DataPath);
        if (terrainData == null)
        {
            terrainData = new TerrainData { name = "NatureReveal_VegetationTerrain" };
            AssetDatabase.CreateAsset(terrainData, DataPath);
        }

        terrainData.heightmapResolution = 33;
        terrainData.alphamapResolution = 128;
        terrainData.baseMapResolution = 64;
        terrainData.size = new Vector3(50f, 2f, 44f);
        terrainData.SetHeights(0, 0, new float[33, 33]);

        var grassLayer = EnsureLayer(TerrainMaskGrassPath, "Vegetation grass mask", grassTexture);
        var treeLayer = EnsureLayer(TerrainMaskTreesPath, "Vegetation tree mask", grassTexture);
        var bareLayer = EnsureLayer(TerrainMaskBarePath, "Vegetation clear mask", grassTexture);
        terrainData.terrainLayers = new[] { grassLayer, treeLayer, bareLayer };
        PaintMasks(terrainData);
        terrainData.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
        terrainData.SetDetailResolution(128, 16);

        var terrainObject = Terrain.CreateTerrainGameObject(terrainData);
        terrainObject.name = "Vegetation Spawner Terrain • hidden surface";
        terrainObject.transform.SetParent(world.transform, true);
        terrainObject.transform.position = new Vector3(-25f, -0.08f, -21f);
        var terrain = terrainObject.GetComponent<Terrain>();
        terrain.drawHeightmap = false;
        terrain.drawTreesAndFoliage = true;
        terrain.drawInstanced = true;
        terrain.detailObjectDistance = 70f;
        terrain.detailObjectDensity = 0.78f;
        terrain.treeDistance = 90f;
        terrain.treeBillboardDistance = 60f;
        terrain.treeMaximumFullLODCount = 64;

        var spawnerObject = new GameObject("Vegetation Spawner • Meadow");
        spawnerObject.transform.SetParent(world.transform, false);
        var spawner = spawnerObject.AddComponent<VegetationSpawner>();
        spawner.seed = 51827;
        spawner.terrains.Clear();
        spawner.terrains.Add(terrain);
        spawner.visibleTerrainsOnly = false;
        spawner.detailResolution = 128;
        spawner.grassPatchSize = 16;
        spawner.autoRespawnTrees = false;
        spawner.terrainSettings.drawTreesAndFoliage = true;
        spawner.terrainSettings.detailScattermode = DetailScatterMode.InstanceCountMode;
        spawner.terrainSettings.grassDistance = 70f;
        spawner.terrainSettings.grassDensity = 0.78f;
        spawner.terrainSettings.treeDistance = 90f;
        spawner.terrainSettings.billboardStart = 60f;
        spawner.terrainSettings.maxMeshTrees = 64;
        spawner.CopySettingsToTerrains();
        terrain.drawHeightmap = false;

        var grass = new SpawnerBase.GrassPrefab
        {
            enabled = true,
            name = "Low-poly meadow grass",
            seed = 28031,
            probability = 42f,
            collisionCheck = false,
            rejectUnderwater = false,
            heightRange = new Vector2(-1f, 2f),
            slopeRange = new Vector2(0f, 28f),
            curvatureRange = new Vector2(0f, 1f),
            type = SpawnerBase.GrassType.Mesh,
            renderAsBillboard = false,
            prefab = grassPrefab,
            gpuInstancing = true,
            useDensityScaling = true,
            density = 0.8f,
            minMaxHeight = new Vector2(0.65f, 0.95f),
            minMaxWidth = new Vector2(0.7f, 1.05f),
            noiseSize = 0.12f,
            mainColor = Color.white,
            secondaryColor = Color.white,
            linkColors = true
        };
        grass.layerMasks.Add(new SpawnerBase.TerrainLayerMask("Grass areas", 0, 0f));
        spawner.grassPrefabs.Clear();
        spawner.grassPrefabs.Add(grass);
        spawner.SetDetailResolution();
        spawner.RefreshGrassPrototypes();

        var trees = SpawnerBase.TreeType.New(pinePrefab);
        trees.name = "Low-poly forest edge";
        trees.seed = 42017;
        trees.probability = 78f;
        trees.distance = 4.8f;
        trees.scaleRange = new Vector2(0.68f, 0.86f);
        trees.sinkAmount = 0f;
        trees.heightRange = new Vector2(-1f, 2f);
        trees.slopeRange = new Vector2(0f, 25f);
        trees.curvatureRange = new Vector2(0f, 1f);
        trees.layerMasks.Add(new SpawnerBase.TerrainLayerMask("Tree patches", 1, 0f));
        trees.prefabs[0].probability = 62f;
        trees.prefabs.Add(new SpawnerBase.TreePrefab { prefab = broadleafPrefab, probability = 38f });
        spawner.treeTypes.Clear();
        spawner.treeTypes.Add(trees);
        spawner.RefreshTreePrefabs();

        spawner.RespawnTerrain(terrain, true, true);
        terrain.drawHeightmap = false;
        terrain.drawTreesAndFoliage = true;
        terrain.drawInstanced = true;
        EditorUtility.SetDirty(terrainData);
        EditorUtility.SetDirty(terrain);
        EditorUtility.SetDirty(spawner);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"Vegetation Spawner placed {grass.instanceCount} grass patches and {trees.instanceCount} additional trees.");
    }

    private static TerrainLayer EnsureLayer(string path, string layerName, Texture2D texture)
    {
        var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
        if (layer == null)
        {
            layer = new TerrainLayer { name = layerName };
            AssetDatabase.CreateAsset(layer, path);
        }
        layer.name = layerName;
        layer.diffuseTexture = texture;
        layer.tileSize = new Vector2(12f, 12f);
        EditorUtility.SetDirty(layer);
        return layer;
    }

    private static void PaintMasks(TerrainData data)
    {
        int resolution = data.alphamapResolution;
        var map = new float[resolution, resolution, 3];
        for (int zIndex = 0; zIndex < resolution; zIndex++)
        {
            float z = -21f + (44f * zIndex / (resolution - 1f));
            for (int xIndex = 0; xIndex < resolution; xIndex++)
            {
                float x = -25f + (50f * xIndex / (resolution - 1f));
                bool clear = IsClearArea(x, z);
                bool grass = !clear;
                bool trees = IsTreeArea(x, z) && !clear;

                if (grass && trees)
                {
                    map[zIndex, xIndex, 0] = 0.5f;
                    map[zIndex, xIndex, 1] = 0.5f;
                }
                else if (grass)
                {
                    map[zIndex, xIndex, 0] = 1f;
                }
                else if (trees)
                {
                    map[zIndex, xIndex, 1] = 1f;
                }
                else
                {
                    map[zIndex, xIndex, 2] = 1f;
                }
            }
        }
        data.SetAlphamaps(0, 0, map);
    }

    private static bool IsClearArea(float x, float z)
    {
        var point = new Vector2(x, z);
        if (point.magnitude < 3.2f) return true;                     // player spawn
        if (Vector2.Distance(point, new Vector2(-6f, 2f)) < 4.1f) return true;  // oak discovery
        if (Vector2.Distance(point, new Vector2(4f, 2f)) < 3.4f) return true;   // robin perch
        if (Vector2.Distance(point, new Vector2(-1f, 8f)) < 2.8f) return true;  // butterfly
        float pondX = (x - 7f) / 5f;
        float pondZ = (z - 8.5f) / 3.7f;
        if (pondX * pondX + pondZ * pondZ < 1.12f) return true;

        for (int i = 0; i < 9; i++)
        {
            float pathZ = -12f + i * 3.4f;
            float pathX = Mathf.Sin(i * 0.53f) * 1.3f;
            if (Vector2.Distance(point, new Vector2(pathX, pathZ)) < 2.45f) return true;
        }
        return false;
    }

    private static bool IsTreeArea(float x, float z)
    {
        if (Mathf.Abs(x) < 8.2f || Mathf.Abs(x) > 17.3f || z < -18f || z > 18f)
            return false;

        Vector2 point = new Vector2(x, z);
        Vector2[] establishedPines =
        {
            new Vector2(-19f, -7f), new Vector2(-21f, 2f), new Vector2(-18f, 15f),
            new Vector2(-11f, 20f), new Vector2(-2f, 21f), new Vector2(8f, 20f),
            new Vector2(17f, 17f), new Vector2(21f, 9f), new Vector2(20f, -1f),
            new Vector2(17f, -8f), new Vector2(-17f, -13f), new Vector2(16f, -13f)
        };
        foreach (var center in establishedPines)
            if (Vector2.Distance(point, center) < 2.7f) return false;

        Vector2[] establishedOaks =
        {
            new Vector2(-12f, 12f), new Vector2(12f, 14f), new Vector2(-13f, -1f),
            new Vector2(-6f, 2f)
        };
        foreach (var center in establishedOaks)
            if (Vector2.Distance(point, center) < 3.8f) return false;

        for (int i = 0; i < 10; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            float bushX = side * (12f + (i % 3));
            float bushZ = -10f + i * 2.7f;
            if (Vector2.Distance(point, new Vector2(bushX, bushZ)) < 1.7f) return false;
        }
        return true;
    }
}
#endif
