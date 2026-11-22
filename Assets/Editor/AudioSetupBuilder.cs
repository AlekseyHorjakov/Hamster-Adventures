using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

/// <summary>
/// Идемпотентная настройка звука: папки, импорт-настройки SFX/музыки, микшер
/// (создаётся best-effort через внутренний API редактора) и сцена MainMenu
/// (AudioDirector с музыкой меню + UiClickHook).
/// Меню: Tools → Хомяк → Аудио: настроить меню.
/// Batch: -executeMethod AudioSetupBuilder.SetupFromBatch
/// </summary>
public static class AudioSetupBuilder
{
    private const string ScenePath = "Assets/Scenes/MainMenu.unity";
    private const string MusicPath = "Assets/Audio/Music/Music_Main.mp3";
    private const string MixerPath = "Assets/Audio/HamsterMixer.mixer";
    private const string SfxRoot = "Assets/Audio/Sfx";
    private const string DirectorName = "AudioDirector";

    private static readonly string[] SfxCategories =
    {
        "hit_light", "hit_heavy", "swing", "jump", "land", "hyena_growl", "enemy_death",
        "boss_slam", "whoosh_long", "phase_flash", "ui_hover", "ui_click", "ui_pause"
    };

    [MenuItem("Tools/Хомяк/Аудио: настроить меню")]
    public static void SetupMenu()
    {
        EnsureFolders();
        AssetDatabase.Refresh();

        ConfigureImportSettings();

        string mixerReport = TryCreateMixer(MixerPath);
        Debug.Log($"[AudioSetup] микшер: {mixerReport}");
        Debug.Log($"[AudioSetup] {SetDspBuffer(256)}");

        SetupMainMenuScene();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[AudioSetup] Готово: музыка меню подключена, массивы SFX заполнены из Assets/Audio/Sfx.");
    }

    /// <summary>Точка входа для Unity -executeMethod в batchmode.</summary>
    public static void SetupFromBatch()
    {
        try
        {
            SetupMenu();
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogError("[AudioSetup] ОШИБКА: " + e);
            EditorApplication.Exit(1);
        }
    }

    // ------------------------------------------------ антилаг: обрезка ведущей тишины

    private const float SilenceThreshold = 0.005f;   // ≈ −46 dBFS
    private const float MaxLeadingSilence = 0.010f;  // держим не больше 10 мс перед атакой

    [MenuItem("Tools/Хомяк/Аудио: убрать ведущую тишину (land)")]
    public static void TrimLandMenu()
    {
        int trimmed = TrimLandClips();
        Debug.Log($"[AudioSetup] land: обрезано клипов {trimmed}. Перезапустите «Аудио: настроить меню», чтобы сцена взяла _trim файлы.");
    }

    /// <summary>Batch: обрезать ведущую тишину в land-клипах, выставить DSP-буфер и пересобрать сцену меню.</summary>
    public static void TrimLandFromBatch()
    {
        try
        {
            int trimmed = TrimLandClips();
            string dsp = SetDspBuffer(256);
            Debug.Log($"[AudioSetup] trim: обработано {trimmed} клипов; {dsp}");
            SetupMenu();
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogError("[AudioSetup] ОШИБКА trim: " + e);
            EditorApplication.Exit(1);
        }
    }

