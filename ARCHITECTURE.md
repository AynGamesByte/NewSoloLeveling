# NewSoloLeveling: карта текущего проекта

Аудит 29.10.2026. Источники: код и ассеты `Assets/Game`, manifest/lock,
live UnityMCP. Это карта существующего прототипа, не план новых систем.

## Техническая основа

Unity 6000.3.6f1; активная платформа WebGL; URP 17.3.0; uGUI 2.0.0;
Input System 1.18.0; Test Framework 1.6.0; AI Navigation 2.0.9 установлен,
но существующий `EnemyAI` перемещается CharacterController, не NavMeshAgent.
UnityMCP подключён пакетом `com.coplaydev.unity-mcp` с git main; точную
установленную ревизию проверять по packages-lock, не обновлять автоматически.
Runtime и Editor пока используют predefined assemblies; не разделять их
новыми asmdef только ради тестов.

## Поток игровых данных

`PlayerController` / `EnemyAI` / `BrainrotEnemy` → `CharacterCombat` → Animator через
`CombatAnimationController` → normalizedTime в `CharacterCombat.LateUpdate`
→ `HitDetection` → `CharacterCombat.ReceiveHit` → `Health` / `Posture`.
`CombatFeedback` и `CombatUI` показывают результат. `CameraController`
обрабатывает обзор от третьего лица, захват цели и коллизию камеры.
Боевой отклик подключён к установленному Feel через authored MMF_Player-пресеты
в `Prefabs/Effects/CombatFeelPresets.prefab`. `CombatFeelTarget` управляет штатными
Feel squash/flash на персонаже; `BrainrotKnockback` даёт короткий CC-отскок.
CombatFeedback остаётся единственным владельцем hit stop и адаптером камеры.
[Настройки и проверка](Tools/CombatFeel/README_RU.md).

| Область | Существующие компоненты и данные |
|---|---|
| Бой | CharacterCombat: фазы, combo buffer, guard/deflect, dodge, air attack, deathblow, respawn |
| Контакт | HitDetection: sweep капсулы вдоль Blade Base/Tip, две руки, исключение повторного урона за взмах, environment linecast |
| Ресурсы | Health: урон/смерть; Posture: накопление, слом, восстановление с зависимостью от HP |
| Характеристики и прогрессия | CharacterStats / CharacterProgression / CharacterProgressionData; четыре характеристики, XP, уровни, свободное распределение очков, CharacterProgressionUI |
| Брейнроты и спавн (04.11.2026) | BrainrotEnemy / BrainrotBalanceData; ходьба, агр, тычок и AoE через Transform-клипы Animator без рига; BrainrotSpawnZone и один BrainrotSpawner с общей очередью |
| Конфигурация | WeaponData / AttackDefinition / DodgeDefinition; WeaponLoadoutData; WeaponVisualData; CombatRigData |
| Экипировка | WeaponSwitcher: 8 наборов, очередь смены, Animator override, модели рук |
| Представление | CombatAnimationController, CombatFeedback, CombatUI, WeaponGripHandle |

Исходники — `Assets/Game/Scripts/Runtime/{Combat,Controllers,Configuration,Presentation}`,
namespace `SoloLeveling.Combat`. Баланс находится в `Assets/Game/Configs`,
а не только в значениях по умолчанию C#.

## Сцены, префабы, UI

- `Assets/Game/Scenes/CombatTest.unity` — арена, Player и TrainingSentinel;
  единственная включённая сцена в EditorBuildSettings на дату аудита.
- `Assets/Game/Scenes/ForestTest.unity` — рабочая сцена с хабом, Forest_Level
  и лесным продолжением. С 04.11.2026 `Brainrot Spawns` содержит 32 точки,
  одну зону Common L1–5 и лимит 12 живых врагов. Старт и пополнение идут через
  общую очередь (1 появление / 2 с, проверка дефицита / 30 с). TrainingSentinel
  сохранён выключенным. Player, камера, feedback и authored HUD сохранены;
  HUD показывает ближайшего/захваченного врага.
- `Prefabs/Characters/{Player,TrainingSentinel}.prefab` — общие боевые компоненты.
  В ForestTest оружие — ручные holders под RightHand/LeftHand;
  в CombatTest применяется профильная схема. Отличия сохранять.
- `Prefabs/Characters/Brainrots` — 70 префабов из пяти импортированных FBX;
  общий Imphenzia atlas и Animator с Transform-клипами. Уровни и XP используют
  существующий бой/прогрессию; слом стойкости даёт 2 с стана и ×2 урон,
  вместо мгновенного добивания. [Настройки и ограничения](Tools/Brainrots/README_RU.md).
- `Prefabs/NatureForest*` — существующее окружение; `Prefabs/Monsters` и
  `Samples/GiantMonstersPackV1` — наборы монстров и preview. Наличие prefab
  не означает подключённого боевого противника или encounter-системы.
- `Development/WeaponFitting/{WeaponFitting,AllWeaponFitting}.unity` — Editor-подгонка.
  `Scenes/Backups` — резервные копии; не включать в сборку.
- `Combat HUD` — авторская сценовая иерархия Canvas ScreenSpaceOverlay,
  CanvasScaler, Image и **legacy UnityEngine.UI.Text**, ссылки в CombatUI.
  Сейчас HUD обновляется в Update. Не выполнять миграцию TMP или event-driven
  рефакторинг без отдельной задачи. Базовая прогрессия подключена к Player и обеим
  игровым сценам; `C` открывает editable uGUI-панель характеристик. Формулы временные:
  [CharacterProgression.md](Assets/Game/Documentation/CharacterProgression.md).
  Инвентарь, главное меню и сохранения между запусками пока не реализованы.

## Editor и внешние источники

`Scripts/Editor`: CombatSceneBuilder, CombatWeaponCatalogBuilder,
CombatMovesetBuilder, CombatAnimationImport, ForestLevelBuilder (partial),
ForestWeaponHoldersBuilder, WeaponGripFittingWindow, импортеры монстров,
CombatWebGLBuild и существующие проверки `Editor/Tests`.
Builders изменяют ассеты/сцены; команда «rebuild» не является read-only проверкой.

`Art` — FBX и OBJ; `Animations/Clips` — подготовленные .anim;
`Animations/Controllers` — базовый Combat.controller и overrides.
Roblox/Blender-инструменты лежат вне Assets в `Tools/RBXMonkeyBulk`.
Пайплайн: [BlenderPipeline.md](Assets/Game/Documentation/BlenderPipeline.md).

## Документы без дублирования

- Бой и текущее поведение: [Tools/CombatUpgrade/README_RU.md](Tools/CombatUpgrade/README_RU.md)
  и связанный [ContactForgiveness_RU.md](Tools/CombatUpgrade/ContactForgiveness_RU.md).
  Отдельный COMBAT.md не создаётся.
- Анимации: существующий [BlenderPipeline.md](Assets/Game/Documentation/BlenderPipeline.md).
  Отдельный ANIMATION_PIPELINE.md не создаётся.
- [ART_STYLE.md](ART_STYLE.md) — визуальные ограничения и нерешённые вопросы.
- [DEVELOPMENT_WORKFLOW.md](DEVELOPMENT_WORKFLOW.md) — команда, Skills, MCP,
  тесты, Visual QA и результаты текущей проверки.

Старые отчёты в Verification.md описывают конкретные прошлые прогоны.
Полная WebGL-сборка, реальные браузерные бюджеты, прогрессия и финальный
дизайн RPG-интерфейса этим аудитом не установлены.
