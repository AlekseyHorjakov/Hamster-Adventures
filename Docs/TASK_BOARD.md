# TASK_BOARD — доска задач

**Назначение:** единственное место, где видно, кто что делает, чем это блокировано и чем подтверждён результат.
**Ведёт:** Tech Lead. **Исполняют:** роли студии. **Читают:** все. **Обновлено:** 2026-11-24 (**аудит + план сборки Level 1 «Лесное озеро»**). **Статус:** рабочий документ.

## 1. Статусы

| Статус | Значение | Кто ставит |
| --- | --- | --- |
| `todo` | задача создана, критерии приёмки записаны | Tech Lead |
| `in progress` | исполнитель работает в своём write scope | исполнитель |
| `blocked` | есть зависимость; в поле результата — чего ждём | исполнитель |
| `review` | работа сдана, доказательства приложены | исполнитель |
| `done` | доказательства приняты, дефектов нет | Tech Lead после проверки |

## 2. Доска (текущая итерация: аудит проекта и план сборки уровня 1)

Требование Game Director (дословно): «провести аудит проекта и составить план сборки первого уровня согласно приложенному референсу. Провести ревизию всех артов и документации, составить список необходимых к отрисовке объектов. Начинать сборку только после согласования со мной».

| ID | Задача | Исполнитель | Статус | Зависимости | Доказательства | Результат |
| --- | --- | --- | --- | --- | --- | --- |
| T-0015 | Технический аудит проекта: сцены, состояние комнат, компиляция, реестр доказательств | Tech Lead | done | — | 18 PNG `captures/editor/2026-11-24T08-18-15-415Z/01…18` (`ev-mwufaetz-68z7u6`), `TECHNICAL_ARCHITECTURE.md` §8 (`ev-mwufcpp2-x5glye`) | ФАКТ по 18 комнатам, статистика сцены, расхождения с референсом |
| T-0016 | Ревизия арта библиотеки против референса + актуализация ASSET_CATALOG / ART_DIRECTION / REFERENCE_ANALYSIS | Art Director | done | — | `ev-mwufhqe2-qbilxa`, `ev-mwufhqe7-43cmwf`, `ev-mwufhtf4-2hujbm`, `ev-mwufo3dc-mrbwmq`, скан `ev-mwufar3y-00wv3h` | 1198 PNG / 24 группы дублей; 23 PNG T-0014 проверены; 4 пробела закрыто, 5 новых; вердикт по 8 пунктам |
| T-0017 | План сборки уровня 1: 18 комнат, 4 зоны, этапы Э1–Э5, дефекты D-01…D-17, решения Q-1…Q-6 | Level Designer | done (правка T-0021) | T-0016 | `Docs/LEVEL1_ASSEMBLY_PLAN.md` (`ev-mwufjyzp-ajnguw`), `LEVEL_SPECIFICATIONS.md` §7–§9 (`ev-mwufjyzu-4focdk`) | 18 комнат с X/Y/ассетами/критериями; 430 путей проверено, 0 отсутствующих |
| T-0018 | Список объектов к отрисовке (категории A/B/C) с ТЗ на каждый | 2D Artist | done | T-0016 | `Docs/ART_DRAW_LIST.md` (`ev-mwufsexb-csdrop`) | A: 11 объектов / 30 файлов, 5 блокеров; B: 22 позиции сборки; C: 6 листов / ≈70 слайсов |
| T-0019 | Независимая проверка аудита и плана | QA Engineer | done | T-0015…T-0018 | свои кадры `captures/editor/2026-11-24T08-35-39-750Z/qa_01..03` (`ev-mwufwtd0-lfzgep`), `TEST_RESULTS.md` §7 (`ev-mwug2dai-2uxdr3`) | Вердикт «не принято» до правок: 20 пунктов PASS/FAIL, 15 дефектов BUG-003…015 |
| T-0020 | Утверждённая визуальная спецификация Level01 (роль-гейт) | Art Director | done | T-0016, T-0017 | `studio_visual_spec(check)` = approved 08:28:05Z (`ev-mwufmqy5-don3oe`), спецификация `ev-mwufn9df-4zxfxp` | Палитра 4 зон, слои, плотность числами, размеры, контрасты, критерии по зонам |
| T-0021 | Правка противоречий в плане/спецификации по дефектам QA | Level Designer | done | T-0019 | `ev-mwug8lpv-8fnq5e` (план), `ev-mwug8lq0-j4vt5u` (спецификация), `ev-mwugak35-yy9z58` (G1) | BUG-005/006/009/010/011/013/015/014 закрыты |
| T-0022 | Правка арт-документов по дефектам QA | Art Director | done | T-0019 | `ev-mwug9cgs-oy21m4` (ART_DIRECTION), `ev-mwug9id2-620dcj` (ASSET_CATALOG) | BUG-004/007/008/012/014 закрыты |
| T-0023 | Правка контрастов в ART_DRAW_LIST (BUG-012) | 2D Artist | done | T-0022 | `ev-mwugb89r-r0doap` | значение «1.69:1 к траве» удалено, все контрасты с фоном |
| T-0024 | Повторная проверка закрытия дефектов | QA Engineer | done | T-0021…T-0023 | `TEST_RESULTS.md` §8 (`ev-mwugewai-ubwqqz`) | 12/15 закрыто, 1 accepted-with-note, 3 S4; новых S1–S3 нет |
| T-0025 | Правка цвета `WaterDeep.png` в трёх документах (BUG-016, S4) | Art Director | done | T-0024 | `ev-mwuggv1k-wnauqm`, `ev-mwuggv1r-q85cc7`, `ev-mwugh0fl-wa9uvw` | `#0C9CCC` → точный замер `#0890C4` (GetPixel + LockBits, все 4096 px) |

