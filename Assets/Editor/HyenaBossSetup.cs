using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Идемпотентная сборка префаба трёхфазного босса-гиены.
/// Меню: Tools -> Хомяк -> Босс: собрать префаб.
///
/// Принцип: если префаб уже есть — он открывается через <c>LoadPrefabContents</c>,
/// недостающие объекты и компоненты добавляются, поля контроллера обновляются,
/// а уже назначенные вручную ссылки (VFX, HitData) не затираются. Поэтому повторный
/// запуск не «сносит» ручную работу — в отличие от билдеров, которые удаляют и создают заново.
///
/// Анимации и VFX делает Animation &amp; VFX. Если контроллера фаз ещё нет,
/// префаб собирается без Animator (это отмечается в логе).
/// </summary>
public static class HyenaBossSetup
{
    private const string PrefabPath = "Assets/Prefabs/HyenaBoss.prefab";
    private const string BossArtRoot = "Assets/Art/Enemies/HyenaBoss";
    private const string BossAnimationRoot = "Assets/Animations/Enemies/HyenaBoss";
    private const string PhasesControllerPath = BossAnimationRoot + "/Phases/HyenaBossPhases.controller";
    private const string P1IdleFramePath = BossArtRoot + "/Phases/Phase1/Idle/Boss_P1_Idle_01.png";
    private const string HudFramePath = "Assets/Art/Level01/ModularSources/UI/BossHealth_Frame.png";

    /// <summary>Высота босса в фазе 1, юниты (кадр 265 px / PPU 94.3 ≈ 2.81 — доводим масштабом).</summary>
    private const float TargetBossHeight = 3f;

    private const string PhaseFlashName = "VFX_BossPhaseFlash";
    private const string GroundMarkerName = "VFX_BossGroundMarker";
    private const string MeteorImpactName = "VFX_BossMeteorImpact";

    // Слой игроков (индекс 3 в ProjectSettings/TagManager.asset).
    private const int PlayersLayerMask = 1 << 3;

    [MenuItem("Tools/Хомяк/Босс: собрать префаб")]
    public static void Build()
    {
        EnsureFolder("Assets/Prefabs");

        bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null;
        GameObject root = exists
            ? PrefabUtility.LoadPrefabContents(PrefabPath)
            : new GameObject("HyenaBoss");

        try
        {
            ConfigureRoot(root);
            ConfigureHealth(root);
            ConfigureHitReaction(root);

            SpriteRenderer sprite = ConfigureVisual(root, out Animator animator);
            Hitbox hitbox = ConfigureHitbox(root);
            ConfigureFootPoint(root);
            ConfigureController(root, sprite, animator, hitbox);
            ConfigureHealthBar(root);

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log(exists
                ? "[HyenaBoss] префаб обновлён: " + PrefabPath
                : "[HyenaBoss] префаб создан: " + PrefabPath);
        }
        finally
        {
            if (exists)
                PrefabUtility.UnloadPrefabContents(root);
            else
                Object.DestroyImmediate(root);
        }
    }

    /// <summary>Точка входа для Unity batch: -executeMethod HyenaBossSetup.BuildForBatch.</summary>
    public static void BuildForBatch()
    {
        Build();
        Debug.Log("[HyenaBoss] BATCH BUILD DONE");
    }

    // --- Компоненты корня ---------------------------------------------------

    private static void ConfigureRoot(GameObject root)
    {
        // Physics-слоя «Characters» в проекте нет (Characters — это sorting layer),
        // поэтому босс остаётся на Default: хитбоксы героев бьют по маске Everything.
        root.layer = 0;

        Rigidbody2D body = root.GetComponent<Rigidbody2D>();

        if (body == null)
            body = root.AddComponent<Rigidbody2D>();

        body.bodyType = RigidbodyType2D.Dynamic;
        body.mass = 8f;
        body.gravityScale = 3f;
        body.linearDamping = 0.2f;
        body.angularDamping = 0.05f;
        body.freezeRotation = true;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        // Коллайдер ≈2.2 x 3.0, низ — на линии ступней (y = 0 префаба).
        BoxCollider2D collider = root.GetComponent<BoxCollider2D>();

        if (collider == null)
            collider = root.AddComponent<BoxCollider2D>();

        collider.size = new Vector2(2.2f, 3f);
        collider.offset = new Vector2(0f, 1.5f);
        collider.enabled = true;
    }

