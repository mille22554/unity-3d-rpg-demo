using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// 步驟 1：建立競技場場景（地板、牆、柱、燈光、霧、後處理、生成點）
public static class ArenaSceneBuilder
{
    const string ScenePath = "Assets/Scenes/Arena.unity";
    const string DungeonDir = "Assets/ThirdParty/Kenney/ModularDungeon/";
    const int HalfTiles = 4;          // 8x8 片 4m 地板 = 32x32m
    const float TileSize = 4f;
    const float WallOffset = 18f;     // 牆中心線

    public static void Build()
    {
        DataAssetSetup.EnsureAssets();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        SetupEnvironment();
        BuildLighting();
        BuildCamera();
        BuildArena();

        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("[ArenaSceneBuilder] scene saved: " + ScenePath);
    }

    static void SetupEnvironment()
    {
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.36f, 0.40f, 0.46f);
        RenderSettings.skybox = null;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.006f;
        RenderSettings.fogColor = new Color(0.55f, 0.68f, 0.80f);
    }

    static void BuildLighting()
    {
        var lightGo = new GameObject("Directional Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = new Color(1f, 0.95f, 0.85f);
        light.intensity = 1.4f;
        light.shadows = LightShadows.Soft;
        light.shadowStrength = 0.85f;
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        RenderSettings.sun = light;

        var volumeGo = new GameObject("Global Volume");
        var volume = volumeGo.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 0;
        volume.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/SampleSceneProfile.asset");
    }

    static void BuildCamera()
    {
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.55f, 0.68f, 0.80f);
        cam.fieldOfView = 55f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 120f;
        camGo.AddComponent<AudioListener>();
        var urpData = camGo.AddComponent<UniversalAdditionalCameraData>();
        urpData.renderPostProcessing = true;
        urpData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        camGo.transform.position = new Vector3(0f, 8f, -14f);
        camGo.transform.rotation = Quaternion.Euler(24f, 0f, 0f);
    }

    static void BuildArena()
    {
        var root = new GameObject("Arena");

        // 平面碰撞（地板模型本身無碰撞體）
        var ground = new GameObject("GroundCollider");
        ground.transform.SetParent(root.transform, false);
        var groundBox = ground.AddComponent<BoxCollider>();
        groundBox.center = new Vector3(0f, -0.12f, 0f);
        groundBox.size = new Vector3(HalfTiles * 2 * TileSize, 0.2f, HalfTiles * 2 * TileSize); // 頂面 y=-0.02（配合 CharacterController skinWidth）

        // 地板 8x8
        var floorRoot = new GameObject("Floor");
        floorRoot.transform.SetParent(root.transform, false);
        for (int i = 0; i < HalfTiles * 2; i++)
        {
            for (int j = 0; j < HalfTiles * 2; j++)
            {
                bool detail = (i == 2 || i == 5) && (j == 2 || j == 5);
                var tile = SpawnModel(floorRoot.transform, detail ? "template-floor-detail" : "template-floor",
                    new Vector3(-14f + i * TileSize, 0f, -14f + j * TileSize), Quaternion.identity);
                // 地板不投影，避免平面自體陰影條紋
                tile.GetComponentInChildren<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                MarkStatic(tile);
            }
        }

        // 四面牆，每面 8 段
        var wallRoot = new GameObject("Walls");
        wallRoot.transform.SetParent(root.transform, false);
        for (int side = 0; side < 4; side++)
        {
            // yaw 0=北(z+)、90=東(x+)、180=南(z-)、270=西(x-)
            Quaternion rot = Quaternion.Euler(0f, side * 90f, 0f);
            Vector3 normal = rot * Vector3.forward;
            for (int k = 0; k < HalfTiles * 2; k++)
            {
                float t = -14f + k * TileSize;
                bool detail = k == 1 || k == 6;
                Vector3 pos = normal * WallOffset + rot * Vector3.right * t;
                var wall = SpawnModel(wallRoot.transform, detail ? "template-wall-detail-a" : "template-wall", pos, rot);
                AddBoxCollider(wall);
                MarkStatic(wall);
            }
        }

        // 四角角塊
        var cornerRoot = new GameObject("Corners");
        cornerRoot.transform.SetParent(root.transform, false);
        Vector3[] cornerPos = { new Vector3(18, 0, 18), new Vector3(-18, 0, 18), new Vector3(-18, 0, -18), new Vector3(18, 0, -18) };
        float[] cornerYaw = { 0f, 270f, 180f, 90f };
        for (int c = 0; c < 4; c++)
        {
            var corner = SpawnModel(cornerRoot.transform, "template-corner", cornerPos[c], Quaternion.Euler(0f, cornerYaw[c], 0f));
            AddBoxCollider(corner);
            MarkStatic(corner);
        }

        // 場內四根柱子（四角內側，避開中心軸線以免擋住預設相機）
        var pillarRoot = new GameObject("Pillars");
        pillarRoot.transform.SetParent(root.transform, false);
        Vector3[] pillarPos = { new Vector3(13, 0, 13), new Vector3(-13, 0, 13), new Vector3(-13, 0, -13), new Vector3(13, 0, -13) };
        for (int p = 0; p < pillarPos.Length; p++)
        {
            var pillar = SpawnModel(pillarRoot.transform, "template-detail", pillarPos[p], Quaternion.Euler(0f, p * 90f, 0f));
            AddBoxCollider(pillar);
            MarkStatic(pillar);
        }

        // 生成點與玩家起點
        var points = new GameObject("SpawnPoints");
        points.transform.SetParent(root.transform, false);
        Vector3[] spawnPos = { new Vector3(11, 0, 11), new Vector3(-11, 0, 11), new Vector3(-11, 0, -11), new Vector3(11, 0, -11) };
        for (int s = 0; s < spawnPos.Length; s++)
        {
            var sp = new GameObject("EnemySpawnPoint_" + s);
            sp.transform.SetParent(points.transform, false);
            sp.transform.position = spawnPos[s];
            // 面向場中心
            sp.transform.rotation = Quaternion.LookRotation(-spawnPos[s]);
        }
        var playerStart = new GameObject("PlayerStart");
        playerStart.transform.SetParent(points.transform, false);
        playerStart.transform.position = new Vector3(0f, 0f, -4f);
        playerStart.transform.rotation = Quaternion.identity;
    }

    static GameObject SpawnModel(Transform parent, string fbxName, Vector3 pos, Quaternion rot)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DungeonDir + fbxName + ".fbx");
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.name = fbxName;
        go.transform.SetPositionAndRotation(pos, rot);
        return go;
    }

    static void MarkStatic(GameObject go)
    {
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
    }

    // 依 Renderer bounds 加 BoxCollider（模型無碰撞體）
    static void AddBoxCollider(GameObject go)
    {
        var renderer = go.GetComponentInChildren<Renderer>();
        if (renderer == null) return;
        var box = go.AddComponent<BoxCollider>();
        Bounds b = renderer.localBounds;
        box.center = b.center;
        box.size = b.size;
    }
}
