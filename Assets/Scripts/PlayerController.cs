using UnityEngine;

// 玩家移動、轉向、閃避（CharacterController 驅動，Root Motion 關閉）
// 數值來自 PlayerData（ScriptableObject，唯讀）；執行期狀態留在此元件
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("資料")]
    [SerializeField] PlayerData data;

    [Header("物理")]
    [SerializeField] float gravity = -20f;

    [Header("參照")]
    [SerializeField] GameInput input;
    [SerializeField] Transform cameraTransform;
    [SerializeField] Animator animator;
    [SerializeField] Health health;
    [SerializeField] PlayerCombat combat;
    [SerializeField] HitFlash hitFlash;

    CharacterController controller;
    float dodgeTimer;
    float dodgeCooldownTimer;
    float hitStunTimer;
    Vector3 dodgeDir;
    float verticalVelocity;

    // 由 GameManager / 開場鏡頭鎖整體輸入
    public bool InputLocked { get; set; }
    // 由 PlayerCombat 在攻擊、技能期間鎖移動
    public bool MovementLocked { get; set; }
    public bool IsDodging { get; private set; }
    public bool IsHitStunned => hitStunTimer > 0f;
    // 閃避全程無敵幀
    public bool IsInvulnerable => IsDodging;
    // 連續判定幀之後允許用閃避取消後搖
    public bool IsDodgeReady => !IsDodging && dodgeCooldownTimer <= 0f && !InputLocked
        && (!MovementLocked || (combat != null && combat.CanDodgeCancel));
    public float DodgeCooldownRemaining => dodgeCooldownTimer;
    public Vector3 PlanarVelocity { get; private set; }
    public float CurrentSpeed => PlanarVelocity.magnitude;
    public Health Health => health;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (data == null)
        {
            Debug.LogError($"[PlayerController] {name} 缺少 PlayerData 參照", this);
            enabled = false;
            return;
        }
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;
        if (health != null)
        {
            health.Initialize(data.maxHealth);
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
        if (hitStunTimer > 0f) hitStunTimer -= dt;

        // 冷卻只在閃避結束後倒數
        if (!IsDodging && dodgeCooldownTimer > 0f)
            dodgeCooldownTimer -= dt;

        if (!IsDodging && !InputLocked && input != null && input.DodgePressed && IsDodgeReady)
            StartDodge();

        if (IsDodging)
            TickDodge(dt);
        else
            TickMove(dt);

        // 重力（競技場平坦，僅確保貼地）
        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;
        else
            verticalVelocity += gravity * dt;

        Vector3 motion = PlanarVelocity * dt + Vector3.up * (verticalVelocity * dt);
        controller.Move(motion);

        if (animator != null)
            animator.SetFloat("Speed", InputLocked ? 0f : CurrentSpeed);
    }

    void TickMove(float dt)
    {
        if (MovementLocked || InputLocked || input == null)
        {
            PlanarVelocity = Vector3.zero;
            return;
        }

        Vector2 raw = input.Move;
        Vector3 dir = CameraRelativeDirection(raw);
        PlanarVelocity = dir * data.moveSpeed;

        if (dir.sqrMagnitude > 0.0001f)
            transform.rotation = RotateToward(transform.rotation, dir, dt);
    }

    void TickDodge(float dt)
    {
        dodgeTimer -= dt;
        PlanarVelocity = dodgeDir * data.dodgeSpeed;
        // 閃避期間不轉向，讓四方向動畫（前後左右）依原本朝向播放

        if (dodgeTimer <= 0f)
        {
            IsDodging = false;
            PlanarVelocity = Vector3.zero;
            dodgeCooldownTimer = data.dodgeCooldown;
            if (health != null) health.Invulnerable = false;
        }
    }

    void StartDodge()
    {
        // 攻擊判定幀之後：閃避可取消攻擊後搖
        if (combat != null) combat.CancelAttackForDodge();

        Vector3 dir = CameraRelativeDirection(input.Move);
        if (dir.sqrMagnitude < 0.01f)
            dir = transform.forward;
        dodgeDir = dir.normalized;
        IsDodging = true;
        dodgeTimer = data.dodgeDuration;
        if (health != null) health.Invulnerable = true;

        if (animator != null)
        {
            animator.SetInteger("DodgeDir", ComputeDodgeDirIndex(dodgeDir));
            animator.SetTrigger("Dodge");
        }
    }

    // 相對角色朝向選動畫：0=前 1=後 2=左 3=右
    int ComputeDodgeDirIndex(Vector3 worldDir)
    {
        Vector3 local = transform.InverseTransformDirection(worldDir);
        if (Mathf.Abs(local.z) >= Mathf.Abs(local.x))
            return local.z >= 0f ? 0 : 1;
        return local.x >= 0f ? 3 : 2;
    }

    // 將輸入向量轉成相機相對的世界方向（XZ 平面），供技能與軟性索敵使用
    public Vector3 CameraRelativeDirection(Vector2 raw)
    {
        if (raw.sqrMagnitude < 0.0001f) return Vector3.zero;

        Vector3 forward = Vector3.forward;
        Vector3 right = Vector3.right;
        if (cameraTransform != null)
        {
            forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up);
            right = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up);
            if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
            forward.Normalize();
            right.Normalize();
        }
        Vector3 dir = forward * raw.y + right * raw.x;
        return dir.sqrMagnitude > 1f ? dir.normalized : dir;
    }

    Quaternion RotateToward(Quaternion current, Vector3 dir, float dt)
    {
        Quaternion target = Quaternion.LookRotation(dir, Vector3.up);
        return Quaternion.RotateTowards(current, target, data.turnSpeed * dt);
    }

    void HandleDamaged()
    {
        if (data == null) return;
        if (health.IsAlive)
            hitStunTimer = data.hitStunTime;
        if (hitFlash != null && health.IsAlive)
            hitFlash.FlashWhite(0.08f);
        if (animator != null && health.IsAlive)
            animator.SetTrigger("Hit");
    }

    void HandleDied()
    {
        hitStunTimer = 0f;
        InputLocked = true;
        MovementLocked = true;
        PlanarVelocity = Vector3.zero;
        IsDodging = false;
        if (animator != null)
        {
            animator.SetFloat("Speed", 0f);
            animator.SetTrigger("Dead");
        }
    }

    public void Teleport(Vector3 position)
    {
        controller.enabled = false;
        transform.position = position;
        controller.enabled = true;
    }
}
