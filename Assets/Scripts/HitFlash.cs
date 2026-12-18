using UnityEngine;

// 以 MaterialPropertyBlock 控制發光（前搖閃爍 / 受擊閃白用），不複製材質
public class HitFlash : MonoBehaviour
{
    [SerializeField] Renderer[] renderers;
    static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
    MaterialPropertyBlock block;

    void Awake()
    {
        if (renderers == null || renderers.Length == 0)
            renderers = GetComponentsInChildren<Renderer>(true);
        block = new MaterialPropertyBlock();
    }

    void EnsureInit()
    {
        if (block == null) block = new MaterialPropertyBlock();
        if (renderers == null || renderers.Length == 0)
            renderers = GetComponentsInChildren<Renderer>(true);
    }

    // 設定所有 Renderer 的 _EmissionColor
    public void SetEmission(Color color)
    {
        EnsureInit();
        foreach (var r in renderers)
        {
            if (r == null) continue;
            r.GetPropertyBlock(block);
            block.SetColor(EmissionId, color);
            r.SetPropertyBlock(block);
        }
    }

    public void Clear()
    {
        SetEmission(Color.black);
    }
}
