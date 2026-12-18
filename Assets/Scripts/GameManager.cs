using System;
using UnityEngine;

public enum GamePhase { Playing, Victory, Defeat }

// 最小版 GameManager：擊殺計數、Victory / Defeat 事件（UI 與重開於步驟 7 接上）
public class GameManager : MonoBehaviour
{
    [SerializeField] PlayerController playerController;
    [SerializeField] Health playerHealth;
    [SerializeField] int totalEnemies = 8;

    public int Kills { get; private set; }
    public int TotalEnemies => totalEnemies;
    public GamePhase Phase { get; private set; } = GamePhase.Playing;
    public bool IsCombatActive => Phase == GamePhase.Playing;

    public event Action<int, int> OnKillsChanged;
    public event Action OnVictory;
    public event Action OnDefeat;

    void Awake()
    {
        if (playerHealth != null)
            playerHealth.OnDied += HandlePlayerDied;
    }

    void OnDestroy()
    {
        if (playerHealth != null)
            playerHealth.OnDied -= HandlePlayerDied;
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
            OnVictory?.Invoke();
        }
    }

    void HandlePlayerDied()
    {
        if (Phase != GamePhase.Playing) return;
        Phase = GamePhase.Defeat;
        if (playerController != null) playerController.InputLocked = true;
        OnDefeat?.Invoke();
    }
}
