using System.IO;
using System.Linq;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

// 步驟 2：把玩家（Knight + CharacterController + GameInput + PlayerController）
// 與 Cinemachine 3.x 軌道相機加入 Arena 場景
public static class PlayerSceneBuilder
{
    const string ScenePath = "Assets/Scenes/Arena.unity";
    const string InputPath = "Assets/Settings/GameControls.inputactions";
    const string KnightPath = "Assets/ThirdParty/KayKit/Adventurers/Characters/Knight.fbx";

    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // 重跑時先清掉舊的 Player / CameraRig
        foreach (var name in new[] { "Player", "CameraRig" })
        {
            var old = GameObject.Find(name);
            if (old != null) Object.DestroyImmediate(old);
        }

        var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
        if (actions == null) Debug.LogError("[PlayerSceneBuilder] 找不到 " + InputPath);

        // --- 玩家 ---
        var start = GameObject.Find("PlayerStart");
        Vector3 startPos = start != null ? start.transform.position : new Vector3(0f, 0f, -8f);

        var player = new GameObject("Player");
        player.transform.position = startPos;
        player.transform.rotation = Quaternion.identity;
        player.tag = "Player";
        player.layer = 6; // Player layer

        var cc = player.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.35f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        cc.stepOffset = 0.3f;
        cc.slopeLimit = 45f;
        cc.skinWidth = 0.02f;

        var gameInput = player.AddComponent<GameInput>();
        SetField(gameInput, "actions", actions);

        var health = player.AddComponent<Health>();
        SetField(health, "maxHealth", 100f);

        var controller = player.AddComponent<PlayerController>();
        SetField(controller, "input", gameInput);
        SetField(controller, "cameraTransform", Camera.main != null ? Camera.main.transform : null);
        SetField(controller, "health", health);

        var knight = (GameObject)PrefabUtility.InstantiatePrefab(
            AssetDatabase.LoadAssetAtPath<GameObject>(KnightPath), player.transform);
        knight.name = "Knight";
        knight.transform.localPosition = Vector3.zero;
        knight.transform.localRotation = Quaternion.identity;

        // Generic 骨架動畫：Animator 掛在角色模型根（與動畫 FBX 的根一致）
        var animator = knight.GetComponent<Animator>();
        if (animator == null) animator = knight.AddComponent<Animator>();
        animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/PlayerAnimator.controller");
        animator.avatar = AssetDatabase.LoadAllAssetsAtPath(KnightPath).OfType<Avatar>().FirstOrDefault();
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        SetField(controller, "animator", animator);

        // --- 戰鬥與動畫事件轉發 ---
        var combat = player.AddComponent<PlayerCombat>();
        SetField(combat, "input", gameInput);
        SetField(combat, "controller", controller);
        SetField(combat, "animator", animator);
        SetField(combat, "health", health);
        SetField(combat, "cameraTransform", Camera.main != null ? Camera.main.transform : null);
        SetIntField(combat, "enemyMask", 1 << 7); // Enemy layer
        SetArrayField(combat, "attackClips", new Object[]
        {
            Clip("Rig_Medium_CombatMelee", "Melee_1H_Attack_Chop"),
            Clip("Rig_Medium_CombatMelee", "Melee_1H_Attack_Slice_Diagonal"),
            Clip("Rig_Medium_CombatMelee", "Melee_1H_Attack_Slice_Horizontal"),
        });

        var relay = knight.AddComponent<PlayerAnimationEvents>();
        SetField(relay, "combat", combat);
        SetField(controller, "combat", combat);

        // --- 技能特效（粒子環）與鏡頭震動來源 ---
        var skillVfx = BuildSkillVfx(player.transform);
        SetField(combat, "skillVfx", skillVfx);

        var impulse = player.AddComponent<CinemachineImpulseSource>();
        impulse.DefaultVelocity = new Vector3(-0.6f, 1f, 0f);
        impulse.ImpulseDefinition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
        impulse.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Recoil;
        impulse.ImpulseDefinition.ImpulseDuration = 0.25f;
        impulse.ImpulseDefinition.ImpulseChannel = 1;
        SetField(combat, "impulseSource", impulse);

        var camTarget = new GameObject("CameraTarget");
        camTarget.transform.SetParent(player.transform, false);
        camTarget.transform.localPosition = new Vector3(0f, 1.4f, 0f);

        // --- 相機 ---
        var mainCam = Camera.main;
        if (mainCam != null && mainCam.GetComponent<CinemachineBrain>() == null)
            mainCam.gameObject.AddComponent<CinemachineBrain>();

        var rig = new GameObject("CameraRig");
        rig.transform.position = startPos + Vector3.up * 1.4f;
        var vcam = rig.AddComponent<CinemachineCamera>();
        vcam.Follow = camTarget.transform;
        vcam.LookAt = camTarget.transform;
        vcam.Lens.FieldOfView = 55f;
        vcam.Lens.NearClipPlane = 0.1f;
        vcam.Lens.FarClipPlane = 120f;

        var orbital = rig.AddComponent<CinemachineOrbitalFollow>();
        orbital.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.Sphere;
        orbital.Radius = 6f;
        orbital.HorizontalAxis.Value = 0f;
        orbital.HorizontalAxis.Recentering.Enabled = false;
        orbital.VerticalAxis.Value = 20f;
        orbital.VerticalAxis.Range = new Vector2(-20f, 60f);
        orbital.VerticalAxis.Wrap = false;
        orbital.VerticalAxis.Recentering.Enabled = false;
        orbital.TrackerSettings.PositionDamping = new Vector3(0.12f, 0.12f, 0.12f);

