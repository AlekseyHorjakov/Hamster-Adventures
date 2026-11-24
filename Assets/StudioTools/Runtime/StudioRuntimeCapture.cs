using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>
/// StudioRuntimeCapture — кадры запущенной игры (включая UI/Screen Space Overlay).
/// Запуск плеера: Game.exe -studioShotsDir <dir> -studioShotCount 6
///               -studioShotInterval 1.0 -studioQuit -logFile <log>
/// ScreenCapture пишет файл в конце кадра; интервалы выдерживаются.
/// </summary>
public class StudioRuntimeCapture : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        string[] args = Environment.GetCommandLineArgs();
        if (Array.IndexOf(args, "-studioShotsDir") < 0) return;
        var go = new GameObject("StudioRuntimeCapture");
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.AddComponent<StudioRuntimeCapture>();
    }

    private IEnumerator Start()
    {
        string[] args = Environment.GetCommandLineArgs();
        string dir = GetArg(args, "-studioShotsDir", Path.Combine("StudioRuntimeCaptures", "default"));
        int count = Mathf.Clamp(GetInt(args, "-studioShotCount", 6), 1, 120);
        float interval = Mathf.Clamp(GetFloat(args, "-studioShotInterval", 1f), 0.1f, 30f);
        bool quit = Array.IndexOf(args, "-studioQuit") >= 0;
        string label = GetArg(args, "-studioShotLabel", "frame");

        Directory.CreateDirectory(dir);
        var report = new StringBuilder();
        report.AppendLine("scene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        report.AppendLine("dir=" + Path.GetFullPath(dir));
        report.AppendLine("count=" + count + " interval=" + interval.ToString("F2"));
        Debug.Log("[StudioRuntimeCapture] start dir=" + Path.GetFullPath(dir) + " count=" + count);

        yield return new WaitForSecondsRealtime(2f);
        for (int index = 0; index < count; index++)
        {
            string file = Path.Combine(dir, label + "_" + index.ToString("00") + ".png");
            ScreenCapture.CaptureScreenshot(file);
            report.AppendLine("frame " + index + " " + Path.GetFullPath(file));
            Debug.Log("[StudioRuntimeCapture] frame " + index + " -> " + Path.GetFullPath(file));
            yield return new WaitForSecondsRealtime(interval);
        }

        yield return new WaitForSecondsRealtime(1f);
        File.WriteAllText(Path.Combine(dir, "runtime-capture-report.txt"), report.ToString(), new UTF8Encoding(false));
        Debug.Log("[StudioRuntimeCapture] done frames=" + count);
        if (quit) Application.Quit(0);
    }

    private static string GetArg(string[] args, string name, string fallback)
    {
        int index = Array.IndexOf(args, name);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : fallback;
    }

    private static int GetInt(string[] args, string name, int fallback)
    {
        int value;
        return int.TryParse(GetArg(args, name, string.Empty), out value) ? value : fallback;
    }

    private static float GetFloat(string[] args, string name, float fallback)
    {
        float value;
        return float.TryParse(GetArg(args, name, string.Empty), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out value) ? value : fallback;
    }
}
