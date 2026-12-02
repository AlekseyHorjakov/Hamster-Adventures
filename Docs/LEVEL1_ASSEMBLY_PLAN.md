# LEVEL1_ASSEMBLY_PLAN — план сборки уровня 1 «Лесное озеро»

**Назначение:** исполнимый план сборки 18 комнат уровня 1 по официальному референсу Game Director: что уже есть фактом, что должно быть, в каком порядке собирать, что считается доказательством на каждом этапе.
**Ведёт:** Level Designer. **Визуал утверждает:** Art Director. **Согласует старт:** Game Director. **Принимает:** Tech Lead.
**Обновлено:** 2026-11-24 (ревизия T-0021 по замечаниям QA T-0019: гейт G3 снят — спецификация утверждена; водопад оформлен как Q-1a без решения за Game Director; гиен 12, а не 11; палатки 3 развёрнутых + 1 свёрнутый; щука — только проверенный факт; `.meta` T-0014 откачены к HEAD — 15 файлов). **Статус:** ПЛАН НА СОГЛАСОВАНИЕ. **Сборка не начата: ни один объект сцены этим документом не изменён.**

Источники требований (не переписаны, а процитированы):
`Docs/Reference/Level01_Lesnoe_Ozero_Infographic.png` (2172×724) · `Docs/REFERENCE_ANALYSIS.md` (§1–§10, официальный разбор) ·
`Docs/ART_DIRECTION.md` (ревизия T-0016) · `Docs/LEVEL_SPECIFICATIONS.md` (§1–§3 — эталон Зоны I; §7–§9 — сетка 18 комнат; «Визуальная спецификация: Level01 — АКТУАЛЬНАЯ», утверждена 2026-11-24T08:28:05Z, `ev-mwufmqy5-don3oe`) ·
`Docs/LEVEL_1_ZONE1_REFERENCE.md` · `Docs/LEVEL_1_ZONES_II_VI_PLAN.md` · `Docs/ASSET_GAPS_ZONES_II_IV.md`.

Обозначения: **ФАКТ** — подтверждено файлом, YAML сцены, логом или кадром (указано чем именно); **ПРЕДЛОЖЕНИЕ** — требует решения Art Director / Game Director.

---

## 0. Границы, методика, алиасы путей

### 0.1. Границы этой задачи

| Разрешено | Запрещено |
| --- | --- |
| `Docs/LEVEL_SPECIFICATIONS.md`, `Docs/LEVEL1_ASSEMBLY_PLAN.md` | сцены, префабы, коллайдеры, PNG, `.meta`, `TagManager.asset` |
| чтение YAML сцены, библиотеки ассетов, логов и кадров | запуск Unity, batch-рендер, PlayMode, сборка (только по очереди Tech Lead, Unity один) |
| выводы и план этапов | `Zone2FitToVisuals`, `Zone2Sync`, `Zone2Cleanup`, `Zone2RestoreLayout`, `Level01Zone1Builder` |

### 0.2. Методика аудита (чем именно подтверждены ФАКТЫ §2)

1. **YAML сцены** `Assets/Scenes/Level01_Full.unity` (1 968 304 байт, изменён 23.11.2026 10:59) разобран скриптом: 2230 документов → GameObject (`m_Name`), Transform (`m_LocalPosition`/`m_LocalScale`), `SpriteRenderer` (GUID → путь через 1777 `.meta`), `BoxCollider2D` (`m_Size`/`m_Offset` → верх поверхности), `MonoBehaviour` (GUID → скрипт), `m_IsActive`.
2. **Кадры «до»**: 18 PNG 1600×900, ortho 10 — `C:\Users\Алексей\.dsh\unity-dev-team\captures\editor\2026-11-24T08-18-15-415Z\01_camp_start.png … 18_finish.png`, доказательство `ev-mwufaetz-68z7u6`. Открыты лично через `read_image` (все 18), наблюдения ниже — мои, а не пересказ.
3. **`capture-result.json` / `capture.log`** того же прогона: `roots=19`, `spriteRenderers=576`, `colliders2D=324`, `particleSystems=0`, `canvases=0`.
4. **`Assets/Level/Rooms/Zone*/Room_XX.asset`** — 18 `RoomDefinition` (мастер-сетка X/surfaceY) + привязка в `LevelFlow.roomDefinitions` (useRoomFlow=1).

Расхождение инструментов: YAML даёт 368 `SpriteRenderer` / 139 `BoxCollider2D`, захват — 576 / 324. Причина не установлена (разные методы подсчёта); **для плана важен только инвариант: ParticleSystem = 0, Canvas = 0 — подтверждено и YAML-разбором (классы 198/199/223/222 отсутствуют), и логом захвата.**

### 0.3. Алиасы путей (все проверены на диске, см. §8)

| Алиас | Папка |
| --- | --- |
| `MS` | `Assets/Art/Level01/ModularSlices` |
| `WS` | `Assets/Art/Level01/WaterSlices` |
| `SRC` | `Assets/Art/Level01/ModularSources` |
| `RES` | `Assets/Resources/Level01` |
| `HY` | `Assets/Art/Enemies/Hyena` |
| `BOSS` | `Assets/Art/Enemies/HyenaBoss` |
| `PL` | `Assets/Art/Level01/Plants` |
| `DEC` | `Assets/Art/Level01/Decorations` |
| `HAZ` | `Assets/Art/Level01/Hazards` |
| `HALO` | `Assets/Art/VFX/Halo` |
| `COIN` | `Assets/Art/Level01/Coins` |

Запись `MS/Campfire_Flame_01..06.png` = файлы `Campfire_Flame_01.png … Campfire_Flame_06.png`. Расшифровка: `Assets/Art/Level01/ModularSlices/Campfire_Flame_01.png` и т. д.

---

## 1. Гейты старта сборки (жёсткое условие роли)

| № | Гейт | Требование | Состояние на 2026-11-24 | Доказательство |
| ---: | --- | --- | --- | --- |
| G1 | `ASSET_CATALOG` | библиотека проинвентаризирована | **ЗАКРЫТ (T-0022 / BUG-014): пересканирован** 2026-11-24T08:18:34Z — **1198** изображений, **92** папки, **24** группы дублей по sha256 (**1174** уникальных хеша из 1198, пересчёт `Get-FileHash`), ошибок чтения 0; 23 PNG из T-0014 учтены (было 1175) | `ev-mwufar3y-00wv3h`; шапка `Docs/ASSET_CATALOG.md` («Актуальность каталога») |
| G2 | `REFERENCE_ANALYSIS` | разбор официального референса | **ЕСТЬ** (279 строк, 10 разделов, таблица 18 комнат) | `Docs/REFERENCE_ANALYSIS.md` |
| G3 | Визуальная спецификация уровня, `approved` | `studio_visual_spec(level:"Level01")` = approved | **СНЯТ: УТВЕРЖДЕНА** 2026-11-24T08:28:05.741Z. Проверено повторно в этой сессии: `action=check` → «Спецификация «Level01» утверждена 2026-11-24T08:28:05.741Z» | `ev-mwufmqy5-don3oe`; раздел «Визуальная спецификация: Level01 — АКТУАЛЬНАЯ» в `Docs/LEVEL_SPECIFICATIONS.md` |
| G4 | Согласование Game Director | прямое «начинаем сборку» | **НЕТ** (по постановке задачи сборка не начинается) | постановка задачи T-0017 / T-0021 |
| G5 | Решения Q-1, Q-1a … Q-6 | закрытые вопросы §5 | **НЕТ** | §5 этого документа |

**Вывод:** роль-гейт G3 снят (спецификация утверждена), но сборку начинать нельзя по G4 (слово Game Director) и G5 (не решены геометрические вопросы, от которых зависят зона IV, зона II и место водопада). План при этом составлен полностью и исполним сразу после снятия G4–G5.

---

## 2. ФАКТ: что реально есть в сцене `Assets/Scenes/Level01_Full.unity`

### 2.1. Общая структура

| Параметр | ФАКТ | Чем подтверждено |
| --- | --- | --- |
| Корневых объектов | 19 | `capture-result.json` → `rootNames` |
| Всего GameObject | 551 | разбор YAML |
| SpriteRenderer / BoxCollider2D / MonoBehaviour | 368 / 139 / 129 | разбор YAML |
| PlatformEffector2D (one-way) | 12 | разбор YAML |
| Rigidbody2D | 18 | разбор YAML |
| ParticleSystem / Canvas / Tilemap | **0 / 0 / 0** | YAML (нет классов 198/199/223/222/183/240) + лог захвата |
| Параллакс | `ParallaxLayer` на 4 объектах: `Sky`, `Mountains`, `Forest`, `Foreground` — все в `x = −10` | разбор YAML |
| Камера | `Main Camera`: orthographic size **15**, `clearFlags` = solid color, цвет `#314D79`, `CameraFollow` | YAML |
| Тайлмапы не используются | земля собрана из спрайтов `Ground_Tile`/`GroundFill_Tile`/`Ground_Soil_Tile` | YAML + кадры |

Корни сцены: `Main Camera`, `Global Light 2D`, `Hamster`, `HamsterGirl`, `LevelFlow`, `BakedLevelArt`, `Rooms`, `BakedZone2Art`, `Z2W_Mist`, `Bridge_Patch_04`, `Bridge_Patch_04 (1)`, `Bridge_Section_02`, `Bridge_Section_01 (1)`, `Z2C_Cascade_1`, `Z2C_Cascade_2`, `Z2C_Cascade_3`, `Z2W_LakeBackdrop`, `GroundEdge_SlopeA`, `Pike_CrossingGap`.
**ФАКТ:** контейнеры `Rooms`, `BakedLevelArt`, `BakedZone2Art` существуют, но у каждого **0 детей** — вся геометрия лежит в корне сцены, группировки нет.

### 2.2. Каркас комнат: что такое «Room_01_Camp … Room_18_Finish» на самом деле

