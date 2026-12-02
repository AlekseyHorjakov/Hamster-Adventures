using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Границы пола арены по модели GD-016: прямоугольник боевой плоскости
/// (X поперёк экрана, Y — глубина от базовой линии пола).
///
/// Что делает:
/// - держит героев внутри пола: clamp по X и (в режиме DepthLane) по глубине;
/// - при входе героя в зону переводит его полосу глубины в размеры арены
///   (<see cref="HamsterMovement.ConfigureDepthLane"/>);
/// - сообщает события <see cref="OnArenaEnter"/> / <see cref="OnArenaClear"/> —
///   их будет использовать контроллер волн (T-0050) и ворота.
///
/// Проверка «внутри» идёт по координатам, а не по триггеру: телепорт чекпоинтом
/// или респаун внутрь арены не должны оставлять героя вне учёта. Коллайдер не нужен,
/// поэтому сцена арены (T-0052) собирается без правок существующих сцен (GD-018).
/// </summary>
public sealed class ArenaBoundary : MonoBehaviour
{
    [Header("Пол арены (GD-016)")]
    [Tooltip("Левый край пола арены по X")]
    [SerializeField] private float minX = -10f;

    [Tooltip("Правый край пола арены по X")]
    [SerializeField] private float maxX = 10f;

    [Tooltip("Базовая линия пола — дальний край плоскости (Y)")]
    [SerializeField] private float baseY;

    [Tooltip("Глубина полосы в юнитах. GD-016: 2.5…3.0")]
    [SerializeField] private float depth = 2.7f;

    [Tooltip("Отступ от краёв по X, чтобы герой не вылезал за коллайдеры пола")]
    [SerializeField] private float edgeMargin = 0.35f;

    [Tooltip("Сколько юнитов можно перескочить за край за один шаг физики, прежде чем " +
             "считаться ушедшим с арены (нужно, чтобы clamp ловил быстрый бег)")]
    [SerializeField] private float exitMargin = 1f;

    [Header("Поведение")]
    [Tooltip("Держать героев внутри пола")]
    [SerializeField] private bool clampPlayers = true;

    [Tooltip("При входе на арену задавать герою полосу глубины этих размеров")]
    [SerializeField] private bool configureDepthLaneOnEnter = true;

    [Tooltip("Автоматически находить героев в сцене (иначе — только через RegisterPlayer)")]
    [SerializeField] private bool autoTrackPlayers = true;

    /// <summary>Герой вошёл в зону арены. Параметр — его коллайдер.</summary>
    public event Action<Collider2D> OnArenaEnter;

    /// <summary>Последний герой покинул арену: арена пуста (сигнал для волн и ворот).</summary>
    public event Action OnArenaClear;

    private readonly List<HamsterMovement> tracked = new List<HamsterMovement>();
    private readonly List<HamsterMovement> scanBuffer = new List<HamsterMovement>();
    private float nextScanTime;

    public float MinX => minX;
    public float MaxX => maxX;
    public float BaseY => baseY;
    public float Depth => depth;
    public float MaxY => baseY + depth;

    /// <summary>Сколько героев сейчас внутри арены.</summary>
    public int PlayerCount => tracked.Count;

    /// <summary>На арене есть хотя бы один герой.</summary>
    public bool HasPlayers => tracked.Count > 0;

    /// <summary>
    /// Настройка прямоугольника пола из кода (контроллер арены, тесты).
    /// Тесты используют её, чтобы не редактировать сцены.
    /// </summary>
    public void Configure(float left, float right, float floorBaseY, float floorDepth)
    {
        minX = left;
        maxX = Mathf.Max(left + 0.1f, right);
        baseY = floorBaseY;
        depth = Mathf.Max(0.1f, floorDepth);
    }

    /// <summary>Ручная регистрация героя (когда autoTrackPlayers выключен).</summary>
    public void RegisterPlayer(HamsterMovement movement)
    {
        if (movement == null || tracked.Contains(movement))
            return;

        tracked.Add(movement);
        ApplyDepthLane(movement);
        OnArenaEnter?.Invoke(movement.GetComponent<Collider2D>());
    }

    /// <summary>Точка внутри прямоугольника пола.</summary>
    public bool Contains(Vector2 position)
    {
        return position.x >= minX && position.x <= maxX &&
               position.y >= baseY && position.y <= MaxY;
    }

    /// <summary>Точка внутри полосы по X (без учёта глубины).</summary>
    public bool IsWithinX(float x)
    {
        return x >= minX && x <= maxX;
    }

    /// <summary>Точка не вышла за пределы арены с запасом <see cref="exitMargin"/>.</summary>
    private bool IsInsideOrNear(float x)
    {
        return x >= minX - exitMargin && x <= maxX + exitMargin;
    }

