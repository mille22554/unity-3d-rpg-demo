using UnityEngine;

// 命中粒子池：4 個 ParticleSystem 輪替，橙黃色小爆發 0.3 秒（不 Instantiate）
public class HitSparkPool : MonoBehaviour
{
    [SerializeField] ParticleSystem[] systems;
    int next;

    public static HitSparkPool Instance { get; private set; }
    public int NextIndex => next;
    public ParticleSystem[] Systems => systems;

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void PlayAt(Vector3 position)
    {
        if (systems == null || systems.Length == 0) return;
        var ps = systems[next];
        next = (next + 1) % systems.Length;
        if (ps == null) return;
        ps.transform.position = position;
        ps.Clear(true);
        ps.Play(true);
    }
}