**ФАКТ (YAML):** 18 объектов `Room_01_Camp`, `Room_02_CampExit`, `Room_03_ForestGlade`, `Room_04_TrainingGround`, `Room_05_OldBridge`, `Room_06_LakeShore`, `Room_07_Shallows`, `Room_08_Islands`, `Room_09_Crossing`, `Room_10_Waterfall`, `Room_11_ForestEntry`, `Room_12_Ambush`, `Room_13_ForestArena`, `Room_14_Camp`, `Room_15_DangerPath`, `Room_16_ArenaGate`, `Room_17_BossArena`, `Room_18_Finish` — это **пустые метки**: у каждого `Transform` в `(0,0,0)`, **нет** `SpriteRenderer`, **нет** коллайдеров, **нет** MonoBehaviour, **0 детей**. Это не комнаты, а подписи-заготовки. Комнаты как контент в сцене отсутствуют.

**ФАКТ:** комнаты в игре существуют только как данные: 18 ассетов `RoomDefinition` (`Assets/Level/Rooms/Zone1/Room_01..05.asset`, `Zone2/Room_06..10.asset`, `Zone3/Room_11..18.asset`), подписанных в `LevelFlow.roomDefinitions` (18 ссылок) при `useRoomFlow: 1`.

### 2.3. Триггеры комнат (границы)

**ФАКТ:** 27 объектов `RoomTrigger` + 5 `RoomCheckpoint` + 2 `ZoneEndTrigger` + 5 `EncounterController` + 8 `FallRespawnZone` + 3 `SinkingPlatform`.

| Комната | `Room_XX_Trigger` X | `Room_XX_BackTrigger` X | Граница по `RoomDefinition` | Граница по REFERENCE_ANALYSIS |
| ---: | --- | --- | --- | --- |
| 01 | −27.5 | 47.7 | −29 … 48 | −52 … 48 |
| 02 | 48.3 | 83.7 | 48 … 84 | 48 … 84 |
| 03 | 84.3 | 121.7 | 84 … 122 | 84 … 122 |
| 04 | 122.3 | 159.7 | 122 … 160 | 121.6 … 160 |
| 05 | 160.3 | 201.7 | 160 … 202 | 160 … 202 |
| 06 | 202.3 | 237.7 | 202 … 238 | 202 … 238 |
| 07 | 238.3 | 273.7 | 238 … 274 | 238 … 274 |
| 08 | 274.3 | 313.7 | 274 … 314 | 274 … **316** |
| 09 | 314.3 | 351.7 | 314 … 352 | **316** … 352 |
| 10 | 352.3 | **нет** | 352 … 390 | 352 … 390 |
| 11 | 391.0 | **нет** | 390 … 426 | 390 … **430** |
| 12 | 428.0 | **нет** | 426 … 464 | **430** … **470** |
| 13 | 466.0 | **нет** | 464 … 506 | **470** … 506 |
| 14 | 508.0 | **нет** | 506 … 538 | 506 … **540** |
| 15 | 540.0 | **нет** | 538 … 576 | **540** … **580** |
| 16 | 578.0 | **нет** | 576 … 610 | **580** … 610 |
| 17 | 612.0 | **нет** | 610 … **662** | 610 … **696** |
| 18 | 664.0 | **нет** | **662** … **696** | **696** … **748** |

Дефекты этого слоя (ФАКТ):
- **D-01.** Нет `BackTrigger` у комнат 10–18 (9 из 18) — возврат камеры/баннера назад по уровню не работает после 352.
- **D-02.** Комната 18 начинается на 664, т.е. внутри комнаты 17 (610…662 по `RoomDefinition`) — триггер противоречит данным.
- **D-03.** Дубль финиша: `FinishTrigger` и `ZoneOneEndTrigger` — оба на `(694, 6)` с одним скриптом `ZoneEndTrigger`; плюс `ZoneOneEndBoundary` (699, 12). Три объекта на одну роль.
- **D-04.** Конец уровня **696**, а не 748: `ZoneOneEndBoundary` x=699, `Z3_FinishFloor` 662…697. Зона IV короче референса на 52 unit (см. Q-1).

### 2.4. Чекпоинты

| Объект | X, Y | Скрипт | Привязка к комнате |
| --- | --- | --- | --- |
| `Checkpoint_Camp` | −18, 0 | `RoomCheckpoint` | 01 (индекс 0) |
| `Checkpoint_Lake` | 220, 0.1 | `RoomCheckpoint` | 06 (индекс 1) — совпадает с планом |
| `Checkpoint_Переправа` | 354, 4 | `RoomCheckpoint` | 10 — **сверх** плана (в REFERENCE_ANALYSIS §6 его нет) |
| `Checkpoint_Вход в лес` | 414, 6 | `RoomCheckpoint` | 11 (индекс 2) — совпадает с планом |
| `Checkpoint_Преддверие арены` | 604, 0 | `RoomCheckpoint` | 16 — совпадает с планом |

**ФАКТ:** чекпоинта после босса (комната 17→18) нет, хотя `LEVEL_1_ZONES_II_VI_PLAN.md` этап 5 его требует.

### 2.5. Поверхности: верх коллайдеров (ФАКТ, вычислено `pos.y + offset.y + size.y/2`)

Зона I (эталон, менять нельзя):

| Объект | X | ширина | top Y | X-диапазон |
| --- | ---: | ---: | ---: | --- |
| `CampGround` | −2 | 100 | 0 | −52 … 48 |
| `PathGround_02` | 66 | 36 | 0 | 48 … 84 |
| `GladeGround_A` | 93 | 18 | 0 | 84 … 102 |
| `GladeStep_A` | 100.5 | 5 | 0.75 | 98 … 103 |
| `GladePitVisual_Floor` | 105 | 7 | −1.58 | 101.5 … 108.5 |
| `GladeStep_B` | 107 | 4 | 1.25 | 105 … 109 |
| `GladeGround_B` | 115 | 14 | 1.5 | 108 … 122 |
| `TrainingGround_A` | 131.8 | 20.4 | 2 | 121.6 … 142 |
| `TrainingStep_A/B` | 140.5 / 149.5 | 5 | 3.2 / 3.5 | 138 … 143 / 147 … 152 |
| `TrainingPitVisual_Floor` | 145.5 | 8 | 0.27 | 141.5 … 149.5 |
| `TrainingGround_B` | 154.5 | 11 | 2 | 149 … 160 |
| `BridgeEntryGround` | 164 | 8 | 2 | 160 … 168 |
| `BridgeExitGround` | 197 | 10 | 2 | 192 … 202 |
| `LeftLevelBoundary` | −29 | 1 | стенка | левая граница уровня |

Зона II (блок-аут без визуала):

| Объект | X | top Y | Цель по плану |
| --- | ---: | ---: | --- |
| `LakeLedge` / `LakeStep1` / `LakeStep2` / `LakeBeach` | 204.5 / 208.25 / 210.75 / 225 | 2.0 / 1.4 / 0.75 / 0.1 | 06: 2 → 0.1 ✔ |
| `ShoreStone`, `Stone_A/B/C`, `StepStone_1/2` | 240–260 | −1.52 … −1.61 | 07: 1.0 ✘ (−2.5) |
| `Island_2`, `Island_3`, `Island_Final` | 290 / 302.26 / 315.78 | −0.77 / −1.12 / −1.62 | 08: 2 … 4.5 ✘ (−3…−6) |
| `Bridge_Section_01 (1)`, `Bridge_Section_02` | 322.08 / 337.55 | −0.77 / −0.32 | 09: 5 ✘ (−6) |
| `Z2Fix_CrossStep` / `Z2Fix_CrossExit` | 345.85 / 350 | 1.01 / 4.05 | 09: 5 ✘ |
| `Z2Fix_FallBase` → `Ascend_1` → `Ascend_2` → `Ascend_3` → `FallTop` | 355 / 361.5 / 368.5 / 375.5 / 385 | 2.77 → 3.53 → 4.74 → 5.68 → 6.01 | 10: до 8 ✘ (−2) |

Зона III (блок-аут без визуала, кроме декора):

| Объект | X | top Y |
| --- | ---: | ---: |
| `Z3_EntryLedge` / `EntryStep1/2/3` | 393.5 / 399.5 / 402.5 / 406 | 8.0 / 7.35 / 6.7 / 6.1 |
| `Z3_ForestFloor` / `Z3_AmbushHill` / `Z3_AmbushFloor` | 417 / 445 / 445 | 6.0 / 6.5 / 6.0 |
| `Z3_ArenaFloor` | 486 | 6.0 |
| `Z3_CampFloor` | 523 | 6.0 |
| `Z3_Path_1/2/3` | 543 / 558 / 573 | 6.0 |
| `Z3_GateLedge` / `GateStep1/2/3` / `ArenaApproach` | 580 / 586 / 590 / 594 / 603.5 | 6.0 / 4.5 / 3.0 / 1.5 / 0.0 |

Зона IV: `Z3_BossFloor` (636, top 0, 609…663), `Z3_FinishFloor` (679.5, top 0, 662…697).

**ФАКТ (разрыв на границе зон):** комната 10 кончается на top 6.01, комната 11 начинается на top 8.0 — вертикальный уступ 2 unit без лестницы; персонаж упирается в стену (или падает из 11 в 10).

### 2.6. Декор и враги: что реально стоит

