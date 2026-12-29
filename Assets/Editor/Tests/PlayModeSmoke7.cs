using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 步驟 7/10 煙霧測試：開場鏡頭與跳過、HUD 數值、暫停（Esc/P、Resume、Restart、限制）、Defeat/Victory 畫面、R 與按鈕重開重置
public static class PlayModeSmoke7
{
    const string ArmedKey = "smoke.step7.armed";
    static int stage;
    static double stageTime, skipT, tQ, skipT2, tGuard;
    static GameObject player;
    static GameInput gameInput;
    static PlayerController controller;
    static PlayerCombat combat;
    static Health health;
    static GameManager gm;
    static HUD hud;
    static IntroCamera intro;
    static Camera mainCam;
    static Unity.Cinemachine.CinemachineBrain brain;
    static GameObject gmObj;
    static int failures;

    static void Check(bool condition, string message)
    {
        if (condition) Debug.Log("[Smoke7][ASSERT] PASS " + message);
        else { failures++; Debug.LogError("[Smoke7][ASSERT] FAIL " + message); }
    }

    static FieldInfo wasCursorLockedField;

    // 模擬 Pointer Lock 在上幀仍鎖定、本幀被瀏覽器解除（batchmode 量不到真實 pointer lock）
    static void SimulatePointerLockLost()
    {
        if (wasCursorLockedField == null)
            wasCursorLockedField = typeof(GameManager).GetField("_wasCursorLocked", BindingFlags.NonPublic | BindingFlags.Instance);
        Cursor.lockState = CursorLockMode.None;
        if (wasCursorLockedField != null) wasCursorLockedField.SetValue(gm, true);
    }

    // 強制「游標目前未鎖定、上幀也未鎖定」：用來測 Playing 中點擊畫面重新鎖定
    static void ForceUnlockedNoEdge()
    {
        if (wasCursorLockedField == null)
            wasCursorLockedField = typeof(GameManager).GetField("_wasCursorLocked", BindingFlags.NonPublic | BindingFlags.Instance);
        Cursor.lockState = CursorLockMode.None;
        if (wasCursorLockedField != null) wasCursorLockedField.SetValue(gm, false);
    }

    [InitializeOnLoadMethod]
    static void Init()
    {
        if (SessionState.GetBool(ArmedKey, false))
        {
            stage = 0;
            EditorApplication.update += Tick;
        }
    }

