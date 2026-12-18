using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// 匯入設定：動畫 clip 的 loop 旗標、鎖 root、去背名稱對照
public static class AnimationImportSetup
{
    static readonly string[] LoopTakes = { "Idle_A", "Idle_B", "Running_A", "Running_B", "Melee_Blocking", "Melee_2H_Attack_Spinning" };

    // 連擊揮擊幀事件（normalized 0.4；與 attackSpeed 1.7 同步縮放）
    static readonly Dictionary<string, float> HitEventTimes = new Dictionary<string, float>
    {
        { "Melee_1H_Attack_Chop", 1.07f * 0.4f },
        { "Melee_1H_Attack_Slice_Diagonal", 1.00f * 0.4f },
        { "Melee_1H_Attack_Slice_Horizontal", 1.37f * 0.4f },
    };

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
                if (HitEventTimes.TryGetValue(d.takeName, out float hitTime))
                {
                    d.events = new[] { new AnimationEvent { functionName = "OnHitFrame", time = hitTime } };
                }
                else
                {
                    d.events = new AnimationEvent[0];
                }
            }
            importer.clipAnimations = defs;
            importer.SaveAndReimport();
            Debug.Log($"[AnimationImportSetup] {path}: {defs.Length} clips, loops={string.Join(",", defs.Where(d => d.loopTime).Select(d => d.takeName))}");
        }

        // 角色 FBX 建立 Generic Avatar（Animator 需要 Avatar 才能把 clip 路徑綁到骨骼）
        foreach (string charPath in new[]
        {
            "Assets/ThirdParty/KayKit/Adventurers/Characters/Knight.fbx",
            "Assets/ThirdParty/KayKit/Adventurers/Characters/Barbarian.fbx",
        })
        {
            var importer = AssetImporter.GetAtPath(charPath) as ModelImporter;
            if (importer == null) continue;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.SaveAndReimport();
            var avatar = AssetDatabase.LoadAllAssetsAtPath(charPath).OfType<Avatar>().FirstOrDefault();
            Debug.Log($"[AnimationImportSetup] {charPath}: avatarSetup={importer.avatarSetup} avatar={(avatar != null ? avatar.name : "null")}");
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