- `Z1Dec_*` — 14 объектов декора лагеря (`CampTent_Beige/Green`, `CampBench`, `CampChest_Wood`, `CampTable_Long`, `CampLogBench`, `Campfire_Tripod_A`, `CampCauldron`, `CampBarrel_Prop`, `CampBedroll_Blue`, `CampCrate`, `CampBanner_Paw` ×2) + `CampTree_Oak/Birch/Fir/Flowering/Autumn`, `CampLantern_Red`. Это и есть «цельная сцена» кадра 01.
- Гиены: **12 объектов** с детьми `Visual` (спрайт `HY/Attack/Hyena_Attack_01.png`) — `BeachHyena_1..3` (232/234.5/237), `Z3_Hyena_Ambush_1..3` (432/446/458), `Z3_Hyena_Arena_1..4` (474/480/486/496), `Z3_Hyena_Path_1..2` (556/572). Все с `HyenaAI` + `Health` + `HitReaction` + `Hitbox` и **все `m_IsActive: 0`** — поэтому на кадрах их не видно. (Пересчёт уточнён QA T-0019: 3+3+4+2 = 12.)
- Палатки: **4 объекта** в сцене — 3 развёрнутых + 1 свёрнутый (уточнение QA T-0019); спрайты только `MS/CampTent_Green.png` (2 объекта) и `MS/CampTent_Beige.png` (2 объекта); типы `MS/CampTent_Blue.png` и `MS/CampTent_Red.png` в библиотеке есть, в сцене не использованы. Сортировка: `CampTent_*` — Mid/−3, `Z1Dec_CampTent_*` — Ground/9.
- `Pike_CrossingGap` (346.8, −2.27) — враг-щука с `PikeLeap`: **объект активен** (`m_IsActive: 1`), Sorting Layer **Ground/15**, спрайт `Assets/Art/Enemies/Pike/Slices/Pike_Jump_01.png`. ПРЕДПОЛОЖЕНИЕ: его перекрывает камень/декор кадра 09 — инструментально не подтверждено (QA T-0019 воспроизвести «свисание у кромки кадра» не смог). В официальном референсе щуки нет — вопрос Q-6.
- `Z3_Gate_BossEntry` (611) и `Z3_Gate_BossExit` (661) — ворота `RES/ArenaFence.png`, оба `m_IsActive: 0`.
- Босс: **отсутствует полностью** — есть только пустой `Z3_BossSpawn` (638, 0) без компонентов; скрипты `HyenaBossController` и `BossHealthBar` в проекте есть, в сцене не используются.
- Водопад: `Z2_Waterfall` (слайс `WS/Fall_01.png`) стоит на **x = 179.67, y = 11.74**, scale 6.17×5.32; рядом `Z2C_Cascade_1/2/3` (x 170.8 / 183.9 / 180.5) и `Z2W_Mist` (180.8, −6.06). **Это комната 05 (160…202)**, а в комнате 10 (352…390) водопада нет — отсюда «гигантская колонна» в кадре 05 и пустая комната 10. Место водопада **не решается этим планом**: референс изображает водопад и за мостом (комната 05), и в комнате 10 — см. Q-1a в §5.
- Вода зоны II: `Z2_WaterBody` — один спрайт `MS/WaterDeep.png` с `scale.x = 306.25` на x = 293.9 (растянутый прямоугольник), `Z2_WaterSurface` — `MS/LakeWater.png` при x = 293.12, `Z2Fix_FallZone_Water` — коллайдер-триггер падения шириной 96. Вода как система (полосы/кромка/дно) не собрана.

### 2.7. Комната за комнатой: что видно на кадре «до» (мои наблюдения `read_image`)

Оценка: **ЭТАЛОН** — цельная сцена; **КАРКАС** — земля/декор есть, композиции нет; **ПУСТО** — кадр без контента.

| № | Кадр | Камера (X, Y) | Что реально видно | Вердикт |
| ---: | --- | --- | --- | --- |
| 01 | `01_camp_start.png` | −20, 3 | палатки (4), костёр, фонари, стол, сундуки, деревья (дуб, берёза, ёлка), трава, камни в почве, панорама леса | **ЭТАЛОН** |
| 02 | `02_camp_exit.png` | 66, 2 | берёзы, клён/осень, ёлка, указатель, стол, бочка, грибы, кусты; **фон — ровная заливка `#314D79`**; в грунте видны прямоугольные швы разных тонов | КАРКАС |
| 03 | `03_glade.png` | 103, 3 | поляна, яма с дном и стенками, монеты над ямой, деревья, пни, цветы; **фон — заливка**; в грунте видны плиты | КАРКАС |
| 04 | `04_training.png` | 140, 4 | старое дупло-дерево, ящики, баннер-лапа, ёлка, яма 142–149; **фон — заливка**; крупные прямоугольные блоки грунта | КАРКАС |
| 05 | `05_old_bridge.png` | 181, 4 | **водопад на всю комнату** (колонна + каскады + туман), 4 деревянных мостика «плывут» в воде, берега по краям. Наличие водопада здесь — по референсу допустимо (Q-1a), но масштаб закрывает комнату | КАРКАС + Q-1a |
| 06 | `06_lake_shore.png` | 220, 2 | вода, камни, камыш, кувшинки, монеты, указатель, костёр-чекпоинт; берег собран большими прямоугольными плитами, вода обрезана прямоугольником; два «коричневых овала» в небе | КАРКАС |
| 07 | `07_shallows.png` | 256, 3 | вода, камни-ступени, кувшинки, камыш, монеты, доска-док; **вода — жёсткая горизонтальная полоса, снизу обрез в тёмно-синее**, дна нет | КАРКАС |
| 08 | `08_islands.png` | 295, 3 | вода, 3 острова-камня, трава на камнях, кувшинки, доска; сверху широкая полоса пустого тёмного неба | КАРКАС |
| 09 | `09_crossing.png` | 334, 3 | вода, два дока с верёвками, камни, монеты, костёр-чекпоинт справа; в кадре также виден спрайт щуки (`Pike_CrossingGap`, 346.8/−2.27, Ground/15) — объект активен; **его перекрытие камнем/декором — ПРЕДПОЛОЖЕНИЕ** (QA не воспроизвёл «свисание у кромки») | КАРКАС |
| 10 | `10_waterfall.png` | 371, 5 | **водопада нет** (объект стоит в комнате 05 — Q-1a); острова-камни, панорама деревьев справа, монеты; справа **прямоугольный блок грунта** с видимыми швами, висящий над водой | КАРКАС + Q-1a |
| 11 | `11_forest_entry.png` | 410, 9 | полоса земли с кустами и цветами, одно большое дерево, ёлочка, декор; **фон — пустая заливка на ~45% кадра**; нижние пласты грунта — прямоугольные плиты со швами | КАРКАС |
| 12 | `12_ambush.png` | 450, 8 | полоса земли с травой и цветами, редкие кусты; **гиен не видно** (объекты выключены), густого леса нет, фон пустой | КАРКАС |
| 13 | `13_forest_arena.png` | 488, 8 | **только полоса земли** (один тайл повторён 6×4 с видимыми швами), разрыв земли ступенькой без дна; ни ограды арены, ни гиен, ни леса, ни заголовка комнаты; пустой фон 54.6% | **ПУСТО (по содержанию комнаты)** |
| 14 | `14_camp_ii.png` | 523, 8 | полоса земли, один фонарь, один ящик, одно дерево справа; ни палаток, ни костра, ни награды; пустой фон | КАРКАС |
| 15 | `15_danger_path.png` | 560, 5 | три обрыва-«столба» с травой сверху, ниже — столбы из прямоугольных плит грунта, висящие в воздухе; ни платформ, ни ловушек, ни гиен (выключены) | КАРКАС |
| 16 | `16_arena_gate.png` | 595, 4 | два больших ворот `ArenaFence`, **в проёмах ворот видна белая заливка** (нет фона за воротами), блоки грунта с ломаными швами, синяя щель между блоками | КАРКАС + D-06 |
| 17 | `17_boss_arena.png` | 650, 2 | **только полоса земли**; ни арены, ни ограды, ни босса, ни знамён, ни HP-фрейма; пустой фон 53.1% | **ПУСТО** |
| 18 | `18_finish.png` | 722, 2 | **ровная заливка `#314D79` на 100% кадра** — ни земли, ни ворот | **ПУСТО** |

### 2.8. Сводный перечень дефектов аудита (вход для этапов)

| ID | Дефект | Доказательство | Приоритет |
| --- | --- | --- | --- |
| D-01 | Нет `BackTrigger` у комнат 10–18 | YAML (список выше) | высокий |
| D-02 | `Room_18_Trigger` (664) внутри комнаты 17 | YAML | высокий |
| D-03 | Три объекта на роль финиша (694/694/699) | YAML | средний |
| D-04 | Конец уровня 696 ≠ 748 по референсу | YAML + `REFERENCE_ANALYSIS` §2 | **критический (решение GD, Q-1)** |
| D-05 | Водопад: объект `Z2_Waterfall` (x=179.67) стоит в комнате 05, в комнате 10 водопада нет; референс изображает его в обеих комнатах → **не дефект сцены, а нерешённый конфликт** (Q-1a) | YAML + кадры 05/10 + референс (миниатюры 05 и 10, панорама X≈190–215 и 352–390) | **критический (решение GD, Q-1a)** |
| D-06 | В проёмах ворот комнаты 16 белая заливка (нет фона) | кадр 16 | высокий |
| D-07 | Фон зон I (02–05), II, III, IV — заливка камеры `#314D79`, панорамы `Lake.png` и `Forest.png` не расставлены | кадры 02–05, 10–18; ART_DIRECTION §4 | **критический** |
| D-08 | Один тайл земли повторяется блоками с видимыми швами (02–05, 11–17) | кадры 02, 03, 04, 11, 13, 15, 17 | высокий |
| D-09 | Вода — растянутый `WaterDeep.png` (scale 306) и обрезанные полосы, без дна/кромки | YAML + кадры 06–09 | **критический** |
| D-10 | Острова/камни зоны II на 2.5–6 unit ниже целевого профиля | YAML (топы −1.6 против 2…4.5) | высокий (Q-2) |
| D-11 | Уступ 2 unit на границе 10→11 (6.01 → 8.0) без подъёма | YAML | высокий |
| D-12 | Гиены/ворота существуют, но выключены; «бой» не собран | YAML (`m_IsActive: 0`) | высокий |
| D-13 | Босс отсутствует в сцене (только `Z3_BossSpawn` без компонентов) | YAML | **критический** |
| D-14 | ParticleSystem = 0 и Canvas = 0: нет брызг/тумана/телеграфа/HP-босса/заголовков комнат | YAML + лог захвата | высокий |
| D-15 | Параллакс-объекты `Sky/Mountains/Forest/Foreground` закреплены на x = −10, за пределами лагеря не работают | YAML | **критический (D-07 причина)** |
| D-16 | Пустые контейнеры `Rooms`/`BakedLevelArt`/`BakedZone2Art`; группировки нет | YAML | низкий |
| D-17 | Щука `Pike_CrossingGap` активна вне референса | YAML + кадр 09 | средний (Q-6) |