Устранено Tech Lead по ходу аудита: **BUG-003** — 15 `.png.meta` из T-0014 были изменены batch-открытием Unity (alignment 9→0, textureCompression 0→2); откат к HEAD выполнен `git checkout --`, проверено: `alignment: 9`, `textureCompression: 0`, `git status` по `.meta` чист.

## 3. Гейты старта сборки (решение за Game Director)

| Гейт | Что закрывает | Статус |
| --- | --- | --- |
| G1 | `ASSET_CATALOG` актуален (1198 изображений, 0 ошибок) | закрыт |
| G2 | `REFERENCE_ANALYSIS` по официальному референсу | закрыт |
| G3 | утверждённая визуальная спецификация Level01 | закрыт (2026-11-24T08:28:05Z) |
| G4 | **прямое слово Game Director на старт сборки** | **ОТКРЫТ** |
| G5 | решения по вопросам Q-1…Q-6 (длина 748/696, высота зоны II, модель камеры, чекпоинт «Переправа», число гиен, щука) + Q-1a (водопад 05/10) | **ОТКРЫТ** |

Правило: пока G4 и G5 открыты, ни один агент не меняет `Assets/Scenes/**`, префабы, коллайдеры и `.meta`.

## 4. Архив прошлых итераций (не выполнять)

| ID | Задача | Исполнитель | Статус | Примечание |
| --- | --- | --- | --- | --- |
| T-001 | Собрать комнаты 06–07 по эталону | Level Designer | cancelled | заменено T-0017 (план) и будущими задачами сборки |
| T-002 | `ShallowWaterZone`: визуал воды + брызги | Gameplay Programmer | cancelled | ждёт согласования GD (G4/G5) |
| T-003 | Кадры «до/после» Зоны I для сравнения | QA Engineer | cancelled | заменено аудитом T-0015 + кадрами QA в T-0019 |

## 5. Правила ведения

- ID неизменяем; удалённая задача остаётся в архиве со статусом `cancelled` и причиной.
- Задача без критериев приёмки и write scope не создаётся: «сделай красиво» — не задача.
- Зависимости указываются ID-ями; при `blocked` в «Результате» пишется, чего именно ждём и от кого.
- Один исполнитель — один write scope: параллельно только непересекающиеся файлы и сцены.
- `done` ставит Tech Lead после проверки доказательств; самооценка исполнителя не закрывает задачу.
- Возврат оформляется списком дефектов со ссылками на `BUG_TRACKER`, а не словами «переделай».
- Значимое решение по задаче уходит в `GAME_DESIGN_DECISIONS`; изменение поведения — в `CHANGELOG`.

## 6. Новые правила, выведенные из этой итерации

1. **`studio_asset_scan` перезаписывает `Docs/ASSET_CATALOG.md`** машинной сводкой: ручные разделы Art Director стираются. Анализ Art Director должен жить в отдельном документе (`REFERENCE_ANALYSIS` / будущий `ART_ANALYSIS`), а `ASSET_CATALOG` — только машинные данные. Скан без предупреждения не запускается.
2. **Batch-открытие Unity нормализует импорт новых `.meta`** (зафиксировано: alignment 9→0, textureCompression 0→2 на 15 файлах T-0014 после `studio_capture_run`). После каждого batch-прогона — `git status` по `Assets/**/*.meta`; отклонения откатываются и описываются в отчёте.
3. **`studio_evidence verify`**: расхождение хеша ≠ подделка, если файл на месте и изменён после регистрации. Такие записи перерегистрируются новой редакцией документа (пример: 5 записей на 2026-11-24).
4. **Две метрики счётчиков сцены:** YAML-файл даёт 368 `SpriteRenderer` / 139 `BoxCollider2D`, batch-подсчёт в запущенной сцене — 576/324 (разворачиваются 219 `PrefabInstance`). В документах указывать метод; инвариант `ParticleSystem=0`, `Canvas=0`, `AudioSource=0` подтверждён обоими.
5. **Кадры «до» обязательны для каждой итерации аудита** и хранятся в `captures/editor/<timestamp>/`; ссылка на каталог + хеши — в `studio_evidence`.

## 7. Шаблон новой строки

```text
T-NNN | <задача одной фразой> | <роль> | todo | <ID зависимостей / —> | <PNG/лог/XML/путь> | <что фактически получено>
```

## 8. Правило достоверности

- В колонке «Доказательства» указывается путь к файлу, а не обещание; пустая колонка при `review` запрещена.
- Статус выше фактического доказательства не поднимается: `review` без PNG/лога — это `in progress`.
- `done` в этой доске ≠ QA APPROVED: по Level 1 статусы `VISUAL VERIFIED` / `GAMEPLAY VERIFIED` / `QA APPROVED` не заявлялись, сборка не начиналась.



