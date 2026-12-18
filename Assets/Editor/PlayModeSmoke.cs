using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 批次模式下進入 Play Mode 的煙霧測試：
// 1) 相機環繞距離/高度 2) 模擬 Move 輸入驗證玩家相機相對移動 3) Look 輸入驗證軌道相機
public static class PlayModeSmoke
{
    const string ArmedKey = "smoke.camera.armed";
    static int stage;
    static double stageTime;
    static GameObject player;
    static Vector3 startPos;
    static Camera mainCam;
    static GameInput gameInput;
    static CinemachineOrbitalFollow orbital;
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

    public static void RunCameraSmoke()
    {
        SessionState.SetBool(ArmedKey, true);
        EditorSceneManager.OpenScene("Assets/Scenes/Arena.unity", OpenSceneMode.Single);
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        double now = EditorApplication.timeSinceStartup;

        if (stage == 0)
        {
            stage = 1;
            stageTime = now;
            player = GameObject.Find("Player");
            mainCam = Camera.main;
            gameInput = player.GetComponent<GameInput>();
            orbital = Object.FindFirstObjectByType<CinemachineOrbitalFollow>();
        }
        else if (stage == 1 && now - stageTime > 1.0)
        {
            Vector3 toCam = mainCam.transform.position - player.transform.position;
            Debug.Log($"[Smoke] camera={mainCam.transform.position} player={player.transform.position} dist={toCam.magnitude:0.00} lookDot={(Vector3.Dot(mainCam.transform.forward, (player.transform.position + Vector3.up * 1.4f - mainCam.transform.position).normalized)):0.000} groundedY={(player.transform.position.y):0.00}");
            startPos = player.transform.position;
            gameInput.editorMoveOverride = new Vector2(0f, 1f); // 模擬 W
            stage = 2;
            stageTime = now;
        }
        else if (stage == 2 && now - stageTime > 0.6)
        {
            Vector3 delta = player.transform.position - startPos;
            Debug.Log($"[Smoke] after Move(W) 0.6s: moved={delta} distance={delta.magnitude:0.00} (expect ~3.3m +z)");
            gameInput.editorMoveOverride = Vector2.zero;
            yawBefore = orbital.HorizontalAxis.Value;
            gameInput.editorLookOverride = new Vector2(100f, 0f);
            stage = 3;
            stageTime = now;
        }
        else if (stage == 3 && now - stageTime > 0.25)
        {
            Debug.Log($"[Smoke] camera yaw {yawBefore:0.0} -> {orbital.HorizontalAxis.Value:0.0}, camForward={mainCam.transform.forward}");
            gameInput.editorLookOverride = Vector2.zero;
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
