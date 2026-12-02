using UnityEngine;

/// <summary>
/// Применяет вертикальный оффсет визуального узла в режиме <see cref="MovementMode.DepthLane"/>
/// (GD-016: прыжок = оффсет визуала, линия глубины не меняется).
///
/// Зачем отдельный компонент, а не LateUpdate в HamsterMovement:
/// <c>CharacterMotionVisual</c> в своём LateUpdate тоже переписывает localPosition визуала
/// (наклон корпуса и микро-оффсет в воздухе). Если бы оба писали в одном порядке по умолчанию,
/// итог зависел бы от порядка компонентов на объекте и оффсет прыжка «мигал» бы.
/// Порядок выполнения 10000 гарантирует, что оффсет применяется последним.
///
/// Файл перенесён из Assets/Scripts/Input/ в Assets/Scripts/Rendering/ в T-0045:
/// это презентационная логика (оффсет визуального узла), а не ввод.
/// </summary>
[DefaultExecutionOrder(10000)]
[DisallowMultipleComponent]
public sealed class DepthLaneVisualOffset : MonoBehaviour
{
    private HamsterMovement owner;
    private Transform visualNode;
    private float restLocalY;
    private float appliedOffset;

    /// <summary>Привязка к герою и его визуальному узлу. Повторный вызов с тем же узлом безопасен.</summary>
    public void Bind(HamsterMovement movement, Transform node)
    {
        if (node != visualNode)
            Restore();

        owner = movement;
        visualNode = node;

        if (node == null)
            return;

        // Отсчётная точка — положение визуала без оффсета: на момент привязки
        // его задаёт префаб/анимация, а оффсет ещё равен нулю.
        restLocalY = node.localPosition.y - appliedOffset;
        appliedOffset = 0f;
    }

    private void LateUpdate()
    {
        if (visualNode == null)
            return;

        if (owner == null || owner.Mode != MovementMode.DepthLane)
        {
            if (!Mathf.Approximately(appliedOffset, 0f))
                Restore();

            return;
        }

        float offset = owner.VisualOffset;
        Vector3 position = visualNode.localPosition;
        position.y = restLocalY + offset;
        visualNode.localPosition = position;
        appliedOffset = offset;
    }

    private void OnDisable()
    {
        Restore();
    }

    private void OnDestroy()
    {
        Restore();
    }

    private void Restore()
    {
        if (visualNode == null)
            return;

        Vector3 position = visualNode.localPosition;
        position.y = restLocalY;
        visualNode.localPosition = position;
        appliedOffset = 0f;
    }
}
