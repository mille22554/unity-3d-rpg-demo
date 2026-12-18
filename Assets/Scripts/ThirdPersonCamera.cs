using Unity.Cinemachine;
using UnityEngine;

// 滑鼠軌道相機：改寫 CinemachineOrbitalFollow 的 Horizontal / Vertical 軸
public class ThirdPersonCamera : MonoBehaviour
{
    [SerializeField] CinemachineOrbitalFollow orbital;
    [SerializeField] GameInput input;
    [SerializeField] float lookSensitivity = 0.12f;
    [SerializeField] float minPitch = -20f;
    [SerializeField] float maxPitch = 60f;

    bool controlEnabled = true;

    void Awake()
    {
        if (orbital != null)
        {
            orbital.VerticalAxis.Range = new Vector2(minPitch, maxPitch);
            orbital.VerticalAxis.Wrap = false;
        }
    }

    public void SetControlEnabled(bool enabled) => controlEnabled = enabled;

    void Update()
    {
        if (!controlEnabled || orbital == null || input == null) return;

        Vector2 look = input.Look;
        if (look.sqrMagnitude <= 0f) return;

        // 水平軸環繞至 [-180, 180]，避免長期累積無界
        float horizontal = orbital.HorizontalAxis.Value + look.x * lookSensitivity;
        orbital.HorizontalAxis.Value = Mathf.Repeat(horizontal + 180f, 360f) - 180f;
        orbital.VerticalAxis.Value = Mathf.Clamp(
            orbital.VerticalAxis.Value - look.y * lookSensitivity, minPitch, maxPitch);
    }
}
