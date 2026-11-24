using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>
/// StudioCapture — редакторный рендер кадров сцены в batch-режиме.
/// Запуск: Unity.exe -batchmode -projectPath <p> -executeMethod StudioCapture.Run
///         -studioShots <job.json> -logFile <log>
/// ВАЖНО: НЕ передавать -nographics, иначе camera.Render падает (0xC0000005).
/// Скрипт НЕ сохраняет сцену и не меняет ассеты.
/// </summary>
public static class StudioCapture
{
    [Serializable]
    public class Shot
    {
        public string name;
        public float cameraX;
        public float cameraY;
        public float orthographicSize = 10f;
        public string[] hideNames;
    }

    [Serializable]
    public class Job
    {
        public string scene;
        public string outputDir;
        public int width = 1600;
        public int height = 900;
        public Shot[] shots;
    }

    [Serializable]
    public class ShotResult
    {
        public string name;
        public string path;
        public int width;
        public int height;
        public long bytes;
    }

    [Serializable]
    public class Stats
    {
        public string scene;
        public int roots;
        public int spriteRenderers;
        public int particleSystems;
        public int canvases;
        public int colliders2D;
        public string[] rootNames;
    }

    [Serializable]
    public class Result
    {
        public bool ok;
        public string error;
        public Stats stats;
        public ShotResult[] shots;
        public long durationMs;
    }

