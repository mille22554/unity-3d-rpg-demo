using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

// 步驟 6：敵人物件（EnemyAnimator、紅色材質、Enemy.prefab）與場景 GameManager / EnemySpawner
public static class EnemySetup
{
    const string AnimDir = "Assets/ThirdParty/KayKit/Animations/";
    const string PrefabPath = "Assets/Prefabs/Enemy.prefab";
    const string ControllerPath = "Assets/Animations/EnemyAnimator.controller";
    const string MaterialPath = "Assets/Art/Mat_BarbarianRed.mat";
    const string ScenePath = "Assets/Scenes/Arena.unity";
    const string BarbPath = "Assets/ThirdParty/KayKit/Adventurers/Characters/Barbarian.fbx";
    const string AxePath = "Assets/ThirdParty/KayKit/Adventurers/Props/axe_2handed.fbx";

    const float SpawnDuration = 0.5f;
    const float WindupDuration = 0.6f;
    const float HitStunDuration = 0.3f;

    public static void Build()
    {
        var enemyData = DataAssetSetup.EnsureEnemyData();
        var spawnerData = DataAssetSetup.EnsureSpawnerData();
        var controller = BuildEnemyAnimator();
        var mat = BuildRedMaterial();
        BuildEnemyPrefab(controller, mat, enemyData);
        BuildSceneObjects(spawnerData);
    }

