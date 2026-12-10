using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
internal static class NaturePackImporter
{
    private const string MainPackage = @"C:\Users\jhr96\AppData\Roaming\Unity\Asset Store-5.x\Polytope Studio\3D ModelsEnvironments\Low Poly Environment - Nature Free - LOWPOLY MEDIEVAL FANTASY SERIES.unitypackage";
    private const string StageKey = "NatureReveal_NaturePackImportStage";
    private static bool registered;

    static NaturePackImporter()
    {
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
    }

    private static void Tick()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        int stage = EditorPrefs.GetInt(StageKey, 0);
        if (stage >= 3)
        {
            EditorApplication.update -= Tick;
            return;
        }

        if (stage == 0)
        {
            // If the package has already been placed in Assets, avoid asking Unity to import it a second time.
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PackPaths.PineTree) != null)
            {
                EditorPrefs.SetInt(StageKey, 1);
                StartUrpVariant();
                return;
            }
            if (!File.Exists(MainPackage))
            {
                Debug.LogError("Nature pack package file was not found in the Unity Asset Store cache.");
                EditorPrefs.SetInt(StageKey, 99);
                EditorApplication.update -= Tick;
                return;
            }
            EditorPrefs.SetInt(StageKey, 1);
            Subscribe();
            AssetDatabase.ImportPackage(MainPackage, false);
            Debug.Log("Importing Low Poly Environment - Nature Free into the NatureReveal project.");
        }
        else if (stage == 1)
        {
            Subscribe();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PackPaths.PineTree);
            if (prefab != null && !AssetDatabase.IsAssetImportWorkerProcess())
                StartUrpVariant();
        }
        else if (stage == 2)
        {
            Subscribe();
            if (AssetDatabase.LoadAssetAtPath<Material>(PackPaths.PineMaterial) != null)
                CompleteImport();
        }
    }

    private static void Subscribe()
    {
        if (registered)
            return;
        AssetDatabase.importPackageCompleted += OnPackageCompleted;
        AssetDatabase.importPackageFailed += OnPackageFailed;
        registered = true;
    }

    private static void Unsubscribe()
    {
        AssetDatabase.importPackageCompleted -= OnPackageCompleted;
        AssetDatabase.importPackageFailed -= OnPackageFailed;
        registered = false;
    }

    private static void OnPackageCompleted(string packageName)
    {
        Unsubscribe();
        int stage = EditorPrefs.GetInt(StageKey, 0);
        if (stage == 1)
            StartUrpVariant();
        else if (stage == 2)
            CompleteImport();
    }

    private static void OnPackageFailed(string packageName, string errorMessage)
    {
        Unsubscribe();
        EditorPrefs.SetInt(StageKey, 99);
        Debug.LogError("Nature pack import failed: " + packageName + " — " + errorMessage);
        EditorApplication.update -= Tick;
    }

    private static void StartUrpVariant()
    {
        var package = Path.Combine(Application.dataPath,
            "Polytope Studio/Lowpoly_Environments/URP/PT_Nature_Free_URP_17.unitypackage");
        if (!File.Exists(package))
        {
            CompleteImport();
            return;
        }
        EditorPrefs.SetInt(StageKey, 2);
        Subscribe();
        AssetDatabase.ImportPackage(package, false);
        Debug.Log("Importing the pack's URP material variant.");
    }

    private static void CompleteImport()
    {
        Unsubscribe();
        EditorPrefs.SetInt(StageKey, 3);
        EditorApplication.update -= Tick;
        NaturePackSceneSetup.BuildFromPack();
    }
}

internal static class PackPaths
{
    public const string PineTree = "Assets/Polytope Studio/Lowpoly_Environments/Prefabs/Trees/PT_Pine_Tree_03_green.prefab";
    public const string FruitTree = "Assets/Polytope Studio/Lowpoly_Environments/Prefabs/Trees/PT_Fruit_Tree_01_green.prefab";
    public const string Shrub = "Assets/Polytope Studio/Lowpoly_Environments/Prefabs/Shrubs/PT_Generic_Shrub_01_green.prefab";
    public const string Rock = "Assets/Polytope Studio/Lowpoly_Environments/Prefabs/Rocks/PT_River_Rock_Pile_02.prefab";
    public const string Grass = "Assets/Polytope Studio/Lowpoly_Environments/Prefabs/Plants/PT_Grass_02.prefab";
    public const string Flower = "Assets/Polytope Studio/Lowpoly_Environments/Prefabs/Flowers/PT_Poppy_02.prefab";
    public const string PineMaterial = "Assets/Polytope Studio/Lowpoly_Environments/Sources/Materials/PT_Pine_Tree_Trunk_Mat.mat";
}
