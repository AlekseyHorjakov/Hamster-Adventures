using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Статистика забега: монеты и побеждённые враги. Живёт как статический слой
/// (в стиле <see cref="GameProgress"/>), поэтому не требует сценовых ссылок
/// и переживает переходы между комнатами одной сцены.
///
/// Значения переживают перезапуск приложения через PlayerPrefs и сбрасываются
/// при входе в главное меню — то есть «за забег», а не «за всё время».
/// </summary>
public static class RunStats
{
    private const string CoinsKey = "run.coins";
    private const string KillsKey = "run.kills";
    private const string MenuSceneName = "MainMenu";

    /// <summary>Собрано монет в текущем забеге.</summary>
    public static int Coins { get; private set; }

    /// <summary>Побеждено врагов в текущем забеге.</summary>
    public static int Kills { get; private set; }

    /// <summary>Изменились монеты или убийства (для HUD/экрана итогов).</summary>
    public static event Action Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        Load();

        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == MenuSceneName)
            ResetRun();
    }

    public static void AddCoin(int amount = 1)
    {
        if (amount <= 0)
            return;

        Coins += amount;
        Save();

        if (Changed != null)
            Changed();
    }

    public static void AddKill(int amount = 1)
    {
        if (amount <= 0)
            return;

        Kills += amount;
        Save();

        if (Changed != null)
            Changed();
    }

    /// <summary>Новый забег: счётчики обнуляются.</summary>
    public static void ResetRun()
    {
        Coins = 0;
        Kills = 0;
        Save();

        if (Changed != null)
            Changed();
    }

    /// <summary>Строка для экрана итогов: «Монеты: X · Побеждено: Y».</summary>
    public static string Summary()
    {
        return "Монеты: " + Coins + " · Побеждено: " + Kills;
    }

    private static void Load()
    {
        Coins = Mathf.Max(0, PlayerPrefs.GetInt(CoinsKey, 0));
        Kills = Mathf.Max(0, PlayerPrefs.GetInt(KillsKey, 0));
    }

    private static void Save()
    {
        PlayerPrefs.SetInt(CoinsKey, Coins);
        PlayerPrefs.SetInt(KillsKey, Kills);
    }
}
