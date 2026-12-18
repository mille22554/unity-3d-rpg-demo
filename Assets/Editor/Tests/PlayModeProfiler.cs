using System.IO;
using System.Linq;
using System.Text;
using Unity.Profiling;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 步驟 8：批次 Play Mode Profiler（5s 待機 baseline + 25s 自駕戰鬥）
// 量測：平均幀時間、GC Alloc/frame、DrawCall / SetPass / Batches（並探測 Camera.Render() 是否可取得 draw call）
public static class PlayModeProfiler
{
    const string ArmedKey = "profiler.armed";
    static int stage;
    static double startTime, phaseStart, nextAttack, nextSkill, nextDodge;
    static GameObject player;
    static GameInput gi;
    static PlayerCombat combat;
    static Health playerHealth;
    static GameManager gm;
    static EnemyAI[] allEnemies;
    static Camera mainCam;

    static ProfilerRecorder gcRec, drawRec, setpassRec, batchRec, mainThreadRec;

    static double sumDt, sumGc, sumDraw, sumSetpass, sumBatch;
    static int sampledFrames;
    static int lastFrame;
    static int maxAliveSeen;
    static double probeSumDraw;
    static int probeSamples;

    [InitializeOnLoadMethod]
    static void Init()
    {
        if (SessionState.GetBool(ArmedKey, false))
        {
            stage = 0;
            EditorApplication.update += Tick;
        }
    }

