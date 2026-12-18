using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 步驟 4 煙霧測試：三連擊傷害 10/12/18、單次揮擊去重、輸入緩衝連段、第三段擊退、軟性索敵、
// 受擊打斷歸零、Barbarian Generic 動畫骨骼確認
public static class PlayModeSmoke4
{
    const string ArmedKey = "smoke.step4.armed";
    static int stage;
    static double stageTime;
    static double t0;
    static GameObject player;
    static GameObject enemy;
    static GameInput gameInput;
    static PlayerController controller;
    static PlayerCombat combat;
    static Health playerHealth;
    static Health enemyHealth;
    static Animator playerAnimator;
    static Transform barbHand;
    static Quaternion barbHandSnapshot;
    static Animator barbAnimator;
    static Transform knightHand;
    static Quaternion knightHandSnapshot;
    static float maxBarbDelta;
    static float maxKnightDelta;

    [InitializeOnLoadMethod]
    static void Init()
    {
        if (SessionState.GetBool(ArmedKey, false))
        {
            stage = 0;
            EditorApplication.update += Tick;
        }
    }

    public static void RunStep4Smoke()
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

        if (stage == 2 && barbHand != null && knightHand != null)
        {
            maxBarbDelta = Mathf.Max(maxBarbDelta, Quaternion.Angle(barbHandSnapshot, barbHand.localRotation));
            maxKnightDelta = Mathf.Max(maxKnightDelta, Quaternion.Angle(knightHandSnapshot, knightHand.localRotation));
        }