---

## 3. Целевая спецификация 18 комнат (что должно быть)

### 3.1. Сквозные правила (из `ART_DIRECTION` §3–§7 и `REFERENCE_ANALYSIS` §5)

1. Три плана в каждой комнате: панорама/дальний фон (`Background −100`, `Far −30`), средний декор (`Mid −20…−3`), игровая плоскость (`Ground 8…14`, `Props 100`). Пустой фон = дефект.
2. Верх коллайдера = видимый верх поверхности. Герой и декор стоят на `groundTop`, не выше и не ниже (эталон Зоны I).
3. One-way — только `PlatformEffector2D` (в проекте уже 12 штук): ступени, доки, доски, ящики-платформы.
4. Вода **без коллайдеров**; ходибельны только камень, плита, док. Падение в воду/яму = возврат к чекпоинту (`FallRespawnZone`).
5. Плотность мелкого декора: 6–10 групп на кадр 53.3 unit (ortho 15) / 6–10 на 35.6 unit (ortho 10), ≥3 типа; центр ±4 unit вокруг героя свободен; к краям кадра плотнее.
6. Крупный декор: 1–2 дерева на 20 unit, без повтора силуэта и масштаба подряд; перед боем крона не висит над головой героя.
7. Один тайл земли не повторяется больше одной комнаты подряд: чередовать `MS/Ground_Tile.png` / `MS/Ground_SingleLayer.png` / `SRC/Ground/PlatformTiles_Bright_02.png` + `MS/Ground_Seam_Patch.png`, стыки перекрывать `MS/GroundEdge_GrassStrip_A.png` и `MS/GroundEdge_GrassStrip_B.png` (только как оверлей по вердикту ART_DIRECTION П.4), кустами и камнями.
8. Мелкий декор — `Ground/15–16`, обязательно с `MS/Shadow_Soft.png` под низом (правило ART_DIRECTION).
9. Передний план (`RES/Foreground.png`) — `Props/20+` (слоя `Foreground` нет), ≤15% кадра, героя не закрывает, параллакс 1.1–1.2.
10. Смена панорамы на границах зон 202 / 390 / 610, без шва и без пустого фона.
11. Камера: `CameraFollow` `normalSize 10`, `maxSize 15`; минимальная высота `surfaceY + 2`; при подъёме водопада (комната 10) камера идёт по Y.

### 3.2. Координатная сетка: цель против сцены

| Комната | Название | X по референсу | X по `RoomDefinition` | Δ | Y профиль (цель) | Факт (топы) |
| ---: | --- | --- | --- | ---: | --- | --- |
| 01 | Лагерь | −52 … 48 | −29 … 48 | левый край | 0 | 0 ✔ |
| 02 | Выход из лагеря | 48 … 84 | 48 … 84 | 0 | 0 | 0 ✔ |
| 03 | Лесная поляна | 84 … 122 | 84 … 122 | 0 | 0 → 1.5 (яма 102–108, дно −1.58) | ✔ |
| 04 | Тренировка | 121.6 … 160 | 122 … 160 | 0 | 2 (+ ступени 3.2/3.5; яма 142–149, дно 0.27) | ✔ |
| 05 | Старый мост | 160 … 202 | 160 … 202 | 0 | 2, мост 2.0/2.6/3.2, земли под мостом нет | 2 ✔ |
| 06 | Берег озера | 202 … 238 | 202 … 238 | 0 | 2 → 0.1 | 2/1.4/0.75/0.1 ✔ |
| 07 | Мелководье | 238 … 274 | 238 … 274 | 0 | 0.1 → 1.0 | −1.52…−1.61 ✘ |
| 08 | Островки | 274 … 316 | 274 … 314 | −2 | 2 … 4.5 | −0.77…−1.62 ✘ |
| 09 | Переправа | 316 … 352 | 314 … 352 | −2 | 5 (доки) | −0.77…4.05 ✘ |
| 10 | Водопад | 352 … 390 | 352 … 390 | 0 | 0 → 8 (подъём) | 2.77…6.01 ✘ |
| 11 | Вход в лес | 390 … 430 | 390 … 426 | −4 | 8 → 6 | 8.0 → 6.0 ✔ |
| 12 | Засада гиен | 430 … 470 | 426 … 464 | −4…−6 | 6 | 6.0 ✔ |
| 13 | Лесная арена | 470 … 506 | 464 … 506 | −6 | 6 | 6.0 ✔ |
| 14 | Стоянка | 506 … 540 | 506 … 538 | −2 | 6 | 6.0 ✔ |
| 15 | Опасная тропа | 540 … 580 | 538 … 576 | −2…−4 | 6 | 6.0 ✔ |
| 16 | Преддверие арены | 580 … 610 | 576 … 610 | −4 | 6 → 0 | 6→4.5→3→1.5→0 ✔ |
| 17 | Арена босса | 610 … 696 | 610 … 662 | **−34** | 0 | 0 ✔ |
| 18 | Выход | 696 … 748 | 662 … 696 | **−52** | 0 | 0 ✔ (до 697) |

Честная оговорка (по `REFERENCE_ANALYSIS` §9): ФАКТ из референса — только границы зон (202 / 390 / 610 / 748) и длина 748; границы комнат **внутри** зон II–III — **оценка** по делениям оси. Поэтому Δ по комнатам 08–16 — это расхождение плана и сцены, а не «сцена сломана»: допустимо принять сетку сцены (`RoomDefinition`) и поправить оценку в `REFERENCE_ANALYSIS` (решение Q-2). По зоне IV расхождение нельзя «списать»: 696 ≠ 748 — это не оценка, а конец уровня (Q-1).

### 3.3. Комнаты: что строить, чем, чем проверять

Формат: **X** диапазон · **Y** профиль · **ассеты** (алиасы §0.3) · **коллайдеры** · **чекпоинт** · **противники** · **декор** · **критерий приёмки по кадру**.

**01 Лагерь** (−52…48, Y=0) — ЭТАЛОН, не пересобирать.
Ассеты: `MS/CampTent_Green.png`, `MS/CampTent_Beige.png`, `MS/CampTent_Blue.png`, `MS/CampTent_Red.png`, `MS/Campfire_Flame_01..06.png`, `MS/CampLantern_Classic.png`, `MS/CampLantern_Glow.png`, `MS/CampLantern_Red.png`, `MS/CampBanner_Paw.png`, `MS/CampTable_Long.png`, `MS/CampChest_Wood.png`, `MS/CampBench.png`, `MS/CampLogBench.png`, `MS/CampStoneBench.png`, `MS/CampCrate.png`, `MS/CampBarrel_Prop.png`, `MS/Prop_Sign.png`, `MS/Tree_Oak.png`, `MS/Tree_Birch.png`, `MS/Tree_Fir.png`, `MS/Tree_FloweringGreen.png`, `MS/Tree_Autumn.png`, `RES/CampWorld.png`, `RES/Camp.png`, `RES/Sky.png`, `RES/Mountains.png`, `RES/Foreground.png`, `HALO/Halo_Warm_01.png`, `MS/Shadow_Soft.png`.
Коллайдеры: `CampGround` top 0 (−52…48), `LeftLevelBoundary` −29 — **baseline, менять нельзя**. Чекпоинт 0 (`Checkpoint_Camp`). Противники: нет (обучение).
Критерий: **4 объекта палаток — 3 развёрнутых + 1 свёрнутый** (ФАКТ сцены, уточнено T-0021); спрайты `MS/CampTent_Green.png` и `MS/CampTent_Beige.png` (2 типа из 4 в библиотеке: `Blue`, `Red` не использованы); ≥2 фонаря со свечением; костёр; ≥6 групп растительности ≥3 типа; камни ≥3 варианта; лицо героя не перекрыто; шва грунта нет. Критерий «≥3 разных варианта палаток» из архивной спецификации `Level01_Camp_ReferenceTest` сценой не выполнен — это отступление от требования, а не факт; решение (добавлять типы в эталон или принять 2 типа) — за Art Director.

**02 Выход из лагеря** (48…84, Y=0) — Э1-визуал.
Ассеты: `MS/Ground_Tile.png`, `MS/GroundFill_Tile.png`, `MS/Ground_Soil_Tile.png`, `MS/Ground_Cap_Left.png`, `MS/Ground_Cap_Right.png`, `MS/GroundEdge_EndShort.png`, `MS/GroundEdge_EndSoft.png`, `MS/Prop_Sign.png`, `MS/CampTarp_Cream.png`, `MS/Tree_Birch.png`, `MS/Tree_Birch_02.png`, `MS/Tree_Birch_03.png`, `MS/Tree_Autumn.png`, `MS/Tree_Fir.png`, `MS/Prop_Stump.png`, `MS/Prop_Log.png`, `MS/ForestBush.png`, `PL/Grass_Tuft_01..03.png`, `DEC/Pebbles_01.png`, `MS/Shadow_Soft.png`, `HY/Run/Hyena_Run_01.png`, `HY/Attack/Hyena_Attack_01..06.png`, `HY/Hurt/Hyena_Hurt_01..06.png`, `HY/Death/Hyena_Death_01..06.png`.
Коллайдеры: `PathGround_02` top 0 (48…84). Чекпоинт нет. Противники: **2 гиены** (по `Room_04`-объективу враги в 04; в 02 — 1 патрульная, решение Q-5).
Критерий кадра (камера 66, 2): фон = дальний лес (`RES/Forest.png` + `RES/Mountains.png` или панорама), не заливка; швов грунта не видно; ≥6 групп мелкого декора с тенями; 1–2 гиены читаются на земле, не в воздухе.

