using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Вешает звук UI на все кнопки сцены (наведение и клик) через AudioDirector.
/// Добавляется в сцену MainMenu скриптом Assets/Editor/AudioSetupBuilder.cs.
/// </summary>
public sealed class UiClickHook : MonoBehaviour
{
    [SerializeField] private bool hookHover = true;

    private readonly HashSet<Button> hooked = new HashSet<Button>();

    private void Start()
    {
        HookAll();
    }

    private void HookAll()
    {
        var director = AudioDirector.Instance;
        if (director == null) return;

        foreach (var button in FindObjectsByType<Button>(FindObjectsInactive.Exclude))
        {
            if (button == null || hooked.Contains(button)) continue;
            hooked.Add(button);
            button.onClick.AddListener(director.PlayUiClick);

            if (!hookHover) continue;
            var trigger = button.GetComponent<EventTrigger>();
            if (trigger == null) trigger = button.gameObject.AddComponent<EventTrigger>();
            var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            entry.callback.AddListener(_ => { if (AudioDirector.Instance != null) AudioDirector.Instance.PlayUiHover(); });
            trigger.triggers.Add(entry);
        }
    }
}

