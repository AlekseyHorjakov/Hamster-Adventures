using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Жёлуди: уменьшить до 0.65 юнита и оставить мало (бонус +20% HP).
/// Монеты: префаб Coin (8 кадров вращения) и расстановка по всему маршруту.
/// </summary>
public static class LevelCoinsAndAcorns
{
    private const string ScenePath = "Assets/Scenes/Level01_Full.unity";
    private const string CoinPrefabPath = "Assets/Prefabs/Level/Zone1/Coin.prefab";

    [MenuItem("Tools/Хомяк/Монеты и жёлуди: префаб, расстановка, размер")]
    public static void Apply()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Physics2D.SyncTransforms();

        GameObject coinPrefab = BuildCoinPrefab();
        if (coinPrefab == null) return;

        Transform rooms = GameObject.Find("Rooms").transform;

        // Чистим прошлые проходы.
        foreach (Transform room in rooms.Cast<Transform>().ToArray())
            foreach (Transform child in room.Cast<Transform>().ToArray())
                if (child.name.StartsWith("Z1Coin_"))
                    Object.DestroyImmediate(child.gameObject);

        // 1. Жёлуди: масштаб до 0.65 юнита и оставляем не больше 6 на уровень.
        int acornsKept = 0, acornsRemoved = 0;
        foreach (RewardPickup reward in Object.FindObjectsByType<RewardPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None).Reverse())
        {
            SpriteRenderer r = reward.GetComponentInChildren<SpriteRenderer>();
            if (r == null || r.sprite == null) continue;

            if (acornsKept >= 6)
            {
                Object.DestroyImmediate(reward.gameObject);
                acornsRemoved++;
                continue;
            }
            float s = 0.65f / Mathf.Max(0.01f, r.sprite.bounds.size.y);
            reward.transform.localScale = Vector3.one * s;
            acornsKept++;
        }

        // 2. Монеты: по всей длине маршрута, небольшими группами по 3–5.
        RoomDefinition[] defs = AssetDatabase.FindAssets("t:RoomDefinition")
            .Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<RoomDefinition>)
            .Where(d => d != null)
            .OrderBy(d => d.RoomId)
            .ToArray();

        int coins = 0;
        foreach (RoomDefinition def in defs)
        {
            Transform room = rooms.Cast<Transform>().FirstOrDefault(t => t.name.Contains("Room_" + def.RoomId.ToString("00")));
            if (room == null) continue;

            float width = def.WorldMaxX - def.WorldMinX;
            int groups = Mathf.Clamp(Mathf.RoundToInt(width / 12f), 1, 4);
            for (int g = 0; g < groups; g++)
            {
                float x = def.WorldMinX + 6f + g * (width - 12f) / Mathf.Max(1, groups - 1);
                float top = FloorTopAt(x);
                if (top < -50f) continue;

                int inGroup = 3 + (g % 2);
                for (int i = 0; i < inGroup; i++)
                {
                    GameObject coin = (GameObject)PrefabUtility.InstantiatePrefab(coinPrefab);
                    coin.name = "Z1Coin";
                    coin.transform.SetParent(room, true);
                    coin.transform.position = new Vector3(x + i * 0.7f, top + 1.0f, 0f);
                    coins++;
                }
            }
        }

        Debug.Log("[Coins] желудей оставлено: " + acornsKept + " (удалено " + acornsRemoved + "), монет поставлено: " + coins);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    private static GameObject BuildCoinPrefab()
    {
        Sprite frame = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Level01/Coins/Coin_01.png");
        if (frame == null)
        {
            Debug.LogWarning("[Coins] нет нарезанных кадров монеты");
            return null;
        }

        GameObject root = new GameObject("Coin");
        SpriteRenderer r = root.AddComponent<SpriteRenderer>();
        r.sprite = frame;
        r.sortingLayerName = "Ground";
        r.sortingOrder = 9;

        CircleCollider2D circle = root.AddComponent<CircleCollider2D>();
        circle.isTrigger = true;
        circle.radius = 0.3f;

        // Компонент подбора от Gameplay Programmer.
        System.Type coinType = System.AppDomain.CurrentDomain.GetAssemblies()
            .SelectMany(a => a.GetTypes())
            .FirstOrDefault(t => t.Name == "Coin");
        if (coinType != null)
            root.AddComponent(coinType);
        else
            Debug.LogWarning("[Coins] не найден тип Coin — префаб без компонента подбора");

        string dir = System.IO.Path.GetDirectoryName(CoinPrefabPath);
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/Prefabs/Level/Zone1", "Coins");
        PrefabUtility.SaveAsPrefabAsset(root, CoinPrefabPath);
        Object.DestroyImmediate(root);

        return AssetDatabase.LoadAssetAtPath<GameObject>(CoinPrefabPath);
    }

    private static float FloorTopAt(float x)
    {
        RaycastHit2D[] hits = Physics2D.RaycastAll(new Vector2(x, 14f), Vector2.down, 60f);
        float best = -1000f;
        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null || hit.collider.isTrigger) continue;
            if (hit.collider.GetComponent<HyenaAI>() != null) continue;
            if (hit.collider.bounds.max.y > best) best = hit.collider.bounds.max.y;
        }
        return best;
    }
}
