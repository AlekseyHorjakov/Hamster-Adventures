using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

/// <summary>
/// Единая точка звука Hamster Adventures: пул из 32 AudioSource, музыка меню и подписка
/// на геймплейные события (движение, удары, урон, босс). Геймплей про аудио не знает —
/// связь только через существующие C#-события и (опционально) через рефлексию по боссу.
/// Создаётся в сцене MainMenu скриптом Assets/Editor/AudioSetupBuilder.cs; если сцена
/// загружена напрямую (без меню) — инстанс поднимается сам через EnsureInstance.
/// </summary>
public sealed class AudioDirector : MonoBehaviour
{
    public static AudioDirector Instance { get; private set; }

    [Header("Пул источников")]
    [SerializeField] private int sourcePoolSize = 32;
    [SerializeField] private int uiSourceCount = 2;

    [Header("Музыка меню")]
    [SerializeField] private AudioClip menuMusic;
    [SerializeField, Range(0f, 1f)] private float menuMusicVolume = 0.6f;
    [SerializeField] private float musicFadeIn = 1.2f;
    [SerializeField] private float musicFadeOut = 1.5f;
    [SerializeField] private string menuSceneName = "MainMenu";

    [Header("Микшер (необязательно)")]
    [SerializeField] private AudioMixerGroup musicGroup;
    [SerializeField] private AudioMixerGroup sfxGroup;
    [SerializeField] private AudioMixerGroup uiGroup;

    [Header("Наборы звуков")]
    [SerializeField] private AudioClip[] hitLight;
    [SerializeField] private AudioClip[] hitHeavy;
    [SerializeField] private AudioClip[] swing;
    [SerializeField] private AudioClip[] jump;
    [SerializeField] private AudioClip[] land;
    [SerializeField] private AudioClip[] hyenaGrowl;
    [SerializeField] private AudioClip[] enemyDeath;
    [SerializeField] private AudioClip[] bossSlam;
    [SerializeField] private AudioClip[] whooshLong;
    [SerializeField] private AudioClip[] phaseFlash;
    [SerializeField] private AudioClip[] uiHover;
    [SerializeField] private AudioClip[] uiClick;
    [SerializeField] private AudioClip[] uiPause;

    [Header("Громкости категорий")]
    [SerializeField, Range(0f, 1f)] private float hitLightVolume = 0.55f;
    [SerializeField, Range(0f, 1f)] private float hitHeavyVolume = 0.8f;
    [SerializeField, Range(0f, 1f)] private float swingVolume = 0.5f;
    [SerializeField, Range(0f, 1f)] private float jumpVolume = 0.55f;
    [SerializeField, Range(0f, 1f)] private float landVolume = 0.6f;
    [SerializeField, Range(0f, 1f)] private float growlVolume = 0.75f;
    [SerializeField, Range(0f, 1f)] private float deathVolume = 0.85f;
    [SerializeField, Range(0f, 1f)] private float slamVolume = 0.95f;
    [SerializeField, Range(0f, 1f)] private float whooshVolume = 0.8f;
    [SerializeField, Range(0f, 1f)] private float flashVolume = 0.85f;
    [SerializeField, Range(0f, 1f)] private float uiVolume = 0.6f;

    [Header("Отладка")]
    [SerializeField] private bool logSubscriptions;

    private AudioSource[] voices;
    private float[] voiceStartAt;
    private int nextVoice;
    private AudioSource musicSource;

    private readonly List<Action> sceneUnsubscribers = new List<Action>();
    private readonly List<Delegate> bossHandlers = new List<Delegate>();
    private readonly List<EventInfo> bossEvents = new List<EventInfo>();
    private readonly List<object> bossTargets = new List<object>();
    private bool bossWarningLogged;

    // Идемпотентность: instanceID объектов, на которые уже подписаны.
    // Босс на арене неактивен на старте (его включает EncounterController), поэтому
    // подписка делается на неактивные инстансы и не должна дублироваться.
    private readonly HashSet<UnityEngine.Object> subscribedMovement = new HashSet<UnityEngine.Object>();
    private readonly HashSet<UnityEngine.Object> subscribedAttack = new HashSet<UnityEngine.Object>();
    private readonly HashSet<UnityEngine.Object> subscribedHealth = new HashSet<UnityEngine.Object>();
    private readonly HashSet<UnityEngine.Object> subscribedBoss = new HashSet<UnityEngine.Object>();
    private float nextBossScan;
    private const float BossScanInterval = 2f;

