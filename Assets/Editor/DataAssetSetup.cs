using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 建立／綁定 ScriptableObject 資料資產（冪等：已存在只載入，不覆蓋既有數值）
public static class DataAssetSetup
{
    public const string DataFolder = "Assets/Data";
    public const string EnemyDataPath = DataFolder + "/EnemyData.asset";
    public const string PlayerDataPath = DataFolder + "/PlayerData.asset";
    public const string SpawnerDataPath = DataFolder + "/SpawnerData.asset";
    const string ScenePath = "Assets/Scenes/Arena.unity";
    const string EnemyPrefabPath = "Assets/Prefabs/Enemy.prefab";

    static void EnsureDataFolder()
    {
        if (!AssetDatabase.IsValidFolder(DataFolder))
            AssetDatabase.CreateFolder("Assets", "Data");
        Directory.CreateDirectory(DataFolder);
    }

    public static EnemyData EnsureEnemyData()
    {
        var existing = AssetDatabase.LoadAssetAtPath<EnemyData>(EnemyDataPath);
        if (existing != null) return existing;

        EnsureDataFolder();
        var asset = ScriptableObject.CreateInstance<EnemyData>();
        // 值 = 遷移表現值（Enemy.prefab 的 EnemyAI 序列化值）
        asset.maxHealth = 40f;
        asset.moveSpeed = 3.2f;
        asset.turnSpeed = 540f;
        asset.stopDistance = 1.4f;
        asset.attackRange = 1.6f;
        asset.windupTime = 0.6f;
        asset.attackStateDuration = 0.05f;
        asset.attackForwardOffset = 1.0f;
        asset.attackRadius = 1.4f;
        asset.attackHitHeight = 0.9f;
        asset.attackDamage = 10f;
        asset.recoverTime = 0.8f;
        asset.attackCooldown = 1.2f;
        asset.interruptedCooldown = 0.6f;
        asset.hitStunTime = 0.3f;
        asset.separationRadius = 0.9f;
        asset.separationSpeed = 2.5f;
        AssetDatabase.CreateAsset(asset, EnemyDataPath);
        EditorUtility.SetDirty(asset);
        Debug.Log("[DataAssetSetup] created " + EnemyDataPath);
        return asset;
    }

    public static PlayerData EnsurePlayerData()
    {
        var existing = AssetDatabase.LoadAssetAtPath<PlayerData>(PlayerDataPath);
        if (existing != null) return existing;

        EnsureDataFolder();
        var asset = ScriptableObject.CreateInstance<PlayerData>();
        // 值 = 遷移表現值（Arena 場景的 PlayerController / PlayerCombat 序列化值）
        asset.maxHealth = 100f;
        asset.moveSpeed = 5.5f;
        asset.turnSpeed = 720f;
        asset.dodgeSpeed = 12f;
        asset.dodgeDuration = 0.35f;
        asset.dodgeCooldown = 0.8f;
        asset.hitStunTime = 0.6f;
        asset.comboDamages = new[] { 10, 12, 18 };
        asset.inputBufferTime = 0.25f;
        asset.comboResetGrace = 0.15f;
        asset.stepDistance = 0.3f;
        asset.attackSpeed = 1.7f;
        asset.hitForwardOffset = 1.0f;
        asset.hitRadius = 1.2f;
        asset.hitHeight = 0.9f;
        asset.thirdHitKnockbackForce = 4f;
        asset.thirdHitKnockbackDuration = 0.2f;
        asset.softAimRadius = 3f;
        asset.softAimAngle = 60f;
        asset.skillDelay = 0.25f;
        asset.skillRadius = 3f;
        asset.skillDamage = 25f;
        asset.skillKnockbackForce = 6f;
        asset.skillKnockbackDuration = 0.25f;
        asset.skillMovementLockTime = 0.8f;
        asset.skillCooldown = 6f;
        asset.skillImpulseForce = 0.15f;
        AssetDatabase.CreateAsset(asset, PlayerDataPath);
        EditorUtility.SetDirty(asset);
        Debug.Log("[DataAssetSetup] created " + PlayerDataPath);
        return asset;
    }

    public static SpawnerData EnsureSpawnerData()
    {
        var existing = AssetDatabase.LoadAssetAtPath<SpawnerData>(SpawnerDataPath);
        if (existing != null) return existing;

        EnsureDataFolder();
        var asset = ScriptableObject.CreateInstance<SpawnerData>();
        // 值 = 遷移表現值（Arena 場景的 EnemySpawner 序列化值 + Enemy.prefab 的 spawnDuration）
        asset.totalCount = 8;
        asset.maxAlive = 3;
        asset.respawnDelay = 1.0f;
        asset.spawnProtectionTime = 0.5f;
        AssetDatabase.CreateAsset(asset, SpawnerDataPath);
        EditorUtility.SetDirty(asset);
        Debug.Log("[DataAssetSetup] created " + SpawnerDataPath);
        return asset;
    }

