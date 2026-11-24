# LEVEL_SPECIFICATIONS — спецификация уровня

**Назначение:** геометрия и правила сборки уровня: схема, координаты, маршрут, появление, камера, ассеты по зонам и статус приёмки.
**Ведёт:** Level Designer. **Визуал утверждает:** Art Director. **Приёмка:** Tech Lead. **Обновлено:** 2026-11-24. **Статус:** шаблон v2.
## 1. Схема уровня (Зона I, комнаты 01–05)

```text
[01 Лагерь -52..48] → [02 Выход 48..84] → [03 Поляна 84..122] → [04 Тренировка 121.6..160] → [05 Мост 160..202]
       яма 102..108 (дно -1.58)            яма 142..149 (дно 0.27)         под мостом земли нет: падение = чекпоинт
```

## 2. Координаты поверхностей и чекпоинты (ФАКТ, `LEVEL_1_ZONE1_REFERENCE.md`)

| Объект | top (Y) | X от…до | Тип | Примечание |
| --- | --- | --- | --- | --- |
| CampGround | 0 | −52…48 | земля | старт, обучение |
| GladeGround_B | 1.5 | 108…122 | земля | уступ поляны |
| BridgeSection_02 | 2.6 | 176…180 | one-way платформа | секция моста |

- Верх спрайта земли = `groundTop + 1.25`; герой и декор стоят на `groundTop`, не выше и не ниже.

| Индекс | Комната | Название | Когда сохраняется | Статус |
| --- | --- | --- | --- | --- |
| 0 | 01 | Лагерь | старт новой игры | ФАКТ (`LEVEL_1_MAP.md` §6) |
| 1 | 06 | Берег озера | вход в зону II | план |
| 2 | 11 | Вход в лес | вход в зону III | план |

Маршрут линейный, секретов и обходных путей нет; бой может закрывать проход до победы (`LEVEL_1_MAP.md` §1).

## 3. Появление, камера, ассеты по зонам

| Параметр / объект | Значение | Источник / слой |
| --- | --- | --- |
| Герой на старте | ПРОБЕЛ (заполнить по сцене) | новая игра |
| Возврат после падения | последний `RoomCheckpoint` | `FallRespawnZone` |
| normalSize / maxSize | 10 / 15 | `CameraFollow` |
| минимальная высота камеры | `surfaceY + 2` при входе в комнату | `LevelFlowController` |
| 01–02 Лагерь | `CampWorld.png`, `Camp.png`, `CampProps_Set_02`, `CampTent/Lantern/Table` | Background, Props |
| 03 Поляна | `Forest.png`, `Trees_Set_02`, `MossyCliffs_Set` | Far, Mid, Props |
| 04 Тренировка | `Platform.png`, `GroundEdge_Cliff*`, манекены, `Hyena.prefab` | Ground, Characters |

Камера не уезжает под землю при падении в яму; правила одинаковы для соло и кооператива.

## 4. Визуальные критерии

- [ ] Земля непрерывна, шва не видно; яма оформлена дном и стенками.
- [ ] Декор стоит на земле по рейкасту; над ямой и обрывом кустов нет.
- [ ] Foreground опущен и не перекрывает игровую зону; герой читается на любом фоне.

## 5. Статус приёмки

| Проверка | Инструмент | Статус | Доказательство |
| --- | --- | --- | --- |
| Эталон Зоны I | `Tools/Hamster/Проверить эталон Зоны I` | NOT RUN | PASS-лог |
| PlayMode | `studio_playmode_test` | NOT RUN | XML |
| Кадр из запущенной игры | StudioRuntimeCapture | NOT RUN | PNG |

## 6. Правило достоверности
- **ФАКТ** — подтверждено ссылкой `файл:строка` или PASS-логом эталона; **ПРЕДПОЛОЖЕНИЕ** — только с пометкой и до утверждения не строится.
- Координаты берутся из эталона и сцены, а не из памяти; расхождение = дефект; изменение коллайдеров без Game Director запрещено.


## Визуальная спецификация: Level01_Camp_ReferenceTest

# Визуальная спецификация: Level01_Camp_ReferenceTest

**Статус: временный референс.** Источник — кадр принятой Зоны I `audit/captures/level01/01_camp_start.png` (1600×900). Заменить эталон, когда Game Director пришлёт официальное изображение; структура спецификации сохраняется.
Камера-эталон: orthographic size 15 → 1 unit = 30 px, ширина кадра 53.3 unit. Sorting Layers проекта (ФАКТ): Default → Background → Far → Mid → Ground → Characters → Props → FX → UI.

