# T-0037 — Animation & VFX: клипы босса Hyena (три фазы)

Дата: 2026-11-24. Исполнитель: animation-vfx. Файлы-источники кадров: `Assets/Art/Enemies/HyenaBoss/Phases/Phase{1,2,3}/<Anim>/*.png` (PPU 94.3, pivot 0.5/0, alignment 7 — по отчёту 2D Artist).

## 1. Инвентаризация клипов (ФАКТ — разбор .anim YAML + сверка GUID с .meta кадров)

| Клип | Путь | Кадров | SampleRate | StopTime | Loop | Кадры совпадают с папкой |
| --- | --- | --- | --- | --- | --- | --- |
| Boss_P1_Idle | Assets/Animations/Enemies/HyenaBoss/Phases/Boss_P1_Idle.anim | 12 | 8 | 1.5 | on | да |
| Boss_P1_Run | .../Boss_P1_Run.anim | 12 | 14 | 0.85714287 | on | да |
| Boss_P1_Attack | .../Boss_P1_Attack.anim | 12 | 16 | 0.75 | off | да |
| Boss_P1_Hit | .../Boss_P1_Hit.anim | 12 | 14 | 0.85714287 | off | да |
| Boss_P1_Jump | .../Boss_P1_Jump.anim | 12 | 14 | 0.85714287 | off | да |
| Boss_P2_Idle | .../Boss_P2_Idle.anim | 12 | 8 | 1.5 | on | да |
| Boss_P2_Run | .../Boss_P2_Run.anim | 12 | 14 | 0.85714287 | on | да |
| Boss_P2_Attack | .../Boss_P2_Attack.anim | 12 | 16 | 0.75 | off | да |
| Boss_P2_Hit | .../Boss_P2_Hit.anim | 12 | 14 | 0.85714287 | off | да |
| Boss_P2_Jump | .../Boss_P2_Jump.anim | 12 | 14 | 0.85714287 | off | да |
| Boss_P3_Idle | .../Boss_P3_Idle.anim | 12 | 8 | 1.5 | on | да |
| Boss_P3_Run | .../Boss_P3_Run.anim | 12 | 14 | 0.85714287 | on | да |
| Boss_P3_Attack | .../Boss_P3_Attack.anim | 12 | 16 | 0.75 | off | да |
| Boss_P3_Hit | .../Boss_P3_Hit.anim | 12 | 14 | 0.85714287 | off | да |
| Boss_P3_Jump | .../Boss_P3_Jump.anim | 12 | 14 | 0.85714287 | off | да |
| Boss_P3_SuperAttack | .../Boss_P3_SuperAttack.anim | 12 | 12 | 1 | off | да |
| Boss_Death | .../Boss_Death.anim | **12 (было 6)** | 12 | **1** (было 0.5) | off | да, все 12 кадров Phase3/Death |

Все 17 клипов: единственный PPtr-курс `m_Sprite`, path пустой, classID 212, flags 2. Индивидуальные .anim, без Sprite-листов.

## 2. Исправление Boss_Death.anim

- Было: 6 кадров (`Boss_P3_Death_01..06`), SampleRate 12, StopTime 0.5, Loop off — падение обрывалось на середине, кадры 07–12 не использовались.
- Стало: 12 кадров (`Boss_P3_Death_01..12` по порядку имени), SampleRate 12, StopTime 1.0 (1.0 с), Loop off.
- GUID клипа сохранён: `c02d9b8ccaf355b4392ab9aff7ae22f7` (правка существующего .anim, .meta не менялся).
- Резервная копия 6-кадровой версии: `Docs/backups/boss_anim/Boss_Death.anim.6frames.bak`.
- Хэши всех 12 кадров Phase3/Death различны (дублей нет), размеры убывают — прогрессивное падение подтверждено визуально (read_image: кадр 01 стоит, 06 на коленях, 12 лежит).

## 3. Animator Controller

`Assets/Animations/Enemies/HyenaBoss/Phases/HyenaBossPhases.controller` (GUID 1465f6fd2cb45624abad24c39c72e075 — назначен в `Assets/Prefabs/HyenaBoss.prefab`, строка m_Controller):

- 17 состояний: Boss_P1/P2/P3 × Idle/Run/Attack/Hit/Jump (15) + Boss_Death + Boss_P3_SuperAttack. All монтажи на нужные клипы.
- `m_AnimatorParameters: []` — параметров нет.
- `m_TransitionCount`/`m_Transitions: []` у всех состояний, `m_AnyStateTransitions: []`, `m_EntryTransitions: []` — переходов нет вообще.
- Default state = Boss_P1_Idle.
- Скрипт `HyenaBossController` играет состояния по имени (`Animator.Play(stateName, 0, 0f)`), имена: `Boss_P{Phase}_{Idle|Run|Attack|Hit|Jump}`, `Boss_Death`, `Boss_P3_SuperAttack`. Все имена в контроллере присутствуют — расхождений нет.

## 4. VFX

`Assets/Prefabs/HyenaBoss.prefab` содержит ссылки на все три эффекта (поля HyenaBossController):
- phaseFlashPrefab → `Assets/Prefabs/VFX/VFX_BossPhaseFlash.prefab`
- groundMarkerPrefab → `Assets/Prefabs/VFX/VFX_BossGroundMarker.prefab`
- meteorImpactPrefab → `Assets/Prefabs/VFX/VFX_BossMeteorImpact.prefab`

## 5. Проверки

- Разбор YAML клипов и склейка GUID↔кадры: PowerShell-скрипт, 17/17 клипов сверены.
- `unity_compile_check`: compiled; ошибок компиляции в Editor.log нет (файловая проверка, не запуск Unity).
- Проверка импорта клипа в Unity (batch) и просмотр анимации в движении НЕ выполнены: требуется закрытый Unity + согласование batch-прогона с Tech Lead / Level Designer.
