using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class DevTools
{
    // 列出 KayKit 動畫 FBX 內的所有 clip 名稱與長度
    public static void ListAnimationClips()
    {
        var sb = new StringBuilder();
        string[] guids = AssetDatabase.FindAssets("t:Model", new[] { "Assets/ThirdParty/KayKit" });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.Contains("/Animations/")) continue;
            sb.AppendLine("== " + path);
            var clips = AssetDatabase.LoadAllAssetRepresentationsAtPath(path).OfType<AnimationClip>().ToArray();
            foreach (var clip in clips)
            {
                sb.AppendLine("   " + clip.name + "  (" + clip.length.ToString("0.00") + "s)");
            }
        }
        string outPath = "Temp/clip_list.txt";
        System.IO.File.WriteAllText(outPath, sb.ToString());
        Debug.Log("[DevTools] clip list written to " + outPath);
        Debug.Log(sb.ToString());
    }

    // 檢查模型 prefab 的 Renderer、材質、Shader 與 bounds
    public static void InspectModels()
    {
        var sb = new StringBuilder();
        string[] guids = AssetDatabase.FindAssets("t:Model", new[] { "Assets/ThirdParty" });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.Contains("/Animations/")) continue;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            sb.AppendLine("== " + path);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                string matInfo = "";
                foreach (var m in r.sharedMaterials)
                {
                    matInfo += (m == null ? "<null>" : m.name + "[" + m.shader.name + "]") + "; ";
                }
                sb.AppendLine("   " + r.GetType().Name + " " + r.name + " bounds=" + r.bounds.size.ToString("0.00") + " mats=" + matInfo);
            }
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true).Take(8))
            {
                sb.AppendLine("   child: " + t.name + " pos=" + t.localPosition.ToString("0.00") + " rot=" + t.localEulerAngles.ToString("0") + " scale=" + t.localScale.ToString("0.00"));
            }
            Object.DestroyImmediate(go);
        }
        Debug.Log("[DevTools] inspect\n" + sb);
    }

    static void RenderToFile(Camera cam, RenderTexture rt, Texture2D tex, string path)
    {
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = null;
        System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
    }

    // 敵人 prefab 外觀預覽（材質紅色、斧頭掛手）
    public static void RenderEnemyPreview()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemy.prefab");
        var enemy = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        enemy.transform.position = Vector3.zero;
        var lightGo = new GameObject("Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.4f;
        light.shadows = LightShadows.Soft;
        lightGo.transform.rotation = Quaternion.Euler(45f, -30f, 0f);

        var camGo = new GameObject("Cam");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.15f, 0.16f, 0.2f);
        camGo.transform.position = new Vector3(1.8f, 1.6f, -3.2f);
        camGo.transform.LookAt(new Vector3(0f, 1.0f, 0f));
        var rt = new RenderTexture(720, 720, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(720, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 720, 720), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        string outDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "opencode");
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(outDir, "enemy_preview.png"), tex.EncodeToPNG());
        Debug.Log("[DevTools] enemy preview saved");
    }

    // 用場景主相機輸出預覽圖（驗證場景外觀）
    public static void RenderArenaPreview()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Arena.unity", OpenSceneMode.Single);
        var cam = Object.FindFirstObjectByType<Camera>();
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = null;
        string outDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "opencode");
        System.IO.Directory.CreateDirectory(outDir);
        string outPath = System.IO.Path.Combine(outDir, "arena_preview.png");
        System.IO.File.WriteAllBytes(outPath, tex.EncodeToPNG());
        Debug.Log("[DevTools] preview saved " + outPath);
        // 俯視圖驗證牆角閉合
        var topGo = new GameObject("TopCam");
        var topCam = topGo.AddComponent<Camera>();
        topCam.orthographic = true;
        topCam.orthographicSize = 22f;
        topCam.transform.position = new Vector3(0f, 45f, 0f);
        topCam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        topCam.targetTexture = rt;
        topCam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        topCam.targetTexture = null;
        string topPath = System.IO.Path.Combine(outDir, "arena_top.png");
        System.IO.File.WriteAllBytes(topPath, tex.EncodeToPNG());
        Object.DestroyImmediate(topGo);
        Debug.Log("[DevTools] top saved " + topPath);

        // 地板陰影除錯
        var floorTiles = GameObject.Find("Floor").GetComponentsInChildren<Renderer>();
        Debug.Log($"[DevTools] floorCasters count={floorTiles.Length} first={floorTiles[0].shadowCastingMode} flags0={GameObjectUtility.GetStaticEditorFlags(floorTiles[0].gameObject)}");
        var cam2 = GameObject.Find("Main Camera").GetComponent<Camera>();
        cam2.transform.position = new Vector3(0f, 8f, -14f);
        cam2.transform.rotation = Quaternion.Euler(24f, 0f, 0f);
        RenderToFile(cam2, rt, tex, System.IO.Path.Combine(outDir, "dbg_before.png"));
        foreach (var r in floorTiles) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        RenderToFile(cam2, rt, tex, System.IO.Path.Combine(outDir, "dbg_after.png"));
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(rt);
        Debug.Log("[DevTools] floor debug images saved");
    }
}
