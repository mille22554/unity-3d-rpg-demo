using System;
using UnityEngine;

// 血量、受傷、無敵幀、死亡事件（玩家與敵人共用）
// maxHealth 一律由外部 Initialize(maxHealth) 注入（玩家 PlayerData、敵人 EnemyData）
public class Health : MonoBehaviour, IDamageable
{
    float maxHealth;

    public float MaxHealth => maxHealth;
    public float CurrentHealth { get; private set; }
    public bool IsInitialized { get; private set; }
    public bool IsAlive => CurrentHealth > 0f;
    // 由外部控制（例如玩家閃避期間、敵人出生保護）
    public bool Invulnerable { get; set; }

    // 最近一次成功受傷的擊退資訊（敵人 AI 訂閱 OnDamaged 後讀取套用）
    public Vector3 LastKnockbackDirection { get; private set; }
    public float LastKnockbackForce { get; private set; }
    public float LastKnockbackDuration { get; private set; }

    // (current, max)
    public event Action<float, float> OnHealthChanged;
    public event Action OnDamaged;
    public event Action OnDied;

    // 外部注入最大血量；注入後才推送初始血量事件
    public void Initialize(float newMaxHealth)
    {
        maxHealth = Mathf.Max(0f, newMaxHealth);
        CurrentHealth = maxHealth;
        IsInitialized = true;
        LastKnockbackDirection = Vector3.zero;
        LastKnockbackForce = 0f;
        LastKnockbackDuration = 0f;
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    public bool TakeDamage(float damage, Vector3 knockbackDirection, float knockbackForce, float knockbackDuration = 0.2f)
    {
        if (!IsInitialized || !IsAlive || Invulnerable || damage <= 0f)
            return false;

        CurrentHealth = Mathf.Max(0f, CurrentHealth - damage);
        LastKnockbackDirection = knockbackDirection;
        LastKnockbackForce = knockbackForce;
        LastKnockbackDuration = knockbackDuration;
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        OnDamaged?.Invoke();
        if (CurrentHealth <= 0f)
            OnDied?.Invoke();
        return true;
    }

    public void Heal(float amount)
    {
        if (!IsInitialized || !IsAlive) return;
        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    // 給物件池重用時重置（呼叫前必須先確認已 Initialize）
    public void ResetHealth()
    {
        if (!IsInitialized)
        {
            Debug.LogError($"[Health] {name} ResetHealth 前尚未 Initialize(maxHealth)", this);
            return;
        }
        CurrentHealth = maxHealth;
        Invulnerable = false;
        LastKnockbackDirection = Vector3.zero;
        LastKnockbackForce = 0f;
        LastKnockbackDuration = 0f;
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }
}
