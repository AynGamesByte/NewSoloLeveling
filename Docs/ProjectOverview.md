# NewSoloLeveling — описание текущего проекта

**Дата снимка: 15 ноября 2026 года.** Документ описывает текущую рабочую копию,
включая незакоммиченные изменения перерождения, порталов и экономики.
Это карта существующей игры перед полировкой, а не утверждение о готовности релиза.
Отдельный список проблем, кандидатов на оптимизацию и уборку: [ProjectAudit.md](ProjectAudit.md).

Источники: runtime-код, конфигурации, префабы, сохранённые сцены, настройки проекта
и read-only проверка открытой ForestTest через UnityMCP в рамках этого аудита.
Старые отчёты использованы как контекст; их результаты не считаются новым прогоном.
Фактический баланс задаётся `.asset` и Inspector overrides, а не только defaults в C#.

## 1. Что представляет собой игра

Существующая реализация — одиночная 3D-игра от третьего лица с блочным R15-персонажем,
боем на оружии, парированием, прокачкой и коллекционированием брейнротов.
Визуальная подача сочетает Roblox-подобных персонажей, яркий хаб и шесть стилизованных биомов.
Основной рабочий мир находится в **ForestTest**, несмотря на тестовое имя файла.

Текущая игровая петля:

1. Игрок появляется в хабе, выбирает оружие и выходит в мир либо использует портал.
2. Сражается с брейнротами: обычные/сильные атаки, комбо, блок, парирование, прыжки и дэши.
3. Получает боевой XP; после смерти противника остаётся подбираемый экземпляр брейнрота.
4. Переносит до пяти экземпляров, устанавливает их в восемь загонов базы или меняет местами.
5. База во время игры копит общий запас XP; игрок собирает его на специальной площадке.
6. Тратит очки уровней на четыре характеристики у станции прокачки.
7. С уровня 20 может переродиться: сбросить уровень/текущий XP ради постоянного бонуса опыта.
8. Продолжает проходить более высокоуровневые биомы и усиливать персонажа.

В хабе есть визуальные магазины, премиальные витрины, лидерборд и стенды.
Само наличие этих объектов не подтверждает действующую торговлю, платежи или сетевой рейтинг.
В исследованном `Assets/Game/Scripts/Runtime` нет вызовов GamePush для этих игровых сценариев.
Текущая экономика брейнротов работает через XP, без продажи и улучшения экземпляров.

## 2. Техническая основа

| Область | Подтверждённое состояние |
|---|---|
| Unity | `6000.3.6f1`, ревизия `bbb010bdb8a3` |
| Платформа открытого Editor | WebGL; готовность конкретного браузерного билда этим аудитом не проверена |
| Рендер | Universal Render Pipeline `17.3.0`; открытый Editor использует PC_RPAsset, WebGL default quality имеет индекс 0 |
| UI | uGUI `2.0.0`; технический HUD на `UnityEngine.UI.Text`, новые окна/плашки используют TMP |
| Ввод | Input System `1.18.0`; `activeInputHandler: 1` |
| Тесты | Unity Test Framework `1.6.0` |
| Навигация | AI Navigation `2.0.9` установлен; текущие `EnemyAI` и `BrainrotEnemy` двигаются через CharacterController |
| Анимация игрока | Generic R15 Avatar, общий контроллер и наборы замен клипов |
| Отклик | More Mountains Feel, собственные CombatFeedback/CombatVisualPool и авторские пресеты |
| Платформенный SDK | GamePush в `Assets/Plugins/GamePush`, включая сцену ожидания инициализации |
| Editor bridge | `com.coplaydev.unity-mcp` из Git; установленную ревизию фиксирует packages-lock |

В manifest также присутствуют ProBuilder, Timeline, VFX Graph, Post Processing,
Visual Scripting и Multiplayer Center. Установленный пакет не равен используемой игровой функции.
Собственный runtime пока находится в predefined assembly `Assembly-CSharp`, Editor-код — в Editor assembly.
Отдельная asmdef создана для EditMode-тестов; перенос runtime в новые assemblies не требуется для чтения проекта.

