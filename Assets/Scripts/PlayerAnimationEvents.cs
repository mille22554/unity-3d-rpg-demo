using UnityEngine;

// 掛在 Animator 所在物件（Knight 模型）上：把 Animation Event 轉發給 PlayerCombat
public class PlayerAnimationEvents : MonoBehaviour
{
    [SerializeField] PlayerCombat combat;

    // 揮擊幀事件（由動畫 clip 的 Animation Event 呼叫）
    public void OnHitFrame()
    {
        if (combat != null)
            combat.OnHitFrame();
    }
}
