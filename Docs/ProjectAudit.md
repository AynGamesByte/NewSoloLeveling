# Аудит перед полировкой

Дата: **15 ноября 2026**. Снимок текущей рабочей копии, включая незакоммиченные изменения. Карта систем и игрового цикла находится в [ProjectOverview.md](ProjectOverview.md).

Это список выявленных проблем и кандидатов на дальнейшую работу. В рамках аудита **не удалялись ассеты, не менялись код, сцены, настройки и сохранения**.

## 1. Что проверено и чего эти выводы не доказывают

- Прочитаны исходники основных runtime-систем, конфигурация сборки, существующие документы, структура игровых и сторонних ассетов.
- Через реально подключённый UnityMCP проверен `C:/Users/user/NewSoloLeveling`, Unity `6000.3.6f1`, target `WebGL`.
- Editor находился в Edit Mode, был готов к работе; активная `ForestTest` была сохранена (`isDirty=false`).
- Через Unity API посчитаны объекты/компоненты и зависимости `AssetDatabase.GetDependencies("Assets/Game/Scenes/ForestTest.unity", true)`.
- Проверены Resources, зависимости нескольких demo-папок, import Read/Write у моделей и текстур из зависимостей ForestTest.
- Отдельный запрос Console вернул **0 ошибок**. Есть предупреждения про отрицательный scale BoxCollider и ограничения font size/style.
- **Не запускались** Play Mode, автоматические тесты, сборка, браузерный прогон и запись Profiler. Существующие отчёты тестирования не выдаются за результат этого аудита.

Обозначения:

| Статус | Значение |
|---|---|
| Подтверждено | Наблюдается в исходнике, настройке, dependency graph или текущей сцене |
| Кандидат | Есть конкретный источник затрат/старого содержимого, но необходимость изменения требует проверки |
| Требует замера | Нельзя назвать bottleneck или обещать выигрыш без профилирования |

Все размеры ниже — **размер исходных файлов на диске**, MiB = 1 048 576 байт. Размеры папок включают `.meta`; размеры зависимостей/Resources — сами ассеты. Это **не размер download, .data, GPU/CPU-памяти или итоговой сборки**. Отсутствие в зависимостях одной сцены не доказывает, что файл не нужен: возможны другие сцены, Resources, загрузка строкой, Editor-инструменты и генерация контента.

## 2. Приоритеты

| Очерёдность | Задача | Почему раньше остального |
|---|---|---|
| P0 | B01: согласовать production-сцену, GamePush init и build entry point | Сейчас обычная сборка и smoke-builder запускают тестовый контент |
| P0 | C01–C02: отделить тестовую выдачу уровней, массовый respawn и telemetry | Диагностика доступна в текущем gameplay-контуре |
| P1 | O01: разобрать demo Resources | Есть подтверждённый путь попадания демонстрационных данных в Player |
| P1 | C03–C04: архивировать старые слои мира и scene backups | Самый заметный накопленный контент; сначала нужны границы безопасного удаления |
| P1 | Q01: исправить 10 зеркальных BoxCollider | Реальные предупреждения физики в активном окружении |
| P1 | O02–O03: снять baseline окружения и HUD | Большой объём геометрии и подтверждённая работа UI каждый кадр |
| P2 | O04–O07: saves, economy events, spawn, labels | Оптимизировать только при заметном в профайлере вкладе |
| P2 | C05–C09: привести в порядок legacy, инструменты и документы | Уменьшить путаницу, сохранив воспроизводимость и совместимость |

`P0` означает «разобраться до следующей сборки для игроков», а не «в этом аудите доказан краш». Очерёдность не является разрешением автоматически удалить перечисленные файлы.

## 3. Сборка и запуск

### B01 — основная сцена расходится с build configuration — подтверждено

- Открытая игровая сцена: [ForestTest.unity](../Assets/Game/Scenes/ForestTest.unity), `buildIndex=-1`.
- [EditorBuildSettings.asset](../ProjectSettings/EditorBuildSettings.asset): включены только `Assets/Plugins/GamePush/InitScene/AwaitInit.unity` и `Assets/Game/Scenes/CombatTest.unity`.
- GamePush `Init.cs` загружает сцену с индексом `1`; сейчас это `CombatTest`.
- [CombatWebGLBuild.cs](../Assets/Game/Scripts/Editor/CombatWebGLBuild.cs), `ResumePending`: собирает только `CombatSceneBuilder.ScenePath`, то есть `CombatTest`, с `BuildOptions.Development`. Этот путь обходится без `AwaitInit`.
- Активного переопределяющего Build Profile при чтении API не обнаружено.