Источники: [ProjectVersion](../ProjectSettings/ProjectVersion.txt),
[manifest](../Packages/manifest.json), [lock](../Packages/packages-lock.json),
[Player Settings](../ProjectSettings/ProjectSettings.asset).

## 3. Сцены и настоящий путь запуска

| Сцена | Назначение и состояние |
|---|---|
| [ForestTest](../Assets/Game/Scenes/ForestTest.unity) | Текущий рабочий мир: хаб, шесть биомов, спавнер, база, порталы, прогрессия и перерождение |
| [CombatTest](../Assets/Game/Scenes/CombatTest.unity) | Арена боевых проверок с Player и TrainingSentinel; также пока указана игровой сценой сборки |
| [PrismSimulatorHub](../Assets/Game/Scenes/PrismSimulatorHub.unity) | Отдельная сцена авторинга/просмотра хаба |
| [StarlightHub](../Assets/Game/Scenes/StarlightHub.unity) | Другой вариант сцены хаба; наличие не означает использование в основном игровом маршруте |
| [AwaitInit](../Assets/Plugins/GamePush/InitScene/AwaitInit.unity) | GamePush bootstrap: ожидает `GP_Init.Ready`, затем загружает сцену с индексом 1 |
| `Development/WeaponFitting` | Сцены подгонки оружия, не основной мир |
| `Scenes/Backups`, `Samples` | Резервные копии и демонстрационные/просмотровые сцены; назначение проверять отдельно |

**Важное расхождение:** сохранённый [EditorBuildSettings](../ProjectSettings/EditorBuildSettings.asset)
содержит только `AwaitInit → CombatTest`. **ForestTest в этот список не включена**;
live Editor также сообщает для неё `buildIndex = -1`.
Прямой Play в открытой ForestTest и запуск стандартной сборки сейчас ведут по разным маршрутам.

Практический вход для работы над текущей игрой: открыть `Assets/Game/Scenes/ForestTest.unity`
в Unity указанной версии и использовать Play в Editor. Перед игровыми проверками учитывать
существующие локальные сохранения; не стирать PlayerPrefs для удобства проверки.
Не запускать builders для обычного открытия уже готовой сцены.

На момент read-only проверки ForestTest была открыта в Edit Mode, `isDirty = false`.
В ней 15 корней, 28 251 GameObject, из них 15 646 activeInHierarchy; missing scripts не обнаружены.
Эти числа описывают структуру сцены, а не FPS, draw calls или размер итогового билда.

Активные корни: `Player`, `Third Person Camera`, `Combat Feedback`, `Combat HUD`,
`Lighting`, `UI EventSystem`, `Brainrot Spawns`, `CubeBiomes_World`,
`PrismHub_Compact_80x64`, `Brainrot Economy`.
Сохранены выключенными: `Training platform`, `TrainingSentinel`, `Forest_Level`, `MyForestNew`, `Cube`.
Выключенное содержимое — кандидат на разбор, но не автоматически безопасный кандидат на удаление.

## 4. Карта каталогов

| Путь | Что здесь находится |
|---|---|
| `Assets/Game/Scripts/Runtime/Combat` | Бой, HP, стойкость, характеристики и прогрессия |
| `Assets/Game/Scripts/Runtime/Controllers` | Игрок, камера, оружие, AI, спавн, порталы и станции |
| `Assets/Game/Scripts/Runtime/Configuration` | Типы ScriptableObject для баланса, оружия, рига и визуальных профилей |
| `Assets/Game/Scripts/Runtime/Presentation` | Анимационный адаптер, HUD, окна, телеграфы и боевые эффекты |
| `Assets/Game/Scripts/Runtime/Brainrots` | Каталог, экземпляры, экономика, переноска, база, лут и соответствующий UI |
| `Assets/Game/Scripts/Editor` | Импорт, первоначальное авторство, редакторские окна и проверки |
| `Assets/Game/Configs` | Реальные балансные assets, loadouts, профиль прогрессии и каталог брейнротов |
| `Assets/Game/Animations` | Подготовленные `.anim`, общий Animator controller и overrides |
| `Assets/Game/Art`, `Environment`, `Materials`, `Shaders` | Исходные модели, окружение и визуальные ресурсы |
| `Assets/Game/Prefabs` | Персонажи, противники, UI, окружение, эффекты и предметы |
| `Assets/Game/Tests/Editor` | NUnit EditMode-тесты собственной игры |
| `Assets/Game/Documentation`, `Docs` | Инструкции по системам и история конкретных изменений |
| `Tools` | Внешний Blender/Roblox pipeline, исходные инструменты, отчёты разработки |
| `Captures` | Скриншоты, галереи и доказательства прошлых проверок |
| `Backups`, `Assets/Game/Scenes/Backups` | Резервные копии разных этапов; не путать с текущей сценой |
| `Library`, `Temp`, `Logs`, `UserSettings` | Генерируемое/локальное состояние Unity; не первоисточник игровой архитектуры |