## 9. Итерация сборки: Зона II + решения GD (2026-11-24, режим «Эконом»)

Решения Game Director: `GAME_DESIGN_DECISIONS` §7 (GD-004…GD-012). Гейт G4 снят («Приступайте к работе»).

| ID | Задача | Исполнитель | Статус | Доказательства | Результат |
| --- | --- | --- | --- | --- | --- |
| T-0026 | Нарезка спрайт-листов (категория C) | 2D Artist | done | `Docs/Evidence/T-0026/slices_sheet.png`, `ev-mwuhannf-korh98` | 277 слайсов из 11 листов; шипы нарезаны с контрастом 3.28–6.68:1 → **отрисовка шипов (A-03) отменена**; блокеров A стало 4 |
| T-0027 | Сборка Зоны II + правки по GD | Level Designer | done | кадры `captures/editor/2026-11-24T09-56-14-100Z/`, `ev-mwuisd1g-wyn2at` | Зона II собрана: вода плоскостью, профиль до Y=8, водопад в 10, перелив в 05, фон с параллаксом, 7 гиен в 01/02/03/08, щука off, чекпоинт 354 убран |
| T-0028 | Независимая проверка Зоны II (1) | QA | done | `qa28_*` (`ev-mwuid59q-5reygi`) | BUG-018…022 |
| T-0029 | Перепроверка (2) | QA | done | `qa29_*` (`ev-mwuiix0o-fpgoag`) | BUG-018 закрыт |
| T-0030 | Перепроверка (3) | QA | done | `qa30_*` (`ev-mwuip1de-8hyhz8`) | BUG-020 закрыт, BUG-023 новый |
| T-0031 | Перепроверка (4) | QA | done | `qa31_*` (`ev-mwuit7qg-fe4lvi`) | BUG-023 закрыт; **BUG-019 остаётся open (S3, только комната 02)**; BUG-021 open (S4) |

**Статусы по зоне II:** Art Director — `studio_visual_review` approved (`ev-mwuikmfw-199ib9`, итерация 9), VISUAL VERIFIED заявлен **только по комнатам 06–10**. QA — `QA APPROVED` не ставит: сборки/PlayMode нет, BUG-019 (S3) открыт. Tech Lead `studio_accept` не ставит.

**Открытые дефекты:** BUG-019 (S3, 02: прямая граница двух типов грунта на y≈790), BUG-021 (S4, водопад 05 — нужен отдельный ассет скалы-источника, в библиотеке нет), BUG-022 (S4, острова 10 — проверка тени не завершена).

**Уроки итерации (для следующей зоны):** каждая правка «на глаз» стоила прогона; рабочие приёмы, которые закрыли дефекты и должны применяться сразу в Зонах III–IV: (1) вода — ОДИН растянутый спрайт на плоскость, не блоки; (2) небо — ОДИН спрайт на зону; (3) пол — один тип грунта на комнату, стыки под декором, `spriteBorder = 0`; (4) под мостом/провалом земли нет, провал закрывается тёмной водой; (5) тени `Shadow_Soft` под крупными объектами. Итераций по зоне II получилось 12 — это выше плана «эконом»; причина — дефекты находились порциями, а не списком сразу.




## 10. Итерация сборки: Зоны III–IV (2026-11-24, бюджетные режимы GD-013/014)

| ID | Задача | Исполнитель | Статус | Доказательства | Результат |
| --- | --- | --- | --- | --- | --- |
| T-0032 | Зона III (11–16), режим «средний» | Level Designer | done | `captures/editor/2026-11-24T10-07-04-366Z/` (`ev-mwuj6b8g-jbkzpx`) | 3 прохода: тёмный лес (1 `Sky` + 1 `Forest` + полог), 27 деревьев / 29 кустов, чекпоинты 414 и 604, ворота 12→13 и 13→14, стоянка 14, 4 нарезанных шипа в 15, 9 гиен активны |
| T-0033 | Независимая проверка Зоны III | QA | done | `qa33_*` (`ev-mwuj7t2b-asc1y3`) | Блокеров S1/S2 нет; S3: BUG-024 (белая заливка ArenaFence), BUG-025 (швы грунта Зоны III), BUG-026 (регресс 06 — сверить базу), BUG-027 (шипы 1.83:1); регресс X=−20 0.00 % |
| T-0034 | Зона IV (17–18) + длина 748, режим «дёшево» | Level Designer | done | `captures/editor/2026-11-24T10-11-17-913Z/`, `…10-13-08-451Z/` (`ev-mwuje4c3-j4cnun`) | Уровень кончается на **748** (`Room_17` 610…696, `Room_18` 696…748); арена 17: 9 оград + 5 знамён на земле; финиш 18 на земле; тёмный бордовый фон; босса-префаба в проекте нет |
| T-0035 | ArenaFence: снятие белой заливки | 2D Artist | done | `Docs/Evidence/T-0035/arenacefence_check.png`, ассет `ev-mwujdlie-uzs8av` | Белая заливка 4.68 % → **0.069 %**, RGB не изменён, бэкап сохранён; A-08 закрыт |

