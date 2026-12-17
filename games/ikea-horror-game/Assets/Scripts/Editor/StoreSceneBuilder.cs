using System.Collections.Generic;
using System.IO;
using System.Linq;
using InfiniteStore;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Unity.Scripting.LifecycleManagement;

// Infinite Store > Build Game Scene
// Generates everything the playable scene needs, so it can be rebuilt at any time:
//  - one combined mesh + prefab per store model (one renderer instead of 8-60 per piece)
//  - environment materials, the furniture catalog, the employee agent prefab, a post-processing profile
//  - the audio library (clips from Assets/Audio, which are copied from asset/music/)
//  - lights out: the main ceiling lights glow (Fixture_Lit) until StoreLights switches their bank off
//  - Assets/Scenes/Store.unity, set as the first scene in the build
[NoAutoStaticsCleanup]
public static class StoreSceneBuilder
{
    const string ModelDir = "Assets/Models/StoreAssets";
    const string MeshDir = "Assets/Models/Furniture/Combined";
    const string PrefabDir = "Assets/Prefabs/Furniture";
    const string ShellDir = "Assets/Prefabs/Rooms";
    const string MaterialDir = "Assets/Materials/Environment";
    const string CatalogPath = "Assets/Data/Furniture/FurnitureCatalog.asset";
    const string EmployeeModelPrefab = "Assets/Prefabs/Enemy/Employee.prefab";
    const string EmployeeAgentPath = "Assets/Prefabs/Enemy/EmployeeAgent.prefab";
    const string PlayerModelPrefab = "Assets/Prefabs/Player/Player.prefab";
    const string ProfilePath = "Assets/Settings/StoreVolumeProfile.asset";
    const string ScenePath = "Assets/Scenes/Store.unity";
    const string AudioDir = "Assets/Audio";
    const string AudioLibraryPath = "Assets/Data/Audio/AudioLibrary.asset";

    static readonly HashSet<string> AccentNames = new HashSet<string> { "Lagoon", "Sea glass", "Sage", "Amber" };

    struct ModelSpec
    {
        public FurnitureId Id;
        public string Model;
        public string Folder;
        public bool Collider;
        public bool Recolor;
        public ModelSpec(FurnitureId id, string model, string folder, bool collider = true, bool recolor = true)
        {
            Id = id; Model = model; Folder = folder; Collider = collider; Recolor = recolor;
        }
    }

    static readonly ModelSpec[] Specs =
    {
        new ModelSpec(FurnitureId.Sofa, "01 Sofa", "LivingRoom"),
        new ModelSpec(FurnitureId.Armchair, "02 Armchair", "LivingRoom"),
        new ModelSpec(FurnitureId.CoffeeTable, "03 Coffee Table", "LivingRoom"),
        new ModelSpec(FurnitureId.TvCabinet, "04 TV Cabinet", "LivingRoom"),
        new ModelSpec(FurnitureId.Bookshelf, "05 Bookshelf", "Shared"),
        new ModelSpec(FurnitureId.DoubleBed, "06 Double Bed", "Bedroom"),
        new ModelSpec(FurnitureId.Wardrobe, "07 Wardrobe", "Bedroom"),
        new ModelSpec(FurnitureId.BedsideTable, "08 Bedside Table", "Bedroom"),
        new ModelSpec(FurnitureId.Desk, "09 Desk", "Bedroom"),
        new ModelSpec(FurnitureId.KitchenSink, "10 Kitchen Cabinet with Sink", "Kitchen"),
        new ModelSpec(FurnitureId.KitchenIsland, "11 Kitchen Island", "Kitchen"),
        new ModelSpec(FurnitureId.Refrigerator, "12 Refrigerator", "Kitchen"),
        new ModelSpec(FurnitureId.DiningTable, "13 Dining Table", "Kitchen"),
        new ModelSpec(FurnitureId.Chair, "14 Chair", "Kitchen"),
        new ModelSpec(FurnitureId.FloorLamp, "15 Floor Lamp", "Shared"),
        new ModelSpec(FurnitureId.WallPanel, "16 Infinite Store Wall", "Shared", true, false),
        new ModelSpec(FurnitureId.Pillar, "20 Support Pillar", "Shared", true, false),
        new ModelSpec(FurnitureId.CeilingLight, "19 Ceiling Light", "Shared", false, false),
        new ModelSpec(FurnitureId.CeilingLightLit, "19 Ceiling Light", "Shared", false, false),
        new ModelSpec(FurnitureId.ExitSign, "21 Exit Sign", "Shared", false, false),
    };

