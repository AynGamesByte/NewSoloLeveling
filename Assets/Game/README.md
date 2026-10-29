# NewSoloLeveling — Combat Prototype

Откройте `Scenes/CombatTest.unity` и нажмите Play. Сцена полностью собрана:
R15_Base_New, анимации Trident, игрок, бот, оружие, камера, интерфейс и арена.

## Структура

```text
Assets/Game/
  Art/
    Characters/              R15_Base_New.fbx
    Animations/              исходный Trident.fbx
    Weapons/Original/        первый экспорт оружия
    Weapons/Updated/         обновлённый экспорт оружия
  Animations/
    Clips/Trident/           подготовленные игровые клипы
    Controllers/             Combat.controller
  Configs/
    Characters/              TridentRig.asset
    Weapons/                 параметры игрока и бота
    WeaponVisuals/           хватка и геометрия двух вариантов трезубца
  Prefabs/Characters/        Player, TrainingSentinel
  Scenes/                    CombatTest
  Scripts/
    Runtime/                 Combat, Controllers, Presentation, Configuration
    Editor/                  генераторы, проверка импорта, Tests
  Materials/                 Characters, Environment, Effects, Weapons, UI
  Settings/                  Rendering и Input
  Development/WeaponFitting/  BASE_ANIM и отдельная сцена подгонки
  Documentation/             пайплайн и отчёт проверки
```

В `Tools/RBXMonkeyBulk` вне Assets сохранены инструменты переноса из Roblox.
Они не импортируются в игру как Unity-ассеты.

## Управление

WASD — движение; мышь — камера; Shift — бег; Space — прыжок.
ЛКМ — обычный удар; Shift + ЛКМ — сильный; ПКМ — блок / Deflect.
Tab — захват цели; Esc — курсор; R — восстановить арену.
1–8 (также NumPad) — смена оружия. Текущее оружие и раскладка показаны в HUD.
Наборы, настройки и временные замены клипов: [WeaponSwitching_RU.md](Documentation/WeaponSwitching_RU.md).

Отдельного клипа прыжка в Trident нет: физический прыжок работает, в воздухе
используется Idle. Добивание выполняется ЛКМ возле противника со сломанной
стойкостью. Бот и игрок используют общие боевые компоненты.

## Настройка

- `Configs/Characters/TridentRig.asset`: модель, исходные клипы и выбранный
  Weapon Visual. По умолчанию выбран Updated.
- `Configs/WeaponVisuals/TridentOriginal.asset` и `TridentUpdated.asset`:
  модель оружия, материал, точки хвата и попадания, масштаб, поворот.
- `Configs/Weapons/PlayerTrident.asset`, `SentinelTrident.asset`: урон, окна
  Active, скорость клипа и требования к силе.
- `CharacterCombat` на игроке: Strength, Attack Speed Multiplier, окно Deflect,
  буфер следующего удара, возрождение.
- `EnemyAI`: дистанции, скорость, частота и агрессивность.
- `CameraController`: чувствительность, сглаживание и коллизия.

Скорость удара = BaseAttackSpeed × коэффициент силы × AttackSpeedMultiplier
× PlaybackSpeed конкретной атаки. Фазы боя читаются по normalizedTime Animator:
они ускоряются вместе с клипом, в том числе при изменении скорости посреди удара.

## Подгонка оружия

1. Откройте `Development/WeaponFitting/WeaponFitting.unity` или меню
   `Tools > Combat > Open Weapon Fitting`.
2. В Edit Mode показана поза из BASE_ANIM; Play для подгонки не нужен.
   Слева Original, справа Updated.
3. Выберите Weapon Socket у нужного персонажа и поправьте положение/поворот.
4. Выполните `Tools > Combat > Save Selected Fitting Grip`.
5. Откройте CombatTest и выполните `Update Weapon From TridentRig`.
   Чтобы сменить вариант, назначьте другой Weapon Visual в TridentRig.

BASE_ANIM используется только в Development. Его можно позже удалить вместе
со сценой подгонки: игровые Animator, префабы и сборка от него не зависят.

## Инструменты и проверка

Меню `Tools > Combat`:

- Build or Rebuild CombatTest — собрать сцену и подготовить игровые клипы.
- Validate Trident Import — проверить совместимость всех исходных клипов.
- Update Weapon From TridentRig — обновить оружие без пересборки арены.
- Preview Trident Grip — изображения поз в Library.
- Rebuild Weapon Fitting — пересоздать сцену BASE_ANIM с двумя вариантами.
- Run Play Mode Checks — проверки настоящего Animator, физики, боя и ввода.
- Build WebGL Smoke Player — development-сборка CombatTest в `Build/WebGL`.

Build Settings содержит только CombatTest. Текущий результат проверен в Editor;
WebGL после реорганизации не собирался. Звуки генерируются при запуске,
исходных текстур оружия нет — используется синий металл.

Подробности импорта: [BlenderPipeline.md](Documentation/BlenderPipeline.md).
Проверка: [Verification.md](Documentation/Verification.md).

