using System.Collections.Generic;
using UnityEngine;

// 敵人生成：依 SpawnerData 預建物件池、開場生成、死亡後回收補位；4 生成點隨機不重複挑選
public class EnemySpawner : MonoBehaviour
{
    [SerializeField] EnemyAI enemyPrefab;
    [SerializeField] Transform[] spawnPoints;
    [SerializeField] GameManager gameManager;
    [SerializeField] Transform playerTarget;
    [SerializeField] SpawnerData data;

    readonly List<EnemyAI> pool = new List<EnemyAI>();
    readonly List<EnemyAI> active = new List<EnemyAI>();
    readonly List<PendingRespawn> pending = new List<PendingRespawn>();
    int totalSpawned;
    bool initialSpawnDone;
    int effectiveMaxAlive;
    int deferredRespawns;
    bool poolExhaustedWarned;

    struct PendingRespawn
    {
        public EnemyAI enemy;
        public float timer;
    }

    public int TotalSpawned => totalSpawned;
    public int ActiveCount => active.Count;

    void Awake()
    {
        if (data == null)
        {
            Debug.LogError($"[EnemySpawner] {name} 缺少 SpawnerData 參照", this);
            enabled = false;
            return;
        }
        if (enemyPrefab == null)
        {
            Debug.LogError($"[EnemySpawner] {name} 缺少 enemyPrefab 參照", this);
            enabled = false;
        }
    }

    void Start()
    {
        int validPointCount = 0;
        if (spawnPoints != null)
        {
            for (int i = 0; i < spawnPoints.Length; i++)
                if (spawnPoints[i] != null) validPointCount++;
        }

        int configuredMaxAlive = Mathf.Max(1, data.maxAlive);
        effectiveMaxAlive = Mathf.Min(configuredMaxAlive, validPointCount);
        if (configuredMaxAlive > validPointCount)
        {
            Debug.LogWarning($"[EnemySpawner] {name} SpawnerData.maxAlive={configuredMaxAlive} 大於生成點數量 {validPointCount}，同時生成數上限 clamp 為 {effectiveMaxAlive}", this);
        }
        if (effectiveMaxAlive < 1)
        {
            Debug.LogError($"[EnemySpawner] {name} 沒有可用的生成點", this);
            enabled = false;
            return;
        }

        // 物件池容量跟隨 SpawnerData.maxAlive（不寫死）
        var poolRoot = new GameObject("EnemyPool");
        poolRoot.transform.SetParent(transform, false);
        for (int i = 0; i < configuredMaxAlive; i++)
        {
            var e = Instantiate(enemyPrefab, poolRoot.transform);
            e.name = "Enemy_" + i;
            e.gameObject.SetActive(false);
            pool.Add(e);
        }
    }

    void Update()
    {
        if (!initialSpawnDone)
        {
            if (gameManager == null || gameManager.IsCombatActive)
            {
                initialSpawnDone = true;
                SpawnInitial();
            }
            return;
        }

        if (pending.Count > 0)
        {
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
                if (p.enemy != null) p.enemy.ReturnToPool();

                // 死亡後補位（總生成上限、戰鬥仍在進行）
                if (totalSpawned < data.totalCount && (gameManager == null || gameManager.IsCombatActive))
                    deferredRespawns++;
            }
        }

        if (deferredRespawns > 0)
            TryConsumeDeferred();
    }

    void SpawnInitial()
    {
        if (spawnPoints == null || spawnPoints.Length == 0) return;
        int count = Mathf.Min(effectiveMaxAlive, data.totalCount);
        var order = ShuffledIndices(spawnPoints.Length);
        int spawned = 0;
        for (int i = 0; i < order.Length && spawned < count; i++)
        {
            var point = spawnPoints[order[i]];
            if (point == null) continue;
            if (TrySpawnAt(point)) spawned++;
            else deferredRespawns++;
        }
    }

    // 嘗試從延後佇列補生成；沒有空位／生成點／池耗盡時直接返回，下一幀再試
    void TryConsumeDeferred()
    {
        while (deferredRespawns > 0)
        {
            if (gameManager != null && !gameManager.IsCombatActive)
            {
                deferredRespawns = 0;
                return;
            }
            if (totalSpawned >= data.totalCount)
            {
                deferredRespawns = 0;
                return;
            }
            if (active.Count >= effectiveMaxAlive)
                return;

            Transform point = ChooseSpawnPoint();
            if (point == null)
                return; // 目前沒有空閒生成點，延後到下一幀

            if (!TrySpawnAt(point))
            {
                if (totalSpawned >= data.totalCount) deferredRespawns = 0;
                return;
            }
            deferredRespawns--;
        }
    }

    // 敵人死亡（EnemyAI.HandleDied 呼叫）：計擊殺、排程回收後補位
    public void NotifyEnemyDied(EnemyAI enemy)
    {
        if (gameManager != null) gameManager.AddKill();
        if (data == null) return;
        pending.Add(new PendingRespawn { enemy = enemy, timer = data.respawnDelay });
    }

    bool TrySpawnAt(Transform point)
    {
        if (data == null || point == null) return false;
        if (totalSpawned >= data.totalCount) return false;
        if (active.Count >= effectiveMaxAlive) return false;
        if (IsPointOccupied(point)) return false;

        EnemyAI enemy = GetInactiveFromPool();
        if (enemy == null)
        {
            if (!poolExhaustedWarned)
            {
                poolExhaustedWarned = true;
                Debug.LogWarning($"[EnemySpawner] {name} 物件池已無可用敵人（池容量 {pool.Count}、存活 {active.Count}），本次生成延後", this);
            }
            return false;
        }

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
            gameManager, this, pos, rot, data.spawnProtectionTime);
        totalSpawned++;
        return true;
    }

    EnemyAI GetInactiveFromPool()
    {
        for (int i = 0; i < pool.Count; i++)
        {
            if (!pool[i].gameObject.activeSelf) return pool[i];
        }
        return null;
    }

    bool IsPointOccupied(Transform point)
    {
        for (int i = 0; i < active.Count; i++)
        {
            var e = active[i];
            if (e == null || !e.gameObject.activeSelf || !e.IsAlive) continue;
            Vector3 d = e.transform.position - point.position;
            d.y = 0f;
            if (d.sqrMagnitude < 0.8f * 0.8f) return true;
        }
        return false;
    }

    // 只從未被存活敵人佔用的生成點中隨機挑一個；沒有空點回 null（不重疊）
    Transform ChooseSpawnPoint()
    {
        if (spawnPoints == null || spawnPoints.Length == 0) return null;
        Transform chosen = null;
        int freeCount = 0;
        for (int i = 0; i < spawnPoints.Length; i++)
        {
            var p = spawnPoints[i];
            if (p == null || IsPointOccupied(p)) continue;
            freeCount++;
            if (Random.Range(0, freeCount) == 0) chosen = p;
        }
        return chosen;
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