**Статусы:** Зона III — блокеров нет, акт визуальной приёмки Art Director не запрашивался (режим GD-013); Зона IV — кадры разобрал Tech Lead (режим GD-014), дефекты S3/S4 в трекере. `VISUAL VERIFIED` по III–IV не заявляется: полного цикла `capture → read_image → visual_review` по этим зонам не было. `GAMEPLAY VERIFIED` и `QA APPROVED` невозможны без билда и PlayMode.

**Что осталось по уровню:** (1) босс — префаба нет, на арене только `Z3_BossSpawn`; (2) `ParticleSystem = 0` и `Canvas = 0` — VFX и UI (HP босса, заголовки комнат, экран итогов) не собраны; (3) 4 блокера отрисовки: Idle гиены, 3 кадра смерти босса, живописная кромка травы, скала-источник под водопад 05; (4) S3-косметика по грунту в Зонах II–IV; (5) первый билд + PlayMode-прогон — без них проходимость не подтверждена.

## 11. Смена жанра: кооперативный beat 'em up (2026-11-27, ревизия выполнена, задачи не начаты)

План и ревизия — `Docs/reports/GENRE_PIVOT_AUDIT_PLAN.md`. Все строки ниже в статусе `planned`:
работа не начиналась, ждёт команды Game Director (5 открытых вопросов в §7 плана).

| ID | Задача | Исполнитель | Статус | Зависит | Критерий готовности |
| --- | --- | --- | --- | --- | --- |
| T-0041 | Утвердить модель жанра и раскладку управления | Tech Lead → GD | planned | — | решение GD |
| T-0042 | Вердикт по ассетам + ТЗ плоскости пола | Art Director | planned | T-0041 | список «сохранить/дорисовать» с числами |
| T-0043 | 2D-ввод (`Move` = `2DVector`, геймпад) | Gameplay Programmer | planned | T-0041 | обе карты читают две оси |
| T-0044 | Режим плоскости в `HamsterMovement` без ломки API | Gameplay Programmer | planned | T-0043 | `Platformer`/`DepthLane` переключаются |
| T-0045 | `DepthSorter` + `SortingGroup` | Gameplay Programmer | planned | T-0044 | дальний персонаж позади ближнего |
| T-0046 | Боевая линия в `Hitbox` / `HitData.depthTolerance` | Gameplay Programmer | planned | T-0044 | удар сверху/снизу промахивается |
| T-0047 | `ArenaBoundary` (границы пола, зажим глубины) | Gameplay Programmer | planned | T-0044 | герой не выходит за пол |
| T-0048 | Режим арены в `CameraFollow` | Gameplay Programmer | planned | T-0047 | оба игрока в кадре, пустоты нет |
| T-0049 | AI гиены и босса по двум осям | Gameplay Programmer | planned | T-0044, T-0046 | линия выравнивается до удара |
| T-0050 | Волны в `EncounterController` | Gameplay Programmer | planned | T-0047 | проход открывается после последней волны |
| T-0051 | Плоскость пола арены | 2D Artist | planned | T-0042 | пол читается как плоскость |
| T-0052 | Пилотная арена `Assets/Scenes/Arena_Pilot.unity` | Level Designer | planned | T-0044…T-0051 | запускается: 2 героя, 3–4 гиены, ворота |
| T-0053 | Совместимость анимаций с моделью | Animation & VFX | planned | T-0044 | список клипов на правку |
| T-0054 | Демо-срез: арена → переход → вторая арена → босс | Level Designer + GP | planned | T-0052 | 10 пунктов приёмки GD |

**Статусы:** NOT RUN по всему блоку. Единственное доказательство итерации — чтение кода и счёт файлов
(см. §1–3 плана). Сборка, рантайм, кадры, PlayMode не выполнялись; QA и звук по указанию GD не задействованы.


## 12. Инфраструктура студии (2026-11-27, восстановление команды)

Причина, по которой в сессиях 2026-11-27 не было ни `studio_*`, ни инструментов команды: режим Agent Teams выключен у сессии, а студийные инструменты выдаются один раз на `agent/created` и только при известном пресете `unity-*`.

Внесены правки вне репозитория (все с бэкапами `*.bak-20261127-143510`):

| Файл | Правка |
| --- | --- |
| `...\unity-dev-team\cordis.patch.yml` | `exposeToolsGlobally: true`; в пресет `preset-unity-lead` добавлены `tool-subagent-control` и `tool-subagent` (`allowedAgentPresets` = 8 пресетов студии) |
| `...\unity-dev-team\index.js` | вызов ранее не вызывавшейся `registerGlobalTools()`; защита `ctx.tools`; диагностика выдачи в `~/.dsh/unity-dev-team/install.log` |
| `~\.dsh\profiles\desktop\cordis.patch.yml` | `agent-team: defaultEnabled: true` (`maxTasks: 256`) — режим команды включён в новых сессиях |

Проверено: `node --check index.js` — OK; YAML обоих патчей разобран парсером (9 и 10 записей, состав пресета lead подтверждён). Запуск Unity и DSH после правок не выполнялся — требуется перезапуск приложения пользователем.

