using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 步驟 11：揮擊/技能音效改用程序合成 whoosh（Assets/Audio/Swing/swing_1..3.wav）
public static class SwingAudioSetup
{
    const string ScenePath = "Assets/Scenes/Arena.unity";
    const string SwingDir = "Assets/Audio/Swing/";

    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var am = GameObject.Find("AudioManager").GetComponent<AudioManager>();
        var so = new SerializedObject(am);

        var clips = new[]
        {
            Load("swing_1.wav"),
            Load("swing_2.wav"),
            Load("swing_3.wav"),
        };

        // 揮擊：whoosh，音量約命中（0.9）的 60% = 0.54，pitch 0.95–1.1
        SetGroup(so, "swing", clips, 0.54f, 0.95f, 1.1f);
        // 技能：同一 whoosh 低 pitch 版（~0.7，時長自然拉長約 1.4 倍）
        SetGroup(so, "skill", clips, 0.9f, 0.68f, 0.74f);
        so.ApplyModifiedPropertiesWithoutUndo();

        // 驗證寫入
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
        Debug.Log($"[SwingAudioSetup] swing=[{Names("swing")}] vol={so2.FindProperty("swing.volume").floatValue} pitch={so2.FindProperty("swing.pitchMin").floatValue}-{so2.FindProperty("swing.pitchMax").floatValue}");
        Debug.Log($"[SwingAudioSetup] skill=[{Names("skill")}] vol={so2.FindProperty("skill.volume").floatValue} pitch={so2.FindProperty("skill.pitchMin").floatValue}-{so2.FindProperty("skill.pitchMax").floatValue}");
        Debug.Log($"[SwingAudioSetup] hit vol={so2.FindProperty("hit.volume").floatValue} (swing/hit={(so2.FindProperty("swing.volume").floatValue / Mathf.Max(0.0001f, so2.FindProperty("hit.volume").floatValue)):0.00})");

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("[SwingAudioSetup] saved");
    }

    static AudioClip Load(string file)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(SwingDir + file);
        if (clip == null) Debug.LogError("[SwingAudioSetup] 找不到 " + SwingDir + file);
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
