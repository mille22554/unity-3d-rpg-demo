using System.Collections.Generic;
using UnityEngine;

public enum EnemyState { Spawn, Chase, Windup, Attack, Recover, HitStun, Dead }

// 敵人 AI：狀態機（enum + switch）、追擊、攻擊節奏、受擊打斷、擊退、分離推開
[RequireComponent(typeof(CharacterController))]
public class EnemyAI : MonoBehaviour
{
    [Header("參照")]
    [SerializeField] Animator animator;
    [SerializeField] Health health;
    [SerializeField] HitFlash hitFlash;
    [SerializeField] LayerMask playerMask;

    [Header("移動")]
    [SerializeField] float moveSpeed = 3.2f;
    [SerializeField] float turnSpeedDegPerSec = 540f;
    [SerializeField] float stopDistance = 1.4f;
    [SerializeField] float gravity = -20f;

    [Header("攻擊")]
    [SerializeField] float attackRange = 1.6f;
    [SerializeField] float windupDuration = 0.6f;
    [SerializeField] float attackStateDuration = 0.05f;
    [SerializeField] float recoverDuration = 0.8f;
    [SerializeField] float attackCooldown = 1.2f;
    [SerializeField] float interruptedCooldown = 0.6f;
    [SerializeField] float attackHitCenterOffset = 1.0f;
    [SerializeField] float attackHitRadius = 1.4f;
    [SerializeField] float attackHitHeight = 0.9f;
    [SerializeField] float attackDamage = 10f;

    [Header("受擊")]
    [SerializeField] float hitStunDuration = 0.3f;

    [Header("生成")]
    [SerializeField] float spawnDuration = 0.5f;

    [Header("敵人間距分離")]
    [SerializeField] float separationRadius = 0.9f;
    [SerializeField] float separationSpeed = 2.5f;

    [Header("前搖提示")]
    [SerializeField] Color windupEmission = new Color(1f, 0.25f, 0.1f);
    [SerializeField] float windupBlinkSpeed = 14f;

    static readonly List<EnemyAI> Active = new List<EnemyAI>();

    CharacterController controller;
    Transform target;
    Health targetHealth;
    GameManager gameManager;
    EnemySpawner spawner;

    EnemyState state = EnemyState.Dead;
    float stateTimer;
    float cooldownTimer;
    float verticalVelocity;
    Vector3 knockDir;
    float knockSpeed;
    float knockTimer;
    float knockDuration;
    readonly Collider[] attackBuffer = new Collider[8];

