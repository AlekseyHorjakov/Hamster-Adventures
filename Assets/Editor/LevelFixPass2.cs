using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Пакет правок по игре: активация врагов в энкаунтерах, коллайдеры камней по спрайту
/// (ширина спрайта, высота 0.1, чуть выше центра), заполнение чёрных ям в комнатах 03/04.
/// </summary>
public static class LevelFixPass2
{
    private const string ScenePath = "Assets/Scenes/Level01_Full.unity";

    [MenuItem("Tools/Хомяк/Фиксы: энкаунтеры, коллайдеры камней, ямы")]
    public static void Apply()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Physics2D.SyncTransforms();

        // 1. Энкаунтеры: враги появляются сразу (иначе гиены остаются выключенными),
        //    триггер ставим на высоту тела, а не на y=10.
        int encounters = 0;
        foreach (EncounterController enc in Object.FindObjectsByType<EncounterController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            SerializedObject so = new SerializedObject(enc);
            SerializedProperty activate = so.FindProperty("activateOnStart");
            if (activate != null) activate.boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();

            BoxCollider2D box = enc.GetComponent<BoxCollider2D>();
            if (box != null)
            {
                box.size = new Vector2(Mathf.Max(2f, box.size.x), 8f);
                Vector3 p = enc.transform.position;
                enc.transform.position = new Vector3(p.x, 3.5f, p.z);
            }
            encounters++;
        }

        // 2. Коллайдеры камней/плит: ширина спрайта, высота 0.1, чуть выше центра.
        int stones = 0;
        foreach (SpriteRenderer r in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (r == null || r.sprite == null) continue;
            string spriteName = r.sprite.name;
            bool isStone = spriteName.StartsWith("Stone") || spriteName.StartsWith("Rock") ||
                           spriteName.StartsWith("RiverRock") || spriteName.StartsWith("SteppingStone") ||
                           spriteName.StartsWith("Island") ||
                           (r.transform.parent != null && r.transform.parent.name.StartsWith("Z2Fix_")) ||
                           r.gameObject.name.StartsWith("Z2Fix_") || r.gameObject.name.StartsWith("Z3_Path_Platform");
            if (!isStone) continue;

            Collider2D col = r.GetComponentInParent<Collider2D>();
            if (col == null) col = r.GetComponent<Collider2D>();
            if (col == null || col.isTrigger) continue;

            GameObject target = col.gameObject;
            Bounds b = r.bounds;
            Vector3 scale = target.transform.lossyScale;
            if (col is BoxCollider2D box)
            {
                box.size = new Vector2(b.size.x / Mathf.Max(0.01f, Mathf.Abs(scale.x)), 0.1f / Mathf.Max(0.01f, Mathf.Abs(scale.y)));
                box.offset = new Vector2((b.center.x - target.transform.position.x) / Mathf.Max(0.01f, scale.x), 0.05f);
                stones++;
            }
        }

        // 3. Ямы комнат 03/04: добавляем тёмное дно, если его нет.
        int pits = 0;
        foreach (string pitName in new[] { "GladePitVisual", "TrainingPitVisual" })
        {
            Transform pit = GameObject.Find("Rooms/" + RoomOfPit(pitName) + "/" + pitName)?.transform;
            if (pit == null) continue;
            if (pit.Find("PitFill") != null) continue;

            Sprite fillSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Level01/ModularSlices/PitFloor.png");
            if (fillSprite == null) continue;

            GameObject fill = new GameObject("PitFill");
            fill.transform.SetParent(pit, false);
            fill.transform.position = new Vector3(pit.position.x, pit.position.y - 1.5f, 0f);
            SpriteRenderer r = fill.AddComponent<SpriteRenderer>();
            r.sprite = fillSprite;
            r.sortingLayerName = "Ground";
            r.sortingOrder = 9;
            r.drawMode = SpriteDrawMode.Tiled;
            r.size = new Vector2(8f, 3f);
            pits++;
        }

        Debug.Log("[FixPass2] энкаунтеров: " + encounters + ", камней: " + stones + ", ям: " + pits);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    private static string RoomOfPit(string pitName)
    {
        return pitName.StartsWith("Glade") ? "Room_03_ForestGlade" : "Room_04_TrainingGround";
    }
}