    private static readonly string[] BossEventNames =
    {
        "BossPhaseChanged", "BossSuperStarted", "BossSuperLanded", "BossDamaged", "BossDied"
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureInstance()
    {
        if (Instance != null) return;
        var go = new GameObject("AudioDirector (auto)");
        go.AddComponent<AudioDirector>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        BuildPool();
        BuildMusicSource();
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
        HandleSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        ClearSceneSubscriptions();
    }

    // ------------------------------------------------------------------ пул

    private void BuildPool()
    {
        int size = Mathf.Max(4, sourcePoolSize);
        voices = new AudioSource[size];
        voiceStartAt = new float[size];
        var root = new GameObject("SfxPool").transform;
        root.SetParent(transform, false);
        for (int i = 0; i < size; i++)
        {
            var go = new GameObject($"Voice_{i:00}");
            go.transform.SetParent(root, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = false;
            src.spatialBlend = 0f;
            src.volume = 1f;
            src.outputAudioMixerGroup = i < uiSourceCount ? uiGroup : sfxGroup;
            voices[i] = src;
        }
    }

    private void BuildMusicSource()
    {
        var go = new GameObject("MusicSource");
        go.transform.SetParent(transform, false);
        musicSource = go.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.spatialBlend = 0f;
        musicSource.ignoreListenerPause = true;
        musicSource.volume = 0f;
        musicSource.outputAudioMixerGroup = musicGroup;
    }

    /// <summary>
    /// Возвращает индекс голоса. Сначала свободный (звук стартует в этом же кадре),
    /// если свободных нет — вытесняется самый старый по времени старта, чтобы короткий
    /// SFX не ждал окончания предыдущего и не воспринимался как «отстаёт».
    /// </summary>
    private int NextVoiceIndex(bool ui)
    {
        int from = ui ? 0 : Mathf.Min(uiSourceCount, voices.Length);
        int count = ui ? Mathf.Min(uiSourceCount, voices.Length) : voices.Length - from;
        if (count <= 0) return 0;

        for (int i = 0; i < count; i++)
        {
            int idx = from + ((nextVoice + i) % count);
            if (!voices[idx].isPlaying)
            {
                nextVoice = (nextVoice + 1) % count;
                return idx;
            }
        }

        int oldest = from;
        float oldestStart = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            int idx = from + i;
            if (voiceStartAt[idx] < oldestStart)
            {
                oldestStart = voiceStartAt[idx];
                oldest = idx;
            }
        }

        nextVoice = (nextVoice + 1) % count;
        return oldest;
    }

    // ------------------------------------------------------------------ API

    /// <summary>Проиграть случайный клип из набора. loop — для длинных эффектов (падение метеорита).</summary>
    public void PlaySet(AudioClip[] set, float volume, float pitchJitter = 0.06f, bool loop = false, bool ui = false)
    {
        if (set == null || set.Length == 0) return;
        var clip = set[UnityEngine.Random.Range(0, set.Length)];
        if (clip == null) return;

        int index = NextVoiceIndex(ui);
        var src = voices[index];
        if (src.isPlaying) src.Stop();
        src.clip = clip;
        src.loop = loop;
        src.volume = Mathf.Clamp01(volume * SfxUserVolume());
        src.pitch = 1f + UnityEngine.Random.Range(-pitchJitter, pitchJitter);
        src.outputAudioMixerGroup = ui ? uiGroup : sfxGroup;
        src.Play();
        voiceStartAt[index] = Time.unscaledTime;
    }

    public void PlayMenuMusic()
    {
        if (menuMusic == null || musicSource == null) return;
        musicSource.clip = menuMusic;
        musicSource.loop = true;
        StopAllCoroutines();
        StartCoroutine(FadeMusic(menuMusicVolume * MusicUserVolume(), musicFadeIn));
    }

    public void FadeOutMenuMusic()
    {
        if (musicSource == null || !musicSource.isPlaying) return;
        StopAllCoroutines();
        StartCoroutine(FadeMusic(0f, musicFadeOut, stopAfter: true));
    }

    public void PlayUiHover() => PlaySet(uiHover, uiVolume, 0.02f, false, true);
    public void PlayUiClick() => PlaySet(uiClick, uiVolume, 0.02f, false, true);
    public void PlayUiPause() => PlaySet(uiPause, uiVolume, 0.02f, false, true);

    private IEnumerator FadeMusic(float target, float duration, bool stopAfter = false)
    {
        float start = musicSource.volume;
        if (!musicSource.isPlaying) musicSource.Play();
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            musicSource.volume = Mathf.Lerp(start, target, duration <= 0f ? 1f : t / duration);
            yield return null;
        }

        musicSource.volume = target;
        if (stopAfter)
        {
            musicSource.Stop();
            musicSource.clip = null;
        }
    }

