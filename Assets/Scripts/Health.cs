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

    // (current, max)
    public event Action<float, float> OnHealthChanged;
    public event Action OnDamaged;
    public event Action OnDied;

    void Awake()
    {
        CurrentHealth = maxHealth;
    }

    public bool TakeDamage(float amount)
    {
        if (!IsAlive || Invulnerable || amount <= 0f)
            return false;

        CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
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
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }
}