Основные namespace — `SoloLeveling.Combat` и `SoloLeveling.Brainrots`.
В текущем дереве собственного кода 66 runtime `.cs` и 108 Editor `.cs`, включая редакторские проверки.

## 5. Как связаны основные системы

```text
Input System → PlayerController ─────────────┐
Решения AI → BrainrotEnemy / EnemyAI ────────┤
                                           ↓
CharacterCombat ↔ CombatAnimationController → Animator
                → HitDetection → CharacterCombat.ReceiveHit → Health + Posture
                → CombatFeedback / CombatUI / телеграфы

Смерть врага → боевой XP → CharacterProgression → очки → CharacterStats
            → BrainrotLootOnDeath → BrainrotPickup → BrainrotWorldController
            → BrainrotEconomy → пять слотов переноски / восемь загонов
            → общий банк XP → BrainrotExperienceCollector → CharacterProgression

CharacterServiceStation → окно прокачки / окно перерождения
PortalEndpoint ↔ PortalEndpoint → перенос игрока и восстановление положения камеры
```

Оружие, противники и прогрессия используют общие Health/Posture/CharacterCombat.
Визуальный брейнрот, боевой противник и предмет инвентаря — разные представления:
наличие каталожной записи или display prefab не означает наличие отдельного AI или точки спавна.

## 6. Бой, оружие и анимации

[CharacterCombat](../Assets/Game/Scripts/Runtime/Combat/CharacterCombat.cs) владеет фазами атаки,
буфером комбо, защитой, парированием, дэшем, реакциями, добиванием и возрождением.
Атаки проходят Windup → Active → Recovery по фактическому `Animator.normalizedTime`.
Проверка контакта выполняется в LateUpdate; изменение скорости клипа меняет и реальный момент попадания.
Парирование использует отдельные часы `Time.time`, а не прогресс анимации атаки.

[HitDetection](../Assets/Game/Scripts/Runtime/Combat/HitDetection.cs) читает Blade Base/Tip обеих рук,
проверяет движение контакта между кадрами, препятствия и уже поражённые цели.
Один взмах не наносит повторный урон одной цели; для многоконтактных атак врага список сбрасывается
при переходе в следующее активное окно. Направленное расширение контакта задаётся `tipExtension`.
Текущая реализация включает разные формы запросов; старое описание «только капсула» неполно.

HP и стойкость независимы. Posture накапливается от ударов и блока, при заполнении вызывает слом,
затем восстанавливается; скорость обычного восстановления зависит от доли оставшегося здоровья.
Параметры `allowDeathblow` и `brokenDamageMultiplier` позволяют различать правила sentinel и брейнротов.
У брейнротов слом используется как окно стана/повышенного урона вместо обязательного мгновенного добивания.

Базовые настройки парирования в CharacterCombat: окно 0,18 с, обычный cooldown 0,48 с,
контактный допуск закрывающего кадра до 1/30 с. Длительное удержание ПКМ не открывает новое окно.
После успеха и после пустого нажатия действуют разные условия повторного парирования;
актуальные изменения описаны в [ParryReliability](ParryReliability.md).
Настройки компонента конкретного персонажа могут переопределять defaults.

