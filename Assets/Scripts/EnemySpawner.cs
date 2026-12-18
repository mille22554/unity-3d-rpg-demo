using System.Collections.Generic;
using UnityEngine;

// 敵人生成：物件池預建 3 隻、開場 3 隻（4 生成點隨機不重複）、死亡 1 秒後回收補位、總數上限 8
public class EnemySpawner : MonoBehaviour
{
    [SerializeField] EnemyAI enemyPrefab;
    [SerializeField] Transform[] spawnPoints;
    [SerializeField] GameManager gameManager;
    [SerializeField] Transform playerTarget;
    [SerializeField] int poolSize = 3;
    [SerializeField] int maxTotal = 8;
    [SerializeField] int initialSpawnCount = 3;
    [SerializeField] float respawnDelay = 1.0f;

    readonly List<EnemyAI> pool = new List<EnemyAI>();
    readonly List<EnemyAI> active = new List<EnemyAI>();
    readonly List<PendingRespawn> pending = new List<PendingRespawn>();
    int totalSpawned;
    bool initialSpawnDone;

    struct PendingRespawn
    {
        public EnemyAI enemy;
        public float timer;
    }

    public int TotalSpawned => totalSpawned;
    public int ActiveCount => active.Count;

    void Start()
    {
        var poolRoot = new GameObject("EnemyPool");
        poolRoot.transform.SetParent(transform, false);

        for (int i = 0; i < poolSize; i++)
        {
            var e = Instantiate(enemyPrefab, poolRoot.transform);
            e.name = "Enemy_" + i;
            e.gameObject.SetActive(false);
            pool.Add(e);
        }
    }

    void Update()
    {
        // 開場結束（Phase 變 Playing）後才生成開場 3 隻
        if (!initialSpawnDone)
        {
            if (gameManager == null || gameManager.IsCombatActive)
            {
                initialSpawnDone = true;
                int count = Mathf.Min(initialSpawnCount, spawnPoints.Length);
                var order = ShuffledIndices(spawnPoints.Length);
                for (int i = 0; i < count; i++)
                    SpawnAt(spawnPoints[order[i]]);
            }
            return;
        }
        if (pending.Count == 0) return;
        for (int i = pending.Count - 1; i >= 0; i--)
        {
            var p = pending[i];
            p.timer -= Time.deltaTime;
            if (p.timer > 0f)
            {
                pending[i] = p;
                continue;
            }
            pending.RemoveAt(i);

            active.Remove(p.enemy);
            p.enemy.ReturnToPool();

            // 死亡 1 秒後補位（總生成上限 8、戰鬥仍在進行）
            if (totalSpawned < maxTotal && (gameManager == null || gameManager.IsCombatActive))
                SpawnAt(ChooseSpawnPoint());
        }
    }

    // 敵人死亡（EnemyAI.HandleDied 呼叫）：計擊殺、排程 1 秒後回收＋補位
    public void NotifyEnemyDied(EnemyAI enemy)
    {
        if (gameManager != null) gameManager.AddKill();
        pending.Add(new PendingRespawn { enemy = enemy, timer = respawnDelay });
    }

    void SpawnAt(Transform point)
    {
        EnemyAI enemy = GetInactiveFromPool();
        if (enemy == null || point == null) return;

        Vector3 pos = point.position;
        pos.y = 0f;
        Vector3 toPlayer = playerTarget != null ? playerTarget.position - pos : Vector3.forward;
        toPlayer.y = 0f;
        Quaternion rot = toPlayer.sqrMagnitude > 0.001f
            ? Quaternion.LookRotation(toPlayer, Vector3.up)
            : point.rotation;

        enemy.transform.SetPositionAndRotation(pos, rot);
        enemy.gameObject.SetActive(true);
        active.Add(enemy);
        enemy.Spawn(playerTarget, playerTarget != null ? playerTarget.GetComponent<Health>() : null,
            gameManager, this, pos, rot);
        totalSpawned++;
    }

    EnemyAI GetInactiveFromPool()
    {
        for (int i = 0; i < pool.Count; i++)
        {
            if (!pool[i].gameObject.activeSelf) return pool[i];
        }
        return null;
    }

    // 優先選目前沒有存活敵人佔用的生成點
    Transform ChooseSpawnPoint()
    {
        if (spawnPoints == null || spawnPoints.Length == 0) return null;
        var free = new List<Transform>();
        foreach (var p in spawnPoints)
        {
            bool occupied = false;
            foreach (var e in active)
            {
                if (e == null || !e.gameObject.activeSelf || !e.IsAlive) continue;
                Vector3 d = e.transform.position - p.position;
                d.y = 0f;
                if (d.sqrMagnitude < 0.8f * 0.8f) { occupied = true; break; }
            }
            if (!occupied) free.Add(p);
        }
        if (free.Count > 0) return free[Random.Range(0, free.Count)];
        return spawnPoints[Random.Range(0, spawnPoints.Length)];
    }

    int[] ShuffledIndices(int count)
    {
        var arr = new int[count];
        for (int i = 0; i < count; i++) arr[i] = i;
        for (int i = count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (arr[i], arr[j]) = (arr[j], arr[i]);
        }
        return arr;
    }
}
