using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 步驟 10 驗證：血條 fill 視覺比例（100/70/30，像素量測）＋技能冷卻遮罩＋相機（出生點 / 貼牆）
public static class Step10Verify
{
    const string ArmedKey = "verify.step10.armed";
    const int W = 1920, H = 1080;
    static int stage;
    static double stageTime, tQ;
    static GameObject player;
    static GameInput gi;
    static PlayerController controller;
    static Health hp;
    static HUD hud;
    static Camera mainCam;
    static Canvas canvas;
    static RenderTexture rt;
    static string outDir;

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

    static void CaptureTexture(Camera cam, out Texture2D tex, string file)
    {
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = null;
        File.WriteAllBytes(Path.Combine(outDir, file), tex.EncodeToPNG());
    }

    // 血條紅色 fill 寬度（像素）：列 y=66，x 40..480 找紅色像素
    static int RedFillWidth(Texture2D tex, int rowY)
    {
        int count = 0;
        for (int x = 40; x < 480; x++)
        {
            var c = tex.GetPixel(x, rowY);
            if (c.r > 0.45f && c.g < 0.4f && c.b < 0.4f) count++;
        }
        return count;
    }

    // 技能圖示中心區域平均亮度（冷卻遮罩會讓它變暗）
    static float IconBrightness(Texture2D tex)
    {
        float sum = 0f;
        int total = 0;
        for (int y = 84; y <= 124; y++)
        {
            for (int x = 1796; x <= 1836; x++)
            {
                var c = tex.GetPixel(x, y);
                sum += c.r + c.g + c.b;
                total++;
            }
        }
        return total > 0 ? sum / total : 0f;
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        double now = EditorApplication.timeSinceStartup;

        if (stage == 0)
        {
            stage = 1; stageTime = now;
            outDir = Path.Combine(Path.GetTempPath(), "opencode");
            player = GameObject.Find("Player");
            gi = player.GetComponent<GameInput>();
            controller = player.GetComponent<PlayerController>();
            hp = player.GetComponent<Health>();
            hud = GameObject.Find("HUD").GetComponent<HUD>();
            mainCam = GameObject.Find("Main Camera").GetComponent<Camera>();
            canvas = GameObject.Find("HUD").GetComponent<Canvas>();
            rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
            gi.editorAnyKeyPressed = true;
        }
        else if (stage == 1 && now - stageTime > 1.1)
        {
            foreach (var e in Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) e.enabled = false;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = mainCam;
            canvas.planeDistance = 0.3f;
            stage = 2; stageTime = now;
        }
        else if (stage == 2 && now - stageTime > 0.1)
        {
            CaptureTexture(mainCam, out var tex, "hp_100.png");
            int w = RedFillWidth(tex, 82);
            Debug.Log($"[Verify] HP 100/100: fillAmount={hud.HealthFillAmount:0.00} text='{hud.HealthTextValue}' redFillWidth={w}px (max 428)");
            Object.DestroyImmediate(tex);
            hp.TakeDamage(30f, Vector3.zero, 0f);
            stage = 3; stageTime = now;
        }
        else if (stage == 3 && now - stageTime > 0.12)
        {
            CaptureTexture(mainCam, out var tex, "hp_70.png");
            int w = RedFillWidth(tex, 82);
            Debug.Log($"[Verify] HP 70/100: fillAmount={hud.HealthFillAmount:0.00} text='{hud.HealthTextValue}' redFillWidth={w}px (expect ~0.70*428={0.7 * 428:0})");
            Object.DestroyImmediate(tex);
            hp.TakeDamage(40f, Vector3.zero, 0f);
            stage = 4; stageTime = now;
        }
        else if (stage == 4 && now - stageTime > 0.12)
        {
            CaptureTexture(mainCam, out var tex, "hp_30.png");
            int w = RedFillWidth(tex, 82);
            Debug.Log($"[Verify] HP 30/100: fillAmount={hud.HealthFillAmount:0.00} text='{hud.HealthTextValue}' redFillWidth={w}px (expect ~0.30*428={0.3 * 428:0})");
            Object.DestroyImmediate(tex);
            stage = 5; stageTime = now;
        }
        else if (stage == 5 && now - stageTime > 0.75)
        {
            CaptureTexture(mainCam, out var tex, "skill_ready.png");
            float brightReady = IconBrightness(tex);
            Object.DestroyImmediate(tex);
            Debug.Log($"[Verify] skill ready iconBrightness={brightReady:0.00} (亮：青色圖示)");
            var anim = player.GetComponentInChildren<Animator>();
            var combat = player.GetComponent<PlayerCombat>();
            Debug.Log($"[Verify] before skill press: hitStunned={controller.IsHitStunned} attacking={combat.IsAttacking} skilling={combat.IsSkilling} inputLocked={controller.InputLocked}");
            gi.editorSkillPressed = true;
            tQ = now;
            stage = 50;
        }
        else if (stage == 50 && now - tQ > 0.06)
        {
            var combat = player.GetComponent<PlayerCombat>();
            Debug.Log($"[Verify] after skill press +0.06: skilling={combat.IsSkilling} cooldown={combat.SkillCooldownRemaining:0.00} hitStunned={controller.IsHitStunned}");
            stage = 6;
        }
        else if (stage == 6 && now - tQ > 0.35)
        {
            CaptureTexture(mainCam, out var tex, "skill_cd.png");
            float brightCd = IconBrightness(tex);
            Object.DestroyImmediate(tex);
            Debug.Log($"[Verify] skill cooldown t+0.35: fillAmount={hud.SkillFillAmount:0.00} seconds='{hud.SkillSecondsValue}' iconBrightness={brightCd:0.00} (預期比 ready 暗：遮罩生效)");
            controller.Teleport(new Vector3(0f, 0f, -4f));
            player.transform.rotation = Quaternion.identity;
            stage = 7; stageTime = now;
        }
        else if (stage == 7 && now - stageTime > 0.9)
        {
            Vector3 target = player.transform.position + Vector3.up * 1.4f;
            float dist = Vector3.Distance(mainCam.transform.position, target);
            Debug.Log($"[Verify] camera@spawn: player={player.transform.position} cam={mainCam.transform.position} dist={dist:0.00} (expect 10.0)");
            CaptureTexture(mainCam, out var tex, "cam_spawn.png");
            Object.DestroyImmediate(tex);
            controller.Teleport(new Vector3(0f, 0f, -13f)); // 靠近南牆（牆內面 z=-16）
            player.transform.rotation = Quaternion.identity;
            stage = 8; stageTime = now;
        }
        else if (stage == 8 && now - stageTime > 0.9)
        {
            Vector3 target = player.transform.position + Vector3.up * 1.4f;
            float dist = Vector3.Distance(mainCam.transform.position, target);
            Debug.Log($"[Verify] camera@wall: player={player.transform.position} cam={mainCam.transform.position} dist={dist:0.00} camInsideArena={mainCam.transform.position.z > -16f} (不得穿牆)");
            CaptureTexture(mainCam, out var tex, "cam_wall.png");
            Object.DestroyImmediate(tex);
            Finish();
        }
        else if (stage > 0 && now - stageTime > 25.0 && stage != 1 && stage != 2 && stage != 3 && stage != 4 && stage != 5 && stage != 6)
        {
            Debug.LogWarning("[Verify] timeout stage " + stage);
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