Доступны восемь наборов: Trident, Dual Axes, Dual Great Shield, Gauntlets,
Great Sword, Lance, Oathkeeper, Requiem. [WeaponSwitcher](../Assets/Game/Scripts/Runtime/Controllers/WeaponSwitcher.cs)
ставит смену во время действия в очередь и применяет её в допустимом состоянии.
`Configs/Weapons` хранит правила атаки; `Configs/Loadouts` связывает оружие, controller и визуалы.

В ForestTest модели уже находятся в ручных `WeaponHolder_*` под RightHand/LeftHand.
Их положение редактируется в сцене, а не автоматически восстанавливается из профиля хватки.
В CombatTest и fitting-сценах сохраняется отдельный путь через `WeaponVisualData`.
Это важное различие: удаление «старого» пути только по имени класса может сломать тестовую арену/подгонку.

Игрок использует Generic R15 с существующей иерархией костей и Avatar от R15_Base_New.
Root motion выключен; реальное перемещение выполняет CharacterController.
CombatAnimationImport/CombatMovesetBuilder подготавливают игровые клипы и корректируют пути импортированных кривых.
CombatAnimationController добавляет визуальные акценты корпуса после обработки контактов.
Брейнроты используют общие Transform-клипы `Visual/Motion`, без индивидуальных скелетных ригов.

Подробности: [Blender pipeline](../Assets/Game/Documentation/BlenderPipeline.md),
[weapon fitting](../Assets/Game/Documentation/WeaponSwitching_RU.md),
[боевые роли клипов](../Tools/CombatUpgrade/AnimationResolution.txt),
[боевой отклик](../Tools/CombatFeel/README_RU.md).
Старые разделы этих документов читать с оговорками из раздела 13 ниже.

## 7. Враги и население мира

`EnemyAI` — простой AI тренировочного противника. Основные враги мира используют `BrainrotEnemy`:
обнаружение/преследование, возвращение домой, групповые ограничения, серии, специальные атаки и реакции.
Перемещение, рывки и контакт проверяются через существующий CharacterController и физические запросы;
наличие Navigation package не означает построенной NavMesh-логики этих врагов.

Основные профили: [BrainrotBalance](../Assets/Game/Configs/Brainrots/BrainrotBalance.asset)
для уровня/ресурсов/размера/награды, [BrainrotAttacks](../Assets/Game/Configs/Brainrots/BrainrotAttacks.asset)
для атак, [BrainrotBattlegroundTuning](../Assets/Game/Configs/Brainrots/BrainrotBattlegroundTuning.asset)
для поведения и сложности. В tuning сейчас выбран Normal.
Easy/Normal/Hard/Nightmare регулируют частоту, длину связок, реакции и давление группы;
уровень врага и пресет сложности — разные оси настройки.

Набор противника включает Light/Right/Left, Air, Tornado, Bull Rush, Sweep, Frenzy, Body Slam и Heavy.
Tornado/Frenzy содержат несколько активных окон; Bull Rush подготавливается двумя отступлениями.
Общий предел одновременно атакующих задаётся tuning и дополнительно ограничивается пресетом.
Подробности: [BrainrotBattlegroundCombat](BrainrotBattlegroundCombat.md) и [BrainrotDifficulty](BrainrotDifficulty.md).

В ForestTest один `BrainrotSpawner` и восемь активных `BrainrotSpawnZone`.
Первый биом разбит на полосы уровней 1–5, 6–12 и 13–20 с population 4 каждая;
следующие полосы — 21–35, 36–50, 51–65, 66–80 и 81–100 с population 12 каждая.
Это общий заданный лимит 72 жителей по всем зонам, а не 72 одновременно симулируемых врага.

В первом биоме 12/10/10 точек соответственно, в каждом следующем — 32.
`allowEmpowered` включён только у Forest Depths; это отдельный режим усиленных жителей,
не каталожная мутация предмета.
Включён `useBiomeWindow`: спавнер держит интерес к текущему биому и соседям,
определяя номер по координате Z. Дальние жители могут засыпать, сохраняя место/состояние.
Первичное заполнение и восполнение после смерти различаются; диспетчер делает не более одной попытки спавна за кадр.
Сцена задаёт интервал пересмотра населения 30 с; логика дополнительных интервалов находится в
[BrainrotSpawner](../Assets/Game/Scripts/Runtime/Controllers/BrainrotSpawner.cs).
Разделение «подготовленная популяция / активные жители / спящие жители» важно для будущих замеров.

