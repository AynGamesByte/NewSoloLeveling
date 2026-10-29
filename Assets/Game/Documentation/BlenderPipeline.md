# Blender → Unity: текущий пайплайн

Документ также служит ANIMATION_PIPELINE проекта; отдельная копия не создаётся.
Актуализация 29.10.2026: часть описания назначений Trident ниже относится к
первому прототипу. Текущие combo/dodge/air-роли для восьми наборов задаются
`CombatMovesetBuilder`, `Tools/CombatUpgrade/AnimationResolution.txt` и
подготовленными assets, а не только старой таблицей девяти клипов.

## Roblox R15 → Blender → Unity

Существующий инструмент переноса — `Tools/RBXMonkeyBulk` вне Assets.
Рабочая инструкция: [INSTALL_RU.md](../../../Tools/RBXMonkeyBulk/INSTALL_RU.md),
результаты прежних проверок — TEST_REPORT_RU.md в той же папке.

1. В Roblox Studio используется совместимый R15/Motor6D Model с
   HumanoidRootPart как PrimaryPart. Для bulk-экспорта KeyframeSequence
   располагаются под выбранным Rig/AnimSaves (вложенные папки разрешены).
   Кнопка не экспортирует CurveAnimation или Animation ID.
2. Существующий RBXMonkey Bulk синхронизирует выбранную Blender Armature;
   сохраняются отдельные Actions. Оригинальный и Bulk-аддоны имеют общие
   RNA-операторы, их не включают одновременно. Новая установка здесь не нужна.
3. При FBX-экспорте сохранять имена/иерархию костей, единицы и базовые позиции;
   не менять корень или переименовывать риг без проверки привязок.
4. В Unity R15_Base_New создаёт **Generic Avatar**; анимационные FBX копируют
   этот Avatar. Подготовка игровых .anim переносит пути к текущему корню и
   убирает базовое смещение. CombatMovesetBuilder делает новые action-клипы
   in-place; игровое перемещение выполняет CharacterController.
5. Сохранять существующие FBX/.meta, GUID контроллеров и ручные Forest holders.
   Для проверки импорта использовать CombatRigImportChecks/Validate Trident
   Import; перед запуском builder читать его побочные эффекты. Локальная правка
   импорта не является разрешением пересобрать обе игровые сцены.

Атаки, комбо и попадания привязаны к Animator normalizedTime и actual playback
speed. Обычного авторского takeoff/jump-клипа в источниках не обнаружено:
текущая jump-поза составлена из stance и совместимых кривых Landing.
Список временных замен и их источник —
[CombatUpgrade/README_RU.md](../../../Tools/CombatUpgrade/README_RU.md).
BASE_ANIM остаётся только в Editor-подгонке. Forest holders редактируются
непосредственно в сцене; профильная подгонка относится к другой схеме.

Live-доступ к Roblox/Blender этим аудитом не проверялся. Наличие Blender MCP
или bridge в списке инструментов не доказывает соединение с Blender.
Проверки в Unity и порядок работы команды —
[DEVELOPMENT_WORKFLOW.md](../../../DEVELOPMENT_WORKFLOW.md).

## Исходники

- `Art/Characters/R15_Base_New.fbx` — текущая модель без старого мирового смещения.
- `Art/Animations/Trident.fbx` — сохранённый исходный набор из 22 анимаций.
- `Development/WeaponFitting/BASE_ANIM.fbx` — короткая поза только для Editor-подгонки.
- `Art/Weapons/Original` и `Updated` — оба экспорта восьми видов оружия.

Модель импортирована как Generic / Create From This Model. Восемь анимационных
FBX используют Copy From Other Avatar → R15_Base_NewAvatar. У исходных FBX
сохранена иерархия, Optimize Game Objects выключен. Animator игры использует
Avatar новой модели; Humanoid и ретаргетинг не нужны.

## Подготовка анимаций

Новый экспорт использует корень `__r15_Armature`, исходный Trident —
`__r15Original_WithoutAnim_Armature`. Также в исходных клипах Trident остались
мировой сдвиг старого экспорта и смещение HumanoidRootPart.

`CombatAnimationImport` во время сборки тестовой сцены:

1. Копирует исходные анимационные кривые.
2. Привязывает пути к имени корня новой модели.
3. Приводит позицию Armature и HumanoidRootPart к базе нового экспорта.
   Движение внутри анимации сохраняется; убирается разница исходных положений.
4. Включает Loop у Idle, Walk, Run и Guard.
5. Сохраняет используемые игровые клипы в `Animations/Clips/<оружие>`.

Также поддерживаются экспорты без префикса Armature в путях кривых.
Для всех восьми наборов, управления и временных замен отсутствующих клипов
см. [WeaponSwitching_RU.md](WeaponSwitching_RU.md).

Исходный Trident.fbx не переписывается. В рантайме нет коррекции старого
смещения на 80 единиц: персонаж использует новую модель и уже подготовленные
клипы. Корпус только масштабируется до игрового роста и ставится ногами на землю.

При следующем корректном экспорте с одинаковыми корнями и базовыми позициями
та же подготовка применит нулевую поправку. Главное — сохранять структуру
скелета и имена костей.

## Назначения клипов

| Действие | Исходный клип |
|---|---|
| Idle | idle |
| Walk | WalkWeaponSide |
| Run | run |
| LightAttack | M1 1 |
| HeavyAttack | Spear Heavy |
| Guard | blocking |
| Deflect | parrying top |
| HitReaction | parried top |
| PostureBreak | parried left |

Остальные клипы остаются в исходном FBX для следующих экспериментов.
BASE_ANIM не назначается ни на одно игровое действие.

## Два варианта оружия

Original хранит старые абсолютные координаты OBJ, Updated — центрированную
геометрию в другой ориентации. Их размещение вынесено в отдельные WeaponVisualData,
а не в модель или Animator. Оба варианта можно испытывать без изменения FBX.

Weapon Grip Point — точка внутри импортированной геометрии; Grip Offset и
Grip Euler Angles — положение в ладони. Damage Base / Tip определяют рабочую
часть оружия для sweep. Масштаб кости компенсируется.

В WeaponFitting обе модели показаны в позе BASE_ANIM. Правьте сокет в Edit Mode,
сохраните хватку командой Save Selected Fitting Grip и примените в CombatTest.
Поле материала позволяет позже подключить оригинальные текстуры.

## Обновление исходников

Перезаписывайте FBX/OBJ по существующим путям с сохранением .meta.
После импорта выполните Validate Trident Import и Build or Rebuild CombatTest.
Для одной только хватки достаточно Update Weapon From TridentRig.
Отдельная сцена подгонки пересоздаётся командой Rebuild Weapon Fitting.

Удаление BASE_ANIM или всей Development/WeaponFitting не ломает игровой срез;
просто перестанут работать инструменты, использующие эту тестовую позу.

