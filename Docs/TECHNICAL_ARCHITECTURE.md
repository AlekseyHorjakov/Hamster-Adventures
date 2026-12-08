# TECHNICAL_ARCHITECTURE — техническая архитектура

**Назначение:** карта сцен, систем, зависимостей и соглашений; чтобы изменения не ломали эталон и проверялись, а не «вроде работает».
**Ведёт:** Tech Lead. **Соавтор:** Gameplay Programmer. **Читают:** все роли. **Обновлено:** 2026-12-08. **Статус:** рабочий; текущая модель — 2.5D `DepthLane`, демо `Level01_Demo`.

## 1. Сцены

| Сцена | Роль | Что можно менять | Статус |
| --- | --- | --- | --- |
| `MainMenu` | вход, выбор 1/2 игроков; грузит `Level01_Demo` | UI, переход | рабочая |
| `Level01_Demo` | основной демо-уровень: 5 секций + босс, чекпоинты C0–C3 | через `DemoLevelBuilder` | рабочая, в Build Settings |
| `Arena_Pilot` | шаблон арены 22×2.5 | через `ArenaPilotBuilder` | рабочая, в Build Settings (нужна тестам) |
| `Arena_Zone1..3_Boss` | арены зон I–III с переходами | через `DemoArenaScenesBuilder` | рабочие |

Сцены платформерной эпохи (`Level01_Full`, `Level01_VerticalSlice`, тестовые) удалены 2026-12-02. Ручные правки сцен перезаписываются билдерами.

## 2. Системы

| Система | Файлы / классы | Ответственность | Зависимости |
| --- | --- | --- | --- |
| Поток уровня | `LevelFlowController`, `RoomDefinition`, `RoomTrigger`, `ZoneEndTrigger` | вход в комнату, `surfaceY`, границы, переходы | камера, чекпоинты |
| Чекпоинты и прогресс | `RoomCheckpoint`, `GameProgress`, `GameSession` | сохранение комнаты, возврат после падения | формат сохранений |
| Камера | `CameraFollow` | следование, `normalSize 10`, `maxSize 15` | границы комнаты |
| Искусство и параллакс | `LevelArtController`, `ParallaxLayer`, `Level01ArtLibrary` | сборка декора, скорости слоёв | `ASSET_CATALOG` |
| Бой | `EncounterController` | волны, закрытие прохода | противники, триггеры |
| Падения | `FallZone`, `FallRespawnZone` | фиксация падения и респавн | чекпоинт |
| Анимация | `SpriteFrameAnimator`, `CharacterMotionVisual` | кадры, визуал движения | листы из каталога |
| Захват и доказательства | `StudioCapture`, `StudioRuntimeCapture` | редакторный и рантайм-кадр | Unity batch, флаг `-diag -shot` |

## 3. Зависимости

- Unity 6000.6.5f1, URP 17.6.0, спрайтовый пайплайн (`2d.animation 16.0.1`, `2d.sprite`, `2d.tilemap.extras 9.0.1`), Input System 1.20.0, Test Framework 1.8.0 (`Packages/manifest.json`).
- Модель глубины — 2.5D: экранный Y — глубина, пол арены — базовая линия, прыжок — оффсет визуала (`MovementMode.DepthLane`, GD-016). `Platformer`-режим остаётся в коде для старых сцен.
- Смена версии Unity или пакета — только с согласованием Game Director; после смены обязателен полный прогон проверок.

## 4. Интерфейсы и соглашения

| Соглашение | Правило |
| --- | --- |
| Комната | одна `RoomDefinition` = один X-диапазон, `surfaceY`, границы камеры |
| Префабы | один префаб = один объект комнаты; правки префаба не ломают эталон |
| Слои | только из `ART_DIRECTION` §3; произвольные sorting order запрещены |
| Коллайдеры | не правятся вручную вне задачи; эталон Зоны I guard-таблицей |
| Код | один класс на файл, имя файла = имя класса, зависимости через ссылки сцены, без «магии» в `Update` |

## 5. Сборка и тесты

- Unity **закрыт** перед batch: сборка и PlayMode иначе считаются невыполненными.
- Сборка: `-buildTarget Win64` в `D:\Build\HamsterAdventures_Level01_Zone1`; доказательство — лог + путь к exe.
- PlayMode: `Tests/PlayMode/ArenaPilotSmokeTests.cs`, `DepthLanePlayModeTests.cs`, `AiDepthLanePlayModeTests.cs` (asmdef `HamsterAdventures.PlayModeTests`); доказательство — XML. Последний полный прогон: 33 теста — 32 passed / 1 skipped / 0 failed.
- Скриншоты: только без `-nographics`; редакторный — StudioCapture, рантайм — StudioRuntimeCapture.

## 6. Ограничения среды (ФАКТ)

- `-nographics` для кадров запрещён: `camera.Render` падает.
- Опасные git-операции и удаление файлов — только с согласованием.
- Звук проверяется программно (AudioSource/AudioMixer/PlayMode) + запись для человека.

## 7. Правило достоверности

- Архитектура описывается по факту кода и сцены (`файл:строка`, GUID/путь), а не по замыслу.
- Неподтверждённая система помечается `ПРЕДЛОЖЕНИЕ` и не считается реализованной.

## 8. Аудит 2026-11-24 (задача T-0015, Tech Lead)

### 8.1 Чем проверено (инструменты и доказательства)

