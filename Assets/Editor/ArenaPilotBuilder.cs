using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// T-0052 (GD-018): сборка пилотной арены <c>Assets/Scenes/Arena_Pilot.unity</c>.
///
/// Собирает сцену программно (GD-018: `Level01_Full.unity` не правится):
/// - пол арены 22 unit из плиток T-0051 (`ArenaFloor_Plane_A/B`), низ плитки = Y0 − 0.35;
/// - тень у стены `ArenaFloor_FarShadow`;
/// - стена `ArenaFence` 2 копиями 1:1 (не растягивается) + промежуточный элемент на шве;
/// - фон: `Sky`, `Mountains`, `Forest` (три плана) + грунт панорамы под полом;
/// - 2 героя в коопе (`MovementMode.DepthLane`), 4 гиены с DepthLane/DepthSorter,
///   ворота входа/выхода, чекпоинт, `ArenaBoundary`, `CameraFollow` в режиме арены,
///   2 волны в `EncounterController`.
///
/// Постановка спрайтов считается от фактических границ спрайта (`sprite.bounds`),
/// а не от ожидаемого пивота: у панорам и у плиток пола импорт даёт центральный пивот
/// (у плиток ТЗ T-0051 требует (0.5, 0) — расхождение зафиксировано в отчёте,
/// поэтому низ элемента ставится по замеру, а не по `transform.position.y`).
///
/// Запуск (Unity закрыт):
///   Unity.exe -batchmode -projectPath "&lt;проект&gt;" -executeMethod ArenaPilotBuilder.BuildFromCommandLine -quit
/// </summary>
public static class ArenaPilotBuilder
{
    private const string ScenePath = "Assets/Scenes/Arena_Pilot.unity";

    // Геометрия арены (GD-020: 22 unit; GD-016: глубина полосы 2.5…3).
    private const float MinX = -11f;
    private const float MaxX = 11f;
    private const float BaseY = 0f;      // Y0 — линия «плоскость / передняя кромка»
    private const float Depth = 2.5f;    // ровно нарисованная плоскость плитки (250 px при PPU 100)
    private const float FloorBottomY = BaseY - 0.35f;   // правило T-0051: низ плитки = Y0 − 0.35
    private const float FloorTopY = FloorBottomY + 3.2f; // 2.85 — верх дальней полосы

    // Кадр камеры арены (CameraFollow: орторазмер = (ширина + 2*sidePadding) / (2*aspect)).
    private const float CameraOrtho = 7.5f;
    private const float CameraY = 4.6f;
    private const float SidePadding = 2.35f;
    private const float TopPadding = 8.4f;

    // Стена: ArenaFence.png = 14.35 × 8.14 unit при PPU 100, 1:1, не растягивается.
    private const float FenceWidth = 14.35f;
    // Низ стены опущен на 0.45 unit от верха плитки (R2, п.8): бахрома стены перекрывает дальнюю
    // полосу пола и тёмную линию, остаётся одна зелёная граница ≤20 px вместо «плинтуса».
    private const float FenceBottomY = FloorTopY - 0.45f;

    private static readonly Color CameraBackground = new Color(0.1921f, 0.3020f, 0.4745f, 1f);

    private sealed class Ctx
    {
        public readonly List<string> Log = new List<string>();
        public Transform Root;
        public Transform Background;
        public Transform Wall;
        public Transform Floor;
        public Transform Actors;
        public Transform Gates;
        public Transform Decor;
        public GameObject Hamster;
        public GameObject Girl;
        public GameObject[] Hyenas;
        public GameObject[] GateObjects;
    }

