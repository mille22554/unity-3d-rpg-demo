using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 步驟 10 修整：相機半徑/FOV、Deoccluder、玩家右手 sword、淺藍灰天空與霧色
public static class Step10Setup
{
    const string ScenePath = "Assets/Scenes/Arena.unity";
    const string SwordPath = "Assets/ThirdParty/KayKit/Adventurers/Props/sword_1handed.fbx";
    static readonly Color SkyColor = new Color(0.55f, 0.68f, 0.80f);

    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        DataAssetSetup.EnsureAssetsAndBindExisting();

        // --- 相機：半徑 10、FOV 55、預設俯角 25°、Deoccluder（牆邊不拉過近）---
        var rig = GameObject.Find("CameraRig");
        var orbital = rig.GetComponent<CinemachineOrbitalFollow>();
        orbital.Radius = 10f;
        orbital.VerticalAxis.Value = 25f;
        var vcam = rig.GetComponent<CinemachineCamera>();
        vcam.Lens.FieldOfView = 55f;

        var deoccluder = rig.GetComponent<CinemachineDeoccluder>();
        if (deoccluder == null) deoccluder = rig.AddComponent<CinemachineDeoccluder>();
        deoccluder.CollideAgainst = 1 << 0; // Default（牆、柱、地板）
        deoccluder.MinimumDistanceFromTarget = 0.35f;
        deoccluder.AvoidObstacles.Enabled = true;
        deoccluder.AvoidObstacles.CameraRadius = 0.2f;
        deoccluder.AvoidObstacles.SmoothingTime = 0.25f;
        deoccluder.AvoidObstacles.Damping = 0.45f;
        deoccluder.AvoidObstacles.DampingWhenOccluded = 0.2f;

        // --- 出生點內移到 (0,0,-4)：半徑 10m 時背後仍有 2m 以上空間（南牆內面 z=-16）---
        var startGo = GameObject.Find("Arena/SpawnPoints/PlayerStart");
        if (startGo != null) startGo.transform.position = new Vector3(0f, 0f, -4f);
        var playerGo = GameObject.Find("Player");
        if (playerGo != null)
        {
            playerGo.transform.position = new Vector3(0f, 0f, -4f);
            playerGo.transform.rotation = Quaternion.identity;
        }

        // --- 天空／霧色 ---
        var mainCam = GameObject.Find("Main Camera").GetComponent<Camera>();
        mainCam.clearFlags = CameraClearFlags.SolidColor;
        mainCam.backgroundColor = SkyColor;
        var introGo = GameObject.Find("IntroCamera");
        if (introGo != null)
        {
            var ic = introGo.GetComponent<Camera>();
            ic.clearFlags = CameraClearFlags.SolidColor;
            ic.backgroundColor = SkyColor;
        }
        RenderSettings.fog = true;
        RenderSettings.fogColor = SkyColor;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.006f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.36f, 0.40f, 0.46f);

        // --- 場內柱子移到四角方向，避免預設出生點相機被柱子遮擋（半徑 8m 可完整使用）---
        var pillars = GameObject.Find("Arena/Pillars");
        if (pillars != null)
        {
            Vector3[] pillarPos =
            {
                new Vector3(13f, 0f, 13f),
                new Vector3(-13f, 0f, 13f),
                new Vector3(-13f, 0f, -13f),
                new Vector3(13f, 0f, -13f),
            };
            for (int i = 0; i < pillars.transform.childCount && i < pillarPos.Length; i++)
                pillars.transform.GetChild(i).position = pillarPos[i];
        }

        // --- 玩家右手 sword ---
        var knight = GameObject.Find("Player").transform.Find("Knight");
        var slot = knight != null ? knight.Find("Rig_Medium/root/hips/spine/chest/upperarm.r/lowerarm.r/wrist.r/hand.r/handslot.r") : null;
        if (slot == null)
        {
            Debug.LogError("[Step10Setup] 找不到 Knight handslot.r");
        }
        else
        {
            var old = slot.Find("Sword");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var swordPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SwordPath);
            var sword = (GameObject)PrefabUtility.InstantiatePrefab(swordPrefab, slot);
            sword.name = "Sword";
            sword.transform.localPosition = Vector3.zero;
            sword.transform.localRotation = Quaternion.identity;
            sword.transform.localScale = Vector3.one;
            var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Mat_Knight.mat");
            foreach (var r in sword.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                r.sharedMaterials = mats;
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log($"[Step10Setup] done: orbital.Radius={orbital.Radius} fov={vcam.Lens.FieldOfView} sky={SkyColor}");
    }
}
