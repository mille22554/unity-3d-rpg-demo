using UnityEngine;
using UnityEngine.InputSystem;

// 集中讀取 Input System 的 Player Action Map（Move / Look / Attack / Dodge / Skill / Restart）
public class GameInput : MonoBehaviour
{
    [SerializeField] InputActionAsset actions;

    InputAction moveAction;
    InputAction lookAction;
    InputAction attackAction;
    InputAction dodgeAction;
    InputAction skillAction;
    InputAction restartAction;

    int attackSuppressedFrame = -1;

    // 是否已發生第一次使用者互動（供 WebGL 音效解鎖；不依賴 UNITY_WEBGL 分叉）
    public bool HasUserInteracted { get; private set; }

    void Awake()
    {
        if (actions == null)
        {
            Debug.LogError("[GameInput] InputActionAsset 未指派", this);
            return;
        }
        moveAction = actions.FindAction("Player/Move", true);
        lookAction = actions.FindAction("Player/Look", true);
        attackAction = actions.FindAction("Player/Attack", true);
        dodgeAction = actions.FindAction("Player/Dodge", true);
        skillAction = actions.FindAction("Player/Skill", true);
        restartAction = actions.FindAction("Player/Restart", true);
        Enable();
    }

    void OnDestroy()
    {
        Disable();
    }

    void Update()
    {
        if (HasUserInteracted) return;
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        bool realGesture = (keyboard != null && keyboard.anyKey.wasPressedThisFrame) ||
            (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame));
        if (realGesture)
            HasUserInteracted = true;
#if UNITY_EDITOR
        if (!HasUserInteracted && (editorAnyKeyPressed || editorAttackPressed || editorDodgePressed || editorSkillPressed ||
            editorPausePressed || editorPKeyPressed || editorRestartPressed || editorCursorLockClickPressed))
            HasUserInteracted = true;
#endif
    }

    public void Enable() => actions?.Enable();
    public void Disable() => actions?.Disable();

    // 點擊游標鎖定那一幀不可觸發普攻（相容 Editor 覆寫）
    public void SuppressAttackThisFrame()
    {
        attackSuppressedFrame = Time.frameCount;
    }

    // 編輯器測試用覆寫（不影響正式輸入；僅 UNITY_EDITOR 編進 Editor 測試）
#if UNITY_EDITOR
    [System.NonSerialized] public Vector2 editorMoveOverride;
    [System.NonSerialized] public Vector2 editorLookOverride;
    [System.NonSerialized] public bool editorDodgePressed;
    [System.NonSerialized] public bool editorAttackPressed;
    [System.NonSerialized] public bool editorSkillPressed;
    [System.NonSerialized] public bool editorAnyKeyPressed;
    [System.NonSerialized] public bool editorPausePressed;          // 模擬 Esc
    [System.NonSerialized] public bool editorPKeyPressed;          // 模擬 P
    [System.NonSerialized] public bool editorRestartPressed;
    [System.NonSerialized] public bool editorCursorLockClickPressed; // 模擬未鎖定時點擊畫面重新鎖定
