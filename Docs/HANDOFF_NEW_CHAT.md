# КОНТЕКСТ ДЛЯ НОВОГО ЧАТА (19.11.2026)

## Проект
- Unity 6000.6.5f1, URP 2D, Input System. Проект: `D:\dev\Hamster-Adventures\Hamster Adventures`.
- Основная сцена: `Assets/Scenes/Level01_Full.unity` (18 комнат, единый линейный маршрут).
- **Зона I (комнаты 01–05) принята как эталон** и зафиксирована: `Docs/LEVEL_1_ZONE1_REFERENCE.md`, `LEVEL_1_COLLIDER_BASELINE.txt`, guard-меню.
- **Зона II (06–10) в работе**, комнаты 11–18 не начаты.
- План 5 этапов: `Docs/LEVEL_1_ZONES_II_VI_PLAN.md`.

## Правила работы (важно)
1. После каждой зоны — стоп и приёмка пользователем.
2. **Пользователь правит сцену руками.** Мои «подгонки коллайдеров» запрещены: они заменили его ручные коллайдеры камней на прямоугольники (был конфликт). Не запускать `Zone2FitToVisuals`, `Zone2Sync`, `Zone2Cleanup`, `Zone2RestoreLayout` без прямой просьбы.
3. **Unity должен быть закрыт** для batch-команд. Если открыт — batch молча падает по локам (проверять `Get-CimInstance Win32_Process`).
4. Перед словами «исправил» — проверять визуально/логами из билда. `ScreenCapture` в этом окружении не пишет файл; рабочие способы: редакторный рендер `ZoneShot` (Tools → Хомяк → Зона II: снимки) и физические логи через `-diagstand X` в билде.
5. Изменения коммитить и пушить в `origin/main` (github: AlekseyHorjakov/Hamster-Adventures).

## Сборка
```powershell
$u='C:\Program Files\Unity\Hub\Editor\6000.6.5f1\Editor\Unity.exe'
& $u -batchmode -nographics -quit -projectPath "D:\dev\Hamster-Adventures\Hamster Adventures" -executeMethod Level01Zone1Build.BuildWindows64 -logFile "C:\Windows\Temp\build.log"
```
Билд: `D:\Build\HamsterAdventures_Level01_Zone1\HamsterAdventures_Level01_Zone1.exe`
(дата `_Data\level0` — реальная дата сборки; exe-стаб не обновляется).

## Полезное
- Меню переименованы в русские: `Tools → Хомяк → ...` (сборка, проверки эталонов, снимки, арт, вода, VFX).
- Арт: `Docs/LEVEL_1_ART_MAP.md`. Водные листы нарезаны: `Assets/Art/Level01/WaterSlices` (139+ слайсов, импорт: Tools → Хомяк → Арт: импортировать водные слайсы).
- Водопад: три анимации каскадов `Z2C_Cascade_1..3` (кадры `Cascade_1..3_01..06`), `Z2_Waterfall` + `Z2W_Splash`, `Z2W_Mist`.
- Озеро: `WaterShore_Edge` (его берег, Ground/7) + `Z2W_LakeBackdrop` (Mid/-19, мягкие края).
- Комната 06: бой `Encounter_Берег` + 3 гиены на берегу (`BeachHyena_*`).

## Известные проблемы
- **Коллайдеры не двигаются вместе с визуалом**, потому что спрайт часто в дочернем `Visual`, а `BoxCollider2D` — на корне. Решение: компонент `PlatformColliderSync` (Assets/Scripts/Level) — повесить на корень, тогда коллайдер сам тянется за спрайтом (в т.ч. при перемещении `Visual`).
- Удалены невидимые опоры: коллайдеры на `Visual`-детях островов и `CrossStart` (x 314–321). Если снова появится «стою на воздухе» — искать сплошной `Collider2D` без видимого спрайта в этой точке.
- Осталось: кромка/декор 06–10 довести, комнаты 11–18, босс 17, финал 18.

## Последние коммиты
- `9e73323` убран невидимый коллайдер CrossStart
- `8e4ec26` убраны коллайдеры на Visual-детях островов
- `75c9904` мосты/доски односторонние
- `c61b7a6` озерный фон, чистка, отладочные прыжки

## Следующие шаги
1. Пользователь сам добавляет окружение в редактор.
2. После его правок: коллайдеры не трогать, только `PlatformColliderSync` по просьбе.
3. Продолжить этап 3: комнаты 11–13 (лес: вход, засада, арена).

## 2026-11-19 — Щука и тонущая секция моста
- `Bridge_Section_02` (x 337.55) получила `SinkingPlatform` — тонет как доски `Bridge_Patch_04`.
- Щука: лист 2172x724 нарезан 6x2 → `Assets/Art/Enemies/Pike/Slices/Pike_Jump_01..12.png` (PPU 100, пивот по низу).
- `PikeLeap` (Assets/Scripts/Combat) стоит в промежутке 343.2–349.7 (x 346.8, низ кадра на линии воды -2.27, scale 0.8, sorting 15). Раз в ~2.8 с выпрыгивает, бьёт на 50% максимального здоровья и отбрасывает; `Health` нет — убить нельзя.
- Проверено PlayMode-тестом `PikeLeapPlayModeTests`: здоровье 100 → 50. Запуск: `-runTests -testPlatform playmode -testFilter PikeLeapPlayModeTests` (без `-quit`).
- Инструменты: `Tools → Хомяк → Зона II: щука и тонущая секция` (идемпотентный setup), `... проверить посадку щуки` (PikeCheck).