**03 Лесная поляна** (84…122, Y=0→1.5, яма 102–108 дно −1.58).
Ассеты: `MS/Tree_Oak.png`, `MS/Tree_Birch.png`, `MS/Tree_FloweringGreen.png`, `MS/Tree_OldHollow.png`, `MS/Prop_Fern.png`, `MS/Prop_Grass.png`, `MS/Prop_Flowers.png`, `MS/Prop_Mushroom.png`, `MS/ForestBush.png`, `SRC/Props/Trees_Set_02.png`, `MS/PitFloor.png`, `MS/Pit_U_Wide_A.png`, `MS/Pit_U_Wide_B.png`, `MS/Pit_Inner.png`, `COIN/Coin_01..08.png`, `PL/Flower_White_01.png`, `MS/Shadow_Soft.png`.
Коллайдеры: `GladeGround_A` 0; `GladePitVisual_Floor` −1.58; ступени `GladeStep_A` 0.75 / `GladeStep_B` 1.25 (one-way); `GladeGround_B` 1.5. Чекпоинт нет. Противники: нет (по плану — в 02/04).
Критерий (камера 103, 3): яма с дном и стенками, не «дыра»; монеты над ямой на дуге; выступ поляны 1.5 читается; фон не пустой; шва грунта нет.

**04 Тренировка** (121.6…160, Y=2; яма 142–149 дно 0.27).
Ассеты: `MS/Platform_Small_A.png`, `MS/Platform_Small_B.png`, `MS/Platform_Small_C.png`, `MS/Platform_Medium_A.png`, `MS/Platform_Wide_A.png`, `MS/Platform_Wide_B.png`, `Assets/Art/Combat/Dummy.png`, `MS/GroundEdge_CliffA..E.png`, `MS/PitFloor.png`, `MS/Barrel_Intact.png`, `MS/Crate_Intact.png`, `MS/CampBanner_Paw.png`, `HY/*` (полный набор), `RES/Forest.png`, `MS/Tree_Fir.png`, `MS/Shadow_Soft.png`.
Коллайдеры: `TrainingGround_A/B` top 2; яма дно 0.27; ступени 3.2/3.5 one-way; манекены (`TrainingGroundDummy_1/2`, top 3.63).
Критерий (камера 140, 4): 2 манекена, 3–4 one-way платформы, яма с дном; 2 гиены живые (не выключены) на земле; фон не пустой.

**05 Старый мост** (160…202, Y=2; мост 2.0/2.6/3.2; под мостом земли нет).
Ассеты: `MS/Bridge_Section_01..03.png`, `MS/Bridge_Long_01.png`, `MS/Bridge_Long_02.png`, `MS/Bridge_Boards_01.png`, `MS/Bridge_Post_01..03.png`, `MS/Bridge_Rope_01.png`, `MS/Bridge_Rope_02.png`, `MS/Bridge_Patch_01..05.png`, `SRC/Bridge/BrokenBridge_Set.png`, `MS/Water_Patch_A..D.png`, `MS/Water_Block.png`, `MS/Water_Wave_Thin.png`, `WS/SplashHit_01..20.png`, `MS/Cliff_Chunk_A..C.png`.
Коллайдеры: `BridgeEntryGround` 2 (160…168), `BridgeExitGround` 2 (192…202); секции моста one-way (`SinkingPlatform` на `Bridge_Section_02`); под 168…192 земли нет — `FallRespawnZone` (`OldBridgeFall`).
Критерий (камера 181, 4): 4 секции моста на столбах, вода/провал под мостом, дальний фон леса, декор не «плывёт» в воде. **Водопад:** есть ли он в 05 — по решению **Q-1a** (референс изображает водопад за мостом); до решения объект не удаляется и не переносится, оценивается только его масштаб (не должен закрывать всю комнату и мост).

**06 Берег озера** (202…238, Y=2→0.1) — чекпоинт 1.
Ассеты: `MS/GroundEdge_SlopeA.png`, `MS/GroundEdge_SlopeB.png`, `MS/Slope_Up.png`, `MS/Slope_Down.png`, `MS/WaterShore_Edge.png`, `MS/Shore_Row_A.png`, `SRC/Water/ShoreTiles_Set.png`, `WS/Shore_01..27.png`, `WS/ShoreEdge_01..03.png`, `WS/Reed_01..03.png`, `WS/Lily_01..03.png`, `WS/RiverRock_01..16.png`, `WS/WaterPlant_01..12.png`, `MS/SteppingStone_01..08.png`, `MS/Checkpoint_Campfire_Lit.png`, `MS/Checkpoint_Campfire_Unlit.png`, `HALO/Halo_Warm_01.png`, `MS/Prop_Sign.png`, `COIN/Coin_01..08.png`, `RES/Lake.png`, `RES/Sky.png`, `RES/Mountains.png`.
Коллайдеры: склон `LakeLedge` 2 → `LakeStep1` 1.4 → `LakeStep2` 0.75 → `LakeBeach` 0.1 (one-way ступени); вода без коллайдера; `FallZone_Lake` (238, −5.2).
Чекпоинт 1 (`Checkpoint_Lake`, 220). Противники: 3 `BeachHyena` (232/234.5/237) — включить.
Критерий (камера 220, 2): береговая линия непрерывна, вода с кромкой и дном (не прямоугольный блок), камыш и кувшинки у воды, чекпоинт-костёр с halo, 3 гиены на земле; контраст героя к воде — подложка берега под ним.

**07 Мелководье** (238…274, Y=0.1→1.0).
Ассеты: `WS/Seabed_01..03.png`, `WS/Underwater_01.png`, `WS/Stone_01..26.png`, `WS/Water_01..22.png`, `WS/ReedRock_01..03.png`, `SRC/Water/Seabed_Set.png`, `SRC/Water/UnderwaterFloor.png`, `SRC/Water/StonePaths_Water_Set.png`, `SRC/Water/WaterRocksPlants_Set.png`, `MS/SteppingStone_01..08.png`, `MS/Water_Patch_A..D.png`.
Коллайдеры: камни-ступени **поднять до top 0.9–1.0** (сейчас −1.5): one-way, шаг ≤2.6 unit по X; вода — декор.
Критерий (камера 256, 3): дно видно сквозь воду, цепочка камней читается как маршрут, вода не обрезана полосой, персонаж не «утоплен».

**08 Островки** (274…316, Y=2…4.5) — гейт 08→09.
Ассеты: `WS/Stone_24..26.png`, `WS/Stone_08..12.png`, `SRC/Platforms/FloatingPlatform_Set.png`, `MS/SteppingStone_01..08.png`, `MS/Platform_Wide_A.png`, `MS/Platform_Wide_B.png`, `COIN/Coin_01..08.png`, `WS/WaterPlant_13..28.png`, `WS/RiverRock_01..16.png`, `WS/Lily_01..03.png`, `RES/Lake.png`.
Коллайдеры: острова **поднять до top 2.0 / 3.0 / 4.5** (сейчас −0.77/−1.12/−1.62); прыжок между островами ≤ 5 unit по X при разнице Y ≤ 2.
Противники: 2 гиены на островах (по плану этапа 2).
Критерий (камера 295, 3): цепочка островов читается, монеты над прыжками, вода с кромкой, гиены стоят на камне (не в воде).

**09 Переправа** (316…352, Y≈5) — гейт 08→09 в конце.
Ассеты: `SRC/Platforms/WoodDock_Set_01.png`, `SRC/Platforms/WoodDock_Set_02.png`, `SRC/Water/StonePaths_Water_Set.png`, `WS/Stone_13..23.png`, `MS/Bridge_Section_01..03.png`, `MS/Water_Patch_A..D.png`, `MS/Water_Block.png`, `WS/SplashHit_01..20.png`.
Коллайдеры: доки one-way top ~5 (сейчас −0.77/−0.32); `SinkingPlatform` для одной секции (обрушение); `Z2Fix_FallZone_Water` — зона возврата.
Критерий (камера 334, 3): доки на одной линии, прыжки честные (≤5 unit), вода под ними, никаких «висящих» досок; щука — по решению Q-6.

**10 Водопад** (352…390, Y=0→8) — вертикальная комната.
Ассеты: `MS/Waterfall_Column.png`, `MS/Waterfall_A.png`, `SRC/Water/Waterfall_Column.png`, `WS/Fall_01..04.png`, `WS/Cascade_1_01..06.png`, `WS/Cascade_2_01..06.png`, `WS/Cascade_3_01..06.png`, `WS/Mist_01..27.png`, `SRC/VFX/WaterSplash_Set_01.png`, `SRC/VFX/WaterSplash_Set_02.png`, `SRC/VFX/WaterSplash_Hit.png`, `SRC/Props/MossyCliffs_Set.png`, `WS/Stone_01..26.png`.
Коллайдеры: блок-аут подъёма уже есть (`FallBase` 2.77 → `Ascend_1` 3.53 → `Ascend_2` 4.74 → `Ascend_3` 5.68 → `FallTop` 6.01) — переделать под цель **до 8.0** и на one-way. **Водопад:** присутствие объекта в комнате 10 обязательно по утверждённой спецификации; наличие отдельного водопада в комнате 05 и порядок работ (перенести / поставить второй / оставить как есть) — по решению **Q-1a**, до него ничего не переносим.
Критерий (камера 371, 5): виден водопад сверху вниз, ярусы подъёма читаются, туман/брызги у подножия, камера поднимается по Y; наверху стык с комнатой 11 без уступа 2 unit (D-11). Оценка кадра 05 зависит от Q-1a.