| Что | Инструмент | Результат | Доказательство |
| --- | --- | --- | --- |
| Инвентаризация проекта | `studio_project` | Unity 6000.6.5f1; сцен 11, префабов 28, скриптов 170, спрайтов 1198, аудио 43; MCP не обнаружен | лог инструмента |
| Компиляция | `unity_compile_check` | `compiled`; сборки 2026-11-24T07:15:26Z, свежий `.cs` 07:15:19Z; ошибок в `Editor.log` нет. **Это файловая проверка, не запуск компилятора** | лог инструмента |
| Кадры «до» по всему уровню | `studio_capture_run`, сцена `Assets/Scenes/Level01_Full.unity`, 18 кадров 1600×900, ortho 10, X −20…722 | Получены 18 PNG; статистика сцены: `roots=19`, `SpriteRenderer=576`, `Collider2D=324`, **`ParticleSystem=0`**, **`Canvas=0`** | `C:\Users\Алексей\.dsh\unity-dev-team\captures\editor\2026-11-24T08-18-15-415Z\01_camp_start.png` … `18_finish.png`; `ev-mwufaetz-68z7u6` |
| Разбор кадров | `read_image` (собственный просмотр 10 из 18 кадров: 01–07, 10–13, 16–18) | см. §8.2 | те же PNG |
| Целостность реестра доказательств | `studio_evidence verify` | 44 записи, 2 с расхождением хеша; **файлы на месте** (проверено `Test-Path`/`Get-Item`) — расхождение из-за правки файла после регистрации | `ev-mwucpziq-xa4k32` (`…\assets\asset-catalog.json`, 435 996 b, 11:18:34), `ev-mwueqa2h-ch444n` (`Docs/ASSET_GAPS_ZONES_II_IV.md`, 47 616 b, 11:03:44) |
| Состояние рабочего дерева | `git status` (ветка `studio-v2`) | **15** изменённых `.meta` (ассеты T-0014; уточнено QA: 15, не 16), изменён `Docs/ASSET_CATALOG.md`; не отслеживаются `Assets/UI.meta`, `.unity-dev-team/`, `StudioTestResults/`; последний коммит `e5a3729` (T-0014) | вывод git |

### 8.2 ФАКТ состояния комнат в `Level01_Full` (по кадрам 2026-11-24)

Камеры: 01 X=−20/Y=3; 02 66/2; 03 103/3; 04 140/4; 05 181/4; 06 220/2; 07 256/1; 08 295/3; 09 334/3;
10 371/5; 11 410/9; 12 450/8; 13 488/8; 14 523/8; 15 560/5; 16 595/4; 17 650/2; 18 722/2.

| № | Комната | Что реально видно в кадре | Состояние |
| ---: | --- | --- | --- |
| 01 | Лагерь | 4 палатки, костёр, фонари, столы, сундуки, баннер, деревья, непрерывная земля, персонажи-декор | собрана, эталон |
| 02 | Выход из лагеря | деревья (берёза/клён/ель), указатель, бочка, скамья, кусты, цветы; **фон — плоское тёмно-синее небо**; горизонтальные швы в нижних пластах грунта | собрана, 2 дефекта |
| 03 | Лесная поляна | деревья, пни, камни, цветы, грибы, яма с дном; фон — плоское синее небо; плиты грунта видны | собрана, 2 дефекта |
| 04 | Тренировка | большое дерево, ящики, бочки, баннер-лапа, ель, яма 142–149; швы грунта | собрана, 1–2 дефекта |
| 05 | Старый мост | **гигантская колонна водопада перекрывает кадр**, деревянные мостики «плывут» в воде; ожидался провал с мостом | требует разбора |
| 06 | Берег озера | вода, камни, камыш, кувшинки, монеты, указатель, костёр; земля из крупных прямоугольных плит со швами; вода обрезана прямоугольником | частично собрана |
| 07 | Мелководье | вода, камни-ступени, кувшинки, монеты, камыш; вода — жёсткая полоса с обрезом снизу | частично собрана |
| 08 | Островки | лично не открывал (кадр есть, 900 357 b) | не подтверждено |
| 09 | Переправа | лично не открывал (кадр есть, 960 715 b) | не подтверждено |
| 10 | Водопад | **водопада нет**; острова/камни, панорама деревьев; справа блок земли со швами | не собрана |
| 11 | Вход в лес | полоса земли + одно дерево + кусты; **пустой плоский фон**; швы плит | не собрана |
| 12 | Засада гиен | полоса земли с редкими кустами, швы плит, пустой фон; **гиен нет** | не собрана |
| 13 | Лесная арена | полоса земли, пустой фон; **ограды арены и гиен нет** | не собрана |
| 14 | Стоянка | лично не открывал (кадр есть, 711 201 b) | не подтверждено |
| 15 | Опасная тропа | лично не открывал (кадр есть, 805 557 b) | не подтверждено |
| 16 | Преддверие арены | `ArenaFence`-ворота есть; **в проёмах ворот белая заливка** (нет фона), земля — квадратные плиты со швами | частично собрана |
| 17 | Арена босса | полоса земли, пустое синее небо; **нет ArenaFence, босса, знамён, HP-рамки** | не собрана |
| 18 | Выход | **пустой кадр (одно синее поле)** | не собрана |

Итог по зонам: **Зона I (01–05) собрана и визуально цельная**, но с дефектами фона/швов; **Зона II (06–10)
собрана фрагментами** (декоративная вода и камни стоят, переходов/водопада/фона нет); **Зона III (11–16)
и Зона IV (17–18) — каркас**: земля и отдельные объекты, пустой фон, нет противников, нет арены, нет
финиша. `ParticleSystem=0` и `Canvas=0` означают, что в сцене **не собраны ни VFX, ни UI** (HP босса,
заголовки комнат, экран итогов).

### 8.3 Расхождения с официальным референсом (кратко)

