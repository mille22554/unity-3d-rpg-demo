using UnityEngine;

// 以 MaterialPropertyBlock 控制發光（前搖閃爍 / 受擊閃白），不複製材質。
// 閃白期間覆蓋任何持續發光（如 Windup 脈動）；閃白結束回到目前持續發光值，不殘留。
public class HitFlash : MonoBehaviour
{
    [SerializeField] Renderer[] renderers;
    static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
    MaterialPropertyBlock block;

    Color baseEmission = Color.black;
    Color flashColor = Color.white;
    float flashTimer;
    bool flashing;

    public bool IsFlashing => flashing;
    public Color CurrentBaseEmission => baseEmission;

    void Awake()
    {
        CollectRenderers();
        block = new MaterialPropertyBlock();
    }

    void CollectRenderers()
    {
        if (renderers != null && renderers.Length > 0) return;
        var all = GetComponentsInChildren<Renderer>(true);
        var list = new System.Collections.Generic.List<Renderer>();
        foreach (var r in all)
        {
            if (r == null) continue;
            // 只取網格類 Renderer（排除 ParticleSystemRenderer 等）
            if (r is MeshRenderer || r is SkinnedMeshRenderer) list.Add(r);
        }
        renderers = list.ToArray();
    }

    void EnsureInit()
    {
        if (block == null) block = new MaterialPropertyBlock();
        if (renderers == null || renderers.Length == 0) CollectRenderers();
    }

    // 設定持續發光（例如 Windup 脈動）；閃白期間不覆蓋
    public void SetEmission(Color color)
    {
        baseEmission = color;
        if (!flashing) Apply(color);
    }

    // 閃白（預設 0.08 秒），期間覆蓋持續發光
    public void Flash(Color color, float duration = 0.08f)
    {
        flashColor = color;
        flashTimer = duration;
        flashing = true;
        Apply(color);
    }

    public void FlashWhite(float duration = 0.08f)
    {
        Flash(new Color(1.35f, 1.35f, 1.35f, 1f), duration);
    }

    // 清除持續發光與閃白（物件池重用時）
    public void Clear()
    {
        baseEmission = Color.black;
        flashing = false;
        flashTimer = 0f;
        Apply(Color.black);
    }

    void Update()
    {
        if (!flashing) return;
        flashTimer -= Time.deltaTime;
        if (flashTimer <= 0f)
        {
            flashing = false;
            flashTimer = 0f;
            Apply(baseEmission); // 恢復脈動或清除，不殘留
        }
    }

    void Apply(Color color)
    {
        EnsureInit();
        if (renderers == null) return;
        foreach (var r in renderers)
        {
            if (r == null) continue;
            r.GetPropertyBlock(block);
            block.SetColor(EmissionId, color);
            r.SetPropertyBlock(block);
        }
    }
}
