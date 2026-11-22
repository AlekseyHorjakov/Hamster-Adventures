using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Полоса здоровья босса с отметками фаз (66% / 33%).
///
/// UI создаётся кодом при старте: в проекте HUD игроков тоже собирается в рантайме
/// (`HealthHud`), а префаб босса не должен тащить в себя Canvas со сценовыми ссылками.
/// Внешний вид подключается спрайтами из арта (`BossHealth_Frame.png`), если они
/// назначены; без спрайтов полоса всё равно работает (простой прямоугольник).
///
/// Скрипт живёт в префабе босса, ссылки на Health/контроллер ставит
/// `HyenaBossSetup` (Assets/Editor/HyenaBossSetup.cs).
/// </summary>
[DisallowMultipleComponent]
public sealed class BossHealthBar : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private Health health;
    [SerializeField] private HyenaBossController boss;

    [Header("Внешний вид")]
    [Tooltip("Рамка полосы (BossHealth_Frame). Необязательно.")]
    [SerializeField] private Sprite frameSprite;

    [Tooltip("Заливка полосы. Необязательно — без неё полоса рисуется цветом.")]
    [SerializeField] private Sprite fillSprite;

    [SerializeField] private Color fillColor = new Color(0.78f, 0.12f, 0.12f, 1f);
    [SerializeField] private Color phase2Color = new Color(1f, 0.35f, 0.15f, 1f);
    [SerializeField] private Color phase3Color = new Color(1f, 0.85f, 0.2f, 1f);

    [Header("Размеры")]
    [SerializeField] private Vector2 barSize = new Vector2(520f, 22f);
    [Tooltip("Отступ от верха экрана, px (при эталоне 1080p)")]
    [SerializeField] private float topOffset = 26f;

    [SerializeField] private bool hideUntilFirstDamage = true;

    private GameObject canvasRoot;
    private Image fillImage;
    private RectTransform fillRect;
    private Image phase2Tick;
    private Image phase3Tick;
    private bool subscribed;

    private void Awake()
    {
        if (health == null)
            health = GetComponent<Health>();

        if (boss == null)
            boss = GetComponent<HyenaBossController>();

        BuildUi();
        ApplyHealth(health != null ? health.Current : 0f, health != null ? health.Max : 1f);
    }

    private void OnEnable()
    {
        if (subscribed || health == null)
            return;

        health.Changed += OnHealthChanged;
        health.Died += OnBossDied;
        subscribed = true;

        if (boss != null)
            boss.BossPhaseChanged += OnPhaseChanged;
    }

    private void OnDisable()
    {
        if (!subscribed || health == null)
            return;

        health.Changed -= OnHealthChanged;
        health.Died -= OnBossDied;
        subscribed = false;

        if (boss != null)
            boss.BossPhaseChanged -= OnPhaseChanged;
    }

    private void OnDestroy()
    {
        if (canvasRoot != null)
            Destroy(canvasRoot);
    }

    // --- UI -----------------------------------------------------------------

    private void BuildUi()
    {
        canvasRoot = new GameObject("BossHealthBar_Canvas");
        canvasRoot.transform.SetParent(null, false);

        Canvas canvas = canvasRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasRoot.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // Контейнер полосы: по центру сверху.
        RectTransform root = CreateRect(canvasRoot.transform, "Bar", barSize);
        root.anchorMin = new Vector2(0.5f, 1f);
        root.anchorMax = new Vector2(0.5f, 1f);
        root.pivot = new Vector2(0.5f, 1f);
        root.anchoredPosition = new Vector2(0f, -topOffset);

        // Подложка (тёмная).
        Image background = CreateImage(root, "Background", new Color(0.05f, 0.03f, 0.03f, 0.85f));
        Stretch(background.rectTransform);

        // Заливка здоровья.
        fillImage = CreateImage(root, "Fill", fillColor);
        fillRect = fillImage.rectTransform;
        Stretch(fillRect);
        fillRect.offsetMin = new Vector2(3f, 3f);
        fillRect.offsetMax = new Vector2(-3f, -3f);

        // Переключаем на спрайт заливки, если он есть (без спрайта остаётся цвет).
        if (fillSprite != null)
            fillImage.sprite = fillSprite;

        fillImage.type = Image.Type.Filled;
        fillImage.fillMethod = Image.FillMethod.Horizontal;
        fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
        fillImage.raycastTarget = false;

        // Отметки фаз: 66% и 33% (контракт BOSS_CONTRACT §3).
        phase2Tick = CreateTick(root, 0.34f);
        phase3Tick = CreateTick(root, 0.67f);

        // Рамка из арта сверху, чтобы не перекрывалась заливкой.
        if (frameSprite != null)
        {
            Image frame = CreateImage(root, "Frame", Color.white);
            frame.sprite = frameSprite;
            frame.preserveAspect = false;
            Stretch(frame.rectTransform);
            frame.raycastTarget = false;
        }

        canvasRoot.SetActive(!hideUntilFirstDamage);
    }

    private static Image CreateTick(RectTransform parent, float normalizedFromLeft)
    {
        Image tick = CreateImage(parent, "PhaseTick", new Color(0f, 0f, 0f, 0.65f));
        RectTransform rect = tick.rectTransform;
        rect.anchorMin = new Vector2(normalizedFromLeft, 0f);
        rect.anchorMax = new Vector2(normalizedFromLeft, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(3f, 0f);
        rect.anchoredPosition = Vector2.zero;
        tick.raycastTarget = false;
        return tick;
    }

    private static RectTransform CreateRect(Transform parent, string name, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.sizeDelta = size;
        return rect;
    }

    private static Image CreateImage(Transform parent, string name, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Image image = go.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    // --- Данные -------------------------------------------------------------

    private void OnHealthChanged(float current, float max)
    {
        if (canvasRoot != null && !canvasRoot.activeSelf && current < max)
            canvasRoot.SetActive(true);

        ApplyHealth(current, max);
    }

    private void ApplyHealth(float current, float max)
    {
        if (fillImage == null)
            return;

        float fraction = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        fillImage.fillAmount = fraction;

        // Цвет читает фазу: чем ниже HP, тем злее полоса.
        Color color = fraction <= 0.33f ? phase3Color : fraction <= 0.66f ? phase2Color : fillColor;
        fillImage.color = Color.Lerp(Color.black, color, 1f);
    }

    private void OnPhaseChanged(int phase)
    {
        if (phase3Tick != null)
            phase3Tick.color = phase >= 3 ? new Color(1f, 0.9f, 0.3f, 0.9f) : new Color(0f, 0f, 0f, 0.65f);

        if (phase2Tick != null)
            phase2Tick.color = phase >= 2 ? new Color(1f, 0.6f, 0.2f, 0.9f) : new Color(0f, 0f, 0f, 0.65f);
    }

    private void OnBossDied()
    {
        ApplyHealth(0f, 1f);
    }
}
