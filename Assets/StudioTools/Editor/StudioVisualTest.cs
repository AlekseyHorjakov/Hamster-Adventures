#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Испытание 4: тестовая сцена-дубликат Level01_Full и визуальное исправление
/// (покрытие фона в широкой зоне озера). Не изменяет оригинальный уровень.
/// </summary>
public static class StudioVisualTest
{
    private const string Source = "Assets/Scenes/Level01_Full.unity";
    private const string Target = "Assets/StudioTools/Scenes/StudioVisualTest.unity";

    public static void Duplicate()
    {
        Directory.CreateDirectory("Assets/StudioTools/Scenes");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Target) != null)
        {
            AssetDatabase.DeleteAsset(Target);
        }
        if (!AssetDatabase.CopyAsset(Source, Target))
        {
            Debug.LogError("[StudioVisualTest] Не удалось скопировать сцену: " + Source);
            EditorApplication.Exit(1);
            return;
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[StudioVisualTest] OK duplicate -> " + Target);
        EditorApplication.Exit(0);
    }

    public static void ApplyLakeFix()
    {
        var scene = EditorSceneManager.OpenScene(Target, OpenSceneMode.Single);
        const float cx = 294f;
        const float cy = 6f;
        Make("Studio_Sky_Back", "Level01/Sky", cx, cy, -1000, 2.6f);
        Make("Studio_Mountains_Back", "Level01/Mountains", cx, cy - 1.5f, -980, 2.0f);
        Make("Studio_Forest_Back", "Level01/Forest", cx, cy - 2.5f, -960, 1.9f);
        Make("Studio_Foreground_Front", "Level01/Foreground", cx, cy - 4f, 900, 2.4f);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[StudioVisualTest] OK lake background applied");
        EditorApplication.Exit(0);
    }

    /// <summary>
    /// Итерация 2 (Art Director). Исправляет дефект итерации 1: спрайт переднего плана
    /// (Studio_Foreground_Front) шириной уже кадра давал жёсткие вертикальные края и зазоры
    /// по бокам кадра. Увеличиваем масштаб до перекрытия ширины кадра и опускаем панель,
    /// чтобы верхняя кромка ушла к нижней границе. Оригинальный уровень не трогается.
    /// </summary>
    public static void ApplyLakeFixV2()
    {
        var scene = EditorSceneManager.OpenScene(Target, OpenSceneMode.Single);
        var fg = GameObject.Find("Studio_Foreground_Front");
        if (fg == null)
        {
            Debug.LogError("[StudioVisualTest] Не найден Studio_Foreground_Front — итерация 1 не применена?");
            EditorApplication.Exit(1);
            return;
        }
        // итерация 1: scale 2.4 -> панель 1375 px из 1600 px. Нужен перекрывающий масштаб.
        fg.transform.localScale = Vector3.one * 3.2f;
        // центр панели в итерации 1 был y=2.0; опускаем на 1.6 unit, чтобы верхняя кромка
        // ушла из зоны воды к самому низу кадра.
        fg.transform.position = new Vector3(294f, 0.4f, 0f);
        Debug.Log("[StudioVisualTest] OK lake foreground fixed (iter2)");
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        EditorApplication.Exit(0);
    }

    private static void Make(string name, string resource, float x, float y, int order, float scale)
    {
        var sprite = Resources.Load<Sprite>(resource);
        if (sprite == null)
        {
            Debug.LogError("[StudioVisualTest] Не найден спрайт " + resource);
            return;
        }
        var go = new GameObject(name);
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = order;
        go.transform.position = new Vector3(x, y, 0f);
        go.transform.localScale = Vector3.one * scale;
    }
}
#endif
