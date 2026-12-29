using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// 步驟 8：受擊閃白（玩家）、Knight 材質（可發光）、AudioManager（8 Source 池）、HitSparkPool（4 粒子池）
public static class FeedbackSetup
{
    const string ScenePath = "Assets/Scenes/Arena.unity";
    const string AudioDir = "Assets/ThirdParty/Kenney/Audio/";
    const string KnightMatPath = "Assets/Art/Mat_Knight.mat";
    const string SparkMatPath = "Assets/Art/HitSpark.mat";

    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        DataAssetSetup.EnsureAssetsAndBindExisting();
        var player = GameObject.Find("Player");

        // --- 玩家材質（URP/Lit + _EMISSION keyword，讓閃白 MPB 生效）---
        var knightMat = BuildKnightMaterial();
        var knight = player.transform.Find("Knight");
        if (knight != null)
        {
            foreach (var r in knight.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = knightMat;
                r.sharedMaterials = mats;
            }
        }

        // --- 玩家 HitFlash ---
        var hitFlash = player.GetComponent<HitFlash>();
        if (hitFlash == null) hitFlash = player.AddComponent<HitFlash>();
        SetField(player.GetComponent<PlayerController>(), "hitFlash", hitFlash);

        // --- AudioManager ---
        BuildAudioManager(player);

        // --- HitSparkPool ---
        BuildHitSparkPool();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("[FeedbackSetup] feedback objects saved");
    }

    static Material BuildKnightMaterial()
    {
        Directory.CreateDirectory("Assets/Art");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(KnightMatPath);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, KnightMatPath);
        }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ThirdParty/KayKit/Adventurers/Characters/knight_texture.png");
        mat.SetTexture("_BaseMap", tex);
        mat.SetColor("_BaseColor", Color.white);
        mat.SetFloat("_Smoothness", 0.15f);
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", Color.black);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void BuildAudioManager(GameObject player)
    {
        var old = GameObject.Find("AudioManager");
        if (old != null) Object.DestroyImmediate(old);

        var go = new GameObject("AudioManager");
        var am = go.AddComponent<AudioManager>();

        var sources = new Object[8];
        for (int i = 0; i < 8; i++)
        {
            var sgo = new GameObject("Source_" + i);
            sgo.transform.SetParent(go.transform, false);
            var src = sgo.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = false;
            src.spatialBlend = 0f;
            src.volume = 1f;
            sources[i] = src;
        }

        var so = new SerializedObject(am);
        SetArrayProp(so, "sources", sources);
        const string spDir = "Assets/ThirdParty/SpritePilot/Combat/";
        SetGroup(so, "swing", new[] { spDir + "sword-swing.ogg" }, 0.54f, 0.95f, 1.08f);
        SetGroup(so, "hit", new[] { spDir + "armor-hit.ogg", spDir + "armor-hit.ogg", spDir + "armor-hit.ogg", spDir + "punch.ogg" }, 0.9f, 0.95f, 1.08f);
        SetGroup(so, "playerHurt", new[] { spDir + "armor-hit.ogg" }, 0.9f, 0.78f, 0.85f);
        SetGroup(so, "playerHurtLayer", new[] { spDir + "punch.ogg" }, 0.5f, 0.85f, 0.85f);
        SetGroup(so, "enemyDeath", new[] { "impactGeneric_light_000", "impactGeneric_light_001", "impactGeneric_light_002", "impactGeneric_light_003" }, 0.8f, 0.6f, 0.75f);
        SetGroup(so, "skill", new[] { spDir + "sword-swing.ogg" }, 0.9f, 0.75f, 0.75f);
        SetGroup(so, "victory", new[] { "handleCoins" }, 0.9f, 1f, 1f);
        SetGroup(so, "defeat", new[] { "chop" }, 0.9f, 0.55f, 0.65f);
        SetGroup(so, "uiClick", new[] { "metalClick" }, 0.7f, 1f, 1f);
        so.FindProperty("playerHealth").objectReferenceValue = player.GetComponent<Health>();
        so.FindProperty("gameManager").objectReferenceValue = GameObject.Find("GameManager").GetComponent<GameManager>();
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetGroup(SerializedObject so, string group, string[] clipNames, float volume, float pitchMin, float pitchMax)
    {
        var clipsProp = so.FindProperty(group + ".clips");
        clipsProp.arraySize = clipNames.Length;
        for (int i = 0; i < clipNames.Length; i++)
        {
            var clip = clipNames[i].Contains("/")
                ? AssetDatabase.LoadAssetAtPath<AudioClip>(clipNames[i])
                : AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + clipNames[i] + ".ogg");
            if (clip == null) Debug.LogError("[FeedbackSetup] 找不到音效 " + clipNames[i]);
            clipsProp.GetArrayElementAtIndex(i).objectReferenceValue = clip;
        }
        so.FindProperty(group + ".volume").floatValue = volume;
        so.FindProperty(group + ".pitchMin").floatValue = pitchMin;
        so.FindProperty(group + ".pitchMax").floatValue = pitchMax;
    }

    static void SetArrayProp(SerializedObject so, string prop, Object[] values)
    {
        var p = so.FindProperty(prop);
        p.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    static void BuildHitSparkPool()
    {
        var old = GameObject.Find("HitSparkPool");
        if (old != null) Object.DestroyImmediate(old);

        var mat = CreateOrLoadSparkMaterial();
        var go = new GameObject("HitSparkPool");
        var pool = go.AddComponent<HitSparkPool>();

        var systems = new Object[4];
        for (int i = 0; i < 4; i++)
        {
            var sgo = new GameObject("HitSpark_" + i);
            sgo.transform.SetParent(go.transform, false);
            var ps = sgo.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 0.3f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 5.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.22f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.35f), new Color(1f, 0.45f, 0.1f));
            main.maxParticles = 40;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.6f;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 14) });

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.06f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 0.85f, 0.35f), 0f),
                    new GradientColorKey(new Color(1f, 0.4f, 0.08f), 1f),
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(grad);

            var renderer = sgo.GetComponent<ParticleSystemRenderer>();
            renderer.material = mat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            systems[i] = ps;
        }

        var so = new SerializedObject(pool);
        SetArrayProp(so, "systems", systems);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static Material CreateOrLoadSparkMaterial()
    {
        var existing = AssetDatabase.LoadAssetAtPath<Material>(SparkMatPath);
        if (existing != null) return existing;

        Directory.CreateDirectory("Assets/Art");
        var mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        mat.SetColor("_BaseColor", new Color(1f, 0.65f, 0.25f, 1f));
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", new Color(1f, 0.55f, 0.2f) * 2.5f);
        AssetDatabase.CreateAsset(mat, SparkMatPath);
        return mat;
    }

    static void SetField(Object obj, string fieldName, Object value)
    {
        var so = new SerializedObject(obj);
        var prop = so.FindProperty(fieldName);
        if (prop == null) { Debug.LogError($"[FeedbackSetup] 找不到欄位 {obj.GetType().Name}.{fieldName}"); return; }
        prop.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