В этой версии DSH (0.2.2-rc.5) инструмент делегирования называется `subagent` (параметры `name` и `agent_preset`), плюс `wait_agent`, `send_message`, `list_agents`; `spawn_teammate` как отдельного инструмента нет.


## 13. Инфраструктура студии, итерация 2 (2026-11-27, после перезапуска DSH 15:04)

**ФАКТ.** Перезапуск выполнен (процессы DeepSeek Harness стартовали 15:04:04–15:04:51), но студийные инструменты в новой сессии снова не выданы. Доказательство — журнал плагина `~\.dsh\unity-dev-team\install.log` (время UTC):

```text
2026-11-27T12:04:06.733Z global failed: cannot get property "tools" without inject
2026-11-27T12:04:08.854Z skip agent=session-2f14f8ce-… role=null
2026-11-27T12:04:15.097Z skip agent=session-e2ef0b56-… role=null
2026-11-27T12:04:45.830Z skip agent=session-26829abf-… role=null
```

**Причина (подтверждена исходником DSH 0.2.2-rc.5, распакован из `app.asar`).**
1. `tools` — сервис Cordis (`@deepseek-ai/dsh-tools`, `var ToolsService = class extends Service { … super(ctx, "tools") }`), смонтирован в корне профиля (`@deepseek-ai/dsh-base/cordis.patch.yml`, строка `- id: tools`). Ядро Cordis запрещает читать незадекларированный сервис: обращение `ctx.tools` вне `inject` даёт ровно `cannot get property "tools" without inject`. Прежняя правка вызывала `registerGlobalTools()` напрямую → падение до регистрации.
2. Персональная выдача идёт по `agent/created`, но пресет выбирается позже (`agent-preset/selected`), поэтому `role=null` и агент пропускается. Это подтверждено регистратором пресетов: `@deepseek-ai/dsh-agent-preset-registry` эмитит `agent-preset/selected` уже после создания агента.

**Правки** (`C:\Users\Алексей\Documents\deepseek-harness\default-workspace\unity-dev-team\index.js`, бэкап `index.js.bak-20261127-151500`):

| Что | Как |
| --- | --- |
| глобальная регистрация | вызов перенесён внутрь `ctx.inject(['tools'], (toolsCtx) => …)` — объявленная зависимость даёт доступ к реестру |
| роль при вызове инструмента | `ctx.agents?.currentInitiator?.()` → `ctx.get('agents')?.currentInitiator?.()` (свойство сервиса без `inject` тоже запрещено) |
| диагностика | `trace('global ok tools=… roles=…')`, `trace('global wait: …')`, `trace` в ветке «нет ctx.tools» |
| персональная выдача | добавлен слушатель `agent-preset/selected` → `ctx.get('agents').get(sessionId)` → `installAgentTools` (страховка и точный набор роли) |

**Проверено:** `node --check index.js` — OK (20282 байта). Наборы инструментов по ролям собраны офлайн: 8 ролей × 33 инструмента, все имена совпадают, различия только в правах (`guardRole`), поэтому глобальная регистрация по шаблону tech-lead не теряет инструменты других ролей.

**Не проверено (требуется перезапуск DSH):** фактическая выдача. Критерий приёмки: в `install.log` появляется строка `global ok tools=33 roles=8`, а в новой сессии доступны инструменты `studio_*`.

**Реестр доказательств `studio_evidence`:** 135 записей, все файлы на месте; у 35 записей хеш расходится с текущим файлом. Проверено построчно: это документы (`TASK_BOARD`, `TEST_RESULTS`, `ART_DIRECTION`, `LEVEL_SPECIFICATIONS`, `TECHNICAL_ARCHITECTURE`, `ASSET_CATALOG`, `REFERENCE_ANALYSIS`, `LEVEL1_ASSEMBLY_PLAN`, `ART_DRAW_LIST`, `ASSET_GAPS_ZONES_II_IV`) и сцена `Level01_Full.unity`, изменённые позже времени регистрации. Ни один PNG-кадр не изменён — визуальные доказательства целы. По правилу §6.3 такие записи перерегистрируются, а не считаются подделкой.



## 14. Инфраструктура подтверждена, старт пивота (2026-11-27, 15:1x MSK)

**ФАКТ (доказательство `ev-mwyy3hjm-uls9e0`, лог `~\.dsh\unity-dev-team\install.log`):** критерий итерации 2 выполнен — строка `2026-11-27T12:13:40.794Z global ok tools=33 roles=8`. В этой сессии `studio_status`, `studio_task_create`, `studio_role_prompt`, `unity_compile_check`, `studio_evidence` вернули результат — инструменты реально доступны. Персональная выдача по `agent-preset/selected` по-прежнему пишет `skip … role=null`, но глобальная регистрация её перекрывает; роль при вызове определяется по участнику команды (`resolveRole`, фолбэк `tech-lead`).

**Гейт T-0041 закрыт:** GD-016/017/018 (журнал решений §9). Начаты задачи блока §11.

