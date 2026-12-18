using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// 步驟 7：Windows 64-bit build（輸出到 Builds/，已被 .gitignore 忽略）
public static class BuildScript
{
    public static void BuildWindows()
    {
        var options = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Arena.unity" },
            locationPathName = "Builds/RPGDemo.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        };
        var report = BuildPipeline.BuildPlayer(options);
        var s = report.summary;
        Debug.Log($"[BuildScript] result={s.result} totalSize={s.totalSize} errors={s.totalErrors} warnings={s.totalWarnings} time={s.totalTime}");
        if (s.result != BuildResult.Succeeded)
            EditorApplication.Exit(1);
    }
}
