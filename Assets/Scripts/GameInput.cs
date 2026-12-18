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

    public void Enable() => actions?.Enable();
    public void Disable() => actions?.Disable();

    // 編輯器測試用覆寫（不影響正式輸入；僅 UNITY_EDITOR 編進 Editor 測試）
#if UNITY_EDITOR
    [System.NonSerialized] public Vector2 editorMoveOverride;
    [System.NonSerialized] public Vector2 editorLookOverride;
    [System.NonSerialized] public bool editorDodgePressed;
    [System.NonSerialized] public bool editorAttackPressed;
    [System.NonSerialized] public bool editorSkillPressed;
    [System.NonSerialized] public bool editorAnyKeyPressed;
    [System.NonSerialized] public bool editorEscapePressed;
    [System.NonSerialized] public bool editorClickPressed;
    [System.NonSerialized] public bool editorRestartPressed;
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
#if UNITY_EDITOR
            if (editorAttackPressed) { editorAttackPressed = false; return true; }
#endif
            // 游標未鎖定時（Esc 解鎖後）左鍵用於重新鎖定，不觸發攻擊
            if (Cursor.lockState != CursorLockMode.Locked) return false;
            return attackAction != null && attackAction.WasPressedThisFrame();
        }
    }
    public bool DodgePressed
    {
        get
        {
#if UNITY_EDITOR
            if (editorDodgePressed) { editorDodgePressed = false; return true; }
#endif
            return dodgeAction != null && dodgeAction.WasPressedThisFrame();
        }
    }
    public bool SkillPressed
    {
        get
        {
#if UNITY_EDITOR
            if (editorSkillPressed) { editorSkillPressed = false; return true; }
#endif
            return skillAction != null && skillAction.WasPressedThisFrame();
        }
    }
    public bool RestartPressed
    {
        get
        {
#if UNITY_EDITOR
            if (editorRestartPressed) { editorRestartPressed = false; return true; }
#endif
            return restartAction != null && restartAction.WasPressedThisFrame();
        }
    }

    // Esc 解鎖游標
    public bool EscapePressedThisFrame
    {
        get
        {
#if UNITY_EDITOR
            if (editorEscapePressed) { editorEscapePressed = false; return true; }
#endif
            return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        }
    }

    // 解鎖狀態下點擊畫面重新鎖定
    public bool LeftClickPressedThisFrame
    {
        get
        {
#if UNITY_EDITOR
            if (editorClickPressed) { editorClickPressed = false; return true; }
#endif
            return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        }
    }

    // 開場鏡頭期間「任意鍵跳過」：鍵盤任一鍵或滑鼠任一鍵
    public bool AnyKeyPressedThisFrame
    {
        get
        {
#if UNITY_EDITOR
            if (editorAnyKeyPressed) { editorAnyKeyPressed = false; return true; }
#endif
            bool keyboard = Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame;
            bool mouse = Mouse.current != null &&
                (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame || Mouse.current.middleButton.wasPressedThisFrame);
            return keyboard || mouse;
        }
    }
}
