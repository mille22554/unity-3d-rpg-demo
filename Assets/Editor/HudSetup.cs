using System.IO;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// 步驟 7 + 步驟 10：TMP Essential Resources 匯入、HUD Canvas（含暫停選單）、IntroCamera、EventSystem、GameManager 參照
public static class HudSetup
{
    const string ScenePath = "Assets/Scenes/Arena.unity";
    const string TmpFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
    static readonly Color SkyColor = new Color(0.55f, 0.68f, 0.80f);

    public static void ImportTmpEssentials()
    {
        var pkg = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.unity.ugui");
        string pkgPath = Path.Combine(pkg.resolvedPath, "Package Resources", "TMP Essential Resources.unitypackage");
        Debug.Log("[HudSetup] importing TMP essentials from " + pkgPath + " exists=" + File.Exists(pkgPath));
        AssetDatabase.ImportPackage(pkgPath, false);
    }

    static double waitStart;

    public static void ImportTmpEssentialsAndWait()
    {
        waitStart = 0;
        var pkg = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.unity.ugui");
        string pkgPath = Path.Combine(pkg.resolvedPath, "Package Resources", "TMP Essential Resources.unitypackage");
        AssetDatabase.ImportPackage(pkgPath, false);
        EditorApplication.update += WaitTmpImport;
    }

