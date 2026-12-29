using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GamePhase { Intro, Playing, Victory, Defeat }

// 流程控制：開場 → 戰鬥 → Victory / Defeat → 重開；游標鎖定；擊殺計數
public class GameManager : MonoBehaviour
{
    const float EscapeToggleGuardSeconds = 0.25f;

    [SerializeField] PlayerController playerController;
    [SerializeField] Health playerHealth;
    [SerializeField] GameInput input;
    [SerializeField] ThirdPersonCamera thirdPersonCamera;
    [SerializeField] int totalEnemies = 8;

    bool _wasCursorLocked;
    float _lastAutoPauseUnscaledTime = float.NegativeInfinity;

    public int Kills { get; private set; }
    public int TotalEnemies => totalEnemies;
    public GamePhase Phase { get; private set; } = GamePhase.Intro;
    public bool IsCombatActive => Phase == GamePhase.Playing;
    public bool IsPaused { get; private set; }
    public bool CursorLocked { get; private set; }

    public event Action<int, int> OnKillsChanged;
    public event Action OnVictory;
    public event Action OnDefeat;

    void Awake()
    {
        Phase = GamePhase.Intro;
        Time.timeScale = 1f;
        if (playerController != null) playerController.InputLocked = true;
        UnlockCursor();
        if (playerHealth != null) playerHealth.OnDied += HandlePlayerDied;
    }

    void OnDestroy()
    {
        if (playerHealth != null) playerHealth.OnDied -= HandlePlayerDied;
    }

    // 開場鏡頭結束或被任意鍵跳過時呼叫
    public void BeginPlaying()
    {
        if (Phase != GamePhase.Intro) return;
        Phase = GamePhase.Playing;
        if (playerController != null) playerController.InputLocked = false;
        LockCursor();
    }

    void Update()
    {
        if (input == null) return;
        float unscaledNow = Time.unscaledTime;

        // 每幀讀取（消耗）暫停與重新鎖定輸入
        bool escPressed = input.EscapePressedThisFrame;
        bool pPressed = input.PKeyPressedThisFrame;
        bool lockClick = input.LockClickPressedThisFrame;

        bool cursorLockedNow = Cursor.lockState == CursorLockMode.Locked;
        // 僅「上幀 Locked → 本幀未鎖定」才視為 Pointer Lock 遺失（避免每幀 level-trigger 死迴圈）
        bool lockLostEdge = _wasCursorLocked && !cursorLockedNow;

        if (Phase == GamePhase.Playing)
        {
            // Esc 解除 Pointer Lock 同步暫停（edge-triggered），並記錄時間供 0.25s 保護窗使用
            if (lockLostEdge && !IsPaused)
            {
                PauseGame();
                _lastAutoPauseUnscaledTime = unscaledNow;
                cursorLockedNow = Cursor.lockState == CursorLockMode.Locked;
            }

            // Playing 且游標未鎖定時，點擊畫面重新鎖定；該次點擊在 LockCursor 內抑制普攻
            if (!IsPaused && !cursorLockedNow && lockClick)
            {
                LockCursor();
                cursorLockedNow = true;
            }

            if (IsPaused)
            {
                // P 鍵與 Resume 按鈕不受保護窗影響；僅 Esc toggle 在自動暫停後 0.25s 內忽略
                if (pPressed)
                    ResumeGame();
                else if (escPressed && unscaledNow - _lastAutoPauseUnscaledTime >= EscapeToggleGuardSeconds)
                    ResumeGame();
            }
            else
            {
                if (pPressed)
                    PauseGame();
                else if (escPressed && unscaledNow - _lastAutoPauseUnscaledTime >= EscapeToggleGuardSeconds)
                    PauseGame();
            }
        }
        else if (Phase == GamePhase.Victory || Phase == GamePhase.Defeat)
        {
            if (input.RestartPressed)
                RestartGame();
        }

        _wasCursorLocked = Cursor.lockState == CursorLockMode.Locked;
    }

    public void PauseGame()
    {
        if (Phase != GamePhase.Playing || IsPaused) return;
        IsPaused = true;
        Time.timeScale = 0f;
        if (playerController != null) playerController.InputLocked = true;
        UnlockCursor();
    }

    public void ResumeGame()
    {
        if (!IsPaused) return;
        IsPaused = false;
        Time.timeScale = 1f;
        if (Phase == GamePhase.Playing && playerController != null) playerController.InputLocked = false;
        LockCursor();
    }

    public void LockCursor()
    {
        CursorLocked = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        if (thirdPersonCamera != null) thirdPersonCamera.SetControlEnabled(true);
        // 點擊鎖定游標那一幀不可觸發普攻（也涵蓋跳過開場與 Resume 的點擊）
        if (input != null) input.SuppressAttackThisFrame();
    }

    public void UnlockCursor()
    {
        CursorLocked = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (thirdPersonCamera != null) thirdPersonCamera.SetControlEnabled(false);
    }

    public void AddKill()
    {
        if (Phase != GamePhase.Playing) return;
        Kills++;
        OnKillsChanged?.Invoke(Kills, totalEnemies);
        if (Kills >= totalEnemies)
        {
            Phase = GamePhase.Victory;
            IsPaused = false;
            Time.timeScale = 1f;
            if (playerController != null) playerController.InputLocked = true;
            UnlockCursor();
            OnVictory?.Invoke();
        }
    }

    void HandlePlayerDied()
    {
        if (Phase != GamePhase.Playing) return;
        Phase = GamePhase.Defeat;
        IsPaused = false;
        Time.timeScale = 1f;
        if (playerController != null) playerController.InputLocked = true;
        UnlockCursor();
        OnDefeat?.Invoke();
    }

    // 重開：整場景重載（全專案無 DontDestroyOnLoad，所有狀態自動重置）
    public void RestartGame()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
