using System.Collections.Generic;
using UnityEngine;

// 玩家戰鬥：三連擊狀態、輸入緩衝、軟性索敵、命中判定、技能冷卻（技能邏輯於步驟 5 接上）
public class PlayerCombat : MonoBehaviour
{
    [Header("參照")]
    [SerializeField] GameInput input;
    [SerializeField] PlayerController controller;
    [SerializeField] Animator animator;
    [SerializeField] Health health;
    [SerializeField] LayerMask enemyMask;
    [SerializeField] Transform cameraTransform;

    [Header("三連擊")]
    [SerializeField] AnimationClip[] attackClips = new AnimationClip[3];
    [SerializeField] float attackSpeed = 1.7f;
    [SerializeField] float[] comboDamage = { 10f, 12f, 18f };
    [SerializeField] float inputBuffer = 0.25f;
    [SerializeField] float comboResetGrace = 0.15f;
    [SerializeField] float stepDistance = 0.3f;

    [Header("命中判定")]
    [SerializeField] float hitCenterOffset = 1.0f;
    [SerializeField] float hitRadius = 1.2f;
    [SerializeField] float hitHeight = 0.9f;
    [SerializeField] float thirdHitKnockback = 4f;
    [SerializeField] float thirdHitKnockbackDuration = 0.2f;

    [Header("軟性索敵")]
    [SerializeField] float softAimRadius = 3f;
    [SerializeField] float softAimAngle = 60f;   // 扇形全角（前方 ±30°）

    [Header("技能")]
    [SerializeField] float skillDamage = 25f;
    [SerializeField] float skillRadius = 3f;
    [SerializeField] float skillHitDelay = 0.25f;
    [SerializeField] float skillLockDuration = 0.8f;
    [SerializeField] float skillCooldown = 6f;
    [SerializeField] float skillKnockback = 6f;
    [SerializeField] float skillKnockbackDuration = 0.25f;
    [SerializeField] ParticleSystem skillVfx;
    [SerializeField] Unity.Cinemachine.CinemachineImpulseSource impulseSource;
    [SerializeField] float skillImpulseForce = 0.15f;

    CharacterController charController;
    Collider[] overlapBuffer = new Collider[24];
    readonly HashSet<IDamageable> hitThisSwing = new HashSet<IDamageable>();

    int comboIndex;
    bool isAttacking;
    bool hitApplied;
    float attackElapsed;
    float segmentDuration;
    float bufferedAttackTime = -999f;
    float graceTimer;
    float skillCooldownTimer;
    bool isSkilling;
    bool skillHitApplied;
    float skillTimer;

    public bool IsAttacking => isAttacking;
    public int ComboIndex => comboIndex;
    public bool IsSkilling => isSkilling;
    public float SkillCooldownRemaining => skillCooldownTimer;
    public float SkillCooldownTotal => skillCooldown;
    public bool IsSkillReady => skillCooldownTimer <= 0f;
    // 揮擊判定幀之後才允許用閃避／技能取消後搖
    public bool CanDodgeCancel => isAttacking && hitApplied;
    public Vector3 HitCenter => transform.position + Vector3.up * hitHeight + transform.forward * hitCenterOffset;

    void Awake()
    {
        charController = GetComponent<CharacterController>();
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;
        if (health != null)
        {
            health.OnDamaged += HandleDamaged;
            health.OnDied += HandleDied;
        }
    }

