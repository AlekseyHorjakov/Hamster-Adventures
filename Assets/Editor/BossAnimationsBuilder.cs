using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Собирает анимации трёхфазного босса-гиены из нарезанных кадров 2D Artist.
/// Меню: Tools → Хомяк → Босс: анимации.
///
/// Контракт с артом: кадры лежат в Assets/Art/Enemies/HyenaBoss/Phases/Phase{N}/{Action}/,
/// по одному PNG на кадр, имена сортируются как кадровая последовательность.
/// Клип — sprite-flipbook через PPtrCurve m_Sprite, путь "Visual" (как у остальных клипов проекта).
/// Скрипт только читает арт, ничего не двигает и не меняет настройки импорта.
/// </summary>
public static class BossAnimationsBuilder
{
    private const string FramesRoot = "Assets/Art/Enemies/HyenaBoss/Phases";
    private const string ClipsFolder = "Assets/Animations/Enemies/HyenaBoss/Phases";
    private const string ControllerPath = ClipsFolder + "/HyenaBossPhases.controller";
    // ВАЖНО: у префаба HyenaBoss.prefab Animator стоит НА том же GameObject, что и SpriteRenderer
    // (объект называется "Visual"), а не на корне. Поэтому путь привязки кривой — пустой:
    // с "Visual" Unity искал бы дочерний объект Visual внутри Visual и не находил его,
    // Animator играл состояния, но спрайт не менялся (босс стоял статикой).
    private const string SpriteRendererPath = "";

    private const string DefaultStateName = "Boss_P1_Idle";

    private const string MfIdle = "Idle";
    private const string MfRun = "Run";
    private const string MfAttack = "Attack";
    private const string MfHit = "Hit";
    private const string MfJump = "Jump";

    /// <summary>Описание будущих клипов: имя, папка кадров, FPS, зацикливание.</summary>
    private sealed class ClipSpec
    {
        public string Name;
        public string FramesFolder;
        public float Fps;
        public bool Loop;
    }

    private static readonly ClipSpec[] Specs =
    {
        new ClipSpec { Name = "Boss_P1_Idle",   FramesFolder = "Phase1/Idle",   Fps = 8f,  Loop = true },
        new ClipSpec { Name = "Boss_P1_Run",    FramesFolder = "Phase1/Run",    Fps = 14f, Loop = true },
        new ClipSpec { Name = "Boss_P1_Attack", FramesFolder = "Phase1/Attack", Fps = 16f, Loop = false },
        new ClipSpec { Name = "Boss_P1_Hit",    FramesFolder = "Phase1/Hit",    Fps = 14f, Loop = false },
        new ClipSpec { Name = "Boss_P1_Jump",   FramesFolder = "Phase1/Jump",   Fps = 14f, Loop = false },

        new ClipSpec { Name = "Boss_P2_Idle",   FramesFolder = "Phase2/Idle",   Fps = 8f,  Loop = true },
        new ClipSpec { Name = "Boss_P2_Run",    FramesFolder = "Phase2/Run",    Fps = 14f, Loop = true },
        new ClipSpec { Name = "Boss_P2_Attack", FramesFolder = "Phase2/Attack", Fps = 16f, Loop = false },
        new ClipSpec { Name = "Boss_P2_Hit",    FramesFolder = "Phase2/Hit",    Fps = 14f, Loop = false },
        new ClipSpec { Name = "Boss_P2_Jump",   FramesFolder = "Phase2/Jump",   Fps = 14f, Loop = false },

        new ClipSpec { Name = "Boss_P3_Idle",   FramesFolder = "Phase3/Idle",   Fps = 8f,  Loop = true },
        new ClipSpec { Name = "Boss_P3_Run",    FramesFolder = "Phase3/Run",    Fps = 14f, Loop = true },
        new ClipSpec { Name = "Boss_P3_Attack", FramesFolder = "Phase3/Attack", Fps = 16f, Loop = false },
        new ClipSpec { Name = "Boss_P3_Hit",    FramesFolder = "Phase3/Hit",    Fps = 14f, Loop = false },
        new ClipSpec { Name = "Boss_P3_Jump",   FramesFolder = "Phase3/Jump",   Fps = 14f, Loop = false },

        new ClipSpec { Name = "Boss_P3_SuperAttack", FramesFolder = "Phase3/SuperAttack", Fps = 12f, Loop = false },
        new ClipSpec { Name = "Boss_Death",          FramesFolder = "Phase3/Death",       Fps = 12f, Loop = false },
    };

