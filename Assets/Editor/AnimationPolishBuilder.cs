using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Второй проход по анимациям первого уровня: точечные правки, которые не требуют перерисовки арта,
/// и проверка контракта «имя состояния в контроллере ↔ строка, которую играет геймплейный код».
/// Меню: Tools → Хомяк → Анимации: полировка (и отдельно «проверка контракта»).
/// Арт не перезаписывает, настройки импорта не меняет, сцену не трогает.
/// </summary>
public static class AnimationPolishBuilder
{
    private const string AnimationsRoot = "Assets/Animations";
    private const string PikeSlices = "Assets/Art/Enemies/Pike/Slices";
    private const string PikeClipFolder = "Assets/Animations/Enemies/Pike";
    private const string PikeControllerPath = PikeClipFolder + "/Pike.controller";
    private const float PikeJumpFps = 12f;

    /// <summary>
    /// Контракт состояний: то, что геймплейный код вызывает через animator.Play(name).
    /// Если имя пропало из контроллера — Animator.Play молча ничего не сделает и враг «замрёт».
    /// </summary>
    private static readonly Dictionary<string, string[]> StateContracts = new Dictionary<string, string[]>
    {
        ["Hamster/Hamster_Controller"] = new[]
        {
            "Idle 0", "FastPunch", "Hook", "Spin", "JumpKick", "Charge", "ChargedPunch",
            "Hurt", "Downed", "Death", "Revive", "HGo", "BeerIdle", "BeerIntro",
            "HulkIdle", "HulkRun", "HulkJump", "HulkPunch", "HulkTransformIn", "HulkTransformOut"
        },
        // Важно: у девушки имена состояний в контроллере БЕЗ префикса HG_, хотя клипы называются HG_*
        // (в префабе HamsterGirl.prefab: hurtStateName = Hurt, reviveStateName = Revive и т.д.).
        ["HamsterGirl/HamsterGirl"] = new[]
        {
            "HGIdle", "HGRun", "HGJump", "HGFall", "HGFastPunch", "HGHook", "HGSpin", "HGJumpKick",
            "Charge", "ChargedPunch", "Hurt", "Downed", "Death", "Revive",
            "SingIdle", "SingIntro", "GirlSuperIdle", "GirlSuperAttack"
        },
        ["Enemies/Hyena/Hyena"] = new[] { "Idle", "Run", "Attack", "Hurt", "Death" },
        ["Enemies/HyenaBoss/HyenaBoss"] = new[] { "Idle", "Run", "Attack", "Hurt", "Death" },
        ["VFX/DizzyStars"] = new[] { "DizzyStars" }
    };

    /// <summary>Тайминги атаки гиены из HyenaAI.cs: windup 0.16 + active 0.16 + recovery 0.22.</summary>
    private const float HyenaAttackContractSeconds = 0.54f;
    private const float HyenaAttackTolerance = 0.02f;

    [MenuItem("Tools/Хомяк/Анимации: полировка")]
    public static void PolishAll()
    {
        ForceLoop("Hamster/Hamster_Charge");
        ForceLoop("HamsterGirl/HG_Charge");
        ForceLoop("Hamster/HFall");
        ForceLoop("HamsterGirl/HGFall");

        BuildPikeJump();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        VerifyContracts();
    }

    [MenuItem("Tools/Хомяк/Анимации: проверка контракта")]
    public static void VerifyContracts()
    {
        int problems = 0;

        foreach (KeyValuePair<string, string[]> pair in StateContracts)
        {
            string path = AnimationsRoot + "/" + pair.Key + ".controller";
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);

            if (controller == null)
            {
                Debug.LogError("[AnimContract] Нет контроллера: " + path);
                problems++;
                continue;
            }

            HashSet<string> states = new HashSet<string>(
                controller.layers[0].stateMachine.states
                    .Where(child => child.state != null)
                    .Select(child => child.state.name));

            List<string> missing = pair.Value.Where(name => !states.Contains(name)).ToList();

            if (missing.Count > 0)
            {
                Debug.LogError("[AnimContract] " + path + ": нет состояний -> " + string.Join(", ", missing));
                problems += missing.Count;
            }
            else
            {
                Debug.Log("[AnimContract] " + path + ": OK, состояний " + states.Count +
                          ", ожидаемых имён " + pair.Value.Length);
            }

            if (controller.layers[0].stateMachine.states.Length > 1 &&
                CountTransitions(controller.layers[0].stateMachine) == 0)
            {
                Debug.LogWarning("[AnimContract] " + path +
                                 ": 0 переходов — все переключения идут из кода через animator.Play. " +
                                 "Опечатка в имени состояния не даст ошибки в консоли.");
            }
        }

        // Атака гиены: длина клипа должна совпадать с суммой таймингов из кода.
        AnimationClip hyenaAttack = AssetDatabase.LoadAssetAtPath<AnimationClip>(
            AnimationsRoot + "/Enemies/Hyena/Hyena_Attack.anim");

