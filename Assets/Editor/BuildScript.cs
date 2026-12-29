using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Windows / WebGL 建置（輸出到 Builds/，已被 .gitignore 忽略）
public static class BuildScript
{
    const string ScenePath = "Assets/Scenes/Arena.unity";
    const string WindowsOutputDir = "Builds/Windows";
    const string WebGLOutputDir = "Builds/WebGL";
    const string WindowsExePath = WindowsOutputDir + "/RPGDemo.exe";

    static bool EnsureArenaSceneInBuildSettings()
    {
        bool found = EditorBuildSettings.scenes != null &&
            EditorBuildSettings.scenes.Any(s => s.enabled && s.path == ScenePath);
        if (!found)
            Debug.LogError("[BuildScript] EditorBuildSettings 未包含已啟用的 " + ScenePath);
        else
            Debug.Log("[BuildScript] EditorBuildSettings 已包含 " + ScenePath);
        return found;
    }

    static void CleanDir(string dir)
    {
        if (Directory.Exists(dir)) Directory.Delete(dir, true);
        Directory.CreateDirectory(dir);
    }

    public static void BuildWindows()
    {
        if (!EnsureArenaSceneInBuildSettings())
        {
            EditorApplication.Exit(1);
            return;
        }
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64)
        {
            Debug.Log($"[BuildScript] switching target {EditorUserBuildSettings.activeBuildTarget} -> StandaloneWindows64");
            bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
            Debug.Log($"[BuildScript] SwitchActiveBuildTarget(StandaloneWindows64)={switched} active={EditorUserBuildSettings.activeBuildTarget}");
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64)
            {
                Debug.LogError("[BuildScript] 無法切換 Active Build Target 至 StandaloneWindows64");
                EditorApplication.Exit(1);
                return;
            }
        }

        CleanDir(WindowsOutputDir);
        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = WindowsExePath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        };
        var report = BuildPipeline.BuildPlayer(options);
        var s = report.summary;
        Debug.Log($"[BuildScript] Windows result={s.result} totalSize={s.totalSize} errors={s.totalErrors} warnings={s.totalWarnings} time={s.totalTime} output={WindowsExePath}");
        if (s.result != BuildResult.Succeeded)
            EditorApplication.Exit(1);
    }

    public static void BuildWebGL()
    {
        // 明確確認 Active Build Target 為 WebGL（CLI 可用 -buildTarget WebGL，這裡再防呆切換）
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
        {
            Debug.Log($"[BuildScript] switching target {EditorUserBuildSettings.activeBuildTarget} -> WebGL");
            bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
            Debug.Log($"[BuildScript] SwitchActiveBuildTarget(WebGL)={switched} active={EditorUserBuildSettings.activeBuildTarget}");
        }
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
        {
            Debug.LogError("[BuildScript] Active Build Target 不是 WebGL，中止 WebGL build");
            EditorApplication.Exit(1);
            return;
        }
        if (!EnsureArenaSceneInBuildSettings())
        {
            EditorApplication.Exit(1);
            return;
        }

        // WebGL 設定：Brotli + Decompression Fallback + Default template + 1280x720（不改 activeInputHandler）
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.template = "APPLICATION:Default";
        PlayerSettings.defaultWebScreenWidth = 1280;
        PlayerSettings.defaultWebScreenHeight = 720;
        AssetDatabase.SaveAssets();
        Debug.Log($"[BuildScript] WebGL settings: compression={PlayerSettings.WebGL.compressionFormat} decompressionFallback={PlayerSettings.WebGL.decompressionFallback} template={PlayerSettings.WebGL.template} size={PlayerSettings.defaultWebScreenWidth}x{PlayerSettings.defaultWebScreenHeight} activeTarget={EditorUserBuildSettings.activeBuildTarget}");

        CleanDir(WebGLOutputDir);
        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = WebGLOutputDir,
            target = BuildTarget.WebGL,
            options = BuildOptions.None,
        };
        var report = BuildPipeline.BuildPlayer(options);
        var s = report.summary;
        Debug.Log($"[BuildScript] WebGL result={s.result} totalSize={s.totalSize} errors={s.totalErrors} warnings={s.totalWarnings} time={s.totalTime} output={WebGLOutputDir}");
        if (s.result != BuildResult.Succeeded)
        {
            EditorApplication.Exit(1);
            return;
        }

        string fullDir = Path.GetFullPath(WebGLOutputDir);
        int unitywebCount = Directory.Exists(fullDir)
            ? Directory.GetFiles(fullDir, "*.unityweb", SearchOption.AllDirectories).Length
            : 0;
        bool hasIndex = File.Exists(Path.Combine(fullDir, "index.html"));
        Debug.Log($"[BuildScript] WebGL verify: index.html={hasIndex} unitywebFiles={unitywebCount}");
        if (!hasIndex || unitywebCount == 0)
        {
            Debug.LogError("[BuildScript] WebGL 輸出缺少 index.html 或 .unityweb（Brotli 壓縮可能未生效）");
            EditorApplication.Exit(1);
        }
    }
}
