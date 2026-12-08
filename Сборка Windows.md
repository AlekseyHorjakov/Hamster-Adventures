# Сборка Windows

## Готовый билд демо

`D:\Build\HamsterAdventures_DemoLatest\HamsterAdventures_Demo.exe` (Windows x64).

Сборка стартует с `Assets/Scenes/MainMenu.unity`, затем грузит демо-уровень `Assets/Scenes/Level01_Demo.unity` (5 секций + босс).

- «Новая игра» → «Один игрок» или «Два игрока»;
- в одиночном режиме герой выбирается стрелками или кликом по персонажу;
- «Продолжить» загружает последнюю контрольную точку.

## Сцены в Build Settings

1. `Assets/Scenes/MainMenu.unity`
2. `Assets/Scenes/Level01_Demo.unity`
3. `Assets/Scenes/Arena_Pilot.unity` (нужна PlayMode-тестам)

## Пересобрать

Из Unity: **File → Build Settings → Build** (Windows x64, сцены выше).

Или batchmode с той же конфигурацией, Unity закрыт:

`Unity.exe -batchmode -quit -projectPath "D:\dev\Hamster-Adventures\Hamster Adventures" -buildWindows64Player "D:\Build\HamsterAdventures_DemoLatest\HamsterAdventures_Demo.exe" -logFile "C:\Windows\Temp\build.log"`

Сцены собираются билдерами: `Assets/Editor/DemoLevelBuilder.cs`, `DemoArenaScenesBuilder.cs`, `ArenaPilotBuilder.cs` (**Tools → Хомяк → Демо**). Ручные правки сцены билдер перезаписывает.

## Автопрогон демо в билде

`HamsterAdventures_Demo.exe -demoAutoRun -studioShotsDir <каталог> -logFile <лог>`

Проходит уровень до экрана итога, пишет отчёт и кадры; успех — код выхода 0. Реализация: `Assets/StudioTools/Runtime/DemoAutoRun.cs`.

## Что не входит в билд

- отдельные арены `Arena_Zone1..3_Boss` (только для проверки переходов);
- редакторские тестовые сцены;
- сохранения, выбор уровней, лагерь и полноценные настройки меню;
- полноценный арт фонов зон II–III.
