# Roblox R15 → Blender → FBX → Unity (RBXMonkey)

**Статус:** успешно проверено на R15, RBXMonkey, Blender и Unity (октябрь 2026).

## Быстрая шпаргалка

1. **Roblox Studio:** создать R15 Block Rig и получить файл анимации `.rbxm`/`.rbxmx`.
2. **Studio:** импортировать `KeyframeSequence` и открыть его на нужном R15 в Animation Editor; проверить воспроизведение.
3. **RBXMonkey:** установить Studio-плагин и Blender-аддон.
4. **Blender:** импортировать R15 (`Import Roblox (.rbxm/.rbxl)`).
5. **Studio ↔ Blender:** запустить сервер в Blender (порт `31337`) и через **Blender Sync** отправить анимацию в Blender.
6. **Blender:** преобразовать ограничения `Child Of` мешей в **Bone Parenting** приведённым ниже скриптом.
7. **Blender:** экспортировать FBX с Armature, Mesh и запечённой анимацией.
8. **Unity:** импортировать FBX, выбрать **Generic Rig**, проверить клип и движение всего тела.

> **Ключевое исправление.** RBXMonkey привязывает жёсткие части R15 через `Child Of` на соответствующую кость. В Blender всё двигается, но при обычном экспорте FBX могут двигаться кости, а геометрия — оставаться на месте. Преобразование `Child Of` → `Bone Parenting` решило эту проблему в нашем тесте.

---

## Полная методичка

### 0. Подготовка

Нужны:
- Roblox Studio с установленным **RBXMonkey / Blender Animations**.
- Blender с аддоном **RBXMonkey** (в проверенном тесте использовалась версия 3.1.2).
- R15-персонаж (желательно стандартный R15 Block Rig для первого теста).
- Готовая анимация в формате `.rbxm`/`.rbxmx`, содержащая `KeyframeSequence`.
- Unity-проект.

Полезные ссылки:
- Blender-аддон RBXMonkey: https://github.com/Cautioned/Blender-Animations-Plugin
- Плагин RBXMonkey для Studio: https://create.roblox.com/store/asset/16708835782/

Для импорта через RBXMonkey Blender может потребовать **Edit → Preferences → System → Network → Allow Online Access** и вход в Roblox через вкладку аддона. Использовать официальный вход, никому не передавать cookie и токены.

### 1. Создание и перенос R15

1. В Roblox Studio создать Baseplate.
2. Во вкладке **Avatar** добавить стандартный **R15 → Block Avatar**.
3. В Explorer выбрать `Rig` → `Save to File` → `R15.rbxm`.
4. В Blender открыть `N → RBXMonkey → Import Roblox (.rbxm/.rbxl)` и выбрать этот файл.
5. Проверить, что появились **Armature** и отдельные 15 частей тела.

### 2. Импорт готовой Roblox-анимации в Studio

1. Импортировать скачанный `.rbxm`/`.rbxmx` в Studio (`Import Roblox Model` или иной пункт импорта модели/файла соответствующей версии Studio).
2. Найти объекты с типом **KeyframeSequence** (иконка ромба), например `GuardPose`.
3. Для теста создать и сохранить любую пробную анимацию на R15 через **Animation Editor** — так появится место для сохранённых анимаций.
4. В использованной версии Studio сохранённые анимации R15 находились в `ServerStorage → RBX_ANIMSAVES → Rig`. Скопировать туда нужный `KeyframeSequence` из импортированного пакета (например, из `Cinderlore_F1 → EditableClips`). Если структура в новой версии Studio отличается, искать рядом с только что сохранённой тестовой анимацией.
5. Выбрать R15, открыть **Animation Editor → ⋯ → Load**, выбрать импортированный клип и проверить движение в Studio.

**Важно:** целиком вложенная папка пакета под `AnimSaves` не означает, что редактор увидит анимации внутри неё. Нужен конкретный `KeyframeSequence` в папке сохранённых анимаций для рига.

### 3. Передача анимации из Studio в Blender

1. В Blender открыть `N → RBXMonkey` и нажать **Start Server**, порт `31337`.
2. В Roblox Studio открыть RBXMonkey → вкладка **Blender / Blender Sync**, подключиться к `localhost:31337` (при необходимости разрешить локальное HTTP-соединение).
3. Для `Rig` убедиться, что **PrimaryPart** — `HumanoidRootPart`, а у `HumanoidRootPart` включён **Anchored**. Это устранило ошибку `Rig PrimaryPart is not anchored!`.
4. В плагине выбрать нужную сохранённую анимацию и использовать экспорт через **Blender Sync / Export to Blender** (не путать с `Legacy Import`).
5. В Blender проверить, что риг воспроизводит анимацию целиком; проверить наличие ключей/Action.
6. Сохранить исходный `.blend`, затем сделать резервную копию, например `RobloxAnimTest_Unity.blend`.

**Диагностика:** `Failed to export animation to Blender` — общее сообщение, сначала проверить запущенный сервер и именно Blender Sync. Если кости двигаются, но части тела неподвижны после FBX, перейти к следующему шагу.

### 4. ОБЯЗАТЕЛЬНО: исправление `Child Of` перед экспортом FBX

У импортированных мешей, например `r15.model/LeftUpperArm.MeshPart`, в **Object Constraints** может стоять:

- Type: `Child Of`
- Target: `_r15_Armature` (точное имя может отличаться)
- Bone: `LeftUpperArm`
- Influence: `1.000`

В нашем тесте обычный FBX сохранил движения костей, но не движения мешей. Сработала замена каждого такого ограничения на **Bone Parenting**. В копии `.blend` открой **Scripting → New**, вставь код и нажми **Run Script**:

```python
import bpy
from mathutils import Matrix

# RBXMonkey Child Of → Bone Parenting для жёстких частей R15.
# Работает по объектам Mesh с Child Of на кость Armature.
# Запускать в КОПИИ исходного .blend.

if bpy.context.object and bpy.context.object.mode != 'OBJECT':
    bpy.ops.object.mode_set(mode='OBJECT')

bpy.context.view_layer.update()
depsgraph = bpy.context.evaluated_depsgraph_get()
parts = []

# Сохраняем рассчитанную мировую матрицу ДО изменения привязок.
for obj in list(bpy.data.objects):
    if obj.type != 'MESH':
        continue

    for con in obj.constraints:
        if (
            con.type == 'CHILD_OF'
            and con.target
            and con.target.type == 'ARMATURE'
            and con.subtarget in con.target.pose.bones
        ):
            world = obj.evaluated_get(depsgraph).matrix_world.copy()
            parts.append((obj, con, con.target, con.subtarget, world))
            break

print(f'Found {len(parts)} Roblox body parts')

for obj, con, armature, bone_name, world in parts:
    obj.constraints.remove(con)
    obj.parent = armature
    obj.parent_type = 'BONE'
    obj.parent_bone = bone_name
    obj.matrix_parent_inverse = Matrix.Identity(4)
    obj.matrix_world = world
    bpy.context.view_layer.update()
    print(f'{obj.name} -> {bone_name}')

print('Conversion complete. Check animation before exporting.')
```

После выполнения:
1. Перейти в Layout и воспроизвести анимацию.
2. Убедиться, что положение и движение всех 15 частей сохранились.
3. Проверить выбранный меш: в **Object Constraints** больше нет исходного `Child Of`; присутствует привязка к кости через **Parent**.
4. Если детали сместились — отменить изменения или открыть резервную копию; **не экспортировать сломанный риг**.

**Ограничение:** скрипт рассчитан на **жёсткие R15 MeshPart**, а не на произвольные skinned-монстры. Он обрабатывает все Mesh с подходящим `Child Of` в сцене — поэтому запускать только в изолированном тестовом файле, либо в дальнейшем добавить фильтрацию по конкретному ригу.

### 5. Экспорт FBX из Blender

`File → Export → FBX (.fbx)`:

| Параметр | Значение |
|---|---|
| Object Types | **Armature**, **Mesh** |
| Scale | `1.00` |
| Forward / Up | `-Z Forward` / `Y Up` |
| Apply Unit | ON |
| Armature → Add Leaf Bones | **OFF** |
| Animation → Bake Animation | **ON** |
| Animation → NLA Strips | **OFF** |
| Animation → All Actions | **OFF** (когда нужна одна активная Action) |
| Animation → Simplify | `0` |

Убедиться, что нужная Action активна на риге. Если включена **Selected Objects**, выделить и Armature, и **все** меши R15 (иначе оставить эту галочку выключенной и контролировать состав сцены).

Экспортировать, например, как `RobloxAnimTest_Fixed.fbx`.

**Контрольная проверка:** импортировать FBX в новую пустую сцену Blender и нажать Play. Двигаться должны **и кости, и меши**.

### 6. Unity

1. Перетащить FBX в `Assets` Unity.
2. Выбрать FBX → Inspector → **Rig**.
3. `Animation Type = Generic`, `Avatar Definition = Create From This Model`, нажать **Apply**.
4. Вкладка **Animation** → `Import Animation = ON`.
5. Запустить Preview клипа и проверить все части тела.
6. При необходимости создать Animator Controller с этим клипом и проверить в сцене.

### 7. Признаки успеха / типовые ошибки

- ✅ В Studio анимация двигает весь R15.
- ✅ В Blender до конвертации весь R15 двигается через `Child Of`.
- ✅ После скрипта в Blender движения и позы сохраняются.
- ✅ В повторно импортированном FBX движутся **все меши**, а не одни кости.
- ✅ Unity воспроизводит клип на **Generic**-риге.

Если после FBX движется только голова или только кости — сначала проверить наличие **Child Of вместо Bone Parenting**, а не переделывать анимацию и не переходить на Mixamo.

### 8. Что ещё нужно проверить для масштабного производства

- Несколько клипов на одном и том же R15 (правильные имена Action, отдельные FBX/экспорт клипов).
- Массовая конвертация без ручного повторения.
- Смена оружия и брони, привязка аксессуаров.
- Отличающиеся от R15 риги мобов и боссов — для них может понадобиться другой способ привязки.
- Лицензия купленных Roblox-анимаций/моделей должна **явно допускать использование в Unity/за пределами Roblox**, включая коммерческий релиз.

---

**Главный результат эксперимента:** Roblox-анимация → RBXMonkey → Blender → Bone Parenting → FBX → Unity успешно работает на тестовом R15.