**11 Вход в лес** (390…430, Y=8→6) — чекпоинт 2, смена панорамы.
Ассеты: `RES/Forest.png`, `MS/ForestTree_Large.png`, `MS/ForestTree_Mossy.png`, `SRC/Props/ForestTree_Large_01.png`, `SRC/Props/ForestTree_Mossy.png`, `SRC/Props/Trees_Set_02.png`, `MS/ForestBush.png`, `MS/ForestBush_Fixed.png`, `MS/Tree_Fir.png`, `MS/Tree_OldHollow.png`, `MS/Checkpoint_Campfire_Lit.png`, `MS/Checkpoint_Campfire_Unlit.png`, `SRC/UI/RoomTitle_Ribbon.png`, `HALO/Halo_Warm_01.png`, `MS/Shadow_Soft.png`.
Коллайдеры: `Z3_EntryLedge` top 8 → ступени 7.35/6.7/6.1 → `Z3_ForestFloor` 6 (one-way ступени).
Чекпоинт 2 (414). Противники: нет.
Критерий (камера 410, 9): панорама тёмного леса на весь кадр (не заливка), чекпоинт читается светом, ступени вниз читаются, декор ≥6 групп, герой контрастен (≥3:1).

**12 Засада гиен** (430…470, Y=6).
Ассеты: `HY/*` (полный набор), `MS/ForestBush_Fixed.png`, `MS/Tree_Fir.png`, `MS/Tree_OldHollow.png`, `MS/ForestTree_Large.png`, `SRC/Props/ForestBush_Foreground_Fixed.png`, `MS/Shadow_Soft.png`, `COIN/Coin_01..08.png`.
Коллайдеры: `Z3_AmbushFloor` top 6, `Z3_AmbushHill` 6.5; гейт `Z3_Gate_Ambush` (463).
Противники: 3 гиены (432/446/458) — включить, гейт закрывает проход до победы.
Критерий (камера 450, 8): густой лес (полог, ≥4 крупных ствола), 3 гиены читаются, кусты не закрывают героя, гейт виден; фон не пустой.

**13 Лесная арена** (470…506, Y=6) — гейт 12→13 и 13→14.
Ассеты: `RES/ArenaFence.png`, `MS/Bridge_Post_01..03.png`, `SRC/Structures/WoodStructures_Set.png`, `SRC/UI/RoomTitle_Ribbon.png`, `HY/*`, `COIN/Coin_01..08.png`, `SRC/Props/Trees_Set_02.png`.
Коллайдеры: `Z3_ArenaFloor` top 6 (464…508); ограда по периметру; гейты `Z3_Gate_Arena` (507).
Противники: 4 гиены (474/480/486/496) + волна (`EncounterController` «Лесная арена»).
Критерий (камера 488, 8): ограда арены слева и справа, 4 гиены, земля без разрыва ступенькой (D-08), фон леса; пустого фона нет.

**14 Стоянка** (506…540, Y=6) — чекпоинт-награда.
Ассеты: `RES/CampWorld.png`, `MS/CampTent_Beige.png`, `MS/Campfire_Flame_01..06.png`, `MS/Checkpoint_Campfire_Lit.png`, `SRC/Props/CampProps_Set_02.png`, `SRC/Interactables/Campfire_Set.png`, `MS/Reward_Acorn_01..06.png`, `HALO/Halo_Warm_01.png`, `MS/Tree_Oak.png`, `MS/Shadow_Soft.png`.
Коллайдеры: `Z3_CampFloor` top 6 (506…540).
Критерий (камера 523, 8): палатка, костёр с halo, награда (жёлудь), дерево; фон панорамы лагеря (тёплый), не заливка; центр кадра свободен.

**15 Опасная тропа** (540…580, Y=6) — риск, 2 усиленные гиены.
Ассеты: `MS/Cliff_Chunk_A..C.png`, `MS/Cliff_Small_A.png`, `MS/Cliff_Small_B.png`, `MS/GroundEdge_CliffA..E.png`, `SRC/Platforms/FloatingPlatform_Set.png`, `SRC/VFX/TrapDebris.png`, `HAZ/Trap_Spikes_Up.png`, `HAZ/Trap_Spikes_Down.png`, `HY/*`, `COIN/Coin_01..08.png`.
Коллайдеры: `Z3_Path_1/2/3` top 6; обрывы с `FallRespawnZone` (`Z3_Fall_Pit_1` 551, `Z3_Fall_Pit_2` 565); обрушающиеся платформы (`SinkingPlatform`) на переходах.
Противники: 2 гиены (556/572).
**Блокер:** шипы `HAZ/Trap_Spikes_Up.png` по вердикту ART_DIRECTION П.2 **в текущем виде не ставить** (контраст 1.71:1). До доработки — обрыв + падение вместо шипов.
Критерий (камера 560, 5): обрывы читаются до прыжка, «столбы» грунта не висят в воздухе (D-08), платформы-переходы видны, 2 гиены, шипы — только после приёмки арта.

**16 Преддверие арены** (580…610, Y=6→0) — чекпоинт 16.
Ассеты: `RES/ArenaFence.png`, `SRC/Structures/WoodStructures_Set.png`, `MS/Checkpoint_Campfire_Lit.png`, `MS/Prop_Sign.png`, `SRC/UI/RoomTitle_Ribbon.png`, `HALO/Halo_Warm_01.png`, `RES/Boss.png` (фон арены за воротами).
Коллайдеры: `Z3_GateLedge` 6 → ступени 4.5/3.0/1.5 → `Z3_ArenaApproach` 0 (one-way).
Чекпоинт (`Checkpoint_Преддверие арены`, 604).
Критерий (камера 595, 4): за воротами виден фон арены (**не белая заливка**, D-06), ступени вниз читаются, чекпоинт виден, ворота не перекрывают героя.

**17 Арена босса** (610…696, Y=0) — бой, HP 140.
Ассеты: `RES/ArenaFence.png`, `RES/Boss.png`, `BOSS/Phases/Phase1/{Idle,Run,Attack,Hit,Jump}/*.png`, `BOSS/Phases/Phase2/*`, `BOSS/Phases/Phase3/*` (+`Death`, `SuperAttack`), `BOSS/Frames/HyenaBoss_Attack_01..06.png`, `BOSS/Frames/HyenaBoss_Idle_01..06.png`, `BOSS/Frames/HyenaBoss_Run_01..06.png`, `BOSS/Frames/HyenaBoss_Hurt_01..06.png`, `BOSS/Frames/HyenaBoss_Death_01..06.png`, `SRC/UI/BossHealth_Frame.png`, `SRC/VFX/BossSlam_Telegraph.png`, `SRC/VFX/LandingDust.png`, `MS/CampBanner_Paw.png`, `MS/Cliff_Chunk_A..C.png`, `MS/Prop_Rock.png`.
Коллайдеры: `Z3_BossFloor` top 0; ограда по периметру 610…696; ворота `Z3_Gate_BossEntry` (611) закрываются на бой.
Противники: **босс** (сейчас отсутствует, D-13) — `HyenaBossController` + `BossHealthBar`.
Критерий (камера 650, 2): арена с оградами и знамёнами, босс в центре, HP-фрейм на экране, телеграф удара; фон тёмный (зона IV), босс отделён от пола светом/тенью (ART_DIRECTION §5: контраст 2.52:1 — недостаточно).
**Блокер:** смерть босса = кадры удара (П.7) — без перерисовки не проходит приёмку.

**18 Выход** (696…748, Y=0) — финиш и экран итогов.
Ассеты: `RES/FinishGate.png`, `MS/CampBanner_Paw.png`, `SRC/UI/RoomTitle_Ribbon.png`, `RES/Boss.png` (фон), `SRC/VFX/LandingDust.png`.
Коллайдеры: `Z3_FinishFloor` top 0; финишный триггер (один, D-03).
Критерий (камера 722, 2): земля есть (сейчас кадр пустой), финишные ворота, знамёна, читаемый переход к экрану итогов; фон не пустой.

---

## 4. Этапы сборки

Порядок: Э1 → Э2 → Э3 → Э4 → Э5. Внутри этапа комнаты делаются по одной, каждая — своим кадром и своим визуальным ревью. Параллелить можно только непересекающиеся файлы (§4.6).

### Э1. Фиксация Зоны I (комнаты 01–05) — «эталон не ломаем»

- **Цель:** подтвердить, что эталон жив, и снять известные визуальные дефекты 02–05 без единого касания коллайдеров.
- **Работы:** (1) прогнать `Tools/Hamster/Проверить эталон Зоны I` → PASS; (2) снять 5 кадров теми же камерами (−20/3, 66/2, 103/3, 140/4, 181/4, ortho 10); (3) D-07/D-08/D-15: растянуть панораму и параллакс на всю зону I (или поставить `RES/Forest.png` как `Far`), чередовать тайлы земли и перекрывать стыки (`MS/Ground_Seam_Patch.png` + `MS/GroundEdge_GrassStrip_A.png` / `MS/GroundEdge_GrassStrip_B.png` как оверлей); (4) водопад в комнате 05 — **ничего не делать до решения Q-1a** (ни переноса, ни удаления); если Game Director выберет «только 10» — это отдельная работа в Э2.
- **Зависимости:** решение Art Director по П.4 (стрип кромки — только как оверлей) и по правке вида эталона (эталон фиксирует коллайдеры/стойку/прыжки; смена фона — визуальное изменение, требует его вердикта).
- **Write scope:** `Assets/Scenes/Level01_Full.unity` (только визуальные объекты 02–05; коллайдеры `CampGround`, `PathGround_02`, `GladeGround_A/B`, `GladeStep_A/B`, `TrainingGround_A/B`, `TrainingStep_A/B`, `BridgeEntryGround`, `BridgeExitGround`, ямы — **не трогать**), `Docs/LEVEL_SPECIFICATIONS.md`.
- **Доказательства, которые потребует Tech Lead:** 5 PNG «после»; `studio_visual_review` по каждой (iterations ≥ 2); PASS-лог эталона; PlayMode 3/3 XML; повторный кадр из запущенного exe.
- **Критерий приёмки этапа:** эталон PASS; кадры 01–05 без пустого фона; швов грунта не видно; ни один коллайдер не изменён (сверка с `Docs/Reference/LEVEL_1_COLLIDER_BASELINE_REFERENCE.txt`).

