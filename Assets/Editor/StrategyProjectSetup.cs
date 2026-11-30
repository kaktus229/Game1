using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class StrategyProjectSetup
{
    private const string ScenePath = "Assets/Scenes/MainScene.unity";
    private const string GroundMaterialPath = "Assets/Materials/Ground.mat";
    private const string UnitMaterialPath = "Assets/Materials/Unit.mat";
    private const string SelectionMaterialPath = "Assets/Materials/Selection.mat";
    private const string IndicatorMaterialPath = "Assets/Materials/SelectionIndicator.mat";
    private const string VolumeProfilePath = "Assets/Settings/StrategyVolumeProfile.asset";
    private const string NavMeshDataPath = "Assets/Navigation/MainNavMesh.asset";
    private const string SelectionPrefabPath = "Assets/Prefabs/SelectionCube.prefab";
    private const string UnitPrefabPath = "Assets/Prefabs/PlaceholderUnit.prefab";

    [MenuItem("Tools/RTS Prototype/Create Starter Scene")]
    public static void CreateStarterScene()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            ShowMessage("Стартовая сцена уже существует, открываю " + ScenePath + ".");
            return;
        }

        EnsureFolder("Assets", "Materials");
        EnsureFolder("Assets", "Prefabs");
        EnsureFolder("Assets", "Models");
        EnsureFolder("Assets/Models", "Units");
        EnsureFolder("Assets/Models", "Environment");
        EnsureFolder("Assets", "Textures");
        EnsureFolder("Assets", "VFX");
        EnsureFolder("Assets", "Audio");
        EnsureFolder("Assets", "Navigation");

        int groundLayer = LayerMask.NameToLayer("Ground");
        int playerLayer = LayerMask.NameToLayer("Player");
        if (groundLayer < 0 || playerLayer < 0)
        {
            ShowMessage("В проекте не найдены слои Ground и Player. Проверьте Project Settings > Tags and Layers.");
            return;
        }

        Material groundMaterial = CreateMaterial(GroundMaterialPath, "Ground", new Color(0.24f, 0.43f, 0.20f), 0f, false);
        Material unitMaterial = CreateMaterial(UnitMaterialPath, "Unit", new Color(0.35f, 0.40f, 0.46f), 0.2f, false);
        Material selectionMaterial = CreateMaterial(SelectionMaterialPath, "Selection", new Color(0.15f, 0.75f, 1f, 0.22f), 0f, true);
        Material indicatorMaterial = CreateMaterial(IndicatorMaterialPath, "Selection Indicator", new Color(0.25f, 1f, 0.2f), 0.1f, false);
        VolumeProfile volumeProfile = CreateVolumeProfile();

        GameObject selectionPrefab = CreateSelectionPrefab(selectionMaterial);
        GameObject unitPrefab = CreateUnitPrefab(unitMaterial, indicatorMaterial, playerLayer);

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SetActiveScene(scene);

        GameObject designRoot = new GameObject("Design");

        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.layer = groundLayer;
        ground.transform.SetParent(designRoot.transform, false);
        ground.transform.localPosition = Vector3.zero;
        ground.transform.localScale = new Vector3(10f, 1f, 10f);
        ground.GetComponent<MeshRenderer>().sharedMaterial = groundMaterial;
        GameObjectUtility.SetStaticEditorFlags(ground, StaticEditorFlags.NavigationStatic);

        NavMeshSurface surface = ground.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.All;
        surface.layerMask = 1 << groundLayer;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.agentTypeID = NavMesh.GetSettingsByIndex(0).agentTypeID;
        surface.BuildNavMesh();
        NavMeshData navMeshData = surface.navMeshData;
        if (navMeshData != null)
        {
            string navMeshAssetPath = AssetDatabase.GenerateUniqueAssetPath(NavMeshDataPath);
            AssetDatabase.CreateAsset(navMeshData, navMeshAssetPath);
        }

        GameObject cameraView = new GameObject("CameraView");
        cameraView.transform.position = Vector3.zero;
        CameraController cameraController = cameraView.AddComponent<CameraController>();

        GameObject cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.SetParent(cameraView.transform, false);
        cameraObject.transform.localPosition = new Vector3(0f, 30f, -10f);
        cameraObject.transform.localRotation = Quaternion.Euler(40f, 0f, 0f);
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.fieldOfView = 60f;
        camera.nearClipPlane = 0.3f;
        camera.farClipPlane = 1000f;
        cameraObject.AddComponent<AudioListener>();
        UniversalAdditionalCameraData cameraData = cameraObject.AddComponent<UniversalAdditionalCameraData>();
        cameraData.renderPostProcessing = true;

        SerializedObject cameraControllerObject = new SerializedObject(cameraController);
        cameraControllerObject.FindProperty("cameraTransform").objectReferenceValue = cameraObject.transform;
        cameraControllerObject.ApplyModifiedPropertiesWithoutUndo();

        SelectController selectController = cameraObject.AddComponent<SelectController>();
        SerializedObject selectControllerObject = new SerializedObject(selectController);
        selectControllerObject.FindProperty("sceneCamera").objectReferenceValue = camera;
        selectControllerObject.FindProperty("selectionCubePrefab").objectReferenceValue = selectionPrefab;
        selectControllerObject.FindProperty("groundMask").intValue = 1 << groundLayer;
        selectControllerObject.FindProperty("playerMask").intValue = 1 << playerLayer;
        selectControllerObject.ApplyModifiedPropertiesWithoutUndo();

        GameObject lightObject = new GameObject("Directional Light");
        lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        Light directionalLight = lightObject.AddComponent<Light>();
        directionalLight.type = LightType.Directional;
        directionalLight.intensity = 1.2f;
        directionalLight.shadows = LightShadows.Soft;

        GameObject volumeObject = new GameObject("Global Volume");
        Volume volume = volumeObject.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.sharedProfile = volumeProfile;

        GameObject weatherObject = new GameObject("Weather Particles");
        weatherObject.transform.SetParent(cameraView.transform, false);
        weatherObject.transform.localPosition = new Vector3(0f, 40f, 0f);
        ParticleSystem particles = weatherObject.AddComponent<ParticleSystem>();
        ConfigureWeatherParticles(particles);
        WeatherController weatherController = weatherObject.AddComponent<WeatherController>();
        SerializedObject weatherObjectSerialized = new SerializedObject(weatherController);
        weatherObjectSerialized.FindProperty("weatherParticles").objectReferenceValue = particles;
        weatherObjectSerialized.FindProperty("directionalLight").objectReferenceValue = directionalLight;
        weatherObjectSerialized.ApplyModifiedPropertiesWithoutUndo();

        Vector3[] startingPositions =
        {
            new Vector3(-6f, 0f, -3f),
            new Vector3(0f, 0f, 0f),
            new Vector3(6f, 0f, 3f)
        };

        for (int i = 0; i < startingPositions.Length; i++)
        {
            GameObject unit = PrefabUtility.InstantiatePrefab(unitPrefab, scene) as GameObject;
            unit.name = "Unit " + (i + 1);
            unit.transform.SetParent(designRoot.transform, true);
            unit.transform.position = startingPositions[i];
        }

        string scenePath = AssetDatabase.GenerateUniqueAssetPath(ScenePath);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, scenePath);
        AddSceneToBuildSettings(scenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        ShowMessage("Стартовая сцена создана: " + scenePath + "\n\n" +
            "В ней есть камера, карта, 3 тестовых юнита, выбор мышью, NavMesh и цикл погоды.");
    }

    private static void ShowMessage(string message)
    {
        if (Application.isBatchMode)
        {
            Debug.Log("RTS Prototype: " + message);
        }
        else
        {
            EditorUtility.DisplayDialog("RTS Prototype", message, "OK");
        }
    }

    private static void EnsureFolder(string parent, string folderName)
    {
        string path = parent + "/" + folderName;
        if (!AssetDatabase.IsValidFolder(path))
        {
            AssetDatabase.CreateFolder(parent, folderName);
        }
    }

    private static Material CreateMaterial(string path, string materialName, Color color, float smoothness, bool transparent)
    {
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
        {
            return existing;
        }

        Shader shader = Shader.Find(transparent
            ? "Universal Render Pipeline/Unlit"
            : "Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        if (shader == null)
        {
            throw new System.InvalidOperationException("Не найден шейдер для материала " + materialName);
        }

        Material material = new Material(shader);
        material.name = materialName;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);

        if (transparent)
        {
            if (material.HasProperty("_Surface"))
            {
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_Blend", 0f);
                material.SetFloat("_ZWrite", 0f);
                material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                material.DisableKeyword("_SURFACE_TYPE_OPAQUE");
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }

            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
        }

        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static VolumeProfile CreateVolumeProfile()
    {
        VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
        if (profile != null)
        {
            return profile;
        }

        profile = ScriptableObject.CreateInstance<VolumeProfile>();
        Vignette vignette = profile.Add<Vignette>(true);
        vignette.intensity.overrideState = true;
        vignette.intensity.value = 0.12f;
        ColorAdjustments colorAdjustments = profile.Add<ColorAdjustments>(true);
        colorAdjustments.contrast.overrideState = true;
        colorAdjustments.contrast.value = 5f;
        AssetDatabase.CreateAsset(profile, VolumeProfilePath);
        return profile;
    }

    private static GameObject CreateSelectionPrefab(Material material)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SelectionPrefabPath);
        if (prefab != null)
        {
            return prefab;
        }

        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = "SelectionCube";
        Object.DestroyImmediate(cube.GetComponent<Collider>());
        MeshRenderer renderer = cube.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        prefab = PrefabUtility.SaveAsPrefabAsset(cube, SelectionPrefabPath);
        Object.DestroyImmediate(cube);
        return prefab;
    }

    private static GameObject CreateUnitPrefab(Material bodyMaterial, Material indicatorMaterial, int playerLayer)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(UnitPrefabPath);
        if (prefab != null)
        {
            return prefab;
        }

        GameObject root = new GameObject("PlaceholderUnit");
        root.layer = playerLayer;

        BoxCollider boxCollider = root.AddComponent<BoxCollider>();
        boxCollider.center = new Vector3(0f, 0.5f, 0f);
        boxCollider.size = new Vector3(1.8f, 1f, 2.4f);

        NavMeshAgent agent = root.AddComponent<NavMeshAgent>();
        agent.speed = 7.5f;
        agent.acceleration = 35f;
        agent.angularSpeed = 360f;
        agent.stoppingDistance = 1f;
        agent.radius = 0.5f;
        agent.height = 1.5f;

        GameObject body = CreateChildCube(root.transform, "Body", new Vector3(0f, 0.42f, 0f), new Vector3(1.35f, 0.62f, 2f), bodyMaterial, playerLayer);
        GameObject turret = CreateChildCube(root.transform, "Turret", new Vector3(0f, 0.88f, 0.1f), new Vector3(0.72f, 0.28f, 0.9f), bodyMaterial, playerLayer);
        GameObject indicator = CreateChildCube(root.transform, "SelectionIndicator", new Vector3(0f, 1.35f, 0f), new Vector3(1.15f, 0.08f, 0.08f), indicatorMaterial, playerLayer);
        indicator.SetActive(false);

        SelectableUnit selectableUnit = root.AddComponent<SelectableUnit>();
        SerializedObject selectableObject = new SerializedObject(selectableUnit);
        selectableObject.FindProperty("navMeshAgent").objectReferenceValue = agent;
        selectableObject.FindProperty("selectionIndicator").objectReferenceValue = indicator;
        selectableObject.ApplyModifiedPropertiesWithoutUndo();

        prefab = PrefabUtility.SaveAsPrefabAsset(root, UnitPrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject CreateChildCube(Transform parent, string objectName, Vector3 localPosition, Vector3 localScale, Material material, int layer)
    {
        GameObject child = GameObject.CreatePrimitive(PrimitiveType.Cube);
        child.name = objectName;
        child.layer = layer;
        child.transform.SetParent(parent, false);
        child.transform.localPosition = localPosition;
        child.transform.localScale = localScale;
        Object.DestroyImmediate(child.GetComponent<Collider>());
        child.GetComponent<MeshRenderer>().sharedMaterial = material;
        return child;
    }

    private static void ConfigureWeatherParticles(ParticleSystem particles)
    {
        ParticleSystem.MainModule main = particles.main;
        main.loop = true;
        main.playOnAwake = false;
        main.startLifetime = 8f;
        main.startSpeed = 0f;
        main.startSize = 0.18f;
        main.gravityModifier = 1f;
        main.maxParticles = 1500;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.enabled = true;
        emission.rateOverTime = 220f;

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 20f;
        shape.radiusThickness = 1f;
        shape.rotation = new Vector3(90f, 0f, 0f);

        ParticleSystemRenderer renderer = particles.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    private static void AddSceneToBuildSettings(string path)
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (EditorBuildSettingsScene scene in scenes)
        {
            if (scene.path == path)
            {
                return;
            }
        }

        scenes.Insert(0, new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
