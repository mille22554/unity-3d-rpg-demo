using UnityEngine;

// 敵人數值設定（ScriptableObject，唯讀設定；執行期狀態留在 EnemyAI 實例）
[CreateAssetMenu(fileName = "EnemyData", menuName = "RPG Demo/Enemy Data")]
public class EnemyData : ScriptableObject
{
    [Header("生命與移動")]
    [Tooltip("最大血量")]
    public float maxHealth = 40f;
    [Tooltip("移動速度 (m/s)")]
    public float moveSpeed = 3.2f;
    [Tooltip("轉向速度 (deg/s)")]
    public float turnSpeed = 540f;
    [Tooltip("停止接近玩家的距離 (m)")]
    public float stopDistance = 1.4f;

    [Header("攻擊")]
    [Tooltip("進入攻擊的距離 (m)")]
    public float attackRange = 1.6f;
    [Tooltip("攻擊前搖時間 (s)")]
    public float windupTime = 0.6f;
    [Tooltip("Attack 狀態持續時間 (s)")]
    public float attackStateDuration = 0.05f;
    [Tooltip("攻擊判定球心在敵人前方的距離 (m)")]
    public float attackForwardOffset = 1.0f;
    [Tooltip("攻擊判定球半徑 (m)")]
    public float attackRadius = 1.4f;
    [Tooltip("攻擊判定球心高度 (m)")]
    public float attackHitHeight = 0.9f;
    [Tooltip("攻擊傷害")]
    public float attackDamage = 10f;
    [Tooltip("攻擊後搖時間 (s)")]
    public float recoverTime = 0.8f;
    [Tooltip("攻擊冷卻時間 (s)")]
    public float attackCooldown = 1.2f;
    [Tooltip("前搖被受擊打斷後的冷卻時間 (s)")]
    public float interruptedCooldown = 0.6f;

    [Header("受擊與分離")]
    [Tooltip("受擊硬直時間 (s)")]
    public float hitStunTime = 0.3f;
    [Tooltip("敵人間互相推開的半徑 (m)")]
    public float separationRadius = 0.9f;
    [Tooltip("敵人間互相推開的速度 (m/s)")]
    public float separationSpeed = 2.5f;

    void OnValidate()
    {
        maxHealth = Mathf.Max(0.01f, maxHealth);
        attackDamage = Mathf.Max(0.01f, attackDamage);
        moveSpeed = Mathf.Max(0f, moveSpeed);
        turnSpeed = Mathf.Max(0f, turnSpeed);
        stopDistance = Mathf.Max(0f, stopDistance);
        attackRange = Mathf.Max(0f, attackRange);
        windupTime = Mathf.Max(0f, windupTime);
        attackStateDuration = Mathf.Max(0f, attackStateDuration);
        attackForwardOffset = Mathf.Max(0f, attackForwardOffset);
        attackRadius = Mathf.Max(0f, attackRadius);
        attackHitHeight = Mathf.Max(0f, attackHitHeight);
        recoverTime = Mathf.Max(0f, recoverTime);
        attackCooldown = Mathf.Max(0f, attackCooldown);
        interruptedCooldown = Mathf.Max(0f, interruptedCooldown);
        hitStunTime = Mathf.Max(0f, hitStunTime);
        separationRadius = Mathf.Max(0f, separationRadius);
        separationSpeed = Mathf.Max(0f, separationSpeed);
    }
}