1. Смена панорамы на границах зон 202 / 390 / 610 не реализована: фон остаётся плоским синим.
2. Комната 10 «Водопад» не содержит водопада и вертикального подъёма.
3. Комнаты 12–13 не содержат гиен и ограды арены; комната 17 — босса и знамён; комната 18 — финиша.
4. Земля в зонах II–IV собрана крупными прямоугольными блоками с видимыми швами и разным тоном —
   нарушает `ART_DIRECTION` §4 (непрерывная линия земли, шов не виден).
5. UI (заголовки комнат, HP босса) отсутствует в сцене полностью.

### 8.4 Ограничения аудита (что НЕ проверено)

- Кадры 08, 09, 14, 15 лично не открывал — статус «не подтверждено»; открытие поручено Level Designer
  и QA (обязательный шаг перед приёмкой плана).
- Проходимость, коллайдеры, триггеры комнат, сохранения и камера **не проверялись**: нет PlayMode-прогона
  и нет билда (статус BUILD SUCCESS не подтверждён ни разу за проект).
- Компиляция проверена файлово (`unity_compile_check`), не запуском компилятора.
- Звук не проверялся.

### 8.5 Независимая проверка аудита (QA, T-0019) — итог

QA провёл собственную проверку (`Docs/TEST_RESULTS.md` §7, `ev-mwug2dai-2uxdr3`; свои кадры
`captures/editor/2026-11-24T08-35-39-750Z/qa_01..03`, `ev-mwufwtd0-lfzgep`): **20 пунктов, 18 PASS /
2 частичных FAIL**, 533 пути из документов проверено (1 неверный — BUG-008), кадры аудита подтверждены
попиксельно (кадр 17 — совпадение sha256, кадр 06 — 0 различий >2 уровнеЙ).

Подтверждено независимо: границы уровня 696 ≠ 748 (`Room_17` 610…662, `Room_18` 662…696),
`Z2_Waterfall` (179.67; 11.74), `ParticleSystem=0`/`Canvas=0`/`AudioSource=0`, все гиены `m_IsActive: 0`,
слой `Foreground` отсутствует, белая заливка `ArenaFence.png` 61 019 px (5.22 %), 6 пар
`Boss_P3_Death_*` ≡ `Boss_P3_Hit_7..12`, контрасты WCAG воспроизводятся.

Загадка двух счётчиков решена: 368/139 — объекты в YAML сцены, 576/324 — batch-подсчёт с развёрнутыми
219 `PrefabInstance`. Оба числа верны для своего метода; инвариант `PS=0/Canvas=0` подтверждён обоими.

Найденный дефект проекта, устранённый Tech Lead: **BUG-003** — batch-открытие Unity в 11:18:15
нормализовало импорт 15 `.png.meta` из T-0014 (`alignment: 9→0`, `textureCompression: 0→2`).
Выполнен откат к HEAD (`git checkout --`), проверено: `alignment: 9` у всех 15 файлов, у 11 мелких
декор-файлов `textureCompression: 0` (`Uncompressed`), у 4 (`GroundEdge_GrassStrip_A/B`, `Tree_Birch_02/03`)
`textureCompression: 2` (`CompressedHQ`) — как в библиотеке. Уточнено QA (BUG-017), первая формулировка
«`textureCompression: 0` у всех 15» была неточной.

`git status` по `Assets/Art/**/*.meta` — чист. Правило зафиксировано в `TASK_BOARD` §6 п.2.
Остальные дефекты QA (BUG-004…BUG-015) — документные, закрыты задачами T-0021 / T-0022 / T-0023.
Повторная проверка QA (T-0024, `TEST_RESULTS.md` §8): **12 из 15 дефектов закрыто**, 1 принят с оговоркой,
3 остались S4; два из них касались этого файла (BUG-009 — «16 .meta», BUG-017 — `textureCompression`) и
исправлены Tech Lead 2026-11-24; BUG-016 (цвет `WaterDeep.png` `#0890C4` против `#0C9CCC` в трёх документах)
вынесен в T-0025 для Art Director.


## 9. Поток комнат и босс: правки Gameplay Programmer 2026-11-24 (T-0038)

**LevelFlowController (комната — один источник правды).**
- ФАКТ (трасса `[Flow]` из PlayMode-прогона): раньше комнату писали два независимых механизма —
  правило `leadX = max(x)` каждый кадр и `EnterRoom` из `RoomTrigger.OnTriggerEnter2D` /
  `EncounterController.BeginEncounter`/`NotifyEncounterCleared`. На границе 01/02 коробки триггеров
  (`Room_01_BackTrigger` x=47.7, `Room_02_Trigger` x=48.3) перекрывают границу `WorldMinX=48`,
  поэтому исход кадра решал последний писатель: комната «откатывалась» (BUG-034), а 12 энкаунтеров
  с `activateOnStart=1` дёргали комнату 8 раз за кадр загрузки (комнаты 6→4→13→1→12→2→8→17).
- Публичный API: `bool EnterRoomFromContact(RoomDefinition room, bool showBanner = true)` —
  контактная смена принимается только если ведущий герой реально внутри
  `[WorldMinX, WorldMaxX)` комнаты. Его вызывают `RoomTrigger` и `EncounterController`.
- Новый serialized-параметр `roomSwitchMargin = 0.6` — мёртвая зона у границ комнат
  (`IsDeepInsideRoom`): комната меняется, только когда ведущий герой ушёл внутрь новой комнаты
  на 0.6 юнита. Гасит переключение комнаты/камеры от отброса удара (гиена отбрасывает на ~1.4 юнита).
- `flowDiagnostics = true` — трасса `[Flow]`: смена комнаты, отклонённые контактные смены, снимок
  позиций героев каждые 0.25 с, вход в GameOver, респаун пары. Выключить перед релизной сборкой.

