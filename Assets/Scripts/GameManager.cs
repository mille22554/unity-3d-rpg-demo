using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GamePhase { Intro, Playing, Victory, Defeat }

// 流程控制：開場 → 戰鬥 → Victory / Defeat → 重開；游標鎖定；擊殺計數
public class GameManager : MonoBehaviour
{
    [SerializeField] PlayerController playerController;
    [SerializeField] Health playerHealth;
    [SerializeField] GameInput input;
    [SerializeField] ThirdPersonCamera thirdPersonCamera;
    [SerializeField] int totalEnemies = 8;

    public int Kills { get; private set; }
    public int TotalEnemies => totalEnemies;
    public GamePhase Phase { get; private set; } = GamePhase.Intro;
    public bool IsCombatActive => Phase == GamePhase.Playing;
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

        if (Phase == GamePhase.Playing)
        {
            if (input.EscapePressedThisFrame)
                UnlockCursor();
            else if (!CursorLocked && input.LeftClickPressedThisFrame)
                LockCursor();
        }
        else if (Phase == GamePhase.Victory || Phase == GamePhase.Defeat)
        {
            if (input.RestartPressed)
                RestartGame();
        }
    }

    public void LockCursor()
    {
        CursorLocked = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        if (thirdPersonCamera != null) thirdPersonCamera.SetControlEnabled(true);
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
            if (playerController != null) playerController.InputLocked = true;
            UnlockCursor();
            OnVictory?.Invoke();
        }
    }

    void HandlePlayerDied()
    {
        if (Phase != GamePhase.Playing) return;
        Phase = GamePhase.Defeat;
        if (playerController != null) playerController.InputLocked = true;
        UnlockCursor();
        OnDefeat?.Invoke();
    }

    // 重開：整場景重載（全專案無 DontDestroyOnLoad，所有狀態自動重置）
    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
