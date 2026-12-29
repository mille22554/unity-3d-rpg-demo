using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 步驟 12：戰鬥音效改用 SpritePilot Combat（CC0）素材
// swing=sword-swing（pitch 0.95–1.08）；skill=sword-swing（pitch 0.75）；
// hit=armor-hit 為主 + punch 為輔（隨機）；playerHurt=kick（低 pitch 悶一點）
public static class SwingAudioSetup
{
    const string ScenePath = "Assets/Scenes/Arena.unity";
    const string Dir = "Assets/ThirdParty/SpritePilot/Combat/";

    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        DataAssetSetup.EnsureAssetsAndBindExisting();
        var am = GameObject.Find("AudioManager").GetComponent<AudioManager>();
        var so = new SerializedObject(am);

        var swordSwing = Load("sword-swing.ogg");
        var armorHit = Load("armor-hit.ogg");
        var punch = Load("punch.ogg");

        // 揮擊：Sword swing，pitch 隨機 0.95–1.08
        SetGroup(so, "swing", new[] { swordSwing }, 0.54f, 0.95f, 1.08f);
        // 技能：同檔 Sword swing，pitch 0.75
        SetGroup(so, "skill", new[] { swordSwing }, 0.9f, 0.75f, 0.75f);
        // 命中：Armor hit 為主（3 份）、Punch 為輔（1 份）隨機
        SetGroup(so, "hit", new[] { armorHit, armorHit, armorHit, punch }, 0.9f, 0.95f, 1.08f);
        // 玩家受擊：armor-hit（pitch 0.78–0.85）；疊加層 punch（pitch 0.85、音量 0.5）同時播
        SetGroup(so, "playerHurt", new[] { armorHit }, 0.9f, 0.78f, 0.85f);
        SetGroup(so, "playerHurtLayer", new[] { punch }, 0.5f, 0.85f, 0.85f);

        so.ApplyModifiedPropertiesWithoutUndo();

        var so2 = new SerializedObject(am);
        string Names(string prefix)
        {
            var p = so2.FindProperty(prefix + ".clips");
            var arr = new string[p.arraySize];
            for (int i = 0; i < p.arraySize; i++)
            {
                var c = p.GetArrayElementAtIndex(i).objectReferenceValue as AudioClip;
                arr[i] = c != null ? c.name : "NULL";
            }
            return string.Join(",", arr);
        }
        foreach (var g in new[] { "swing", "skill", "hit", "playerHurt", "playerHurtLayer", "enemyDeath", "victory", "defeat", "uiClick" })
        {
            Debug.Log($"[CombatAudioSetup] {g}=[{Names(g)}] vol={so2.FindProperty(g + ".volume").floatValue} pitch={so2.FindProperty(g + ".pitchMin").floatValue}-{so2.FindProperty(g + ".pitchMax").floatValue}");
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("[CombatAudioSetup] saved");
    }

    static AudioClip Load(string file)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Dir + file);
        if (clip == null) Debug.LogError("[CombatAudioSetup] 找不到 " + Dir + file);
        return clip;
    }

    static void SetGroup(SerializedObject so, string group, AudioClip[] clips, float volume, float pitchMin, float pitchMax)
    {
        var p = so.FindProperty(group + ".clips");
        p.arraySize = clips.Length;
        for (int i = 0; i < clips.Length; i++)
            p.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
        so.FindProperty(group + ".volume").floatValue = volume;
        so.FindProperty(group + ".pitchMin").floatValue = pitchMin;
        so.FindProperty(group + ".pitchMax").floatValue = pitchMax;
    }
}