**HyenaBossController (смена состояний аниматора).**
- `PlayState` использует `Animator.CrossFadeInFixedTime(hash, 0.06f, 0)` вместо жёсткого
  `Play(name, 0, 0f)`; повтор того же клипа с `restart: true` по-прежнему стартует с 1-го кадра.

**Проверено PlayMode-прогоном** (XML `StudioTestResults/playmode-2026-11-24T10-49-54-523Z.xml`):
босс `Z4A_Boss` 140 HP → 90 (фаза 2, `Boss_P2_Idle`) → 40 (фаза 3, `Boss_P3_Idle`) → 0 (Dead, `Boss_Death`).

## 10. Смена жанра: 2D-ввод и режим DepthLane (T-0043/T-0044, 2026-11-27)

Основание: GD-016 (линия глубины + прыжок-оффсет), GD-017 (W/S и ↑/↓ — глубина, прыжок Space/Enter,
атака F/L), GD-018. Ссылки: `Docs/GAME_DESIGN_DECISIONS.md` §9, `Docs/reports/GENRE_PIVOT_AUDIT_PLAN.md` §4.

### 10.1 Раскладка ввода (T-0043)

**ФАКТ (изменённые файлы):** `Assets/Input/PlayerControls.inputactions`,
`Assets/Scripts/Input/PlayerInputReader.cs`.

| Карта | X (поперёк) | Y (глубина) | Прыжок | Атака | Interact / Throw / Super |
|---|---|---|---|---|---|
| `Hamster` (P1) | A / D | W / S | Space | F | E / R / Q |
| `HamsterGirl` (P2) | H / K | ↑ / ↓ | Enter | L | O / P / I |

- Действие `Move` в обеих картах — композит **`2DVector`** (`expectedControlType: Vector2`), режим
  композита по умолчанию — `Analog`: части читаются как ±1, диагональ **не нормализуется**, поэтому
  нажатие W не уменьшает скорость по X. Порядок частей: `up`, `down`, `left`, `right`.
- Клавиши P1 и P2 **не пересекаются** — требование кооператива на одной клавиатуре. Поэтому глубина
  разделена: W/S — у P1, ↑/↓ — у P2 (GD-017 перечисляет обе пары, не разводя их по игрокам).
  **Открытый вопрос к GD:** нужна ли ось глубины на стрелках и у P1 (тогда ↑/↓ станут общими для
  двоих — конфликт клавиш).
- `PlayerInputReader`: добавлено `Vector2 Move2D { get; }` и `bool HasDepthAxis { get; }`.
  Прежний публичный API сохранён: `Move` — по-прежнему `float` и равен `Move2D.x`.
  Тип действия определяется **по композиту карты** (`HasVector2Composite`: любая композитная привязка
  с `path == "2DVector"`), а не по `expectedControlType`: со старым asset'ом (1DAxis) читатель
  продолжает работать как раньше и не пишет ошибок чтения.
- Обе карты привязаны к asset'у по GUID в префабах `Assets/Prefabs/Hamster.prefab`,
  `Assets/Prefabs/HamsterGirl.prefab` — правки asset'а не требуют изменения префабов.
- Геймпад **не вводился**: решения GD по нему нет (задача прямо запрещает вводить его самовольно).

### 10.2 Режим движения DepthLane (T-0044)

**ФАКТ (изменённые файлы):** `Assets/Scripts/HamsterMovement.cs`,
`Assets/Scripts/Input/DepthLaneVisualOffset.cs`.

- `public enum MovementMode { Platformer = 0, DepthLane = 1 }`; serialized-поле `movementMode`,
  **по умолчанию `Platformer`** — весь существующий уровень ведёт себя как раньше.
- DepthLane (GD-016): `X` — поперёк экрана, `Y` — глубина. `gravityScale = 0`, опора не считается
  по коллизиям (`isGrounded = !airborne`), глубина ограничена полосой
  `[depthLaneBaseY, depthLaneBaseY + depthLaneDepth]`, `depthLaneDepth = 2.7` (GD-016: 2.5…3.0).
- **Прыжок** не двигает тело: `airborne = true`, `visualVelocity = sqrt(2 · depthJumpGravity · depthJumpHeight)`,
  оффсет интегрируется в `Update` (`depthJumpHeight = 1.6`, `depthJumpGravity = 26`), применяется
  к визуальному узлу. При приземлении `Grounded` восстанавливается, `jumpsRemaining` сбрасывается,
  событие `Landed(impactSpeed)` вызывается с фактической скоростью падения оффсета — звук/пыль/камера
  продолжают работать без правок.
- **Линия глубины при прыжке не меняется** (GD-016): пока `airborne`, ввод глубины игнорируется, а
  `Y`-скорость тела принудительно 0. Двойной прыжок сохраняется (`jumpsRemaining`), jump-cut обрезает
  `visualVelocity`, а не скорость тела.
- `DepthLaneVisualOffset` — отдельный компонент с `[DefaultExecutionOrder(10000)]`, добавляется
  в рантайме из `HamsterMovement.EnsureVisualOffsetApplier()`. Причина: `CharacterMotionVisual`
  в своём `LateUpdate` тоже пишет `visual.localPosition` (наклон/сквош/микро-оффсет); без явного
  порядка результат зависел бы от порядка компонентов и оффсет прыжка «мигал» бы. Компонент пишет
  `localPosition.y = restY + VisualOffset` последним, а его `OnDisable/OnDestroy` возвращает узел.
  Ограничение: в DepthLane теряется микро-оффсет ±0.035 из `CharacterMotionVisual` (наклон и сквош
  сохраняются) — устраняется переходом на `HamsterMovement.VisualOffset` внутри `CharacterMotionVisual`
  в отдельной задаче.
