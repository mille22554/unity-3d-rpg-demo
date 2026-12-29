using UnityEngine;

// 玩家數值設定（ScriptableObject，唯讀設定；執行期狀態留在 PlayerController / PlayerCombat 實例）
[CreateAssetMenu(fileName = "PlayerData", menuName = "RPG Demo/Player Data")]
public class PlayerData : ScriptableObject
{
    [Header("生命與移動")]
    [Tooltip("最大血量")]
    public float maxHealth = 100f;
    [Tooltip("移動速度 (m/s)")]
    public float moveSpeed = 5.5f;
    [Tooltip("轉向速度 (deg/s)")]
    public float turnSpeed = 720f;
    [Tooltip("閃避速度 (m/s)")]
    public float dodgeSpeed = 12f;
    [Tooltip("閃避持續時間 (s，全程無敵)")]
    public float dodgeDuration = 0.35f;
    [Tooltip("閃避冷卻時間 (s，閃避結束後起算)")]
    public float dodgeCooldown = 0.8f;
    [Tooltip("受擊硬直時間 (s，期間不可施放技能)")]
    public float hitStunTime = 0.6f;

    [Header("三連擊")]
    [Tooltip("三連擊各段傷害（固定 3 段）")]
    public int[] comboDamages = { 10, 12, 18 };
    [Tooltip("連擊輸入緩衝時間 (s)")]
    public float inputBufferTime = 0.25f;
    [Tooltip("每段結束後連擊寬限時間 (s)")]
    public float comboResetGrace = 0.15f;
    [Tooltip("每段攻擊小踏步距離 (m)")]
    public float stepDistance = 0.3f;
    [Tooltip("連擊動畫播放速度倍率")]
    public float attackSpeed = 1.7f;
    [Tooltip("命中判定球心在角色前方的距離 (m)")]
    public float hitForwardOffset = 1.0f;
    [Tooltip("命中判定球半徑 (m)")]
    public float hitRadius = 1.2f;
    [Tooltip("命中判定球心高度 (m)")]
    public float hitHeight = 0.9f;
    [Tooltip("第三段擊退初速 (m/s)")]
    public float thirdHitKnockbackForce = 4f;
    [Tooltip("第三段擊退衰減時間 (s)")]
    public float thirdHitKnockbackDuration = 0.2f;

    [Header("軟性索敵")]
    [Tooltip("軟性索敵半徑 (m)")]
    public float softAimRadius = 3f;
    [Tooltip("軟性索敵扇形全角 (deg)")]
    public float softAimAngle = 60f;

    [Header("Q 旋風斬")]
    [Tooltip("施放後延遲結算時間 (s)")]
    public float skillDelay = 0.25f;
    [Tooltip("技能半徑 (m)")]
    public float skillRadius = 3f;
    [Tooltip("技能傷害")]
    public float skillDamage = 25f;
    [Tooltip("技能擊退初速 (m/s)")]
    public float skillKnockbackForce = 6f;
    [Tooltip("技能擊退衰減時間 (s)")]
    public float skillKnockbackDuration = 0.25f;
    [Tooltip("技能鎖移動時間 (s)")]
    public float skillMovementLockTime = 0.8f;
    [Tooltip("技能冷卻時間 (s，施放起算)")]
    public float skillCooldown = 6f;
    [Tooltip("技能鏡頭震動強度")]
    public float skillImpulseForce = 0.15f;

    void OnValidate()
    {
        // 先處理陣列（null / 長度調整）再逐項 clamp，避免 Resize 補進來的 0 漏掉
        if (comboDamages == null)
            comboDamages = new[] { 10, 12, 18 };
        if (comboDamages.Length != 3)
        {
            var resized = new int[3];
            for (int i = 0; i < resized.Length; i++)
                resized[i] = i < comboDamages.Length ? comboDamages[i] : 10;
            comboDamages = resized;
        }
        for (int i = 0; i < comboDamages.Length; i++)
            comboDamages[i] = Mathf.Max(1, comboDamages[i]);

        maxHealth = Mathf.Max(0.01f, maxHealth);
        skillDamage = Mathf.Max(0.01f, skillDamage);
        attackSpeed = Mathf.Max(0.01f, attackSpeed);

        moveSpeed = Mathf.Max(0f, moveSpeed);
        turnSpeed = Mathf.Max(0f, turnSpeed);
        dodgeSpeed = Mathf.Max(0f, dodgeSpeed);
        dodgeDuration = Mathf.Max(0f, dodgeDuration);
        dodgeCooldown = Mathf.Max(0f, dodgeCooldown);
        hitStunTime = Mathf.Max(0f, hitStunTime);
        inputBufferTime = Mathf.Max(0f, inputBufferTime);
        comboResetGrace = Mathf.Max(0f, comboResetGrace);
        stepDistance = Mathf.Max(0f, stepDistance);
        hitForwardOffset = Mathf.Max(0f, hitForwardOffset);
        hitRadius = Mathf.Max(0f, hitRadius);
        hitHeight = Mathf.Max(0f, hitHeight);
        thirdHitKnockbackForce = Mathf.Max(0f, thirdHitKnockbackForce);
        thirdHitKnockbackDuration = Mathf.Max(0f, thirdHitKnockbackDuration);
        softAimRadius = Mathf.Max(0f, softAimRadius);
        softAimAngle = Mathf.Max(0f, softAimAngle);
        skillDelay = Mathf.Max(0f, skillDelay);
        skillRadius = Mathf.Max(0f, skillRadius);
        skillKnockbackForce = Mathf.Max(0f, skillKnockbackForce);
        skillKnockbackDuration = Mathf.Max(0f, skillKnockbackDuration);
        skillMovementLockTime = Mathf.Max(0f, skillMovementLockTime);
        skillCooldown = Mathf.Max(0f, skillCooldown);
        skillImpulseForce = Mathf.Max(0f, skillImpulseForce);
    }
}
