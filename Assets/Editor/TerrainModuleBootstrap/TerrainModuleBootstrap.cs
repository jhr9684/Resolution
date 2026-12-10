using System.IO;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

[InitializeOnLoad]
public static class TerrainModuleBootstrap
{
    private const string TerrainPackage = "com.unity.modules.terrain";
    private const string TerrainPhysicsPackage = "com.unity.modules.terrainphysics";
    private static AddRequest request;

    static TerrainModuleBootstrap()
    {
        EditorApplication.delayCall += EnsureTerrainModules;
    }

    private static void EnsureTerrainModules()
    {
        string manifestPath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Packages/manifest.json");
        if (!File.Exists(manifestPath))
            return;

        string manifest = File.ReadAllText(manifestPath);
        if (!manifest.Contains(TerrainPackage))
        {
            Debug.Log("Nature Reveal: enabling Unity's built-in Terrain module.");
            request = Client.Add(TerrainPackage);
            EditorApplication.update += PollRequest;
            return;
        }

        if (!manifest.Contains(TerrainPhysicsPackage))
        {
            Debug.Log("Nature Reveal: enabling Unity's built-in Terrain Physics module required by Vegetation Spawner.");
            request = Client.Add(TerrainPhysicsPackage);
            EditorApplication.update += PollRequest;
        }
    }

    private static void PollRequest()
    {
        if (request == null || !request.IsCompleted)
            return;

        EditorApplication.update -= PollRequest;
        if (request.Status == StatusCode.Success)
            Debug.Log("Nature Reveal: built-in terrain module enabled: " + request.Result.name + "@" + request.Result.version);
        else
            Debug.LogError("Nature Reveal: could not enable built-in terrain module: " + request.Error?.message);
        request = null;
    }
}
