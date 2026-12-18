using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 步驟 6 煙霧測試 B：連續擊殺至 8 隻 → Victory（鎖輸入、不再生成）
public static class PlayModeSmoke6Victory
{
    const string ArmedKey = "smoke.step6b.armed";
    static int stage;
    static double startTime;
    static PlayerController controller;
    static GameManager gameManager;
    static EnemySpawner spawner;
    static int maxAliveSeen;
    static int wave;
    static int lastLoggedKills = -1;

    [InitializeOnLoadMethod]
    static void Init()
    {
        if (SessionState.GetBool(ArmedKey, false))
        {
            stage = 0;
            EditorApplication.update += Tick;
        }
    }

    public static void RunStep6Victory()
    {
        SessionState.SetBool(ArmedKey, true);
        EditorSceneManager.OpenScene("Assets/Scenes/Arena.unity", OpenSceneMode.Single);
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    static EnemyAI[] Actives()
    {
        return Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        double now = EditorApplication.timeSinceStartup;

        if (stage == 0)
        {
            stage = 1; startTime = now;
            var player = GameObject.Find("Player");
            controller = player.GetComponent<PlayerController>();
            gameManager = Object.FindFirstObjectByType<GameManager>();
            spawner = Object.FindFirstObjectByType<EnemySpawner>();
            player.GetComponent<GameInput>().editorAnyKeyPressed = true; // 跳過開場鏡頭
        }
        else if (stage == 1 && now - startTime > 1.0)
        {
            stage = 2;
        }
        else if (stage == 2)
        {
            var alive = Actives().Where(e => e.IsAlive).ToArray();
            maxAliveSeen = Mathf.Max(maxAliveSeen, alive.Length);
            if (alive.Length > 0)
            {
                if (lastLoggedKills != gameManager.Kills)
                {
                    lastLoggedKills = gameManager.Kills;
                    wave++;
                    Debug.Log($"[Smoke6V] wave {wave}: alive={alive.Length} kills={gameManager.Kills} (next kills invulnerable until spawn 0.5s done) totalSpawned={spawner.TotalSpawned}");
                }
                int before = gameManager.Kills;
                foreach (var e in alive) e.Health.TakeDamage(1000f, Vector3.zero, 0f);
                if (gameManager.Kills != before)
                    Debug.Log($"[Smoke6V] killed {alive.Length}: kills {before}->{gameManager.Kills} aliveNow={Actives().Count(e => e.IsAlive)} totalSpawned={spawner.TotalSpawned} phase={gameManager.Phase}");
            }
            if (gameManager.Kills >= 8)
            {
                Debug.Log($"[Smoke6V] kills={gameManager.Kills} phase={gameManager.Phase} (expect Victory) inputLocked={controller.InputLocked} (expect True) totalSpawned={spawner.TotalSpawned} (expect 8) maxAliveSeen={maxAliveSeen} (expect <=3) elapsed={now - startTime:0.0}s");
                stage = 3; startTime = now;
            }
            else if (now - startTime > 20.0)
            {
                Debug.LogWarning("[Smoke6V] timeout kills=" + gameManager.Kills);
                Finish();
            }
        }
        else if (stage == 3 && now - startTime > 1.2)
        {
            var alive = Actives().Where(e => e.IsAlive).ToArray();
            Debug.Log($"[Smoke6V] 1.2s after victory: phase={gameManager.Phase} totalSpawned={spawner.TotalSpawned} (expect 8, no spawn after victory) aliveEnemies={alive.Length} kills={gameManager.Kills}");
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
