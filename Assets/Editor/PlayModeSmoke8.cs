using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 步驟 8 煙霧測試：音效觸發點、AudioSource 池、受擊閃白（玩家/敵人）無殘留與脈動恢復、命中粒子池輪替、UI 點擊與 Defeat 音效
public static class PlayModeSmoke8
{
    const string ArmedKey = "smoke.step8.armed";
    static int stage;
    static double stageTime, tA, tD, tD2, tD3, tQ, tE;
    static GameObject player;
    static GameInput gameInput;
    static PlayerController controller;
    static PlayerCombat combat;
    static Health playerHealth;
    static GameManager gm;
    static HUD hud;
    static AudioManager am;
    static EnemyAI e0;
    static Health e0Health;
    static HitFlash e0Flash, playerFlash;
    static Renderer e0Renderer, playerRenderer;
    static MaterialPropertyBlock mpb;
    static GameObject oldGmObj;

    [InitializeOnLoadMethod]
    static void Init()
    {
        if (SessionState.GetBool(ArmedKey, false))
        {
            stage = 0;
            EditorApplication.update += Tick;
        }
    }

    public static void RunStep8Smoke()
    {
        SessionState.SetBool(ArmedKey, true);
        EditorSceneManager.OpenScene("Assets/Scenes/Arena.unity", OpenSceneMode.Single);
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    static Color ReadEmission(Renderer r)
    {
        if (mpb == null) mpb = new MaterialPropertyBlock();
        r.GetPropertyBlock(mpb);
        return mpb.GetColor("_EmissionColor");
    }

    static void Acquire()
    {
        player = GameObject.Find("Player");
        gameInput = player.GetComponent<GameInput>();
        controller = player.GetComponent<PlayerController>();
        combat = player.GetComponent<PlayerCombat>();
        playerHealth = player.GetComponent<Health>();
        var gmGo = GameObject.Find("GameManager");
        gm = gmGo.GetComponent<GameManager>();
        oldGmObj = gmGo;
        hud = GameObject.Find("HUD").GetComponent<HUD>();
        am = AudioManager.Instance;
        playerFlash = player.GetComponent<HitFlash>();
        playerRenderer = player.transform.Find("Knight").GetComponentInChildren<SkinnedMeshRenderer>();
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        double now = EditorApplication.timeSinceStartup;

        if (stage == 0)
        {
            Acquire();
            Debug.Log($"[Smoke8] refs: audioSources={am.SourceCount} (expect 8) sparkSystems={HitSparkPool.Instance.Systems.Length} (expect 4) playerFlash={playerFlash != null} playerRenderer={playerRenderer != null}");
            gameInput.editorAnyKeyPressed = true;
            stage = 1; stageTime = now;
        }
        else if (stage == 1 && now - stageTime > 1.0)
        {
            var enemies = Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .OrderBy(e => Vector3.Distance(e.transform.position, player.transform.position)).ToArray();
            e0 = enemies[0];
            foreach (var e in enemies) if (e != e0) e.enabled = false;
            e0.transform.position = player.transform.position + player.transform.forward * 1.8f;
            e0.enabled = false; // 測試中凍結 AI，只用 Health/事件
            e0Health = e0.Health;
            e0Flash = e0.GetComponent<HitFlash>();
            e0Renderer = e0.GetComponentInChildren<SkinnedMeshRenderer>();
            Debug.Log($"[Smoke8] enemy ready: e0={e0.name} pos={e0.transform.position} hp={e0Health.CurrentHealth} flash={e0Flash != null} renderer={e0Renderer != null} emission0={ReadEmission(e0Renderer)}");
            stage = 2; stageTime = now;
        }
        else if (stage == 2 && now - stageTime > 0.1)
        {
            gameInput.editorAttackPressed = true;
            tA = now;
            stage = 3;
        }
        else if (stage == 3 && now - tA > 0.06)
        {
            Debug.Log($"[Smoke8] attack start: audio='{am.LastGroupPlayed}' (expect swing) plays={am.TotalPlays} srcIdx={am.LastSourceIndex}");
            stage = 4;
        }
        else if (stage == 4 && now - tA > 0.36)
        {
            var spark = HitSparkPool.Instance;
            Debug.Log($"[Smoke8] attack hit: e0hp={e0Health.CurrentHealth} (expect 30) audio='{am.LastGroupPlayed}' (expect hit) sparkNext={spark.NextIndex} (expect 1) spark0Playing={spark.Systems[0].isPlaying} sourceCount={AudioManager.Instance.SourceCount} (expect 8)");
            playerHealth.TakeDamage(5f, Vector3.zero, 0f);
            tD = now;
            Debug.Log($"[Smoke8] player hit: audio='{am.LastGroupPlayed}' (expect playerHurt) flashing={playerFlash.IsFlashing} (True) playerEmission={ReadEmission(playerRenderer)}");
            stage = 5;
        }
        else if (stage == 5 && now - tD > 0.12)
        {
            Debug.Log($"[Smoke8] player flash end +0.12s: flashing={playerFlash.IsFlashing} (False) playerEmission={ReadEmission(playerRenderer)} (expect black)");
            // 敵人：測試 HitFlash 優先序（脈動底色 → 閃白 → 恢復底色 → 清除）
            e0Flash.SetEmission(new Color(1f, 0.25f, 0.1f));
            Color baseBefore = ReadEmission(e0Renderer);
            e0Flash.FlashWhite(0.08f);
            Color during = ReadEmission(e0Renderer);
            Debug.Log($"[Smoke8] enemy HitFlash: base={baseBefore} (red-orange) duringFlash={during} (white) flashing={e0Flash.IsFlashing}");
            tD2 = now;
            stage = 6;
        }
        else if (stage == 6 && now - tD2 > 0.12)
        {
            Color after = ReadEmission(e0Renderer);
            Debug.Log($"[Smoke8] enemy flash end: flashing={e0Flash.IsFlashing} (False) emission={after} (expect restored base red-orange)");
            e0Flash.Clear();
            Debug.Log($"[Smoke8] after Clear: emission={ReadEmission(e0Renderer)} (expect black)");
            // 真實受擊（EnemyAI.HandleDamaged → 清底色 → 閃白 → 不殘留）
            e0Health.TakeDamage(5f, Vector3.zero, 0f);
            Debug.Log($"[Smoke8] enemy real hit: hp={e0Health.CurrentHealth} (expect 25) flashing={e0Flash.IsFlashing} (True) emission={ReadEmission(e0Renderer)}");
            tD3 = now;
            stage = 7;
        }
        else if (stage == 7 && now - tD3 > 0.12)
        {
            Debug.Log($"[Smoke8] enemy flash end (real): flashing={e0Flash.IsFlashing} (False) emission={ReadEmission(e0Renderer)} (expect black) → 等玩家 hitStun 結束後測技能");
            stage = 8;
        }
        else if (stage == 8 && now - tD > 0.8)
        {
            e0Health.ResetHealth();
            e0Flash.Clear();
            gameInput.editorSkillPressed = true;
            tQ = now;
            stage = 9;
        }
        else if (stage == 9 && now - tQ > 0.05)
        {
            Debug.Log($"[Smoke8] skill start: skilling={combat.IsSkilling} audio='{am.LastGroupPlayed}' (expect skill)");
            stage = 10;
        }
        else if (stage == 10 && now - tQ > 0.36)
        {
            var spark = HitSparkPool.Instance;
            Debug.Log($"[Smoke8] skill hit: e0hp={e0Health.CurrentHealth} (expect 15) audio='{am.LastGroupPlayed}' (expect hit) sparkNext={spark.NextIndex} (expect 2) spark1Playing={spark.Systems[1].isPlaying} (expect True)");
            stage = 11;
        }
        else if (stage == 11 && now - tQ > 1.0)
        {
            e0Health.TakeDamage(1000f, Vector3.zero, 0f);
            Debug.Log($"[Smoke8] enemy death: audio='{am.LastGroupPlayed}' (expect enemyDeath) flashing={e0Flash.IsFlashing} kills={gm.Kills} (expect 1) emission={ReadEmission(e0Renderer)}");
            tE = now;
            stage = 12;
        }
        else if (stage == 12 && now - tE > 0.12)
        {
            Debug.Log($"[Smoke8] dead flash end: flashing={e0Flash.IsFlashing} (False) emission={ReadEmission(e0Renderer)} (expect black) state={e0.State}");
            for (int i = gm.Kills; i < 8; i++) gm.AddKill();
            Debug.Log($"[Smoke8] victory: phase={gm.Phase} audio='{am.LastGroupPlayed}' (expect victory) kills={gm.Kills}");
            hud.RestartButton.onClick.Invoke();
            Debug.Log($"[Smoke8] restart button click: audio='{am.LastGroupPlayed}' (expect uiClick)");
            stage = 13; stageTime = now;
        }
        else if (stage == 13 && now - stageTime > 0.9)
        {
            Acquire();
            Debug.Log($"[Smoke8] after button restart: newScene={oldGmObj != null && gm.gameObject == oldGmObj} phase={gm.Phase} (Intro) audioSources={am.SourceCount} (8)");
            gameInput.editorAnyKeyPressed = true;
            stage = 14; stageTime = now;
        }
        else if (stage == 14 && now - stageTime > 0.8)
        {
            Debug.Log($"[Smoke8] 2nd session: phase={gm.Phase} (Playing) audio='{am.LastGroupPlayed}' plays={am.TotalPlays}");
            playerHealth.TakeDamage(1000f, Vector3.zero, 0f);
            Debug.Log($"[Smoke8] defeat: phase={gm.Phase} (Defeat) audio='{am.LastGroupPlayed}' (expect defeat)");
            Finish();
        }
        else if (tA > 0 && now - tA > 30.0)
        {
            Debug.LogWarning("[Smoke8] timeout at stage " + stage);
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