#endif

    public Vector2 Move
    {
        get
        {
#if UNITY_EDITOR
            if (editorMoveOverride != Vector2.zero) return editorMoveOverride;
#endif
            return moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;
        }
    }

    public Vector2 Look
    {
        get
        {
#if UNITY_EDITOR
            if (editorLookOverride != Vector2.zero) return editorLookOverride;
#endif
            return lookAction != null ? lookAction.ReadValue<Vector2>() : Vector2.zero;
        }
    }
    public bool AttackPressed
    {
        get
        {
            if (attackSuppressedFrame == Time.frameCount)
            {
#if UNITY_EDITOR
                if (editorAttackPressed) editorAttackPressed = false;
#endif
                return false;
            }
#if UNITY_EDITOR
            if (editorCursorLockClickPressed)
            {
                // 模擬「點擊畫面鎖定游標」那一幀：同幀模擬普攻也不可觸發
                if (editorAttackPressed) editorAttackPressed = false;
                return false;
            }
            if (editorAttackPressed) { editorAttackPressed = false; HasUserInteracted = true; return true; }
#endif
            // 游標未鎖定時（Esc 解鎖後）左鍵用於重新鎖定，不觸發攻擊
            if (Cursor.lockState != CursorLockMode.Locked) return false;
            if (attackAction != null && attackAction.WasPressedThisFrame())
            {
                HasUserInteracted = true;
                return true;
            }
            return false;
        }
    }
    public bool DodgePressed
    {
        get
        {
#if UNITY_EDITOR
            if (editorDodgePressed) { editorDodgePressed = false; HasUserInteracted = true; return true; }
#endif
            if (dodgeAction != null && dodgeAction.WasPressedThisFrame())
            {
                HasUserInteracted = true;
                return true;
            }
            return false;
        }
    }
    public bool SkillPressed
    {
        get
        {
#if UNITY_EDITOR
            if (editorSkillPressed) { editorSkillPressed = false; HasUserInteracted = true; return true; }
#endif
            if (skillAction != null && skillAction.WasPressedThisFrame())
            {
                HasUserInteracted = true;
                return true;
            }
            return false;
        }
    }
    public bool RestartPressed
    {
        get
        {
#if UNITY_EDITOR
            if (editorRestartPressed) { editorRestartPressed = false; HasUserInteracted = true; return true; }
#endif
            if (restartAction != null && restartAction.WasPressedThisFrame())
            {
                HasUserInteracted = true;
                return true;
            }
            return false;
        }
    }

    // Esc 鍵（供 GameManager 做邊緣觸發暫停／0.25s 保護窗）
    public bool EscapePressedThisFrame
    {
        get
        {
#if UNITY_EDITOR
            if (editorPausePressed) { editorPausePressed = false; HasUserInteracted = true; return true; }
#endif
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                HasUserInteracted = true;
                return true;
            }
            return false;
        }
    }

    // P 鍵（不受 Esc 保護窗影響）
    public bool PKeyPressedThisFrame
    {
        get
        {
#if UNITY_EDITOR
            if (editorPKeyPressed) { editorPKeyPressed = false; HasUserInteracted = true; return true; }
#endif
            if (Keyboard.current != null && Keyboard.current.pKey.wasPressedThisFrame)
            {
                HasUserInteracted = true;
                return true;
            }
            return false;
        }
    }

    // Esc 或 P：暫停／繼續（相容舊呼叫）
    public bool PausePressedThisFrame
    {
        get
        {
#if UNITY_EDITOR
            if (editorPausePressed) { editorPausePressed = false; HasUserInteracted = true; return true; }
            if (editorPKeyPressed) { editorPKeyPressed = false; HasUserInteracted = true; return true; }
#endif
            if (Keyboard.current == null) return false;
            bool pressed = Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.pKey.wasPressedThisFrame;
            if (pressed) HasUserInteracted = true;
            return pressed;
        }
    }

    // Playing 且游標未鎖定時點擊畫面重新鎖定（該次點擊不可觸發普攻）
    public bool LockClickPressedThisFrame
    {
        get
        {
#if UNITY_EDITOR
            if (editorCursorLockClickPressed) { editorCursorLockClickPressed = false; HasUserInteracted = true; return true; }
#endif
            bool pressed = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            if (pressed) HasUserInteracted = true;
            return pressed;
        }
    }

    // 開場鏡頭期間「任意鍵跳過」：鍵盤任一鍵或滑鼠任一鍵
    public bool AnyKeyPressedThisFrame
    {
        get
        {
#if UNITY_EDITOR
            if (editorAnyKeyPressed) { editorAnyKeyPressed = false; HasUserInteracted = true; return true; }
#endif
            bool keyboard = Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame;
            bool mouse = Mouse.current != null &&
                (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame || Mouse.current.middleButton.wasPressedThisFrame);
            if (keyboard || mouse) HasUserInteracted = true;
            return keyboard || mouse;
        }
    }
}