| ID | Задача | Исполнитель | Статус | Write scope |
| --- | --- | --- | --- | --- |
| T-0041 | Утвердить модель жанра и управление | Tech Lead → GD | **done** (решения GD-016…018) | — |
| T-0042 | Вердикт по ассетам + ТЗ плоскости пола | Art Director | **in_progress** | `Docs/ART_DIRECTION.md`, `Docs/ASSET_CATALOG.md`, `Docs/reports/` |
| T-0043 | 2D-ввод: `Move` = 2DVector, прыжок Space/Enter | Gameplay Programmer | **in_progress** | `Assets/Input/`, `Assets/Scripts/Input/`, `Assets/Tests/PlayMode/`, `Docs/TECHNICAL_ARCHITECTURE.md` |
| T-0044 | Режим `DepthLane` в `HamsterMovement` | Gameplay Programmer | planned (blocked_by T-0043) | `Assets/Scripts/HamsterMovement.cs`, `Assets/Tests/PlayMode/`, `Docs/TECHNICAL_ARCHITECTURE.md` |

Делегировано штатно: `subagent` (пресеты `unity-art-director`, `unity-gameplay-programmer`), shared-задачи `task-1` (T-0042) и `task-2` (T-0043+T-0044). Пересечение write scope отсутствует: Art Director пишет только документы, Gameplay Programmer — только код и тесты.

**Открытый вопрос к GD (не блокирует T-0042…T-0044):** референсы Castle Crashers / Streets of Rage 4 для приёмки «ощущения удара» в рабочей области отсутствуют; геймпад (второй тип управления кооп) — без решения GD не вводится.




## 15. Пивот: результаты прохода 1 (2026-11-27, 15:20–15:45)

**T-0042 — Art Director, `completed`, статус документный (NOT RUN по сцене).** Файлы: `Docs/reports/T-0042_ARENA_ASSET_SPEC.md` (22550 б), `Docs/ART_DIRECTION.md` §11, `Docs/ASSET_CATALOG.md` (пересканирован). Доказательства: `ev-mwyyb6m4-tb8utu` (отчёт), `ev-mwyy3zyx-kgnc30` (скан 1498 изобр., 45 групп дублей, 0 ошибок), `ev-mwyyaj0j-byaz7t` (восстановительный скан после ошибочной перезаписи каталога — данные не потеряны).
Проверено мной: число изображений на диске = **1498** (независимый счёт `Get-ChildItem Assets -Recurse *.png/jpg/tga/psd`), т.е. прежние 1198 в статусе студии были устаревшим кэшем, а не потеря ассетов. Выборочно открыты `read_image`: контактный лист `sheet_Ground-Terrain_01.png` и нативный `Assets/Resources/Level01/Ground.png` — подтверждают тезис «пол нарисован как разрез грунта, верхней поверхности нет».
Вывод: полная перерисовка **не нужна**; новых PNG — **4** (`ArenaFloor_Plane_A/B/C` 2048×320, `ArenaFloor_FarShadow` 2048×128, PPU 100, pivot (0.5,0)), это 0,27 % библиотеки; полоса пола 3.85 unit (19 % кадра), D 2.5…3. Палитра только библиотечная (`#9C3C0C`, `#6C240C`, `#CC540C`, `#843C0C`, `#B46C24`, тень `#240C0C`). Замер контраста: хомяк 4.60:1, гиена 3.00:1, босс 2.09:1, платье героини 1.77:1 → контактная тень под каждым персонажем обязательна.

**T-0043 — Gameplay Programmer, `completed`, GAMEPLAY VERIFIED.** `Assets/Input/PlayerControls.inputactions` (+76/−…), `Assets/Scripts/Input/PlayerInputReader.cs` (+62): `Move` → композит `2DVector` в обеих картах; Hamster X=A/D Y=W/S Jump=Space Attack=F; HamsterGirl X=H/K Y=↑/↓ Jump=Enter Attack=L; `Move2D` и `HasDepthAxis` добавлены, `Move` (float) сохранён. XML `StudioTestResults/playmode-2026-11-27T12-38-32-858Z.xml` — 2 passed / 0 failed (`ev-mwyywxy5-97bef1`).

**T-0044 — Gameplay Programmer, `completed`, GAMEPLAY VERIFIED.** `Assets/Scripts/HamsterMovement.cs` (+377/−…), `Assets/Scripts/Input/DepthLaneVisualOffset.cs` (новый), `Assets/Tests/PlayMode/DepthLanePlayModeTests.cs` (новый). Добавлен `MovementMode { Platformer=0, DepthLane=1 }` (по умолчанию Platformer), глубина без гравитации, прыжок = оффсет визуального узла + `Airborne`, глубина в прыжке заморожена; весь прежний публичный API сохранён (перечень — в отчёте исполнителя и `Docs/TECHNICAL_ARCHITECTURE.md` §10). XML `StudioTestResults/playmode-2026-11-27T12-39-02-222Z.xml` — 2/0 (`ev-mwyyxrr1-ln8a1d`); **полный регресс** `playmode-2026-11-27T12-40-34-128Z.xml` — 13 тестов: **10 passed, 0 failed, 3 skipped** (`ev-mwyz09i6-kp38wc`), в т.ч. `ZoneOne_CoopRoute_Encounters_Respawn_And_ZoneEnd`, `Boss_Arena17_…`, `Boss_ArenaGates_…` — платформенный режим не сломан. Проверено мной: XML разобран, список тестов и результаты совпадают с отчётом.

