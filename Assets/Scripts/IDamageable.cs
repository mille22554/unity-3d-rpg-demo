using UnityEngine;

// 可受傷物件（玩家與敵人共用）
public interface IDamageable
{
    bool IsAlive { get; }
    float CurrentHealth { get; }
    float MaxHealth { get; }
    // 回傳 false 表示未生效（無敵、已死亡、傷害 <= 0）
    // knockbackDirection 為 XZ 平面方向，knockbackForce 為初速 (m/s)，knockbackDuration 為線性衰減到 0 的時間
    bool TakeDamage(float damage, Vector3 knockbackDirection, float knockbackForce, float knockbackDuration = 0.2f);
}
