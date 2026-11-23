using UnityEngine;

/// <summary>
/// Подбираемая награда (жёлудь): восстанавливает долю максимального HP владельцу
/// и, если настроено, заряжает суперудар.
///
/// При полном здоровье жёлудь <b>не тратится</b> (по умолчанию): герой не должен
/// терять дефицитный ресурс из-за того, что подошёл к нему целым. Это решает
/// GAME DIRECTOR-требование «жёлудей мало, каждый должен быть полезен».
/// </summary>
[RequireComponent(typeof(Collider2D))]
public sealed class RewardPickup : MonoBehaviour
{
    [Header("Эффект")]
    [Tooltip("Доля максимального HP, которую восстанавливает подбор")]
    [SerializeField, Range(0f, 1f)] private float healShare = 0.2f;

    [SerializeField] private float superCharge = 30f;

    [Tooltip("Не подбирать при полном HP (ресурс остаётся лежать)")]
    [SerializeField] private bool keepWhenHealthFull = true;

    [Header("Анимация")]
    [SerializeField] private float bobHeight = 0.15f;
    [SerializeField] private float bobSpeed = 2.5f;

    private Vector3 basePosition;
    private float phase;

    private void Awake()
    {
        Collider2D trigger = GetComponent<Collider2D>();
        if (trigger != null)
            trigger.isTrigger = true;

        basePosition = transform.position;
        phase = Random.Range(0f, Mathf.PI * 2f);
    }

    private void Update()
    {
        transform.position = basePosition + Vector3.up * Mathf.Sin(Time.time * bobSpeed + phase) * bobHeight;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other == null)
            return;

        HamsterMovement player = other.GetComponentInParent<HamsterMovement>();
        if (player == null)
            return;

        Health health = player.GetComponent<Health>();

        bool healthFull = health == null || health.Current >= health.Max - 0.01f;

        if (health != null && healShare > 0f && healthFull && keepWhenHealthFull)
        {
            ShowMessage("Здоровье полное — жёлудь остаётся");
            return;
        }

        float healed = 0f;

        if (health != null && healShare > 0f)
            healed = health.Heal(health.Max * healShare);

        if (superCharge > 0f)
        {
            SuperMeter meter = player.GetComponent<SuperMeter>();
            if (meter != null)
                meter.AddCharge(superCharge);
        }

        string message = healed > 0.5f
            ? "Жёлудь: +" + Mathf.RoundToInt(healed) + " HP"
            : "Награда: +" + Mathf.RoundToInt(superCharge) + " к суперудару";

        ShowMessage(message);
        Destroy(gameObject);
    }

    private static void ShowMessage(string message)
    {
        LevelFlowController flow = FindFirstObjectByType<LevelFlowController>();
        if (flow != null)
            flow.ShowMessage(message);
    }
}
