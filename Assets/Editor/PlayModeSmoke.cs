using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 批次模式下進入 Play Mode 的煙霧測試（步驟 2、3）：
// 相機距離/朝向、靜止動畫、W 移動、Look wrap、閃避（方向/無敵幀/速度/冷卻）、Health 受擊與死亡
public static class PlayModeSmoke
{
    const string ArmedKey = "smoke.step3.armed";

    static int stage;
    static double stageTime;
    static double dodgeStartTime;
    static GameObject player;
    static Vector3 startPos;
    static Vector3 dodgeStartPos;
    static Camera mainCam;
    static GameInput gameInput;
    static PlayerController controller;
    static Health health;
    static Animator animator;
    static CinemachineOrbitalFollow orbital;
    static Transform hand;
    static Quaternion handRotSnapshot;
    static float yawBefore;

    [InitializeOnLoadMethod]
    static void Init()
    {
        if (SessionState.GetBool(ArmedKey, false))
        {
            stage = 0;
            EditorApplication.update += Tick;
        }
    }

    public static void RunStep3Smoke()
    {
        SessionState.SetBool(ArmedKey, true);
        EditorSceneManager.OpenScene("Assets/Scenes/Arena.unity", OpenSceneMode.Single);
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    static string StateName()
    {
        var info = animator.GetCurrentAnimatorStateInfo(0);
        foreach (var n in new[] { "Locomotion", "Dodge_F", "Dodge_B", "Dodge_L", "Dodge_R", "Hit", "Dead" })
            if (info.IsName(n)) return n;
        return "(unknown hash=" + info.shortNameHash + ")";
    }

    static Transform FindDeep(Transform t, string name)
    {
        if (t.name == name) return t;
        for (int i = 0; i < t.childCount; i++)
        {
            var r = FindDeep(t.GetChild(i), name);
            if (r != null) return r;
        }
        return null;
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        double now = EditorApplication.timeSinceStartup;

        if (stage == 0)
        {
            stage = 1; stageTime = now;
            player = GameObject.Find("Player");
            mainCam = GameObject.Find("Main Camera").GetComponent<Camera>();
            gameInput = player.GetComponent<GameInput>();
            controller = player.GetComponent<PlayerController>();
            health = player.GetComponent<Health>();
            animator = player.GetComponentInChildren<Animator>();
            orbital = Object.FindFirstObjectByType<CinemachineOrbitalFollow>();
            hand = FindDeep(player.transform, "hand.r");
            if (gameInput != null) gameInput.editorAnyKeyPressed = true; // 跳過開場鏡頭
            Debug.Log($"[Smoke] refs: animator={animator != null} avatar={(animator != null && animator.avatar != null ? animator.avatar.name : "null")} hand={hand != null} currentState={StateName()} health={health.CurrentHealth}");
        }
        else if (stage == 1 && now - stageTime > 1.0)
        {
            Vector3 toCam = mainCam.transform.position - (player.transform.position + Vector3.up * 1.4f);
            Debug.Log($"[Smoke] camera dist={toCam.magnitude:0.00} lookDot={(Vector3.Dot(mainCam.transform.forward, -toCam.normalized)):0.000} playerY={player.transform.position.y:0.000} state={StateName()}");
            handRotSnapshot = hand.localRotation;
            stage = 2; stageTime = now;
        }
        else if (stage == 2 && now - stageTime > 0.3)
        {
            float delta = Quaternion.Angle(handRotSnapshot, hand.localRotation);
            Debug.Log($"[Smoke] idle anim bone delta={delta:0.00}° (expect > 0) state={StateName()}");
            startPos = player.transform.position;
            gameInput.editorMoveOverride = new Vector2(0f, -1f); // 模擬 S（向南，避開測試靶）
            stage = 3; stageTime = now;
        }
        else if (stage == 3 && now - stageTime > 0.6)
        {
            Vector3 delta = player.transform.position - startPos;
            Debug.Log($"[Smoke] Move(S) 0.6s: delta={delta} distXZ={new Vector2(delta.x, delta.z).magnitude:0.00} y={delta.y:0.000} state={StateName()}");
            gameInput.editorMoveOverride = Vector2.zero;
            yawBefore = orbital.HorizontalAxis.Value;
            gameInput.editorLookOverride = new Vector2(100f, 0f);
            stage = 31;
        }
        else if (stage == 31)
        {
            // 下一個 Editor tick 立刻清掉，只套用約 1 幀（預期轉 12°）
            gameInput.editorLookOverride = Vector2.zero;
            float yaw = orbital.HorizontalAxis.Value;
            Debug.Log($"[Smoke] Look: yaw {yawBefore:0.0} -> {yaw:0.0} (wrapped in [-180,180]={yaw >= -180f && yaw <= 180f}) camForward={mainCam.transform.forward}");
            stage = 5; stageTime = now;
        }
        else if (stage == 5 && now - stageTime > 0.25)
        {
            player.transform.rotation = Quaternion.identity;
            dodgeStartPos = player.transform.position;
            dodgeStartTime = now;
            gameInput.editorDodgePressed = true;
            stage = 6; stageTime = now;
        }
        else if (stage == 6 && now - stageTime > 0.12)
        {
            bool tookDamage = health.TakeDamage(10f, Vector3.zero, 0f);
            Vector3 d = player.transform.position - dodgeStartPos;
            Debug.Log($"[Smoke] dodge mid: IsDodging={controller.IsDodging} state={StateName()} movedXZ={new Vector2(d.x, d.z).magnitude:0.00} tookDamageWhileDodge={tookDamage} (expect False) hp={health.CurrentHealth}");
            stage = 7; stageTime = now;
        }
        else if (stage == 7 && now - stageTime > 0.28)
        {
            Vector3 d = player.transform.position - dodgeStartPos;
            Debug.Log($"[Smoke] dodge end: IsDodging={controller.IsDodging} state={StateName()} totalXZ={new Vector2(d.x, d.z).magnitude:0.00} (expect ~4.2) cooldownRemaining={controller.DodgeCooldownRemaining:0.00} (expect ~0.67..0.80)");
            bool hit = health.TakeDamage(10f, Vector3.zero, 0f);
            Debug.Log($"[Smoke] damage after dodge: took={hit} hp={health.CurrentHealth} (expect True / 90)");
            stage = 8; stageTime = now;
        }
        else if (stage == 8 && now - stageTime > 0.05)
        {
            Debug.Log($"[Smoke] after hit state={StateName()} (expect Hit)");
            health.TakeDamage(1000f, Vector3.zero, 0f);
            Debug.Log($"[Smoke] after lethal: alive={health.IsAlive} hp={health.CurrentHealth} inputLocked={controller.InputLocked}");
            stage = 9; stageTime = now;
        }
        else if (stage == 9 && now - stageTime > 0.1)
        {
            Debug.Log($"[Smoke] death state={StateName()} (expect Dead)");
            Finish();
        }
        else if (now - stageTime > 10.0)
        {
            Debug.LogWarning("[Smoke] timeout at stage " + stage);
            Finish();
        }
    }

    static void Finish()
    {
        SessionState.SetBool(ArmedKey, false);
        EditorApplication.update -= Tick;
        EditorApplication.ExitPlaymode();
        EditorApplication.Exit(0);
    }
}