    void OnDestroy()
    {
        if (health != null)
        {
            health.OnDamaged -= HandleDamaged;
            health.OnDied -= HandleDied;
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (skillCooldownTimer > 0f) skillCooldownTimer -= dt;

        if (input == null || health == null) return;

        if (input.SkillPressed)
            TryCastSkill();

        if (isSkilling)
        {
            skillTimer += dt;
            // 施放後 0.25s 單次範圍結算 + 鏡頭震動
            if (!skillHitApplied && skillTimer >= skillHitDelay)
            {
                skillHitApplied = true;
                DoSkillHit();
                if (impulseSource != null)
                    impulseSource.GenerateImpulseWithForce(skillImpulseForce);
            }
            if (skillTimer >= skillLockDuration)
                EndSkill();
            return;
        }

        // 攻擊輸入一律先記時間戳（緩衝）
        if (input.AttackPressed && !controller.InputLocked && !controller.IsDodging && health.IsAlive)
            bufferedAttackTime = Time.time;

        if (isAttacking)
        {
            attackElapsed += dt;
            // 每段攻擊向前小踏步（總位移 stepDistance）
            if (charController != null && segmentDuration > 0f)
                charController.Move(transform.forward * (stepDistance / segmentDuration * dt));

            if (attackElapsed >= segmentDuration)
                EndSegment();
        }
        else
        {
            if (graceTimer > 0f)
            {
                graceTimer -= dt;
                if (graceTimer <= 0f) comboIndex = 0;
            }
            TryConsumeBufferedAttack();
        }
    }

    void TryConsumeBufferedAttack()
    {
        if (Time.time - bufferedAttackTime > inputBuffer) return;
        if (controller.InputLocked || controller.IsDodging || !health.IsAlive) return;

        // 寬限期內接續下一段，否則從第一段開始
        int nextIndex = graceTimer > 0f ? (comboIndex + 1) % 3 : 0;
        StartAttack(nextIndex);
    }

    void EndSegment()
    {
        // 上一段結束前 0.25 秒內有按鍵 → 直接接下一段
        if (Time.time - bufferedAttackTime <= inputBuffer)
        {
            StartAttack((comboIndex + 1) % 3);
            return;
        }
        isAttacking = false;
        controller.MovementLocked = false;
        graceTimer = comboResetGrace;
    }

    void StartAttack(int index)
    {
        if (index < 0 || index >= 3) index = 0;
        comboIndex = index;
        isAttacking = true;
        hitApplied = false;
        attackElapsed = 0f;
        graceTimer = 0f;
        bufferedAttackTime = -999f;
        hitThisSwing.Clear();
        segmentDuration = attackClips != null && attackClips[index] != null
            ? attackClips[index].length / attackSpeed
            : 0.6f;
        controller.MovementLocked = true;
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySwing();

        ApplySoftAim();

        if (animator != null)
        {
            animator.SetInteger("AttackIndex", index);
            animator.SetTrigger("Attack");
        }
    }

    // 3m 內、前方 60° 扇形內最近的敵人 → 面向它；否則面向輸入方向或維持原朝向
    void ApplySoftAim()
    {
        Vector3 desired = transform.forward;

        if (TryFindSoftAimTarget(out Vector3 toTarget))
        {
            desired = toTarget;
        }
        else if (controller != null && input != null)
        {
            Vector3 moveDir = controller.CameraRelativeDirection(input.Move);
            if (moveDir.sqrMagnitude > 0.01f)
                desired = moveDir.normalized;
        }

        desired.y = 0f;
        if (desired.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(desired.normalized, Vector3.up);
    }

    bool TryFindSoftAimTarget(out Vector3 bestDir)
    {
        bestDir = Vector3.zero;
        Vector3 origin = transform.position;
        int count = Physics.OverlapSphereNonAlloc(origin + Vector3.up * hitHeight, softAimRadius, overlapBuffer, enemyMask, QueryTriggerInteraction.Ignore);
        float bestDist = float.MaxValue;
        float halfAngle = softAimAngle * 0.5f;

        for (int i = 0; i < count; i++)
        {
            var col = overlapBuffer[i];
            if (col == null) continue;
            var damageable = col.GetComponentInParent<IDamageable>();
            if (damageable == null || !damageable.IsAlive) continue;

            Vector3 to = col.transform.position - origin;
            to.y = 0f;
            float dist = to.magnitude;
            if (dist < 0.001f || dist > softAimRadius) continue;
            if (Vector3.Angle(transform.forward, to) > halfAngle) continue;
            if (dist < bestDist)
            {
                bestDist = dist;
                bestDir = to.normalized;
            }
        }
        return bestDist < float.MaxValue;
    }

    // 由 Animation Event 呼叫（揮擊幀）
    public void OnHitFrame()
    {
        if (!isAttacking || hitApplied) return;
        hitApplied = true;
        DoMeleeHit();
    }

    void DoMeleeHit()
    {
        Vector3 center = HitCenter;
        int count = Physics.OverlapSphereNonAlloc(center, hitRadius, overlapBuffer, enemyMask, QueryTriggerInteraction.Ignore);
        float damage = comboDamage != null && comboDamage.Length > 0
            ? comboDamage[Mathf.Clamp(comboIndex, 0, comboDamage.Length - 1)]
            : 10f;
        float knockback = comboIndex == 2 ? thirdHitKnockback : 0f;

        for (int i = 0; i < count; i++)
        {
            var col = overlapBuffer[i];
            if (col == null) continue;
            var damageable = col.GetComponentInParent<IDamageable>();
            if (damageable == null || !damageable.IsAlive) continue;
            // 同一次揮擊每個敵人只結算一次
            if (!hitThisSwing.Add(damageable)) continue;

            Vector3 dir = col.transform.position - transform.position;
            dir.y = 0f;
            dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : transform.forward;
            if (damageable.TakeDamage(damage, dir, knockback, thirdHitKnockbackDuration))
            {
                if (AudioManager.Instance != null) AudioManager.Instance.PlayHit();
                if (HitSparkPool.Instance != null) HitSparkPool.Instance.PlayAt(col.bounds.center);
            }
        }
    }

    // ---- 技能：Q 旋風斬 ----
    void TryCastSkill()
    {
        if (health == null || !health.IsAlive) return;
        if (controller.InputLocked || controller.IsDodging) return;
        if (isSkilling || skillCooldownTimer > 0f) return;
        // 受擊中不可施放（不只檢查 Animator 狀態名稱，避免同幀觸發 Hit 的時序漏洞）
        if (controller.IsHitStunned) return;
        if (animator != null && animator.GetCurrentAnimatorStateInfo(0).IsName("Hit")) return;
        // 連擊判定幀之前不可施放；判定幀之後可施放並取消後搖
        if (isAttacking && !hitApplied) return;
        StartSkill();
    }

    void StartSkill()
    {
        isAttacking = false;
        hitApplied = false;
        comboIndex = 0;
        graceTimer = 0f;
        bufferedAttackTime = -999f;
        hitThisSwing.Clear();

        isSkilling = true;
        skillHitApplied = false;
        skillTimer = 0f;
        skillCooldownTimer = skillCooldown; // 冷卻從施放起算
        controller.MovementLocked = true;

        if (skillVfx != null) skillVfx.Play();
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySkill();
        if (animator != null)
        {
            animator.SetBool("IsSkilling", true);
            animator.SetTrigger("Skill");
        }
    }

    void DoSkillHit()
    {
        Vector3 center = transform.position + Vector3.up * hitHeight;
        int count = Physics.OverlapSphereNonAlloc(center, skillRadius, overlapBuffer, enemyMask, QueryTriggerInteraction.Ignore);
        hitThisSwing.Clear();

        for (int i = 0; i < count; i++)
        {
            var col = overlapBuffer[i];
            if (col == null) continue;
            var damageable = col.GetComponentInParent<IDamageable>();
            if (damageable == null || !damageable.IsAlive) continue;
            if (!hitThisSwing.Add(damageable)) continue;

            Vector3 dir = col.transform.position - transform.position;
            dir.y = 0f;
            dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : transform.forward;
            if (damageable.TakeDamage(skillDamage, dir, skillKnockback, skillKnockbackDuration))
            {
                if (AudioManager.Instance != null) AudioManager.Instance.PlayHit();
                if (HitSparkPool.Instance != null) HitSparkPool.Instance.PlayAt(col.bounds.center);
            }
        }
    }

    void EndSkill()
    {
        isSkilling = false;
        controller.MovementLocked = false;
        if (animator != null)
            animator.SetBool("IsSkilling", false);
    }

    // 閃避取消攻擊後搖（僅判定幀之後）
    public void CancelAttackForDodge()
    {
        if (isAttacking && hitApplied)
            CancelAttack(false);
    }

    // 玩家受擊打斷連擊
    void HandleDamaged()
    {
        if (isSkilling)
        {
            isSkilling = false;
            if (animator != null) animator.SetBool("IsSkilling", false);
        }
        CancelAttack(false);
    }

    void HandleDied()
    {
        if (isSkilling)
        {
            isSkilling = false;
            if (animator != null) animator.SetBool("IsSkilling", false);
        }
        CancelAttack(true);
    }

    void CancelAttack(bool keepMovementLocked)
    {
        isAttacking = false;
        hitApplied = false;
        comboIndex = 0;
        graceTimer = 0f;
        bufferedAttackTime = -999f;
        hitThisSwing.Clear();
        if (controller != null)
            controller.MovementLocked = keepMovementLocked;
    }
}
