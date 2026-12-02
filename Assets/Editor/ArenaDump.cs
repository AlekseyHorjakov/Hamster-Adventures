using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Диагностический дамп сцены арены: что реально стоит, где и в каком слое сортировки.</summary>
public static class ArenaDump
{
    [MenuItem("Tools/Хомяк/Арена: дамп сцены")]
    public static void Dump()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Arena_Pilot.unity", OpenSceneMode.Single);

        var sb = new StringBuilder();
        sb.AppendLine("[ArenaDump] --- SpriteRenderer ---");

        SpriteRenderer[] renderers = Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include);
        foreach (SpriteRenderer renderer in renderers)
        {
            Bounds b = renderer.bounds;
            sb.AppendLine($"[ArenaDump] {renderer.transform.name,-26} sprite={(renderer.sprite == null ? "NULL" : renderer.sprite.name),-28} " +
                          $"pos=({renderer.transform.position.x:F2},{renderer.transform.position.y:F2}) " +
                          $"bounds=({b.min.x:F2}..{b.max.x:F2} / {b.min.y:F2}..{b.max.y:F2}) " +
                          $"layer={renderer.sortingLayerName} order={renderer.sortingOrder} " +
                          $"mat={(renderer.sharedMaterial == null ? "NULL" : renderer.sharedMaterial.name)}");
        }

        sb.AppendLine("[ArenaDump] --- Collider2D ---");
        foreach (Collider2D collider in Object.FindObjectsByType<Collider2D>(FindObjectsInactive.Include))
        {
            Bounds b = collider.bounds;
            sb.AppendLine($"[ArenaDump] {collider.transform.name,-26} {collider.GetType().Name,-14} " +
                          $"trigger={collider.isTrigger} bounds=({b.min.x:F2}..{b.max.x:F2} / {b.min.y:F2}..{b.max.y:F2})");
        }

        sb.AppendLine("[ArenaDump] --- Компоненты ---");
        sb.AppendLine("[ArenaDump] ArenaBoundary=" + Object.FindObjectsByType<ArenaBoundary>(FindObjectsInactive.Include).Length +
                      " CameraFollow=" + Object.FindObjectsByType<CameraFollow>(FindObjectsInactive.Include).Length +
                      " EncounterController=" + Object.FindObjectsByType<EncounterController>(FindObjectsInactive.Include).Length +
                      " HyenaAI=" + Object.FindObjectsByType<HyenaAI>(FindObjectsInactive.Include).Length +
                      " HamsterMovement=" + Object.FindObjectsByType<HamsterMovement>(FindObjectsInactive.Include).Length +
                      " DepthSorter=" + Object.FindObjectsByType<DepthSorter>(FindObjectsInactive.Include).Length);

        Debug.Log(sb.ToString());
    }

    public static void DumpFromCommandLine()
    {
        try { Dump(); EditorApplication.Exit(0); }
        catch (System.Exception e) { Debug.LogError("[ArenaDump] " + e); EditorApplication.Exit(1); }
    }
}