    public static void RunStep7Smoke()
    {
        SessionState.SetBool(ArmedKey, true);
        EditorSceneManager.OpenScene("Assets/Scenes/Arena.unity", OpenSceneMode.Single);
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    static void Acquire()
    {
        player = GameObject.Find("Player");
        gameInput = player.GetComponent<GameInput>();
        controller = player.GetComponent<PlayerController>();
        combat = player.GetComponent<PlayerCombat>();
        health = player.GetComponent<Health>();
        gmObj = GameObject.Find("GameManager");
        gm = gmObj.GetComponent<GameManager>();
        hud = GameObject.Find("HUD").GetComponent<HUD>();
        intro = GameObject.Find("IntroCamera").GetComponent<IntroCamera>();
        mainCam = GameObject.Find("Main Camera").GetComponent<Camera>();
        brain = mainCam.GetComponent<Unity.Cinemachine.CinemachineBrain>();
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        double now = EditorApplication.timeSinceStartup;

        if (stage == 0)
        {
            Acquire();
            Debug.Log($"[Smoke7] initial: phase={gm.Phase} (expect Intro) inputLocked={controller.InputLocked} (True) centerMsg={hud.CenterMessageActive} (True) introState={intro.State} mainCamEnabled={mainCam.enabled} (False) introCamEnabled={GameObject.Find("IntroCamera").GetComponent<Camera>().enabled} (True) cursorLocked={gm.CursorLocked} (False)");
            // 開場期間按暫停應無效（與跳過鍵分開不同幀，避免同時消耗）
            gameInput.editorPausePressed = true;
            stage = 19; stageTime = now;
        }
        else if (stage == 19 && now - stageTime > 0.12)
        {
            Debug.Log($"[Smoke7] Pause during Intro ignored: phase={gm.Phase} (Intro) paused={gm.IsPaused} (expect False) pausePanel={hud.PausePanelActive} (False)");
            gameInput.editorAnyKeyPressed = true; // 任意鍵跳過開場
            skipT = now;
            stage = 1;
        }
        else if (stage == 1 && now - skipT > 0.15)
        {
            Debug.Log($"[Smoke7] skipped +0.15s: phase={gm.Phase} (Playing) inputLocked={controller.InputLocked} (False) cursorLocked={gm.CursorLocked} (True) introState={intro.State} (Blending) mainCamEnabled={mainCam.enabled} brainEnabled={brain.enabled} paused={gm.IsPaused} (False)");
            stage = 2;
        }
        else if (stage == 2 && now - skipT > 1.15)
        {
            Vector3 toCam = mainCam.transform.position - (player.transform.position + Vector3.up * 1.4f);
            var actives = Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            Debug.Log($"[Smoke7] after intro: introState={intro.State} (Done) introCamEnabled={GameObject.Find("IntroCamera").GetComponent<Camera>().enabled} (False) mainCamEnabled={mainCam.enabled} camDist={toCam.magnitude:0.00} (expect 10.0) centerMsg={hud.CenterMessageActive} (False) activeEnemies={actives.Length} (expect 3)");
            foreach (var e in actives) e.enabled = false; // 停用敵人避免干擾 HUD 測試
            stage = 3; stageTime = now;
        }
        else if (stage == 3 && now - stageTime > 0.1)
        {
            Debug.Log($"[Smoke7] HUD initial: hpFill={hud.HealthFillAmount:0.00} (1.00) hpText='{hud.HealthTextValue}' kills='{hud.KillsTextValue}' (Kills 0/8) skillFill={hud.SkillFillAmount:0.00} (0.00) skillText='{hud.SkillSecondsValue}'");
            gameInput.editorSkillPressed = true;
            tQ = now;
            stage = 4;
        }
        else if (stage == 4 && now - tQ > 0.3)
        {
            Debug.Log($"[Smoke7] skill t+0.3: skilling={combat.IsSkilling} hpFill={hud.HealthFillAmount:0.00} hpText='{hud.HealthTextValue}' skillFill={hud.SkillFillAmount:0.00} (expect ~0.95) skillText='{hud.SkillSecondsValue}' (expect ~5.x)");
            gm.AddKill();
            stage = 5; stageTime = now;
        }
        else if (stage == 5 && now - stageTime > 0.1)
        {
            Debug.Log($"[Smoke7] after AddKill: kills='{hud.KillsTextValue}' (expect Kills 1/8) gm.Kills={gm.Kills}");
            stage = 6;
        }
        else if (stage == 6 && now - tQ > 1.15)
        {
            Debug.Log($"[Smoke7] skill ended: skilling={combat.IsSkilling} (False) skillFill={hud.SkillFillAmount:0.00} (expect ~0.82) skillText='{hud.SkillSecondsValue}'");
            health.TakeDamage(10f, Vector3.zero, 0f);
            stage = 7; stageTime = now;
        }
        else if (stage == 7 && now - stageTime > 0.1)
        {
            Debug.Log($"[Smoke7] HUD after dmg10: hpFill={hud.HealthFillAmount:0.00} (0.90) hpText='{hud.HealthTextValue}' (90 / 100)");
            gameInput.editorPausePressed = true; // Esc/P 暫停
            stage = 8; stageTime = now;
        }
        else if (stage == 8 && now - stageTime > 0.1)
        {
            Debug.Log($"[Smoke7] Pause: paused={gm.IsPaused} (True) timeScale={Time.timeScale} (0) cursorLocked={gm.CursorLocked} (False) pausePanel={hud.PausePanelActive} (True) playerInputLocked={controller.InputLocked} (True)");
            hud.ResumeButton.onClick.Invoke(); // Resume 按鈕
            stage = 9; stageTime = now;
        }
        else if (stage == 9 && now - stageTime > 0.1)
        {
            Debug.Log($"[Smoke7] Resume button: paused={gm.IsPaused} (False) timeScale={Time.timeScale} (1) cursorLocked={gm.CursorLocked} (True) pausePanel={hud.PausePanelActive} (False) playerInputLocked={controller.InputLocked} (False)");
            Check(!gm.IsPaused && gm.CursorLocked && Time.timeScale == 1f, "Resume 按鈕恢復遊戲並鎖定游標");
            // 點擊畫面重新鎖定：同一幀的模擬左鍵不可觸發普攻
            ForceUnlockedNoEdge();
            gameInput.editorCursorLockClickPressed = true;
            gameInput.editorAttackPressed = true;
            stage = 91; stageTime = now;
        }
        else if (stage == 91 && now - stageTime > 0.12)
        {
            Debug.Log($"[Smoke7] lock click: cursorLocked={gm.CursorLocked} (True) attacking={combat.IsAttacking} (False)");
            Check(gm.CursorLocked, "點擊畫面重新鎖定游標");
            Check(!combat.IsAttacking, "點擊鎖定游標那一幀不觸發普攻");
            SimulatePointerLockLost(); // 模擬 Esc 解除 Pointer Lock（falling edge）
            tGuard = now;
            stage = 92; stageTime = now;
        }
        else if (stage == 92 && now - stageTime > 0.04)
        {
            Debug.Log($"[Smoke7] pointer lock lost: paused={gm.IsPaused} (True) timeScale={Time.timeScale} (0) cursorLocked={gm.CursorLocked} (False)");
            Check(gm.IsPaused && Time.timeScale == 0f && !gm.CursorLocked, "上幀 Locked→本幀未鎖定 自動暫停");
            gameInput.editorPausePressed = true; // 保護窗內按 Esc：應被忽略
            stage = 93; stageTime = now;
        }
        else if (stage == 93 && now - stageTime > 0.04)
        {
            Debug.Log($"[Smoke7] Esc within 0.25s guard: paused={gm.IsPaused} (expect True, ignored) elapsed={now - tGuard:0.00}s");
            Check(gm.IsPaused, "自動暫停後 0.25s 內忽略 Esc toggle");
            hud.ResumeButton.onClick.Invoke(); // 保護窗內 Resume 按鈕仍有效
            stage = 94; stageTime = now;
        }
        else if (stage == 94 && now - stageTime > 0.04)
        {
            Debug.Log($"[Smoke7] Resume button within guard: paused={gm.IsPaused} (expect False)");
            Check(!gm.IsPaused, "保護窗內 Resume 按鈕不受影響");
            SimulatePointerLockLost();
            tGuard = now;
            stage = 95; stageTime = now;
        }
        else if (stage == 95 && now - stageTime > 0.04)
        {
            Check(gm.IsPaused, "第二次 falling edge 自動暫停");
            gameInput.editorPKeyPressed = true; // 保護窗內按 P：必須有效
            stage = 96; stageTime = now;
        }
        else if (stage == 96 && now - stageTime > 0.04)
        {
            Debug.Log($"[Smoke7] P key within 0.25s guard: paused={gm.IsPaused} (expect False, P not blocked) elapsed={now - tGuard:0.00}s");
            Check(!gm.IsPaused, "保護窗內 P 鍵不受影響");
            SimulatePointerLockLost();
            tGuard = now;
            stage = 97; stageTime = now;
        }
        else if (stage == 97 && now - stageTime > 0.32)
        {
            Check(gm.IsPaused, "第三次 falling edge 自動暫停");
            gameInput.editorPausePressed = true; // 超過 0.25s 後 Esc 可恢復
            stage = 98; stageTime = now;
        }
        else if (stage == 98 && now - stageTime > 0.04)
        {
            Debug.Log($"[Smoke7] Esc after 0.25s guard: paused={gm.IsPaused} (expect False) elapsed={now - tGuard:0.00}s");
            Check(!gm.IsPaused, "超過 0.25s 後 Esc toggle 恢復正常");
            gameInput.editorPausePressed = true; // 再暫停，用 P/Esc 鍵路徑恢復
            stage = 10; stageTime = now;
        }
        else if (stage == 10 && now - stageTime > 0.08)
        {
            Debug.Log($"[Smoke7] Pause again: paused={gm.IsPaused} (True) timeScale={Time.timeScale} (0) pausePanel={hud.PausePanelActive} (True)");
            gameInput.editorPausePressed = true; // 暫停中按 Esc/P 繼續
            stage = 11; stageTime = now;
        }
        else if (stage == 11 && now - stageTime > 0.08)
        {
            Debug.Log($"[Smoke7] Resume via P/Esc: paused={gm.IsPaused} (False) timeScale={Time.timeScale} (1) cursorLocked={gm.CursorLocked} (True) pausePanel={hud.PausePanelActive} (False)");
            health.TakeDamage(1000f, Vector3.zero, 0f); // 觸發 Defeat
            stage = 12; stageTime = now;
        }
        else if (stage == 12 && now - stageTime > 0.15)
        {
            Debug.Log($"[Smoke7] Defeat: phase={gm.Phase} inputLocked={controller.InputLocked} (True) cursorLocked={gm.CursorLocked} (False) endPanel={hud.EndPanelActive} (True) title='{hud.EndTitleValue}' (DEFEAT)");
            gameInput.editorPausePressed = true; // Defeat 時按暫停應無效
            stage = 13; stageTime = now;
        }
        else if (stage == 13 && now - stageTime > 0.08)
        {
            Debug.Log($"[Smoke7] Pause during Defeat ignored: paused={gm.IsPaused} (False) pausePanel={hud.PausePanelActive} (False)");
            gameInput.editorRestartPressed = true; // R 重開
            stage = 14; stageTime = now;
        }
        else if (stage == 14 && now - stageTime > 0.9)
        {
            var oldGm = gm;
            Acquire();
            int activeEnemies = Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Length;
            int pooled = Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            Debug.Log($"[Smoke7] after R restart: newScene={gm != oldGm} phase={gm.Phase} (Intro) inputLocked={controller.InputLocked} (True) kills={gm.Kills} (0) hp={health.CurrentHealth} (100) hpFill={hud.HealthFillAmount:0.00} hpText='{hud.HealthTextValue}' killsText='{hud.KillsTextValue}' skillFill={hud.SkillFillAmount:0.00} centerMsg={hud.CenterMessageActive} (True) activeEnemies={activeEnemies} (0) pooled={pooled} (3)");
            gameInput.editorAnyKeyPressed = true; // 再次跳過開場
            skipT2 = now;
            stage = 15;
        }
        else if (stage == 15 && now - skipT2 > 0.9)
        {
            int alive = Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Count(e => e.IsAlive);
            Debug.Log($"[Smoke7] 2nd session: phase={gm.Phase} (Playing) aliveEnemies={alive} (expect 3) kills={gm.Kills} (0)");
            for (int i = 0; i < 8; i++) gm.AddKill();
            stage = 16; stageTime = now;
        }
        else if (stage == 16 && now - stageTime > 0.15)
        {
            Debug.Log($"[Smoke7] Victory: phase={gm.Phase} inputLocked={controller.InputLocked} (True) cursorLocked={gm.CursorLocked} (False) endPanel={hud.EndPanelActive} (True) title='{hud.EndTitleValue}' (VICTORY) killsText='{hud.KillsTextValue}' (Kills 8/8)");
            gameInput.editorPausePressed = true; // Victory 時按暫停應無效
            stage = 17; stageTime = now;
        }
        else if (stage == 17 && now - stageTime > 0.08)
        {
            Debug.Log($"[Smoke7] Pause during Victory ignored: paused={gm.IsPaused} (False) pausePanel={hud.PausePanelActive} (False)");
            var oldGm = gm;
            hud.RestartButton.onClick.Invoke(); // 按鈕重開
            stage = 18; stageTime = now;
        }
        else if (stage == 18 && now - stageTime > 0.9)
        {
            var oldGm = gm;
            Acquire();
            Debug.Log($"[Smoke7] after Button restart: newScene={gm != oldGm} phase={gm.Phase} (Intro) kills={gm.Kills} (0) hp={health.CurrentHealth} (100) endPanel={hud.EndPanelActive} (False) centerMsg={hud.CenterMessageActive} (True)");
            Finish();
        }
        else if (skipT > 0 && now - skipT > 30.0)
        {
            Debug.LogWarning("[Smoke7] timeout at stage " + stage);
            Finish();
        }
    }

    static void Finish()
    {
        SessionState.SetBool(ArmedKey, false);
        EditorApplication.update -= Tick;
        EditorApplication.ExitPlaymode();
        EditorApplication.Exit(failures > 0 ? 1 : 0);
    }
}