    [MenuItem("Tools/Хомяк/Босс: анимации")]
    public static void BuildAll()
    {
        EnsureFolder(ClipsFolder);

        List<AnimationClip> created = new List<AnimationClip>();
        List<string> missing = new List<string>();

        foreach (ClipSpec spec in Specs)
        {
            string folder = FramesRoot + "/" + spec.FramesFolder + "/";
            Sprite[] frames = CollectFrames(folder);

            if (frames.Length == 0)
            {
                missing.Add(spec.Name + " (" + folder + ")");
                continue;
            }

            if (frames.Length != 12)
            {
                Debug.LogWarning("[BossAnimationsBuilder] " + spec.Name + ": кадров " + frames.Length +
                                 " вместо 12. Клип будет собран по фактическому числу.");
            }

            AnimationClip clip = BuildClip(spec, frames);
            created.Add(clip);
        }

        if (created.Count == 0)
        {
            Debug.LogError("[BossAnimationsBuilder] Ни одного клипа не собрано: нет нарезанных кадров в " + FramesRoot);
            return;
        }

        BuildController(created);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[BossAnimationsBuilder] Клипов собрано: " + created.Count +
                  " из " + Specs.Length + ". Контроллер: " + ControllerPath);

        if (missing.Count > 0)
            Debug.LogWarning("[BossAnimationsBuilder] Не хватает кадров для: " + string.Join(", ", missing));

