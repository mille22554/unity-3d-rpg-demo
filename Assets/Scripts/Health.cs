using System;
using UnityEngine;

// 血量、受傷、無敵幀、死亡事件（玩家與敵人共用）
public class Health : MonoBehaviour, IDamageable
{
    [SerializeField] float maxHealth = 100f;

    public float MaxHealth => maxHealth;
    public float CurrentHealth { get; private set; }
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

    void Awake()
    {
        CurrentHealth = maxHealth;
    }

    public bool TakeDamage(float damage, Vector3 knockbackDirection, float knockbackForce, float knockbackDuration = 0.2f)
    {
        if (!IsAlive || Invulnerable || damage <= 0f)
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
        if (!IsAlive) return;
        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    // 給物件池重用時重置
    public void ResetHealth()
    {
        CurrentHealth = maxHealth;
        Invulnerable = false;
        LastKnockbackDirection = Vector3.zero;
        LastKnockbackForce = 0f;
        LastKnockbackDuration = 0f;
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }
}