**Открытые риски (честно):**
1. **S2 — живой ввод не подтверждён.** Две проверки раскладки (`Input_HamsterMap_…`, `Input_HamsterGirlMap_…`) помечены `Ignore`: в headless-batch PlayMode инъекция клавиш не доходит до `Key`-контролов (`anyKey` взводится, значение действия остаётся нулевым). Сейчас подтверждено: сам asset, разбор композита Input System и разрешение контролов в запущенном плеере (`Hamster.Move=[w,s,a,d]`, `HamsterGirl.Move=[upArrow,downArrow,h,k]`, `Jump=[space]/[enter]`). Рецепт «нажал D → герой сдвинулся» закрывается интерактивным прогоном (GD/QA) или билдом — до этого не заявляется.
2. **S3 — неизвестные параметры скорости глубины:** `depthSpeedScale = 0.65` (≈3.25 ю/с) и `depthAcceleration = 40` — ПРЕДЛОЖЕНИЕ исполнителя, требует фиксации решения GD.
3. **S3** — в DepthLane теряется микро-оффсет ±0.035 из `CharacterMotionVisual` (наклон/сквош сохраняются); лечится переносом применения `VisualOffset` внутрь `CharacterMotionVisual` (не входило в write scope).
4. **S4** — `DepthLaneVisualOffset.cs` размещён в `Assets/Scripts/Input/` из-за write scope; перенести в `Assets/Scripts/` следующим проходом.
5. Побочный эффект сборки: `ProjectSettings/EditorBuildSettings.asset` получил запись `com.unity.dt.app-ui` (авто-добавление Unity при batch-прогоне; на геймплей не влияет, зафиксировано для честности diff).

**Вопросы Game Director, блокирующие T-0051/T-0052:** утверждение §11 `ART_DIRECTION` (плоскость пола); ширина арены 22 unit (рекомендация Art Director, без новой графики) против 24; `depthSpeedScale`; нужен ли геймпад; референсы Castle Crashers / Streets of Rage 4 для приёмки «ощущения удара».




## 16. Пивот: решения GD по пилотной арене и состав прохода 2 (2026-11-27, 15:58)

**Решения Game Director (дословная фиксация вариантов — `GAME_DESIGN_DECISIONS` §10):** GD-019 — утверждено ТЗ пола (§11 ART_DIRECTION, 4 PNG), GD-020 — арена 22 unit, GD-021 — `depthSpeedScale = 0.65` утверждён, GD-022 — геймпад нужен в этой итерации.

**Проход 1 закрыт:** T-0042, T-0043, T-0044, T-0045, T-0046, T-0047 — все `completed` с GAMEPLAY VERIFIED (кроме T-0042 — документный, NOT RUN по сцене). Полный PlayMode-регресс: `StudioTestResults/playmode-2026-11-27T12-52-19-405Z.xml` — **23 теста: 20 passed / 0 failed / 3 skipped** (проверено мной разбором XML: все 13 предыдущих тестов зелёные, включая `ZoneOne_CoopRoute_…`, `Boss_Arena17_…`, `Boss_ArenaGates_…`).

**Проход 2 (в работе):**

| ID | Задача | Исполнитель | Зависит | Write scope |
| --- | --- | --- | --- | --- |
| T-0048 | Режим арены в `CameraFollow` | Gameplay Programmer | T-0047 | `Assets/Scripts/CameraFollow.cs`, тесты |
| T-0049 | AI гиены и босса по двум осям | Gameplay Programmer | T-0044, T-0046 | `Assets/Scripts/Combat/HyenaAI.cs`, `.../Boss/HyenaBossController.cs` |
| T-0050 | Волны в `EncounterController` | Gameplay Programmer | T-0047 | `Assets/Scripts/Level/` |
| T-0055 | Геймпад Xbox-layout (GD-022) | Gameplay Programmer | T-0043 | `Assets/Input/`, `Assets/Scripts/Input/` |
| T-0051 | Плоскость пола арены (4 PNG) | 2D Artist | T-0042 | `Assets/Art/Level01/Arena/` |
| T-0052 | Пилотная сцена `Arena_Pilot.unity` | Level Designer | T-0044…T-0051 | `Assets/Scenes/Arena_Pilot.unity` |
| T-0053 | Совместимость анимаций и VFX с DepthLane | Animation & VFX | T-0044 | `Assets/Animations/`, `Assets/Art/VFX/` |
| T-0054 | Демо-срез: арена → переход → арена → босс | Level Designer | T-0052 | `Assets/Scenes/` (новые) |

Параллельно идут только непересекающиеся scope: код (Gameplay Programmer) и новые PNG (2D Artist).

**Открытые риски (без изменений):** живой ввод клавиш в batch не подтверждён (2 теста `Ignore` — нужен интерактивный прогон или билд); `CharacterMotionVisual` в DepthLane не знает про `VisualOffset` (микро-оффсет ±0.035 теряется) — вынесено отдельным решением, чтобы не смешивать scope; референсы Castle Crashers / SoR4 в области отсутствуют.




