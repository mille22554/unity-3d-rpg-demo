using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 步驟 9：輸出 3 張 1920x1080 遊戲畫面（開場 / 戰鬥 / 技能）到 Docs/
public static class CaptureScreenshots
{
    const string ArmedKey = "capture.armed";
    const int W = 1920, H = 1080;
    static int stage;
    static double stageTime, tA, tQ;
    static GameObject player;
    static GameInput gameInput;
    static Camera mainCam;
    static Camera introCam;
    static Canvas canvas;
    static RenderTexture rt;
    static EnemyAI[] enemies;

    [InitializeOnLoadMethod]
    static void Init()
    {
        if (SessionState.GetBool(ArmedKey, false))
        {
            stage = 0;
            EditorApplication.update += Tick;
        }
    }

    public static void Run()
    {
        SessionState.SetBool(ArmedKey, true);
        EditorSceneManager.OpenScene("Assets/Scenes/Arena.unity", OpenSceneMode.Single);
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    static string DocsPath(string file)
    {
        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Docs"));
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, file);
    }

    static void Capture(Camera cam, string file)
    {
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = null;
        File.WriteAllBytes(DocsPath(file), tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        double now = EditorApplication.timeSinceStartup;

        if (stage == 0)
        {
            stage = 1; stageTime = now;
            player = GameObject.Find("Player");
            gameInput = player.GetComponent<GameInput>();
            mainCam = GameObject.Find("Main Camera").GetComponent<Camera>();
            introCam = GameObject.Find("IntroCamera").GetComponent<Camera>();
            canvas = GameObject.Find("HUD").GetComponent<Canvas>();
            rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
        }
        else if (stage == 1 && now - stageTime > 1.2)
        {
            // 開場截圖（IntroCamera + 中央操作說明）
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = introCam;
            canvas.planeDistance = 0.3f;
            Capture(introCam, "screenshot_intro.png");
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Debug.Log("[Capture] intro saved");
            gameInput.editorAnyKeyPressed = true; // 跳過開場
            stage = 2; stageTime = now;
        }
        else if (stage == 2 && now - stageTime > 1.1)
        {
            enemies = Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var e in enemies) e.enabled = false;
            player.GetComponent<PlayerController>().Teleport(new Vector3(0f, 0f, -2f));
            player.transform.rotation = Quaternion.identity;
            Vector3[] pos =
            {
                new Vector3(-0.5f, 0f, 0.25f),
                new Vector3(1.45f, 0f, 0.55f),
                new Vector3(-1.35f, 0f, 1.05f),
            };
            for (int i = 0; i < enemies.Length && i < 3; i++)
            {
                var e = enemies[i];
                e.transform.position = pos[i];
                Vector3 dir = player.transform.position - pos[i];
                dir.y = 0f;
                e.transform.rotation = Quaternion.LookRotation(dir);
            }
            if (enemies.Length > 0)
            {
                var f = enemies[0].GetComponent<HitFlash>();
                if (f != null) f.SetEmission(new Color(1f, 0.25f, 0.1f)); // 前搖紅橘發光提示
            }
            stage = 3; stageTime = now;
        }
        else if (stage == 3 && now - stageTime > 0.9)
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = mainCam;
            canvas.planeDistance = 0.3f; // 放在相機近處，避免被場景幾何遮擋
            gameInput.editorAttackPressed = true;
            tA = now;
            stage = 4;
        }
        else if (stage == 4 && now - tA > 0.30)
        {
            Capture(mainCam, "screenshot_combat.png");
            Debug.Log("[Capture] combat saved");
            stage = 5; stageTime = now;
        }
        else if (stage == 5 && now - stageTime > 0.45)
        {
            gameInput.editorSkillPressed = true;
            tQ = now;
            stage = 6;
        }
        else if (stage == 6 && now - tQ > 0.30)
        {
            Capture(mainCam, "screenshot_skill.png");
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Debug.Log("[Capture] skill saved");
            Finish();
        }
        else if (tA > 0 && now - tA > 20.0)
        {
            Debug.LogWarning("[Capture] timeout stage " + stage);
            Finish();
        }
    }

    static void Finish()
    {
        if (rt != null) { rt.Release(); Object.DestroyImmediate(rt); }
        SessionState.SetBool(ArmedKey, false);
        EditorApplication.update -= Tick;
        EditorApplication.ExitPlaymode();
        EditorApplication.Exit(0);
    }
}
