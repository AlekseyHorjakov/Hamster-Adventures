# CREDITS — аудио-ассеты

Правило: каждая запись — автор, источник, лицензия, дата добавления.
Без записи в этом файле аудиофайл в проект не попадает.

## 1. Музыка

| Файл | Автор | Источник | Лицензия | Добавлен |
|---|---|---|---|---|
| `Assets/Audio/Music/Music_Main.mp3` | GAME DIRECTOR (пользователь, `Алексей`) | сгенерирован лично, исходник `C:\Users\Алексей\Desktop\Нагенерил\sdtr.mp3` | собственная работа автора; используется с разрешения автора (подтверждено 2026-11-21) | 2026-11-21 |

- Длительность 1:32, 320 kbps MP3. Стиль — эталон для остальной музыки (см. `Docs/AUDIO_GUIDELINES.md`).
- С 2026-11-22 подключён как музыка главного меню: `AudioDirector` в сцене `Assets/Scenes/MainMenu.unity`
  (loop, громкость 0.6, затухание 1.5 с при переходе в игровую сцену).

## 2. Звуковые эффекты (SFX) — 39 файлов, скачаны 2026-11-22

Все файлы — OpenGameArt.org, лицензия **CC0** (кроме `jump`, см. примечание), без требования атрибуции;
атрибуция всё равно указана. Папки: `Assets/Audio/Sfx/<категория>/<категория>_NN.<ext>`.

| Категория | Файлы в проекте | Исходный файл | Автор | Источник (страница) | Лицензия |
|---|---|---|---|---|---|
| `hit_light` | `hit_light_01..03.ogg` | `impact.1..3.ogg` | StarNinjas (загрузчик Insaniscape_Micah) | https://opengameart.org/content/10-impactshield-blocks | CC0 |
| `hit_heavy` | `hit_heavy_01..03.ogg` | `impact.8..10.ogg` | StarNinjas (загрузчик Insaniscape_Micah) | https://opengameart.org/content/10-impactshield-blocks | CC0 |
| `land` | `land_01..03.ogg` | `impact.4..6.ogg` | StarNinjas (загрузчик Insaniscape_Micah) | https://opengameart.org/content/10-impactshield-blocks | CC0 |
| `swing` | `swing_01..03.wav` | `swish-1..3.wav` | artisticdude (загрузчик qubodup) | https://opengameart.org/content/swishes-sound-pack | CC0 |
| `whoosh_long` | `whoosh_long_01..03.wav` | `swish-10..12.wav` | artisticdude (загрузчик qubodup) | https://opengameart.org/content/swishes-sound-pack | CC0 |
| `jump` | `jump_01..03.wav` | `Jump 1..3.wav` | Macro (загрузчик fluffrabbit) | https://opengameart.org/content/jump-landing | **CC-BY** (страница содержит и CC0, и CC-BY; файлы Jump отнесены к CC-BY — атрибуция указана здесь). Требование: сохранять эту строку при распространении билда |
| `hyena_growl` | `hyena_growl_01..03.ogg` | `roar_01.ogg`, `roar_02.ogg`, `monster_01.ogg` | rubberduck (загрузчик Chasersgaming) | https://opengameart.org/content/80-cc0-creature-sfx | CC0 |
| `enemy_death` | `enemy_death_01..03.ogg` | `retro_die_01..03.ogg` | rubberduck (загрузчик Snabisch) | https://opengameart.org/content/50-cc0-retro-synth-sfx | CC0 |
| `boss_slam` | `boss_slam_01..03.ogg` | `retro_explosion_01..03.ogg` | rubberduck (загрузчик Snabisch) | https://opengameart.org/content/50-cc0-retro-synth-sfx | CC0 |
| `phase_flash` | `phase_flash_01..03.ogg` | `teleport_01.ogg`, `teleport_02.ogg`, `retro_laser_01.ogg` | rubberduck (загрузчик VividLegends) | https://opengameart.org/content/50-cc0-sci-fi-sfx | CC0 |
| `ui_hover` | `ui_hover_01..03.wav` | `rollover1..3.wav` | Kenney (загрузчик gopherapps) | https://opengameart.org/content/51-ui-sound-effects-buttons-switches-and-clicks | CC0 |
| `ui_click` | `ui_click_01..03.wav` | `click1..3.wav` | Kenney (загрузчик gopherapps) | https://opengameart.org/content/51-ui-sound-effects-buttons-switches-and-clicks | CC0 |
| `ui_pause` | `ui_pause_01..03.wav` | `switch1.wav`, `switch12.wav`, `switch13.wav` | Kenney (загрузчик gopherapps) | https://opengameart.org/content/51-ui-sound-effects-buttons-switches-and-clicks | CC0 |

Итого: 13 категорий × 3 варианта = **39 файлов**, ≈1.25 МБ.

## 3. Замечания и ограничения

- **Kenney.nl напрямую не скачался**: сайт отдаёт ссылку только через JS (`/download-link/<id>`) и
  возвращает **403** на запросы без браузерной сессии. Взяты те же по духу CC0-наборы Kenney,
  выложенные на OpenGameArt (см. `ui_*`).
- **Freesound** не использовался: для скачивания нужен OAuth-токен аккаунта (его нет).
- **Sonniss GDC Bundle** не качался: архивы сотни МБ, отдельного согласования бюджета нет.
- `hyena_growl` — это универсальные рычания/ревы (creature pack), а не запись именно гиены.
  Для босса-гиены нужен отдельный «звериный» набор или запись — задача на следующий этап.
- `land` физически взят из набора ударов (мягкие impact-хиты) — это прототип; на слух не проверялось.
- `jump` — лицензия CC-BY (атрибуция обязательна), в отличие от остальных CC0.
- **НЕ ПРОВЕРЕНО на слух**: Unity для прослушивания не запускался до момента сборки;
  длительности/громкость/характер файлов оценены только по размерам и именам.
- Запрещено: рипы из игр, YouTube-конверты, файлы без указанной лицензии.