    static void WaitTmpImport()
    {
        if (waitStart == 0) waitStart = EditorApplication.timeSinceStartup;
        bool done = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpFontPath) != null;
        if (done || EditorApplication.timeSinceStartup - waitStart > 25.0)
        {
            EditorApplication.update -= WaitTmpImport;
            Debug.Log("[HudSetup] TMP import wait done: fontFound=" + done);
            EditorApplication.Exit(0);
        }
    }

    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        DataAssetSetup.EnsureAssetsAndBindExisting();

        var player = GameObject.Find("Player");
        var gameInput = player.GetComponent<GameInput>();
        var playerHealth = player.GetComponent<Health>();
        var combat = player.GetComponent<PlayerCombat>();
        var gm = GameObject.Find("GameManager").GetComponent<GameManager>();
        var thirdPersonCamera = GameObject.Find("CameraRig").GetComponent<ThirdPersonCamera>();
        var mainCam = Camera.main;
        var brain = mainCam.GetComponent<CinemachineBrain>();

        // --- GameManager 參照 ---
        SetField(gm, "input", gameInput);
        SetField(gm, "thirdPersonCamera", thirdPersonCamera);
        SetField(gm, "playerController", player.GetComponent<PlayerController>());
        SetField(gm, "playerHealth", playerHealth);

        // --- IntroCamera ---
        var oldIntro = GameObject.Find("IntroCamera");
        if (oldIntro != null) Object.DestroyImmediate(oldIntro);
        var introGo = new GameObject("IntroCamera");
        var introCam = introGo.AddComponent<Camera>();
        introCam.depth = 10f;
        introCam.fieldOfView = 55f;
        introCam.nearClipPlane = 0.1f;
        introCam.farClipPlane = 150f;
        introCam.clearFlags = CameraClearFlags.SolidColor;
        introCam.backgroundColor = SkyColor;
        introCam.enabled = false;
        var introUrp = introGo.AddComponent<UniversalAdditionalCameraData>();
        introUrp.renderPostProcessing = true;
        var intro = introGo.AddComponent<IntroCamera>();
        SetField(intro, "introCamera", introCam);
        SetField(intro, "mainCamera", mainCam);
        SetField(intro, "brain", brain);
        SetField(intro, "gameManager", gm);
        SetField(intro, "input", gameInput);

        // --- EventSystem ---
        var oldEs = GameObject.Find("EventSystem");
        if (oldEs != null) Object.DestroyImmediate(oldEs);
        var esGo = new GameObject("EventSystem");
        esGo.AddComponent<EventSystem>();
        esGo.AddComponent<InputSystemUIInputModule>();

        // --- HUD Canvas ---
        var oldHud = GameObject.Find("HUD");
        if (oldHud != null) Object.DestroyImmediate(oldHud);
        var canvasGo = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        var hud = canvasGo.AddComponent<HUD>();

        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpFontPath);
        if (font == null) Debug.LogError("[HudSetup] 找不到 TMP 字型 " + TmpFontPath);

        // 純白方形 sprite：Image Filled（血條 fillAmount / 技能冷卻 Radial360）需要非 null sprite 才會套用 fill
        _whiteSprite = EnsureWhiteSprite();

        var panelDark = new Color(0.05f, 0.07f, 0.10f, 0.82f);
        var borderCol = new Color(0.92f, 0.94f, 0.96f, 0.95f);

        // ===== 血條（左下）：白邊框 + 深色底 + 紅色 fill + 置中文字 =====
        var healthRoot = CreateRect("HealthBar", canvasGo.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(40, 40), new Vector2(440, 52));
        AddImage(healthRoot, borderCol);
        var healthBg = CreateChild("Bg", healthRoot);
        Stretch(healthBg, 3f);
        AddImage(healthBg, panelDark);
        var fillRt = CreateChild("Fill", healthRoot);
        Stretch(fillRt, 6f);
        var healthFill = AddImage(fillRt, new Color(0.86f, 0.16f, 0.16f, 1f));
        healthFill.type = Image.Type.Filled;
        healthFill.fillMethod = Image.FillMethod.Horizontal;
        healthFill.fillOrigin = 0;
        healthFill.fillAmount = 1f;
        var healthTextRt = CreateChild("HealthText", healthRoot);
        Stretch(healthTextRt, 0f);
        var healthText = AddText(healthTextRt, "100 / 100", 26f, TextAlignmentOptions.Center, Color.white, font);
        AddTextEffects(healthText);

        // ===== 技能圖示（右下）：白邊框 + 深底 + 青色圖塊 + Q + 冷卻遮罩 + 秒數 =====
        var skillRoot = CreateRect("SkillIcon", canvasGo.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40, 40), new Vector2(128, 128));
        AddImage(skillRoot, borderCol);
        var skillBg = CreateChild("Bg", skillRoot);
        Stretch(skillBg, 3f);
        AddImage(skillBg, panelDark);
        var iconRt = CreateChild("Icon", skillRoot);
        Stretch(iconRt, 8f);
        AddImage(iconRt, new Color(0.25f, 0.58f, 0.72f, 0.95f));
        var qRt = CreateChild("QLabel", skillRoot);
        Stretch(qRt, 0f);
        var qText = AddText(qRt, "Q", 58f, TextAlignmentOptions.Center, Color.white, font);
        AddTextEffects(qText);
        var cdOverlayRt = CreateChild("CooldownOverlay", skillRoot);
        Stretch(cdOverlayRt, 8f);
        var skillCooldownFill = AddImage(cdOverlayRt, new Color(0, 0, 0, 0.72f));
        skillCooldownFill.type = Image.Type.Filled;
        skillCooldownFill.fillMethod = Image.FillMethod.Radial360;
        skillCooldownFill.fillOrigin = (int)Image.Origin360.Top;
        skillCooldownFill.fillClockwise = false;
        skillCooldownFill.fillAmount = 0f;
        var cdTextRt = CreateChild("CooldownText", skillRoot);
        Stretch(cdTextRt, 0f);
        var skillCooldownText = AddText(cdTextRt, "", 34f, TextAlignmentOptions.Center, new Color(1f, 0.95f, 0.6f), font);
        AddTextEffects(skillCooldownText);

        // ===== 擊殺計數（右上）：半透明底板 + 文字 =====
        var killsRt = CreateRect("Kills", canvasGo.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -28), new Vector2(300, 64));
        AddImage(killsRt, new Color(0f, 0f, 0f, 0.45f));
        var killsTextRt = CreateChild("KillsText", killsRt);
        Stretch(killsTextRt, 0f);
        killsTextRt.offsetMax = new Vector2(-16f, 0f);
        var killsText = AddText(killsTextRt, "Kills 0/8", 40f, TextAlignmentOptions.MidlineRight, Color.white, font);
        AddTextEffects(killsText);

        // ===== 底部操作提示（常駐小字 + 半透明底板）=====
        var hintRt = CreateRect("ControlsHint", canvasGo.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(1060, 36));
        AddImage(hintRt, new Color(0f, 0f, 0f, 0.38f));
        var hintTextRt = CreateChild("HintText", hintRt);
        Stretch(hintTextRt, 0f);
        var hintText = AddText(hintTextRt, "WASD Move  |  Mouse Camera  |  LMB Attack  |  Shift Dodge  |  Q Skill  |  Esc / P Pause", 21f, TextAlignmentOptions.Center, new Color(1f, 1f, 1f, 0.92f), font);
        AddTextEffects(hintText, 0.15f);

        // ===== 中央訊息（開場操作說明）=====
        var centerRt = CreateRect("CenterMessage", canvasGo.transform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        centerRt.offsetMin = Vector2.zero; centerRt.offsetMax = Vector2.zero;
        var centerBg = AddImage(centerRt, new Color(0, 0, 0, 0.45f));
        centerBg.fillCenter = true;
        var centerTextRt = CreateChild("CenterText", centerRt);
        Stretch(centerTextRt, 0f);
        var centerText = AddText(centerTextRt, "WASD  Move      Mouse  Camera\nLMB  Attack      Shift  Dodge      Q  Skill\nEsc / P  Pause\n\nPress any key to skip", 40f, TextAlignmentOptions.Center, Color.white, font);
        AddTextEffects(centerText);

        // ===== 結束畫面 =====
        var endRt = CreateRect("EndPanel", canvasGo.transform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        endRt.offsetMin = Vector2.zero; endRt.offsetMax = Vector2.zero;
        var endBg = AddImage(endRt, new Color(0, 0, 0, 0.68f));
        endBg.raycastTarget = true;
        var titleRt = CreateRect("Title", endRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 120), new Vector2(1000, 180));
        var endTitle = AddText(titleRt, "VICTORY", 130f, TextAlignmentOptions.Center, Color.white, font);
        AddTextEffects(endTitle, 0.25f);
        var (button, _) = BuildButton(endRt, "RestartButton", new Vector2(0, -60), new Vector2(300, 88), "Restart", new Color(0.2f, 0.55f, 0.85f, 1f), font, borderCol);
        var endHintRt = CreateRect("EndHint", endRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -150), new Vector2(700, 50));
        var endHint = AddText(endHintRt, "Press R or click Restart", 28f, TextAlignmentOptions.Center, new Color(1f, 1f, 1f, 0.9f), font);
        AddTextEffects(endHint);
        endRt.gameObject.SetActive(false);

        // ===== 暫停選單 =====
        var pauseRt = CreateRect("PausePanel", canvasGo.transform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        pauseRt.offsetMin = Vector2.zero; pauseRt.offsetMax = Vector2.zero;
        var pauseBg = AddImage(pauseRt, new Color(0, 0, 0, 0.62f));
        pauseBg.raycastTarget = true;
        var pauseTitleRt = CreateRect("Title", pauseRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(1000, 180));
        var pauseTitle = AddText(pauseTitleRt, "PAUSED", 120f, TextAlignmentOptions.Center, Color.white, font);
        AddTextEffects(pauseTitle, 0.25f);
        var (resumeBtn, _) = BuildButton(pauseRt, "ResumeButton", new Vector2(0, 10), new Vector2(320, 84), "Resume", new Color(0.2f, 0.55f, 0.85f, 1f), font, borderCol);
        var (pauseRestartBtn, _) = BuildButton(pauseRt, "PauseRestartButton", new Vector2(0, -100), new Vector2(320, 84), "Restart", new Color(0.55f, 0.2f, 0.2f, 1f), font, borderCol);
        var pauseHintRt = CreateRect("PauseHint", pauseRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -190), new Vector2(700, 46));
        var pauseHint = AddText(pauseHintRt, "Press Esc / P to resume", 26f, TextAlignmentOptions.Center, new Color(1f, 1f, 1f, 0.9f), font);
        AddTextEffects(pauseHint);
        pauseRt.gameObject.SetActive(false);

        // --- HUD 參照 ---
        SetField(hud, "gameManager", gm);
        SetField(hud, "playerHealth", playerHealth);
        SetField(hud, "combat", combat);
        SetField(hud, "healthFill", healthFill);
        SetField(hud, "healthText", healthText);
        SetField(hud, "skillCooldownFill", skillCooldownFill);
        SetField(hud, "skillCooldownText", skillCooldownText);
        SetField(hud, "killsText", killsText);
        SetField(hud, "centerMessage", centerRt.gameObject);
        SetField(hud, "centerMessageText", centerText);
        SetField(hud, "endPanel", endRt.gameObject);
        SetField(hud, "endTitleText", endTitle);
        SetField(hud, "endHintText", endHint);
        SetField(hud, "restartButton", button);
        SetField(hud, "pausePanel", pauseRt.gameObject);
        SetField(hud, "resumeButton", resumeBtn);
        SetField(hud, "pauseRestartButton", pauseRestartBtn);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("[HudSetup] HUD(step10 style) + IntroCamera built, scene saved");
    }

    // --- UI 小工具 ---
    static Sprite _whiteSprite;

    // 建立/載入 Assets/Art/UI_White.png（8x8 白色、Sprite 匯入）供所有 Image 使用（矩形外觀 + 可用 Filled）
    static Sprite EnsureWhiteSprite()
    {
        Directory.CreateDirectory("Assets/Art");
        string path = "Assets/Art/UI_White.png";
        if (!File.Exists(path))
        {
            var tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
            var px = new Color32[64];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        }
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null && (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single))
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
        }
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null) Debug.LogError("[HudSetup] 無法載入 UI_White sprite");
        return sprite;
    }

    static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;
        return rt;
    }

    static RectTransform CreateChild(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        return rt;
    }

    static void Stretch(RectTransform rt, float inset)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
    }

    static Image AddImage(RectTransform rt, Color color)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = _whiteSprite != null ? _whiteSprite : EnsureWhiteSprite(); // 白色方形 sprite（矩形外觀，且 Filled 可生效）
        img.type = Image.Type.Simple;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    static TextMeshProUGUI AddText(RectTransform rt, string text, float size, TextAlignmentOptions align, Color color, TMP_FontAsset font)
    {
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text;
        t.fontSize = size;
        t.alignment = align;
        t.color = color;
        t.raycastTarget = false;
        return t;
    }

    // TMP 文字描邊（深色外框＋微陰影感），確保亮背景可讀
    static void AddTextEffects(TextMeshProUGUI t, float outlineWidth = 0.18f)
    {
        t.outlineWidth = outlineWidth;
        t.outlineColor = new Color32(0, 0, 0, 235);
    }

    static (Button, TextMeshProUGUI) BuildButton(Transform parent, string name, Vector2 pos, Vector2 size, string label, Color faceColor, TMP_FontAsset font, Color borderCol)
    {
        var rt = CreateRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
        AddImage(rt, borderCol);
        var inner = CreateChild("Face", rt);
        Stretch(inner, 3f);
        var faceImg = AddImage(inner, faceColor);
        faceImg.raycastTarget = true;
        var button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = faceImg;
        var labelRt = CreateChild("Label", rt);
        Stretch(labelRt, 0f);
        var text = AddText(labelRt, label, 38f, TextAlignmentOptions.Center, Color.white, font);
        AddTextEffects(text);
        return (button, text);
    }

    static void SetField(Object obj, string fieldName, Object value)
    {
        var so = new SerializedObject(obj);
        var prop = so.FindProperty(fieldName);
        if (prop == null) { Debug.LogError($"[HudSetup] 找不到欄位 {obj.GetType().Name}.{fieldName}"); return; }
        prop.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
