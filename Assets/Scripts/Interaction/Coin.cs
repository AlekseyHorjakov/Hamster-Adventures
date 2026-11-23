using UnityEngine;

/// <summary>
/// Монета: триггер-подбор, +1 (или больше) к счётчику забега <see cref="RunStats"/>.
/// Визуал (анимация вращения) живёт на дочернем объекте и делается Animation &amp; VFX,
/// логика монеты от него не зависит.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public sealed class Coin : MonoBehaviour
{
    [Tooltip("Сколько монет даёт подбор")]
    [SerializeField, Min(1)] private int value = 1;

    [Tooltip("Необязательный VFX подбора")]
    [SerializeField] private GameObject pickupVfxPrefab;

    [SerializeField] private bool logPickup;

    private bool taken;

    private void Awake()
    {
        Collider2D trigger = GetComponent<Collider2D>();

        if (trigger != null)
            trigger.isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (taken || other == null)
            return;

        if (other.GetComponentInParent<HamsterMovement>() == null)
            return;

        taken = true;
        RunStats.AddCoin(value);

        if (pickupVfxPrefab != null)
            Instantiate(pickupVfxPrefab, transform.position, Quaternion.identity);

        if (logPickup)
            Debug.Log("[coin] +" + value + ", всего " + RunStats.Coins, this);

        Destroy(gameObject);
    }
}