    [MenuItem("Tools/Хомяк/Арена: собрать пилот Arena_Pilot")]
    public static void Build()
    {
        try
        {
            var ctx = new Ctx();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            ctx.Root = new GameObject("Arena_Pilot").transform;

            CreateLight(ctx);
            CreateBackground(ctx);
            CreateFloor(ctx);
            CreateWall(ctx);
            CreateDecor(ctx);
            CreateActors(ctx);
            CreateGates(ctx);
            CreateCheckpoint(ctx);
            CreateArenaMechanics(ctx);
            CreateCamera(ctx);
            CreateInputRouter(ctx);

            RegisterInBuildSettings();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();

            var sb = new StringBuilder();
            sb.AppendLine("[ArenaPilot] сцена собрана: " + ScenePath);
            foreach (string line in ctx.Log)
                sb.AppendLine("[ArenaPilot] " + line);

            SpriteRenderer[] renderers = Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include);
            Collider2D[] colliders = Object.FindObjectsByType<Collider2D>(FindObjectsInactive.Include);
            sb.AppendLine($"[ArenaPilot] объекты: {Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include).Length}, " +
                          $"SpriteRenderer: {renderers.Length}, Collider2D: {colliders.Length}");

            foreach (SpriteRenderer renderer in renderers)
            {
                string n = renderer.transform.name;
                if (n.StartsWith("Floor_") || n.StartsWith("Wall_ArenaFence") || n.StartsWith("BG_"))
                {
                    Bounds b = renderer.bounds;
                    sb.AppendLine($"[ArenaPilot] проверка {n}: x {b.min.x:F2}..{b.max.x:F2}, y {b.min.y:F2}..{b.max.y:F2}, " +
                                  $"{renderer.sortingLayerName}/{renderer.sortingOrder}");
                }
            }

            Debug.Log(sb.ToString());
        }
        catch (System.Exception exception)
        {
            Debug.LogError("[ArenaPilot] сборка не удалась: " + exception);
            throw;
        }
    }

    /// <summary>Точка входа для batch: логирует и завершает редактор с кодом выхода.</summary>
    public static void BuildFromCommandLine()
    {
        try
        {
            Build();
            EditorApplication.Exit(0);
        }
        catch (System.Exception exception)
        {
            Debug.LogError("[ArenaPilot] batch: " + exception);
            EditorApplication.Exit(1);
        }
    }

    // ------------------------------------------------------------------ сцена

    private static void CreateLight(Ctx ctx)
    {
        var go = new GameObject("GlobalLight2D");
        go.transform.SetParent(ctx.Root, false);

        Light2D light = go.AddComponent<Light2D>();

        // Поля задаются через SerializedObject: имена (m_LightType / m_Intensity) стабильны
        // между версиями URP, а публичные сеттеры Light2D менялись. m_LightType = 4 — Global.
        var so = new SerializedObject(light);
        SerializedProperty lightType = so.FindProperty("m_LightType");
        if (lightType != null)
            lightType.intValue = 4;
        SerializedProperty intensity = so.FindProperty("m_Intensity");
        if (intensity != null)
            intensity.floatValue = 1f;
        SerializedProperty color = so.FindProperty("m_Color");
        if (color != null)
            color.colorValue = Color.white;
        so.ApplyModifiedPropertiesWithoutUndo();

        ctx.Log.Add("свет: Global Light2D, intensity 1 (URP 2D)");
    }

    private static void CreateBackground(Ctx ctx)
    {
        ctx.Background = new GameObject("Background").transform;
        ctx.Background.SetParent(ctx.Root, false);

        // Три плана (ART_DIRECTION §4). Кадр арены статичный — ParallaxLayer не нужен,
        // масштаб подобран под кадр 26.7 × 15 unit (ortho 7.5 при 16:9).
        Sprite sky = LoadSprite("Assets/Resources/Level01/Sky.png");
        Sprite mountains = LoadSprite("Assets/Resources/Level01/Mountains.png");
        Sprite forest = LoadSprite("Assets/Resources/Level01/Forest.png");

        GameObject bgSky = AddSprite(ctx.Background, "BG_Sky", sky, "Background", -100, 1.75f);
        PlaceBottom(bgSky, -3.5f);

        GameObject bgMountains = AddSprite(ctx.Background, "BG_Mountains", mountains, "Far", -60, 1.6f);
        PlaceBottom(bgMountains, 3.2f);

        GameObject bgForest = AddSprite(ctx.Background, "BG_Forest", forest, "Far", -20, 1.55f);
        PlaceBottom(bgForest, FloorTopY);

        ctx.Log.Add($"фон: Sky ×1.75 низ −3.50; Mountains ×1.60 низ 3.20; Forest ×1.55 низ {FloorTopY:F2} " +
                    "(слои Background −100, Far −60, Far −20)");
    }

    private static void CreateFloor(Ctx ctx)
    {
        ctx.Floor = new GameObject("Floor").transform;
        ctx.Floor.SetParent(ctx.Root, false);

        Sprite a = LoadSprite("Assets/Art/Level01/Arena/ArenaFloor_Plane_A.png");
        Sprite b = LoadSprite("Assets/Art/Level01/Arena/ArenaFloor_Plane_B.png");
        Sprite shadow = LoadSprite("Assets/Art/Level01/Arena/ArenaFloor_FarShadow.png");
        Sprite dirtSprite = LoadSprite("Assets/Resources/Level01/Ground.png");

        // Земля под полом — ОДИН непрерывный слой (R2, п.2–3): 12 копий DirtFill давали 11 вертикальных
        // швов с периодом 336 px и просвет неба. Ground.png повёрнут на 180°: трава панорамы уходит
        // за нижнюю кромку кадра, в кадре остаётся ровный грунт; один спрайт — швов нет.
        GameObject groundPiece = AddSprite(ctx.Floor, "Floor_Underground", dirtSprite, "Ground", 5, 2.6f);
        groundPiece.transform.position = new Vector3(0f, 0f, 0f);
        groundPiece.transform.rotation = Quaternion.Euler(0f, 0f, 180f);
        // R3 п.1: подъём грунта до +0.10 даёт перекрытие с низом плитки (Y0 − 0.35) в 0.45 unit = 27 px
        // (норма AD ≥16 px) — щели цвета #6DD2FC между полом и подложкой не остаётся.
        PlaceTop(groundPiece, 0.10f);

        // Три плитки по 20.48 unit: B по центру (order 12 — сверху), A и C по краям.
        // Видимые стыки попадают на x = ±10.24, то есть под воротами (±10.70), а не в центре боя.
        Sprite c = LoadSprite("Assets/Art/Level01/Arena/ArenaFloor_Plane_C.png");

        GameObject floorA = AddSprite(ctx.Floor, "Floor_A", a, "Ground", 10);
        floorA.transform.position = new Vector3(-14f, 0f, 0f);
        PlaceBottom(floorA, FloorBottomY);

        GameObject floorC = AddSprite(ctx.Floor, "Floor_C", c, "Ground", 11);
        floorC.transform.position = new Vector3(14f, 0f, 0f);
        PlaceBottom(floorC, FloorBottomY);

        GameObject floorB = AddSprite(ctx.Floor, "Floor_B", b, "Ground", 12);
        floorB.transform.position = new Vector3(0f, 0f, 0f);
        PlaceBottom(floorB, FloorBottomY);

        // Полоса тени у стены: 20.48 × 1.28, верх совпадает с верхом плитки (Y0 + 2.85).
        GameObject shadowL = AddSprite(ctx.Floor, "Floor_FarShadow_L", shadow, "Ground", 14);
        shadowL.transform.position = new Vector3(-5.2f, 0f, 0f);
        PlaceBottom(shadowL, FloorTopY - SpriteHeight(shadow, 1f));

        GameObject shadowR = AddSprite(ctx.Floor, "Floor_FarShadow_R", shadow, "Ground", 14);
        shadowR.transform.position = new Vector3(5.2f, 0f, 0f);
        PlaceBottom(shadowR, FloorTopY - SpriteHeight(shadow, 1f));

        ctx.Log.Add($"пол: A @ x=−14.00 (order 10), B @ x=0.00 (order 12, сверху), C @ x=+14.00 (order 11), " +
                    $"низ плиток {FloorBottomY:F2}, верх {FloorTopY:F2}; " +
                    $"игровая плоскость Y0..Y0+{Depth:F2}; стыки плиток под воротами (±10.24); " +
                    $"тень у стены 2 копии низ {FloorTopY - 1.28f:F2}; " +
                    "под полом — один непрерывный слой DirtFill ×4.77 (верх −0.25), без вертикальных швов");
    }

    private static void CreateWall(Ctx ctx)
    {
        ctx.Wall = new GameObject("Wall").transform;
        ctx.Wall.SetParent(ctx.Root, false);

        Sprite fence = LoadSprite("Assets/Resources/Level01/ArenaFence.png");
        if (fence == null)
        {
            ctx.Log.Add("ОШИБКА: не найден ArenaFence.png — стена не поставлена");
            return;
        }

        float halfWidth = 6.6f;   // копии с перекрытием 1.15 (>0.4 по R2 п.1)

        // R2 п.1: у ArenaFence прозрачные окна между штакетником и по краям — сквозь них было видно
        // небо/лес (замер Art Director: 4.44 % неба в прямоугольнике стены). За стену ставится
        // непрозрачная земляная подложка (Ground.png, существующий ассет), поэтому в окнах читается
        // земляной откос, а не небо.
        Sprite backdrop = LoadSprite("Assets/Resources/Level01/Ground.png");
        // Подложка: у Ground.png верх — силуэт травы с прозрачностью, поэтому спрайт поднят выше верха
        // стены (2.30 + 5.3 × 1.75 = 11.58), чтобы в прямоугольнике стены (до 10.54) были только
        // непрозрачные пиксели: замер по кадру C1 дал 2.35 % неба при масштабе 1.55.
        GameObject wallBack = AddSprite(ctx.Wall, "Wall_Backdrop", backdrop, "Mid", 5, 2.4f);
        wallBack.transform.position = new Vector3(0f, 0f, 0f);
        PlaceBottom(wallBack, FenceBottomY - 0.05f);

        // 2 копии 1:1: вместе 28.7 unit — закрывают кадр 26.7 unit по обе стороны арены 22 unit.
        // R2 п.6: правая копия зеркалится — рисунок читается как симметричная стена, а не дубль.
        GameObject left = AddSprite(ctx.Wall, "Wall_ArenaFence_Left", fence, "Mid", 20);
        left.transform.position = new Vector3(-halfWidth, 0f, 0f);
        PlaceBottom(left, FenceBottomY);

        GameObject right = AddSprite(ctx.Wall, "Wall_ArenaFence_Right", fence, "Mid", 20);
        right.transform.position = new Vector3(halfWidth, 0f, 0f);
        right.GetComponent<SpriteRenderer>().flipX = true;
        PlaceBottom(right, FenceBottomY);

        // Ещё две копии за кадром игры (Mid/15): нужны только затем, чтобы на сдвинутых ракурсах
        // съёмки (cameraX ≠ 0) за краем арены не просвечивало небо. В кадре камеры игры их нет.
        for (int guard = 0; guard < 2; guard++)
        {
            float guardX = guard == 0 ? -20f : 20f;
            GameObject extra = AddSprite(ctx.Wall, "Wall_Guard_" + (guard == 0 ? "W" : "E"), fence, "Mid", 15);
            extra.transform.position = new Vector3(guardX, 0f, 0f);
            PlaceBottom(extra, FenceBottomY);
        }

        // Промежуточный элемент на шве x = 0 (GD-020): два столба + знамя, тень под ними.
        Sprite post = LoadSprite("Assets/Art/Level01/ModularSlices/Bridge_Post_01.png");
        Sprite banner = LoadSprite("Assets/Art/Level01/ModularSlices/CampBanner_Paw.png");

        GameObject postL = AddSprite(ctx.Wall, "Wall_SeamPost_L", post, "Mid", 31);
        postL.transform.position = new Vector3(-0.95f, 0f, 0f);
        PlaceBottom(postL, FenceBottomY);

        GameObject postR = AddSprite(ctx.Wall, "Wall_SeamPost_R", post, "Mid", 31);
        postR.transform.position = new Vector3(0.95f, 0f, 0f);
        PlaceBottom(postR, FenceBottomY);

        // Второй ярус столбов: закрывает стык копий и окна штакетника по центру до верха стены.
        GameObject postL2 = AddSprite(ctx.Wall, "Wall_SeamPost_L2", post, "Mid", 31);
        postL2.transform.position = new Vector3(-0.95f, 0f, 0f);
        PlaceBottom(postL2, FenceBottomY + 2.9f);

        GameObject postR2 = AddSprite(ctx.Wall, "Wall_SeamPost_R2", post, "Mid", 31);
        postR2.transform.position = new Vector3(0.95f, 0f, 0f);
        PlaceBottom(postR2, FenceBottomY + 2.9f);

        GameObject bannerGo = AddSprite(ctx.Wall, "Wall_SeamBanner", banner, "Mid", 32, 1.25f);
        bannerGo.transform.position = new Vector3(0f, 0f, 0f);
        PlaceBottom(bannerGo, FenceBottomY + 3.1f);

        AddShadow(ctx.Wall, "Wall_SeamPost_Shadow", 0f, FenceBottomY + 0.06f, 2.6f, 0.34f, "Mid", 30);

        ctx.Log.Add($"стена: 2 × ArenaFence 1:1 @ x = ∓{halfWidth:F2} (перекрытие {FenceWidth - 2f * halfWidth:F2}), " +
                    $"низ {FenceBottomY:F2}, верх {(FenceBottomY + 8.14f):F2}, правая копия flipX; " +
                    "подложка Wall_Backdrop (Ground.png ×1.6) закрывает прозрачные окна стены; " +
                    "промежуточный элемент — 2 яруса столбов + знамя на шве x = 0");
    }

    private static void CreateDecor(Ctx ctx)
    {
        ctx.Decor = new GameObject("Decor").transform;
        ctx.Decor.SetParent(ctx.Root, false);

        Sprite pebblesA = LoadSprite("Assets/Art/Level01/Decorations/Pebbles_01.png");
        Sprite pebblesB = LoadSprite("Assets/Art/Level01/Decorations/Pebbles_02.png");
        Sprite grassA = LoadSprite("Assets/Art/Level01/Plants/Grass_Tuft_01.png");
        Sprite grassB = LoadSprite("Assets/Art/Level01/Plants/Grass_Tuft_02.png");
        Sprite stone = LoadSprite("Assets/Art/Level01/ModularSlices/SteppingStone_05.png");

        // R2 п.8–10. Декор: 6 групп на игровой плоскости (норма 6–10) в разрешённых полосах глубины —
        // ближняя y ≈ 0.45 (< 0.75, ниже запретной полосы плитки 110–210 px) и дальняя y ≈ 2.05
        // (> 1.75), вне ±1.5 unit вокруг героев (−6.4/−8.6) и спавнов гиен (−2.0/2.2/6.5/8.6).
        // Каждый силуэт не повторяется дважды в кадре (разные масштабы/отражения), у каждого тень.
        AddDecorItem(ctx, "Decor_Pebbles_N1", pebblesA, -4.6f, 0.45f, 0.80f, "Ground", 16);
        AddDecorItem(ctx, "Decor_Pebbles_N2", pebblesB, 0.40f, 0.45f, 0.70f, "Ground", 16);
        AddDecorItem(ctx, "Decor_Pebbles_N3", pebblesA, 4.60f, 0.45f, 0.95f, "Ground", 16);
        AddDecorItem(ctx, "Decor_Stone_F1", stone, 4.80f, 2.05f, 0.80f, "Ground", 17);
        AddDecorItem(ctx, "Decor_Pebbles_F2", pebblesB, 0.60f, 2.05f, 0.90f, "Ground", 17);
        AddDecorItem(ctx, "Decor_Pebbles_F3", pebblesA, -11.60f, 2.05f, 0.85f, "Ground", 17);

        // Кромка ниже Y0 (вне игровой полосы): только трава и галька, зелёные пучки сняты с линии Y0 (п.8).
        AddDecorItem(ctx, "Decor_Lip_Grass_L", grassA, -2.0f, FloorBottomY + 0.02f, 0.9f, "Ground", 15);
        AddDecorItem(ctx, "Decor_Lip_Grass_R", grassB, 3.2f, FloorBottomY + 0.02f, 0.9f, "Ground", 15);
        AddDecorItem(ctx, "Decor_Lip_Pebbles", pebblesA, 8.2f, FloorBottomY + 0.02f, 0.9f, "Ground", 15);

        ctx.Log.Add("декор: 6 групп на игровой плоскости (галька ×3 в ближней полосе y=0.45, камень + галька ×2 " +
                    "в дальней y=2.05) + 3 группы на кромке ниже Y0; у каждой контактная тень; " +
                    "висящий пень (Decor_Stone_Seam) удалён, зелёные пучки с линии Y0 сняты");
    }

    private static void CreateActors(Ctx ctx)
    {
        ctx.Actors = new GameObject("Actors").transform;
        ctx.Actors.SetParent(ctx.Root, false);

        ctx.Hamster = SpawnCharacter(ctx, "Assets/Prefabs/Hamster.prefab", "Hamster", -6.4f, 0.9f);
        ctx.Girl = SpawnCharacter(ctx, "Assets/Prefabs/HamsterGirl.prefab", "HamsterGirl", -8.6f, 1.9f);

        HamsterMovement hamster = ctx.Hamster.GetComponent<HamsterMovement>();
        HamsterMovement girl = ctx.Girl.GetComponent<HamsterMovement>();
        hamster.SetPartner(ctx.Girl.transform);
        girl.SetPartner(ctx.Hamster.transform);

        ctx.Hyenas = new[]
        {
            SpawnEnemy(ctx, "Hyena_01", -2.0f, 0.6f),
            SpawnEnemy(ctx, "Hyena_02", 2.2f, 1.9f),
            SpawnEnemy(ctx, "Hyena_03", 6.5f, 0.9f),
            SpawnEnemy(ctx, "Hyena_04", 8.6f, 2.1f)
        };

        ctx.Log.Add("герои: Hamster @ (−6.40, глубина 0.90), HamsterGirl @ (−8.60, глубина 1.90); " +
                    "DepthLane + DepthSorter на корнях, партнёры связаны");
        ctx.Log.Add("гиены: 4 шт. @ x/y −2.0/0.6, 2.2/1.9, 6.5/0.9, 8.6/2.1; DepthLane + DepthSorter + фильтр хитбокса; " +
                    "в сцене выключены (включаются волнами)");
    }

    private static GameObject SpawnCharacter(Ctx ctx, string prefabPath, string name, float x, float depthY)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null)
        {
            ctx.Log.Add("ОШИБКА: нет префаба " + prefabPath);
            return null;
        }

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.name = name;
        instance.transform.SetParent(ctx.Actors, false);

        float feet = PlaceFeetOnDepth(instance, x, depthY);

        var movement = instance.GetComponent<HamsterMovement>();
        if (movement != null)
        {
            var so = new SerializedObject(movement);
            SerializedProperty mode = so.FindProperty("movementMode");
            if (mode != null)
                mode.enumValueIndex = (int)MovementMode.DepthLane;
            SetFloat(so, "depthLaneBaseY", BaseY);
            SetFloat(so, "depthLaneDepth", Depth);
            SetFloat(so, "depthSpeedScale", 0.65f);      // GD-021
            SetFloat(so, "depthAcceleration", 40f);      // GD-021
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        Rigidbody2D body = instance.GetComponent<Rigidbody2D>();
        if (body != null)
        {
            body.gravityScale = 0f;
            body.linearVelocity = Vector2.zero;
        }

        AddShadow(instance.transform, name + "_Shadow", x, depthY - 0.16f, 1.30f, 0.55f, "Characters", -30);
        ctx.Log.Add($"{name}: корень y={instance.transform.position.y:F2}, ступни (спрайт) y={feet:F2}");
        return instance;
    }

    private static GameObject SpawnEnemy(Ctx ctx, string name, float x, float depthY)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Hyena.prefab");
        if (prefab == null)
        {
            ctx.Log.Add("ОШИБКА: нет префаба Assets/Prefabs/Hyena.prefab");
            return null;
        }

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.name = name;
        instance.transform.SetParent(ctx.Actors, false);

        float feet = PlaceFeetOnDepth(instance, x, depthY);

        var ai = instance.GetComponent<HyenaAI>();
        if (ai != null)
            ai.SetDepthLane(true, BaseY, Depth);

        var sorter = instance.GetComponent<DepthSorter>();
        if (sorter != null)
            sorter.SetDepthLaneActive(true);

        Hitbox[] hitboxes = instance.GetComponentsInChildren<Hitbox>(true);
        foreach (Hitbox hitbox in hitboxes)
        {
            var so = new SerializedObject(hitbox);
            SerializedProperty filter = so.FindProperty("depthFilterEnabled");
            if (filter != null)
            {
                filter.boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        Rigidbody2D body = instance.GetComponent<Rigidbody2D>();
        if (body != null)
        {
            body.gravityScale = 0f;
            body.linearVelocity = Vector2.zero;
        }

        AddShadow(instance.transform, name + "_Shadow", x, depthY - 0.14f, 1.20f, 0.50f, "Characters", -30);
        ctx.Log.Add($"{name}: корень y={instance.transform.position.y:F2}, ступни (спрайт) y={feet:F2}");

        // Гиены ждут своей волны: EncounterController включает их по очереди.
        instance.SetActive(false);
        return instance;
    }

    /// <summary>
    /// Ставит персонажа так, чтобы низ его спрайта (ступни) оказался на линии глубины.
    /// Пивоты префабов разные (гиена 0.5/0 + дочерний Visual со смещением, герой 0.5/0.5),
    /// поэтому смещение берётся из фактических границ спрайта. Возвращает получившийся низ спрайта.
    /// </summary>
    private static float PlaceFeetOnDepth(GameObject instance, float x, float depthY)
    {
        instance.transform.position = new Vector3(x, depthY, 0f);

        Transform visual = instance.transform.Find("Visual");
        SpriteRenderer renderer = visual != null
            ? visual.GetComponent<SpriteRenderer>()
            : instance.GetComponentInChildren<SpriteRenderer>();

        if (renderer == null || renderer.sprite == null)
            return depthY;

        float bottomOffset = renderer.sprite.bounds.min.y * Mathf.Abs(visual != null ? visual.lossyScale.y : renderer.transform.lossyScale.y)
                             + (visual != null ? visual.position.y - instance.transform.position.y : 0f);

        instance.transform.position = new Vector3(x, depthY - bottomOffset, 0f);
        return renderer.bounds.min.y;
    }

    private static void CreateGates(Ctx ctx)
    {
        ctx.Gates = new GameObject("Gates").transform;
        ctx.Gates.SetParent(ctx.Root, false);

        // R2 п.7: ворота — две створки из существующих ассетов, а не столб с баннером.
        // Створка: 2 доски Bridge_Post_02 (1.38×2.77) с масштабом (1.05, 0.83) → 1.45 × 2.30 unit,
        // R3 п.3 + финальная правка: створка = ДВА РЯДА по 5 свай Prop_Dock02_12 нативной ширины
        // (0.74 unit по X, без масштаба по X) + поперечная балка Bridge_Patch_01 по верху.
        // Опаковая высота одной сваи 1.75 unit → ряд 1.05 unit, два ряда + балка = 2.07 unit (норма 1.9–2.3).
        Sprite plank = LoadSprite("Assets/Art/Level01/Slices/WoodDocks/Prop_Dock02_12.png");
        Sprite beam = LoadSprite("Assets/Art/Level01/ModularSlices/Bridge_Patch_01.png");
        ctx.GateObjects = new GameObject[2];

        const float seam = 0.08f;
        const int boardsPerLeaf = 5;
        const float boardWidth = 0.74f;
        const float boardSpacing = 0.5525f;                 // 4 шага × 0.5525 + 0.74 = 2.95 unit
        float leafWidth = (boardsPerLeaf - 1) * boardSpacing + boardWidth;
        const float rowHeight = 1.05f;                       // видимая высота одного ряда свай
        float boardScaleY = rowHeight / 1.75f;               // 1.75 — непрозрачная часть спрайта
        const float rowOverlap = 0.03f;
        const float gateHeight = rowHeight * 2f + rowOverlap;  // 2.07 unit

        for (int i = 0; i < 2; i++)
        {
            // Шов створок — у самого края прохода (x = ∓11.60): обе створки попадают в кадр,
            // а игровая зона арены перекрыта только концевыми 2.95 unit.
            float x = i == 0 ? MinX - 0.6f : MaxX + 0.6f;
            string name = i == 0 ? "Gate_West" : "Gate_East";

            var gate = new GameObject(name);
            gate.transform.SetParent(ctx.Gates, false);
            gate.transform.position = new Vector3(x, 0f, 0f);

            for (int leaf = 0; leaf < 2; leaf++)
            {
                float leafCenterX = x + (leaf == 0 ? -1f : 1f) * (seam * 0.5f + leafWidth * 0.5f);
                string leafName = name + "_Leaf" + (leaf + 1);

                for (int row = 0; row < 2; row++)
                {
                    float rowBottom = row * (rowHeight - rowOverlap);
                    for (int board = 0; board < boardsPerLeaf; board++)
                    {
                        GameObject piece = AddSprite(gate.transform,
                            $"{leafName}_R{row + 1}_Board{board + 1}", plank, "Props", 30 + row);
                        piece.transform.localScale = new Vector3(1f, boardScaleY, 1f);   // по X — нативная ширина
                        piece.transform.position = new Vector3(
                            leafCenterX + (board - (boardsPerLeaf - 1) * 0.5f) * boardSpacing, 0f, 0f);
                        PlaceBottom(piece, rowBottom);
                    }
                }

                // Поперечная балка по верху нижнего ряда — связывает створку в щит.
                GameObject crossBeam = AddSprite(gate.transform, leafName + "_Beam", beam, "Props", 33);
                crossBeam.transform.localScale = new Vector3(1.18f, 0.22f, 1f);
                crossBeam.transform.position = new Vector3(leafCenterX, 0f, 0f);
                PlaceBottom(crossBeam, rowHeight - 0.16f);
            }

            AddShadow(gate.transform, name + "_Shadow", x, 0.02f, 6.0f, 0.42f, "Props", 29);

            var box = gate.AddComponent<BoxCollider2D>();
            box.size = new Vector2(leafWidth * 2f + seam, gateHeight);
            box.offset = new Vector2(0f, gateHeight * 0.5f);
            // Триггер, а не сплошная стена: проход держит ArenaBoundary (clamp X), а ворота —
            // визуальный заслон и точка для будущих триггеров; иначе коллайдер сужал бы арену.
            box.isTrigger = true;

            // Ворота остаются включёнными в сцене: так они видны на редакторном кадре,
            // а EncounterController на Start выключает их и снова включает в начале боя.
            ctx.GateObjects[i] = gate;
        }

        ctx.Log.Add($"ворота: Gate_West @ x=−11.60, Gate_East @ x=+11.60 — по 2 створки: 2 ряда по {boardsPerLeaf} свай " +
                    $"Prop_Dock02_12 нативной ширины + балка Bridge_Patch_01; створка {leafWidth:F2} × {gateHeight:F2} unit " +
                    $"(было ≈1.0), шов {seam * 100f:F0} px; мелкие накладки-«петли» и засов-планка удалены " +
                    "(читались висящими обломками); открытие = разъезд створок по X (код контроллера арены)");
    }

    private static void CreateCheckpoint(Ctx ctx)
    {
        Sprite fire = LoadSprite("Assets/Art/Level01/ModularSlices/Checkpoint_Campfire_Lit.png");
        GameObject checkpoint = AddSprite(ctx.Root, "Checkpoint_Arena", fire, "Mid", 25, 1.15f);
        checkpoint.transform.position = new Vector3(-10.3f, 0f, 0f);
        PlaceBottom(checkpoint, FloorTopY - 0.3f);

        var box = checkpoint.AddComponent<BoxCollider2D>();
        box.size = new Vector2(1.6f, 1.6f);
        box.isTrigger = true;

        var component = checkpoint.AddComponent<RoomCheckpoint>();
        var so = new SerializedObject(component);
        SerializedProperty index = so.FindProperty("checkpointIndex");
        if (index != null)
            index.intValue = 0;
        SerializedProperty label = so.FindProperty("checkpointLabel");
        if (label != null)
            label.stringValue = "Арена";
        so.ApplyModifiedPropertiesWithoutUndo();

        AddShadow(checkpoint.transform, "Checkpoint_Shadow", -10.3f, FloorTopY - 0.28f, 1.7f, 0.4f, "Mid", 24);
        ctx.Log.Add("чекпоинт: Checkpoint_Arena @ (−10.30, низ 2.55), RoomCheckpoint index 0");
    }

    private static void CreateArenaMechanics(Ctx ctx)
    {
        var arena = new GameObject("Arena");
        arena.transform.SetParent(ctx.Root, false);
        var boundary = arena.AddComponent<ArenaBoundary>();
        boundary.Configure(MinX, MaxX, BaseY, Depth);
        ctx.Log.Add($"ArenaBoundary: minX={MinX}, maxX={MaxX}, baseY={BaseY}, depth={Depth} — clamp игроков + перевод в DepthLane");

        var encounter = new GameObject("Encounter");
        encounter.transform.SetParent(ctx.Root, false);
        encounter.transform.position = new Vector3(0f, BaseY + Depth * 0.5f, 0f);

        var controller = encounter.AddComponent<EncounterController>();
        var box = encounter.GetComponent<BoxCollider2D>();
        if (box != null)
        {
            box.isTrigger = true;
            box.size = new Vector2(MaxX - MinX - 1.2f, Depth + 1.6f);
            box.offset = Vector2.zero;
        }

        var so = new SerializedObject(controller);
        so.FindProperty("useWaves").boolValue = true;
        so.FindProperty("waveDelay").floatValue = 1.0f;
        so.FindProperty("activateOnStart").boolValue = false;
        so.FindProperty("activateByBounds").boolValue = true;
        so.FindProperty("encounterName").stringValue = "Арена гиен";

        SerializedProperty waves = so.FindProperty("waves");
        waves.arraySize = 2;
        SetWave(waves.GetArrayElementAtIndex(0), "Волна 1 — разведка", ctx.Hyenas[0], ctx.Hyenas[1]);
        SetWave(waves.GetArrayElementAtIndex(1), "Волна 2 — стая", ctx.Hyenas[2], ctx.Hyenas[3]);

        SerializedProperty gates = so.FindProperty("gates");
        gates.arraySize = 2;
        gates.GetArrayElementAtIndex(0).objectReferenceValue = ctx.GateObjects[0];
        gates.GetArrayElementAtIndex(1).objectReferenceValue = ctx.GateObjects[1];

        SerializedProperty legacy = so.FindProperty("enemies");
        if (legacy != null)
            legacy.arraySize = 0;

        so.ApplyModifiedPropertiesWithoutUndo();
        ctx.Log.Add("EncounterController: useWaves=true, 2 волны по 2 гиены, waveDelay 1.0, gates = Gate_West/Gate_East, " +
                    "activateByBounds=true (бой стартует при входе героя в полосу арены)");
    }

    private static void SetWave(SerializedProperty wave, string label, params GameObject[] enemies)
    {
        wave.FindPropertyRelative("label").stringValue = label;

        SerializedProperty list = wave.FindPropertyRelative("enemies");
        int count = 0;
        for (int i = 0; i < enemies.Length; i++)
        {
            if (enemies[i] != null)
                count++;
        }

        list.arraySize = count;
        int index = 0;
        for (int i = 0; i < enemies.Length; i++)
        {
            if (enemies[i] == null)
                continue;

            list.GetArrayElementAtIndex(index).objectReferenceValue = enemies[i];
            index++;
        }
    }

    private static void CreateCamera(Ctx ctx)
    {
        var go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        go.transform.SetParent(ctx.Root, false);
        go.transform.position = new Vector3(0f, CameraY, -10f);

        Camera camera = go.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = CameraOrtho;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = CameraBackground;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 100f;

        var follow = go.AddComponent<CameraFollow>();
        var so = new SerializedObject(follow);
        so.Update();   // синхронизация ДО присваиваний: иначе Update() сбросит ещё не применённые ссылки

        so.FindProperty("hamster").objectReferenceValue = ctx.Hamster != null ? ctx.Hamster.transform : null;
        so.FindProperty("hamsterGirl").objectReferenceValue = ctx.Girl != null ? ctx.Girl.transform : null;
        so.FindProperty("normalSize").floatValue = CameraOrtho;
        so.FindProperty("maxSize").floatValue = 15f;
        so.FindProperty("zoomPadding").floatValue = 3f;

        // Кадр арены: SetArenaFrame выставляет arenaMode + arenaDepth (сериализуемые поля).
        // arenaMinX/arenaMaxX/arenaBaseY — приватные несериализуемые поля с начальными
        // значениями −11 / 11 / 0, ровно совпадающими с геометрией арены (GD-020).
        follow.SetArenaFrame(MinX, MaxX, BaseY, Depth);

        so.FindProperty("arenaMode").boolValue = true;
        so.FindProperty("arenaDepth").floatValue = Depth;
        so.FindProperty("arenaSidePadding").floatValue = SidePadding;
        so.FindProperty("arenaTopPadding").floatValue = TopPadding;
        so.FindProperty("arenaMinSize").floatValue = 4.5f;
        so.ApplyModifiedPropertiesWithoutUndo();

        ctx.Log.Add($"камера: arenaMode=true, кадр X −11…11 / Y 0…2.5, ortho {CameraOrtho}, " +
                    $"sidePadding {SidePadding}, topPadding {TopPadding}, позиция (0, {CameraY}); " +
                    $"цели: {ctx.Hamster?.name}/{ctx.Girl?.name}");
    }

    private static void CreateInputRouter(Ctx ctx)
    {
        var go = new GameObject("InputRouter");
        go.transform.SetParent(ctx.Root, false);
        var router = go.AddComponent<InputDeviceRouter>();

        PlayerInputReader keyboard = ctx.Hamster != null ? ctx.Hamster.GetComponent<PlayerInputReader>() : null;
        PlayerInputReader gamepad = ctx.Girl != null ? ctx.Girl.GetComponent<PlayerInputReader>() : null;

        var so = new SerializedObject(router);
        so.FindProperty("keyboardPlayer").objectReferenceValue = keyboard;
        so.FindProperty("gamepadPlayer").objectReferenceValue = gamepad;
        so.FindProperty("autoAssignOnStart").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();

        ctx.Log.Add("InputDeviceRouter: P1 клавиатура / P2 геймпад (GD-022); без геймпада — оба любые устройства (GD-017)");
    }

    // ------------------------------------------------------------------ утилиты

    private static GameObject AddSprite(Transform parent, string name, Sprite sprite, string sortingLayer,
        int sortingOrder, float scale = 1f)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localScale = new Vector3(scale, scale, 1f);

        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerName = sortingLayer;
        renderer.sortingOrder = sortingOrder;
        ApplySpriteMaterial(renderer);
        return go;
    }

    /// <summary>
    /// Ставит объект так, чтобы верх его спрайта оказался на <paramref name="topY"/>
    /// (для земли под полом, которая уходит вниз за кадр).
    /// </summary>
    private static void PlaceTop(GameObject go, float topY)
    {
        var renderer = go.GetComponent<SpriteRenderer>();
        Vector3 position = go.transform.position;

        if (renderer == null || renderer.sprite == null)
        {
            go.transform.position = new Vector3(position.x, topY, position.z);
            return;
        }

        float topOffset = renderer.sprite.bounds.max.y * Mathf.Abs(go.transform.lossyScale.y);
        go.transform.position = new Vector3(position.x, topY - topOffset, position.z);
    }

    /// <summary>Высота спрайта в мировых юнитах с учётом масштаба.</summary>
    private static float SpriteHeight(Sprite sprite, float scale)
    {
        return sprite == null ? 0f : sprite.bounds.size.y * scale;
    }

    /// <summary>
    /// Ставит объект так, чтобы низ его спрайта оказался на <paramref name="bottomY"/>.
    /// Учитывает фактический пивот импортированного спрайта, а не ожидаемый.
    /// </summary>
    private static void PlaceBottom(GameObject go, float bottomY)
    {
        var renderer = go.GetComponent<SpriteRenderer>();
        Vector3 position = go.transform.position;

        if (renderer == null || renderer.sprite == null)
        {
            go.transform.position = new Vector3(position.x, bottomY, position.z);
            return;
        }

        float bottomOffset = renderer.sprite.bounds.min.y * Mathf.Abs(go.transform.lossyScale.y);
        go.transform.position = new Vector3(position.x, bottomY - bottomOffset, position.z);
    }

    private static void AddDecorItem(Ctx ctx, string name, Sprite sprite, float x, float bottomY, float scale,
        string sortingLayer, int order)
    {
        if (sprite == null)
            return;

        GameObject go = AddSprite(ctx.Decor, name, sprite, sortingLayer, order, scale);
        go.transform.position = new Vector3(x, 0f, 0f);
        PlaceBottom(go, bottomY);

        float width = sprite.bounds.size.x * scale * 1.35f;
        AddShadow(go.transform, name + "_Shadow", x, bottomY + 0.02f, width, 0.26f, sortingLayer, order - 1);
    }

    /// <summary>
    /// Контактная тень (ART_DIRECTION §11.5 п.1) мировым размером <paramref name="worldWidth"/> ×
    /// <paramref name="worldHeight"/> в точке (worldX, worldY). Shadow_Soft = 5.12 × 1.92 unit при PPU 100.
    /// </summary>
    private static void AddShadow(Transform target, string name, float worldX, float worldY, float worldWidth,
        float worldHeight, string sortingLayer, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(target, false);

        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = LoadSprite("Assets/Art/Level01/ModularSlices/Shadow_Soft.png");
        // R2 п.4: тень тёмная (#240C0C, α 25–35 %) — у Shadow_Soft своя альфа 150/255,
        // множитель 0.55 даёт на земле ≈32 %; белый тинт раньше делал тень невидимой.
        renderer.color = new Color(0.141f, 0.047f, 0.047f, 0.70f);
        renderer.sortingLayerName = sortingLayer;
        renderer.sortingOrder = order;
        ApplySpriteMaterial(renderer);

        Vector3 parentScale = target.lossyScale;
        go.transform.localScale = new Vector3(
            worldWidth / 5.12f / Mathf.Max(0.0001f, Mathf.Abs(parentScale.x)),
            worldHeight / 1.92f / Mathf.Max(0.0001f, Mathf.Abs(parentScale.y)),
            1f);

        // Позиция в мире: Unity сама пересчитает в локальные координаты родителя.
        Vector3 worldPosition = new Vector3(worldX, worldY, target.position.z);
        go.transform.position = worldPosition;
    }

    private static void SetFloat(SerializedObject so, string field, float value)
    {
        SerializedProperty property = so.FindProperty(field);
        if (property != null)
            property.floatValue = value;
    }

    private static Sprite LoadSprite(string path)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null)
            Debug.LogWarning("[ArenaPilot] спрайт не найден: " + path);
        return sprite;
    }

    /// <summary>Тот же материал спрайтов, что в существующих сценах (Sprite-Lit-Default URP 2D).</summary>
    private static void ApplySpriteMaterial(SpriteRenderer renderer)
    {
        const string guid = "a97c105638bdf8b4a8650670310a4cd3";   // материал спрайтов из Level01_Full
        string path = AssetDatabase.GUIDToAssetPath(guid);
        if (string.IsNullOrEmpty(path))
            return;

        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null)
            renderer.sharedMaterial = material;
    }

    private static void RegisterInBuildSettings()
    {
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (EditorBuildSettingsScene entry in scenes)
        {
            if (entry.path == ScenePath)
                return;
        }

        scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        Debug.Log("[ArenaPilot] сцена добавлена в Build Settings: " + ScenePath);
    }
}