## 8. Мир, база и порталы

`CubeBiomes_World` содержит лес → хвойный лес → осенний лес → зимний лес → мёртвый лес → вулканическую зону.
Каждый участок занимает 250 м по Z; общие границы маршрута Z=13…1513.
Текущая пространственная композиция использует `Spatial_Rework`, ориентиры, поднятые поляны и боковые подходы.
Геометрия авторится в Editor и хранится в сцене/префабах; runtime-генератора всего мира нет.
Для редактирования ориентироваться на [BiomeSpatialRework](../Assets/Game/Documentation/BiomeSpatialRework_RU.md),
а более старые ForestLevel/BiomeRoute использовать как историю предыдущих проходов.

Хаб расположен в `PrismHub_Compact_80x64` перед началом мира. В live сцене подтверждены
восемь активных `BrainrotBaseSlot`, две `CharacterServiceStation`, один сборщик XP
и двенадцать активных `PortalEndpoint` — шесть пар хаб/биом.
Порталы имеют явную ссылку `destination` и точку появления, используют общий hold-E ввод.
`TryTeleport` проверяет доступность персонажа, дистанцию и связь, переносит CharacterController,
сбрасывает накопленное движение и вызывает `CameraController.SnapToPlayer`.
Проверки требований уровня или оплаты в текущем `PortalEndpoint` нет.

Открытие прокачки/перерождения также проходит через общий контроллер взаимодействий.
Станции находятся на существующих `UpgradeEngine` и `RebirthReactor`, радиус по умолчанию 3,4 м.
Статическая сцена и ручные изменения имеют приоритет перед старыми JSON-планами расстановки.

## 9. Каталог, переноска и пассивный XP

В `Prefabs/Characters/Brainrots` находится 70 боевых префабов.
Каталог `Configs/Brainrots/EscapeWave` содержит 88 definitions: 87 импортированных и локальную Tim Cheese.
Разница количеств ожидаема: каталог включает самостоятельные display-представления и дополнительные виды.
`BrainrotDatabase` связывает definition ID с данными/визуалом; `BrainrotInstance` хранит уникальный ID экземпляра.
Редкости: Common, Uncommon, Rare, Epic, Legendary, Mythical, Cosmic.

`BrainrotLootOnDeath` создаёт pickup после смерти противника. Экономический уровень добычи начинается с 1
и отделён от боевого уровня врага. Pickup имеет ограниченный lifetime, отображает оставшееся время.
`BrainrotWorldController` выбирает ближайшее допустимое действие и удерживает E 0,45 с;
отпускание, смена цели/слота или выход из зоны сбрасывают удержание. Одно нажатие — одно действие.

Пять слотов переноски постоянны: Z/X выбирают позицию, пустое место не уплотняет список.
Подбор использует выбранную свободную позицию либо первую свободную.
У загона возможны установка, снятие в пустой слот или обмен с выбранным экземпляром.
При смерти игрока переносимые предметы выпадают с сохранением instance ID.

В ForestTest `BrainrotEconomy.experienceMode = true`. Установленные предметы копят единый банк XP;
носимые не зарабатывают, офлайн-начисления нет. Целая часть собирается при входе на площадку
«ОПЫТ БАЗЫ», дробь остаётся. Банк ограничен `int.MaxValue`.
Базовая формула: `clamp(2 × log10(1 + baseIncomePerSec), 1, 15)`, затем особое округление
до двух ненулевых цифр после запятой; поэтому минимальное положительное значение сейчас 1,11 XP/с.
Источник настройки: [BrainrotExperienceBalance](../Assets/Game/Configs/Brainrots/BrainrotExperienceBalance.asset).

Мутации и экономические уровни экземпляра не увеличивают текущий XP-доход.
Старые поля денег, модификаторов, продажи, улучшения и коллекции сохранены для совместимости/старого режима.
Старый `BrainrotEconomyUI` есть в сцене, но выключен; B-окно и денежный HUD не являются активным интерфейсом.
World-плашки и hotbar используют редактируемые префабы в `Prefabs/UI/Brainrots`, включая `WordlUI_BR_INFO`.
Детали миграции каталога: [BrainrotCatalogImport](BrainrotCatalogImport.md).

