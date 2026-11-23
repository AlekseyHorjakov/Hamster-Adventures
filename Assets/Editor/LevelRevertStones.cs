using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Откат самодельных коллайдеров камней (были 0.1 толщиной — герой проваливался/парил),
/// жёсткий лимит 6 жёлудей на уровень, принудительный масштаб монет 0.5 юнита.
/// </summary>
public static class LevelRevertStones
{
    [MenuItem("Tools/Хомяк/Откат: коллайдеры камней, жёлуди 6, монеты 0.5")]
    public static void Apply()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Level01_Full.unity", OpenSceneMode.Single);
        Physics2D.SyncTransforms();

        // 1. Коллайдеры камней: было 0.1 по высоте — вернуть нормальную опору по визуалу.
        int stones = 0;
        foreach (SpriteRenderer r in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (r == null || r.sprite == null) continue;
            string sName = r.sprite.name;
            bool isStone = sName.StartsWith("Stone") || sName.StartsWith("Rock") || sName.StartsWith("RiverRock") ||
                           sName.StartsWith("SteppingStone") || sName.StartsWith("Island") ||
                           (r.transform.parent != null && r.transform.parent.name.StartsWith("Z2Fix_")) ||
                           r.gameObject.name.StartsWith("Z2Fix_");
            if (!isStone) continue;

            BoxCollider2D box = r.GetComponentInParent<BoxCollider2D>();
            if (box == null || box.isTrigger) continue;
            if (box.size.y > 0.3f) continue;   // трогаем только то, что я испортил (0.1)

            Vector3 parentScale = box.transform.lossyScale;
            Bounds b = r.bounds;
            box.size = new Vector2(b.size.x / Mathf.Max(0.01f, Mathf.Abs(parentScale.x)),
                                   0.7f / Mathf.Max(0.01f, Mathf.Abs(parentScale.y)));
            box.offset = new Vector2((b.center.x - box.transform.position.x) / Mathf.Max(0.01f, parentScale.x), -0.3f);
            EditorUtility.SetDirty(box);
            stones++;
        }

        // 2. Жёлуди: строго 6 на уровень.
        var rewards = Object.FindObjectsByType<RewardPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(x => x != null && x.GetComponentInChildren<SpriteRenderer>() != null)
            .OrderBy(x => x.transform.position.x)
            .ToArray();
        int acornsRemoved = 0;
        for (int i = 6; i < rewards.Length; i++)
        {
            Object.DestroyImmediate(rewards[i].gameObject);
            acornsRemoved++;
        }

        // 3. Монеты: масштаб от спрайта.
        int coins = 0;
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t == null || !t.name.StartsWith("Z1Coin")) continue;
            SpriteRenderer r = t.GetComponent<SpriteRenderer>() ?? t.GetComponentInChildren<SpriteRenderer>();
            if (r == null || r.sprite == null) continue;
            float s = 0.5f / Mathf.Max(0.01f, r.sprite.bounds.size.y);
            t.localScale = Vector3.one * s;
            coins++;
        }

        Debug.Log("[Revert] камней: " + stones + ", желудей удалено: " + acornsRemoved +
                  " (осталось " + Mathf.Min(6, rewards.Length) + "), монет выправлено: " + coins);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }
}
