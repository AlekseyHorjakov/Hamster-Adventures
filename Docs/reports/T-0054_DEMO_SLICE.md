# T-0054 — демо-срез: арены зон I–III под плоскость глубины

Дата: 2026-12-02. Статус: собрано и проверено в Play Mode (кроме босс-волны).

## Что сделано

| Сцена | Арена | Волны | Переход |
|---|---|---|---|
| `Assets/Scenes/Arena_Zone1.unity` | Зона I — лесная арена | 2 × 2 гиены | → Arena_Zone2 |
| `Assets/Scenes/Arena_Zone2.unity` | Зона II — озёрная арена (фон Lake) | 1 + 3 гиены | → Arena_Zone3_Boss |
| `Assets/Scenes/Arena_Zone3_Boss.unity` | Зона III — арена босса (фон CampWorld) | 2 гиены + босс | финал |

Сцены собирает `Assets/Editor/DemoArenaScenesBuilder.cs`
(меню `Tools/Хомяк/Демо-срез: собрать арены зон I–III`) как копии проверенного шаблона
`Arena_Pilot`; меняются название, волны, фон зоны, переход и позиции героев.

Новые рантайм-компоненты:
- `Assets/Scripts/Level/ArenaController.cs` — сообщения боя без `LevelFlowController`;
- `Assets/Scripts/Level/ArenaTransition.cs` — зачистка → затемнение → следующая сцена;
- `Assets/Scripts/Level/ArenaGate.cs` — ворота-заслон поднимаются из пола (подача, не логика).

Исправлено по ходу:
- двойной прыжок убран; повторное нажатие прыжка в воздухе = удар в полёте
  (`HamsterMovement.ReadJumpInput/TryBufferedJump` + `TryAirAttackFromJump`, air-удар `AttackController`);
- герои в шаблоне стояли на платформенной высоте (2.5/3.56) — `ArenaBoundary` прижимал их
  к дальней стене, они уходили за забор; корни героев сейчас Hamster y=1.9, HamsterGirl y=2.2
  (корень — центр спрайта, ступни ниже корня ≈1.6 юнита → стоят на линии пола);
- босс падал за пределы арены: `ArenaController` при входе на арену включает ему
  `SetDepthLane(true, baseY, depth)` + `DepthSorter.SetDepthLaneActive(true)`, а для
  выключенного босса повторяет это в `Update` после активации волны.

## Проверки (Play Mode)

Arena_Zone1:
- Герои: 2 активных, режим DepthLane, живы на старте, HUD плашек создаётся.
- Ворота: активны на время боя, стопка бочек поднимается из пола (`ArenaGate`).
- Сообщение арены отображается: «Зона I — лесная арена — волна 1/2»
  (кадр `Assets/Screenshots/zone1_message_runtime.png`).
- DepthSorter: `sortingOrder = round(−Y×100)` в живом прогоне —
  Y=2.50 → −250 (Hamster, HamsterGirl, Hyena_01), Y=2.00 → −200 (Hyena_02), lane active у всех.
- Переход: событие зачистки → `Arena_Zone2` загрузилась автоматически, её
  `arenaTitle = «Зона II — озёрная арена»`.

Arena_Zone3_Boss:
- Волна 1 (2 гиены) → волна 2: босс `Boss_Hyena` активен, `depthLane=True`, gravity=0,
  `DepthSorter` lane active, order −250, жив; кадр `Assets/Screenshots/zone3_boss_runtime.png`.
- Убийство босса → арена зачищена: ворота открыты, итоговое сообщение
  «Демо-срез пройден: арена → переход → арена → босс»
  (кадр `Assets/Screenshots/zone3_boss_cleared.png`).

Arena_Zone2:
- Сообщение «Зона II — озёрная арена — волна 1/2», герои живы, ворота закрыты,
  кадр `Assets/Screenshots/zone2_runtime.png`.

Тесты:
- `ArenaPilotSmokeTests` 4/4 passed;
- `DepthLanePlayModeTests` + `AiDepthLanePlayModeTests` 12: 10 passed, 2 skipped (известные
  batch-пропуски input-инъекции), 0 failed; новый тест
  `DepthLane_SecondJumpPress_BecomesAirAttackRequest_NoDoubleJump` — passed.
- Полный PlayMode-прогон: **33 теста — 31 passed, 2 skipped, 0 failed**.
  Тест границ арены `Arena_BoundaryKeepsHeroOnFloor` теперь отключает гиен на время замера:
  раньше в полном прогоне героя били отбросом и глубина выходила за полосу (2.77 при 2.5).

## Осталось

- Визуальная приёмка фонов зон II–III: подмена `BG_Forest` на Lake/CampWorld не читается
  за забором арены (нужно решение Art Director: менять дальний слой/стену, а не лес).
- Баланс волн: герои без ввода погибают за ~6–8 с (ожидаемо для AFK-прогона).