    private static float MusicUserVolume() => Mathf.Clamp01(PlayerPrefs.GetFloat("audio.music", 1f));
    private static float SfxUserVolume() => Mathf.Clamp01(PlayerPrefs.GetFloat("audio.sfx", 1f));

    // ------------------------------------------------------- подписки на события

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ClearSceneSubscriptions();
        RefreshSubscriptions();

        if (musicSource == null) return;
        if (scene.name == menuSceneName)
        {
            if (!musicSource.isPlaying || musicSource.clip != menuMusic) PlayMenuMusic();
        }
        else
        {
            FadeOutMenuMusic();
        }
    }

    /// <summary>
    /// Публичная повторная подписка: безопасно вызывать в любой момент (например, после
    /// активации босса на арене). Уже подписанные инстансы повторно не подписываются.
    /// </summary>
    public void RefreshSubscriptions()
    {
        EnsureInstanceAlive();
        SubscribeSceneObjects(SceneManager.GetActiveScene());
        SubscribeBoss();
    }

    private void EnsureInstanceAlive()
    {
        // после смены сцены пул/музыка могут отсутствовать при ручном Destroy — восстановим
        if (voices == null || voices.Length == 0) BuildPool();
        if (musicSource == null) BuildMusicSource();
    }

    private void ClearSceneSubscriptions()
    {
        foreach (var unsub in sceneUnsubscribers) unsub();
        sceneUnsubscribers.Clear();
        subscribedMovement.Clear();
        subscribedAttack.Clear();
        subscribedHealth.Clear();

        for (int i = 0; i < bossHandlers.Count; i++)
        {
            try { bossEvents[i].RemoveEventHandler(bossTargets[i], bossHandlers[i]); }
            catch (Exception e) { Debug.LogWarning($"[Audio] не удалось отписаться от {bossEvents[i].Name}: {e.Message}"); }
        }

        bossHandlers.Clear();
        bossEvents.Clear();
        bossTargets.Clear();
        subscribedBoss.Clear();
    }

    private void SubscribeSceneObjects(Scene scene)
    {
        foreach (var movement in FindAll<HamsterMovement>())
        {
            if (movement == null || !subscribedMovement.Add(movement)) continue;
            Action onJump = () => PlaySet(jump, jumpVolume, 0.08f);
            Action<float> onLand = impact => PlaySet(land, Mathf.Lerp(landVolume * 0.6f, landVolume, Mathf.Clamp01(impact / 20f)), 0.02f);
            movement.Jumped += onJump;
            movement.Landed += onLand;
            sceneUnsubscribers.Add(() => { movement.Jumped -= onJump; movement.Landed -= onLand; });
        }

        foreach (var attack in FindAll<AttackController>())
        {
            if (attack == null || !subscribedAttack.Add(attack)) continue;
            Action onAttack = () => PlaySet(swing, swingVolume, 0.12f);
            attack.AttackPerformed += onAttack;
            sceneUnsubscribers.Add(() => attack.AttackPerformed -= onAttack);
        }

        // Health — с Include: у неактивного босса (HyenaBoss_Arena) события живут на компоненте
        // независимо от activeInHierarchy, поэтому подписка работает и до активации арены.
        foreach (var health in FindAll<Health>(FindObjectsInactive.Include))
        {
            if (health == null || !subscribedHealth.Add(health)) continue;
            Action<DamageInfo> onDamaged = info =>
            {
                bool heavy = info.impactWeight == HitImpactWeight.Heavy || info.impactWeight == HitImpactWeight.Launch;
                PlaySet(heavy ? hitHeavy : hitLight, heavy ? hitHeavyVolume : hitLightVolume, 0.1f);
            };
            Action onDied = () => PlaySet(enemyDeath, deathVolume, 0.08f);
            health.Damaged += onDamaged;
            health.Died += onDied;
            sceneUnsubscribers.Add(() => { health.Damaged -= onDamaged; health.Died -= onDied; });
        }

        if (logSubscriptions)
        {
            Debug.Log($"[Audio] сцена '{scene.name}': подписки обновлены (Health: {subscribedHealth.Count}, босс: {subscribedBoss.Count})");
        }
    }

    private static IEnumerable<T> FindAll<T>(FindObjectsInactive inactive = FindObjectsInactive.Exclude) where T : UnityEngine.Object
    {
        return UnityEngine.Object.FindObjectsByType<T>(inactive);
    }

    // ------------------------------------------------------------- босс (рефлексия)

    /// <summary>
    /// Класс босса пишет Gameplay Programmer параллельно, поэтому прямых ссылок нет:
    /// ищем тип HyenaBossController и подписываемся на его публичные события по имени.
    /// Если класса ещё нет — пишем одно предупреждение и работаем без звуков босса.
    /// </summary>
    private void SubscribeBoss()
    {
        var type = FindTypeByName("HyenaBossController");
        if (type == null)
        {
            if (!bossWarningLogged)
            {
                bossWarningLogged = true;
                Debug.Log("[Audio] HyenaBossController не найден — звуки босса ждут появления класса (это ожидаемо до мержа Gameplay Programmer).");
            }
            return;
        }

        var events = type.GetEvents(BindingFlags.Public | BindingFlags.Instance)
            .Where(e => BossEventNames.Contains(e.Name))
            .ToArray();
        if (events.Length == 0) return;

        var instances = UnityEngine.Object.FindObjectsByType(type, FindObjectsInactive.Include);
        int added = 0;
        foreach (var instance in instances)
        {
            if (instance == null) continue;
            var bossObject = (UnityEngine.Object)instance;
            if (!subscribedBoss.Add(bossObject)) continue;
            added++;
            foreach (var ev in events)
            {
                try
                {
                    var handler = CreateHandler(ev.EventHandlerType, ev.Name);
                    ev.AddEventHandler(instance, handler);
                    bossTargets.Add(instance);
                    bossEvents.Add(ev);
                    bossHandlers.Add(handler);
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[Audio] подписка на {ev.Name} не удалась: {e.Message}");
                }
            }
        }

        if (added > 0)
        {
            Debug.Log($"[Audio] босс найден ({type.Name}) на объектах: {added} (включая неактивные), подписок: {bossHandlers.Count}");
        }
    }

    private static Type FindTypeByName(string name)
    {
        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type[] types;
            try { types = asm.GetTypes(); }
            catch { continue; }
            foreach (var t in types)
            {
                if (t.Name == name) return t;
            }
        }
        return null;
    }

    /// <summary>Делегат под событие произвольной сигнатуры: аргументы упаковываются в object[].</summary>
    private Delegate CreateHandler(Type handlerType, string eventName)
    {
        var invoke = handlerType.GetMethod("Invoke");
        if (invoke == null) throw new InvalidOperationException("у события нет Invoke");

        var parameters = invoke.GetParameters()
            .Select(p => Expression.Parameter(p.ParameterType, p.Name))
            .ToArray();

        var method = typeof(AudioDirector).GetMethod(nameof(OnBossEvent), BindingFlags.Instance | BindingFlags.NonPublic);
        var argsArray = Expression.NewArrayInit(
            typeof(object),
            parameters.Select(p => (Expression)Expression.Convert(p, typeof(object))));

        var body = Expression.Call(Expression.Constant(this), method, Expression.Constant(eventName), argsArray);
        return Expression.Lambda(handlerType, body, parameters).Compile();
    }

    private void OnBossEvent(string eventName, object[] args)
    {
        switch (eventName)
        {
            case "BossPhaseChanged":
                PlaySet(phaseFlash, flashVolume, 0.04f);
                PlaySet(hyenaGrowl, growlVolume, 0.06f);
                Debug.Log("[Audio] смена фазы босса → phase_flash + рык");
                break;
            case "BossSuperStarted":
                PlaySet(whooshLong, whooshVolume, 0.03f);
                Debug.Log("[Audio] супер босса начался → whoosh_long");
                break;
            case "BossSuperLanded":
                PlaySet(bossSlam, slamVolume, 0.04f);
                PlaySet(hitHeavy, hitHeavyVolume, 0.05f);
                Debug.Log("[Audio] метеорит босса → boss_slam");
                break;
            case "BossDamaged":
                break;
            case "BossDied":
                PlaySet(enemyDeath, deathVolume, 0.03f);
                PlaySet(bossSlam, slamVolume * 0.7f, 0.03f);
                Debug.Log("[Audio] босс погиб → enemy_death + boss_slam");
                break;
        }
    }

    // ------------------------------------------------------------- пауза/громкость

    private void Update()
    {
        // Босс на арене неактивен на старте — это покрывает подписка с Include.
        // Опрос нужен только для случая, когда босс вообще появится позже (динамический спавн).
        if (subscribedBoss.Count > 0 || Time.unscaledTime < nextBossScan) return;
        nextBossScan = Time.unscaledTime + BossScanInterval;
        SubscribeBoss();
    }

    private void OnEnable() => GamePause.Changed += HandlePauseChanged;
    private void OnDisable() => GamePause.Changed -= HandlePauseChanged;

    private void HandlePauseChanged(bool paused)
    {
        // Time.timeScale = 0 сам по себе аудио не останавливает; UI-звук должен играть и на паузе,
        // музыку оставляем (она с ignoreListenerPause), SFX глушим штатной паузой листенера.
        AudioListener.pause = paused;
        if (paused) PlayUiPause();
    }
}