    private static void ConfigureHealth(GameObject root)
    {
        Health health = root.GetComponent<Health>();

        if (health == null)
            health = root.AddComponent<Health>();

        SetPrivate(health, "maxHealth", 140f);
        SetPrivate(health, "applyKnockback", true);
        SetPrivate(health, "invulnerabilityAfterHit", 0.08f);
        SetPrivate(health, "logDamage", false);
    }

    private static void ConfigureHitReaction(GameObject root)
    {
        HitReaction reaction = root.GetComponent<HitReaction>();

        if (reaction == null)
            reaction = root.AddComponent<HitReaction>();

        SetPrivate(reaction, "defaultFlashColor", Color.white);
        SetPrivate(reaction, "defaultFlashDuration", 0.1f);
        SetPrivate(reaction, "hitScale", 1.06f);
        SetPrivate(reaction, "maxVisualTilt", 10f);
    }

    // --- Дети: Visual / Hitbox / FootPoint ----------------------------------

    private static SpriteRenderer ConfigureVisual(GameObject root, out Animator animator)
    {
        Transform visual = FindOrCreateChild(root.transform, "Visual");
        visual.localPosition = Vector3.zero;
        visual.localRotation = Quaternion.identity;

        SpriteRenderer sprite = visual.GetComponent<SpriteRenderer>();

        if (sprite == null)
            sprite = visual.gameObject.AddComponent<SpriteRenderer>();

        // Спрайт по умолчанию — кадр Idle фазы 1, а не старый однофазный кадр:
        // если Animator по какой-то причине не запустится, босс не должен выглядеть заглушкой.
        Sprite phaseSprite = LoadPhaseIdleSprite();

        if (phaseSprite != null)
            sprite.sprite = phaseSprite;

        sprite.sortingLayerName = "Characters";
        sprite.sortingOrder = 10;
        sprite.color = Color.white;

        // Масштаб: доводим высоту визуала до TargetBossHeight (3.0 юнита).
        // Код контроллера (HyenaBossController.ApplyPhaseScale) берёт этот масштаб
        // за базу и умножает его на 1.25 в фазе 2 — двойного умножения нет.
        if (phaseSprite != null && phaseSprite.bounds.size.y > 0.01f)
        {
            float factor = TargetBossHeight / phaseSprite.bounds.size.y;
            visual.localScale = Vector3.one * factor;
            Debug.Log($"[HyenaBoss] высота спрайта {phaseSprite.bounds.size.y:0.00} → " +
                      $"Visual.localScale {factor:0.000} (цель {TargetBossHeight} юнита)");
        }
        else
        {
            visual.localScale = Vector3.one;
        }

        AnimatorController controller = FindPhasesAnimatorController();
        animator = visual.GetComponent<Animator>();

        if (controller == null)
        {
            if (animator != null)
                Object.DestroyImmediate(animator, true);

            animator = null;
            Debug.LogWarning(
                "[HyenaBoss] AnimatorController фаз не найден в " + BossAnimationRoot +
                " — префаб собран без Animator. Состояния Boss_P*_* подхватятся, " +
                "когда Animation & VFX создаст контроллер и вы пересоберёте префаб.");
        }
        else
        {
            if (animator == null)
                animator = visual.gameObject.AddComponent<Animator>();

            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            Debug.Log("[HyenaBoss] Animator: " + AssetDatabase.GetAssetPath(controller));
        }

        return sprite;
    }

    private static Hitbox ConfigureHitbox(GameObject root)
    {
        Transform hitboxTransform = FindOrCreateChild(root.transform, "Hitbox");
        hitboxTransform.localPosition = Vector3.zero;

        Hitbox hitbox = hitboxTransform.GetComponent<Hitbox>();

        if (hitbox == null)
            hitbox = hitboxTransform.gameObject.AddComponent<Hitbox>();

        // Укус босса должен задевать только игроков (слой Players = 3).
        SetPrivate(hitbox, "targetMask", (LayerMask)PlayersLayerMask);
        return hitbox;
    }

