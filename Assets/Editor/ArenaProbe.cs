using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Диагностика импорта спрайтов арены и геометрии префабов персонажей.</summary>
public static class ArenaProbe
{
    public static void DumpFromCommandLine()
    {
        try { Run(); EditorApplication.Exit(0); }
        catch (System.Exception e) { Debug.LogError("[ArenaProbe] " + e); EditorApplication.Exit(1); }
    }

    [MenuItem("Tools/Хомяк/Арена: проба спрайтов и префабов")]
    public static void Run()
    {
        var sb = new StringBuilder();
        sb.AppendLine("[ArenaProbe] --- спрайты арены ---");
        foreach (string path in new[]
                 {
                     "Assets/Art/Level01/Arena/ArenaFloor_Plane_A.png",
                     "Assets/Art/Level01/Arena/ArenaFloor_FarShadow.png",
                     "Assets/Resources/Level01/ArenaFence.png",
                     "Assets/Resources/Level01/Sky.png",
                     "Assets/Resources/Level01/Mountains.png",
                     "Assets/Resources/Level01/Forest.png"
                 })
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                sb.AppendLine("[ArenaProbe] " + path + " = NULL");
                continue;
            }

            sb.AppendLine($"[ArenaProbe] {System.IO.Path.GetFileName(path),-28} pivot=({sprite.pivot.x:F3},{sprite.pivot.y:F3}) " +
                          $"rect={sprite.rect.width}x{sprite.rect.height} ppu={sprite.pixelsPerUnit} " +
                          $"bounds=({sprite.bounds.min.x:F2}..{sprite.bounds.max.x:F2} / {sprite.bounds.min.y:F2}..{sprite.bounds.max.y:F2})");
        }

        sb.AppendLine("[ArenaProbe] --- префабы персонажей ---");
        foreach (string path in new[] { "Assets/Prefabs/Hyena.prefab", "Assets/Prefabs/Hamster.prefab", "Assets/Prefabs/HamsterGirl.prefab" })
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                sb.AppendLine("[ArenaProbe] " + path + " = NULL");
                continue;
            }

            sb.AppendLine($"[ArenaProbe] {prefab.name}: rootScale={prefab.transform.localScale} rootPos={prefab.transform.localPosition}");
            foreach (Transform child in prefab.GetComponentsInChildren<Transform>(true))
                sb.AppendLine($"[ArenaProbe]    {child.name,-16} localPos={child.localPosition} localScale={child.localScale}");

            foreach (Collider2D collider in prefab.GetComponentsInChildren<Collider2D>(true))
                sb.AppendLine($"[ArenaProbe]    collider {collider.name,-16} {collider.GetType().Name} size={GetSize(collider)} offset={GetOffset(collider)} enabled={collider.enabled}");
        }

        sb.AppendLine("[ArenaProbe] --- сцена: корни персонажей ---");
        EditorSceneManager.OpenScene("Assets/Scenes/Arena_Pilot.unity", OpenSceneMode.Single);
        foreach (string name in new[] { "Hamster", "HamsterGirl", "Hyena_01", "Hyena_02" })
        {
            GameObject go = null;
            foreach (GameObject candidate in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include))
            {
                if (candidate.name == name)
                {
                    go = candidate;
                    break;
                }
            }

            if (go == null)
            {
                sb.AppendLine("[ArenaProbe] " + name + " не найден");
                continue;
            }

            bool wasActive = go.activeSelf;
            go.SetActive(true);
            Physics2D.SyncTransforms();
            var collider = go.GetComponent<Collider2D>();
            var renderer = go.GetComponentInChildren<SpriteRenderer>(true);
            sb.AppendLine($"[ArenaProbe] {name}: pos={go.transform.position} scale={go.transform.lossyScale} " +
                          $"collider={(collider == null ? "NULL" : collider.bounds.min.y + ".." + collider.bounds.max.y)} " +
                          $"spriteBottom={(renderer == null || renderer.sprite == null ? 0f : renderer.bounds.min.y)} " +
                          $"spriteName={(renderer == null || renderer.sprite == null ? "NULL" : renderer.sprite.name)}");
            go.SetActive(wasActive);
        }

        Debug.Log(sb.ToString());
    }

    private static string GetSize(Collider2D collider)
    {
        if (collider is BoxCollider2D box)
            return box.size.ToString();

        return "-";
    }

    private static string GetOffset(Collider2D collider)
    {
        if (collider is BoxCollider2D box)
            return box.offset.ToString();

        return "-";
    }
}
