using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Собирает Windows-билд первой зоны полного уровня.</summary>
public static class Level01Zone1Build
{
    private const string MenuScenePath = "Assets/Scenes/MainMenu.unity";
    private const string LevelScenePath = "Assets/Scenes/Level01_Full.unity";
    private const string OutputDirectory = "D:/Build/HamsterAdventures_Level01_Zone1";
    private const string OutputExe = OutputDirectory + "/HamsterAdventures_Level01_Zone1.exe";

    [MenuItem("Tools/Хомяк/СБОРКА: Windows — Зона I")]
    public static void BuildWindows64()
    {
        string[] scenes = { MenuScenePath, LevelScenePath };
        if (scenes.Any(scene => AssetDatabase.LoadAssetAtPath<SceneAsset>(scene) == null))
        {
            Debug.LogError("[Zone1Build] Нет одной из сцен: " + string.Join(", ", scenes));
            EditorApplication.Exit(1);
            return;
        }

        Directory.CreateDirectory(OutputDirectory);

        PlayerSettings.productName = "Hamster Adventures";
        PlayerSettings.bundleVersion = "zone1-" + System.DateTime.Now.ToString("MMdd-HHmm");
        PlayerSettings.defaultScreenWidth = 1600;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = OutputExe,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;
        if (summary.result == BuildResult.Succeeded)
        {
            WriteBuildInfo();
            Debug.Log($"[Zone1Build] Готово: {OutputExe}, {summary.totalSize / (1024f * 1024f):0.0} МБ");
            EditorApplication.Exit(0);
        }
        else
        {
            Debug.LogError("[Zone1Build] Ошибка сборки: " + summary.result + " errors=" + summary.totalErrors);
            EditorApplication.Exit(1);
        }
    }

    private static void WriteBuildInfo()
    {
        string controls = string.Join("\n", new[]
        {
            "HAMSTER ADVENTURES — УРОВЕНЬ 01 (комнаты 01–18, босс)",
            "",
            "ЗАПУСК",
            "HamsterAdventures_Level01_Zone1.exe",
            "",
            "УПРАВЛЕНИЕ",
            "Хомяк: A/D — движение, W — прыжок, F — атака, R — бросок, Q — супер, E — взаимодействие.",
            "Хомячиха: J/L — движение, I — прыжок, K — атака, P — бросок, U — супер, O — взаимодействие.",
            "",
            "МАРШРУТ",
            "Зона I (01–05): лагерь, лесная поляна, тренировочная площадка, старый мост.",
            "Зона II (06–10): берег озера, мелководье, островки, переправа, водопад.",
            "Зона III (11–16): вход в лес, засада гиен, лесная арена, стоянка, опасная тропа, преддверие арены.",
            "Зона IV (17–18): арена босса, выход.",
            "",
            "БОСС (комната 17)",
            "1. Войти на арену: ворота закрываются, начинается бой.",
            "2. Фаза 1 (100–66% HP): медленные удары, босс ходит по арене.",
            "3. Фаза 2 (66%): босс крупнее, красное свечение, быстрее, прыжковые атаки, вспышка при смене фазы.",
            "4. Фаза 3 (33%): босс улетает вверх за экран; на земле появляется круг-маркер —",
            "   из него бьёт метеорит: тряска камеры, урон по площади. Отходить от маркера!",
            "5. После смерти босса открываются ворота выхода (x≈661), дальше комната 18 и финиш.",
            "",
            "ЧЕКПОИНТЫ",
            "0 — лагерь, 1 — берег озера, 2 — вход в лес, 3 — преддверие арены,",
            "4 — переправа (x≈318), 5 — стоянка (x≈520).",
            "",
            "ВОДА И ПАДЕНИЯ",
            "Падение в воду в озере и на переправе возвращает к последнему чекпоинту.",
            "Щука на переправе перелетает через промежуток: не стойте под дугой, удар снимает половину HP.",
            "",
            "ЧТО ПРОВЕРИТЬ",
            "- Проходимость всего маршрута в соло и вдвоём.",
            "- Смену фаз босса на 66% и 33% HP, вспышку и неуязвимость 1 с.",
            "- Суперудар фазы 3: маркер на земле, удар, тряска, урон в радиусе 4.",
            "- Музыку в главном меню и затухание при старте игры.",
            "- Звук ударов, прыжков, рычания и удара босса по земле."
        });
        File.WriteAllText(Path.Combine(OutputDirectory, "КАК_ТЕСТИРОВАТЬ.txt"), controls);
    }
}