## 1. Слои и сортировка
| Слой | Sorting Layer / order | Что на слое | Parallax |
|---|---|---|---|
| Небо | Background / −100 | `Assets/Resources/Level01/Sky.png` (без альфы, на весь экран) | 0.00–0.05 |
| Дальний фон | Background / −90, −80 | `Assets/Resources/Level01/Mountains.png`, `Assets/Resources/Level01/Forest.png` | 0.10 / 0.20 |
| Дальний лес | Far / −70…−50 | `ForestTree_Large.png`, `ForestTree_Mossy.png`, `Trees_Set_02.png` (затемнение 20–35%) | 0.30 |
| Средний план | Mid / 0…2 | `Tree_Birch.png`, `Tree_FloweringGreen.png`, `Tree_Oak.png`, `ForestBush_Fixed.png`, `Prop_Fern.png`, `Prop_Grass.png` | 0.50 |
| Земля | Ground / 0, −5, −10 | `Ground_Tile.png`, `Ground_Cap_Left/Right.png`, `Prop_Rock.png`, `SteppingStone_01..08.png`, `Ground_Soil_Tile.png`, `Soil_Strata.png`, `GroundFill_Tile.png` | 1.00 |
| Персонажи | Characters / 0 | игрок, Hamster Girl | 1.00 |
| Лагерь | Props / 0…5 | `CampTent_Green/Beige/Blue/Red.png`, `CampLantern_Classic/Cage/Glow/Red.png`, `Campfire_*`, `CampTable_*`, `CampChest_Wood/Red.png`, `Prop_Sign.png`, `CampBench.png`, `CampLogBench.png`, `CampStoneBench.png`, `CampBackpack_*`, `CampCrate.png`, `CampBarrel_Prop.png` | 1.00 |
| Эффекты | FX / 10–11 | свечение фонарей (тёплое `#F0C080`), пламя костра `Campfire_Flame_01..06.png` | 1.00 |
| Передний план | Props / 20+ (слоя Foreground нет) | `Assets/Resources/Level01/Foreground.png`, только края кадра | 1.10–1.20 |

## 2. Позиции (нормировано к ширине кадра, при камере ortho 15)
- Линия поверхности: y ≈ 535 px (верх травы), сплошная зелень y 544–559, бахрома до y 594.
- Персонаж: x 175–330 px (0.11–0.21), высота ≈140 px (≈4.7 unit), ноги на y ≈ 530.
- Палатки: x 0–120, 110–300, 640–790, 780–880 (4 шт.).
- Берёза: x 480–620, масштаб до ≈480 px высоты. Цветущий дуб: x 1040–1460, крона ≈420 px.
- Фонари: на шестах палаток, 3 шт., y ≈ 380–420. Костёр x 420–480. Столы x 480–570. Сундуки x 900–970. Указатель x 1000–1065. Лавка x 1420–1545.
- Почва: y 594–900 (34% кадра), тайлинг по X.

## 3. Палитра (замерено по пикселям эталона)
Небо #6F98BA (0.11% кадра) · дальний лес #004040 / #005050 / #106060 / #207050 / #208060 · кроны #509020 / #70B020 / #80A000 / #90B000 / #A0C000 · трава #A0C000 → #80A000 · почва #C05010 (свет) / #B04010 / #A04010 / #903000 / #803000 / #702000 (тень) · древесина #804010 / #503010 · кора берёзы #E0F0E0 · свет фонарей #F0C080 / #F0D090. Камни — холодный серый, заметно холоднее почвы.

## 4. Плотность (числом на кадр 53.3 unit)
4 палатки (≥3 варианта) · 3 фонаря · 1 костёр · 2 стола · 2 сундука · 6–10 групп кустарника (≥3 типа) · 3–6 камней на поверхности · 8–14 камней в почве (≥3 варианта) · 5–9 силуэтов дальнего леса · 2 доминантных дерева среднего плана. Центр кадра (вокруг игрока, ±4 unit) — свободен от крупного декора.

## 5. Правила разнообразия
Чередовать варианты палаток/фонарей/камней — запрещены ряды одинаковых спрайтов. Один тайл земли на весь уровень = дефект: чередовать `Ground_Tile` с `GroundFill_Tile`, стыки `Soil_Strata` перекрывать кустами и камнями. Деревья среднего плана — по 1–2 на 20 unit, без повторов масштаба подряд. Передний план ≤15% площади кадра.

