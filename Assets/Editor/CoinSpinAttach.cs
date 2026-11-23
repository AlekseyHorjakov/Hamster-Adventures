using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Добавляет процедурное вращение монете из моего префаба (CoinSpinVisual).</summary>
public static class CoinSpinAttach
{
    [MenuItem("Tools/Хомяк/Монеты: добавить вращение в префаб")]
    public static void Apply()
    {
        const string path = "Assets/Prefabs/Level/Zone1/Coin.prefab";
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            Debug.LogWarning("[CoinSpin] нет префаба " + path);
            return;
        }

        GameObject contents = PrefabUtility.LoadPrefabContents(path);
        System.Type spin = System.AppDomain.CurrentDomain.GetAssemblies()
            .SelectMany(a => { try { return a.GetTypes(); } catch { return new System.Type[0]; } })
            .FirstOrDefault(t => t.Name == "CoinSpinVisual");

        if (spin == null)
        {
            Debug.LogWarning("[CoinSpin] тип CoinSpinVisual не найден");
        }
        else if (contents.GetComponent(spin) == null)
        {
            contents.AddComponent(spin);
            Debug.Log("[CoinSpin] вращение добавлено в префаб монеты");
        }

        PrefabUtility.SaveAsPrefabAsset(contents, path);
        PrefabUtility.UnloadPrefabContents(contents);
    }
}