## 10. Характеристики, уровни, перерождение и сохранение

Четыре характеристики — Strength, Dexterity, Posture, Vitality; reference/start значение в конфиге 10.
Vitality добавляет 10 максимального HP за очко сверх reference, Posture — 5 ёмкости стойкости,
Dexterity — 2% к урону парирования по стойкости за очко. Требования и масштабирование урона
конкретного оружия хранятся в WeaponData. Рост максимумов не лечит и не воскрешает персонажа.

Dexterity уже влияет и на скорость действий: прогресс до предела рассчитан на 100 очков сверх reference.
Текущие пределы конфига: атака ×2,15, скорость дэша ×1,5, дистанция дэша ×2, скорость прыжка ×1,25.
Бег отдельно интерполируется в PlayerController от базовой скорости к `maximumRunSpeed` (default 25).
Клавиша T ограничивает бег базовым значением, сохраняя остальные бонусы скорости.
Старое утверждение в документации, что прогрессия вообще не увеличивает скорость, уже неверно.

XP до следующего уровня: `100 + 50 × (level − 1)`, по 1 свободному очку за уровень.
Уровень не распределяет статы автоматически. Расчёт массового получения уровней ограничен двоичным поиском,
а не циклом на каждый уровень. Дизайнерского максимума уровня не задано; есть технический предел int.

Перерождение доступно при уровне ≥20 и требует подтверждения в окне.
Текущий `TryRebirth` сбрасывает **только уровень до 1, целый и дробный текущий XP до 0**.
Характеристики, уже распределённые и свободные очки сохраняются.
Счётчик увеличивается; множитель получаемого опыта — `1 + RebirthCount × 0.5`.
Бонус применяется один раз внутри `AddExperience`, включая боевой и собранный с базы опыт.
Банк до сбора, брейнроты, оружие и сцена транзакцией перерождения не сбрасываются.

| Система | Локальное сохранение |
|---|---|
| CharacterProgression | `NewSoloLeveling.CharacterProgression.v1`: уровень, XP/половинка XP, свободные очки, четыре стата, счётчик перерождений |
| BrainrotEconomy | `NewSoloLeveling.Brainrots.v1`, схема JSON v2: переноска, загоны, общий банк и поля совместимости |
| Миграция экономики v1 | Исходный JSON сохраняется под `.LegacyV1` либо уникальным ключом при конфликте; деньги не конвертируются в XP |

Это локальный PlayerPrefs, а не подтверждённая облачная синхронизация GamePush.
Прогрессия сохраняется после начисления/распределения/перерождения и на lifecycle-событиях;
экономика — после транзакций, периодически и на lifecycle-событиях.
Неподдерживаемое/повреждённое сохранение блокирует автоматическую перезапись соответствующей системой.
Два JSON-ключа сохраняются отдельно; межсистемной атомарной транзакции общего сейва нет.
Положение игрока, выбранное оружие и текущие HP не входят в перечисленную схему прогрессии.

Источники: [CharacterProgression](../Assets/Game/Scripts/Runtime/Combat/CharacterProgression.cs),
[CharacterStats](../Assets/Game/Scripts/Runtime/Combat/CharacterStats.cs),
[BrainrotEconomy](../Assets/Game/Scripts/Runtime/Brainrots/Economy/BrainrotEconomy.cs),
[инструкция прогрессии](../Assets/Game/Documentation/CharacterProgression.md).

## 11. Ввод и интерфейс