    [MenuItem("Infinite Store/Build Game Scene")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Stop Play mode before building the Store scene.");
            return;
        }

        // Keep the user's unsaved work in open scenes that already have a file (no Save As dialog).
        for (int i = 0; i < EditorSceneManager.sceneCount; i++)
        {
            var open = EditorSceneManager.GetSceneAt(i);
            if (open.isDirty && !string.IsNullOrEmpty(open.path)) EditorSceneManager.SaveScene(open);
        }

        foreach (var dir in new[] { MeshDir, PrefabDir + "/LivingRoom", PrefabDir + "/Bedroom", PrefabDir + "/Kitchen", PrefabDir + "/Shared", ShellDir, MaterialDir, Path.GetDirectoryName(CatalogPath).Replace('\\', '/'), Path.GetDirectoryName(AudioLibraryPath).Replace('\\', '/') })
            EnsureFolder(dir);

        var mats = BuildMaterials();
        var catalog = BuildCatalog(mats);
        var employee = BuildEmployeeAgent();
        var profile = BuildVolumeProfile();
        BuildAudioLibrary();
        AssetDatabase.SaveAssets();

        BuildScene(catalog, employee, profile);
        Debug.Log("Infinite Store: built " + ScenePath + ". Press Play to test.");
    }

    // ---------- materials ----------

    sealed class Materials
    {
        public Material[] Floors, Rugs, Accents;
        public Material Ceiling, Partition, FixtureDark, FixtureLit;
    }

    static Materials BuildMaterials()
    {
        var m = new Materials
        {
            Floors = new[]
            {
                Mat("Floor_LivingRoom", new Color(0.34f, 0.25f, 0.19f), 0.25f),
                Mat("Floor_Bedroom", new Color(0.26f, 0.29f, 0.35f), 0.05f),
                Mat("Floor_Kitchen", new Color(0.56f, 0.57f, 0.55f), 0.4f),
            },
            Rugs = new[]
            {
                Mat("Rug_Rust", new Color(0.46f, 0.21f, 0.16f), 0f),
                Mat("Rug_Navy", new Color(0.14f, 0.19f, 0.31f), 0f),
                Mat("Rug_Olive", new Color(0.35f, 0.36f, 0.2f), 0f),
                Mat("Rug_Cream", new Color(0.72f, 0.68f, 0.58f), 0f),
                Mat("Rug_Plum", new Color(0.32f, 0.2f, 0.3f), 0f),
            },
            Ceiling = Mat("Ceiling", new Color(0.16f, 0.16f, 0.17f), 0.1f),
            Partition = Mat("Partition", new Color(0.42f, 0.44f, 0.46f), 0.2f),
            FixtureDark = Mat("Fixture_Dark", new Color(0.36f, 0.38f, 0.38f), 0.5f),
            FixtureLit = Mat("Fixture_Lit", new Color(0.95f, 0.96f, 0.94f), 0.5f),
        };
        // A main light that is on (lights out): bright enough to bloom, but casts no real light.
        m.FixtureLit.SetColor("_EmissionColor", new Color(1f, 0.98f, 0.92f) * 2.2f);
        m.FixtureLit.EnableKeyword("_EMISSION");
        m.FixtureLit.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(m.FixtureLit);

        var accents = new List<Material>();
        var accentNamesSeen = new HashSet<string>();
        foreach (var spec in Specs)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelDir}/{spec.Model}.fbx");
            if (model == null) continue;
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
                foreach (var mat in r.sharedMaterials)
                    if (mat != null && AccentNames.Contains(mat.name) && accentNamesSeen.Add(mat.name)) accents.Add(mat);
        }
        accents.Add(Mat("Accent_Rust", new Color(0.55f, 0.25f, 0.18f), 0.1f));
        accents.Add(Mat("Accent_Plum", new Color(0.38f, 0.24f, 0.38f), 0.1f));
        accents.Add(Mat("Accent_Mustard", new Color(0.78f, 0.6f, 0.2f), 0.1f));
        accents.Add(Mat("Accent_Charcoal", new Color(0.22f, 0.22f, 0.24f), 0.1f));
        accents.Add(Mat("Accent_Blush", new Color(0.76f, 0.52f, 0.5f), 0.1f));
        m.Accents = accents.ToArray();
        return m;
    }

    static Material Mat(string name, Color color, float smoothness)
    {
        string path = $"{MaterialDir}/{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // ---------- furniture ----------

    static FurnitureCatalog BuildCatalog(Materials mats)
    {
        var catalog = AssetDatabase.LoadAssetAtPath<FurnitureCatalog>(CatalogPath);
        if (catalog == null)
        {
            catalog = ScriptableObject.CreateInstance<FurnitureCatalog>();
            AssetDatabase.CreateAsset(catalog, CatalogPath);
        }

        var entries = new FurnitureEntry[Specs.Length];
        foreach (var spec in Specs)
        {
            var replace = new Dictionary<string, Material>();
            if (spec.Id == FurnitureId.CeilingLight) replace["Frosted glass"] = mats.FixtureLit; // built on; goes dark in lights out

            string prefabName = spec.Id == FurnitureId.CeilingLightLit ? "Ceiling Light Emergency" : spec.Model.Substring(3);
            var darkGlass = spec.Id == FurnitureId.CeilingLight ? mats.FixtureDark : null;
            var prefab = CombinedPrefab(spec, prefabName, replace, darkGlass, out var accentSlots);
            entries[(int)spec.Id] = new FurnitureEntry { id = spec.Id, prefab = prefab, accentSlots = spec.Recolor ? accentSlots : new int[0] };
        }

        catalog.entries = entries;
        catalog.floorSlab = ShellPrefab("Floor Slab", new Vector3(StoreGenerator.CellSize, 0.1f, StoreGenerator.CellSize), mats.Floors[0], false, false);
        catalog.ceilingSlab = ShellPrefab("Ceiling Slab", new Vector3(StoreGenerator.CellSize, 0.1f, StoreGenerator.CellSize), mats.Ceiling, false, false);
        catalog.rug = ShellPrefab("Rug", new Vector3(1f, 0.01f, 1f), mats.Rugs[0], false, false);
        catalog.partition = ShellPrefab("Low Partition", new Vector3(2.6f, 1.1f, 0.12f), mats.Partition, true, true);
        catalog.floorMaterials = mats.Floors;
        catalog.rugMaterials = mats.Rugs;
        catalog.accentMaterials = mats.Accents;
        EditorUtility.SetDirty(catalog);
        return catalog;
    }

    static GameObject CombinedPrefab(ModelSpec spec, string prefabName, Dictionary<string, Material> replace, Material darkGlass, out int[] accentSlots)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelDir}/{spec.Model}.fbx");
        var instance = Object.Instantiate(source);
        instance.transform.position = Vector3.zero;

        // Group every sub-mesh by material, then merge each group into one sub-mesh.
        var order = new List<Material>();
        var groups = new Dictionary<Material, List<CombineInstance>>();
        foreach (var mf in instance.GetComponentsInChildren<MeshFilter>(true))
        {
            var mr = mf.GetComponent<MeshRenderer>();
            var srcMesh = mf.sharedMesh;
            if (mr == null || srcMesh == null) continue;
            var rendererMats = mr.sharedMaterials;
            for (int sub = 0; sub < srcMesh.subMeshCount; sub++)
            {
                var mat = rendererMats[Mathf.Min(sub, rendererMats.Length - 1)];
                if (!groups.TryGetValue(mat, out var list))
                {
                    list = new List<CombineInstance>();
                    groups.Add(mat, list);
                    order.Add(mat);
                }
                list.Add(new CombineInstance { mesh = srcMesh, subMeshIndex = sub, transform = mf.transform.localToWorldMatrix });
            }
        }

        var parts = new CombineInstance[order.Count];
        var temps = new List<Mesh>();
        for (int i = 0; i < order.Count; i++)
        {
            var part = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            part.CombineMeshes(groups[order[i]].ToArray(), true, true);
            temps.Add(part);
            parts[i] = new CombineInstance { mesh = part, transform = Matrix4x4.identity };
        }
        var combined = new Mesh { name = prefabName, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        combined.CombineMeshes(parts, false, true);
        combined.RecalculateBounds();
        combined.UploadMeshData(false);
        foreach (var t in temps) Object.DestroyImmediate(t);
        Object.DestroyImmediate(instance);

        var mesh = SaveMesh(combined, $"{MeshDir}/{prefabName}.asset");

        var materials = new Material[order.Count];
        var accents = new List<int>();
        for (int i = 0; i < order.Count; i++)
        {
            materials[i] = replace.TryGetValue(order[i].name, out var r) ? r : order[i];
            if (AccentNames.Contains(order[i].name)) accents.Add(i);
        }
        accentSlots = accents.ToArray();

        var root = new GameObject(prefabName);
        root.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = root.AddComponent<MeshRenderer>();
        renderer.sharedMaterials = materials;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        if (spec.Collider)
        {
            var box = root.AddComponent<BoxCollider>();
            box.center = mesh.bounds.center;
            box.size = mesh.bounds.size;
        }
        if (spec.Id == FurnitureId.CeilingLightLit) AddEmergencyLight(root);
        if (darkGlass != null) AddCeilingFixture(root, renderer, order.FindIndex(m => m.name == "Frosted glass"), darkGlass);

        string path = $"{PrefabDir}/{spec.Folder}/{prefabName}.prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    static EmergencyLight AddEmergencyLight(GameObject root)
    {
        var lightGo = new GameObject("Emergency Light");
        lightGo.transform.SetParent(root.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, -0.35f, 0f);
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Point;
        light.range = 7f;
        light.intensity = 4f;
        light.color = new Color(0.8f, 0.95f, 0.88f);
        light.shadows = LightShadows.None;
        light.enabled = false;

        var emergency = root.AddComponent<EmergencyLight>();
        var so = new SerializedObject(emergency);
        so.FindProperty("lightSource").objectReferenceValue = light;
        so.ApplyModifiedPropertiesWithoutUndo();
        return emergency;
    }

    // A main light: glows and works like an emergency light until StoreLights switches its bank off.
    static void AddCeilingFixture(GameObject root, MeshRenderer renderer, int glassSlot, Material darkGlass)
    {
        if (glassSlot < 0) Debug.LogError("Infinite Store: the ceiling light has no 'Frosted glass' material to light up.");
        var power = AddEmergencyLight(root);
        var fixture = root.AddComponent<CeilingFixture>();
        var so = new SerializedObject(fixture);
        so.FindProperty("meshRenderer").objectReferenceValue = renderer;
        so.FindProperty("glassSlot").intValue = glassSlot;
        so.FindProperty("darkGlass").objectReferenceValue = darkGlass;
        so.FindProperty("power").objectReferenceValue = power;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static Mesh SaveMesh(Mesh mesh, string path)
    {
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
        // Keep the asset's GUID stable across rebuilds.
        EditorUtility.CopySerialized(mesh, existing);
        Object.DestroyImmediate(mesh);
        EditorUtility.SetDirty(existing);
        return existing;
    }

    static GameObject ShellPrefab(string name, Vector3 size, Material material, bool collider, bool baseOnFloor)
    {
        GameObject root;
        if (baseOnFloor)
        {
            // Pivot on the floor: an empty root with the box lifted by half its height.
            root = new GameObject(name);
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = "Mesh";
            box.transform.SetParent(root.transform, false);
            box.transform.localPosition = new Vector3(0f, size.y * 0.5f, 0f);
            box.transform.localScale = size;
            if (!collider) Object.DestroyImmediate(box.GetComponent<Collider>());
            Setup(box.GetComponent<MeshRenderer>(), material);
        }
        else
        {
            root = GameObject.CreatePrimitive(PrimitiveType.Cube);
            root.name = name;
            root.transform.localScale = size;
            if (!collider) Object.DestroyImmediate(root.GetComponent<Collider>());
            Setup(root.GetComponent<MeshRenderer>(), material);
        }
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{ShellDir}/{name}.prefab");
        Object.DestroyImmediate(root);
        return prefab;

        static void Setup(MeshRenderer r, Material m)
        {
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }
    }

    // ---------- employee ----------

    static EmployeeAI BuildEmployeeAgent()
    {
        var root = new GameObject("EmployeeAgent");
        var agent = root.AddComponent<NavMeshAgent>();
        agent.radius = NavMeshBaker.AgentRadius;
        agent.height = NavMeshBaker.AgentHeight;
        agent.speed = EmployeeAI.PatrolSpeed;
        agent.stoppingDistance = 0.4f;
        root.AddComponent<EmployeeAI>();
        root.AddComponent<EmployeeAudio>();

        var modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EmployeeModelPrefab);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(modelPrefab, root.transform);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        foreach (var r in model.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
        SetLayer(root, 2); // Ignore Raycast: never blocks sight lines or the NavMesh

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, EmployeeAgentPath);
        Object.DestroyImmediate(root);
        return prefab.GetComponent<EmployeeAI>();
    }

    // ---------- audio ----------

    static AudioLibrary BuildAudioLibrary()
    {
        var lib = AssetDatabase.LoadAssetAtPath<AudioLibrary>(AudioLibraryPath);
        if (lib == null)
        {
            lib = ScriptableObject.CreateInstance<AudioLibrary>();
            AssetDatabase.CreateAsset(lib, AudioLibraryPath);
        }

        lib.titleLoop = Clip("Music/ClosingTime_Loop");
        lib.threatLoop = Clip("Music/Threat_Loop");
        lib.pursuitLoop = Clip("Music/Pursuit_Loop");
        lib.panicLoop = Clip("Music/Panic_Loop");
        lib.endOfShift = Clip("Music/EndOfShift");

        lib.afterHoursLoop = Clip("Ambience/AfterHours_Loop");
        lib.fluorescentLoops = Clips("Ambience", "Fluorescent_");
        lib.starterFlickers = Clips("Ambience", "StarterFlicker_");
        lib.lightBankOff = Clip("SFX/LightBankOff");
        lib.distantNoises = Clips("Ambience", "CartRattle_").Concat(Clips("Ambience", "FurnitureDrag_")).ToArray();
        lib.announcements = Clips("Ambience/PA", "");

        lib.walkSteps = Clips("SFX/Player", "Walk_");
        lib.sprintSteps = Clips("SFX/Player", "Sprint_");
        lib.crouchSteps = Clips("SFX/Player", "Crouch_");
        lib.gasps = Clips("SFX/Player", "Gasp_");
        lib.windedLoop = Clip("SFX/Player/Winded_Loop");
        lib.exhaustedLoop = Clip("SFX/Player/Exhausted_Loop");
        lib.heartbeatLoop = Clip("SFX/Player/Heartbeat_Loop");

        lib.patrolSteps = Clips("SFX/Employee", "Patrol_");
        lib.chaseSteps = Clips("SFX/Employee", "Chase_");
        lib.notice = Clip("SFX/Employee/Notice");
        lib.grabRush = Clip("SFX/Employee/GrabRush");
        lib.catchImpact = Clip("SFX/Employee/CatchImpact");
        lib.lineStillHere = Clip("SFX/Employee/StillHere");
        lib.lineStopRunning = Clip("SFX/Employee/StopRunning");
        lib.lineStoreClosed = Clip("SFX/Employee/StoreClosed");

        lib.focus = Clip("SFX/UI/Focus");
        lib.confirm = Clip("SFX/UI/Confirm");
        lib.pause = Clip("SFX/UI/Pause");
        lib.resume = Clip("SFX/UI/Resume");
        lib.receiptPrint = Clip("SFX/UI/ReceiptPrint");
        lib.newBest = Clip("SFX/UI/NewBest");

        EditorUtility.SetDirty(lib);
        return lib;
    }

    static AudioClip Clip(string relativePath)
    {
        string path = $"{AudioDir}/{relativePath}.wav";
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        if (clip == null) Debug.LogError("Infinite Store: missing audio clip " + path);
        return clip;
    }

    // Every clip directly in the folder whose name starts with the prefix, in name order.
    static AudioClip[] Clips(string folder, string prefix)
    {
        string dir = $"{AudioDir}/{folder}";
        var clips = AssetDatabase.FindAssets("t:AudioClip", new[] { dir })
            .Select(guid => AssetDatabase.GUIDToAssetPath(guid))
            .Where(p => Path.GetDirectoryName(p).Replace('\\', '/') == dir && Path.GetFileName(p).StartsWith(prefix))
            .OrderBy(p => p, System.StringComparer.Ordinal)
            .Select(p => AssetDatabase.LoadAssetAtPath<AudioClip>(p))
            .ToArray();
        if (clips.Length == 0) Debug.LogError($"Infinite Store: no audio clips in {dir} starting with '{prefix}'");
        return clips;
    }

    // ---------- post-processing ----------

    static VolumeProfile BuildVolumeProfile()
    {
        if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath) != null) AssetDatabase.DeleteAsset(ProfilePath);
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, ProfilePath);

        var tone = profile.Add<Tonemapping>(true);
        tone.mode.value = TonemappingMode.ACES;
        var bloom = profile.Add<Bloom>(true);
        bloom.intensity.value = 0.35f;
        bloom.threshold.value = 1.0f;
        bloom.scatter.value = 0.6f;
        var vignette = profile.Add<Vignette>(true);
        vignette.intensity.value = 0.38f;
        vignette.smoothness.value = 0.45f;
        vignette.color.value = Color.black;
        var color = profile.Add<ColorAdjustments>(true);
        color.postExposure.value = 0.6f;
        color.contrast.value = 12f;
        color.saturation.value = -18f;
        color.colorFilter.value = new Color(0.95f, 1f, 0.97f);
        color.hueShift.overrideState = false;
        var grain = profile.Add<FilmGrain>(true);
        grain.type.value = FilmGrainLookup.Medium1;
        grain.intensity.value = 0.3f;
        grain.response.value = 0.8f;
        grain.texture.overrideState = false;

        foreach (var component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);
        EditorUtility.SetDirty(profile);
        return profile;
    }

    // ---------- scene ----------

    static void BuildScene(FurnitureCatalog catalog, EmployeeAI employee, VolumeProfile profile)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Opening a scene unloads unused assets, so reload them by path before referencing them.
        catalog = AssetDatabase.LoadAssetAtPath<FurnitureCatalog>(CatalogPath);
        employee = AssetDatabase.LoadAssetAtPath<GameObject>(EmployeeAgentPath).GetComponent<EmployeeAI>();
        profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
        var audioLibrary = AssetDatabase.LoadAssetAtPath<AudioLibrary>(AudioLibraryPath);

        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.12f, 0.12f, 0.13f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.012f, 0.012f, 0.016f);
        RenderSettings.fogStartDistance = 1.5f;
        RenderSettings.fogEndDistance = 13f;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;

        // Player
        var player = new GameObject("Player");
        player.transform.SetPositionAndRotation(new Vector3(0f, 0.02f, -4.5f), Quaternion.identity);
        var cc = player.AddComponent<CharacterController>();
        cc.radius = 0.3f;
        cc.height = 1.8f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        cc.stepOffset = 0.3f;
        cc.skinWidth = 0.04f;
        var controller = player.AddComponent<PlayerController>();

        var pivot = new GameObject("Camera Pivot").transform;
        pivot.SetParent(player.transform, false);
        pivot.localPosition = new Vector3(0f, 1.65f, 0f);

        var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(pivot, false);
        var cam = camGo.GetComponent<Camera>();
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 14f;
        cam.fieldOfView = 70f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = RenderSettings.fogColor;
        var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
        camData.renderPostProcessing = true;
        camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

        var lightGo = new GameObject("Player Light");
        lightGo.transform.SetParent(pivot, false);
        lightGo.transform.localPosition = new Vector3(0f, 0.15f, 0.1f);
        var playerLight = lightGo.AddComponent<Light>();
        playerLight.type = LightType.Point;
        playerLight.range = 10f;
        playerLight.intensity = 12f;
        playerLight.color = new Color(1f, 0.95f, 0.88f);
        playerLight.shadows = LightShadows.None;

        var bodyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerModelPrefab);
        if (bodyPrefab != null)
        {
            var body = (GameObject)PrefabUtility.InstantiatePrefab(bodyPrefab, player.transform);
            body.transform.localPosition = Vector3.zero;
            body.transform.localRotation = Quaternion.identity;
            // Only seen as a shadow for now (the player light casts none yet).
            foreach (var r in body.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        }
        SetLayer(player, 2);
        SetRefs(controller, ("cameraPivot", pivot), ("cameraTransform", camGo.transform));

        // Game loop, input and UI
        var game = new GameObject("Game");
        game.AddComponent<GameInput>();
        var manager = game.AddComponent<GameManager>();
        var ui = game.AddComponent<GameUI>();
        var gameAudio = game.AddComponent<GameAudio>();
        SetRefs(manager, ("player", controller), ("playerCamera", cam));
        SetRefs(ui, ("game", manager));

        // Store: generator, navigation, employees, light budget
        var storeGo = new GameObject("Store");
        var store = storeGo.AddComponent<StoreGenerator>();
        var baker = storeGo.AddComponent<NavMeshBaker>();
        var director = storeGo.AddComponent<EmployeeDirector>();
        var budget = storeGo.AddComponent<LightBudget>();
        var storeLights = storeGo.AddComponent<StoreLights>();
        SetRefs(store, ("catalog", catalog), ("player", player.transform));
        SetRefs(baker, ("store", store));
        SetRefs(director, ("employeePrefab", employee), ("player", controller), ("store", store), ("navMesh", baker));
        SetRefs(budget, ("player", player.transform));
        SetRefs(storeLights, ("game", manager));
        SetRefs(manager, ("lights", storeLights));
        SetRefs(gameAudio, ("library", audioLibrary), ("game", manager), ("director", director));

        var volumeGo = new GameObject("Global Volume");
        var volume = volumeGo.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.sharedProfile = profile;

        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        EditorSceneManager.SaveScene(scene, ScenePath);

        var scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
        foreach (var s in EditorBuildSettings.scenes)
            if (s.path != ScenePath) scenes.Add(new EditorBuildSettingsScene(s.path, false));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    // ---------- helpers ----------

    static void SetRefs(Object target, params (string field, Object value)[] refs)
    {
        var so = new SerializedObject(target);
        foreach (var (field, value) in refs)
        {
            var prop = so.FindProperty(field);
            if (prop == null) { Debug.LogError($"{target.GetType().Name} has no field '{field}'"); continue; }
            prop.objectReferenceValue = value;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetLayer(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform child in go.transform) SetLayer(child.gameObject, layer);
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
