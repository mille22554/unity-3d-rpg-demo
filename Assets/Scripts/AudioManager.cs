using System;
using UnityEngine;
using UnityEngine.InputSystem;

// 音效管理：8 個 AudioSource 池 + PlayOneShot（戰鬥中不 Instantiate），音量與音高範圍 Inspector 可調
public class AudioManager : MonoBehaviour
{
    [Serializable]
    public class SoundGroup
    {
        public AudioClip[] clips;
        public float volume = 0.8f;
        public float pitchMin = 0.95f;
        public float pitchMax = 1.05f;
    }

    [SerializeField] AudioSource[] sources;
    [SerializeField] SoundGroup swing;
    [SerializeField] SoundGroup hit;
    [SerializeField] SoundGroup playerHurt;
    [SerializeField] SoundGroup playerHurtLayer; // 與 playerHurt 同時播放的疊加層（punch）
    [SerializeField] SoundGroup enemyDeath;
    [SerializeField] SoundGroup skill;
    [SerializeField] SoundGroup victory;
    [SerializeField] SoundGroup defeat;
    [SerializeField] SoundGroup uiClick;

    [SerializeField] Health playerHealth;
    [SerializeField] GameManager gameManager;

    int nextSource;
    GameInput input;
    bool audioUnlocked;
    public static AudioManager Instance { get; private set; }
    public int LastSourceIndex { get; private set; } = -1;
    public string LastGroupPlayed { get; private set; } = "";
    public int TotalPlays { get; private set; }
    public int SourceCount => sources != null ? sources.Length : 0;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        input = playerHealth != null ? playerHealth.GetComponent<GameInput>() : null;
        if (playerHealth != null) playerHealth.OnDamaged += HandlePlayerDamaged;
        if (gameManager != null)
        {
            gameManager.OnVictory += HandleVictory;
            gameManager.OnDefeat += HandleDefeat;
        }
    }

    void Update()
    {
        // 第一次使用者互動後才解鎖音效，避免 WebGL autoplay 警告洗版
        if (!audioUnlocked && HasUserGestureNow()) audioUnlocked = true;
    }

    bool HasUserGestureNow()
    {
        if (input != null && input.HasUserInteracted) return true;
        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.anyKey.wasPressedThisFrame) return true;
        var mouse = Mouse.current;
        if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame)) return true;
        return false;
    }

    void OnDestroy()
    {
        if (playerHealth != null) playerHealth.OnDamaged -= HandlePlayerDamaged;
        if (gameManager != null)
        {
            gameManager.OnVictory -= HandleVictory;
            gameManager.OnDefeat -= HandleDefeat;
        }
        if (Instance == this) Instance = null;
    }

    void HandlePlayerDamaged()
    {
        // 玩家受擊：armor-hit（主）＋ punch（疊加層）同時播
        Play(playerHurtLayer, "playerHurt");
        Play(playerHurt, "playerHurt");
    }
    void HandleVictory() => Play(victory, "victory");
    void HandleDefeat() => Play(defeat, "defeat");

    public void PlaySwing() => Play(swing, "swing");
    public void PlayHit() => Play(hit, "hit");
    public void PlaySkill() => Play(skill, "skill");
    public void PlayEnemyDeath() => Play(enemyDeath, "enemyDeath");
    public void PlayUiClick() => Play(uiClick, "uiClick");

    void Play(SoundGroup group, string groupName)
    {
        if (!audioUnlocked)
        {
            if (HasUserGestureNow()) audioUnlocked = true;
            else return; // 首次互動前不播放，避免 WebGL autoplay Console 洗版
        }
        if (group == null || group.clips == null || group.clips.Length == 0 || sources == null || sources.Length == 0) return;
        var clip = group.clips[UnityEngine.Random.Range(0, group.clips.Length)];
        if (clip == null) return;

        var src = GetSource();
        if (src == null) return;
        src.pitch = UnityEngine.Random.Range(group.pitchMin, group.pitchMax);
        src.PlayOneShot(clip, group.volume);
        LastGroupPlayed = groupName;
        TotalPlays++;
    }

    AudioSource GetSource()
    {
        // 優先找閒置中的 source，否則輪替覆蓋
        for (int i = 0; i < sources.Length; i++)
        {
            int idx = (nextSource + i) % sources.Length;
            if (sources[idx] != null && !sources[idx].isPlaying)
            {
                nextSource = (idx + 1) % sources.Length;
                LastSourceIndex = idx;
                return sources[idx];
            }
        }
        LastSourceIndex = nextSource;
        var s = sources[nextSource];
        nextSource = (nextSource + 1) % sources.Length;
        return s;
    }
}