## 6. Свет и читаемость
Дневное рассеянное освещение; фон темнее игрового плана (насыщенность фона ниже). Тёплый локальный свет фонарей и костра — главный акцент, но не перекрывает лицо персонажа. Силуэт игрока читается на любом фоне: локальный контраст ≥3:1 по яркости. ПРЕДПОЛОЖЕНИЕ: halo на землю от фонарей в эталоне отсутствует (VFX не включён в кадр).

## 7. Критерии приёмки (проверяемые по скриншоту)
1. Трава непрерывна, верх на уровне ног персонажа (y 535 ± 8 px при 900 px).
2. ≥4 палаток, ≥3 варианта, ни одна не перекрывает персонажа.
3. ≥2 фонаря со свечением, лицо персонажа не перекрыто.
4. Берёза и дуб присутствуют, центры разнесены ≥30% ширины кадра.
5. 6–10 групп растительности, ≥3 типа; нет рядов копий.
6. Камни: ≥3 варианта, 3–6 сверху + 8–14 в почве.
7. Нет видимых горизонтальных швов почвы (эталонные артефакты y 610/655/785/875 не воспроизводятся).
8. Контраст силуэта игрока к фону ≥3:1.
9. Передний план ≤15% кадра, не закрывает персонажа и опасности.
10. Фон не конкурирует с игровым слоем по насыщенности.

## 8. Известные пробелы библиотеки (запрос 2D Artist)
Нет отдельного бесшовного стрипа травяной кромки (бахрома запечена в `Ground_Tile`/`Ground_SingleLayer`); нет вариантов `Tree_Birch` (только один); категории `Plants`/`Decorations` пусты — мелкая россыпь отсутствует; нет halo-спрайта для света фонаря; слоя `Foreground` в Sorting Layers нет — передний план живёт на `Props` order 20+.




## Визуальная спецификация: Level01_Lesnoe_Ozero

# Визуальная спецификация уровня Level01 «Лесное озеро»

**Источник требований:** официальный референс Game Director
`Docs/Reference/Level01_Lesnoe_Ozero_Infographic.png` (2172×724, инфографика уровня).
**Разбор:** `Docs/REFERENCE_ANALYSIS.md`, раздел «Официальный референс Game Director: инфографика „Лесное озеро"».
**Статус документа:** черновик, подготовлен Art Director для утверждения через `studio_visual_spec`
(create → approve выполняет Tech Lead: роль-гейты артикула не поднимаются после перезапуска Harness).

## 1. Паспорт уровня

| Параметр | Значение |
| --- | --- |
| Тип | Линейный 2D-платформер, URP 2D |
| Зон | 4 |
| Комнат | 18 |
| Длина | 748.0 Unity Units, X = −52.0 … 748.0 |
| Камера | 16:9, Orthographic Size 10 (normal) … 15 (max) |
| Прыжок | двойной |
| Возврат при падении | к последнему чекпоинту |
| Реализовано | Зона I (комнаты 01–05) — эталон внешнего вида |

Зоны и комнаты:

| Зона | Комнаты | X | Тональный ключ |
| --- | --- | ---: | --- |
| I — Лагерь и лес | 01–05 | −52 … 202 | тёплый зелёный лагерь |
| II — Озеро | 06–10 | 202 … 390 | самый светлый участок: бирюза и голубое небо |
| III — Густой лес | 11–16 | 390 … 610 | тёмный плотный лес, приглушённый свет |
| IV — Финал | 17–18 | 610 … 748 | бордо, красные знамёна, арена босса |

Комнаты: 01 Лагерь · 02 Выход из лагеря · 03 Лесная поляна · 04 Тренировка (сцена) · 05 Старый мост ·
06 Берег озера · 07 Мелководье · 08 Островки · 09 Переправа · 10 Водопад · 11 Вход в лес ·
12 Засада гиен · 13 Лесная арена · 14 Стоянка · 15 Опасная тропа · 16 Преддверие арены ·
17 Арена босса · 18 Выход.

## 2. Слои и сортировка (по ART_DIRECTION §3, ФАКТ эталона Зоны I)