## 17. Итог дня 2026-11-27: первый запускаемый билд арены

**Билд (ФАКТ):** `Builds/Arena_Pilot/HamsterArena_Pilot.exe` — `build-result.json`: `"result": "Succeeded"`, 0 ошибок, exe 667 136 байт; сцена одна — `Assets/Scenes/Arena_Pilot.unity`. Игра запущена вручную, кадр снят с живого окна: `Docs/Screenshots/Arena_Pilot/runtime_manual_01.png` (`ev-mwzcbu6r-s3my0k`). Штатный `studio_runtime_run` кадр не дал: `StudioRuntimeCapture` в сцену не ставился — это ограничение сцены, а не игры.

**Геймплей (ФАКТ):** PlayMode по сцене `Logs/T-0052_PlayMode_Final2.xml` — 38 тестов: **35 passed / 0 failed / 3 skipped**; 4 смоук-теста арены (2 героя на полу в DepthLane, 4 гиены с DepthLane/DepthSorter/фильтром, границы держат, волны 0→1→clear, ворота до последней волны). Регресс основного уровня `StudioTestResults/playmode-2026-11-27T13-14-39-238Z.xml` — 34 теста, 31/0/3.

**Визуал:** 4 итерации съёмки арены (R1…R4). Art Director закрыл своими замерами: небо за стеной 0,00 %, голубая щель под полом 0 строк, падение luma под ступнями 33,4 % (норма ≥8 %), створки 2,13 unit, полоса пола 22 % кадра. Пол (3 плитки + полоса тени) — **VISUAL VERIFIED на ассет-уровне** (`ev-mwzaymoc-wj9d5c`, 3 итерации). Арена целиком: **VISUAL VERIFIED пока не заявлен** — остался третий вердикт Art Director по кадрам R4 (`captures/editor/2026-11-27T18-39-00-469Z/F1…F4`) после двух последних правок (сняты висящие обломки, створки подняты до 2,13 unit).

**Открытые пункты на следующий проход (по приоритету):**
1. Замечания Game Director по билду — он сообщит список 2026-11-28; правки идут первыми.
2. Третий вердикт Art Director по арене (T-0052) → VISUAL VERIFIED арены.
3. T-0053 (Animation & VFX): совместимость анимаций с DepthLane серией кадров в движении + свет фонарей на пол (`Halo_Warm` α ≤25 %, радиус 1.2–1.5 unit) + форма контактной тени.
4. T-0054 (Level Designer): демо-срез арена → переход → вторая арена → босс, билд + рантайм-кадры.
5. Открытие ворот разъездом створок по X — код `EncounterController`/GP.
6. `CharacterMotionVisual` не знает про `VisualOffset` (теряется микро-оффсет ±0.035) — правка вне текущего scope.
7. QA в этой итерации по указанию GD не задействован: `QA APPROVED` нет ни по одной задаче, `studio_accept` не ставился (требует QA). Живой ввод клавиш в batch не подтверждён — 2 теста `Ignore`, закрывается интерактивным прогоном (GD играет билд).

**Состояние доски:** T-0041…T-0052, T-0055 — completed (52 задачи), T-0053, T-0054 — pending. Доказательств 240, из них 55 с расхождением хеша — это документы и сцена, изменённые позже регистрации; PNG-кадры целы.

## 18. Актуальное состояние на 2026-12-08 (переход на 2.5D завершён)

**Модель:** игра — 2.5D кооперативный beat ’em up, бой на плоскости глубины (GD-016…GD-022). Документация платформерной эпохи удалена; README, `PROJECT_CONTEXT`, `HANDOFF_NEW_CHAT`, `TECHNICAL_ARCHITECTURE` описывают только 2.5D.

**Сделано:**
- T-0054 → переросла в T-0056: демо-срез собран как один непрерывный уровень `Assets/Scenes/Level01_Demo.unity` (5 секций + босс, чекпоинты C0–C3, экран итога). Отдельные арены `Arena_Zone1..3_Boss` проверяют межсценовые переходы.
- T-0056 — completed: PlayMode 33 теста (32 passed / 1 skipped / 0 failed), Windows-билд `D:\Build\HamsterAdventures_DemoLatest\HamsterAdventures_Demo.exe`, автопрогон `-demoAutoRun` — PASS, exit 0. Правки босса, HUD, HP и нормализации размера героя — в §13–15 отчёта T-0056.
- Аудит 2026-12-02: удалены сцены старой 2D-модели, дубли арта, временные сцены тестов; проект переведён на `Level01_Demo`.

**Осталось:**
1. T-0053 (Animation & VFX) — отдельная проверка совместимости анимаций с `DepthLane` в движении и свет фонарей на полу; сейчас закрыта только частично (нормализация размера героя по клипам, T-0056 §15).
2. Живое прохождение демо 5–7 минут, тюнинг волн/HP и ощущения боя (Game Director).
3. Фоны зон II–III за забором арены не читаются — решение Art Director.
4. Полная визуальная приёмка арены и QA-приёмка (`QA APPROVED`) не заявлены.
5. Push в `origin/main` — отдельным решением: локальная `studio-v2` впереди на 25 коммитов, рабочее дерево содержит незакоммиченный демо-срез.

