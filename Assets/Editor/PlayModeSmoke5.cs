using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 步驟 5 煙霧測試：Q 旋風斬（內外圈判定/擊退/冷卻/粒子/震動）、施放限制、連擊後搖可用技能/閃避取消
public static class PlayModeSmoke5
{
    const string ArmedKey = "smoke.step5.armed";
    static int stage;
    static double stageTime;
    static double tA, tD, tH, tA2, tS, tQ, startAll;
    static GameObject player, inner, outer;
    static GameInput gameInput;
    static PlayerController controller;
    static PlayerCombat combat;
    static Health playerHealth, innerHealth, outerHealth;
    static Animator animator;
    static ParticleSystem skillVfx;
    static Camera mainCam;
    static Vector3 camBasePos;
    static Quaternion camBaseRot;
    static float maxShakePos;
    static float maxShakeAng;

    [InitializeOnLoadMethod]
    static void Init()
    {
        if (SessionState.GetBool(ArmedKey, false))
        {
            stage = 0;
            EditorApplication.update += Tick;
        }
    }

    public static void RunStep5Smoke()
    {
        SessionState.SetBool(ArmedKey, true);
        EditorSceneManager.OpenScene("Assets/Scenes/Arena.unity", OpenSceneMode.Single);
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        double now = EditorApplication.timeSinceStartup;

        if (tS > 0 && now - tS > 0.10 && now - tS < 0.60)
        {
            maxShakePos = Mathf.Max(maxShakePos, Vector3.Distance(camBasePos, mainCam.transform.position));
            maxShakeAng = Mathf.Max(maxShakeAng, Quaternion.Angle(camBaseRot, mainCam.transform.rotation));
        }

        if (stage == 0)
        {
            stage = 1; stageTime = now; startAll = now;
            player = GameObject.Find("Player");
            inner = GameObject.Find("TestEnemy");
            outer = GameObject.Find("TestEnemyOuter");
            gameInput = player.GetComponent<GameInput>();
            controller = player.GetComponent<PlayerController>();
            combat = player.GetComponent<PlayerCombat>();
            playerHealth = player.GetComponent<Health>();
            innerHealth = inner.GetComponent<Health>();
            outerHealth = outer.GetComponent<Health>();
            animator = player.GetComponentInChildren<Animator>();
            skillVfx = player.GetComponentInChildren<ParticleSystem>(true);
            mainCam = Camera.main;
            Debug.Log($"[Smoke5] refs: inner={inner.name} d={Vector3.Distance(player.transform.position, inner.transform.position):0.00} outer={outer.name} d={Vector3.Distance(player.transform.position, outer.transform.position):0.00} vfx={skillVfx != null} skillHp={innerHealth.CurrentHealth}/{outerHealth.CurrentHealth}");
        }
        else if (stage == 1 && now - stageTime > 1.0)
        {
            tA = now;
            gameInput.editorAttackPressed = true; // 開始第一段
            stage = 2;
        }
        else if (stage == 2 && now - tA > 0.12)
        {
            gameInput.editorDodgePressed = true; // 判定幀前按閃避 → 應無效
            stage = 3;
        }
        else if (stage == 3 && now - tA > 0.20)
        {
            Debug.Log($"[Smoke5] pre-hit dodge: IsDodging={controller.IsDodging} (expect False) attacking={combat.IsAttacking} index={combat.ComboIndex} innerHP={innerHealth.CurrentHealth}");
            stage = 4;
        }
        else if (stage == 4 && now - tA > 0.32)
        {
            stage = 5; stageTime = now;
            Debug.Log($"[Smoke5] after hit frame: innerHP={innerHealth.CurrentHealth} (expect 30) attacking={combat.IsAttacking} index={combat.ComboIndex} hitApplied={combat.CanDodgeCancel}; 按閃避取消後搖");
            gameInput.editorDodgePressed = true;
            tD = now;
        }
        else if (stage == 5 && now - tD > 0.06)
        {
            gameInput.editorSkillPressed = true; // 閃避中按 Q → 應無效
            Debug.Log($"[Smoke5] dodge cancel: IsDodging={controller.IsDodging} (expect True) attacking={combat.IsAttacking} (expect False) index={combat.ComboIndex} (expect 0)");
            stage = 6;
        }
        else if (stage == 6 && now - tD > 0.16)
        {
            Debug.Log($"[Smoke5] Q during dodge: IsSkilling={combat.IsSkilling} (expect False) cooldown={combat.SkillCooldownRemaining:0.00} (expect 0)");
            stage = 7;
        }
        else if (stage == 7 && now - tD > 0.55)
        {
            Debug.Log($"[Smoke5] dodge ended: IsDodging={controller.IsDodging}");
            playerHealth.TakeDamage(2f, Vector3.zero, 0f); // 進入 Hit 狀態
            gameInput.editorSkillPressed = true;           // 受擊中按 Q → 應無效
            tH = now;
            stage = 8;
        }
        else if (stage == 8 && now - tH > 0.05)
        {
            Debug.Log($"[Smoke5] Q during Hit: IsSkilling={combat.IsSkilling} (expect False) cooldown={combat.SkillCooldownRemaining:0.00} (expect 0) stateHit={animator.GetCurrentAnimatorStateInfo(0).IsName("Hit")} playerHP={playerHealth.CurrentHealth}");
            stage = 9;
        }
        else if (stage == 9 && now - tH > 0.80)
        {
            innerHealth.ResetHealth();
            outerHealth.ResetHealth();
            Debug.Log($"[Smoke5] reset: stateLoco={animator.GetCurrentAnimatorStateInfo(0).IsName("Locomotion")} innerHP={innerHealth.CurrentHealth} outerHP={outerHealth.CurrentHealth}");
            camBasePos = mainCam.transform.position;
            camBaseRot = mainCam.transform.rotation;
            tA2 = now;
            gameInput.editorAttackPressed = true; // 攻擊，判定幀後用 Q 取消後搖
            stage = 10;
        }
        else if (stage == 10 && now - tA2 > 0.30)
        {
            Debug.Log($"[Smoke5] attack before skill: innerHP={innerHealth.CurrentHealth} (expect 30) attacking={combat.IsAttacking} index={combat.ComboIndex} canCancel={combat.CanDodgeCancel}; 按 Q 施放技能取消後搖");
            tS = now;
            camBasePos = mainCam.transform.position;
            camBaseRot = mainCam.transform.rotation;
            maxShakePos = 0f; maxShakeAng = 0f;
            gameInput.editorSkillPressed = true;
            stage = 11;
        }
        else if (stage == 11 && now - tS > 0.04)
        {
            gameInput.editorSkillPressed = true; // 技能中再按 Q → 無效
            Debug.Log($"[Smoke5] skill start t+0.04: IsSkilling={combat.IsSkilling} (expect True) attacking={combat.IsAttacking} (expect False) moveLocked={controller.MovementLocked} (expect True) cooldown={combat.SkillCooldownRemaining:0.00} (expect ~5.96) stateSkill={animator.GetCurrentAnimatorStateInfo(0).IsName("Skill")} vfxPlaying={skillVfx.isPlaying} innerHP={innerHealth.CurrentHealth} (expect 30 尚未結算)");
            stage = 12;
        }
        else if (stage == 12 && now - tS > 0.40)
        {
            Debug.Log($"[Smoke5] skill hit t+0.40: innerHP={innerHealth.CurrentHealth} (expect 5) outerHP={outerHealth.CurrentHealth} (expect 40) innerKnock f={innerHealth.LastKnockbackForce} (6) dir={innerHealth.LastKnockbackDirection} (0,0,1) dur={innerHealth.LastKnockbackDuration} (0.25) outerKnock f={outerHealth.LastKnockbackForce} (0) cooldown={combat.SkillCooldownRemaining:0.00} maxShakePos={maxShakePos:0.0000} maxShakeAng={maxShakeAng:0.000}°");
            stage = 13;
        }
        else if (stage == 13 && now - tS > 0.92)
        {
            Debug.Log($"[Smoke5] skill end t+0.92: IsSkilling={combat.IsSkilling} (expect False) moveLocked={controller.MovementLocked} (expect False) stateLoco={animator.GetCurrentAnimatorStateInfo(0).IsName("Locomotion")} cooldown={combat.SkillCooldownRemaining:0.00} (expect ~5.1)");
            tQ = now;
            gameInput.editorSkillPressed = true; // 冷卻中按 Q → 無效
            stage = 14;
        }
        else if (stage == 14 && now - tQ > 0.10)
        {
            Debug.Log($"[Smoke5] Q in cooldown: IsSkilling={combat.IsSkilling} (expect False) cooldown={combat.SkillCooldownRemaining:0.00} (expect ~4.98, not reset 6)");
            playerHealth.TakeDamage(1000f, Vector3.zero, 0f); // 死亡
            gameInput.editorSkillPressed = true;
            tH = now;
            stage = 15;
        }
        else if (stage == 15 && now - tH > 0.08)
        {
            Debug.Log($"[Smoke5] Q when dead: IsSkilling={combat.IsSkilling} (expect False) alive={playerHealth.IsAlive} inputLocked={controller.InputLocked} stateDead={animator.GetCurrentAnimatorStateInfo(0).IsName("Dead")}");
            Finish();
        }
        else if (startAll > 0 && now - startAll > 25.0)
        {
            Debug.LogWarning("[Smoke5] timeout at stage " + stage);
            Finish();
        }
    }

    static void Finish()
    {
        SessionState.SetBool(ArmedKey, false);
        EditorApplication.update -= Tick;
        EditorApplication.ExitPlaymode();
        EditorApplication.Exit(0);
    }
}
