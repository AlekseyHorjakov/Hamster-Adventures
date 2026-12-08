# КОНТЕКСТ ДЛЯ НОВОГО ЧАТА (2026-12-08)

## Проект

- Unity 6000.6.5f1, URP, Input System. Корень: `D:\dev\Hamster-Adventures\Hamster Adventures`.
- **Игра — 2.5D кооперативный beat ’em up** (не платформер): бой на плоскости глубины, секции-арены с волнами и воротами.
- Игровая сцена: `Assets/Scenes/Level01_Demo.unity` — один непрерывный уровень: лагерь → лесная арена → озёрный берег → лагерь у арены → босс, 5–7 минут.
- Билд: `D:\Build\HamsterAdventures_DemoLatest\HamsterAdventures_Demo.exe`; автопрогон `-demoAutoRun` в билде — PASS (exit 0).
- Ветка `studio-v2`, локально впереди `origin/main` на 25 коммитов; push на GitHub — только по явному согласованию.

## Что произошло (переход на 2.5D)

| Когда | Что |
| --- | --- |
| 2026-11-27 | GD объявил смену жанра. Решения GD-016…GD-022: линия глубины (Y = глубина, прыжок — оффсет визуала), новое управление, отдельная сцена арены, ширина арены 22 unit, `depthSpeedScale 0.65`, геймпад. |
| 2026-11-27 | Реализованы `DepthLane` в `HamsterMovement`, ввод `Move` = `2DVector`, `DepthSorter`, боевая линия в `Hitbox` (±0.55), `ArenaBoundary`, режим арены в `CameraFollow`, AI по глубине, волны `EncounterController`, геймпад. |
| 2026-11-27 | Собрана и проверена пилотная арена `Arena_Pilot` (22×2.5, 4 гиены, ворота, волны, чекпоинт); 4 итерации визуала, тесты 35/0/3. |
| 2026-12-02 | Демо-срез: арены зон I–III (`Arena_Zone1..3_Boss`) с переходами; затем единый `Level01_Demo` (5 секций, босс, чекпоинты C0–C3, экран итога). |
| 2026-12-02…03 | Правки по фидбеку: анимация босса без залипания, прыжок босса дугой оффсета, HUD босса, HP 320/240, гиены бьют по очереди, нормализация размера героя по клипам. |
| 2026-12-02 | Аудит: удалены сцены старой 2D-модели (`Level01_Full`, `Level01_VerticalSlice`), дубли `Source/Official`, временные сцены тестов. Проект переведён на `Arena_Pilot` → `Level01_Demo`. Документация 2D-эпохи удалена. |

## Код 2.5D

- `Assets/Scripts/HamsterMovement.cs` — `MovementMode.Platformer/DepthLane`; в DepthLane гравитации нет, прыжок — `VisualOffset` + `Airborne`; повторное нажатие прыжка в воздухе = воздушный удар (двойного прыжка нет).
- `Assets/Scripts/Rendering/DepthSorter.cs` — `sortingOrder = −Y×100`, SortingGroup по персонажу.
- `Assets/Scripts/Combat/Hitbox.cs` — `depthFilterEnabled`, допуск боевой линии; `HyenaAI` выравнивается по глубине перед атакой.
- `Assets/Scripts/Level/ArenaBoundary.cs` — зажим героя по X/глубине, включается только на время боя.
- `Assets/Scripts/Level/EncounterController.cs` — волны, ворота; `Assets/Scripts/Level/ArenaController.cs` — сообщения арены, `ArenaGate` — ворота из пола, `ArenaTransition.cs` — переход между аренами, `LevelSectionCamera.cs` — лок камеры на секцию, `LevelCheckpointController.cs` + `DemoLevelFlow.cs` — чекпоинты и финал.
- Ввод: `Move` = `2DVector`; P1 A/D + W/S, прыжок Space, атака F; P2 H/K + ↑/↓, прыжок Enter, атака L; геймпад Xbox-layout.

## Сцены и сборка

| Сцена | Роль |
| --- | --- |
| `MainMenu` | вход, выбор 1/2 игроков; грузит `Level01_Demo` |
| `Level01_Demo` | основной демо-уровень, в Build Settings |
| `Arena_Pilot` | шаблон арены, нужен PlayMode-тестам |
| `Arena_Zone1..3_Boss` | отдельные арены для проверки переходов |

Сцены собираются билдерами (`Tools → Хомяк → Демо`): `DemoLevelBuilder.cs`, `DemoArenaScenesBuilder.cs`, `ArenaPilotBuilder.cs`. Ручные правки сцены перезаписываются билдером.

PlayMode: полный прогон 33 теста — 32 passed / 1 skipped / 0 failed (последний известный), `ArenaPilotSmokeTests` 4/4. Сборка Windows — `Builds/`, `D:\Build\HamsterAdventures_DemoLatest\`.

## Правила работы

1. Unity закрыт перед batch: сборка, рендер, PlayMode.
2. Перед «исправил» — доказательство: XML тестов, лог, кадр, запись.
3. Сцены — только через билдеры; ручные правки коллайдеров/сцен не заявлять как результат.
4. Документация — в `Docs/`; README описывает игру как 2.5D, 2D-эпоха удалена.
5. Опасные git-операции и push — с согласованием.

## Открытые пункты

- Живое прохождение демо на 5–7 минут и ощущение боя (GD), тюнинг волн/HP.
- Фоны зон II–III за забором арены не читаются — решение Art Director.
- Полная визуальная приёмка арены (AD) и QA-приёмка не заявлены.
- Живой ввод клавиш в batch не подтверждён (2 `Ignore`-теста) — закрывается ручным прогоном билда.