### Э2. Зона II «Озеро» (комнаты 06–10)

- **Цель:** озеро — самое светлое место уровня; проходимая цепочка камней и доков; водопад в комнате 10.
- **Работы:** (1) вода как система: полосы `WS/Water_01..22`, кромка `MS/WaterShore_Edge.png` + `WS/Shore_*`, дно `WS/Seabed_01..03` + `SRC/Water/UnderwaterFloor.png`, волна `MS/Water_Wave_Thin.png`; убрать растянутый `MS/WaterDeep.png` (D-09); (2) панорама зоны: `RES/Lake.png` + `RES/Sky.png` + `RES/Mountains.png` с параллаксом по всей зоне (D-07/D-15); (3) поднять камни 07, острова 08 и доки 09 до целевых высот (D-10, Q-2); (4) собрать подъём 10 до Y=8 и, **по решению Q-1a**, обеспечить водопад в комнате 10 (вариант «только 10» — сюда же перенос из 05), снять уступ 10→11 (D-11); (5) включить `BeachHyena_1..3`, привязать `EncounterController` «Берег»; (6) чекпоинт 06 (`Checkpoint_Lake`) и чекпоинт 10 (`Checkpoint_Переправа` — подтвердить или убрать, Q-4).
- **Зависимости:** ART_DIRECTION §4 (вода не прямоугольными блоками) — правила уже есть; вердикт Art Director по палитре зоны II (`#0C9CCC`/`#24B4E4`) — есть в §2.2.
- **Write scope:** та же сцена, объекты `Z2*`, `Lake*`, `Island_*`, `Stone_*`, `StepStone_*`, `Bridge_*` (в зоне II), `BeachHyena_*`, `Room_06..10_*`; `.meta` не трогать.
- **Доказательства:** 5 PNG; 2 итерации на каждую комнату (10 кадров минимум); `read_image` + `studio_visual_review`; PlayMode-тест проходимости (падение в воду → чекпоинт 06; подъём водопада); `studio_evidence` на каждый кадр.
- **Критерий приёмки этапа:** 06–10 без пустого фона; вода с кромкой и дном на всех 5 кадрах; цепочка 07→08→09 проходима (PlayMode: позиции игрока в логе доходят от 202 до 390); водопад в 10 виден; кадр 05 оценивается по решению Q-1a; на границе 390 нет уступа > 1 unit.

### Э3. Зона III «Густой лес» (комнаты 11–16)

- **Цель:** плотный тёмный лес, засада, арена, стоянка, опасная тропа, ворота; три боевых гейта.
- **Работы:** (1) панорама `RES/Forest.png` + дальний лес `MS/ForestTree_Large/Mossy` + `SRC/Props/Trees_Set_02` по всей зоне (D-07); (2) плотность крупного декора 1–2 на 20 unit, полог в 12–13; (3) включить 3 гиен 12 и 4 гиен 13 с гейтами `Z3_Gate_Ambush`/`Z3_Gate_Arena` (`EncounterController`); (4) стоянка 14: палатка, костёр, награда, halo; (5) тропа 15: обрывы + `SinkingPlatform`, шипы только после приёмки арта; (6) ворота 16: фон `RES/Boss.png` за проёмами (D-06); (7) чекпоинты 11 и 16; (8) один тайл земли на комнату (D-08).
- **Зависимости:** арт-блокеры П.1 (Idle гиены) и П.2 (шипы) — от Art Director/2D Artist; без них комнаты 12/13/15 идут с явной записью в `BUG_TRACKER`.
- **Write scope:** объекты `Z3_*` (кроме `Z3_BossFloor`, `Z3_FinishFloor`), `Encounter_*`, `Room_11..16_*`.
- **Доказательства:** 6 PNG; 2 итерации; PlayMode-тест гейтов (проход 12→13 закрыт до победы); лог `EncounterController`; `studio_visual_review`.
- **Критерий приёмки этапа:** в 11–16 нет пустого фона; гейты работают; 3+4+2 гиены живы и читаются; стоянка с наградой; на кадре 16 нет белой заливки; плотность декора в пределах §3.1 п.5.

### Э4. Зона IV «Финал» (комнаты 17–18)

- **Цель:** арена босса и выход; самое тёмное и контрастное место уровня.
- **Работы:** (1) **решение Q-1** (длина): при варианте «748» — расширить 17 до 610…696 и 18 до 696…748, переставить `Z3_FinishFloor`, `Z3_FinishGate`, финишный триггер, `ZoneOneEndBoundary`; (2) спавн босса `Z3_BossSpawn` → объект с `HyenaBossController`, `Health 140`, `BossHealthBar`; (3) ограда арены по периметру + знамёна; (4) земля 18 (сейчас пустой кадр); (5) один финишный триггер (D-03), `Room_18_Trigger` на границу 696 (D-02); (6) фон `RES/Boss.png` + `ArenaFence.png`.
- **Зависимости:** Q-1; перерисовка смерти босса (П.7); UI `BossHealth_Frame` (сейчас Canvas в сцене нет — D-14).
- **Write scope:** `Z3_BossFloor`, `Z3_FinishFloor`, `Z3_BossSpawn`, `Z3_Gate_BossEntry/Exit`, `Z3_FinishGate`, `FinishTrigger`/`ZoneOneEndTrigger`, `Room_17/18_*`, `LevelFlow`.
- **Доказательства:** 2 PNG (17, 18); 2 итерации; PlayMode-тест боя (HP босса убывает, фазы переключаются); лог `BossHealthBar`; кадр из exe.
- **Критерий приёмки этапа:** арена с оградами и боссом; HP-фрейм; фон не пустой; финиш читается; длина уровня соответствует принятому решению Q-1.

### Э5. Интеграция уровня

- **Цель:** уровень как целое: переходы, камера, чекпоинты, сохранение, финиш.
- **Работы:** (1) `BackTrigger` для 10–18 (D-01); (2) `RoomDefinition` 08–18: привести X к принятому решению (сетка сцены или референс) и `surfaceY` (07: 0.6 → 1.0; 10: 5 → 8; 17/18 — по Q-1); (3) камера: единая модель — сейчас 01–05 фиксированная (`cameraBounds` шириной 0.4 unit), 06–18 свободная по всей комнате (Q-3); (4) чекпоинты: 06/11/16 + после босса; проверить сохранение/восстановление (`GameProgress`), миграцию сейвов; (5) один финиш-триггер; (6) `ZoneFadeLayer` и заголовки комнат (`RoomTitle_Ribbon`), HP босса; (7) прогон уровня целиком: 18 кадров + PlayMode проходимости.
- **Зависимости:** Э1–Э4 закрыты; Q-1…Q-6 решены.
- **Write scope:** триггеры `Room_*`, `LevelFlow`, `Assets/Level/Rooms/**` (по отдельному согласованию — это данные, не сцена).
- **Доказательства:** PASS эталона; 18 PNG «после»; `studio_playmode_test` (полный проход); `studio_runtime_run` (кадр из exe); `studio_evidence` на всё; `BETA`-сборка с путём к exe.
- **Критерий приёмки этапа:** 18 комнат сходятся по X/Y; падение в воду/яму возвращает к последнему чекпоинту; камера не уезжает под землю; финиш срабатывает один раз; все 18 кадров без пустого фона и без швов.

### 4.6. Матрица записи (кто какие файлы трогает)

| Этап | Сцена | Данные комнат | Документы |
| --- | --- | --- | --- |
| Э1 | `Level01_Full.unity` (02–05, визуал) | — | `LEVEL_SPECIFICATIONS.md` |
| Э2 | `Z2*`, `Lake*`, `Island_*`, `Stone_*`, `BeachHyena_*` | — | `LEVEL_SPECIFICATIONS.md`, `BUG_TRACKER.md` (через QA) |
| Э3 | `Z3_*` кроме 17–18, `Encounter_*` | — | там же |
| Э4 | `Z3_Boss*`, `Z3_Finish*`, `Room_17/18_*` | — | там же |
| Э5 | `Room_*` триггеры, `LevelFlow` | `Assets/Level/Rooms/**` | `LEVEL_SPECIFICATIONS.md`, `TASK_BOARD.md` |

Пересечение с 2D Artist (ассеты) и Animation & VFX (VFX-объекты) — только через новые файлы в отдельных папках; правки одной сцены двумя исполнителями запрещены.

---

## 5. Решения, которые нужны от Game Director (блокируют этапы)