    /// <summary>Ближайшая допустимая точка пола: clamp по X и по глубине.</summary>
    public Vector2 ClampToFloor(Vector2 position)
    {
        float left = minX + edgeMargin;
        float right = maxX - edgeMargin;
        if (right < left)
        {
            left = minX;
            right = maxX;
        }

        return new Vector2(
            Mathf.Clamp(position.x, left, right),
            Mathf.Clamp(position.y, baseY, MaxY)
        );
    }

    private void Start()
    {
        ScanPlayers();
    }

    private void Update()
    {
        if (!autoTrackPlayers)
            return;

        if (Time.time < nextScanTime)
            return;

        nextScanTime = Time.time + 0.5f;
        ScanPlayers();
    }

    /// <summary>
    /// Собирает активных героев сцены в буфер: вход/выход с арены считается
    /// по координатам в <see cref="RefreshTrackedByPosition"/>.
    /// </summary>
    private void ScanPlayers()
    {
        scanBuffer.Clear();
        HamsterMovement[] heroes = FindObjectsByType<HamsterMovement>(FindObjectsInactive.Exclude);

        for (int i = 0; i < heroes.Length; i++)
        {
            if (heroes[i] != null)
                scanBuffer.Add(heroes[i]);
        }

        for (int i = tracked.Count - 1; i >= 0; i--)
        {
            if (tracked[i] == null || !scanBuffer.Contains(tracked[i]))
                tracked.RemoveAt(i);
        }
    }

    private void FixedUpdate()
    {
        if (autoTrackPlayers)
            RefreshTrackedByPosition();

        if (!clampPlayers)
            return;

        for (int i = 0; i < tracked.Count; i++)
            ClampPlayer(tracked[i]);
    }

    /// <summary>
    /// Определяет, кто внутри арены, по X: вход/выход не зависят от триггеров
    /// и от того, в каком режиме герой пришёл.
    /// </summary>
    private void RefreshTrackedByPosition()
    {
        // Вход: любой герой из буфера сканирования, чей X попал в полосу.
        for (int i = 0; i < scanBuffer.Count; i++)
        {
            HamsterMovement hero = scanBuffer[i];
            if (hero == null || tracked.Contains(hero) || !IsWithinX(hero.transform.position.x))
                continue;

            tracked.Add(hero);
            ApplyDepthLane(hero);
            OnArenaEnter?.Invoke(hero.GetComponent<Collider2D>());
        }

        // Выход: герой ушёл за пределы полосы по X.
        bool clearedNow = false;
        for (int i = tracked.Count - 1; i >= 0; i--)
        {
            HamsterMovement hero = tracked[i];
            if (hero == null)
            {
                tracked.RemoveAt(i);
                clearedNow = true;
                continue;
            }

            if (!IsInsideOrNear(hero.transform.position.x))
            {
                tracked.RemoveAt(i);
                clearedNow = true;
            }
        }

        if (clearedNow && tracked.Count == 0)
            OnArenaClear?.Invoke();
    }

    private void ApplyDepthLane(HamsterMovement hero)
    {
        if (!configureDepthLaneOnEnter || hero == null)
            return;

        if (hero.Mode == MovementMode.DepthLane)
            hero.ConfigureDepthLane(baseY, depth);
    }

    private void ClampPlayer(HamsterMovement hero)
    {
        Rigidbody2D body = hero != null ? hero.Body : null;
        if (body == null)
            return;

        Vector2 position = body.position;
        Vector2 clamped = ClampToFloor(position);

        // В Platformer Y — высота прыжка, а не глубина: по Y не ограничиваем,
        // иначе платформенные прыжки на арене станут невозможны.
        if (hero.Mode != MovementMode.DepthLane)
            clamped.y = position.y;

        if ((clamped - position).sqrMagnitude < 0.000001f)
            return;

        body.position = clamped;

        Vector2 velocity = body.linearVelocity;
        if (!Mathf.Approximately(clamped.x, position.x))
            velocity.x = 0f;
        if (!Mathf.Approximately(clamped.y, position.y) && hero.Mode == MovementMode.DepthLane)
            velocity.y = 0f;

        body.linearVelocity = velocity;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.2f, 0.9f, 0.6f, 0.35f);
        Vector3 center = new Vector3((minX + maxX) * 0.5f, (baseY + MaxY) * 0.5f, 0f);
        Gizmos.DrawCube(center, new Vector3(maxX - minX, depth, 0.1f));

        Gizmos.color = new Color(0.2f, 0.9f, 0.6f, 1f);
        Gizmos.DrawWireCube(center, new Vector3(maxX - minX, depth, 0.1f));
    }
}
