using System.Collections.Generic;
using UnityEngine;

// 玩家戰鬥：三連擊狀態、輸入緩衝、軟性索敵、命中判定、技能冷卻（技能邏輯於步驟 5 接上）
// 數值來自 PlayerData（ScriptableObject，唯讀）；執行期狀態留在此元件
public class PlayerCombat : MonoBehaviour
{
    [Header("資料")]
    [SerializeField] PlayerData data;

    [Header("參照")]
    [SerializeField] GameInput input;
    [SerializeField] PlayerController controller;
    [SerializeField] Animator animator;
    [SerializeField] Health health;
    [SerializeField] LayerMask enemyMask;
    [SerializeField] Transform cameraTransform;

    [Header("動畫與特效")]
    [SerializeField] AnimationClip[] attackClips = new AnimationClip[3];
    [SerializeField] ParticleSystem skillVfx;
    [SerializeField] Unity.Cinemachine.CinemachineImpulseSource impulseSource;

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
    public float SkillCooldownTotal => data != null ? data.skillCooldown : 0f;
    public bool IsSkillReady => skillCooldownTimer <= 0f;
    // 揮擊判定幀之後才允許用閃避／技能取消後搖
    public bool CanDodgeCancel => isAttacking && hitApplied;
    public Vector3 HitCenter => data != null
        ? transform.position + Vector3.up * data.hitHeight + transform.forward * data.hitForwardOffset
        : transform.position;

    void Awake()
    {
        if (data == null)
        {
            Debug.LogError($"[PlayerCombat] {name} 缺少 PlayerData 參照", this);
            enabled = false;
            return;
        }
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
        if (data == null) return;
        float dt = Time.deltaTime;
        if (skillCooldownTimer > 0f) skillCooldownTimer -= dt;

        if (input == null || health == null) return;

        if (input.SkillPressed)
            TryCastSkill();

        if (isSkilling)
        {
            skillTimer += dt;
            // 施放後延遲單次範圍結算 + 鏡頭震動
            if (!skillHitApplied && skillTimer >= data.skillDelay)
            {
                skillHitApplied = true;
                DoSkillHit();
                if (impulseSource != null)
                    impulseSource.GenerateImpulseWithForce(data.skillImpulseForce);
            }
            if (skillTimer >= data.skillMovementLockTime)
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
                charController.Move(transform.forward * (data.stepDistance / segmentDuration * dt));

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
        if (Time.time - bufferedAttackTime > data.inputBufferTime) return;
        if (controller.InputLocked || controller.IsDodging || !health.IsAlive) return;

        // 寬限期內接續下一段，否則從第一段開始
        int nextIndex = graceTimer > 0f ? (comboIndex + 1) % 3 : 0;
        StartAttack(nextIndex);
    }

    void EndSegment()
    {
        // 上一段結束前緩衝時間內有按鍵 → 直接接下一段
        if (Time.time - bufferedAttackTime <= data.inputBufferTime)
        {
            StartAttack((comboIndex + 1) % 3);
            return;
        }
        isAttacking = false;
        controller.MovementLocked = false;
        graceTimer = data.comboResetGrace;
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
            ? attackClips[index].length / data.attackSpeed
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

    // 軟性索敵半徑/角度內最近的敵人 → 面向它；否則面向輸入方向或維持原朝向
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
        int count = Physics.OverlapSphereNonAlloc(origin + Vector3.up * data.hitHeight, data.softAimRadius, overlapBuffer, enemyMask, QueryTriggerInteraction.Ignore);
        float bestDist = float.MaxValue;
        float halfAngle = data.softAimAngle * 0.5f;

        for (int i = 0; i < count; i++)
        {
            var col = overlapBuffer[i];
            if (col == null) continue;
            var damageable = col.GetComponentInParent<IDamageable>();
            if (damageable == null || !damageable.IsAlive) continue;

            Vector3 to = col.transform.position - origin;
            to.y = 0f;
            float dist = to.magnitude;
            if (dist < 0.001f || dist > data.softAimRadius) continue;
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
        if (data == null) return;
        Vector3 center = HitCenter;
        int count = Physics.OverlapSphereNonAlloc(center, data.hitRadius, overlapBuffer, enemyMask, QueryTriggerInteraction.Ignore);
        float damage = data.comboDamages != null && data.comboDamages.Length > 0
            ? data.comboDamages[Mathf.Clamp(comboIndex, 0, data.comboDamages.Length - 1)]
            : 0f;
        float knockback = comboIndex == 2 ? data.thirdHitKnockbackForce : 0f;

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
            if (damageable.TakeDamage(damage, dir, knockback, data.thirdHitKnockbackDuration))
            {
                if (AudioManager.Instance != null) AudioManager.Instance.PlayHit();
                if (HitSparkPool.Instance != null) HitSparkPool.Instance.PlayAt(col.bounds.center);
            }
        }
    }

    // ---- 技能：Q 旋風斬 ----
    void TryCastSkill()
    {
        if (data == null || health == null || !health.IsAlive) return;
        if (controller.InputLocked || controller.IsDodging) return;
        if (isSkilling || skillCooldownTimer > 0f) return;
        // 受擊中（hitStun 期間）不可施放；不使用 Animator 狀態名稱判定（避免動畫狀態時序誤擋）
        if (controller.IsHitStunned) return;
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
        skillCooldownTimer = data.skillCooldown; // 冷卻從施放起算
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
        Vector3 center = transform.position + Vector3.up * data.hitHeight;
        int count = Physics.OverlapSphereNonAlloc(center, data.skillRadius, overlapBuffer, enemyMask, QueryTriggerInteraction.Ignore);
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
            if (damageable.TakeDamage(data.skillDamage, dir, data.skillKnockbackForce, data.skillKnockbackDuration))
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
