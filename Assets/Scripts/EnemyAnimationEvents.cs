using UnityEngine;

// 敵人動畫事件接收器（敵人命中時機由 EnemyAI 計時判定；此元件僅避免 Animation Event 無接收者警告）
public class EnemyAnimationEvents : MonoBehaviour
{
    public void OnHitFrame()
    {
    }
}
