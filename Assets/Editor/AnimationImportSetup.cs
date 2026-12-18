using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// 匯入設定：動畫 clip 的 loop 旗標、鎖 root、去背名稱對照
public static class AnimationImportSetup
{
    static readonly string[] LoopTakes = { "Idle_A", "Idle_B", "Running_A", "Running_B", "Melee_Blocking" };

    public static void Apply()
    {
        string[] guids = AssetDatabase.FindAssets("t:Model", new[] { "Assets/ThirdParty/KayKit/Animations" });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) continue;
            var defs = importer.defaultClipAnimations;
            foreach (var d in defs)
            {
                d.loopTime = LoopTakes.Contains(d.takeName);
                d.lockRootRotation = true;
                d.lockRootPositionXZ = true;
                d.lockRootHeightY = true;
                d.keepOriginalPositionY = true;
                d.keepOriginalPositionXZ = true;
            }
            importer.clipAnimations = defs;
            importer.SaveAndReimport();
            Debug.Log($"[AnimationImportSetup] {path}: {defs.Length} clips, loops={string.Join(",", defs.Where(d => d.loopTime).Select(d => d.takeName))}");
        }
    }

    // 列出 Knight prefab 的骨骼與元件（除錯用）
    public static void LogKnight()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/KayKit/Adventurers/Characters/Knight.fbx");
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        var sb = new StringBuilder();
        foreach (var t in go.GetComponentsInChildren<Transform>(true).Take(60))
            sb.AppendLine(t.name + "  path=" + AnimationUtility.CalculateTransformPath(t, go.transform));
        foreach (var a in go.GetComponentsInChildren<Animator>(true))
            sb.AppendLine("Animator on " + a.name + " avatar=" + (a.avatar != null ? a.avatar.name : "<null>") + " isHuman=" + (a.avatar != null && a.avatar.isHuman));
        Debug.Log("[DevTools] knight\n" + sb);
        Object.DestroyImmediate(go);
    }
}
