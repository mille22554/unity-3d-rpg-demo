using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 步驟 6 煙霧測試 A：開場 3 隻追擊、前搖後扣 10、閃避躲避、打斷 Windup、死亡 1 秒補位、Defeat 敵人停手
public static class PlayModeSmoke6
{
    const string ArmedKey = "smoke.step6a.armed";
    static int stage;
    static double startAll;
    static double stageTime;
    static GameObject player;
    static GameInput gameInput;
    static PlayerController controller;
    static Health playerHealth;
    static GameManager gameManager;
    static EnemySpawner spawner;
    static EnemyAI e0, e1, e2;
    static Vector3[] startPos;
    static float[] startDist;
    static double tWait, tW2, tHit;
    static bool sawWindup;
    static bool dodged;
    static bool windupDuringCooldown;
    static double nextDiag;

    [InitializeOnLoadMethod]
    static void Init()
    {
        if (SessionState.GetBool(ArmedKey, false))
        {
            stage = 0;
            EditorApplication.update += Tick;
        }
    }

    public static void RunStep6Combat()
    {
        SessionState.SetBool(ArmedKey, true);
        EditorSceneManager.OpenScene("Assets/Scenes/Arena.unity", OpenSceneMode.Single);
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    static EnemyAI[] ActiveEnemies()
    {
        return Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        double now = EditorApplication.timeSinceStartup;

        if (startAll > 0 && now - startAll > 40.0 && stage != 0)
        {
            Debug.LogWarning("[Smoke6] global timeout at stage " + stage);
            Finish();
            return;
        }

        if (stage == 0)
        {
            stage = 1; stageTime = now; startAll = now;
            player = GameObject.Find("Player");
            gameInput = player.GetComponent<GameInput>();
            controller = player.GetComponent<PlayerController>();
            playerHealth = player.GetComponent<Health>();
            gameManager = Object.FindFirstObjectByType<GameManager>();
            spawner = Object.FindFirstObjectByType<EnemySpawner>();
            if (gameInput != null) gameInput.editorAnyKeyPressed = true; // 跳過開場鏡頭
            Debug.Log($"[Smoke6] refs: gm={gameManager != null} spawner={spawner != null} player={player.transform.position}");
        }
        else if (stage == 1 && now - stageTime > 1.0)
        {
            var enemies = ActiveEnemies();
            var all = Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            enemies = enemies.OrderBy(e => Vector3.Distance(e.transform.position, player.transform.position)).ToArray();
            Debug.Log($"[Smoke6] start: activeEnemies={enemies.Length} (expect 3) pooledTotal={all.Length} states=[{string.Join(",", enemies.Select(e => e.State.ToString()))}] spawned={spawner.TotalSpawned}");
            e0 = enemies[0]; e1 = enemies[1]; e2 = enemies[2];
            startPos = enemies.Select(e => e.transform.position).ToArray();
            startDist = enemies.Select(e => Vector3.Distance(e.transform.position, player.transform.position)).ToArray();
            Debug.Log($"[Smoke6] e0={e0.name} pos={e0.transform.position} d={startDist[0]:0.0}; others d={startDist[1]:0.0},{startDist[2]:0.0}");
            stage = 2; stageTime = now;
        }
        else if (stage == 2 && now - stageTime > 0.5)
        {
            var enemies = new[] { e0, e1, e2 };
            for (int i = 0; i < 3; i++)
            {
                float dNew = Vector3.Distance(enemies[i].transform.position, player.transform.position);
                Debug.Log($"[Smoke6] chase[{i}] {enemies[i].name}: moved={Vector3.Distance(enemies[i].transform.position, startPos[i]):0.00}m dist {startDist[i]:0.0}->{dNew:0.0} state={enemies[i].State}");
            }
            // 其他兩隻停用 AI 讓測試可控
            e1.enabled = false; e2.enabled = false;
            tWait = now;
            stage = 3;
        }
        else if (stage == 3)
        {
            if (e0.State == EnemyState.Windup && !sawWindup)
            {
                sawWindup = true;
                Debug.Log("[Smoke6] e0 entered Windup");
            }
            if (playerHealth.CurrentHealth < 100f)
            {
                Debug.Log($"[Smoke6] player hit: dmg={100f - playerHealth.CurrentHealth} (expect 10) hp={playerHealth.CurrentHealth} e0state={e0.State} sawWindup={sawWindup} elapsed={now - tWait:0.00}s");
                stage = 4; stageTime = now;
            }
            else if (now - tWait > 15.0)
            {
                Debug.LogWarning("[Smoke6] e0 attack timeout");
                Finish();
            }
        }
        else if (stage == 4)
        {
            if (e0.State == EnemyState.Windup && tW2 == 0)
            {
                tW2 = now;
                Debug.Log($"[Smoke6] e0 2nd Windup (hp={playerHealth.CurrentHealth})");
            }
            if (tW2 > 0 && !dodged && now - tW2 > 0.42)
            {
                dodged = true;
                gameInput.editorDodgePressed = true;
                Debug.Log($"[Smoke6] dodge pressed at windup+{now - tW2:0.00}s");
            }
            if (tW2 > 0 && now - tW2 > 0.85)
            {
                Debug.Log($"[Smoke6] after 2nd attack: hp={playerHealth.CurrentHealth} (expect unchanged {100f - 10f}) e0state={e0.State} dodged={controller.IsDodging}");
                tHit = 0; tW2 = 0;
                stage = 5;
            }
        }
        else if (stage == 5)
        {
            // 打斷 Windup 測試：等 e0 進入 Windup，0.15s 後造成傷害
            if (e0.State == EnemyState.Windup && tHit == 0)
            {
                tHit = now;
            }
            if (tHit > 0 && now - tHit > 0.15)
            {
                e0.Health.TakeDamage(10f, Vector3.zero, 0f);
                Debug.Log($"[Smoke6] interrupt at windup+0.15: e0 state={e0.State} (expect HitStun) hp={e0.Health.CurrentHealth} (expect 30)");
                tHit = now;
                stage = 6;
            }
        }
        else if (stage == 6 && now - tHit > 0.35)
        {
            Debug.Log($"[Smoke6] +0.35 after interrupt: e0 state={e0.State} (expect Chase)");
            windupDuringCooldown = false;
            stage = 7; stageTime = now;
        }
        else if (stage == 7)
        {
            if (e0.State == EnemyState.Windup) windupDuringCooldown = true;
            if (now - stageTime > 0.3)
            {
                Debug.Log($"[Smoke6] +0.65 after interrupt: windupDuringCooldown={windupDuringCooldown} (expect False) e0 state={e0.State}");
                // 擊殺 e0
                e0.Health.TakeDamage(1000f, Vector3.zero, 0f);
                Debug.Log($"[Smoke6] kill e0: kills={gameManager.Kills} (expect 1) e0state={e0.State} e0active={e0.gameObject.activeSelf} aliveCount={ActiveEnemies().Count(e => e.IsAlive)}");
                tHit = now;
                stage = 8;
            }
        }
        else if (stage == 8)
        {
            if (spawner.TotalSpawned >= 4)
            {
                var actives = ActiveEnemies();
                var reused = actives.FirstOrDefault(e => e != e1 && e != e2);
                Debug.Log($"[Smoke6] respawn after {now - tHit:0.00}s: active={actives.Length} (expect 3) totalSpawned={spawner.TotalSpawned} (expect 4) samePoolInstance={reused == e0} (expect True) reused={reused?.name} reusedHp={reused?.Health.CurrentHealth} (expect 40) reusedState={reused?.State}");
                e0 = reused;
                stage = 9; stageTime = now;
            }
            else if (now - tHit > 3.0)
            {
                Debug.LogWarning("[Smoke6] respawn timeout");
                Finish();
            }
        }
        else if (stage == 9 && now - stageTime > 0.6)
        {
            var cc = e0.GetComponent<CharacterController>();
            Debug.Log($"[Smoke6] reused enemy after 0.6s: state={e0.State} (expect Chase) invulnerable={e0.Health.Invulnerable} (expect False) ccEnabled={cc.enabled} hp={e0.Health.CurrentHealth}");
            // Defeat：玩家死亡 → 敵人停手回 Idle
            playerHealth.TakeDamage(1000f, Vector3.zero, 0f);
            Debug.Log($"[Smoke6] player died: phase={gameManager.Phase} (expect Defeat) inputLocked={controller.InputLocked}");
            startPos[0] = e0.transform.position;
            tHit = now;
            stage = 10;
        }
        else if (stage == 10 && now - tHit > 0.6)
        {
            float moved = Vector3.Distance(e0.transform.position, startPos[0]);
            Debug.Log($"[Smoke6] after defeat 0.6s: e0state={e0.State} moved={moved:0.000} (expect ~0) animSpeed={e0.GetComponentInChildren<Animator>().GetFloat("Speed")} playerHp={playerHealth.CurrentHealth}");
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