| Слой | Sorting order | Что входит | Parallax |
| --- | ---: | --- | --- |
| Background | −100 | `Assets/Resources/Level01/Sky.png`, `Mountains.png`, смена панорамы по зонам: `CampWorld.png` → `Lake.png` → `Forest.png` → `ArenaFence.png` | 0.00–0.05 |
| Far | −30 | `Assets/Art/Level01/ModularSlices/ForestTree_Large.png`, `ForestTree_Mossy.png`, `Assets/Art/Level01/ModularSources/Props/Trees_Set_02.png` | 0.20–0.30 |
| Mid | −20 … −3 | 12 видов `Tree_*`, `ForestBush_Fixed.png`, декор, декоративная вода `Water_Patch_A..D.png` | 0.50 |
| Ground | 8 … 14 | `Platform_Long_A/B.png`, `Platform_End_A..D.png`, `GroundEdge_SlopeA/B.png`, `Slope_Up/Down.png`, `Cliff_Chunk_A/B/C.png`, `SteppingStone_01..08.png`, `PitFloor.png` | 1.00 |
| Characters | — | герой, Hamster Girl, `Assets/Art/Enemies/Hyena/*`, `HyenaBoss/*` | 1.00 |
| Props | 100 | `CampTent_*`, `Bridge_Section_01..03.png`, `Checkpoint_Campfire_Lit.png`, `Coins/Coin_01..08.png`, `Barrel_*`, `Crate_*` | 1.00 |
| FX | внутри Props/отдельно | `ModularSources/VFX/WaterSplash_Set_01/02.png`, `LandingDust.png`, `BossSlam_Telegraph.png`, `TrapDebris.png`, `WaterSlices/Mist_01..27.png` | 1.00 |
| Foreground | ниже игровой зоны | `Assets/Resources/Level01/Foreground.png` — только края кадра | 1.10–1.20 |

Правило обязательное: **слоя `Foreground` в `ProjectSettings/TagManager.asset` нет** (есть Background, Far,
Mid, Ground, Characters, Props, FX, UI) — передний план размещать на `Props` order 20+ до появления слоя.

## 3. Палитра и освещение по зонам

| Зона | База (замер по шапке) | Небо | Лес | Земля | Вода |
| --- | --- | --- | --- | --- | --- |
| I | `#004020` / `#003020` | светло-голубое в просветах | `#005078`–`#005880` | `#626234` трава, `#705040` грунт | — |
| II | `#003070` / `#004080` | `#005090` → `#38B0F8` → `#60C0F0` | светло-зелёные острова | серо-зелёный камень | `#0070B0`–`#0080C0` |
| III | `#003020` / `#004020` | почти закрыто пологом | `#2F7675` mean, тёмный | `#705040`–`#785848` | ручьи-декор |
| IV | `#401020` / `#501020` | тёмное | тёмный силуэт арены | `#656135` камень пола | — |

Свет: единый живописный мультяшный дневной стиль; зоны различаются цветовой температурой и
насыщенностью, а не стилем. Самое светлое пятно уровня — озеро (зона II), самое тёмное — финал (IV).
Читаемость героя: локальный контраст силуэта к фону ≥3:1 в любой точке любой зоны.
Ограничение: HEX замерены по инфографике; для утверждения в `ART_DIRECTION.md` §2 нужен сэмплинг
игровых PNG/скриншотов.

## 4. Геометрия и вода (по плану зон, согласуется с референсом)

| Комнаты | Поверхность Y (units) | Примечание |
| --- | --- | --- |
| 01–05 | 0 → 1.5 → 2.6 | лагерь 0, уступ поляны 1.5, секция моста 2.6; ямы 102–108 (дно −1.58) и 142–149 (дно 0.27) |
| 06–07 | 2 → 0.1 → 1.0 | спуск к воде, кромка 0.1, мелководье 1.0 |
| 08–10 | 2–4.5 → 5 → 8 | острова, доки-переправа, ярусный подъём водопада до Y≈8 |
| 11–13 | 8 → 6 | вход в лес сверху, засада и арена на 6 |
| 14–16 | 6 → 0 | спуск: стоянка → тропа → преддверие |
| 17–18 | 0 | плоская арена и выход |

Вода декоративная (без коллайдеров), уровень Y ≈ 0…1. Водопад — комната 10, X ≈ 352–390, падение с
Y≈8–10 к 0, подъём вертикальный. Ходибельна только поверхность камня/плиты/дока; вода и силуэты —
декор. Воду не тайлить листами по вертикали.

