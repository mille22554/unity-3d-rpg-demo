using UnityEngine;

// 敵人生成數值設定（ScriptableObject，唯讀設定；執行期狀態留在 EnemySpawner 實例）
[CreateAssetMenu(fileName = "SpawnerData", menuName = "RPG Demo/Spawner Data")]
public class SpawnerData : ScriptableObject
{
    [Header("生成數量")]
    [Tooltip("總生成上限（含開場，全場最多登場隻數）")]
    public int totalCount = 8;
    [Tooltip("同時最多存活隻數（亦為物件池容量）")]
    public int maxAlive = 3;

    [Header("時間")]
    [Tooltip("死亡後回收並補位的延遲 (s)")]
    public float respawnDelay = 1.0f;
    [Tooltip("生成後無敵／無碰撞時間 (s)")]
    public float spawnProtectionTime = 0.5f;

    void OnValidate()
    {
        totalCount = Mathf.Max(1, totalCount);
        maxAlive = Mathf.Clamp(maxAlive, 1, totalCount);
        respawnDelay = Mathf.Max(0f, respawnDelay);
        spawnProtectionTime = Mathf.Max(0f, spawnProtectionTime);
    }
}