## 2026-11-21 — Зона III-IV: комнаты 11-18 собраны
- Билдер: `Assets/Editor/Level01Zone3Art.cs`, меню `Tools → Хомяк → Зона III: собрать комнаты 11-18`. Идемпотентен: пересобирает только корни `Room_11_*`…`Room_18_*`, комнаты 01-10 не трогает.
- Собрано по `LEVEL_1_GEOMETRY.md`: 11 вход в лес (спуск 8→6, чекпоинт), 12 засада (3 гиены, ворота), 13 лесная арена (4 гиены, ворота), 14 стоянка (награда), 15 тропа (2 ямы + 3 платформы + 2 гиены), 16 преддверие (спуск 6→0, чекпоинт, ворота арены), 17 арена (площадка 609-663, ворота входа/выхода, `Z3_BossSpawn` 638,0), 18 выход (FinishGate, `FinishTrigger` x=694).
- Данные комнат: `Assets/Level/Rooms/Zone3/Room_11..18.asset`, `level.roomDefinitions` = 18 записей.
- Правило сборки: **SpriteRenderer и Collider2D на одном узле** (лечит корень проблемы из п. «коллайдеры не двигаются вместе с визуалом»).
- `ZoneOneEndBoundary` (стена на x=390, перекрывала проход в лес) перенесена на x=699.
- Чекпоинты в сцене: 0 лагерь, 1 берег, 2 вход в лес, 3 преддверие.

### Известные пробелы после этой сборки
- **Босса в арене 17 нет**: префаба `HyenaBoss` в проекте не существует (он собирается кодом `HyenaBuilder` только в `Level01_VerticalSlice`). У `Encounter_Босс` пустой список врагов → бой считается пройденным сразу.
- **Визуальная проверка не выполнена**: снимки в batch невозможны (`-nographics` роняет `camera.Render`, `ZoneShot` падает с 0xC0000005). Смотреть в редакторе: `Tools → Хомяк → Зона III: снимки` — работает только в GUI-редакторе.
- Проходимость и прыжки не проверялись в Play Mode.
- Сборка (exe) не пересобиралась.

### Как пересобрать зону
`powershell
& 'C:\Program Files\Unity\Hub\Editor\6000.6.5f1\Editor\Unity.exe' -batchmode -nographics -quit -projectPath "D:\dev\Hamster-Adventures\Hamster Adventures" -executeMethod Level01Zone3Art.Apply -logFile "C:\Windows\Temp\zone3.log"
`
Unity должен быть закрыт; после `Start-Process` без `-Wait` процесс снимается вместе с консолью.

### 2026-11-21 (доп.) — правки по снимкам и звук
- Снимки: `Tools → Хомяк → Зона III: снимки` работает в GUI-редакторе (в `-nographics` падает 0xC0000005). Кадры: `Docs/Screenshots/Zone3`.
- Исправлено по снимкам: декор/деревья висели в воздухе (пивот спрайта снизу) — теперь низ визуала ставится на землю; земля/платформы мостятся `SpriteDrawMode.Tiled` вместо растяжения спрайта.
- Не сделано намеренно: фон зоны III. Мат `ForestMatte` на слое Background кроет всю сцену плоским цветом — откатил, объект `Z3_Backdrop` удаляется билдером. Нужен арт-проход 2D Artist через `LevelArtController`.
- Музыка: `sdtr.mp3` лицензия подтверждена автором, копия в `Assets/Audio/Music/Music_Main.mp3`, запись в `Assets/Audio/CREDITS.md`, правила в `Docs/AUDIO_GUIDELINES.md`.
- PlayMode-тесты запустить не удалось: прогон `-batchmode -runTests` не завершился за 10 минут, XML не создан. Зона I после пересборки сцены тестами НЕ подтверждена.

## 2026-11-22 — трёхфазный босс, звук, билд
- Босс: арт 17 листов -> `Assets/Art/Enemies/HyenaBoss/Phases` (198 кадров, PPU 94.3, pivot bottom-center), клипы `Assets/Animations/Enemies/HyenaBoss/Phases` (17 клипов + `HyenaBossPhases.controller`, 0 переходов, управление `animator.Play`).
- Префаб `Assets/Prefabs/HyenaBoss.prefab`: собирается `Tools → Хомяк → Босс: собрать префаб` (`HyenaBossSetup`), скрипт `Assets/Scripts/Combat/Boss/HyenaBossController.cs`. HP 140, пороги 66/33, фаза 2 — масштаб ×1.25 + красный пульс, фаза 3 — суперудар (уход за экран, маркер на земле x∈[620,650], метеорит, тряска камеры, урон R=4).
- VFX: `VFX_BossPhaseFlash`, `VFX_BossGroundMarker`, `VFX_BossMeteorImpact` в `Assets/Prefabs/VFX`, сборка `Tools → Хомяк → Босс: VFX`.
- Сцена: босс ставится `Tools → Хомяк → Босс: подключить к арене 17` (`BossArenaWiring`), объект `HyenaBoss_Arena` на (638,0), неактивен до входа на арену; ворота `Z3_Gate_BossEntry` (611) и `Z3_Gate_BossExit` (661) назначены в `gates` энкаунтера.
- Звук: 39 SFX с OpenGameArt (лицензии в `Assets/Audio/CREDITS.md`), `Music_Main.mp3` — музыка главного меню (loop, 0.6, фейды), `AudioDirector` + `UiClickHook` в `MainMenu`, сборка `Tools → Хомяк → Аудио: настроить меню`. Микшер `HamsterMixer`: дочерние шины не вложены в Master — доделать руками в окне Audio Mixer.
- Билд: `Tools → Хомяк → СБОРКА: Windows — Зона I` → `D:\Build\HamsterAdventures_Level01_Zone1`, `_Data\level0`/`level1` от 22.11 18:18:39.
- Не проверено в Play Mode: тайминги босса, суперудар, звук (не прослушан), проходимость маршрута.
