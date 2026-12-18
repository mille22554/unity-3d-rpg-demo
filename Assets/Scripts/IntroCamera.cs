using Unity.Cinemachine;
using UnityEngine;

// 開場鏡頭：程式驅動 3 秒環繞競技場（半徑 ~14m、高 ~8m、看向中心），任意鍵跳過，
// 結束時平滑收斂回 Cinemachine 主相機
public class IntroCamera : MonoBehaviour
{
    [SerializeField] Camera introCamera;
    [SerializeField] Camera mainCamera;
    [SerializeField] CinemachineBrain brain;
    [SerializeField] GameManager gameManager;
    [SerializeField] GameInput input;

    [Header("環繞")]
    [SerializeField] Vector3 center = new Vector3(0f, 1.5f, 0f);
    [SerializeField] float radius = 14f;
    [SerializeField] float height = 8f;
    [SerializeField] float duration = 3f;
    [SerializeField] float startAngle = 200f;
    [SerializeField] float sweepAngle = 160f;

    [Header("交回主相機")]
    [SerializeField] float blendDuration = 0.6f;

    public enum IntroState { Intro, Blending, Done }
    public IntroState State { get; private set; } = IntroState.Intro;

    Vector3 blendStartPos;
    Quaternion blendStartRot;
    float timer;
    float blendTimer;

    void Awake()
    {
        if (introCamera != null) introCamera.enabled = false;
    }

    void Start()
    {
        // 開場：只渲染 IntroCamera、停用 Cinemachine 主相機
        if (mainCamera != null) mainCamera.enabled = false;
        if (brain != null) brain.enabled = false;
        if (introCamera != null) introCamera.enabled = true;

        timer = 0f;
        State = IntroState.Intro;
        UpdateOrbit(0f);
    }

    void Update()
    {
        float dt = Time.deltaTime;

        if (State == IntroState.Intro)
        {
            timer += dt;
            float t = Mathf.Clamp01(timer / duration);
            float smooth = t * t * (3f - 2f * t);
            UpdateOrbit(smooth * sweepAngle);

            bool skip = input != null && input.AnyKeyPressedThisFrame;
            if (skip || timer >= duration)
                BeginBlend();
        }
        else if (State == IntroState.Blending)
        {
            blendTimer += dt;
            float t = Mathf.Clamp01(blendTimer / blendDuration);
            float s = t * t * (3f - 2f * t);
            if (introCamera != null && mainCamera != null)
            {
                introCamera.transform.position = Vector3.Lerp(blendStartPos, mainCamera.transform.position, s);
                introCamera.transform.rotation = Quaternion.Slerp(blendStartRot, mainCamera.transform.rotation, s);
            }
            if (t >= 1f)
            {
                if (introCamera != null) introCamera.enabled = false;
                State = IntroState.Done;
            }
        }
    }

    void UpdateOrbit(float angleOffset)
    {
        if (introCamera == null) return;
        float rad = (startAngle + angleOffset) * Mathf.Deg2Rad;
        Vector3 pos = center + new Vector3(Mathf.Sin(rad) * radius, height, Mathf.Cos(rad) * radius);
        introCamera.transform.position = pos;
        introCamera.transform.rotation = Quaternion.LookRotation((center - pos).normalized, Vector3.up);
    }

    void BeginBlend()
    {
        if (gameManager != null) gameManager.BeginPlaying();
        if (mainCamera != null) mainCamera.enabled = true;
        if (brain != null) brain.enabled = true;
        if (introCamera != null)
        {
            blendStartPos = introCamera.transform.position;
            blendStartRot = introCamera.transform.rotation;
        }
        blendTimer = 0f;
        State = IntroState.Blending;
    }
}