| ID | Вопрос | Факт | Варианты | Что блокирует |
| ---: | --- | --- | --- | --- |
| **Q-1** | Длина уровня: 748 или 696? | сцена кончается на 696 (`ZoneOneEndBoundary` 699), референс — 748; зона IV короче на 52 unit | (а) расширить IV до 748 (17: 610–696, 18: 696–748); (б) принять 696 и поправить `REFERENCE_ANALYSIS` §2 | Э4, Э5 |
| **Q-1a** | **Водопад: где он должен быть — 05, 10 или в обеих комнатах?** | ФАКТ референса: водопад изображён **и за мостом (комната 05)** — виден в панораме X≈190–215 и в миниатюре «05 Старый мост», — **и в комнате 10** (миниатюра «10 Водопад», панорама X≈352–390). ФАКТ сцены: объект `Z2_Waterfall` (`WS/Fall_01.png`, scale 6.17×5.32) стоит на x=179.67 в комнате 05, рядом каскады 170.8–183.9 и туман 180.8; в комнате 10 водопада нет. Требование утверждённой спецификации: водопад в 10 обязателен; про 05 прямого запрета нет | (а) **только 10** — водопад из 05 переносится в 10 (комната 05 остаётся без водопада, референс в этой части не повторяется); (б) **в 05 и 10** — как на референсе: существующий объект в 05 остаётся (масштаб уменьшить, чтобы не закрывал мост), в 10 ставится второй; (в) **водопад в 05 — ошибка** — объект переносится в 10 без «второго» водопада и без правок референса | Э1 (кадр 05), Э2 (кадр 10), Э5 |
| **Q-2** | Высота островов/камней зоны II | цель 2…4.5, факт −0.77…−1.62 | (а) поднять до цели (7–8 объектов, ~4 unit вверх); (б) опустить цель до факта и править план зон | Э2 |
| **Q-3** | Модель камеры | 01–05 фиксированная (ширина 0.4 unit), 06–18 свободная на всю комнату | (а) единая свободная с границами комнаты; (б) как есть | Э5 |
| **Q-4** | Чекпоинт «Переправа» (354) | есть в сцене, нет в `REFERENCE_ANALYSIS` §6 | (а) оставить; (б) убрать | Э2, Э5 |
| **Q-5** | Враги в комнатах 02 и 08 | референс: гиены в 02, 04, 12, 13; в сцене включены только «засада/арена/тропа» | сколько гиен и где | Э1, Э2 |
| **Q-6** | Щука (`Pike_CrossingGap`) | в сцене есть, в референсе нет | (а) оставить в 09; (б) убрать; (в) перенести | Э2 |

---

## 6. Риски

| Риск | Почему реален | Мера |
| --- | --- | --- |
| Сломать эталон Зоны I | эталон фиксирует коллайдеры, стойку, прыжки; правки визуала тянут за собой коллайдеры | эталонный PASS до и после каждого шага Э1; сверка с baseline-файлом коллайдеров |
| Вода ≠ коллайдеры | вода без коллайдеров; легко добиться «пустоты» под видимой опорой | коллайдеры только земля/камень/док; проверка прыжков в PlayMode, не «по расчёту» |
| Подъём водопада | вертикальная камера + ярусы; ошибка = непроходимый уровень | сначала коллайдеры подъёма, потом декор; PlayMode проходимости |
| Гейты и кооп | гейт открывается только когда мертвы все гиены и оба игрока в строю | тест гейтов в PlayMode на двоих |
| Плотность декора vs читаемость | плотный лес зоны III закрывает героя | правило: центр ±4 unit свободен; контраст ≥3:1 |
| Порча ассетов `.meta` | PPU/pivot не трогаются, иначе поедет вся сцена | `.meta` вне write scope всех этапов |
| Unity один | batch-рендер и PlayMode в один момент | очередь через Tech Lead, по одному прогону |

---

## 7. Чего не хватает для старта сборки (прямой список)

1. ~~**`studio_visual_spec(level:"Level01")` = approved** — отсутствует.~~ **СНЯТО (T-0021):** спецификация утверждена 2026-11-24T08:28:05Z (`ev-mwufmqy5-don3oe`), роль-гейт G3 закрыт.
2. **Прямое согласование Game Director** на старт сборки (G4).
3. **Решения Q-1, Q-1a … Q-6** (§5) — от них зависят длина уровня, место водопада, высота зоны II и чекпоинты.
4. **Арт-блокеры:** Idle гиены (отклонён, ART_DIRECTION П.1), шипы (контраст 1.71:1, П.2), стрип кромки (доработать, П.4), смерть босса = кадры удара (П.7). Комнаты 02, 04, 12, 15, 17 без них не получат VISUAL VERIFIED.
5. **Sorting Layer `Foreground`** отсутствует — решение Tech Lead + Game Director; до этого передний план на `Props/20+`.
6. **UI-слой отсутствует в сцене** (Canvas = 0): заголовки комнат, HP босса, экран итогов рисуются `OnGUI` в `LevelFlowController`; для комнат 13, 17, 18 нужен нормальный UI — задача Gameplay Programmer / Animation & VFX.
7. **VFX отсутствует** (ParticleSystem = 0): брызги, туман, телеграф удара, пыль приземления — не собраны.
8. **Босс отсутствует** в сцене (D-13) — нужен объект, `HyenaBossController`, `Health 140`, `BossHealthBar`.
9. **Панорамы `RES/Lake.png` и `RES/Boss.png` в сцене не используются** (ФАКТ: в списке 106 уникальных спрайтов сцены их нет) — зоны II и IV визуально пустые.
10. ~~**`ASSET_CATALOG` не пересканирован** после 23 новых PNG (1175 → 1198)~~ — **СНЯТО (T-0022, BUG-014):** каталог пересканирован 2026-11-24T08:18:34Z — **1198** изображений, **92** папки, **24** группы дублей по sha256 (**1174** уникальных хеша), ошибок чтения 0; доказательство `ev-mwufar3y-00wv3h`, актуальные числа — в шапке `Docs/ASSET_CATALOG.md`. Прежняя формулировка была верна до скана. **Состояние `.meta` от T-0014 (ФАКТ, T-0021):** Tech Lead откатил правки `.meta` к HEAD — **15 файлов** (уточнение количества от QA T-0019: 15, не 16); `git status --porcelain -- '*.meta'` по отслеживаемым файлам пуст (единственная запись — неотслеживаемый `Assets/UI.meta`), рабочее дерево чистое, значения восстановлены к исходным: `Hyena_Idle_01.png.meta` = `alignment: 9`, `spritePixelsToUnits: 130`, `spritePivot: (0.5, 0)`, `textureCompression: 0`. Это **закрытое состояние**, а не открытое изменение.

---

## 8. Что проверено и чем (сводка доказательств этого документа)

| Проверка | Инструмент | Результат |
| --- | --- | --- |
| Состав сцены (объекты, позиции, компоненты, active) | разбор YAML скриптом (2230 документов) | §2.1–2.6 |
| 18 кадров «до» | `read_image` по всем 18 PNG | §2.7 |
| Отсутствие PS/Canvas/Tilemap | YAML (классы 198/199/223/222/183/240 = 0) + `capture-result.json` | ФАКТ |
| Мастер-сетка комнат | 18 `RoomDefinition` + `LevelFlow.roomDefinitions` в YAML | §2.2, §3.2 |
| Верх поверхностей | `pos.y + offset.y + size.y/2` по `BoxCollider2D` | §2.5 |
| Существование всех путей ассетов §3.3 | `Test-Path` по расшифрованным алиасам (см. §0.3) | лог проверки — в отчёте T-0017 |
| Водопад: место | YAML `Z2_Waterfall x=179.67` + кадры 05 и 10 + сам референс (`read_image`: миниатюры «05 Старый мост» и «10 Водопад», панорама X≈190–215 и 352–390) | конфликт, не решён — Q-1a |
| Пересчёт противников | YAML: 3+3+4+2 объекта с `Hyena` в имени = **12**, все `m_IsActive: 0`; щука `Pike_CrossingGap` активна, Ground/15 | §2.6 |
| Состояние `.meta` после T-0014 | `git status --porcelain -- '*.meta'` + чтение `Hyena_Idle_01.png.meta` | откат к HEAD, 15 файлов, дерево чистое |
| Гейты старта | `studio_visual_spec action=check` | **G3 СНЯТ** — approved 2026-11-24T08:28:05.741Z (`ev-mwufmqy5-don3oe`) |

**Что НЕ проверено (честно):** проходимость, прыжки, застревания, работа гейтов, камера в движении, сохранение/восстановление чекпоинтов, производительность. Всё это требует PlayMode/рантайма — то есть **Unity и очередь Tech Lead**; ни один из этих пунктов этим документом не заявлен как рабочий.

---

## 9. Доказательства

| Что | Путь |
| --- | --- |
| 18 кадров «до» | `C:\Users\Алексей\.dsh\unity-dev-team\captures\editor\2026-11-24T08-18-15-415Z\` (01…18 PNG, `capture-result.json`, `capture.log`), запись `ev-mwufaetz-68z7u6` |
| Сцена | `Assets/Scenes/Level01_Full.unity` (1 968 304 байт) |
| Мастер-сетка | `Assets/Level/Rooms/Zone1|Zone2|Zone3/Room_01..18.asset` |
| Референс | `Docs/Reference/Level01_Lesnoe_Ozero_Infographic.png` (2172×724) |
| Разбор референса | `Docs/REFERENCE_ANALYSIS.md` |
| Эталон Зоны I | `Docs/LEVEL_1_ZONE1_REFERENCE.md`, `Docs/Reference/LEVEL_1_COLLIDER_BASELINE_REFERENCE.txt` |
| Правила визуала | `Docs/ART_DIRECTION.md` (ревизия T-0016) |
| Пробелы библиотеки и вердикт по T-0014 | `Docs/ASSET_GAPS_ZONES_II_IV.md` |
| Утверждённая визуальная спецификация | `studio_visual_spec(Level01)` approved 2026-11-24T08:28:05.741Z, `ev-mwufmqy5-don3oe`; текст — раздел «Визуальная спецификация: Level01 — АКТУАЛЬНАЯ» в `Docs/LEVEL_SPECIFICATIONS.md` |
| Пересчёт и проверки QA по этому плану (T-0019 / T-0021) | 12 гиен вместо 11, 15 `.meta` вместо 16, формулировка по щуке, палатки 3+1 — приняты как уточнения QA |
| Этот план | `Docs/LEVEL1_ASSEMBLY_PLAN.md` |
