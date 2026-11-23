using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Масштаб монет по фактическому спрайту: высота ровно 0.5 юнита, а не по константе PPU.</summary>
public static class CoinScaleFix
{
    [MenuItem("Tools/Хомяк/Монеты: масштаб 0.5 юнита по спрайту")]
    public static void Apply()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Level01_Full.unity", OpenSceneMode.Single);

        // Префаб.
        const string prefabPath = "Assets/Prefabs/Level/Zone1/Coin.prefab";
        GameObject contents = PrefabUtility.LoadPrefabContents(prefabPath);
        SpriteRenderer pr = contents.GetComponentInChildren<SpriteRenderer>();
        if (pr != null && pr.sprite != null)
        {
            float s = 0.5f / Mathf.Max(0.01f, pr.sprite.bounds.size.y);
            contents.transform.localScale = Vector3.one * s;
            Debug.Log("[CoinScale] префаб: спрайт " + pr.sprite.bounds.size.y.ToString("F2") + " ед → масштаб " + s.ToString("F3"));
        }
        PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
        PrefabUtility.UnloadPrefabContents(contents);

        int fixedCount = 0;
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t == null || !t.name.StartsWith("Z1Coin")) continue;
            SpriteRenderer r = t.GetComponent<SpriteRenderer>() ?? t.GetComponentInChildren<SpriteRenderer>();
            if (r == null || r.sprite == null) continue;
            float s = 0.5f / Mathf.Max(0.01f, r.sprite.bounds.size.y);
            t.localScale = Vector3.one * s;
            fixedCount++;
        }

        Debug.Log("[CoinScale] экземпляров выправлено: " + fixedCount);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }
}