**Следующий шаг:** определить один production entry point и отдельный явно названный smoke-путь. У текущего GamePush-перехода нужно сохранить ожидаемый порядок сцен либо заменить зависимость от индекса контролируемым способом. Проверка: запуск собранного Player с чистого старта действительно приводит в основной мир, SDK и управление инициализируются.

Название `ForestTest` само по себе не основание для удаления или немедленного переименования: это текущая основная сцена, на путь ссылаются инструменты.

### B02 — WebGL baseline ещё не оформлен — подтверждено / требует замера

Текущие значения, прочитанные через Editor API:

| Параметр | Значение |
|---|---|
| Compression | Brotli |
| Decompression fallback | Off |
| Data caching | On |
| Strip Engine Code | On |
| Managed Stripping | Minimal |
| Exceptions | ExplicitlyThrownExceptionsOnly |
| Initial / maximum memory | 32 / 2048 MB |
| Growth | Geometric |

Это не предложение заменить все настройки шаблонным «оптимальным» пресетом. Сначала нужен Build Report правильной сцены, измерение пиков памяти и загрузки, проверка SDK/сериализации при усилении stripping. В persistence есть `try/catch`, поэтому отключение exceptions без анализа нежелательно. Заголовки сервера для Brotli в этом аудите не проверялись.

