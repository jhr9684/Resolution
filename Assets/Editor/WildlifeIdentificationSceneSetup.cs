using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class WildlifeIdentificationSceneSetup
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";
    private const string AppliedKeyPrefix = "NatureReveal_WildlifeIdentification_v1_";
    private static bool waiting;

    static WildlifeIdentificationSceneSetup()
    {
        EditorApplication.delayCall += Apply;
        EditorSceneManager.activeSceneChangedInEditMode += (_, scene) =>
        { if (scene.path == ScenePath) EditorApplication.delayCall += Apply; };
    }

    private static void Apply()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            if (!waiting) { waiting = true; EditorApplication.update += Wait; }
            return;
        }
        if (SceneManager.GetActiveScene().path != ScenePath) return;
        string key = AppliedKeyPrefix + Application.dataPath;
        if (EditorPrefs.GetInt(key, 0) != 0) return;
        var world = GameObject.Find("NatureRevealWorld");
        if (world == null) return;

        var badger = MakeBadger(world.transform);
        AddEvidence("Tracks • Raccoon Dog", "raccoon_dog_01", WildlifeEvidenceType.Tracks,
            "너구리 발자국: 넓고 둥근 발자국이 덤불 사이로 이어집니다.", new Vector3(8f, 0.2f, -2f), world.transform);
        AddEvidence("Call • Raccoon Dog", "raccoon_dog_01", WildlifeEvidenceType.Call,
            "너구리 소리: 덤불 속에서 낮고 거친 숨소리가 들립니다.", new Vector3(10f, 0.8f, -1f), world.transform);
        AddEvidence("Tracks • Nuthatch", "nuthatch_01", WildlifeEvidenceType.Tracks,
            "동고비 발자국: 나무껍질에 남은 작은 발톱 자국입니다.", new Vector3(-5.5f, 0.15f, 2.2f), world.transform);
        AddEvidence("Call • Nuthatch", "nuthatch_01", WildlifeEvidenceType.Call,
            "동고비 소리: 나무 위에서 짧고 높은 지저귐이 들립니다.", new Vector3(-5f, 2.6f, 2f), world.transform);

        var robin = GameObject.Find("Discovery • Eurasian robin");
        Vector3 robinPosition = robin != null ? robin.transform.position : new Vector3(4f, 1f, 2f);
        AddEvidence("Tracks • Robin", "robin_01", WildlifeEvidenceType.Tracks,
            "울새 발자국: 관목 아래 흙에 남은 작고 가벼운 발자국입니다.", robinPosition + new Vector3(1.4f, -0.7f, 0.4f), world.transform);
        AddEvidence("Call • Robin", "robin_01", WildlifeEvidenceType.Call,
            "울새 소리: 관목 가까이에서 또렷한 작은 새소리가 들립니다.", robinPosition + new Vector3(1.1f, 0.2f, -0.4f), world.transform);

        AddEvidence("Tracks • Badger", "badger_01", WildlifeEvidenceType.Tracks,
            "오소리 발자국: 굴 입구 주변에 크고 넓은 발자국이 있습니다.", new Vector3(-11f, 0.15f, -5.5f), world.transform);
        AddEvidence("Call • Badger", "badger_01", WildlifeEvidenceType.Call,
            "오소리 소리: 굴 근처에서 낮은 바스락거림이 납니다.", new Vector3(-10f, 0.8f, -6.5f), world.transform);

        var marker = GameObject.Find("Field marker • Study the Eurasian robin") ?? GameObject.Find("Field marker • Study the kingfisher");
        if (marker != null)
        {
            var trigger = marker.GetComponent<RevealTrigger>();
            if (trigger != null)
            {
                var data = new SerializedObject(trigger);
                var ids = data.FindProperty("revealIds");
                if (ids != null) ids.arraySize = 0;
                data.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(trigger);
            }
        }

        var hudObject = GameObject.Find("Field notes HUD");
        var hud = hudObject != null ? hudObject.GetComponent<ExplorerHud>() : null;
        if (hud != null)
        {
            var data = new SerializedObject(hud);
            var ids = data.FindProperty("objectiveIds");
            bool hasBadger = false;
            for (int i = 0; ids != null && i < ids.arraySize; i++)
                if (ids.GetArrayElementAtIndex(i).stringValue == "badger_01") hasBadger = true;
            if (ids != null && !hasBadger)
            {
                ids.InsertArrayElementAtIndex(ids.arraySize);
                ids.GetArrayElementAtIndex(ids.arraySize - 1).stringValue = "badger_01";
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(hud);
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        EditorPrefs.SetInt(key, 1);
        Debug.Log("Wildlife identification clues and a hidden badger have been added to SampleScene.");
    }

    private static GameObject MakeBadger(Transform parent)
    {
        var existing = GameObject.Find("Discovery • Eurasian Badger");
        if (existing != null) Object.DestroyImmediate(existing);
        var root = new GameObject("Discovery • Eurasian Badger");
        root.transform.SetParent(parent, false);
        root.transform.position = new Vector3(-11f, 0f, -8f);
        var grey = Mat("M_BadgerGrey", new Color(0.34f, 0.34f, 0.32f));
        var cream = Mat("M_BadgerCream", new Color(0.88f, 0.86f, 0.78f));
        var black = Mat("M_BadgerBlack", new Color(0.08f, 0.085f, 0.08f));
        var nose = Mat("M_BadgerNose", new Color(0.10f, 0.09f, 0.085f));
        Part(root.transform, "Low broad body", PrimitiveType.Sphere, new Vector3(0f, 0.46f, 0f), new Vector3(1.25f, 0.58f, 0.76f), grey);
        Part(root.transform, "Cream shoulder", PrimitiveType.Sphere, new Vector3(0f, 0.54f, 0.35f), new Vector3(0.88f, 0.53f, 0.60f), cream);
        var head = new GameObject("Striped badger head").transform; head.SetParent(root.transform, false); head.localPosition = new Vector3(0f, 0.68f, 0.59f);
        Part(head, "Head", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.66f, 0.54f, 0.62f), cream);
        Part(head, "Central dark stripe", PrimitiveType.Sphere, new Vector3(0f, 0.06f, 0.245f), new Vector3(0.20f, 0.46f, 0.25f), black);
        for (int side = -1; side <= 1; side += 2)
        {
            Part(head, "Eye stripe " + side, PrimitiveType.Sphere, new Vector3(side * 0.20f, 0.07f, 0.24f), new Vector3(0.14f, 0.34f, 0.20f), black);
            Part(head, "Eye " + side, PrimitiveType.Sphere, new Vector3(side * 0.19f, 0.10f, 0.40f), Vector3.one * 0.07f, nose);
            Part(root.transform, "Short dark leg " + side, PrimitiveType.Capsule, new Vector3(side * 0.39f, 0.19f, 0.32f), new Vector3(0.22f, 0.28f, 0.22f), black);
            Part(root.transform, "Short dark rear leg " + side, PrimitiveType.Capsule, new Vector3(side * 0.39f, 0.19f, -0.30f), new Vector3(0.22f, 0.28f, 0.22f), black);
        }
        Part(head, "Nose", PrimitiveType.Sphere, new Vector3(0f, -0.16f, 0.48f), new Vector3(0.13f, 0.10f, 0.13f), nose);
        Part(root.transform, "Short tail", PrimitiveType.Sphere, new Vector3(0f, 0.54f, -0.72f), new Vector3(0.34f, 0.27f, 0.40f), grey);
        var revealable = root.AddComponent<Revealable>();
        var serialized = new SerializedObject(revealable);
        serialized.FindProperty("revealId").stringValue = "badger_01";
        serialized.FindProperty("startRevealed").boolValue = false;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        return root;
    }

    private static void AddEvidence(string name, string speciesId, WildlifeEvidenceType type, string clue, Vector3 position, Transform parent)
    {
        if (GameObject.Find(name) != null) return;
        var root = new GameObject(name);
        root.transform.SetParent(parent, false);
        if (type == WildlifeEvidenceType.Tracks) position.y = 0f;
        root.transform.position = position;
        var collider = root.AddComponent<SphereCollider>(); collider.isTrigger = true;
        collider.radius = type == WildlifeEvidenceType.Tracks ? 2.0f : 2.8f;
        var body = root.AddComponent<Rigidbody>(); body.isKinematic = true; body.useGravity = false; body.constraints = RigidbodyConstraints.FreezeAll;
        var evidence = root.AddComponent<WildlifeEvidence>();
        var serialized = new SerializedObject(evidence);
        serialized.FindProperty("speciesId").stringValue = speciesId;
        serialized.FindProperty("evidenceType").enumValueIndex = (int)type;
        serialized.FindProperty("fieldClue").stringValue = clue;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        if (type == WildlifeEvidenceType.Tracks) DrawTracks(root.transform, Mat("M_FieldTrack", new Color(0.48f, 0.43f, 0.34f)));
    }

    private static void DrawTracks(Transform parent, Material material)
    {
        for (int i = 0; i < 4; i++)
        {
            float z = -0.75f + i * 0.48f;
            float side = i % 2 == 0 ? -0.24f : 0.24f;
            var pad = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            pad.name = "Visible pawprint clue"; pad.transform.SetParent(parent, false);
            pad.transform.localPosition = new Vector3(side, 0f, z);
            pad.transform.localScale = new Vector3(0.30f, 0.035f, 0.24f);
            pad.GetComponent<Renderer>().sharedMaterial = material;
            Object.DestroyImmediate(pad.GetComponent<Collider>());
            int layer = LayerMask.NameToLayer("Revealed"); if (layer >= 0) pad.layer = layer;
            var groundedFootprint = pad.AddComponent<GroundedFootprint>();
            groundedFootprint.PlaceOnGround();
        }
    }

    private static Material Mat(string name, Color color)
    {
        const string folder = "Assets/Materials/Generated";
        string path = folder + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        var shader = Shader.Find("Universal Render Pipeline/Lit"); if (shader == null) shader = Shader.Find("Standard");
        material = new Material(shader) { name = name };
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        AssetDatabase.CreateAsset(material, path); return material;
    }

    private static void Part(Transform parent, string name, PrimitiveType type, Vector3 localPosition, Vector3 scale, Material material)
    {
        var part = GameObject.CreatePrimitive(type); part.name = name; part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition; part.transform.localScale = scale; part.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(part.GetComponent<Collider>());
    }

    private static void Wait()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        EditorApplication.update -= Wait; waiting = false; Apply();
    }
}