## 5. Ассеты по комнатам (обязательный минимум)

- **01**: `Resources/Level01/CampWorld.png`, `Camp.png`, `ModularSlices/CampTent_Green|Beige|Blue|Red.png`, `Campfire_Flame_01..06.png`, `CampLantern_Classic.png`, `CampLantern_Glow.png`, `CampBanner_Paw.png`, `CampTable_Long.png`, `CampChest_Wood.png`, `CampBench.png`, `CampLogBench.png`.
- **02**: `GroundEdge_EndShort.png`, `GroundEdge_EndSoft.png`, `Prop_Sign.png`, `CampTarp_Cream.png`, `Enemies/Hyena/Run/Hyena_Run_01.png`, `Enemies/Hyena/Attack/Hyena_Attack_01..06.png`.
- **03**: `Tree_Oak.png`, `Tree_Birch.png`, `Tree_FloweringGreen.png`, `Prop_Fern.png`, `Prop_Grass.png`, `Prop_Flowers.png`, `ForestBush.png`, `ModularSources/Props/Trees_Set_02.png`, `PitFloor.png`, `Pit_U_Wide_A/B.png`.
- **04**: `Platform_Small_A/B/C.png`, `Platform_Medium_A/B.png`, `Platform_Wide_A/B/C.png`, `Art/Combat/Dummy.png`, `GroundEdge_CliffA..E.png`, `Enemies/Hyena/Attack/Hyena_Attack_01..06.png`.
- **05**: `Bridge_Section_01..03.png`, `Bridge_Long_01/02.png`, `Bridge_Post_01..03.png`, `Bridge_Rope_01/02.png`, `Bridge_Patch_01..05.png`, `ModularSources/Bridge/BrokenBridge_Set.png`, `Water_Patch_A..D.png`.
- **06**: `GroundEdge_SlopeA/B.png`, `Slope_Up/Down.png`, `ModularSources/Water/ShoreTiles_Set.png`, `Shore_Row_A.png`, `WaterSlices/Shore_01..27.png`, `Reed_01..03.png`, `Lily_01..03.png`, `WaterShore_Edge.png`, `Checkpoint_Campfire_Lit.png`.
- **07**: `WaterSlices/Seabed_01..03.png`, `Underwater_01.png`, `Stone_01..26.png`, `Water_01..22.png`, `ReedRock_01..03.png`, `ModularSources/Water/Seabed_Set.png`, `UnderwaterFloor.png`.
- **08**: `WaterSlices/Stone_24..26.png`, `Stone_08..12.png`, `ModularSources/Platforms/FloatingPlatform_Set.png`, `SteppingStone_01..08.png`, `Coins/Coin_01..08.png`, `WaterPlant_01..28.png`, `RiverRock_01..16.png`.
- **09**: `ModularSources/Platforms/WoodDock_Set_01/02.png`, `ModularSources/Water/StonePaths_Water_Set.png`, `WaterSlices/Stone_13..23.png`, `Water_Patch_A..D.png`, `Water_Block.png`.
- **10**: `Waterfall_Column.png`, `Waterfall_A.png`, `WaterSlices/Fall_01..04.png`, `Cascade_1/2/3_01..06.png`, `Mist_01..27.png`, `ModularSources/VFX/WaterSplash_Set_01/02.png`, `WaterSplash_Hit.png`, `ModularSources/Props/MossyCliffs_Set.png`.
- **11**: `Resources/Level01/Forest.png`, `ForestTree_Large.png`, `ForestTree_Mossy.png`, `ForestBush_Fixed.png`, `Checkpoint_Campfire_Lit/Unlit.png`, `ModularSources/UI/RoomTitle_Ribbon.png`.
- **12**: `Enemies/Hyena/Run/Hyena_Run_01.png`, `.../Attack/Hyena_Attack_01..06.png`, `.../Hurt/Hyena_Hurt_01..06.png`, `.../Death/Hyena_Death_01..06.png`, `ForestBush_Fixed.png`, `Tree_Fir.png`.
- **13**: `Resources/Level01/ArenaFence.png`, `Enemies/Hyena/*` (Run/Attack/Hurt/Death), `Bridge_Post_01..03.png`, `ModularSources/UI/RoomTitle_Ribbon.png`.
- **14**: `Resources/Level01/CampWorld.png`, `Checkpoint_Campfire_Lit.png`, `CampTent_Beige.png`, `ModularSources/Props/CampProps_Set_02.png`, `Reward_Acorn_01..06.png`, `Campfire_Flame_01..06.png`.
- **15**: `Cliff_Chunk_A/B/C.png`, `Cliff_Small_A/B.png`, `GroundEdge_CliffA..E.png`, `ModularSources/Platforms/FloatingPlatform_Set.png`, `ModularSources/VFX/TrapDebris.png`, `Enemies/Hyena/Attack/*`.
- **16**: `Resources/Level01/ArenaFence.png`, `ModularSources/Structures/WoodStructures_Set.png`, `Checkpoint_Campfire_Lit.png`, `Prop_Sign.png`, `RoomTitle_Ribbon.png`.
- **17**: `Resources/Level01/ArenaFence.png`, `Boss.png`, `Enemies/HyenaBoss/Phases/Phase1..3/{Idle,Run,Attack,Hit,Jump}` (+`Phase3/Death`, `Phase3/SuperAttack`), `HyenaBoss/Frames/*`, `ModularSources/UI/BossHealth_Frame.png`, `VFX/BossSlam_Telegraph.png`, `VFX/LandingDust.png`, `CampBanner_Paw.png`.
- **18**: `Resources/Level01/FinishGate.png`, `CampBanner_Paw.png`, `RoomTitle_Ribbon.png`.

