using UnityEngine;

// 玩家移動、轉向、閃避（CharacterController 驅動，Root Motion 關閉）
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("移動")]
    [SerializeField] float moveSpeed = 5.5f;
    [SerializeField] float turnSpeedDegPerSec = 720f;
    [SerializeField] float gravity = -20f;

    [Header("閃避")]
    [SerializeField] float dodgeSpeed = 12f;
    [SerializeField] float dodgeDuration = 0.35f;
    [SerializeField] float dodgeCooldown = 0.8f;   // 閃避結束後起算

    [Header("參照")]
    [SerializeField] GameInput input;
    [SerializeField] Transform cameraTransform;

    CharacterController controller;
    float dodgeTimer;
    float dodgeCooldownTimer;
    Vector3 dodgeDir;
    float verticalVelocity;

    // 由 GameManager / 開場鏡頭鎖整體輸入
    public bool InputLocked { get; set; }
    // 由 PlayerCombat 在攻擊、技能期間鎖移動
    public bool MovementLocked { get; set; }
    public bool IsDodging { get; private set; }
    // 閃避全程無敵幀
    public bool IsInvulnerable => IsDodging;
    public bool IsDodgeReady => !IsDodging && dodgeCooldownTimer <= 0f && !MovementLocked && !InputLocked;
    public Vector3 PlanarVelocity { get; private set; }
    public float CurrentSpeed => PlanarVelocity.magnitude;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;
    }

    void Update()
    {
        float dt = Time.deltaTime;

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
        PlanarVelocity = dir * moveSpeed;

        if (dir.sqrMagnitude > 0.0001f)
            transform.rotation = RotateToward(transform.rotation, dir, dt);
    }

    void TickDodge(float dt)
    {
        dodgeTimer -= dt;
        PlanarVelocity = dodgeDir * dodgeSpeed;
        transform.rotation = RotateToward(transform.rotation, dodgeDir, dt);

        if (dodgeTimer <= 0f)
        {
            IsDodging = false;
            PlanarVelocity = Vector3.zero;
            dodgeCooldownTimer = dodgeCooldown;
        }
    }

    void StartDodge()
    {
        Vector3 dir = CameraRelativeDirection(input.Move);
        if (dir.sqrMagnitude < 0.01f)
            dir = transform.forward;
        dodgeDir = dir.normalized;
        IsDodging = true;
        dodgeTimer = dodgeDuration;
        // 讓角色立刻面向閃避方向
        transform.rotation = Quaternion.LookRotation(dodgeDir, Vector3.up);
    }

    // 將輸入向量轉成相機相對的世界方向（XZ 平面）
    Vector3 CameraRelativeDirection(Vector2 raw)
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
        return Quaternion.RotateTowards(current, target, turnSpeedDegPerSec * dt);
    }

    // 重開場景時用不到，但保留給外部讀取（例如擊退、技能位移）
    public void Teleport(Vector3 position)
    {
        controller.enabled = false;
        transform.position = position;
        controller.enabled = true;
    }
}