        var composer = rig.AddComponent<CinemachineRotationComposer>();
        composer.Damping = new Vector2(0.15f, 0.15f);

        var cameraCtl = rig.AddComponent<ThirdPersonCamera>();
        SetField(cameraCtl, "orbital", orbital);
        SetField(cameraCtl, "input", gameInput);

        // 鏡頭震動監聽（Channel 1 對應衝擊來源）
        var listener = rig.AddComponent<CinemachineImpulseListener>();
        listener.ChannelMask = 1;
        listener.Gain = 1f;

        BuildTestEnemy("TestEnemy", new Vector3(0f, 0f, -6f));
        BuildTestEnemy("TestEnemyOuter", new Vector3(4.5f, 0f, -6f));

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("[PlayerSceneBuilder] player+camera saved to " + ScenePath);
    }

    // 技能粒子環：環狀發射、0.4 秒消散（掛在玩家底下，不需 Instantiate）
    static ParticleSystem BuildSkillVfx(Transform parent)
    {
        var old = parent.Find("SkillVfx");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        var go = new GameObject("SkillVfx");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0f, 0.05f, 0f);

        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = 0.4f;
        main.loop = false;
        main.playOnAwake = false;
        main.startLifetime = 0.4f;
        main.startSpeed = 0f;
        main.startSize = 0.28f;
        main.maxParticles = 128;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 64) });

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.rotation = new Vector3(90f, 0f, 0f); // 平放於 XZ 平面
        shape.radius = 2.6f;
        shape.radiusThickness = 0f;                // 只在圓周發射

        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.45f, 0.9f, 1f), 0f),
                new GradientColorKey(new Color(0.8f, 0.95f, 1f), 1f),
            },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(grad);

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.material = CreateOrLoadVfxMaterial();
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        return ps;
    }

    static Material CreateOrLoadVfxMaterial()
    {
        string path = "Assets/Art/SkillVfx.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;

        Directory.CreateDirectory("Assets/Art");
        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        var mat = new Material(shader);
        mat.SetColor("_BaseColor", new Color(0.45f, 0.9f, 1f, 1f));
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", new Color(0.45f, 0.9f, 1f) * 2f);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    // 步驟 4/5 驗證用臨時靶（步驟 6 建正式敵人 prefab 時移除）：Barbarian + Health 40 + 膠囊碰撞體
    static void BuildTestEnemy(string enemyName, Vector3 position)
    {
        var old = GameObject.Find(enemyName);
        if (old != null) Object.DestroyImmediate(old);

        var enemy = new GameObject(enemyName);
        enemy.transform.position = position;
        enemy.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        enemy.layer = 7; // Enemy layer

        var cap = enemy.AddComponent<CapsuleCollider>();
        cap.center = new Vector3(0f, 0.9f, 0f);
        cap.radius = 0.4f;
        cap.height = 1.8f;

        var enemyHealth = enemy.AddComponent<Health>();
        SetField(enemyHealth, "maxHealth", 40f);

        string barbPath = "Assets/ThirdParty/KayKit/Adventurers/Characters/Barbarian.fbx";
        var barb = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(barbPath), enemy.transform);
        barb.name = "Barbarian";
        barb.transform.localPosition = Vector3.zero;
        barb.transform.localRotation = Quaternion.identity;

        var barbAnim = barb.GetComponent<Animator>();
        if (barbAnim == null) barbAnim = barb.AddComponent<Animator>();
        barbAnim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/PlayerAnimator.controller");
        barbAnim.avatar = AssetDatabase.LoadAllAssetsAtPath(barbPath).OfType<Avatar>().FirstOrDefault();
        barbAnim.applyRootMotion = false;
        barbAnim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
    }

    static AnimationClip Clip(string fbxName, string clipName)
    {
        string path = "Assets/ThirdParty/KayKit/Animations/" + fbxName + ".fbx";
        return AssetDatabase.LoadAllAssetRepresentationsAtPath(path)
            .OfType<AnimationClip>().FirstOrDefault(c => c.name == clipName);
    }

    // 設定 private [SerializeField] 欄位
    static void SetField(Object obj, string fieldName, Object value)
    {
        var so = new SerializedObject(obj);
        var prop = so.FindProperty(fieldName);
        if (prop == null)
        {
            Debug.LogError($"[PlayerSceneBuilder] 找不到欄位 {obj.GetType().Name}.{fieldName}");
            return;
        }
        prop.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetField(Object obj, string fieldName, float value)
    {
        var so = new SerializedObject(obj);
        var prop = so.FindProperty(fieldName);
        if (prop == null)
        {
            Debug.LogError($"[PlayerSceneBuilder] 找不到欄位 {obj.GetType().Name}.{fieldName}");
            return;
        }
        prop.floatValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetIntField(Object obj, string fieldName, int value)
    {
        var so = new SerializedObject(obj);
        var prop = so.FindProperty(fieldName);
        if (prop == null)
        {
            Debug.LogError($"[PlayerSceneBuilder] 找不到欄位 {obj.GetType().Name}.{fieldName}");
            return;
        }
        prop.intValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetArrayField(Object obj, string fieldName, Object[] values)
    {
        var so = new SerializedObject(obj);
        var prop = so.FindProperty(fieldName);
        if (prop == null || !prop.isArray)
        {
            Debug.LogError($"[PlayerSceneBuilder] 找不到陣列欄位 {obj.GetType().Name}.{fieldName}");
            return;
        }
        prop.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