        ReportBossScale();
    }

    /// <summary>Только логи: есть ли кадры, сколько их и какой рост босса получается при текущем PPU.</summary>
    [MenuItem("Tools/Хомяк/Босс: проверка анимаций")]
    public static void VerifyOnly()
    {
        foreach (ClipSpec spec in Specs)
        {
            string folder = FramesRoot + "/" + spec.FramesFolder + "/";
            Sprite[] frames = CollectFrames(folder);
            Debug.Log("[BossAnimationsBuilder] " + spec.Name + ": кадров " + frames.Length +
                      (frames.Length > 0 ? ", первый = " + frames[0].name : ", папка пуста или её нет") +
                      " (" + folder + ")");
        }

        ReportBossScale();
    }

    // ---------------------------------------------------------------- клипы

    private static AnimationClip BuildClip(ClipSpec spec, Sprite[] frames)
    {
        AnimationClip clip = new AnimationClip
        {
            frameRate = spec.Fps,
            name = spec.Name
        };

        EditorCurveBinding binding = EditorCurveBinding.PPtrCurve(
            SpriteRendererPath,
            typeof(SpriteRenderer),
            "m_Sprite");

        ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[frames.Length];
        for (int i = 0; i < frames.Length; i++)
        {
            keys[i] = new ObjectReferenceKeyframe
            {
                time = i / spec.Fps,
                value = frames[i]
            };
        }

        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        // Длительность — ровно столько кадров, сколько есть: последний кадр держится 1/FPS.
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = spec.Loop;
        settings.startTime = 0f;
        settings.stopTime = frames.Length / spec.Fps;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        string path = ClipsFolder + "/" + spec.Name + ".anim";
        AnimationClip existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);

        if (existing != null)
        {
            // Перезапись содержимого, чтобы не плодить копии и не ломать ссылки из контроллера.
            EditorUtility.CopySerialized(clip, existing);
            EditorUtility.SetDirty(existing);
            Debug.Log("[BossAnimationsBuilder] Обновлён клип: " + path + " (" + frames.Length + " кадров, " +
                      spec.Fps + " FPS, loop=" + spec.Loop + ")");
            return existing;
        }

        AssetDatabase.CreateAsset(clip, path);
        Debug.Log("[BossAnimationsBuilder] Создан клип: " + path + " (" + frames.Length + " кадров, " +
                  spec.Fps + " FPS, loop=" + spec.Loop + ")");
        return clip;
    }

    // ---------------------------------------------------------------- контроллер

    private static void BuildController(List<AnimationClip> clips)
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);

        if (controller == null)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            Debug.Log("[BossAnimationsBuilder] Создан контроллер: " + ControllerPath);
        }
        else
        {
            // Состояния пересобираем заново: контроллер принадлежит боссу, чужих состояний в нём нет.
            AnimatorStateMachine root = controller.layers[0].stateMachine;
            foreach (ChildAnimatorState child in root.states)
            {
                if (child.state != null)
                    root.RemoveState(child.state);
            }
        }

        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
        AnimatorState defaultState = null;

        foreach (AnimationClip clip in clips)
        {
            // Имя состояния совпадает с именем клипа: геймплей играет состояния через animator.Play(name).
            AnimatorState state = stateMachine.AddState(clip.name);
            state.motion = clip;
            state.writeDefaultValues = true;

            if (clip.name == DefaultStateName)
                defaultState = state;
        }

        // Переходов не создаём сознательно: проект управляет состояниями через animator.Play (см. HyenaAI).
        stateMachine.defaultState = defaultState != null
            ? defaultState
            : stateMachine.states.Length > 0 ? stateMachine.states[0].state : null;

        EditorUtility.SetDirty(controller);
        Debug.Log("[BossAnimationsBuilder] Состояний в контроллере: " + stateMachine.states.Length +
                  ", переходов: " + (stateMachine.anyStateTransitions.Length + CountTransitions(stateMachine)) +
                  " (ожидается 0)");
    }

    private static int CountTransitions(AnimatorStateMachine stateMachine)
    {
        int total = 0;
        foreach (ChildAnimatorState child in stateMachine.states)
        {
            if (child.state != null)
                total += child.state.transitions.Length;
        }

        return total;
    }

    // ---------------------------------------------------------------- кадры

    private static Sprite[] CollectFrames(string folder)
    {
        if (!AssetDatabase.IsValidFolder(folder.TrimEnd('/')))
            return new Sprite[0];

        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folder.TrimEnd('/') });
        List<string> paths = guids
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(path => path.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase))
            .OrderBy(path => path, System.StringComparer.Ordinal)
            .ToList();

        List<Sprite> frames = new List<Sprite>();
        foreach (string path in paths)
        {
            // Один PNG может быть как одиночным спрайтом, так и нарезанным листом —
            // поддерживаем оба случая, порядок внутри файла по имени спрайта.
            Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<Sprite>()
                .OrderBy(sprite => sprite.name, System.StringComparer.Ordinal)
                .ToArray();

            if (sprites.Length == 0)
                Debug.LogWarning("[BossAnimationsBuilder] PNG не импортирован как Sprite: " + path);

            frames.AddRange(sprites);
        }

        return frames.ToArray();
    }

    /// <summary>Пишет в лог фактический рост босса в юнитах — контроль требования «≈3.0 юнита».</summary>
    private static void ReportBossScale()
    {
        Sprite[] idle = CollectFrames(FramesRoot + "/Phase1/Idle/");
        if (idle.Length == 0)
        {
            Debug.Log("[BossAnimationsBuilder] Рост босса не измерить: кадров Phase1/Idle нет.");
            return;
        }

        Sprite first = idle[0];
        float height = first.bounds.size.y;
        Debug.Log("[BossAnimationsBuilder] Phase1/Idle первый кадр: " + first.name +
                  ", высота в юнитах = " + height.ToString("F2") +
                  " (цель ≈3.0), pixelsPerUnit = " + first.pixelsPerUnit +
                  ", pivot = " + first.pivot);
    }

    // ---------------------------------------------------------------- утилиты

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;

        string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        string leaf = Path.GetFileName(path);

        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);

        AssetDatabase.CreateFolder(parent, leaf);
    }
}