    [MenuItem("Tools/Хомяк/Студия: снимок текущего вида")]
    public static void CaptureCurrentView()
    {
        var camera = Camera.main ?? UnityEngine.Object.FindFirstObjectByType<Camera>();
        if (camera == null)
        {
            Debug.LogError("[StudioCapture] В сцене нет камеры.");
            return;
        }
        string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "StudioShots");
        Directory.CreateDirectory(dir);
        string file = Path.Combine(dir, "viewport_" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".png");
        RenderCamera(camera, camera.orthographicSize, file, 1600, 900);
        Debug.Log("[StudioCapture] сохранено: " + file);
    }

    public static void Run()
    {
        var started = Stopwatch.StartNew();
        var result = new Result { ok = false, shots = new ShotResult[0], error = null };
        try
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-studioShots");
            if (index < 0 || index + 1 >= args.Length)
            {
                Fail(result, "Не передан аргумент -studioShots <job.json>");
                return;
            }

            string jobPath = args[index + 1];
            if (!File.Exists(jobPath))
            {
                Fail(result, "Файл задания не найден: " + jobPath);
                return;
            }

            var job = JsonUtility.FromJson<Job>(File.ReadAllText(jobPath));
            if (job == null || string.IsNullOrEmpty(job.scene) || job.shots == null || job.shots.Length == 0)
            {
                Fail(result, "Некорректное задание: нужны scene и shots[].");
                return;
            }

            if (!File.Exists(Path.Combine(Directory.GetCurrentDirectory(), job.scene)))
            {
                Fail(result, "Сцена не найдена в проекте: " + job.scene);
                return;
            }

            Directory.CreateDirectory(job.outputDir);
            var scene = EditorSceneManager.OpenScene(job.scene, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Fail(result, "Не удалось открыть сцену: " + job.scene);
                return;
            }

            var cameras = UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)
                .Where(camera => camera != null && camera.enabled && camera.gameObject.activeInHierarchy)
                .ToArray();
            Camera main = Camera.main ?? cameras.FirstOrDefault();
            if (main == null)
            {
                Fail(result, "В сцене нет активной камеры.");
                return;
            }

            result.stats = new Stats
            {
                scene = scene.name,
                roots = scene.GetRootGameObjects().Length,
                spriteRenderers = UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Length,
                particleSystems = UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Length,
                canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Length,
                colliders2D = UnityEngine.Object.FindObjectsByType<Collider2D>(FindObjectsSortMode.None).Length,
                rootNames = scene.GetRootGameObjects().Select(go => go.name).Take(120).ToArray()
            };

            var states = cameras.ToDictionary(camera => camera, camera => camera.enabled);
            var shots = new List<ShotResult>();
            try
            {
                foreach (var shot in job.shots)
                {
                    string name = string.IsNullOrEmpty(shot.name) ? "shot" : shot.name;
                    var hidden = new List<GameObject>();
                    if (shot.hideNames != null)
                    {
                        foreach (string hideName in shot.hideNames)
                        {
                            if (string.IsNullOrEmpty(hideName)) continue;
                            var target = GameObject.Find(hideName);
                            if (target != null && target.activeSelf)
                            {
                                target.SetActive(false);
                                hidden.Add(target);
                            }
                        }
                    }

                    try
                    {
                        foreach (var camera in cameras) camera.enabled = camera == main;
                        main.orthographic = true;
                        main.orthographicSize = shot.orthographicSize <= 0f ? 10f : shot.orthographicSize;
                        main.transform.position = new Vector3(shot.cameraX, shot.cameraY, main.transform.position.z);
                        string file = Path.Combine(job.outputDir, name + ".png");
                        RenderCamera(main, main.orthographicSize, file, job.width, job.height);
                        shots.Add(new ShotResult
                        {
                            name = name,
                            path = Path.GetFullPath(file),
                            width = job.width,
                            height = job.height,
                            bytes = new FileInfo(file).Length
                        });
                        Debug.Log("[StudioCapture] shot " + name + " -> " + file);
                    }
                    finally
                    {
                        foreach (var restore in hidden)
                        {
                            if (restore != null) restore.SetActive(true);
                        }
                    }
                }
            }
            finally
            {
                foreach (var pair in states) pair.Key.enabled = pair.Value;
            }

            result.ok = shots.Count == job.shots.Length;
            result.shots = shots.ToArray();
            result.durationMs = started.ElapsedMilliseconds;
            WriteResult(job.outputDir, result);
            Debug.Log("[StudioCapture] OK shots=" + shots.Count + " durationMs=" + result.durationMs);
            EditorApplication.Exit(result.ok ? 0 : 2);
        }
        catch (Exception error)
        {
            result.ok = false;
            result.error = error.ToString();
            result.durationMs = started.ElapsedMilliseconds;
            WriteResult(SafeOutputDir(), result);
            Debug.LogError("[StudioCapture] FAILED: " + error);
            EditorApplication.Exit(1);
        }
    }

    private static void RenderCamera(Camera camera, float orthographicSize, string file, int width, int height)
    {
        var renderTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        try
        {
            bool wasEnabled = camera.enabled;
            camera.enabled = true;
            camera.orthographic = true;
            camera.orthographicSize = orthographicSize <= 0f ? 10f : orthographicSize;
            camera.aspect = (float)width / Mathf.Max(1, height);
            camera.targetTexture = renderTexture;
            camera.Render();
            camera.Render();
            RenderTexture.active = renderTexture;
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            texture.Apply();
            File.WriteAllBytes(file, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            RenderTexture.active = null;
            camera.targetTexture = null;
            camera.enabled = wasEnabled;
        }
        finally
        {
            renderTexture.Release();
        }
    }

    private static void Fail(Result result, string message)
    {
        result.ok = false;
        result.error = message;
        result.durationMs = 0;
        WriteResult(SafeOutputDir(), result);
        Debug.LogError("[StudioCapture] " + message);
        EditorApplication.Exit(1);
    }

    private static string SafeOutputDir()
    {
        try
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-studioShots");
            if (index >= 0 && index + 1 < args.Length && File.Exists(args[index + 1]))
            {
                var job = JsonUtility.FromJson<Job>(File.ReadAllText(args[index + 1]));
                if (job != null && !string.IsNullOrEmpty(job.outputDir))
                {
                    Directory.CreateDirectory(job.outputDir);
                    return job.outputDir;
                }
            }
        }
        catch
        {
            // ignore
        }
        return Path.Combine(Directory.GetCurrentDirectory(), "StudioCaptureResult");
    }

    private static void WriteResult(string outputDir, Result result)
    {
        try
        {
            Directory.CreateDirectory(outputDir);
            File.WriteAllText(Path.Combine(outputDir, "capture-result.json"), JsonUtility.ToJson(result, true), new UTF8Encoding(false));
        }
        catch (Exception error)
        {
            Debug.LogError("[StudioCapture] result write failed: " + error.Message);
        }
    }
}