| Действие | Текущий ввод |
|---|---|
| Движение / обзор | WASD / мышь |
| Лёгкая атака, продолжение комбо | новое нажатие ЛКМ |
| Сильная атака | Shift + ЛКМ |
| Блок / новое окно парирования | удержание / новое нажатие ПКМ |
| Дэш / прыжок | левый Alt + направление / Space |
| Захват цели | Tab |
| Оружие | 1–8, также NumPad |
| Выбор переносимого брейнрота | Z/X |
| Подбор, загон, портал, станция | удержание E |
| Ограничить бег базовой скоростью | T |
| Закрыть окно / освободить мышь | Esc; вне окна ЛКМ снова захватывает мышь |
| Прокачка / перерождение в ForestTest | только соответствующая станция; C/G и HUD shortcut отключены |
| Диагностика | R вызывает Respawn всех зарегистрированных CharacterCombat; F8 выдаёт тестовую прогрессию при включённом флаге |

Игровой ввод в основном читается напрямую через Keyboard/Mouse.current;
карта UI в `ProjectInput.inputactions` обслуживает EventSystem.
Поддержка Input System сама по себе не подтверждает полный gamepad/touch сценарий.
Окна прокачки и перерождения блокируют боевой ввод и освобождают курсор, но не останавливают игровой мир.
В тестовых сценах сохранены клавиатурные пути открытия, зависящие от `openFromWorldOnly`.

Интерфейс состоит из слоёв разных этапов разработки: CombatUI с HP/стойкой/целью/debug,
стилизованное окно прокачки `RobloxProgressionView`, отдельное `RebirthInterface`,
hotbar и world-плашки брейнротов. Статические иерархии сохранены в сцене/префабах;
runtime-компоненты связывают состояние, обновляют подписи и управляют открытием.
Полная миграция старого Combat HUD на новую визуальную систему пока не выполнена.
В текущей ForestTest `enableTestProgression = true`: F8 и кнопка TestLevelBoost остаются включены.
Текст Combat telemetry также активен. Это фактические отладочные возможности текущего снимка,
а не предложение включать их в финальный игровой интерфейс.

## 12. Сборка, инструменты и проверки

[CombatWebGLBuild](../Assets/Game/Scripts/Editor/CombatWebGLBuild.cs), меню
`Tools/Combat/Build WebGL Smoke Player`, собирает **только CombatTest** в `Build/WebGL`
с `BuildOptions.Development`. Он задаёт свой массив сцен и не повторяет `AwaitInit → CombatTest`
из общих Build Settings. Это smoke-инструмент боевого прототипа, а не готовый рецепт сборки текущего мира.
Для полировки в браузере сначала нужно согласовать целевую сцену/цепочку bootstrap и формат проверочного билда.

Editor-инструменты уже есть для импорта оружия/анимаций, подгонки хватов, authoring UI,
каталога, поведения брейнротов, биомов, хаба и порталов. Команды Apply/Author/Build/Rebuild
могут менять или сохранять assets и сцены. Они не нужны для обычного Play и не равнозначны Validate/Inspect.
Повторное авторство анимаций может заменить ручные правки существующих `.anim`, сохранив их GUID.

| Проверки | Что покрывает существующий код |
|---|---|
| CombatConfigurationTests | Оружие, атаки, ресурсы и конфигурация персонажей |
| BrainrotBattlegroundConfigurationTests | Атаки/поведение/сложности брейнротов |
| BrainrotZoneSchedulingTests | Планирование популяции и очереди зон |
| BrainrotEconomyTests | Предметы, операции экономики, XP, сохранение и совместимость |
| CharacterRebirthTests | Перерождение, бонус XP, сохранение прогрессии |
| RobloxProgressionPresentationTests | Ссылки/структура представления прогрессии |
| `Scripts/Editor/Tests` | Собственные Play Mode runners: бой, контакты, движение, оружие, парирование, AI и прогрессия |

EditMode assembly: `NewSoloLeveling.Combat.EditModeTests`, запускается через Unity Test Runner.
Проверки используют SerializedObject/reflection, чтобы runtime оставался в существующей assembly.
Основной боевой runner: `Tools/Combat/Run Play Mode Checks`; отдельные команды находятся
в `Tools/Combat` и `Tools/Brainrots`. Это редакторские сценарии, а не гарантия браузерного поведения.
В рамках подготовки этого документа тесты/сборка не запускались; свежие live-наблюдения и ограничения
аудита перечислены в [ProjectAudit](ProjectAudit.md). Числа PASS в старых отчётах относятся к прошлым снимкам.