        if (stage == 0)
        {
            stage = 1; stageTime = now;
            player = GameObject.Find("Player");
            enemy = GameObject.Find("TestEnemy");
            gameInput = player.GetComponent<GameInput>();
            controller = player.GetComponent<PlayerController>();
            combat = player.GetComponent<PlayerCombat>();
            playerHealth = player.GetComponent<Health>();
            playerAnimator = player.GetComponentInChildren<Animator>();
            enemyHealth = enemy.GetComponent<Health>();
            barbHand = FindDeep(enemy.transform, "hand.r");
            barbAnimator = enemy.GetComponentInChildren<Animator>();
            knightHand = FindDeep(player.transform, "hand.r");
            Debug.Log($"[Smoke4] refs: combat={combat != null} enemyHealth={enemyHealth.CurrentHealth}/40 enemyLayer={enemy.layer} mask={(combat != null)} barbHand={barbHand != null} enemyAnimator={barbAnimator != null} ctrl={(barbAnimator != null && barbAnimator.runtimeAnimatorController != null ? barbAnimator.runtimeAnimatorController.name : "null")}");
        }
        else if (stage == 1 && now - stageTime > 1.0)
        {
            barbHandSnapshot = barbHand.localRotation;
            knightHandSnapshot = knightHand.localRotation;
            maxBarbDelta = 0f; maxKnightDelta = 0f;
            Debug.Log($"[Smoke4] diag barb avatar={(barbAnimator.avatar != null ? barbAnimator.avatar.name : "null")} loco={barbAnimator.GetCurrentAnimatorStateInfo(0).IsName("Locomotion")} norm={barbAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime:0.000}");
            stage = 2; stageTime = now;
        }
        else if (stage == 2 && now - stageTime > 0.55)
        {
            float delta = maxBarbDelta;
            float kdelta = maxKnightDelta;
            Debug.Log($"[Smoke4] Barbarian anim bone maxDelta={delta:0.00}° (expect > 0) knightMaxDelta={kdelta:0.00}°");
            // 軟性索敵測試：先把玩家轉歪 25°，目標在前方 2m（應自動轉回面向目標）
            player.transform.rotation = Quaternion.Euler(0f, 25f, 0f);
            Debug.Log($"[Smoke4] setup: player={player.transform.position} yaw=25, enemy={enemy.transform.position} dist={Vector3.Distance(player.transform.position, enemy.transform.position):0.00}");
            t0 = now;
            gameInput.editorAttackPressed = true; // 第一段
            stage = 3;
        }
        else if (stage == 3 && now - t0 > 0.34)
        {
            Debug.Log($"[Smoke4] t+0.34: enemyHP={enemyHealth.CurrentHealth} (expect 30) playerYaw={player.transform.eulerAngles.y:0} (expect ~0 softAim) attacking={combat.IsAttacking} index={combat.ComboIndex} moveLocked={controller.MovementLocked}");
            stage = 4;
        }
        else if (stage == 4 && now - t0 > 0.47)
        {
            Debug.Log($"[Smoke4] t+0.47: enemyHP={enemyHealth.CurrentHealth} (expect 30, 同揮擊不重複) 按下第二次(緩衝)");
            gameInput.editorAttackPressed = true; // 第二段緩衝
            stage = 5;
        }
        else if (stage == 5 && now - t0 > 0.95)
        {
            Debug.Log($"[Smoke4] t+0.95: enemyHP={enemyHealth.CurrentHealth} (expect 18) attacking={combat.IsAttacking} index={combat.ComboIndex} (expect 1)");
            stage = 6;
        }
        else if (stage == 6 && now - t0 > 1.05)
        {
            gameInput.editorAttackPressed = true; // 第三段緩衝
            Debug.Log("[Smoke4] t+1.05: 按下第三次(緩衝)");
            stage = 7;
        }
        else if (stage == 7 && now - t0 > 1.30)
        {
            Debug.Log($"[Smoke4] t+1.30: attacking={combat.IsAttacking} index={combat.ComboIndex} (expect 2) enemyHP={enemyHealth.CurrentHealth} (expect 18)");
            stage = 8;
        }
        else if (stage == 8 && now - t0 > 1.70)
        {
            Debug.Log($"[Smoke4] t+1.70: enemyHP={enemyHealth.CurrentHealth} alive={enemyHealth.IsAlive} knockForce={enemyHealth.LastKnockbackForce} (expect 4) knockDir={enemyHealth.LastKnockbackDirection} (expect ~(0,0,1)) knockDur={enemyHealth.LastKnockbackDuration} (expect 0.2)");
            stage = 9;
        }
        else if (stage == 9 && now - t0 > 2.25)
        {
            Debug.Log($"[Smoke4] t+2.25: combo end attacking={combat.IsAttacking} (expect False) moveLocked={controller.MovementLocked} (expect False) index={combat.ComboIndex} (expect 0) state={playerAnimator.GetCurrentAnimatorStateInfo(0).IsName("Locomotion")}");
            enemyHealth.ResetHealth();
            gameInput.editorAttackPressed = true;
            stage = 10; stageTime = now;
        }
        else if (stage == 10 && now - stageTime > 0.12)
        {
            Debug.Log($"[Smoke4] interrupt setup: attacking={combat.IsAttacking} index={combat.ComboIndex} (expect 0)");
            bool hit = playerHealth.TakeDamage(5f, Vector3.zero, 0f);
            Debug.Log($"[Smoke4] player hit: took={hit} hp={playerHealth.CurrentHealth} (expect 95)");
            stage = 11; stageTime = now;
        }
        else if (stage == 11 && now - stageTime > 0.05)
        {
            Debug.Log($"[Smoke4] after player hit: attacking={combat.IsAttacking} (expect False) index={combat.ComboIndex} (expect 0) moveLocked={controller.MovementLocked} (expect False) stateHit={playerAnimator.GetCurrentAnimatorStateInfo(0).IsName("Hit")}");
            Finish();
        }
        else if (now - stageTime > 20.0)
        {
            Debug.LogWarning("[Smoke4] timeout stage " + stage);
            Finish();
        }
    }

    static Transform FindDeep(Transform t, string name)
    {
        if (t.name == name) return t;
        for (int i = 0; i < t.childCount; i++)
        {
            var r = FindDeep(t.GetChild(i), name);
            if (r != null) return r;
        }
        return null;
    }

    static void Finish()
    {
        SessionState.SetBool(ArmedKey, false);
        EditorApplication.update -= Tick;
        EditorApplication.ExitPlaymode();
        EditorApplication.Exit(0);
    }
}