    public static void Run()
    {
        SessionState.SetBool(ArmedKey, true);
        EditorSceneManager.OpenScene("Assets/Scenes/Arena.unity", OpenSceneMode.Single);
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    static ProfilerRecorder StartRec(string name)
    {
        foreach (var cat in new[] { ProfilerCategory.Internal, ProfilerCategory.Memory, ProfilerCategory.Render, ProfilerCategory.Scripts })
        {
            var r = ProfilerRecorder.StartNew(cat, name, 1);
            if (r.Valid) { Debug.Log($"[Profiler] recorder OK '{name}' category={cat.Name}"); return r; }
            r.Dispose();
        }
        Debug.LogWarning($"[Profiler] recorder INVALID '{name}'");
        return default;
    }

    static void ResetAcc()
    {
        sumDt = 0; sumGc = 0; sumDraw = 0; sumSetpass = 0; sumBatch = 0; sampledFrames = 0;
        lastFrame = Time.frameCount;
    }

    static void Sample()
    {
        int frames = Time.frameCount - lastFrame;
        lastFrame = Time.frameCount;
        if (frames <= 0) return;
        sumDt += Time.deltaTime * frames;
        sampledFrames += frames;
        if (gcRec.Valid) sumGc += gcRec.LastValue * frames;
        if (drawRec.Valid) sumDraw += drawRec.LastValue * frames;
        if (setpassRec.Valid) sumSetpass += setpassRec.LastValue * frames;
        if (batchRec.Valid) sumBatch += batchRec.LastValue * frames;
    }

    static string Summary(string label, double elapsed)
    {
        double avgMs = sampledFrames > 0 ? sumDt / sampledFrames * 1000.0 : 0;
        double avgFps = sampledFrames > 0 && sumDt > 0 ? sampledFrames / sumDt : 0;
        double gc = sampledFrames > 0 ? sumGc / sampledFrames : 0;
        double draw = sampledFrames > 0 ? sumDraw / sampledFrames : 0;
        double setpass = sampledFrames > 0 ? sumSetpass / sampledFrames : 0;
        double batch = sampledFrames > 0 ? sumBatch / sampledFrames : 0;
        return $"{label}: elapsed={elapsed:0.0}s frames={sampledFrames} avgFps={avgFps:0.0} avgFrameTime={avgMs:0.00}ms GC/frame={gc:0}bytes DrawCalls={draw:0.0} SetPass={setpass:0.0} Batches={batch:0.0}";
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        double now = EditorApplication.timeSinceStartup;

        if (stage == 0)
        {
            stage = 1; startTime = now;
            player = GameObject.Find("Player");
            gi = player.GetComponent<GameInput>();
            gi.editorAnyKeyPressed = true; // 跳過開場
        }
        else if (stage == 1 && now - startTime > 1.5)
        {
            combat = player.GetComponent<PlayerCombat>();
            playerHealth = player.GetComponent<Health>();
            gm = Object.FindFirstObjectByType<GameManager>();
            mainCam = GameObject.Find("Main Camera").GetComponent<Camera>();
            allEnemies = Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            // 待機 baseline：先停用敵人 AI，讓場景近乎靜止
            foreach (var e in allEnemies) if (e != null && e.gameObject.activeInHierarchy) e.enabled = false;
            gcRec = StartRec("GC Allocated In Frame");
            drawRec = StartRec("Draw Calls Count");
            setpassRec = StartRec("SetPass Calls Count");
            batchRec = StartRec("Batches Count");
            mainThreadRec = StartRec("Main Thread");
            stage = 2; phaseStart = now;
        }
        else if (stage == 2 && now - phaseStart > 0.5)
        {
            ResetAcc();
            probeSumDraw = 0; probeSamples = 0;
            phaseStart = now;
            stage = 3;
        }
        else if (stage == 3)
        {
            // baseline 待機（前 2s 不動作，後 3s 每 tick 手動 Camera.Render() 探測 draw call 統計）
            double t = now - phaseStart;
            if (t > 2.0)
            {
                mainCam.Render(); // 手動渲染一幀供 render 統計（batchmode 無 Game View）
                probeSumDraw += drawRec.LastValue;
                probeSamples++;
            }
            Sample();
            if (t > 5.0)
            {
                string s = Summary("BASELINE(idle, no enemy AI)", t);
                string probe = probeSamples > 0
                    ? $"Camera.Render probe: samples={probeSamples} avgDrawCallsPerManualRender={probeSumDraw / probeSamples:0.0}"
                    : "no probe";
                Debug.Log("[Profiler] " + s + "\n[Profiler] " + probe);
                File.AppendAllText(Path.Combine(Path.GetTempPath(), "opencode", "profiler_report.txt"), s + "\n" + probe + "\n");

                // 進入 25s 自駕戰鬥：重新啟用敵人
                foreach (var e in allEnemies) if (e != null && e.gameObject.activeInHierarchy) e.enabled = true;
                ResetAcc();
                maxAliveSeen = 0;
                phaseStart = now;
                nextAttack = now + 0.3; nextSkill = now + 1.0; nextDodge = now + 2.0;
                stage = 4;
            }
        }
        else if (stage == 4)
        {
            // 自駕戰鬥（無每幀配置：不快取 array、不用 LINQ、不產生字串）
            if (now > nextAttack) { gi.editorAttackPressed = true; nextAttack = now + 1.1; }
            if (now > nextSkill && combat.IsSkillReady) { gi.editorSkillPressed = true; nextSkill = now + 6.2; }
            if (now > nextDodge) { gi.editorDodgePressed = true; nextDodge = now + 2.3; }
            if (playerHealth.IsAlive && playerHealth.CurrentHealth < 40f) playerHealth.Heal(100f);
            int alive = 0;
            for (int i = 0; i < allEnemies.Length; i++)
            {
                var e = allEnemies[i];
                if (e == null || !e.gameObject.activeInHierarchy || !e.IsAlive) continue;
                alive++;
                if (e.Health.CurrentHealth < 20f) e.Health.ResetHealth(); // 測試自駕：維持戰鬥不提前勝利
            }
            if (alive > maxAliveSeen) maxAliveSeen = alive;

            Sample();
            if (now - phaseStart > 25.0)
            {
                string s = Summary("COMBAT(25s autopilot)", now - phaseStart);
                s += $" maxAlive={maxAliveSeen} kills={gm.Kills} mainThreadLast={(mainThreadRec.Valid ? mainThreadRec.LastValue / 1e6 : -1):0.00}ms";
                var rs = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                int mesh = 0, skinned = 0, particle = 0;
                foreach (var r in rs)
                {
                    if (r is SkinnedMeshRenderer) skinned++;
                    else if (r is ParticleSystemRenderer) particle++;
                    else if (r is MeshRenderer) mesh++;
                }
                s += $"\nrendererCounts(active): mesh={mesh} skinned={skinned} particle={particle} (arena static-batched; batchmode 無 Game View 渲染 → DrawCalls stat 為 0，需在互動 Editor Profiler 視窗確認實際 draw call)";
                Debug.Log("[Profiler] RESULT\n" + s);
                File.AppendAllText(Path.Combine(Path.GetTempPath(), "opencode", "profiler_report.txt"), s + "\n");
                Finish();
            }
        }
        else if (startTime > 0 && now - startTime > 50.0)
        {
            Debug.LogWarning("[Profiler] timeout stage " + stage);
            Finish();
        }
    }

    static void Finish()
    {
        foreach (var r in new[] { gcRec, drawRec, setpassRec, batchRec, mainThreadRec })
            if (r.Valid) r.Dispose();
        SessionState.SetBool(ArmedKey, false);
        EditorApplication.update -= Tick;
        EditorApplication.ExitPlaymode();
        EditorApplication.Exit(0);
    }
}