- **Сохранены все публичные члены** `HamsterMovement`: `Body`, `Facing`, `Grounded`, `MoveInput`,
  `ControlLocked`, `IsRising`, `IsFalling`, `HorizontalSpeed`, `VerticalSpeed`, `DebugMoveOverride`,
  `LastInputTime`, `SetRuntimeMovementMultipliers`, `SetPartner`, `DebugJump`, `SetControlLocked`,
  `SetJumpLocked`, `ConsumeAttackPress`, `ConsumeAttackRelease`, `AttackHeld`,
  `SetExternalHorizontalControl`, события `Jumped/Landed/StartedMoving/StoppedMoving/DirectionChanged`.
  `IsRising/IsFalling/VerticalSpeed` в DepthLane сообщают фазу **визуального прыжка** (иначе удар
  «в воздухе» читал бы скорость по глубине как высоту).
- **Новые публичные члены** (для контроллера арены и тестов): `Mode`, `Airborne`, `VisualOffset`,
  `DepthInput`, `DepthPosition`, `DebugDepthOverride`, `SetMovementMode(MovementMode)`,
  `ConfigureDepthLane(float baseY, float depth)`.
- В DepthLane отключены платформенные механизмы: авто-шаг (`TryStepUp`), учёт опоры по коллизиям
  (`CheckGround/RefreshGroundContacts`), вертикальный лимит дистанции до напарника; гашение отброса
  (`knockbackGroundDeceleration`) применяется к обеим осям, анимация ходьбы и `StartedMoving`
  учитывают шаг по глубине.
- **Параметр, не согласованный с GD (ПРЕДЛОЖЕНИЕ):** `depthSpeedScale = 0.65` (глубина ≈ 3.25 ю/с при
  `moveSpeed = 5`) и `depthAcceleration = 40`. GD задал только `D ≈ 2.5…3`, скорость глубины не
  обсуждалась — нужна фиксация в GAME_DESIGN_DECISIONS.
- **Где живёт DepthLaneVisualOffset:** файл размещён в `Assets/Scripts/Input/` из-за write scope T-0044;
  логически относится к движению — перенести в `Assets/Scripts/` следующей задачей.

### 10.3 Проверка (ФАКТ)

Новый файл `Assets/Tests/PlayMode/DepthLanePlayModeTests.cs` (13 тестов в прогоне, из них 5 новых):
`InputAsset_MoveIsTwoAxis_InBothMaps_JumpSpaceEnter_AttackFL`,
`InputReader_ResolvesTwoAxisMove_ToKeyboardControls`,
`Input_HamsterMap_TwoAxes_JumpOnSpace_AttackOnF`,
`Input_HamsterGirlMap_DepthOnArrows_JumpOnEnter_AttackOnL`,
`Platformer_IsDefaultMode_AndStillUsesGravity`,
`DepthLane_DepthMovesByInput_StaysOnArena_NoGravity`,
`DepthLane_JumpIsVisualOffset_Airborne_DepthFrozen_LandingRestoresGrounded`.

- XML `StudioTestResults/playmode-2026-11-27T12-38-32-858Z.xml` — ввод (layout + разрешение контролов),
  2 passed / 0 failed (`ev-mwyywxy5-97bef1`).
- XML `StudioTestResults/playmode-2026-11-27T12-39-02-222Z.xml` — механика DepthLane, 2 passed / 0 failed
  (`ev-mwyyxrr1-ln8a1d`).
- XML `StudioTestResults/playmode-2026-11-27T12-36-35-341Z.xml` — полный прогон: 10 passed / 0 failed /
  3 skipped; платформенная регрессия (`ZoneOne_*`, `Boss_*`) пройдена (`ev-mwyyy24p-a9j6jt`).
- XML `StudioTestResults/playmode-2026-11-27T12-40-34-128Z.xml` — **финальный** полный прогон после всех
  правок: 13 тестов, 10 passed / 0 failed / 3 skipped (2 — живой ввод, 1 — Pike по GD-009).
- **Ограничение среды (ФАКТ):** в headless-batch PlayMode живая инъекция клавиш не доходит до
  `Key`-контролов: `InputSystem.AddDevice<Keyboard>()` создаёт `FastKeyboard`, `QueueStateEvent`
  переводит `anyKey` устройства в нажатое состояние, но значение действия остаётся `(0,0)`.
  Поэтому тесты живого ввода помечаются `Ignore` с фактическими данными (`ProbeLiveInput`), а раскладка
  проверена разбором asset'а и разрешением контролов в запущенном плеере. Поведение «нажал клавишу →
  герой пошёл/прыгнул» требует интерактивного прогона в редакторе или билде (не выполнено).

## 11. Боевая плоскость: сортировка, боевая линия, границы арены (T-0045…T-0047, 2026-11-27)

Основание: GD-016, `Docs/reports/GENRE_PIVOT_AUDIT_PLAN.md` §4 п.3–4. WD-018: `Level01_Full.unity`
и префабы сцен не правятся; в префабы персонажей добавлен только компонент `DepthSorter`.

### 11.1 `DepthSorter` (Assets/Scripts/Rendering/DepthSorter.cs)

Назначение: сортировка персонажа по глубине — дальний рисуется позади, ближний поверх.

- **Формула GD-016:** `sortingOrder = round(−Y × orderScale) + orderOffset`, `orderScale = 100`,
  `orderOffset = 0`. Метод для проверки/переиспользования: `public int OrderFor(float worldY)`.
