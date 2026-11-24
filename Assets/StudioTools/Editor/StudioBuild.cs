using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// StudioBuild — сборка игрока по заданию (для рантайм-проверки и кадров из игры).
/// Запуск: Unity.exe -batchmode -nographics -projectPath <p>
///         -executeMethod StudioBuild.BuildFromJob -studioBuild <job.json> -logFile <log>
/// job.json: {"scenes":["Assets/Scenes/X.unity"],"exePath":"D:/Build/Studio/Game.exe"}
/// </summary>
public static class StudioBuild
{
    [Serializable]
    public class Job
    {
        public string[] scenes;
        public string exePath;
    }

    [Serializable]
    public class Result
    {
        public bool ok;
        public string error;
        public string exePath;
        public string result;
        public int totalErrors;
        public long bytes;
        public long durationMs;
    }

    public static void BuildFromJob()
    {
        var started = DateTime.UtcNow;
        var result = new Result { ok = false };
        try
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-studioBuild");
            if (index < 0 || index + 1 >= args.Length)
            {
                Fail(result, "Не передан -studioBuild <job.json>");
                return;
            }
            var job = JsonUtility.FromJson<Job>(File.ReadAllText(args[index + 1]));
            if (job == null || job.scenes == null || job.scenes.Length == 0 || string.IsNullOrEmpty(job.exePath))
            {
                Fail(result, "Некорректное задание сборки.");
                return;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(job.exePath)));
            var options = new BuildPlayerOptions
            {
                scenes = job.scenes,
                locationPathName = Path.GetFullPath(job.exePath),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            result.result = report.summary.result.ToString();
            result.totalErrors = report.summary.totalErrors;
            result.exePath = options.locationPathName;
            result.ok = report.summary.result == BuildResult.Succeeded;
            if (result.ok && File.Exists(options.locationPathName))
            {
                result.bytes = new FileInfo(options.locationPathName).Length;
            }
            result.durationMs = (long)(DateTime.UtcNow - started).TotalMilliseconds;
            WriteResult(result);
            Debug.Log("[StudioBuild] " + result.result + " errors=" + result.totalErrors + " exe=" + result.exePath);
            EditorApplication.Exit(result.ok ? 0 : 1);
        }
        catch (Exception error)
        {
            Fail(result, error.ToString());
        }
    }

    private static void Fail(Result result, string message)
    {
        result.ok = false;
        result.error = message;
        result.durationMs = 0;
        WriteResult(result);
        Debug.LogError("[StudioBuild] FAILED: " + message);
        EditorApplication.Exit(1);
    }

    private static void WriteResult(Result result)
    {
        try
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-studioBuild");
            if (index < 0 || index + 1 >= args.Length) return;
            string jobPath = Path.GetFullPath(args[index + 1]);
            string outputDir = Path.GetDirectoryName(jobPath) ?? Directory.GetCurrentDirectory();
            File.WriteAllText(Path.Combine(outputDir, "build-result.json"), JsonUtility.ToJson(result, true), new UTF8Encoding(false));
        }
        catch (Exception error)
        {
            Debug.LogError("[StudioBuild] result write failed: " + error.Message);
        }
    }
}
