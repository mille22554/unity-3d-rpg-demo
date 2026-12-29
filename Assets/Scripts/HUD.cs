using TMPro;
using UnityEngine;
using UnityEngine.UI;

// HUD：玩家血條、技能冷卻、擊殺計數、開場提示、Victory / Defeat 結束畫面
public class HUD : MonoBehaviour
{
    [SerializeField] GameManager gameManager;
    [SerializeField] Health playerHealth;
    [SerializeField] PlayerCombat combat;

    [Header("血條")]
    [SerializeField] Image healthFill;
    [SerializeField] TMP_Text healthText;

    [Header("技能")]
    [SerializeField] Image skillCooldownFill;
    [SerializeField] TMP_Text skillCooldownText;

    [Header("計數")]
    [SerializeField] TMP_Text killsText;

    [Header("中央訊息")]
    [SerializeField] GameObject centerMessage;
    [SerializeField] TMP_Text centerMessageText;

    [Header("結束畫面")]
    [SerializeField] GameObject endPanel;
    [SerializeField] TMP_Text endTitleText;
    [SerializeField] TMP_Text endHintText;
    [SerializeField] Button restartButton;

    [Header("暫停選單")]
    [SerializeField] GameObject pausePanel;
    [SerializeField] Button resumeButton;
    [SerializeField] Button pauseRestartButton;

    [SerializeField] string introText =
        "WASD  Move      Mouse  Camera\nLMB  Attack      Shift  Dodge      Q  Skill\nEsc / P  Pause\n\nPress any key to skip";

    GamePhase lastPhase = (GamePhase)(-1);
    int lastSkillTenths = -1;
    string[] tenthsText; // 預先配置冷卻秒數字串（避免每幀字串配置）

    // 提供測試讀取
    public float HealthFillAmount => healthFill != null ? healthFill.fillAmount : -1f;
    public string HealthTextValue => healthText != null ? healthText.text : "";
    public string KillsTextValue => killsText != null ? killsText.text : "";
    public float SkillFillAmount => skillCooldownFill != null ? skillCooldownFill.fillAmount : -1f;
    public string SkillSecondsValue => skillCooldownText != null ? skillCooldownText.text : "";
    public bool EndPanelActive => endPanel != null && endPanel.activeSelf;
    public string EndTitleValue => endTitleText != null ? endTitleText.text : "";
    public bool CenterMessageActive => centerMessage != null && centerMessage.activeSelf;
    public Button RestartButton => restartButton;
    public bool PausePanelActive => pausePanel != null && pausePanel.activeSelf;
    public Button ResumeButton => resumeButton;
    public Button PauseRestartButton => pauseRestartButton;

    bool lastPaused;

    void Start()
    {
        tenthsText = new string[101];
        tenthsText[0] = "";
        for (int i = 1; i < tenthsText.Length; i++) tenthsText[i] = (i / 10f).ToString("0.0");

        if (gameManager != null)
        {
            gameManager.OnKillsChanged += HandleKills;
            gameManager.OnVictory += HandleVictory;
            gameManager.OnDefeat += HandleDefeat;
        }
        if (playerHealth != null)
            playerHealth.OnHealthChanged += HandleHealth;
        if (restartButton != null && gameManager != null)
        {
            restartButton.onClick.AddListener(gameManager.RestartGame);
            restartButton.onClick.AddListener(PlayUiClick);
        }
        if (resumeButton != null && gameManager != null)
        {
            resumeButton.onClick.AddListener(gameManager.ResumeGame);
            resumeButton.onClick.AddListener(PlayUiClick);
        }
        if (pauseRestartButton != null && gameManager != null)
        {
            pauseRestartButton.onClick.AddListener(gameManager.RestartGame);
            pauseRestartButton.onClick.AddListener(PlayUiClick);
        }

        // 訂閱後主動讀取目前血量（不寫死初始值；max<=0 時 fill=0）
        if (playerHealth != null)
            ApplyHealth(playerHealth.CurrentHealth, playerHealth.MaxHealth);
        else
            ApplyHealth(0f, 0f);
        if (gameManager != null)
            HandleKills(gameManager.Kills, gameManager.TotalEnemies);
        ApplyPhase();
    }

    void OnDestroy()
    {
        if (gameManager != null)
        {
            gameManager.OnKillsChanged -= HandleKills;
            gameManager.OnVictory -= HandleVictory;
            gameManager.OnDefeat -= HandleDefeat;
        }
        if (playerHealth != null)
            playerHealth.OnHealthChanged -= HandleHealth;
        if (restartButton != null && gameManager != null)
        {
            restartButton.onClick.RemoveListener(gameManager.RestartGame);
            restartButton.onClick.RemoveListener(PlayUiClick);
        }
        if (resumeButton != null && gameManager != null)
        {
            resumeButton.onClick.RemoveListener(gameManager.ResumeGame);
            resumeButton.onClick.RemoveListener(PlayUiClick);
        }
        if (pauseRestartButton != null && gameManager != null)
        {
            pauseRestartButton.onClick.RemoveListener(gameManager.RestartGame);
            pauseRestartButton.onClick.RemoveListener(PlayUiClick);
        }
    }

    void PlayUiClick()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlayUiClick();
    }

    void Update()
    {
        if (gameManager != null && gameManager.Phase != lastPhase)
            ApplyPhase();

        if (gameManager != null && gameManager.IsPaused != lastPaused)
        {
            lastPaused = gameManager.IsPaused;
            if (pausePanel != null) pausePanel.SetActive(lastPaused);
        }

        // 技能冷卻 fill 與秒數
        if (combat != null)
        {
            float remaining = combat.SkillCooldownRemaining;
            float total = combat.SkillCooldownTotal;
            float fill = total > 0f ? Mathf.Clamp01(remaining / total) : 0f;
            if (skillCooldownFill != null) skillCooldownFill.fillAmount = fill;
            if (skillCooldownText != null)
            {
                int tenths = remaining > 0.05f ? Mathf.Clamp(Mathf.CeilToInt(remaining * 10f), 0, tenthsText.Length - 1) : 0;
                if (tenths != lastSkillTenths)
                {
                    lastSkillTenths = tenths;
                    skillCooldownText.text = tenthsText[tenths];
                }
            }
        }
    }

    void ApplyPhase()
    {
        if (gameManager == null) return;
        lastPhase = gameManager.Phase;

        if (centerMessage != null)
            centerMessage.SetActive(lastPhase == GamePhase.Intro);
        if (centerMessageText != null && lastPhase == GamePhase.Intro)
            centerMessageText.text = introText;

        if (endPanel != null && lastPhase == GamePhase.Intro)
            endPanel.SetActive(false);
    }

    void HandleHealth(float current, float max)
    {
        ApplyHealth(current, max);
    }

    void ApplyHealth(float current, float max)
    {
        if (healthFill != null)
            healthFill.fillAmount = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        if (healthText != null)
            healthText.text = Mathf.CeilToInt(current) + " / " + Mathf.CeilToInt(max);
    }

    void HandleKills(int kills, int total)
    {
        if (killsText != null)
            killsText.text = "Kills " + kills + "/" + total;
    }

    void HandleVictory()
    {
        ShowEnd("VICTORY");
    }

    void HandleDefeat()
    {
        ShowEnd("DEFEAT");
    }

    void ShowEnd(string title)
    {
        if (endTitleText != null) endTitleText.text = title;
        if (endHintText != null) endHintText.text = "Press R or click Restart";
        if (endPanel != null) endPanel.SetActive(true);
    }
}