- **Включение только в DepthLane.** Режим берётся из `HamsterMovement.Mode` на том же объекте;
  у персонажей без `HamsterMovement` (гиена, босс) — через `public void SetDepthLaneActive(bool)`
  (вызывает контроллер арены/волн).
- **`SortingGroup` создаётся в рантайме** при первом входе в DepthLane
  (`gameObject.AddComponent<SortingGroup>()`, слой `Characters`). В Platformer группа **выключена**,
  поэтому прежний статический порядок не меняется: в префабах у рендереров разные `sortingOrder`
  (босс 10, `HulkVisual`/`CarryPose` 1, остальные 0) — постоянная группа переписала бы их все
  на один порядок и сломала эталон Зоны I. Выключенная группа — поведение 1:1 как до задачи.
- Публичный API: `DepthLaneActive`, `AppliedSortingOrder`, `Group`, `SetDepthLaneActive(bool)`,
  `OrderFor(float)`. Serialized: `movement`, `depthLaneActive`, `sortingLayerName`, `orderScale`,
  `orderOffset`.
- **Подключение:** компонент `DepthSorter` добавлен в корни `Hamster.prefab`, `HamsterGirl.prefab`
  (поле `movement` указывает на их `HamsterMovement`), `Hyena.prefab`, `HyenaBoss.prefab`
  (у них `movement = 0`, включение — из контроллера арены). GUID скрипта зафиксирован в
  `DepthSorter.cs.meta`; наличие компонента в префабах проверяет тест
  `Prefabs_OfAllCharacters_HaveDepthSorterComponent`.

### 11.2 Боевая линия (T-0046)

- `HitData.depthTolerance` — новое поле, по умолчанию **0.55** (GD-016). Область: заголовок
  «Боевая линия (DepthLane, GD-016)»; урон, отброс, hit-stop, искры не менялись.
- `Hitbox`: цель пропускается, если `DepthFilterActive && |Δy| > data.depthTolerance`
  (сравниваются корни персонажей — на арене Y корня и есть линия глубины).
  Пропуск стоит **до** `alreadyHit`, поэтому промах не «съедает» попадание на следующем кадре удара.
- `DepthFilterActive` включается: (1) автоматически, если у владельца удара есть `HamsterMovement`
  в `Mode == DepthLane`; (2) вручную — `public void SetDepthFilterEnabled(bool)` для врагов
  (у гиены и босса `HamsterMovement` нет, включает контроллер арены).
- Диагностика/переиспользование: `DepthTolerance`, `IsOnBattleLine(Vector3 attacker, Vector3 target)`.
- В Platformer фильтр всегда выключен — урон прежний (проверено тестом
  `Platformer_Hitbox_DamagesEveryTargetInBox`).

### 11.3 `ArenaBoundary` (Assets/Scripts/Level/ArenaBoundary.cs)

Назначение: прямоугольник пола арены (GD-016) — держит героев на полу и сообщает о входе/уходе
для будущих волн (T-0050).

- Serialized: `minX`, `maxX`, `baseY` (базовая линия), `depth` (2.5…3.0), `edgeMargin = 0.35`,
  `exitMargin = 1.0` (запас, чтобы clamp ловил быстрый бег, а не отпускал героя наружу),
  `clampPlayers`, `configureDepthLaneOnEnter`, `autoTrackPlayers`.
- События: `public event Action<Collider2D> OnArenaEnter`, `public event Action OnArenaClear`
  (арена опустела — сигнал волнам и воротам).
- Публичный API: `MinX/MaxX/BaseY/Depth/MaxY`, `PlayerCount`, `HasPlayers`, `Configure(minX,maxX,baseY,depth)`,
  `RegisterPlayer(HamsterMovement)`, `Contains(Vector2)`, `IsWithinX(float)`, `ClampToFloor(Vector2)`.
- Логика: вход/выход считается **по координатам** (X в полосе), а не по триггеру — телепорт
  чекпоинтом или респаун внутрь арены не оставляет героя вне учёта; сканирование героев раз в 0.5 с.
  При входе герою в DepthLane задаётся полоса глубины арены (`ConfigureDepthLane(baseY, depth)`).
  В Platformer по Y не ограничиваем (Y — высота прыжка), по X — ограничиваем.
- **Сцена арены не правится** (GD-018): компонент нигде в `Level01_Full` не добавлен, его ставит
  Level Designer в `Arena_Pilot` (T-0052); настройка из кода — `Configure`.

### 11.4 Прочее в этой итерации

- `DepthLaneVisualOffset.cs` перенесён `Assets/Scripts/Input/` → `Assets/Scripts/Rendering/`
  (презентационная логика, а не ввод); GUID скрипта новый, ссылок из префабов нет — компонент
  добавляется в рантайме из `HamsterMovement`.
- **Не сделано (вне write scope T-0045):** `CharacterMotionVisual` по-прежнему пишет
  `visual.localPosition` сам и не знает про `HamsterMovement.VisualOffset`; из-за этого в DepthLane
  теряется его микро-оффсет ±0.035 (наклон и сквош работают). Правка файла требует расширения scope.

### 11.5 Проверка (ФАКТ)

Новые файлы тестов: `DepthSorterPlayModeTests` (3), `BattleLinePlayModeTests` (4),
`ArenaBoundaryPlayModeTests` (3).

| Задача | XML | Результат |
|---|---|---|
| T-0045 | `StudioTestResults/playmode-2026-11-27T12-48-26-638Z.xml` | 3 passed / 0 failed |
| T-0046 | `StudioTestResults/playmode-2026-11-27T12-51-08-156Z.xml` | 4 passed / 0 failed |
| T-0047 | `StudioTestResults/playmode-2026-11-27T12-51-33-377Z.xml` | 6 passed / 0 failed |
| полный регресс | `StudioTestResults/playmode-2026-11-27T12-52-19-405Z.xml` | 23 теста: 20 passed / 0 failed / 3 skipped |

