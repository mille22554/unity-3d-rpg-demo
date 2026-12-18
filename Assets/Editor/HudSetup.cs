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

// 步驟 7：TMP Essential Resources 匯入、HUD Canvas、IntroCamera、EventSystem、GameManager 參照
public static class HudSetup
{
    const string ScenePath = "Assets/Scenes/Arena.unity";
    const string TmpFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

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
        introCam.backgroundColor = new Color(0.05f, 0.06f, 0.09f);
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

        // 血條（左下）
        var healthRoot = CreateRect("HealthBar", canvasGo.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(40, 40), new Vector2(420, 44));
        var healthBg = AddImage(healthRoot, new Color(0, 0, 0, 0.65f));
        var fillRt = CreateChild("Fill", healthRoot);
        Stretch(fillRt, 3f);
        var healthFill = AddImage(fillRt, new Color(0.85f, 0.2f, 0.2f, 1f));
        healthFill.type = Image.Type.Filled;
        healthFill.fillMethod = Image.FillMethod.Horizontal;
        healthFill.fillOrigin = 0;
        healthFill.fillAmount = 1f;
        var healthTextRt = CreateChild("HealthText", healthRoot);
        Stretch(healthTextRt, 0f);
        healthTextRt.offsetMax = new Vector2(-14f, 0f);
        var healthText = AddText(healthTextRt, "100 / 100", 26f, TextAlignmentOptions.MidlineRight, Color.white, font);

        // 技能圖示（右下）
        var skillRoot = CreateRect("SkillIcon", canvasGo.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40, 40), new Vector2(112, 112));
        AddImage(skillRoot, new Color(0, 0, 0, 0.65f));
        var iconRt = CreateChild("Icon", skillRoot);
        Stretch(iconRt, 6f);
        AddImage(iconRt, new Color(0.25f, 0.6f, 0.75f, 0.95f));
        var qRt = CreateChild("QLabel", skillRoot);
        Stretch(qRt, 0f);
        AddText(qRt, "Q", 52f, TextAlignmentOptions.Center, Color.white, font);
        var cdOverlayRt = CreateChild("CooldownOverlay", skillRoot);
        Stretch(cdOverlayRt, 6f);
        var skillCooldownFill = AddImage(cdOverlayRt, new Color(0, 0, 0, 0.78f));
        skillCooldownFill.type = Image.Type.Filled;
        skillCooldownFill.fillMethod = Image.FillMethod.Radial360;
        skillCooldownFill.fillOrigin = (int)Image.Origin360.Top;
        skillCooldownFill.fillClockwise = false;
        skillCooldownFill.fillAmount = 0f;
        var cdTextRt = CreateChild("CooldownText", skillRoot);
        Stretch(cdTextRt, 0f);
        var skillCooldownText = AddText(cdTextRt, "", 30f, TextAlignmentOptions.Center, new Color(1f, 0.95f, 0.6f), font);

        // 擊殺計數（右上）
        var killsRt = CreateRect("Kills", canvasGo.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -30), new Vector2(360, 60));
        var killsText = AddText(killsRt, "Kills 0/8", 44f, TextAlignmentOptions.MidlineRight, Color.white, font);

        // 底部操作提示（常駐小字）
        var hintRt = CreateRect("ControlsHint", canvasGo.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(1400, 32));
        AddText(hintRt, "WASD Move   |   Mouse Camera   |   LMB Attack   |   Shift Dodge   |   Q Skill", 22f, TextAlignmentOptions.Center, new Color(1f, 1f, 1f, 0.6f), font);

        // 中央訊息（開場操作說明）
        var centerRt = CreateRect("CenterMessage", canvasGo.transform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        centerRt.offsetMin = Vector2.zero; centerRt.offsetMax = Vector2.zero;
        var centerBg = AddImage(centerRt, new Color(0, 0, 0, 0.45f));
        centerBg.fillCenter = true;
        var centerTextRt = CreateChild("CenterText", centerRt);
        Stretch(centerTextRt, 0f);
        var centerText = AddText(centerTextRt, "WASD  Move      Mouse  Camera\nLMB  Attack      Shift  Dodge      Q  Skill\n\nPress any key to skip", 40f, TextAlignmentOptions.Center, Color.white, font);

        // 結束畫面
        var endRt = CreateRect("EndPanel", canvasGo.transform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        endRt.offsetMin = Vector2.zero; endRt.offsetMax = Vector2.zero;
        var endBg = AddImage(endRt, new Color(0, 0, 0, 0.65f));
        endBg.raycastTarget = true;
        var titleRt = CreateRect("Title", endRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 120), new Vector2(1000, 180));
        var endTitle = AddText(titleRt, "VICTORY", 130f, TextAlignmentOptions.Center, Color.white, font);

        var btnRt = CreateRect("RestartButton", endRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(300, 88));
        var btnImg = AddImage(btnRt, new Color(0.2f, 0.55f, 0.85f, 1f));
        btnImg.raycastTarget = true;
        var button = btnRt.gameObject.AddComponent<Button>();
        button.targetGraphic = btnImg;
        var btnLabelRt = CreateChild("Label", btnRt);
        Stretch(btnLabelRt, 0f);
        AddText(btnLabelRt, "Restart", 40f, TextAlignmentOptions.Center, Color.white, font);

        var endHintRt = CreateRect("EndHint", endRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -150), new Vector2(700, 50));
        var endHint = AddText(endHintRt, "Press R or click Restart", 28f, TextAlignmentOptions.Center, new Color(1f, 1f, 1f, 0.85f), font);

        endRt.gameObject.SetActive(false);

        // HUD 參照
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

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("[HudSetup] HUD + IntroCamera built, scene saved");
    }

    // --- UI 小工具 ---
    static Sprite BuiltinSprite => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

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
        img.sprite = BuiltinSprite;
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

    static void SetField(Object obj, string fieldName, Object value)
    {
        var so = new SerializedObject(obj);
        var prop = so.FindProperty(fieldName);
        if (prop == null) { Debug.LogError($"[HudSetup] 找不到欄位 {obj.GetType().Name}.{fieldName}"); return; }
        prop.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