## 13. Где искать подробности и чему не доверять без сверки

| Документ | Как использовать сейчас |
|---|---|
| [ARCHITECTURE](../ARCHITECTURE.md) | Полезная карта раннего ядра; устарели список build scenes, число/режим зон, отсутствие инвентаря и сохранений |
| [ART_STYLE](../ART_STYLE.md) | Сохраняет ограничения рига/стиля; описание UI и окружения не охватывает все последующие проходы |
| [DEVELOPMENT_WORKFLOW](../DEVELOPMENT_WORKFLOW.md) | Инструменты и порядок проверок; конкретные прошлые результаты не считаются актуальным QA |
| [CharacterProgression](../Assets/Game/Documentation/CharacterProgression.md) | Актуальные станции, перерождение и persistence; ранний раздел про отсутствие роста скорости уже расходится с кодом |
| [BrainrotEconomy](BrainrotEconomy.md) | Актуальный hold-E/XP режим; фраза об отсутствии сохранения персонажа устарела после добавления persistence |
| [CompactForestHub](CompactForestHub.md) | Композиция и история размещения; фраза «механики порталов не добавлялись» относится к тому этапу |
| [WeaponSwitching](../Assets/Game/Documentation/WeaponSwitching_RU.md) | Полезна для holders/хватов; ранние ограничения про неиспользуемые air/dodge/следующие удары уже устарели |
| [CombatUpgrade](../Tools/CombatUpgrade/README_RU.md) | История боевого контракта; параметры парирования и формы контакта сверять с текущим кодом/ParryReliability |
| [BiomeSpatialRework](../Assets/Game/Documentation/BiomeSpatialRework_RU.md) | Карта текущей композиции; старые замеры популяции/производительности не переносить на сегодняшний снимок |
| [BrainrotPolishReview](BrainrotPolishReview.md) | Отчёт конкретного прохода; не общий статус готовности проекта |

Иерархия достоверности: текущие сцена/префабы/config + код → актуальная инструкция системы → исторический отчёт.
Этот обзор служит общей точкой входа; детали отдельных систем остаются в существующих документах.

## 14. Где менять конкретные вещи

| Намерение | Основной источник |
|---|---|
| Урон/требования/окна конкретного оружия | `Configs/Weapons`, `WeaponData`, назначенные клипы |
| Положение оружия в ForestTest | ручные WeaponHolder в Player этой сцены |
| Окно парирования и правила блока | `CharacterCombat` + компонент персонажа + WeaponData |
| Рост HP/стойкости/скоростей/стоимость уровня | `Configs/CharacterProgression.asset`, `CharacterStats`, `PlayerController` |
| Правила перерождения | `CharacterProgression`; представление — `CharacterRebirthUI`/`RebirthInterface.prefab` |
| Сложность/ритм врагов | `BrainrotBattlegroundTuning.asset`, `BrainrotCombatTuning`, `BrainrotEnemy` |
| Уровень/размер/награда врага | `BrainrotBalance.asset` и настройки BrainrotSpawnZone |
| Плотность и доступность населения | сцена `Brainrot Spawns`, `BrainrotSpawnZone`, `BrainrotSpawner` |
| Доход базы XP | `BrainrotExperienceBalance.asset`; установка/сбор — экономика и world-компоненты |
| Добавить вид брейнрота | definition/database + display prefab; отдельно проверить combat prefab и пулы спавна |
| Портал/точка появления | парные PortalEndpoint/arrivalPoint в сцене |
| Маршрут/окружение | `CubeBiomes_World`, authored prefab instances и их overrides |
| Окно/плашка | `Prefabs/UI/Roblox`, `Prefabs/UI/Brainrots` и привязки сценового Canvas |
| Стартовая сцена сборки | EditorBuildSettings/Build Profile, Init.cs и собственный CombatWebGLBuild |

При последующих правках сохранять GUID, `.meta`, Inspector assignments, ID предметов/загонов,
Generic R15 paths, ручные holders и совместимость локальных сохранений.
Разбор устаревшего содержимого и порядок подготовки к полировке вынесены в [отдельный аудит](ProjectAudit.md).
