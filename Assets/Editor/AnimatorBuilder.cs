using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// 步驟 3：建立玩家 Animator Controller（Locomotion Blend Tree + 四方向閃避 + Hit / Dead）
public static class AnimatorBuilder
{
    const string ControllerPath = "Assets/Animations/PlayerAnimator.controller";
    const string AnimDir = "Assets/ThirdParty/KayKit/Animations/";
    const float DodgeDuration = 0.35f; // 對齊 PlayerController.dodgeDuration 預設值

    public static void Build()
    {
        System.IO.Directory.CreateDirectory("Assets/Animations");
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) != null)
            AssetDatabase.DeleteAsset(ControllerPath);

        var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("AttackIndex", AnimatorControllerParameterType.Int);
        controller.AddParameter("Dodge", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("DodgeDir", AnimatorControllerParameterType.Int);
        controller.AddParameter("Skill", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("IsSkilling", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Dead", AnimatorControllerParameterType.Trigger);

        var sm = controller.layers[0].stateMachine;

        // --- Locomotion Blend Tree (Idle -> Run) ---
        var locoState = controller.CreateBlendTreeInController("Locomotion", out BlendTree locoTree, 0);
        locoTree.blendType = BlendTreeType.Simple1D;
        locoTree.blendParameter = "Speed";
        locoTree.useAutomaticThresholds = false;
        locoTree.AddChild(Clip("Rig_Medium_General", "Idle_A"), 0f);
        locoTree.AddChild(Clip("Rig_Medium_MovementBasic", "Running_A"), 3.5f);
        sm.defaultState = locoState;

        // --- 四方向閃避 ---
        var dodgeClips = new (string state, string clip, int dir)[]
        {
            ("Dodge_F", "Dodge_Forward", 0),
            ("Dodge_B", "Dodge_Backward", 1),
            ("Dodge_L", "Dodge_Left", 2),
            ("Dodge_R", "Dodge_Right", 3),
        };
        foreach (var d in dodgeClips)
        {
            var clip = Clip("Rig_Medium_MovementAdvanced", d.clip);
            var st = sm.AddState(d.state);
            st.motion = clip;
            // 播放速度對齊 0.35 秒閃避持續時間
            st.speed = clip.length / DodgeDuration;

            var enter = sm.AddAnyStateTransition(st);
            enter.hasExitTime = false;
            enter.duration = 0f;
            enter.canTransitionToSelf = false;
            enter.AddCondition(AnimatorConditionMode.If, 0f, "Dodge");
            enter.AddCondition(AnimatorConditionMode.Equals, d.dir, "DodgeDir");

            var exit = st.AddTransition(locoState);
            exit.hasExitTime = true;
            exit.exitTime = 0.95f;
            exit.duration = 0.05f;
        }

        // --- 三連擊（播放速度 1.7 倍）---
        var attackClips = new (string state, string clip, int index)[]
        {
            ("Attack1", "Melee_1H_Attack_Chop", 0),
            ("Attack2", "Melee_1H_Attack_Slice_Diagonal", 1),
            ("Attack3", "Melee_1H_Attack_Slice_Horizontal", 2),
        };
        foreach (var a in attackClips)
        {
            var st = sm.AddState(a.state);
            st.motion = Clip("Rig_Medium_CombatMelee", a.clip);
            st.speed = 1.7f;

            var enter = sm.AddAnyStateTransition(st);
            enter.hasExitTime = false;
            enter.duration = 0f;
            enter.canTransitionToSelf = false;
            enter.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            enter.AddCondition(AnimatorConditionMode.Equals, a.index, "AttackIndex");

            var exit = st.AddTransition(locoState);
            exit.hasExitTime = true;
            exit.exitTime = 1.0f;
            exit.duration = 0.05f;
        }

        // --- 技能旋風斬（Melee_2H_Attack_Spinning 0.67s 循環，對齊 0.8 秒鎖定）---
        var skillLockDuration = 0.8f;
        var skillClip = Clip("Rig_Medium_CombatMelee", "Melee_2H_Attack_Spinning");
        var skillState = sm.AddState("Skill");
        skillState.motion = skillClip;
        skillState.speed = skillClip.length / skillLockDuration;
        var skillEnter = sm.AddAnyStateTransition(skillState);
        skillEnter.hasExitTime = false;
        skillEnter.duration = 0f;
        skillEnter.canTransitionToSelf = false;
        skillEnter.AddCondition(AnimatorConditionMode.If, 0f, "Skill");
        var skillExit = skillState.AddTransition(locoState);
        skillExit.hasExitTime = false;
        skillExit.duration = 0.05f;
        skillExit.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsSkilling");

        // --- 受擊（可打斷其他狀態）---
        var hitState = sm.AddState("Hit");
        hitState.motion = Clip("Rig_Medium_General", "Hit_A");
        var hitEnter = sm.AddAnyStateTransition(hitState);
        hitEnter.hasExitTime = false;
        hitEnter.duration = 0f;
        hitEnter.canTransitionToSelf = false;
        hitEnter.AddCondition(AnimatorConditionMode.If, 0f, "Hit");
        var hitExit = hitState.AddTransition(locoState);
        hitExit.hasExitTime = true;
        hitExit.exitTime = 0.85f;
        hitExit.duration = 0.1f;

        // --- 死亡（終態，不返回）---
        var deadState = sm.AddState("Dead");
        deadState.motion = Clip("Rig_Medium_General", "Death_A");
        var deadEnter = sm.AddAnyStateTransition(deadState);
        deadEnter.hasExitTime = false;
        deadEnter.duration = 0f;
        deadEnter.canTransitionToSelf = false;
        deadEnter.AddCondition(AnimatorConditionMode.If, 0f, "Dead");

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        Debug.Log("[AnimatorBuilder] created " + ControllerPath);
    }

    static AnimationClip Clip(string fbxName, string clipName)
    {
        string path = AnimDir + fbxName + ".fbx";
        var clip = AssetDatabase.LoadAllAssetRepresentationsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => c.name == clipName);
        if (clip == null) Debug.LogError($"[AnimatorBuilder] 找不到 clip {clipName} in {path}");
        return clip;
    }
}