    /// <summary>
    /// Замеряет ведущую тишину и пишет рядом обрезанный WAV `<имя>_trim.wav`.
    /// Исходники не удаляются и не перезаписываются; LoadClipsFor предпочитает _trim.
    /// </summary>
    private static int TrimLandClips()
    {
        var folder = $"{SfxRoot}/land";
        if (!AssetDatabase.IsValidFolder(folder)) return 0;

        int processed = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { folder }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetDirectoryName(path)?.Replace('\\', '/') != folder) continue;
            if (path.EndsWith("_trim.wav", StringComparison.OrdinalIgnoreCase)) continue;

            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null) continue;

            var samples = new float[clip.samples * clip.channels];
            if (!clip.GetData(samples, 0))
            {
                Debug.LogWarning($"[AudioSetup] {Path.GetFileName(path)}: GetData не удался (клип стримится?) — пропуск");
                continue;
            }

            int firstLoud = FindFirstLoudFrame(samples, clip.channels, SilenceThreshold);
            float leadingMs = firstLoud * 1000f / clip.frequency;
            int keepFrames = Mathf.Min(firstLoud, Mathf.RoundToInt(MaxLeadingSilence * clip.frequency));
            int startFrame = Mathf.Max(0, firstLoud - keepFrames);
            int outFrames = clip.samples - startFrame;
            if (outFrames <= 0) continue;

            var outSamples = new float[outFrames * clip.channels];
            Array.Copy(samples, startFrame * clip.channels, outSamples, 0, outSamples.Length);

            var outPath = $"{folder}/{Path.GetFileNameWithoutExtension(path)}_trim.wav";
            WriteWav16(outPath, outSamples, clip.frequency, clip.channels);

            Debug.Log($"[AudioSetup] {Path.GetFileName(path)}: ведущая тишина {leadingMs:F1} мс → оставлено {keepFrames * 1000f / clip.frequency:F1} мс, " +
                      $"длительность {clip.length:F3} с → {outFrames / (float)clip.frequency:F3} с, файл {Path.GetFileName(outPath)}");
            processed++;
        }

        if (processed > 0)
        {
            AssetDatabase.Refresh();
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { folder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith("_trim.wav", StringComparison.OrdinalIgnoreCase)) continue;
                if (AssetImporter.GetAtPath(path) is AudioImporter importer)
                {
                    var settings = importer.defaultSampleSettings;
                    settings.loadType = AudioClipLoadType.DecompressOnLoad;
                    settings.compressionFormat = AudioCompressionFormat.PCM;
                    settings.preloadAudioData = true;
                    importer.defaultSampleSettings = settings;
                    importer.forceToMono = true;
                    importer.SaveAndReimport();
                }
            }
        }

        return processed;
    }

    private static int FindFirstLoudFrame(float[] samples, int channels, float threshold)
    {
        int frames = channels > 0 ? samples.Length / channels : 0;
        for (int frame = 0; frame < frames; frame++)
        {
            float peak = 0f;
            for (int ch = 0; ch < channels; ch++)
            {
                peak = Mathf.Max(peak, Mathf.Abs(samples[frame * channels + ch]));
            }
            if (peak > threshold) return frame;
        }
        return 0;
    }

    /// <summary>Пишет 16-битный PCM WAV (без внешних зависимостей).</summary>
    private static void WriteWav16(string assetPath, float[] samples, int sampleRate, int channels)
    {
        int dataBytes = samples.Length * 2;
        using var stream = new MemoryStream(44 + dataBytes);
        using var writer = new BinaryWriter(stream);
        writer.Write(new[] { 'R', 'I', 'F', 'F' });
        writer.Write(36 + dataBytes);
        writer.Write(new[] { 'W', 'A', 'V', 'E' });
        writer.Write(new[] { 'f', 'm', 't', ' ' });
        writer.Write(16);
        writer.Write((short)1);              // PCM
        writer.Write((short)channels);
        writer.Write(sampleRate);
        writer.Write(sampleRate * channels * 2);
        writer.Write((short)(channels * 2));
        writer.Write((short)16);
        writer.Write(new[] { 'd', 'a', 't', 'a' });
        writer.Write(dataBytes);
        foreach (var sample in samples)
        {
            writer.Write((short)Mathf.Clamp(Mathf.RoundToInt(sample * 32767f), short.MinValue, short.MaxValue));
        }
        writer.Flush();

        var absolute = Path.Combine(Application.dataPath, assetPath.Substring("Assets/".Length));
        Directory.CreateDirectory(Path.GetDirectoryName(absolute) ?? Application.dataPath);
        File.WriteAllBytes(absolute, stream.ToArray());
    }

    /// <summary>DSP-буфер: 0 = Default, 256 = Best latency, 512 = Good latency, 1024 = Best performance.</summary>
    private static string SetDspBuffer(int requested)
    {
        try
        {
            var manager = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/AudioManager.asset")
                .FirstOrDefault(a => a != null && a.GetType().Name == "AudioManager");
            if (manager == null) return "DSP-буфер не изменён: AudioManager.asset не загрузился";

            var so = new SerializedObject(manager);
            var prop = so.FindProperty("m_RequestedDSPBufferSize");
            if (prop == null) return "DSP-буфер не изменён: нет свойства m_RequestedDSPBufferSize";

            int before = prop.intValue;
            if (before != requested)
            {
                prop.intValue = requested;
                so.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
            }
            return $"DSP-буфер: было {before}, стало {prop.intValue} (применяется после перезапуска редактора)";
        }
        catch (Exception e)
        {
            return "DSP-буфер не изменён: " + e.Message;
        }
    }

    // ------------------------------------------------------------------ папки

    private static void EnsureFolders()
    {
        EnsureFolder("Assets/Audio");
        EnsureFolder("Assets/Audio/Music");
        EnsureFolder(SfxRoot);
        foreach (var category in SfxCategories)
        {
            EnsureFolder($"{SfxRoot}/{category}");
        }
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        var name = Path.GetFileName(path);
        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }

    // ------------------------------------------------------------ импорт-настройки

    private static void ConfigureImportSettings()
    {
        int changed = 0;

        foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { SfxRoot }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (AssetImporter.GetAtPath(path) is not AudioImporter importer) continue;
            var settings = importer.defaultSampleSettings;
            bool dirty = false;
            if (settings.loadType != AudioClipLoadType.DecompressOnLoad) { settings.loadType = AudioClipLoadType.DecompressOnLoad; dirty = true; }
            if (settings.compressionFormat != AudioCompressionFormat.ADPCM) { settings.compressionFormat = AudioCompressionFormat.ADPCM; dirty = true; }
            if (!importer.forceToMono) { importer.forceToMono = true; dirty = true; }
            if (!settings.preloadAudioData) { settings.preloadAudioData = true; dirty = true; }
            if (!dirty) continue;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
            changed++;
        }

        var music = AssetImporter.GetAtPath(MusicPath) as AudioImporter;
        if (music != null)
        {
            var settings = music.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.Streaming;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.8f;
            music.defaultSampleSettings = settings;
            music.forceToMono = false;
            settings.preloadAudioData = false;
            music.SaveAndReimport();
            changed++;
        }

        Debug.Log($"[AudioSetup] импорт-настройки обновлены у {changed} файлов");
    }

    // --------------------------------------------------------- микшер (best effort)

    /// <summary>
    /// AudioMixer создаётся только внутренним API редактора (UnityEditor.Audio.AudioMixerController),
    /// который официально не публичен. Пробуем рефлексией; при неудаче НЕ пишем YAML руками
    /// и возвращаем текст с причиной — микшер тогда создаётся руками в редакторе.
    /// </summary>
    /// <summary>Добавляет дочерние шины в уже существующий HamsterMixer.mixer через CreateNewGroup.</summary>
    private static string TryAddGroups(string path, Type controllerType)
    {
        var wanted = new[] { "Music", "SFX", "UI", "Ambience" };
        var assets = AssetDatabase.LoadAllAssetsAtPath(path);
        var groups = assets.OfType<AudioMixerGroup>().Where(g => g != null).ToList();
        if (wanted.All(w => groups.Any(g => g.name == w))) return "OK: группы уже есть";

        var controller = assets.FirstOrDefault(a => a != null && controllerType.IsInstanceOfType(a));
        if (controller == null) return "НЕ СОЗДАНЫ: объект-контроллер микшера не найден в ассете";

        var master = controllerType.GetProperty("masterGroup", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            ?.GetValue(controller);
        if (master == null) return "НЕ СОЗДАНЫ: masterGroup = null";

        var create = controllerType.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .FirstOrDefault(m => m.Name == "CreateNewGroup");
        if (create == null) return "НЕ СОЗДАНЫ: метод CreateNewGroup не найден";

        var parameters = create.GetParameters();
        int created = 0;
        foreach (var groupName in wanted)
        {
            if (groups.Any(g => g.name == groupName)) continue;
            // сигнатура CreateNewGroup(bool, string) — параметры подбираем по типу, а не по позиции
            var args = parameters
                .Select(prm =>
                {
                    if (prm.ParameterType == typeof(string)) return (object)groupName;
                    if (prm.ParameterType == typeof(bool)) return false;
                    if (prm.ParameterType.IsInstanceOfType(master)) return master;
                    return prm.HasDefaultValue ? prm.DefaultValue : null;
                })
                .ToArray();
            try
            {
                create.Invoke(controller, args);
                created++;
            }
            catch (Exception e)
            {
                return "НЕ СОЗДАНЫ: CreateNewGroup(" + string.Join(", ", parameters.Select(x => x.ParameterType.Name)) + ") упал: " + (e.InnerException?.Message ?? e.Message);
            }
        }

        EditorUtility.SetDirty((UnityEngine.Object)controller);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        var afterGroups = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AudioMixerGroup>().Where(g => g != null).ToList();
        var report = afterGroups.Select(g => g.name);
        return $"OK: создано {created}; шины: {string.Join(", ", report)}";
    }
    /// <summary>
    /// CreateNewGroup не привязывает шину к Master автоматически (m_Children у Master пустой),
    /// поэтому дочерние группы получают родителя отдельным шагом через внутренний API.
    /// </summary>
    private static string TryParentGroupsToMaster(string path, Type controllerType)
    {
        var groupType = Type.GetType("UnityEditor.Audio.AudioMixerGroupController, UnityEditor");
        if (groupType == null) return "родитель не выставлен: тип AudioMixerGroupController недоступен";

        var assets = AssetDatabase.LoadAllAssetsAtPath(path);
        var controller = assets.FirstOrDefault(a => a != null && controllerType.IsInstanceOfType(a));
        if (controller == null) return "родитель не выставлен: контроллер не найден";

        var master = controllerType.GetProperty("masterGroup", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            ?.GetValue(controller);
        if (master == null || !groupType.IsInstanceOfType(master)) return "родитель не выставлен: masterGroup не найден";

        var parentProp = groupType.GetProperty("parentMixerGroup", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        var childrenProp = groupType.GetProperty("children", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (parentProp == null || childrenProp == null) return "родитель не выставлен: нет parentMixerGroup/children";

        var wanted = new[] { "Music", "SFX", "UI", "Ambience" };
        var groups = assets.OfType<AudioMixerGroup>()
            .Where(g => g != null && groupType.IsInstanceOfType(g) && wanted.Contains(g.name))
            .ToList();

        int parented = 0;
        foreach (var group in groups)
        {
            if (ReferenceEquals(parentProp.GetValue(group), master)) continue;
            parentProp.SetValue(group, master);
            parented++;
        }

        // синхронизируем список детей у Master
        var childArray = childrenProp.GetValue(master) as Array;
        var list = new List<AudioMixerGroup>();
        if (childArray != null) list.AddRange(childArray.Cast<AudioMixerGroup>());
        foreach (var group in groups)
        {
            if (!list.Contains(group)) list.Add(group);
        }
        var newArray = Array.CreateInstance(groupType, list.Count);
        for (int i = 0; i < list.Count; i++) newArray.SetValue(list[i], i);
        childrenProp.SetValue(master, newArray);

        EditorUtility.SetDirty((UnityEngine.Object)controller);
        EditorUtility.SetDirty((UnityEngine.Object)master);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return $"OK: к Master привязано {parented} шин, детей у Master: {list.Count}";
    }
    private static void LogMixerApi(Type t)
    {
        try
        {
            var props = t.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Select(x => x.Name)
                .Where(n => n.ToLowerInvariant().Contains("group") || n.ToLowerInvariant().Contains("master") || n.ToLowerInvariant().Contains("snapshot"))
                .Distinct().ToArray();
            var fields = t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Select(x => x.Name)
                .Where(n => n.ToLowerInvariant().Contains("group") || n.ToLowerInvariant().Contains("master") || n.ToLowerInvariant().Contains("snapshot"))
                .Distinct().ToArray();
            var methods = t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Select(x => x.Name)
                .Where(n => n.ToLowerInvariant().Contains("group") || n.ToLowerInvariant().Contains("snapshot"))
                .Distinct().ToArray();
            Debug.Log("[AudioSetup][API] props: " + string.Join(", ", props));
            Debug.Log("[AudioSetup][API] fields: " + string.Join(", ", fields));
            Debug.Log("[AudioSetup][API] methods: " + string.Join(", ", methods));
        }
        catch (Exception e)
        {
            Debug.LogWarning("[AudioSetup][API] дамп не удался: " + e.Message);
        }
    }
    private static string TryCreateMixer(string path)
    {
        var existingMixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(path);
        if (existingMixer != null)
        {
            bool hasChildren = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AudioMixerGroup>()
                .Any(g => g != null && g.name == "Music");
            if (hasChildren)
            {
                var t0 = TypeCache.GetTypesDerivedFrom<UnityEngine.Object>()
                    .FirstOrDefault(x => x.FullName == "UnityEditor.Audio.AudioMixerController");
                string parented = t0 != null ? TryParentGroupsToMaster(path, t0) : "родитель не выставлен: нет типа контроллера";
                return $"уже существует с группами ({path}) | {parented}";
            }

            var existingType = TypeCache.GetTypesDerivedFrom<UnityEngine.Object>()
                .FirstOrDefault(t => t.FullName == "UnityEditor.Audio.AudioMixerController");
            if (existingType == null) return "существует, но тип контроллера недоступен — группы добавьте вручную";
            string addResult = TryAddGroups(path, existingType);
            if (!addResult.StartsWith("OK", StringComparison.Ordinal)) LogMixerApi(existingType);
            string parentResult = TryParentGroupsToMaster(path, existingType);
            return addResult + " | " + parentResult;
        }

        Type controllerType = TypeCache.GetTypesDerivedFrom<UnityEngine.Object>()
            .FirstOrDefault(t => t.FullName == "UnityEditor.Audio.AudioMixerController");
        if (controllerType == null)
        {
            // запасной поиск: внутренний тип может не попасть в TypeCache по базовому типу
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                controllerType = asm.GetType("UnityEditor.Audio.AudioMixerController");
                if (controllerType != null) break;
            }
        }

        if (controllerType == null)
        {
            return "НЕ СОЗДАН: тип UnityEditor.Audio.AudioMixerController недоступен в этой версии Unity";
        }

        object controller = null;
        bool createdAsset = false;
        try
        {
            var create = controllerType.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                .FirstOrDefault(m => m.Name == "CreateMixerControllerAtPath"
                                     && m.GetParameters().Length == 1
                                     && m.GetParameters()[0].ParameterType == typeof(string));
            if (create == null)
            {
                return "НЕ СОЗДАН: метод CreateMixerControllerAtPath не найден (создайте HamsterMixer.mixer вручную)";
            }

            controller = create.Invoke(null, new object[] { path });
            if (controller == null)
            {
                return "НЕ СОЗДАН: CreateMixerControllerAtPath вернул null";
            }
            createdAsset = true;

            var masterProp = controllerType.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .FirstOrDefault(p => p.Name == "masterGroup");
            var master = masterProp?.GetValue(controller) as UnityEngine.Object;

            var addChild = controllerType.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .FirstOrDefault(m => m.Name == "AddChildGroupToGroup" && m.GetParameters().Length == 2);

            if (master == null || addChild == null)
            {
                return "НЕ СОЗДАН полностью: masterGroup/AddChildGroupToGroup недоступны — проверьте HamsterMixer.mixer вручную";
            }

            int groups = 0;
            foreach (var groupName in new[] { "Music", "SFX", "UI", "Ambience" })
            {
                addChild.Invoke(controller, new[] { master, (object)groupName });
                groups++;
            }

            EditorUtility.SetDirty((UnityEngine.Object)controller);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return $"создан с группами Master + {groups} дочерних (Music/SFX/UI/Ambience); эффекты (лимитер) и expose-параметры нужно добавить в окне микшера вручную";
        }
        catch (Exception e)
        {
            if (createdAsset && AssetDatabase.LoadAssetAtPath<AudioMixer>(path) != null)
            {
                // частично созданный файл убираем, чтобы повторный запуск был чистым
                AssetDatabase.DeleteAsset(path);
            }
            return "НЕ СОЗДАН (исключение): " + (e.InnerException?.Message ?? e.Message);
        }
    }

    // ------------------------------------------------------------ сцена MainMenu

    private static void SetupMainMenuScene()
    {
        if (!File.Exists(ScenePath))
        {
            Debug.LogWarning($"[AudioSetup] нет сцены {ScenePath} — шаг меню пропущен");
            return;
        }

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        var directorGo = GameObject.Find(DirectorName);
        if (directorGo == null)
        {
            directorGo = new GameObject(DirectorName);
        }

        var director = directorGo.GetComponent<AudioDirector>();
        if (director == null) director = directorGo.AddComponent<AudioDirector>();
        if (directorGo.GetComponent<UiClickHook>() == null) directorGo.AddComponent<UiClickHook>();

        var menuClip = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicPath);
        if (menuClip == null) Debug.LogWarning($"[AudioSetup] не найден клип {MusicPath}");

        var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
        var groups = mixer != null
            ? AssetDatabase.LoadAllAssetsAtPath(MixerPath).OfType<AudioMixerGroup>().ToList()
            : new List<AudioMixerGroup>();

        var so = new SerializedObject(director);
        so.FindProperty("menuMusic").objectReferenceValue = menuClip;
        so.FindProperty("menuMusicVolume").floatValue = 0.6f;
        so.FindProperty("menuSceneName").stringValue = "MainMenu";
        so.FindProperty("musicGroup").objectReferenceValue = groups.FirstOrDefault(g => g.name == "Music");
        so.FindProperty("sfxGroup").objectReferenceValue = groups.FirstOrDefault(g => g.name == "SFX");
        so.FindProperty("uiGroup").objectReferenceValue = groups.FirstOrDefault(g => g.name == "UI");

        AssignClips(so, "hitLight", "hit_light");
        AssignClips(so, "hitHeavy", "hit_heavy");
        AssignClips(so, "swing", "swing");
        AssignClips(so, "jump", "jump");
        AssignClips(so, "land", "land");
        AssignClips(so, "hyenaGrowl", "hyena_growl");
        AssignClips(so, "enemyDeath", "enemy_death");
        AssignClips(so, "bossSlam", "boss_slam");
        AssignClips(so, "whooshLong", "whoosh_long");
        AssignClips(so, "phaseFlash", "phase_flash");
        AssignClips(so, "uiHover", "ui_hover");
        AssignClips(so, "uiClick", "ui_click");
        AssignClips(so, "uiPause", "ui_pause");
        so.ApplyModifiedPropertiesWithoutUndo();

        EnsureAudioListener();
        int listeners = UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude).Length;
        if (listeners != 1)
        {
            Debug.LogWarning($"[AudioSetup] в сцене MainMenu AudioListener'ов: {listeners} (должен быть ровно 1 — на камере)");
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[AudioSetup] сцена MainMenu сохранена: {DirectorName} + UiClickHook, музыка {menuClip?.name ?? "НЕТ"}, групп микшера найдено: {groups.Count}");
    }

    /// <summary>В MainMenu нет AudioListener — без него звук не играет вообще. Вешаем на камеру сцены.</summary>
    private static void EnsureAudioListener()
    {
        if (UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude).Length > 0) return;

        var camera = UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude)
            .OrderBy(c => c.depth)
            .FirstOrDefault(c => c.CompareTag("MainCamera")) ??
            UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude).FirstOrDefault();

        if (camera != null)
        {
            camera.gameObject.AddComponent<AudioListener>();
            Debug.Log($"[AudioSetup] AudioListener добавлен на камеру '{camera.name}'");
        }
        else
        {
            Debug.LogWarning("[AudioSetup] в сцене MainMenu нет камеры — AudioListener не добавлен");
        }
    }
    private static void AssignClips(SerializedObject so, string propertyName, string category)
    {
        var property = so.FindProperty(propertyName);
        if (property == null)
        {
            Debug.LogWarning($"[AudioSetup] нет поля {propertyName} в AudioDirector");
            return;
        }

        var clips = LoadClipsFor(category);
        property.arraySize = clips.Count;
        for (int i = 0; i < clips.Count; i++)
        {
            property.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
        }
    }

    private static List<AudioClip> LoadClipsFor(string category)
    {
        var folder = $"{SfxRoot}/{category}";
        if (!AssetDatabase.IsValidFolder(folder)) return new List<AudioClip>();

        var all = AssetDatabase.FindAssets("t:AudioClip", new[] { folder })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => Path.GetDirectoryName(p)?.Replace('\\', '/') == folder)
            .OrderBy(p => p, StringComparer.Ordinal)
            .Select(AssetDatabase.LoadAssetAtPath<AudioClip>)
            .Where(c => c != null)
            .ToList();

        // Клипы с обрезанной ведущей тишиной (_trim.wav) приоритетнее исходников:
        // иначе в массиве окажется по два клипа на вариант и звук приземления задублируется.
        var trimmed = all.Where(c => c.name.EndsWith("_trim", StringComparison.OrdinalIgnoreCase)).ToList();
        return trimmed.Count > 0 ? trimmed : all;
    }
}









