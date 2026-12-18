using System;

// 可受傷物件（玩家與敵人共用）
public interface IDamageable
{
    bool IsAlive { get; }
    float CurrentHealth { get; }
    float MaxHealth { get; }
    // 回傳 false 表示未生效（無敵、已死亡、傷害 <= 0）
    bool TakeDamage(float amount);
}
