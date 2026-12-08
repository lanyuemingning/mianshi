#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System.Diagnostics;
using System.IO;

/// <summary>构建 Windows 播放器并运行 -selftest 自检，用于命令行验证实际运行表现。</summary>
public static class BuildAndRunSelfTest
{
    private const string BuildPath = "Build/SixSquareSelfTest.exe";

    [MenuItem("六次方/验证/构建并运行自检")]
    public static void Run()
    {
        Directory.CreateDirectory("Build");

        var options = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/MainScene.unity" },
            locationPathName = BuildPath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.Development
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
        {
            UnityEngine.Debug.LogError($"[BuildSelfTest] 构建失败：{report.summary.result}，错误 {report.summary.totalErrors}");
            if (Application.isBatchMode) EditorApplication.Exit(10);
            return;
        }

        UnityEngine.Debug.Log($"[BuildSelfTest] 构建成功：{BuildPath}，大小 {report.summary.totalSize / (1024 * 1024)}MB");

        var logPath = Path.GetFullPath("Build/selftest-run.log");
        if (File.Exists(logPath)) File.Delete(logPath);

        var startInfo = new ProcessStartInfo
        {
            FileName = Path.GetFullPath(BuildPath),
            Arguments = $"-batchmode -nographics -logFile \"{logPath}\" -selftest",
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using (var process = Process.Start(startInfo))
        {
            if (process == null)
            {
                UnityEngine.Debug.LogError("[BuildSelfTest] 无法启动播放器");
                if (Application.isBatchMode) EditorApplication.Exit(11);
                return;
            }

            process.WaitForExit(120000);
            UnityEngine.Debug.Log($"[BuildSelfTest] 播放器退出码 {process.ExitCode}");

            if (File.Exists(logPath))
            {
                foreach (var line in File.ReadAllLines(logPath))
                {
                    if (line.Contains("[SelfTest]") || line.Contains("Exception") || line.Contains("Assertion"))
                        UnityEngine.Debug.Log("[Player] " + line);
                }
            }

            if (Application.isBatchMode) EditorApplication.Exit(process.ExitCode);
        }
    }
}
#endif
