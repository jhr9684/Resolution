using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static class NaturePackSceneSetup
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";
    private const string RootName = "Asset Pack • Low Poly Nature";

    public static void BuildFromPack()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        var world = GameObject.Find("NatureRevealWorld");
        if (world == null)
        {
            Debug.LogError("NatureRevealWorld was not found; imported assets are available in the Project window.");
            return;
        }

        var previous = world.transform.Find(RootName);
        if (previous != null)
            Object.DestroyImmediate(previous.gameObject);

        var fruitTree = Load(PackPaths.FruitTree);
        var pine = Load(PackPaths.PineTree);
        var shrub = Load(PackPaths.Shrub);
        var rock = Load(PackPaths.Rock);
        var grass = Load(PackPaths.Grass);
        var flower = Load(PackPaths.Flower);
        if (fruitTree == null || pine == null || shrub == null || rock == null || grass == null || flower == null)
        {
            Debug.LogError("The nature package imported, but one or more expected prefabs could not be found.");
            return;
        }

        var root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Add nature asset pack to scene");
        root.transform.SetParent(world.transform, false);

        // Replace the prototype oak with the actual fruit tree from the imported pack.
        var oldOak = FindChild(world.transform, "Discovery • Old oak");
        var existingPackOak = FindChild(world.transform, "Discovery • Old oak (Nature Pack)");
        var positionSource = oldOak != null ? oldOak : existingPackOak;
        Vector3 oakPosition = positionSource != null ? positionSource.transform.position : new Vector3(-6f, 0f, 2f);
        Quaternion oakRotation = positionSource != null ? positionSource.transform.rotation : Quaternion.identity;
        DestroyAllNamed(world.transform, "Discovery • Old oak (Nature Pack)");
        if (oldOak != null) Object.DestroyImmediate(oldOak);
        var oak = Add(fruitTree, world.transform, "Discovery • Old oak (Nature Pack)", oakPosition, oakRotation, 1.65f);
        oak.layer = LayerMask.NameToLayer("Default");
        var revealable = oak.GetComponent<Revealable>() ?? oak.AddComponent<Revealable>();
        var serialized = new SerializedObject(revealable);
        serialized.FindProperty("revealId").stringValue = "oak_01";
        serialized.ApplyModifiedPropertiesWithoutUndo();

        // Place the pack's own vegetation and rocks around the existing clearing.
        Add(pine, root.transform, "Pine • North west", new Vector3(-12f, 0f, 11f), Quaternion.Euler(0f, 15f, 0f), 1.7f);
        Add(pine, root.transform, "Pine • East", new Vector3(12f, 0f, 4f), Quaternion.Euler(0f, 210f, 0f), 1.9f);
        Add(pine, root.transform, "Pine • South", new Vector3(10f, 0f, -10f), Quaternion.Euler(0f, 110f, 0f), 1.55f);
        Add(pine, root.transform, "Pine • West", new Vector3(-13f, 0f, -9f), Quaternion.Euler(0f, 300f, 0f), 1.8f);
        Add(shrub, root.transform, "Shrub • North", new Vector3(1f, 0f, 13f), Quaternion.Euler(0f, 35f, 0f), 1.7f);
        Add(shrub, root.transform, "Shrub • South west", new Vector3(-10f, 0f, -3f), Quaternion.Euler(0f, 130f, 0f), 1.5f);
        Add(shrub, root.transform, "Shrub • East", new Vector3(11f, 0f, -2f), Quaternion.Euler(0f, 260f, 0f), 1.6f);
        Add(rock, root.transform, "River rocks • West", new Vector3(-11f, 0f, 5f), Quaternion.Euler(0f, 25f, 0f), 1.4f);
        Add(rock, root.transform, "River rocks • South east", new Vector3(8f, 0f, -6f), Quaternion.Euler(0f, 170f, 0f), 1.25f);
        Add(grass, root.transform, "Grass • Clearing", new Vector3(3f, 0f, 11f), Quaternion.Euler(0f, 70f, 0f), 1.4f);
        Add(grass, root.transform, "Grass • West", new Vector3(-8f, 0f, 9f), Quaternion.Euler(0f, 230f, 0f), 1.5f);
        Add(grass, root.transform, "Grass • East", new Vector3(9f, 0f, 10f), Quaternion.Euler(0f, 310f, 0f), 1.25f);
        Add(flower, root.transform, "Poppies • North", new Vector3(-3f, 0f, 12f), Quaternion.Euler(0f, 90f, 0f), 1.3f);
        Add(flower, root.transform, "Poppies • East", new Vector3(6f, 0f, 12f), Quaternion.Euler(0f, 20f, 0f), 1.15f);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("NatureReveal scene now uses the imported Low Poly Environment - Nature Free assets.");
    }

    private static GameObject Load(string path) => AssetDatabase.LoadAssetAtPath<GameObject>(path);

    private static GameObject Add(GameObject prefab, Transform parent, string name, Vector3 position, Quaternion rotation, float scale)
    {
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        instance.name = name;
        instance.transform.position = position;
        instance.transform.rotation = rotation;
        instance.transform.localScale = Vector3.one * scale;
        SetLayerRecursively(instance, LayerMask.NameToLayer("Default"));
        return instance;
    }

    private static void SetLayerRecursively(GameObject item, int layer)
    {
        if (layer < 0) return;
        item.layer = layer;
        foreach (Transform child in item.transform) SetLayerRecursively(child.gameObject, layer);
    }

    private static GameObject FindChild(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if (child.name == name) return child.gameObject;
            var nested = FindChild(child, name);
            if (nested != null) return nested;
        }
        return null;
    }

    private static void DestroyAllNamed(Transform parent, string name)
    {
        var matches = new List<GameObject>();
        CollectNamed(parent, name, matches);
        foreach (var match in matches)
            if (match != null) Object.DestroyImmediate(match);
    }

    private static void CollectNamed(Transform parent, string name, List<GameObject> matches)
    {
        foreach (Transform child in parent)
        {
            if (child.name == name) matches.Add(child.gameObject);
            CollectNamed(child, name, matches);
        }
    }
}