Editor сейчас использует quality `PC` и `PC_RPAsset`, но в [QualitySettings.asset](../ProjectSettings/QualitySettings.asset) default для WebGL — индекс `0`. Значения Editor нельзя автоматически считать настройками будущего браузерного Player. Development-сборку не следует использовать как финальный download baseline: Unity отдельно описывает отличие её размера от release. [Unity 6.3: Distribution size and code stripping](https://docs.unity3d.com/6000.3/Documentation/Manual/webgl-distributionsize-codestripping.html).

При последующей настройке можно оформить проверенные параметры небольшим Editor-меню; добавлять универсальный optimizer или новые пакеты ради этого аудита не требуется.

## 4. Оптимизация: конкретные места

### O01 — демонстрационные Resources — подтверждено, P1

В `Assets/Vefects/Flipbook VFX URP/Demo/Resources/` найдено **17 ассетов, 36,57 MiB исходников**. Ни один не входит в dependency graph ForestTest, но это runtime-папка Resources, а не Editor Resources.

Крупные примеры:

- `Environment/Textures/T_VFX_Grid_01_Texture.tga` — около 12 MiB.
- `Environment/Textures/T_VFX_Grid_01_Normal.tga` — около 10,85 MiB.
- `Environment/Textures/T_VFX_Grid_01_Masks.tga` — около 5,12 MiB.
- Также есть demo-персонаж, материалы, шейдеры и фон.

Ассеты в Resources включаются в Player и без ссылок из сцен. Это подтверждённое основание проверить лишнее build-содержимое, **но не обещание уменьшить загрузку ровно на 36,57 MiB**. [Unity 6.3: Introduction to the Resources system](https://docs.unity3d.com/6000.3/Documentation/Manual/LoadingResourcesatRuntime.html).

Дополнительные группы для выборочного разбора:

| Папка | Найдено | Исходный размер | Ограничение |
|---|---:|---:|---|
| `Assets/TextMesh Pro/Examples & Extras/Resources` | 30 ассетов | 2,13 MiB | Проверить обращения и зависимости шрифтов перед выносом |
| `Assets/AllIn1VfxToolkit/ParticlePresets/Resources` | 6 ассетов | 1,75 MiB | Нужны инструментам authoring; есть `Resources.LoadAll` в Editor |
| `Assets/AllIn1VfxToolkit/Shaders/.../Resources` | Есть shader-ассеты | — | Не удалять пачкой: toolkit обращается к шейдерам по строковому имени |
| `Assets/Plugins/GamePush/Resources` | 30 ассетов | 0,89 MiB | Инфраструктура SDK, не классифицировалась как мусор |

**Действие:** вынести именно demo-набор после проверки загрузчиков и обратных ссылок, сохранить возможность восстановления. **Проверка:** список Packed Assets и размер release-сборки до/после, работа используемых боевых VFX и SDK.

### O02 — большой мир и тени — объём подтверждён, bottleneck не измерен

Снимок сохранённой ForestTest в Edit Mode:

| Метрика | Значение |
|---|---:|
| GameObjects, включая неактивные и раскрытые prefab instances | 28 251 |
| GameObjects activeInHierarchy | 15 646 |
| Renderer-компоненты, включая неактивные | 23 917 |
| Активные и включённые Renderer | 11 659 |
| Из них с shadowCastingMode не Off | 11 457 |
| Из них на GameObjects с isStatic=true | 11 463 |
| Уникальные shared materials активных Renderer | 65 |
| Collider-компоненты всего / активные и включённые | 4 721 / 2 163 |
| LODGroup | 0 |
| Missing MonoBehaviour scripts в открытой сцене | 0 |

Это **не число draw calls**, не число видимых в кадре объектов и не runtime-популяция врагов. Враги спавнятся при игре; frustum culling, batching и тени меняют стоимость конкретного кадра.

Главные объёмные корни: `CubeBiomes_World` — 22 706 объектов / 20 315 Renderer с учётом неактивных; `PrismHub_Compact_80x64` — 3 182 / 2 708.

Уже есть хорошая основа: 11 487 material slots активных Renderer используют всего **4 материала** `SoloLeveling/Atlas World Studs`. В PC URP asset включён SRP Batcher. Не следует начинать с создания нового атласа или объединения всего мира в один mesh.

**Замер:** хаб, густой лес, граница биомов и вид вдоль длинного маршрута; CPU main/render, GPU, batches/SetPass, shadows, culling, physics. При подтверждённой стоимости — уменьшать тени мелкого декора, вводить разумные группы/дистанции для окружения, рассматривать LOD отдельных тяжёлых объектов. Объединение проверять на ухудшение culling и работу коллайдеров/порталов. Профилировать качество реального WebGL Player, а не только PC в Editor.

### O03 — CombatUI формирует строки каждый кадр — подтверждено, эффект требует замера

[CombatUI.cs](../Assets/Game/Scripts/Runtime/Presentation/CombatUI.cs), `Update`, строки примерно 24–68:

- Каждый кадр форматирует HP/posture, оружие, состояние противника, debug-телеметрию, часть prompts.
- Текст телеметрии включает animation percentage, поэтому регулярно меняется, а не только повторно присваивается.
- Live `Combat HUD/Combat telemetry`: объект активен, `Text.enabled=true`; компонент CombatUI также активен.

**Действие:** отделить диагностический блок; обновлять числовые подписи при изменении отображаемого значения или с ограниченной частотой. Оставить плавные fillAmount и привязку marker к камере там, где это нужно.

**Проверка:** GC Alloc и UI rebuild в спокойном хабе и бою до/после; цифры здоровья, lock-on, prompts и телеграфы остаются своевременными. Простое скрытие Text без изменения Update не устранит форматирование строки.

### O04 — частые синхронные сохранения — подтверждено, P2

- [CharacterProgression.cs](../Assets/Game/Scripts/Runtime/Combat/CharacterProgression.cs): `AddExperience`, `TrySpendPoint`, `TryRebirth` вызывают `SaveAutomatically`; в сохранении есть JSON и `PlayerPrefs.Save`.
- [BrainrotEconomy.cs](../Assets/Game/Scripts/Runtime/Brainrots/Economy/BrainrotEconomy.cs): `Commit` сохраняет сразу; `Update` дополнительно сохраняет каждые 10 секунд; есть save на pause/quit/disable. Экспорт копирует inventory и slots в новые структуры.

**Кандидат:** dirty flag и объединение близких save-запросов, если профайлер покажет спайки при сериях наград/перекладывании. Не откладывать критические операции вслепую: сначала определить допустимое окно потери данных и поведение при закрытии вкладки.

**Проверка:** профиль серии убийств/переносов, корректная загрузка после rebirth, миграция старого save, закрытие/возврат приложения. Текущие защиты повреждённых сохранений и backup старого формата сохранить.

### O05 — общий economy Changed на пассивном доходе — подтверждено, P2

[BrainrotEconomy.cs](../Assets/Game/Scripts/Runtime/Brainrots/Economy/BrainrotEconomy.cs), `Update` и `TickIncome`: доход считается раз в 0,25 секунды; при изменении накопленного XP вызывается общий `Changed`.

Его слушают [BrainrotHotbarUI](../Assets/Game/Scripts/Runtime/Brainrots/UI/BrainrotHotbarUI.cs), [BrainrotBaseSlot](../Assets/Game/Scripts/Runtime/Brainrots/World/BrainrotBaseSlot.cs) и carry-контур [BrainrotWorldController](../Assets/Game/Scripts/Runtime/Brainrots/World/BrainrotWorldController.cs), хотя состав инвентаря от дохода не меняется. Проверки id уже предотвращают пересоздание visual на каждом тике.

**Кандидат:** разделить уведомления о структуре инвентаря и накопленном доходе либо добавить проверки изменившихся данных. При 5 hotbar slots и 8 base slots это может оказаться небольшой стоимостью — не вводить event bus без замера.

### O06 — появление врагов, предметов и визуальных моделей — кандидат, P2

- [BrainrotSpawnZone.cs](../Assets/Game/Scripts/Runtime/Controllers/BrainrotSpawnZone.cs), `TrySpawn`: проверки позиции физикой и `Instantiate` prefab.
- [BrainrotEnemy.cs](../Assets/Game/Scripts/Runtime/Controllers/BrainrotEnemy.cs), `OnDeath`: отложенный `Destroy` трупа.
- [BrainrotPickup.cs](../Assets/Game/Scripts/Runtime/Brainrots/World/BrainrotPickup.cs), [BrainrotVisual.cs](../Assets/Game/Scripts/Runtime/Brainrots/World/BrainrotVisual.cs): создание pickup/model, обход renderers, замена/удаление visual.

**Замер:** первые входы в биомы, переход порталом, серия убийств с оставленным loot. Уже есть ограничение до одной попытки spawn за кадр, а живые далёкие враги сохраняются и деактивируются. Начинать с проверки тяжёлого prefab/инициализации; pooling нужен только при заметных спайках и понятном сбросе HP, AI, событий, модификаторов и срока жизни предмета.

### O07 — world labels и поиск interaction target — кандидат низшего приоритета

[BrainrotInfoView.cs](../Assets/Game/Scripts/Runtime/Brainrots/UI/BrainrotInfoView.cs) обновляет поворот и scale видимых табличек в LateUpdate. [BrainrotWorldController.cs](../Assets/Game/Scripts/Runtime/Brainrots/World/BrainrotWorldController.cs), `FindNearest`, каждый кадр обходит зарегистрированные pickups, slots, portals и stations.

Оба механизма ограничены: у табличек есть distance/front culling и редкий TTL update; у взаимодействий используются списки, а не глобальный scene search. Оптимизировать при воспроизводимом большом числе loot/labels: например, уменьшить частоту поиска цели, сохранив проверку дистанции в момент действия. Сейчас 8 слотов, 12 endpoint и 2 станции сами по себе не оправдывают spatial index.

### O08 — контент и import budget — сначала Build Report

`Assets` занимает примерно **1 937 MiB исходников**. Крупнейшие папки: Vefects 529,12; Game 489,39; Feel 412,42; Layer Lab 250,85; AllIn1VfxToolkit 138,44 MiB.

В dependency graph ForestTest — 2 016 путей; среди Assets около 271,38 MiB из Game, 28,00 из Prefabs, 17,64 из Vefects, 4,14 из AllIn1VfxToolkit. Это не точная build closure: здесь есть исходники/служебные зависимости, а Resources, общие настройки и все code assemblies требуют отдельного учёта.

Кандидаты на проверку в Packed Assets: `Assets/Game/Animations/Clips` (169,63 MiB всей папки), шрифт `Assets/Game/UI/RobloxProgression/RobloxCyrillic.asset` (8,09 MiB исходного asset), flipbook-текстуры Explosion/Dust/Impact. Не сокращать анимационные кривые без проверки hit windows и weapon contacts; не уменьшать шрифт без проверки кириллицы.

Полезный отрицательный результат: у **10 ModelImporter и 172 TextureImporter** из dependency graph ForestTest не найдено включённого Read/Write. Массово «выключать Read/Write для ускорения» здесь нечего. Это не проверка всех procedural meshes или встроенных данных `.asset`.

## 5. Тестовое, legacy и кандидаты на архив

### C01 — тестовая прогрессия реально включена — подтверждено, P0

[CharacterProgressionUI.cs](../Assets/Game/Scripts/Runtime/Presentation/CharacterProgressionUI.cs): `enableTestProgression`, F8 в `Update`, `GrantTestLevels` и тестовая кнопка. Live ForestTest: **enableTestProgression=true**; кнопка привязана к `Combat HUD/ProgressionWindow/SafeArea/WindowFrame/WindowArt/TestLevelBoost`.

Это не изолированный EditMode-тест: функция живёт в runtime и использует обычный XP/сохранение. Следующая задача — явное development-ограничение и выключенное production-состояние. Проверить клавишу и кнопку в release, а штатные уровни и rebirth оставить работающими.

### C02 — массовый respawn и prototype HUD — подтверждено, P0/P1

[PlayerController.cs](../Assets/Game/Scripts/Runtime/Controllers/PlayerController.cs), строки 91–92: при `R` вызывается `Respawn()` для `CharacterCombat.All`; compile-time development guard отсутствует. Условие работает в обычном input-контуре при захваченном курсоре и незаблокированном UI.

[CombatUI.cs](../Assets/Game/Scripts/Runtime/Presentation/CombatUI.cs) содержит training-тексты, debug-телеметрию, список 8 оружий и сообщения вроде `RETURNING TO TRAINING`. **Не удалять CombatUI целиком**: он также обслуживает здоровье, posture, target/readout, feedback и prompts. Выделить только диагностические элементы и устаревшие подписи.

Клавиша `T` переключает базовую скорость и документирована как существующая функция; не считать её мусором без решения по дизайну.

### C03 — старые слои непосредственно внутри основной сцены — подтверждено

| Неактивный root | Объектов вместе с root | Предварительный статус |
|---|---:|---|
| `Forest_Level` | 1 284 | Старый вариант мира; выключается BiomeRouteSceneBuilder |
| `TrainingSentinel` | 112 | Старый тренировочный противник; проверить ссылки CombatUI/тестов |
| `Training platform` | 40 | Тренировочная геометрия |
| `MyForestNew` | 29 | Сохранённый вариант окружения; назначение уточнить перед удалением |
| `Cube` | 1 | Неактивный вспомогательный объект; проверить ссылки |

Внутри биомов также сохранены большие отключённые `Trees`, `Vegetation`, `Plots`, `Paths`, `Rocks`, `NaturalProps`, `Details`. [BiomeSpatialRework.cs](../Assets/Game/Scripts/Editor/BiomeSpatialRework.cs), `BeginSpatialZone`/блок около строки 118, явно выключает эти группы при замене композиции. Только старые `Trees` в шести биомах содержат **4 637 объектов**.

Неактивные объекты не равны CPU-работе в Update. Здесь первичны сложность сцены, сериализация и удерживаемые ссылки на контент. **Не удалять все inactive objects:** закрытые UI-окна, info labels, VFX и dormant actors имеют рабочее назначение.

**Действие:** сформировать список конкретных заменённых групп, проверить ссылки из активных компонентов и authoring scripts, сохранить отдельный восстановимый архив, затем точечно убрать из основной сцены через Editor. Сравнить dependency graph, загрузку и память до/после, проверить маршруты и порталы.

### C04 — резервные и альтернативные сцены — хорошие кандидаты на архив

| Место | Объём | Статус и рекомендуемое действие |
|---|---:|---|
| `Assets/Game/Scenes/Backups` | 16 сцен, 97,26 MiB с meta | Не входят в dependency graph ForestTest; вынести из импортируемого Assets после согласования хранения |
| `Assets/_Recovery` | 4 сцены, 41,00 MiB | Crash/recovery-копии; проверить уникальные несохранённые результаты, затем архивировать |
| `Assets/Game/Scenes/StarlightHub.unity`, `PrismSimulatorHub.unity` | Альтернативные сцены | Не включены в текущий build list; сохранить как исторические варианты или явно обозначенные образцы |
| `Assets/Game/Development/WeaponFitting` | 1,68 MiB | Полезный стенд подгонки оружия, не runtime ForestTest; оставить как development content при необходимости |
| `Assets/Game/Samples/GiantMonstersPackV1` | 0,24 MiB | Preview-сцена и MonsterAnimationPreview; можно вынести, если просмотр пака больше не нужен |

Удаление этих сцен не даёт автоматически такой же экономии в сборке: большинство не включено в build list и не является Resources. Основной выигрыш — порядок, размер checkout/import и удобство поиска.

### C05 — сторонние demo-папки: разбирать выборочно

| Место | Исходный размер | Что мешает удалению целиком |
|---|---:|---|
| `Assets/Feel/FeelDemos` | 162,30 MiB | В ForestTest используются 6 WAV из Barbarians/Sounds |
| `Assets/Feel/FeelDemosURP` | 35,65 MiB | Используется `Strike/Sounds/FeelStrikeHit.wav` |
| `Assets/Feel/FeelDemosHDRP` | 27,42 MiB | Зависимостей ForestTest не найдено; кандидат после проверки других сцен и tooling |
| `Assets/Layer Lab/GUI Pro-CasualGame/Scenes/DemoScene.unity` | 30,71 MiB | Demo-сцена не нужна текущему build list, но весь пакет объявлять неиспользуемым нельзя |
| `Assets/AllIn1VfxToolkit/Demo & Assets` | Часть toolkit | Используемые эффекты и шрифты; см. CombatVisualSetup, HubSignAuthoring, PrismFestivalVfxLibrary |
| `Assets/TextMesh Pro/Examples & Extras` | Образцы TMP | Проверить Resources и fallback-цепочки перед выносом |

Для Feel сохранены реальные ссылки на `FeelBarbarianHit.wav`, `FeelBarbariansAttack1.wav`…`Attack5.wav`, `FeelStrikeHit.wav`. [CombatFeelSetup.cs](../Assets/Game/Scripts/Editor/CombatFeelSetup.cs) также загружает их по конкретным путям. [RobloxProgressionSetup.cs](../Assets/Game/Scripts/Editor/RobloxProgressionSetup.cs) использует исходный Lato из MMTools/Demos при authoring.

Поэтому даже перенос используемого ассета с сохранением GUID может сломать повторный запуск генератора, который знает старый строковый путь. Выборочный перенос сопровождается обновлением таких ссылок и проверкой инструмента. Лицензии и provenance стороннего контента сохранить.

### C06 — старая денежная экономика и UI — legacy, но ещё связанный

[BrainrotEconomy.cs](../Assets/Game/Scripts/Runtime/Brainrots/Economy/BrainrotEconomy.cs) поддерживает старую денежную ветку рядом с текущим XP mode. [BrainrotEconomyUI.cs](../Assets/Game/Scripts/Runtime/Brainrots/UI/BrainrotEconomyUI.cs) и `BrainrotSellPricing` всё ещё связаны вызовами; в ForestTest компонент старого UI присутствует, но неактивен.

Разбирать отдельно:

1. Старая презентация: B-window, sale/upgrades/денежные тексты — кандидаты на снятие после проверки остальных сцен.
2. Save migration: `pendingLegacyJson`, `LegacyBackupKey`, import старых данных — **не удалять как бесполезный legacy**. Это защита прогресса игроков/тестовых профилей.
3. Старые поля данных и API — удалять только вместе с call sites, тестами и правилами совместимости, а не по одному файлу.

`BrainrotExperienceBalance` принимает legacy modifier arguments ради совместимости, при этом они не меняют текущие rates. Это полезно явно документировать при будущей чистке API.

### C07 — устаревшие поля и fallback-код — низкий приоритет

- [PlayerController.cs](../Assets/Game/Scripts/Runtime/Controllers/PlayerController.cs): `acceleration` и `braking` помечены как legacy serialized tuning, текущий runtime их не читает. Они вводят в заблуждение в Inspector. Сначала скрыть/пометить устаревшими, затем проверить authoring и serialized usage перед удалением.
- [CombatFeedback.cs](../Assets/Game/Scripts/Runtime/Presentation/CombatFeedback.cs): `InitializeLegacy` создаёт процедурные звуки и AudioSource. Это **живой fallback**, вызываемый несколькими путями; название Legacy не делает его dead code. Удаление допустимо после проверки всех feedback bindings и сознательного отказа от fallback.
- [EnemyAI.cs](../Assets/Game/Scripts/Runtime/Controllers/EnemyAI.cs) обслуживает старый тренировочный контур; в ForestTest найден на неактивном TrainingSentinel. CombatTest пока остаётся build-сценой, поэтому считать EnemyAI неиспользуемым преждевременно.

### C08 — authoring scripts и внешние инструменты

В `Assets/Game/Scripts/Runtime` — 66 C# файлов; в дереве `Assets/Game/Scripts/Editor` — 108, включая проверки. Доля Editor-кода отражает историю итераций, но не равна runtime-нагрузке.

Семейство `ForestLevelBuilder` — несколько partial-файлов (`ForestLevelBuilder`, `Composition`, `Layout`, `Polish`, `Extension`, `Review`, `ExtensionReview`), работавших со старым `Forest_Level`. Более поздние Biome/Prism/Portal/Brainrot authoring-процедуры продолжают задавать текущий контент. Нельзя удалить один partial-файл без проверки общих методов, меню и callers.

**Следующий шаг:** пометить меню генераторов как «текущие», «исторические», «диагностика»; исторические процедуры сохранять отдельно с инструкцией, для какого снимка сцены они предназначены. Сначала сделать это, затем решать, какие генераторы больше не нужны.

За пределами Assets:

| Место | Назначение / размер | Рекомендация |
|---|---|---|
| `Tools/ForestLevel/Legacy`, `LegacyOpenArea` | Предыдущие процедуры / около 0,08 MiB | Явные кандидаты на исторический архив; выигрыш в понятности |
| `Tools/CombatUpgrade/Before*.zip` | Две резервные копии, около 15,1 MiB | Объединить политику хранения backups, не удалять автоматически |
| `Tools/RBXMonkeyBulk` | Pipeline импорта/экспорта, локальные `.build_tools`, вложенный `.git`; 58,18 MiB локально | Отделить исходники/лицензии от локальных инструментов; не считать pipeline ненужным из-за Lua/Roblox |
| `Tools/GiantMonsters`, `Tools/PurchasedGiantMonsters` | Blender/source/import/provenance | Сохранять исходники и происхождение контента, даже если они не нужны Player |
| `Captures` | 620 файлов, 241,10 MiB | Оставить последние эталонные кадры/отчёты, старые итерации архивировать по задаче |
| `Backups` | ZIP-копии вне Assets, около 8,26 MiB | Уже не импортируются Unity; вопрос политики хранения, а не FPS |

Это размеры локальной рабочей папки, а не размер tracked Git-истории. `Library`, `Temp`, `Logs`, `obj`, сборки и сгенерированные `.csproj/.sln` в чистку исходников не включались. Их наличие нормально; `.gitignore` уже содержит стандартные исключения. Чистка Library не оптимизирует игру и вызывает повторный импорт.

### C09 — документация описывает несколько разных поколений проекта

- [ARCHITECTURE.md](../ARCHITECTURE.md) полезен как историческая карта, но отстаёт от текущих сцен, persistence и нового gameplay loop.
- [BrainrotEconomy.md](BrainrotEconomy.md) содержит устаревшее утверждение об отсутствии отдельного сохранения персонажа: теперь оно есть в CharacterProgression.
- [CharacterProgression.md](../Assets/Game/Documentation/CharacterProgression.md) местами говорит, что progression не влияет на скорость; текущие CharacterStats/PlayerController используют DEX/action-speed и скорость бега.
- `Assets/Game/Documentation/WeaponSwitching_RU.md` хранит старое описание ограничений air/dodge; runtime и moveset authoring уже развились.
- `.agent/STATE.md` содержит последовательные исторические задачи и взаимно устаревшие заметки; это память работы, не спецификация игры.

Новые [ProjectOverview.md](ProjectOverview.md) и [этот аудит](ProjectAudit.md) дают точку входа для текущего снимка. Старые design/verification-документы полезно оставить с датой/статусом, а спорные правила сверять с кодом и Inspector. Не заменять историю разработкой «идеального» описания, которого в проекте ещё нет.

## 6. Подтверждённые предупреждения сцены

### Q01 — отрицательный scale у BoxCollider

Console сообщает `BoxCollider does not support negative scale or size`. Read-only обход нашёл **10 активных BoxCollider с отрицательной компонентой lossyScale** в `CubeBiomes_World/01_Forest_250m`:

- `Spatial_Rework/Groundcover_Banks/Understory bank 02`: по 2 `LeftCrag_Stone02` в `Anchor boulder` и `Anchor boulder (1)` — 4 collider.
- Аналогичные объекты в `Understory bank 08` — ещё 4.
- `Points_Of_Interest/01_Lake_Waterfall_River/Rocks framing/LeftCrag_Stone02 (1)` и `(2)` — 2.

**Действие:** сохранить зеркальный внешний вид, перенести/переавторить collider на transform с корректным масштабом. Проверить фактическую форму, проходы и столкновение персонажа. Здесь нельзя просто сделать scale положительным и считать задачу выполненной: изменится композиция.

### Q02 — legacy-текст и font warnings

В Console есть `Font size and style overrides are only supported for dynamic fonts`. Конкретный источник всех сообщений не локализован; без stack/context нельзя приписывать их одному шрифту. Проверить старые UnityEngine.UI.Text/TextMesh и font bindings при UI-полировке. Это не доказательство проблемы TMP или необходимости миграции всего HUD.

## 7. Что сохранить при чистке

- `Assets/Game/Tests/Editor` и `Assets/Game/Scripts/Editor/Tests`: это регрессионные проверки, а не автоматически лишние тестовые ассеты. Часть сценариев может требовать обновления под текущую сцену.
- Текущие `.meta`, GUID, Inspector references, save keys, миграцию и backup повреждённых/старых данных.
- Рабочие меры оптимизации: `CombatVisualPool`, NonAlloc-запросы `HitDetection`, списки `CharacterCombat.All`/pickups/portals, budget спавна, biome window и сохранение отключённых живых врагов.
- Используемые материалы, звуки и эффекты из vendor Demo, их лицензии и source/import pipeline.
- Авторские статические UI-prefab: окна не требуется заменять runtime-генерацией ради уборки.

## 8. Порядок дальнейшей работы и критерии завершения

1. **Привести запуск и development-функции к явным режимам.** Основная сборка открывает правильную сцену; F8/R/telemetry не доступны игроку, если они не часть принятого дизайна. Smoke scene остаётся отдельным стендом.
2. **Утвердить архивируемые группы.** Начать с backups/recovery и конкретных superseded-групп сцены; фиксировать manifest «что, откуда, зачем сохранено». Перенос сцен/ассетов — через Unity с сохранением GUID, либо как восстановимый архив вместе с meta; проверить строковые пути инструментов.
3. **Убрать лишние demo Resources.** Проверить ссылки и Resources.Load; сравнить Packed Assets, а не только размер папки.
4. **Снять performance baseline правильного Player.** Один и тот же маршрут/качество/сейв: хаб с заполненной базой → портал → густой лес → бой с несколькими врагами → много loot → возврат. Зафиксировать устройство, браузер, разрешение, версию сборки, warm/cold start.
5. **Выбрать один измеренный bottleneck.** Записать CPU/GPU ms, GC Alloc/frame и spikes, rendering/physics/UI counters, пиковую память и download. Целевые 60 FPS = 16,67 ms или 30 FPS = 33,33 ms выбрать под реальные устройства; это пока ориентиры, не утверждённый бюджет проекта.
6. **Внести одну логическую оптимизацию и повторить тот же замер.** Не расширять задачу на AI/рендер/сохранения одновременно. Сравнить p50/p95/p99 frame time и длинные кадры, не только средний FPS.
7. **Обновить связанные документы и точечные проверки.** После удаления должны работать ввод/бой, 6 пар порталов, обе станции, перенос и установка brainrot, накопление/сбор XP, load и rebirth. После правок сцены проверить Missing Script/ссылки и Console; после настроек WebGL — реальный браузер.

Аудит завершён на уровне анализа и документации. Замеры производительности, изменения сборочного маршрута, удаление контента и исправление перечисленных мест остаются отдельными работами; их выполнение здесь не заявляется.