## 6. Композиция и плотность

1. Три плана обязательны в каждой комнате: дальний фон, средний декор, игровая плоскость. Пустой фон = дефект.
2. Плотность декора растёт к краям кадра и падает в зоне боя; центр (вокруг героя, ±4 unit) свободен от крупного декора.
3. Деревья среднего плана: 1–2 на 20 unit, без повторов масштаба подряд; кустарник 4–8 групп на комнату, ≥3 типа.
4. Камни: 3–6 на поверхность комнаты, ≥3 варианта (`SteppingStone`, `Cliff_Chunk`, `Prop_Rock`).
5. Чередование вариантов обязательно: палатки (4 варианта), фонари (4), камни (≥3), земля (≥2 тайла на зону).
6. Границы зон (202 / 390 / 610) — смена панорамы фона; шов фона не виден, пустого фона нет.
7. Передний план ≤15% площади кадра, герой не перекрыт ни в одной комнате.
8. Чекпоинты 06, 11, 16 выделены светом `Checkpoint_Campfire_Lit` и читаются раньше текста подсказки.

## 7. Критерии приёмки (проверяемые по скриншотам)

1. В сцене 18 комнат, границы совпадают с таблицей X (±2 units).
2. Профиль поверхностей совпадает с §4; падение в воду/яму возвращает к чекпоинту.
3. Смена панорамы на 202/390/610 без видимого шва; пустого фона нет ни в одном кадре.
4. Зона II светлее остальных (небо `#005090`→`#60C0F0`, вода `#0080B0`-класса).
5. Зона III тёмная, герой читается (контраст ≥3:1); зона IV с бордовым акцентом, босс — главный объект.
6. Ни одного дерева в воде, куста в воздухе, декора над ямой/обрывом.
7. Один тайл земли не повторяется более чем на комнату без вариантов; нет рядов одинаковых спрайтов.
8. Передний план ≤15% кадра и не закрывает героя; UI-подсказка не закрывает героя.
9. Босс-арена: `ArenaFence` по периметру, `BossHealth_Frame` на экране, `BossSlam_Telegraph` перед ударом.
10. Финиш комнаты 18 читается: `FinishGate` + знамёна, переход к экрану итогов.

## 8. Известные пробелы библиотеки (влияют на визуал)

Гиена без Idle-анимации; нет шипов/стационарных ловушек; категории Plants/Decorations пусты (мелкий
декор отсутствует); нет бесшовного стрипа травяной кромки; один вариант `Tree_Birch`; нет Sorting Layer
Foreground; кадры смерти босса (6 из 12) побитово совпадают с кадрами удара; нет halo-спрайта для света
костра/фонарей; нет лиан/лестниц/дверей/рычагов.

## 9. Ограничения

Спецификация описывает **требования**, а не собранную сцену. Позиции внутри комнат, посадка декора на
землю и коллайдеры — зона ответственности Level Designer по `LEVEL_1_GEOMETRY.md`. Визуальная приёмка
уровня выполняется отдельным циклом (две итерации: `studio_capture_run` → `read_image` →
`studio_visual_review`) и в этом документе не заявляется.