    private static void ConfigureFootPoint(GameObject root)
    {
        Transform footPoint = FindOrCreateChild(root.transform, "FootPoint");
        footPoint.localPosition = Vector3.zero;
        footPoint.localRotation = Quaternion.identity;
    }

    // --- Контроллер ---------------------------------------------------------

    private static void ConfigureController(GameObject root, SpriteRenderer sprite, Animator animator,
        Hitbox hitbox)
    {
        HyenaBossController controller = root.GetComponent<HyenaBossController>();

        if (controller == null)
            controller = root.AddComponent<HyenaBossController>();

        SerializedObject serialized = new SerializedObject(controller);

        AssignReference(serialized, "health", root.GetComponent<Health>());
        AssignReference(serialized, "hitbox", hitbox);
        AssignReference(serialized, "animator", animator);
        AssignReference(serialized, "visual", sprite != null ? sprite.transform : null);
        AssignReference(serialized, "spriteRenderer", sprite);
        AssignReference(serialized, "footPoint", root.transform.Find("FootPoint"));

        // VFX подключаются, только если Animation & VFX уже собрал префабы.
        AssignReferenceIfEmpty(serialized, "phaseFlashPrefab", FindPrefabByName(PhaseFlashName));
        AssignReferenceIfEmpty(serialized, "groundMarkerPrefab", FindPrefabByName(GroundMarkerName));
        AssignReferenceIfEmpty(serialized, "meteorImpactPrefab", FindPrefabByName(MeteorImpactName));

        // Арена 17: пол x 609..663, точка падения всегда внутри боевой зоны (контракт §3).
        SetFloat(serialized, "arenaMinX", 612f);
        SetFloat(serialized, "arenaMaxX", 660f);
        SetFloat(serialized, "fallMinX", 620f);
        SetFloat(serialized, "fallMaxX", 650f);
        SetFloat(serialized, "fallY", 0f);
        SetFloat(serialized, "superRiseHeight", 28f);
        SetFloat(serialized, "superMarkerShrinkTime", 1.6f);
        SetFloat(serialized, "superDamageRadius", 4f);
        SetInt(serialized, "superDamageMask", PlayersLayerMask);

        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    // --- HUD босса ----------------------------------------------------------

    /// <summary>Полоса HP босса: скрипт на префабе, рамка из арта подставляется, если импортирована.</summary>
    private static void ConfigureHealthBar(GameObject root)
    {
        BossHealthBar bar = root.GetComponent<BossHealthBar>();

        if (bar == null)
            bar = root.AddComponent<BossHealthBar>();

        SerializedObject serialized = new SerializedObject(bar);
        AssignReference(serialized, "health", root.GetComponent<Health>());
        AssignReference(serialized, "boss", root.GetComponent<HyenaBossController>());

        Sprite frame = AssetDatabase.LoadAssetAtPath<Sprite>(HudFramePath);

        if (frame == null)
            Debug.LogWarning("[HyenaBoss] рамка HUD не импортирована как Sprite: " + HudFramePath +
                             " — полоса соберётся без рамки");

        AssignReferenceIfEmpty(serialized, "frameSprite", frame);
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    // --- Поиск ассетов ------------------------------------------------------

    private static Sprite LoadPhaseIdleSprite()
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(P1IdleFramePath);

        if (sprite != null)
            return sprite;

        // Пока 2D Artist не выложил кадры фаз — берём любой кадр старого босса,
        // чтобы префаб не был пустым визуально.
        string[] candidates = AssetDatabase.FindAssets("t:Sprite", new[] { BossArtRoot });

        foreach (string guid in candidates)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Sprite candidate = AssetDatabase.LoadAssetAtPath<Sprite>(path);

            if (candidate != null)
            {
                Debug.LogWarning("[HyenaBoss] кадры фаз ещё не импортированы, взят временный спрайт: " + path);
                return candidate;
            }
        }

        Debug.LogWarning("[HyenaBoss] спрайты босса не найдены — SpriteRenderer оставлен пустым");
        return null;
    }