Пропущены: два теста живого ввода (ограничение batch-раннера, §10.3) и `Pike` (GD-009).
Платформенная регрессия (`ZoneOne_*`, `Boss_*`, `Platformer_*`) — зелёная.
Дефект, найденный и исправленный по ходу: два теста боевой линии делили одну точку полигона,
активный `Hitbox` предыдущего теста добивал цели следующего (20/30 урона вместо 10) — добавлена
очистка `DestroyRig` в каждом тесте.




## 12. Арена: камера, AI по глубине, волны, геймпад (T-0048…T-0050, T-0055, 2026-11-27)

Основание: GD-016 (глубина), GD-019…GD-022 (§10 решений: арена 22 unit, depthSpeedScale 0.65,
геймпад обязателен). `Level01_Full.unity` не правился (GD-018), баланс не менялся.

### 12.1 Камера арены (T-0048, `Assets/Scripts/CameraFollow.cs`)

- `public void SetArenaFrame(float minX, float maxX, float baseY, float depth)` — включает
  фиксированный кадр; `ClearArenaMode()` возвращает следование за героями.
- Кадр: центр по X = середина пола (не середина героев), `orthographicSize = max(ширина арены
  + боковые запасы по aspect, минимальный размер)`, ограничение `maxSize`. За стеной пустоты нет:
  ширина кадра равна ширине арены + `arenaSidePadding` (0.6). Если герои разошлись — кадр
  расширяется до `maxSize`, чтобы оба остались в кадре.
- Публичный API: `ArenaMode`, `ArenaFrame` (Rect), `ArenaSize`, `SetArenaFrame`, `ClearArenaMode`.
- Platformer не затронут: без `SetArenaFrame` ветка арены не исполняется, границы комнат
  и зум работают как раньше. Тряска вынесена в общий `ApplyShakeAndPosition()`.
- Параметры (serialized): `arenaDepth = 2.7`, `arenaSidePadding = 0.6`, `arenaTopPadding = 3.2`,
  `arenaMinSize = 4.5`, `arenaSmoothTime = 0.25`.

### 12.2 Противники по двум осям (T-0049)

- Новый общий помощник `Assets/Scripts/Combat/DepthLaneNavigator.cs` (static):
  `DefaultTolerance = 0.55`, `IsOnLine(y, targetY, tolerance)`, `AlignDirection(y, targetY, tolerance)`
  (0 — уже на линии), `ClampDepth(y, baseY, depth)`, `IsInsideDepth(...)`.
- `HyenaAI` и `HyenaBossController` получили одинаковый контракт:
  `public void SetDepthLane(bool active, float baseY, float depth)`, `DepthLaneEnabled`,
  `public bool IsOnBattleLine(Transform target)`. Вызывает контроллер арены при старте боя.
- Поведение в DepthLane: гравитация 0, позиция зажата полосой арены, **сначала выравнивание линии
  глубины** (`AlignDirection`), и только когда цель на линии — подход по X и атака; укус/удар
  активирует `Hitbox` с включённым фильтром глубины (`SetDepthFilterEnabled(true)`).
- Обнаружение: в DepthLane `verticalTolerance` не ограничивает выбор цели (полоса глубины целиком
  «свой этаж»), в Platformer — прежняя логика. Проверка «есть ли пол впереди» в DepthLane
  отключена (пол — плоскость без обрывов, Y держит `ArenaBoundary`).
- Скорость по глубине = `chaseSpeed * depthSpeedScale` (0.65, GD-021).

### 12.3 Волны (T-0050, `Assets/Scripts/Level/EncounterController.cs`)

- Новый сериализуемый тип `EncounterWave { GameObject[] enemies; string label; }` (top-level класс
  в том же файле) и поля: `useWaves`, `waves[]`, `waveDelay = 0.8`.
- Логика: `BeginEncounter()` выключает всех, включает волну 0, закрывает ворота; после зачистки
  волны (все `Health` мертвы/выключены) через `waveDelay` включается следующая; ворота
  открываются и `NotifyEncounterCleared` вызывается **только после последней волны**.
- Публичный API: `WaveCount`, `CurrentWave` (0-based), `IsLastWave`, `UsesWaves`, прежние
  `IsCleared`, `BeginEncounter`.
- **Обратная совместимость:** без `useWaves`/`waves` работает прежний список `enemies` как одна
  волна (все 12 энкаунтеров Зоны I не тронуты — сцены не правились).

### 12.4 Геймпад (T-0055, GD-022)

- `Assets/Input/PlayerControls.inputactions`: в обеих картах добавлены привязки группы `Gamepad` —
  `Move`: `<Gamepad>/leftStick` (процессор `StickDeadzone(min=0.15,max=0.95)`) и `<Gamepad>/dpad`;
  `Jump`: `buttonSouth` (A), `Attack`: `buttonWest` (X), `Interact`: `buttonNorth` (Y),
  `Throw`: `buttonEast` (B), `Super`: `rightShoulder` (RB). Клавиатурные привязки сохранены
  и помечены группой `Keyboard`; `Move` по-прежнему 2DVector (X поперёк, Y — глубина).
- `PlayerInputReader`: `public PlayerInputDeviceMode DeviceMode` и
  `public void SetDeviceMode(PlayerInputDeviceMode)` (`Any`/`KeyboardOnly`/`GamepadOnly`).
  При не-`Any` читатель клонирует asset (`Instantiate`) и ставит `bindingMask` по группе
  `Keyboard`/`Gamepad` — общий asset проекта не меняется, прежнее поведение по умолчанию цело.