    static AnimatorController BuildEnemyAnimator()
    {
        Directory.CreateDirectory("Assets/Animations");
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) != null)
            AssetDatabase.DeleteAsset(ControllerPath);

        var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Dead", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Spawn", AnimatorControllerParameterType.Trigger);

        var sm = controller.layers[0].stateMachine;

        // Locomotion
        var loco = controller.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
        tree.blendType = BlendTreeType.Simple1D;
        tree.blendParameter = "Speed";
        tree.useAutomaticThresholds = false;
        tree.AddChild(Clip("Rig_Medium_General", "Idle_A"), 0f);
        tree.AddChild(Clip("Rig_Medium_MovementBasic", "Running_A"), 3.5f);
        sm.defaultState = loco;

        // Spawn（Spawn_Ground，調速對齊 0.5s 無碰撞時間）
        var spawnClip = Clip("Rig_Medium_General", "Spawn_Ground");
        var spawnState = sm.AddState("Spawn");
        spawnState.motion = spawnClip;
        spawnState.speed = spawnClip.length / SpawnDuration;
        AddAnyStateTrigger(sm, spawnState, "Spawn");
        AddExitTo(spawnState, loco, 1.0f, 0.05f);

        // Attack（Melee_1H_Attack_Chop，調速讓命中幀 0.4 對齊前搖結束 0.6s）
        var attackClip = Clip("Rig_Medium_CombatMelee", "Melee_1H_Attack_Chop");
        var attackState = sm.AddState("Attack");
        attackState.motion = attackClip;
        attackState.speed = 0.4f * attackClip.length / WindupDuration;
        AddAnyStateTrigger(sm, attackState, "Attack");
        AddExitTo(attackState, loco, 1.0f, 0.05f);

        // Hit（Hit_A，0.3s 硬直對齊）
        var hitClip = Clip("Rig_Medium_General", "Hit_A");
        var hitState = sm.AddState("Hit");
        hitState.motion = hitClip;
        AddAnyStateTrigger(sm, hitState, "Hit");
        AddExitTo(hitState, loco, HitStunDuration / hitClip.length, 0.05f);

        // Dead（Death_A，終態）
        var deadState = sm.AddState("Dead");
        deadState.motion = Clip("Rig_Medium_General", "Death_A");
        AddAnyStateTrigger(sm, deadState, "Dead");

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        Debug.Log($"[EnemySetup] controller created (attackSpeed={attackState.speed:0.000}, spawnSpeed={spawnState.speed:0.00})");
        return controller;
    }

    static void AddAnyStateTrigger(AnimatorStateMachine sm, AnimatorState dest, string trigger)
    {
        var t = sm.AddAnyStateTransition(dest);
        t.hasExitTime = false;
        t.duration = 0f;
        t.canTransitionToSelf = false;
        t.AddCondition(AnimatorConditionMode.If, 0f, trigger);
    }

    static void AddExitTo(AnimatorState from, AnimatorState to, float exitTime, float duration)
    {
        var t = from.AddTransition(to);
        t.hasExitTime = true;
        t.exitTime = exitTime;
        t.duration = duration;
    }

    static AnimationClip Clip(string fbxName, string clipName)
    {
        string path = AnimDir + fbxName + ".fbx";
        var clip = AssetDatabase.LoadAllAssetRepresentationsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => c.name == clipName);
        if (clip == null) Debug.LogError($"[EnemySetup] 找不到 clip {clipName} in {path}");
        return clip;
    }

    static Material BuildRedMaterial()
    {
        Directory.CreateDirectory("Assets/Art");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, MaterialPath);
        }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ThirdParty/KayKit/Adventurers/Characters/barbarian_texture.png");
        mat.SetTexture("_BaseMap", tex);
        mat.SetColor("_BaseColor", new Color(1f, 0.42f, 0.42f, 1f)); // 紅色系
        mat.SetFloat("_Smoothness", 0.15f);
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", Color.black); // 由 MaterialPropertyBlock 驅動
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void BuildEnemyPrefab(AnimatorController controller, Material redMat, EnemyData enemyData)
    {
        Directory.CreateDirectory("Assets/Prefabs");
        var root = new GameObject("Enemy");
        root.layer = 7; // Enemy

        var cc = root.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.35f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        cc.stepOffset = 0.3f;
        cc.slopeLimit = 45f;
        cc.skinWidth = 0.02f;

        var health = root.AddComponent<Health>(); // maxHealth 由 EnemyData 於 Awake 注入

        var hitFlash = root.AddComponent<HitFlash>();

        var barb = (GameObject)PrefabUtility.InstantiatePrefab(
            AssetDatabase.LoadAssetAtPath<GameObject>(BarbPath), root.transform);
        barb.name = "Barbarian";
        barb.transform.localPosition = Vector3.zero;
        barb.transform.localRotation = Quaternion.identity;

        var animator = barb.GetComponent<Animator>();
        if (animator == null) animator = barb.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.avatar = AssetDatabase.LoadAllAssetsAtPath(BarbPath).OfType<Avatar>().FirstOrDefault();
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        // 攻擊 clip 帶有玩家用的 OnHitFrame 事件，掛空接收器避免「no receiver」警告
        if (barb.GetComponent<EnemyAnimationEvents>() == null)
            barb.AddComponent<EnemyAnimationEvents>();

        foreach (var r in barb.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) mats[i] = redMat;
            r.sharedMaterials = mats;
        }

        // 斧頭掛在右手手持點
        var slot = barb.transform.Find("Rig_Medium/root/hips/spine/chest/upperarm.r/lowerarm.r/wrist.r/hand.r/handslot.r");
        if (slot != null)
        {
            var axe = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>(AxePath), slot);
            axe.name = "Axe";
            axe.transform.localPosition = Vector3.zero;
            axe.transform.localRotation = Quaternion.identity;
            axe.transform.localScale = Vector3.one;
            foreach (var r in axe.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = redMat;
                r.sharedMaterials = mats;
            }
        }
        else
        {
            Debug.LogError("[EnemySetup] 找不到 handslot.r");
        }

        var ai = root.AddComponent<EnemyAI>();
        SetField(ai, "data", enemyData);
        SetField(ai, "animator", animator);
        SetField(ai, "health", health);
        SetField(ai, "hitFlash", hitFlash);
        SetIntField(ai, "playerMask", 1 << 6); // Player layer

        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        Debug.Log("[EnemySetup] prefab saved " + PrefabPath);
    }

    static void BuildSceneObjects(SpawnerData spawnerData)
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // 移除臨時測試靶
        foreach (var name in new[] { "TestEnemy", "TestEnemyOuter" })
        {
            var old = GameObject.Find(name);
            if (old != null) Object.DestroyImmediate(old);
        }

        var player = GameObject.Find("Player");
        var playerController = player.GetComponent<PlayerController>();
        var playerHealth = player.GetComponent<Health>();

        // GameManager
        var gmGo = GameObject.Find("GameManager");
        if (gmGo == null) gmGo = new GameObject("GameManager");
        var gm = gmGo.GetComponent<GameManager>();
        if (gm == null) gm = gmGo.AddComponent<GameManager>();
        SetField(gm, "playerController", playerController);
        SetField(gm, "playerHealth", playerHealth);
        SetIntField(gm, "totalEnemies", 8);

        // EnemySpawner
        var spGo = GameObject.Find("EnemySpawner");
        if (spGo == null) spGo = new GameObject("EnemySpawner");
        var spawner = spGo.GetComponent<EnemySpawner>();
        if (spawner == null) spawner = spGo.AddComponent<EnemySpawner>();

        var prefabGo = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        var enemyAI = prefabGo.GetComponent<EnemyAI>();
        SetField(spawner, "data", spawnerData);
        SetField(spawner, "enemyPrefab", enemyAI);
        SetField(spawner, "gameManager", gm);
        SetField(spawner, "playerTarget", player.transform);

        var spawnPointsRoot = GameObject.Find("Arena/SpawnPoints");
        var points = new Object[4];
        for (int i = 0; i < 4; i++)
        {
            var t = spawnPointsRoot.transform.Find("EnemySpawnPoint_" + i);
            points[i] = t;
            if (t == null) Debug.LogError("[EnemySetup] 缺少 EnemySpawnPoint_" + i);
        }
        SetArrayField(spawner, "spawnPoints", points);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("[EnemySetup] scene objects saved");
    }

    // --- SerializedObject 小工具 ---
    static void SetField(Object obj, string fieldName, Object value)
    {
        var so = new SerializedObject(obj);
        var prop = so.FindProperty(fieldName);
        if (prop == null) { Debug.LogError($"[EnemySetup] 找不到欄位 {obj.GetType().Name}.{fieldName}"); return; }
        prop.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetField(Object obj, string fieldName, float value) => SetFloatField(obj, fieldName, value);

    static void SetFloatField(Object obj, string fieldName, float value)
    {
        var so = new SerializedObject(obj);
        var prop = so.FindProperty(fieldName);
        if (prop == null) { Debug.LogError($"[EnemySetup] 找不到欄位 {obj.GetType().Name}.{fieldName}"); return; }
        prop.floatValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetIntField(Object obj, string fieldName, int value)
    {
        var so = new SerializedObject(obj);
        var prop = so.FindProperty(fieldName);
        if (prop == null) { Debug.LogError($"[EnemySetup] 找不到欄位 {obj.GetType().Name}.{fieldName}"); return; }
        prop.intValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetArrayField(Object obj, string fieldName, Object[] values)
    {
        var so = new SerializedObject(obj);
        var prop = so.FindProperty(fieldName);
        if (prop == null || !prop.isArray) { Debug.LogError($"[EnemySetup] 找不到陣列欄位 {obj.GetType().Name}.{fieldName}"); return; }
        prop.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