    public EnemyState State => state;
    public float StateTimer => stateTimer;
    public float CooldownRemaining => cooldownTimer;
    public bool IsAlive => health != null && health.IsAlive;
    public Health Health => health;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (health != null)
        {
            health.OnDamaged += HandleDamaged;
            health.OnDied += HandleDied;
        }
    }

    void OnEnable()
    {
        if (!Active.Contains(this)) Active.Add(this);
    }

    void OnDisable()
    {
        Active.Remove(this);
    }

    void OnDestroy()
    {
        if (health != null)
        {
            health.OnDamaged -= HandleDamaged;
            health.OnDied -= HandleDied;
        }
    }

    // 由 EnemySpawner 呼叫（物件池重用時完整重置）
    public void Spawn(Transform targetTransform, Health targetHp, GameManager gm, EnemySpawner sp,
        Vector3 position, Quaternion rotation)
    {
        target = targetTransform;
        targetHealth = targetHp;
        gameManager = gm;
        spawner = sp;

        transform.SetPositionAndRotation(position, rotation);
        verticalVelocity = 0f;
        knockTimer = 0f;
        knockSpeed = 0f;
        cooldownTimer = 0f;
        stateTimer = spawnDuration;

        if (health != null)
        {
            health.ResetHealth();
            health.Invulnerable = true; // 生成後 0.5s 不可攻擊
        }
        if (hitFlash != null) hitFlash.Clear();
        if (controller != null) controller.enabled = false; // 生成後 0.5s 無碰撞

        if (animator != null)
        {
            animator.Rebind();
            animator.Update(0f);
            animator.SetFloat("Speed", 0f);
            animator.SetTrigger("Spawn");
            animator.Update(0f);
        }
        state = EnemyState.Spawn;
    }

    public void ReturnToPool()
    {
        gameObject.SetActive(false);
    }

    void Update()
    {
        float dt = Time.deltaTime;

        if (state == EnemyState.Dead) return;

        if (state == EnemyState.Spawn)
        {
            stateTimer -= dt;
            if (stateTimer <= 0f)
            {
                if (controller != null) controller.enabled = true;
                if (health != null) health.Invulnerable = false;
                cooldownTimer = 0f;
                EnterChase();
            }
            return;
        }

        // 玩家死亡或戰鬥結束（Victory／Defeat）→ 停止攻擊回待機
        bool playerAlive = target != null && (targetHealth == null || targetHealth.IsAlive);
        if ((gameManager != null && !gameManager.IsCombatActive) || !playerAlive)
        {
            StopForIdle(dt);
            return;
        }

        // 擊退位移（線性衰減）
        Vector3 knockVelocity = TickKnockback(dt);

        switch (state)
        {
            case EnemyState.Chase: TickChase(dt, knockVelocity); break;
            case EnemyState.Windup: TickWindup(dt, knockVelocity); break;
            case EnemyState.Attack: TickAttack(dt, knockVelocity); break;
            case EnemyState.Recover: TickRecover(dt, knockVelocity); break;
            case EnemyState.HitStun: TickHitStun(dt, knockVelocity); break;
        }
    }

    void EnterChase()
    {
        state = EnemyState.Chase;
        if (animator != null) animator.SetFloat("Speed", 0f);
    }

    void TickChase(float dt, Vector3 knockVelocity)
    {
        if (cooldownTimer > 0f) cooldownTimer -= dt;
        if (target == null) return;

        Vector3 to = target.position - transform.position;
        to.y = 0f;
        float dist = to.magnitude;
        Vector3 dir = dist > 0.0001f ? to / dist : transform.forward;

        Vector3 move = Vector3.zero;
        transform.rotation = Quaternion.RotateTowards(transform.rotation,
            Quaternion.LookRotation(dir, Vector3.up), turnSpeedDegPerSec * dt);

        if (dist > stopDistance)
        {
            move = dir * moveSpeed;
        }
        else if (dist <= attackRange && cooldownTimer <= 0f)
        {
            EnterWindup();
            return;
        }

        Vector3 separation = ComputeSeparation();
        Vector3 planar = move + separation + knockVelocity;
        ApplyMove(planar, dt);
        if (animator != null) animator.SetFloat("Speed", new Vector2(planar.x, planar.z).magnitude);
    }

    void TickWindup(float dt, Vector3 knockVelocity)
    {
        stateTimer -= dt;
        if (hitFlash != null)
        {
            float pulse = 0.25f + 0.75f * Mathf.PingPong(Time.time * windupBlinkSpeed, 1f);
            hitFlash.SetEmission(windupEmission * pulse);
        }
        ApplyMove(knockVelocity, dt);

        if (stateTimer <= 0f)
        {
            ClearWindupVisual();
            EnterAttack();
        }
    }

    void EnterAttack()
    {
        state = EnemyState.Attack;
        stateTimer = attackStateDuration;
        DoAttackHit(); // 判定瞬間結算
    }

    void TickAttack(float dt, Vector3 knockVelocity)
    {
        stateTimer -= dt;
        ApplyMove(knockVelocity, dt);
        if (stateTimer <= 0f)
        {
            state = EnemyState.Recover;
            stateTimer = recoverDuration;
        }
    }

    void TickRecover(float dt, Vector3 knockVelocity)
    {
        stateTimer -= dt;
        ApplyMove(knockVelocity, dt);
        if (stateTimer <= 0f)
        {
            cooldownTimer = attackCooldown;
            EnterChase();
        }
    }

    void TickHitStun(float dt, Vector3 knockVelocity)
    {
        stateTimer -= dt;
        ApplyMove(knockVelocity, dt);
        if (stateTimer <= 0f)
            EnterChase();
    }

    void EnterWindup()
    {
        state = EnemyState.Windup;
        stateTimer = windupDuration;
        if (animator != null)
        {
            animator.SetFloat("Speed", 0f);
            animator.SetTrigger("Attack");
        }
    }

    void StopForIdle(float dt)
    {
        ClearWindupVisual();
        if (animator != null) animator.SetFloat("Speed", 0f);
        if (state != EnemyState.HitStun) state = EnemyState.Chase;
        // 只保留重力與擊退
        ApplyMove(TickKnockback(dt), dt);
    }

    void DoAttackHit()
    {
        Vector3 center = transform.position + Vector3.up * attackHitHeight + transform.forward * attackHitCenterOffset;
        int count = Physics.OverlapSphereNonAlloc(center, attackHitRadius, attackBuffer, playerMask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            var col = attackBuffer[i];
            if (col == null) continue;
            var damageable = col.GetComponentInParent<IDamageable>();
            if (damageable == null || !damageable.IsAlive) continue;
            Vector3 dir = col.transform.position - transform.position;
            dir.y = 0f;
            dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : transform.forward;
            damageable.TakeDamage(attackDamage, dir, 0f, 0f);
        }
    }

    Vector3 ComputeSeparation()
    {
        if (Active.Count <= 1) return Vector3.zero;
        Vector3 push = Vector3.zero;
        Vector3 pos = transform.position;
        for (int i = 0; i < Active.Count; i++)
        {
            var other = Active[i];
            if (other == this || other == null) continue;
            if (other.state == EnemyState.Dead || other.state == EnemyState.Spawn) continue;
            Vector3 d = pos - other.transform.position;
            d.y = 0f;
            float dist = d.magnitude;
            if (dist > 0.001f && dist < separationRadius)
                push += d / dist * (1f - dist / separationRadius);
        }
        if (push.sqrMagnitude > 0.0001f)
        {
            if (push.magnitude > 1f) push.Normalize();
            return push * separationSpeed;
        }
        return Vector3.zero;
    }

    Vector3 TickKnockback(float dt)
    {
        if (knockTimer <= 0f) return Vector3.zero;
        knockTimer -= dt;
        float t = Mathf.Clamp01(knockTimer / knockDuration);
        return knockDir * (knockSpeed * t);
    }

    void ApplyMove(Vector3 planarVelocity, float dt)
    {
        if (controller == null || !controller.enabled) return;
        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;
        else
            verticalVelocity += gravity * dt;
        controller.Move(planarVelocity * dt + Vector3.up * (verticalVelocity * dt));
    }

    void ClearWindupVisual()
    {
        if (hitFlash != null) hitFlash.Clear();
    }

    void HandleDamaged()
    {
        if (state == EnemyState.Dead || state == EnemyState.Spawn) return;
        if (health == null) return;
        if (!health.IsAlive)
        {
            // 致命傷：只閃白，其餘交給 HandleDied
            if (hitFlash != null) hitFlash.FlashWhite(0.08f);
            return;
        }

        // 套用 Health 帶來的擊退資訊
        if (health.LastKnockbackForce > 0f)
        {
            Vector3 dir = health.LastKnockbackDirection;
            dir.y = 0f;
            knockDir = dir.sqrMagnitude > 0.0001f ? dir.normalized : transform.forward;
            knockSpeed = health.LastKnockbackForce;
            knockDuration = Mathf.Max(0.01f, health.LastKnockbackDuration);
            knockTimer = knockDuration;
        }

        // 打斷前搖 → 攻擊冷卻 0.6s
        if (state == EnemyState.Windup)
            cooldownTimer = interruptedCooldown;

        ClearWindupVisual();
        // 受擊閃白 0.08s（先清脈動底色，再閃白；結束後回到黑色，不殘留）
        if (hitFlash != null) hitFlash.FlashWhite(0.08f);
        state = EnemyState.HitStun;
        stateTimer = hitStunDuration;
        if (animator != null)
        {
            animator.SetFloat("Speed", 0f);
            animator.SetTrigger("Hit");
        }
    }

    void HandleDied()
    {
        state = EnemyState.Dead;
        stateTimer = 0f;
        knockTimer = 0f;
        ClearWindupVisual();
        if (hitFlash != null) hitFlash.FlashWhite(0.08f);
        if (animator != null)
        {
            animator.ResetTrigger("Hit");
            animator.SetFloat("Speed", 0f);
            animator.SetTrigger("Dead");
        }
        if (controller != null) controller.enabled = false;
        if (AudioManager.Instance != null) AudioManager.Instance.PlayEnemyDeath();
        if (spawner != null) spawner.NotifyEnemyDied(this);
    }
}