- Новый `Assets/Scripts/Input/InputDeviceRouter.cs`: `ConfigureCoopWithGamepad(P1, P2)`
  (P1 — клавиатура, P2 — геймпад), `ResetToAny(...)`, `IsKeyboardGamepadSplit(...)`, `HasGamepad`.
  Компонент можно повесить на объект сцены (Arena_Pilot) — ссылки на читателей он найдёт сам
  либо применит раскладку в `Start`, если геймпад подключён.
- **Ограничение:** авто-раскладка по умолчанию выключена (`autoAssignOnStart = false`, а компонента
  нет в префабах): в текущем коопе на одной клавиатуре P2 управляется с клавиатуры, и менять это
  молча нельзя. Включение — решение сцены арены/`GameSession` (T-0052), вне write scope этого прохода.

### 12.5 Проверка (ФАКТ)

| Задача | XML | Результат |
|---|---|---|
| T-0048 | `StudioTestResults/playmode-2026-11-27T13-02-10-459Z.xml` | 2 passed / 0 failed |
| T-0048 регресс | `playmode-2026-11-27T13-02-40-034Z.xml` | 25 тестов: 22 passed / 0 failed / 3 skipped |
| T-0049 | `playmode-2026-11-27T13-06-22-225Z.xml` | 4 passed / 0 failed |
| T-0049 регресс | `playmode-2026-11-27T13-07-01-666Z.xml` | 29 тестов: 26 passed / 0 failed / 3 skipped |
| T-0050 | `playmode-2026-11-27T13-10-22-130Z.xml` | 2 passed / 0 failed |
| T-0050 регресс | `playmode-2026-11-27T13-10-56-215Z.xml` | 31 тест: 28 passed / 0 failed / 3 skipped |
| T-0055 | `playmode-2026-11-27T13-14-01-265Z.xml` | 3 passed / 0 failed |
| T-0055 финальный регресс | `playmode-2026-11-27T13-14-39-238Z.xml` | 34 теста: 31 passed / 0 failed / 3 skipped |

Пропуски неизменны: два теста живого ввода (ограничение batch-раннера, §10.3) и `Pike` (GD-009).
Что **не** покрыто: реальное нажатие стика/кнопок геймпада и кадры арены — нужен интерактивный
прогон и сцена `Arena_Pilot` (T-0052); поведение босса проверено через общий помощник и контракт API,
его собственный проход по глубине в живом бою не снимался.

Дефекты, найденные и исправленные по ходу: (1) в DepthLane гиена не начинала подход по X —
проверка «есть ли пол впереди» ложна на плоскости арены, теперь она отключена в этом режиме;
(2) тест волн вызывал `BeginEncounter` до `Start` компонента, и `Start` закрывал ворота после боя —
тест синхронизирован с реальным порядком кадров; (3) в тесте геймпада клавиатурные контролы
не разрешались без устройства — добавлена виртуальная клавиатура (как в T-0043).

## 13. Демо-уровень 2.5D: `Level01_Demo` (T-0054…T-0056, 2026-12-02…03)

Демо-срез собран как один непрерывный уровень в сцене `Assets/Scenes/Level01_Demo.unity`
(билдер `Assets/Editor/DemoLevelBuilder.cs`, меню `Tools/Хомяк/Демо: собрать Level01_Demo`).

| Секция | Бой | Чекпоинт |
| --- | --- | --- |
| S0 лагерь | нет, знакомство с управлением | C0 |
| S1 лесная арена | волна 1: 3 гиены; волна 2: 2 гиены + элита | C1 |
| S2 озёрный берег | 2 прыжка-щуки + 3 гиены | C2 |
| S3 лагерь у арены | 4 гиены (2 спереди, 2 сзади) | C3 |
| S4 арена босса | 2 гиены → босс (3 фазы, HUD) | — |
| F экран итога | `DemoLevelFlow`: R — заново, Esc — в меню | — |

- Бой: вход в секцию фиксирует камеру (`LevelSectionCamera` → `CameraFollow.SetArenaFrame`),
  ворота `ArenaGate` поднимаются из пола, `EncounterController` ведёт волны; после зачистки
  проход открывается. Сообщения секции/волны — `ArenaController` (OnGUI).
- Границы: `ArenaBoundary` зажимает героя только на время боя (`SetPlayerClamping`), иначе
  стыки секций блокировали проход.
- Смерть: `LevelCheckpointController` — затемнение, перезагрузка сцены, герои на последнем
  чекпоинте; текущая секция сбрасывается, пройденные остаются.
- Босс: `HyenaBossController` в `DepthLane` (гравитации нет, прыжок — дуга оффсета визуала),
  HP 320 в коопе / 240 в соло, HUD после первого урона, маркер падения на полу.
- Соло: из волны минус один враг (минимум 1), HP босса −25 %; кооп — revive.
- Сборка: `D:\Build\HamsterAdventures_DemoLatest\HamsterAdventures_Demo.exe` (885 МБ);
  автотест в билде `-demoAutoRun` (`Assets/StudioTools/Runtime/DemoAutoRun.cs`) — PASS.
- Отдельные арены `Arena_Zone1..3_Boss` (`DemoArenaScenesBuilder.cs`) проверяют переходы
  между сценами; переход — `ArenaTransition` (зачистка → затемнение → следующая сцена).

Открыто: живой тайминг 5–7 минут, фоны зон II–III за забором арены (решение AD),
тюнинг волн/HP, QA-приёмка. Детали — `Docs/reports/T-0056_LEVEL1_DEMO_DESIGN.md`.