        if (hyenaAttack != null)
        {
            float delta = Mathf.Abs(hyenaAttack.length - HyenaAttackContractSeconds);
            if (delta > HyenaAttackTolerance)
            {
                Debug.LogError("[AnimContract] Hyena_Attack: клип " + hyenaAttack.length.ToString("F3") +
                               " с, а HyenaAI ждёт " + HyenaAttackContractSeconds.ToString("F3") +
                               " с. Хитбокс разъедется с визуалом.");
                problems++;
            }
            else
            {
                Debug.Log("[AnimContract] Hyena_Attack: длина " + hyenaAttack.length.ToString("F3") +
                          " с совпадает с таймингами HyenaAI (0.16 + 0.16 + 0.22).");
            }
        }

        Debug.Log(problems == 0
            ? "[AnimContract] Проверка пройдена: расхождений нет."
            : "[AnimContract] Проблем найдено: " + problems + ". Подробности выше.");
    }

    // ---------------------------------------------------------------- правки клипов

    /// <summary>Включает зацикливание клипа (заряд и падение — состояния удержания, а не одноразовые).</summary>
    private static void ForceLoop(string clipPathWithoutExtension)
    {
        string path = AnimationsRoot + "/" + clipPathWithoutExtension + ".anim";
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);

        if (clip == null)
        {
            Debug.LogWarning("[AnimPolish] Клип не найден: " + path);
            return;
        }

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        if (settings.loopTime)
        {
            Debug.Log("[AnimPolish] " + clip.name + " уже зациклен, правка не нужна.");
            return;
        }

        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);
        Debug.Log("[AnimPolish] " + clip.name + ": включено зацикливание (loopTime = true).");
    }

    // ---------------------------------------------------------------- щука

    private static void BuildPikeJump()
    {
        Sprite[] frames = CollectFrames(PikeSlices);

        if (frames.Length == 0)
        {
            Debug.LogWarning("[AnimPolish] Pike_Jump не собран: нет кадров в " + PikeSlices);
            return;
        }

        EnsureFolder(PikeClipFolder);

        AnimationClip clip = new AnimationClip
        {
            frameRate = PikeJumpFps,
            name = "Pike_Jump"
        };

        // Путь "Visual" — та же конвенция, что у героев и босса: Animator стоит на корне, спрайт на ребёнке.
        EditorCurveBinding binding = EditorCurveBinding.PPtrCurve("Visual", typeof(SpriteRenderer), "m_Sprite");

        ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[frames.Length];
        for (int i = 0; i < frames.Length; i++)
        {
            keys[i] = new ObjectReferenceKeyframe
            {
                time = i / PikeJumpFps,
                value = frames[i]
            };
        }

        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = false;
        settings.startTime = 0f;
        settings.stopTime = frames.Length / PikeJumpFps;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        string clipPath = PikeClipFolder + "/Pike_Jump.anim";
        AnimationClip existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);

        if (existing != null)
        {
            EditorUtility.CopySerialized(clip, existing);
            EditorUtility.SetDirty(existing);
            clip = existing;
            Debug.Log("[AnimPolish] Pike_Jump обновлён: " + frames.Length + " кадров, " +
                      PikeJumpFps + " FPS, " + (frames.Length / PikeJumpFps).ToString("F2") + " с.");
        }
        else
        {
            AssetDatabase.CreateAsset(clip, clipPath);
            Debug.Log("[AnimPolish] Pike_Jump создан: " + frames.Length + " кадров, " +
                      PikeJumpFps + " FPS, " + (frames.Length / PikeJumpFps).ToString("F2") + " с.");
        }

        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(PikeControllerPath);

        if (controller == null)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(PikeControllerPath);
        }
        else
        {
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            foreach (ChildAnimatorState child in machine.states)
            {
                if (child.state != null)
                    machine.RemoveState(child.state);
            }
        }

        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
        AnimatorState state = stateMachine.AddState("Pike_Jump");
        state.motion = clip;
        stateMachine.defaultState = state;

        EditorUtility.SetDirty(controller);
        Debug.Log("[AnimPolish] Контроллер щуки: " + PikeControllerPath + " (состояние Pike_Jump, переходов 0).");
    }

    private static Sprite[] CollectFrames(string folder)
    {
        if (!AssetDatabase.IsValidFolder(folder))
            return new Sprite[0];

        return AssetDatabase.FindAssets("t:Texture2D", new[] { folder })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(path => path.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase))
            .OrderBy(path => path, System.StringComparer.Ordinal)
            .SelectMany(path => AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<Sprite>()
                .OrderBy(sprite => sprite.name, System.StringComparer.Ordinal))
            .ToArray();
    }

    private static int CountTransitions(AnimatorStateMachine stateMachine)
    {
        int total = stateMachine.anyStateTransitions.Length;
        foreach (ChildAnimatorState child in stateMachine.states)
        {
            if (child.state != null)
                total += child.state.transitions.Length;
        }

        return total;
    }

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