    public static void EnsureAssets()
    {
        EnsureEnemyData();
        EnsurePlayerData();
        EnsureSpawnerData();
        AssetDatabase.SaveAssets();
    }

    // 綁定目前作用中場景內的 PlayerController / PlayerCombat / EnemySpawner（僅改參照，不覆蓋其他欄位）
    public static bool BindSceneReferences(GameObject playerOverride = null, EnemySpawner spawnerOverride = null)
    {
        bool changed = false;

        var playerGo = playerOverride != null ? playerOverride : GameObject.Find("Player");
        if (playerGo != null)
        {
            var playerData = AssetDatabase.LoadAssetAtPath<PlayerData>(PlayerDataPath);
            if (playerData == null) playerData = EnsurePlayerData();
            var controller = playerGo.GetComponent<PlayerController>();
            if (controller != null) changed |= SetObjectField(controller, "data", playerData);
            var combat = playerGo.GetComponent<PlayerCombat>();
            if (combat != null) changed |= SetObjectField(combat, "data", playerData);
        }

        var spawner = spawnerOverride != null
            ? spawnerOverride
            : Object.FindFirstObjectByType<EnemySpawner>(FindObjectsInactive.Include);
        if (spawner != null)
        {
            var spawnerData = AssetDatabase.LoadAssetAtPath<SpawnerData>(SpawnerDataPath);
            if (spawnerData == null) spawnerData = EnsureSpawnerData();
            changed |= SetObjectField(spawner, "data", spawnerData);
        }

        if (changed)
        {
            var activeScene = SceneManager.GetActiveScene();
            if (activeScene.IsValid()) EditorSceneManager.MarkSceneDirty(activeScene);
        }
        return changed;
    }

    // 綁定 Enemy.prefab 的 EnemyAI.data（只改參照）
    public static bool BindEnemyPrefab(EnemyData enemyData = null)
    {
        if (enemyData == null) enemyData = AssetDatabase.LoadAssetAtPath<EnemyData>(EnemyDataPath);
        if (enemyData == null) enemyData = EnsureEnemyData();
        if (AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPrefabPath) == null)
        {
            Debug.LogWarning("[DataAssetSetup] 找不到 " + EnemyPrefabPath + "，略過 prefab 綁定");
            return false;
        }

        var root = PrefabUtility.LoadPrefabContents(EnemyPrefabPath);
        if (root == null) return false;
        bool changed = false;
        var ai = root.GetComponent<EnemyAI>();
        if (ai != null) changed |= SetObjectField(ai, "data", enemyData);
        else Debug.LogError("[DataAssetSetup] Enemy.prefab 缺少 EnemyAI");

        if (changed)
        {
            PrefabUtility.SaveAsPrefabAsset(root, EnemyPrefabPath);
        }
        PrefabUtility.UnloadPrefabContents(root);
        return changed;
    }

    // 供其他建置腳本呼叫：確保三份資產存在、綁定目前場景與 Enemy.prefab（不更動場景存檔時機）
    public static void EnsureAssetsAndBindExisting()
    {
        EnsureAssets();
        BindSceneReferences();
        BindEnemyPrefab();
        AssetDatabase.SaveAssets();
    }

    // 批次進入點：冪等建立三份資產、綁定 Arena 場景與 Enemy.prefab
    public static void Build()
    {
        EnsureAssets();
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        bool sceneChanged = BindSceneReferences();
        if (sceneChanged)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
        bool prefabChanged = BindEnemyPrefab();
        AssetDatabase.SaveAssets();
        Debug.Log($"[DataAssetSetup] Build done: sceneChanged={sceneChanged} prefabChanged={prefabChanged} enemy={EnemyDataPath} player={PlayerDataPath} spawner={SpawnerDataPath}");
    }

    static bool SetObjectField(Object target, string fieldName, Object value)
    {
        if (target == null) return false;
        var so = new SerializedObject(target);
        var prop = so.FindProperty(fieldName);
        if (prop == null)
        {
            Debug.LogError($"[DataAssetSetup] 找不到欄位 {target.GetType().Name}.{fieldName}");
            return false;
        }
        if (prop.objectReferenceValue == value) return false;
        prop.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(target);
        return true;
    }
}