    /// <summary>Контроллер именно фаз (Boss_P*), а не старый однофазный HyenaBoss.controller.</summary>
    private static AnimatorController FindPhasesAnimatorController()
    {
        AnimatorController exact =
            AssetDatabase.LoadAssetAtPath<AnimatorController>(PhasesControllerPath);

        if (exact != null)
            return exact;

        if (!AssetDatabase.IsValidFolder(BossAnimationRoot))
            return null;

        string[] guids = AssetDatabase.FindAssets("t:AnimatorController", new[] { BossAnimationRoot });

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string fileName = System.IO.Path.GetFileNameWithoutExtension(path);

            bool looksLikePhases = fileName.IndexOf("Phases", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                                   fileName.StartsWith("Boss_P", System.StringComparison.OrdinalIgnoreCase) ||
                                   path.IndexOf("/Phases/", System.StringComparison.OrdinalIgnoreCase) >= 0;

            if (!looksLikePhases)
                continue;

            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);

            if (controller != null)
                return controller;
        }

        return null;
    }

    private static GameObject FindPrefabByName(string prefabName)
    {
        string[] guids = AssetDatabase.FindAssets(prefabName + " t:Prefab");

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);

            if (System.IO.Path.GetFileNameWithoutExtension(path) != prefabName)
                continue;

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);

            if (prefab != null)
                return prefab;
        }

        return null;
    }

    // --- Утилиты ------------------------------------------------------------

    private static Transform FindOrCreateChild(Transform parent, string childName)
    {
        Transform child = parent.Find(childName);

        if (child != null)
            return child;

        GameObject created = new GameObject(childName);
        created.transform.SetParent(parent, false);
        return created.transform;
    }

    private static void SetPrivate(Object target, string field, object value)
    {
        SerializedObject serialized = new SerializedObject(target);
        ApplyValue(serialized, field, value, target.GetType().Name);
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AssignReference(SerializedObject serialized, string field, Object value)
    {
        SerializedProperty property = serialized.FindProperty(field);

        if (property == null)
        {
            Debug.LogWarning("[HyenaBoss] поле " + field + " не найдено у HyenaBossController");
            return;
        }

        property.objectReferenceValue = value;
    }

    private static void AssignReferenceIfEmpty(SerializedObject serialized, string field, Object value)
    {
        if (value == null)
            return;

        SerializedProperty property = serialized.FindProperty(field);

        if (property == null)
            return;

        // Уже назначенную вручную ссылку не затираем — это и есть идемпотентность.
        if (property.objectReferenceValue == null)
            property.objectReferenceValue = value;
    }

    private static void SetFloat(SerializedObject serialized, string field, float value)
    {
        SerializedProperty property = serialized.FindProperty(field);

        if (property == null)
        {
            Debug.LogWarning("[HyenaBoss] поле " + field + " не найдено");
            return;
        }

        property.floatValue = value;
    }

    private static void SetInt(SerializedObject serialized, string field, int value)
    {
        SerializedProperty property = serialized.FindProperty(field);

        if (property == null)
        {
            Debug.LogWarning("[HyenaBoss] поле " + field + " не найдено");
            return;
        }

        property.intValue = value;
    }

    private static void ApplyValue(SerializedObject serialized, string field, object value, string typeName)
    {
        SerializedProperty property = serialized.FindProperty(field);

        if (property == null)
        {
            Debug.LogWarning("[HyenaBoss] поле " + field + " не найдено у " + typeName);
            return;
        }

        switch (value)
        {
            case float number:
                property.floatValue = number;
                break;
            case bool flag:
                property.boolValue = flag;
                break;
            case int integer:
                property.intValue = integer;
                break;
            case string text:
                property.stringValue = text;
                break;
            case Color color:
                property.colorValue = color;
                break;
            case LayerMask mask:
                property.intValue = mask.value;
                break;
            case Object reference:
                property.objectReferenceValue = reference;
                break;
            default:
                Debug.LogWarning("[HyenaBoss] неподдерживаемый тип значения для " + field);
                break;
        }
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;

        string parent = System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/');
        string name = System.IO.Path.GetFileName(path);

        if (string.IsNullOrEmpty(parent) || string.IsNullOrEmpty(name))
            return;

        if (!AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);

        AssetDatabase.CreateFolder(parent, name);
    }
}
