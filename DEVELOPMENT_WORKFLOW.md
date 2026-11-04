# Разработка NewSoloLeveling с Codex

Инструкции: [AGENTS.md](AGENTS.md). Карта проекта: [ARCHITECTURE.md](ARCHITECTURE.md).
Аудит выполнен 29.10.2026; перечисленные возможности не заменяют live-проверку
в новой сессии.

## Рабочий цикл и команда

1. Главный Codex выясняет цель, текущую реализацию и релевантные изменения Git.
2. Читает подходящий установленный Skill, выбирает минимальную проверку.
3. Малую локальную задачу выполняет сам. Для самостоятельных подзадач выбирает
   специалистов из `.codex/agents`, не запускает всех шестерых автоматически.
4. Передаёт каждому цель, read/write paths, запрещённые изменения, критерии
   приёмки, доступ к Editor и ожидаемый результат. Один файл — один автор.
5. Изменения общих конфигов, Animator, сцен/prefab и зависимости интегрируются
   последовательно. Live Editor, Refresh, Play Mode, тесты и съёмка имеют одного
   владельца. Остальные специалисты в это время работают с независимыми файлами.
6. Выполняет адресные проверки, анализирует результат и сообщает реальные
   изменения, доказательства и ограничения. Все изменения остаются локальными.

Профили: combat_designer — правила/баланс и критерии; level_designer — пространство
и окружение; ui_ux_designer — uGUI и визуальное взаимодействие;
gameplay_programmer — runtime C#; qa_engineer — тесты/воспроизведение;
performance_engineer — измеренная производительность. Их границы и Skills
указаны в AGENTS и каждом TOML. Владение файлами/Editor обеспечивается
оркестратором; отдельный lock-сервис не устанавливается.

### Формат и активация агентов

Применён современный формат standalone `.codex/agents/<name>.toml` с полями
`name`, `description`, `developer_instructions` по
[официальной документации OpenAI](https://learn.chatgpt.com/docs/agent-configuration/subagents).
Модель, reasoning, разрешения и MCP наследуются от главной сессии; собственные
серверы, skills-копии и override глобального AGENTS не создаются.

Новый диагностический запуск `codex debug prompt-input` обнаружил все шесть
custom roles в схеме инструмента делегирования и загрузил проектный AGENTS.
Все TOML также разобраны Python tomllib; отдельно выполнен read-only запуск
субагента с ручной передачей профиля QA Engineer. Новая сессия приложения в
корне проекта рекомендована для надёжной загрузки новых инструкций/профилей.
Если интерфейс не предоставляет выбор custom agent по имени,
главный Codex читает соответствующий TOML и передаёт его developer_instructions
в задачу обычному субагенту. Такой запуск подтверждает работу профиля, но не
является доказательством автоматического обнаружения имени текущим интерфейсом.
Синтаксическая проверка TOML и read-only диагностический prompt CLI также не
доказывают поведение другой версии приложения. Локально обнаружен CLI 0.165.0.

## Доступные Skills: проверенный каталог

На дату аудита прочитаны metadata всех **32 официальных Unity Skills** из
`C:/Users/user/.codex/plugins/cache/unity-agent-plugin/unity/0.1.8-beta/skills/`
и всех **6 GameDev Skills** из `.agents/skills/`. Их SKILL.md доступны на диске.
Полные инструкции читаются при использовании конкретного навыка, а не все
целиком перед каждой задачей. Каталог сессии — источник актуальных путей после
обновления плагина; не зашивать версию cache в runtime или новую копию Skill.

| Группа | Skills | Применение здесь |
|---|---|---|
| GameDev | game-feel, level-design, game-ui-ux, game-ai, camera-systems, performance-optimization | Дизайн/методика по конкретной задаче; примеры других движков адаптировать к реальному Unity API |
| Editor и ассеты | unity:unity-cli, unity:unity-package-management, unity:generate-editor-search-query | CLI опционален; установленный MCP — основной доступ. Пакеты без необходимости не менять |
| UI | unity:ui, unity:ui-ugui, unity:ui-imgui, unity:ui-uitk | uGUI для игры; IMGUI для существующих EditorWindow; UITK не повод мигрировать |
| Web/рендер | unity:optimize-web, unity:urp-postprocessing, unity:validate-urp-render-graph-renderer-feature, unity:migrate-birp-to-urp | Только нужная подсистема; URP уже используется, миграция не требуется |
| Физика/навигация | unity:physics-3d-collision, unity:initialize-ai-navigation | 3D-контакты; NavMesh только для явно поставленной задачи |
| Звук/текст | unity:audio-setup-mixers, unity:optimize-audio, unity:optimize-text-mesh-pro | Проверять реальные Audio/TMP-компоненты; HUD пока legacy Text |
| Спрайты/2D | unity:2d-pixel-perfect, unity:create-2d-physics, unity:create-tile-palette-or-rule-tiles, unity:manage-sprite-atlas, unity:sprite-editor, unity:sprite-segment-3x3grid | Установлены; не применять к 3D R15 без соответствующей задачи |
| Сервисные | unity:build-live-game, unity:setup-multiplayer-services, unity:setup-vivox-voice-chat, unity:implement-in-app-purchases, unity:levelplay-unity-integration, unity:localization | Не включать услуги/монетизацию/сеть автоматически в локальный PvE-прототип |
| Специальные | unity:new-unity-project, unity:asset-transformer-toolkit, unity:build-gtk, unity:shader-graph-create-custom-node | Не создавать новый проект; Toolkit требует отдельного пакета; GTK требует Unity 6.6+, несовместим с 6.3; shader skill указывает ShaderGraph >=17.5, установлен URP 17.3 — проверять package/API перед применением |

Дополнительно доступны `unity-mcp-orchestrator`
(`C:/Users/user/.codex/skills/unity-mcp-skill/SKILL.md`) и `openai-docs` для
настройки самого Codex. Специального установленного combat-design или
Unity Test Framework Skill в исследованном каталоге нет: используются
game-feel, существующий код/тесты и реальные MCP-инструменты. Новые Skills
не создавались. Наличие навыка не означает наличие его пакетов или сервиса.

Некоторые официальные рецепты требуют Unity CLI/Pipeline. Это не причина
устанавливать второй Editor bridge. Пользовательский выбор MCP имеет приоритет;
сначала проверить эквивалент через execute_code и live API reflection.

## UnityMCP: проверка и границы

Начало сессии: `mcpforunity://instances`, `mcpforunity://editor/state`,
`mcpforunity://custom-tools`, `manage_scene(get_active/get_hierarchy)`,
`read_console(get)`. При нескольких экземплярах выбрать точный instance.
Подтвердить путь проекта, версию, active scene, dirty, ready_for_tools и
отсутствие текущего теста/компиляции. Не очищать Console ради чистого отчёта.

Реально проверено: NewSoloLeveling@2ea2681444326941, путь
`C:/Users/user/NewSoloLeveling/Assets`, 6000.3.6f1, WebGL, URP;
ForestTest, 48 корневых объектов, сохранена; Canvas ScreenSpaceOverlay.
При первичной проверке ready_for_tools=true, compilation=false, Console 0.
Выполнен read-only C# через execute_code и отражён API SerializedObject.FindProperty.

Доступны сцены/GO/components/prefabs/материалы/анимации, C# и reflection,
Console, async UTF `run_tests/get_test_job`, камера/screenshot,
Profiler/rendering stats и Blender bridge. Custom-tools перечислил 36 операций.
**Факт вызова** установлен только для операций, отмеченных в результатах ниже;
профилирование, генерация ассетов, Blender bridge и сборки здесь не проверялись.
`manage_ui` предназначен для UI Toolkit; uGUI редактируется GO/components
или адресным Editor-time C# с сохранением ссылок.

После файлового изменения C#: один необходимый Refresh/compile, затем дождаться
готовности и прочитать Console. create_script/script_apply_edits сами запрашивают
импорт — дополнительный Refresh обычно не нужен. Не импортировать в середине теста.

## Автоматические проверки

UTF **1.6.0 уже установлен**: Packages/manifest.json и live test discovery.
До настройки отдельные NUnit-тесты проекта не обнаружены; ресурс возвращал
только EditMode/PlayMode roots. Существующие `CombatPlayModeChecks` — собственный
Editor harness с реальным Animator/физикой/Input System, не NUnit-тесты.

### Быстрый слой Unity Test Framework

`Assets/Game/Tests/Editor/NewSoloLeveling.Combat.EditModeTests.asmdef` изолирует
только тесты. `CombatConfigurationTests` читает существующие ScriptableObject и
prefab через SerializedObject: ссылки клипов, нормализованные окна, порядок
combo/recovery, скорость, guard/dodge, parry/posture-конфигурацию обоих персонажей.
Не инстанцирует персонажей, не вызывает setters/OnValidate, не сохраняет ассеты,
не требует изменения runtime assemblies. Не фиксирует баланс конкретными числами.

Запуск через MCP:

```text
run_tests(mode="EditMode", assembly_names=["NewSoloLeveling.Combat.EditModeTests"], include_failed_tests=true)
get_test_job(job_id=<возвращённый id>, wait_timeout=30, include_failed_tests=true)
```

Альтернатива — Window > General > Test Runner > EditMode, выбрать эту сборку.
Не запускать параллельно с custom harness. Этот слой проверяет **данные**,
а не успешное парирование/урон/анимацию во времени.

### Существующие поведенческие наборы

Прочитать реализацию меню перед запуском: они переключают сцену и входят в
Play Mode, но не должны сохранять runtime-правки. Записать исходные loaded scenes,
убедиться, что все чистые; после теста вернуть прежнюю сцену в Edit Mode.
Скопировать предыдущий отчёт в папку конкретного прогона, чтобы сохранить его.
Прочитать **новый** отчёт: изменённое время, terminal RESULT и отсутствие ошибок.

| Меню Tools/Combat | Покрытие | Отчёт |
|---|---|---|
| Run Play Mode Checks | Попадания/активные фазы, скорость атаки, блок, Deflect/cooldown, posture обоих участников, deathblow/respawn, AI, камера, HUD, оружие | Library/CombatPrototype.tests.txt |
| Check Combos, Dodges and Air Attacks | Восемь combo-цепочек, буфер, dodge/коллизии/i-frames, air/input и holders | Library/CombatMovesets.tests.txt |
| Tools/Brainrots/Run Play Mode Checks | 70 prefab references, старт/межзональная очередь, реальный Animator тычка/парирования/AoE, уровни, стан/крит, XP/смерть | Library/CombatBrainrots.tests.txt |
| Check Feel and Knockback | Нативные Feel-компоненты/сериализация, hurt/crit/parry/death/slam, реальный контакт, CC отскок/стена/край, общий hit stop и пулы | Library/CombatFeel.tests.txt |
| Check Weapon Contacts and Disengagement | Контакты, промахи, выход из боя, столкновения | Library/CombatContacts.tests.txt |
| Check Full Weapon and Air Contacts | Полная длина оружия, допуск, gate окна урона, jump/air strikes | Library/CombatForgiveness.tests.txt |
| Check Forest Weapon Switching | Переключение наборов и сохранность ручных holders | Library/CombatWeapons.forest-tests.txt |
| Check Visual Weapon Fitting | Editor-подгонка и сохранение хватов | Library/CombatWeapons.fitting-tests.txt |

Не запускать всю таблицу после каждой правки. Точный граничный кадр истечения
Deflect, все комбинации FPS/скорости, все восемь оружий во всех состояниях,
длительное восстановление posture и WebGL-браузеры не считаются полностью
покрытыми только из-за PASS core suite. Новые регрессии добавлять в подходящий
существующий набор; не менять механики ради удобного ожидания в тесте.
Тайминг actual attack сравнивать с Animator/клипом, а не дублирующим секундомером.

## Visual QA без дополнительной системы

1. Проверить сцену, dirty state, Game View resolution и игровую камеру. Записать
   ракурс/состояние, получить baseline до разрешённой визуальной правки.
2. Выполнить адресную правку существующих объектов через владельца Editor.
3. Вызвать существующий MCP screenshot:

```text
manage_camera(action="screenshot", capture_source="game_view",
  output_folder="Captures/<задача>", screenshot_file_name="After.png",
  include_image=false)
```

4. Ответ может быть async: дождаться появления/стабильности PNG и **открыть
   изображение** через view_image. Путь сам по себе не является визуальной проверкой.
5. Оценить композицию, маршруты, силуэты, позы/хват, телеграфы, clipping,
   контраст, размер текста, anchors/scaling и отсутствие наложений. Сравнить
   с baseline при тех же условиях. Проверить Console и affected references.
6. Скорректировать только разрешённые объекты; повторить кадр/анализ.
   Записать что исправлено и что осталось непроверенным.

Для Overlay HUD **не передавать camera**: ScreenCapture включает Canvas;
capture определённой Camera или Camera.Render может его не показать.
Scene View полезен для authoring, но не заменяет игровой кадр.
Для анимации нужен Play Mode; Edit Mode кадр подтверждает статическую композицию.
Временные ракурсы восстанавливать в finally без сохранения сцены.

Уже существуют Forest capture-меню и архивы в Captures/Tools. Важно:
`ForestLevelReview.CaptureViewSet` в конце сохраняет сцену и снимает Camera.Render,
поэтому для простого HUD QA предпочтителен прямой manage_camera screenshot.
Не запускать старый capture/rebuild вслепую на сцене с чужими изменениями.

## Результаты настройки

- Live Editor, hierarchy, platform/pipeline, Console и Game View проверены.
- Baseline Edit Mode PNG с Overlay HUD получен и визуально просмотрен:
  [GameView_Baseline_EditMode.png](Captures/TeamSetup/GameView_Baseline_EditMode.png).
- Новый UTF EditMode прогон: **11/11 Passed**, 0 failed/skipped, 2.44 с;
  assembly NewSoloLeveling.Combat.EditModeTests,
  [машиночитаемый результат](Captures/TeamSetup/UtfEditMode.json).
- Существующий core Play Mode набор исполнен заново: **127 PASS**, terminal
  RESULT: PASS. Проверены активные окна и скорость actual Animator, контакт,
  блок/Deflect/cooldown, posture/HP, deathblow/respawn, AI, камера, HUD и оружие.
  [Новый отчёт](Captures/TeamSetup/CombatCore_PlayMode.txt),
  [предыдущий сохранённый отчёт](Captures/TeamSetup/Previous_Core_PlayMode.txt).
- Новый кадр настоящего Play Mode с Overlay HUD получен существующим harness
  через ScreenCapture и визуально просмотрен:
  [CombatCore_PlayMode.png](Captures/TeamSetup/CombatCore_PlayMode.png).
  Это статический итоговый кадр, не запись всего боя и не новый лесной visual pass.
- Восстановлена исходная ForestTest: одна loaded scene, clean, Edit Mode,
  compilation=false; test assembly реально загружена. Финальный Console:
  **0 ошибок и предупреждений**. После промежуточной компиляции был краткий
  reconnect-warning UnityMCP; последующие реальные вызовы и тесты успешны.
- SHA256 сопоставлены для 1646 существовавших файлов. Все 734 защищённых
  runtime/scene/prefab/config/animation/package/settings файлов неизменны;
  global AGENTS совпал побайтно. Из проверенных старых файлов изменился только
  намеренно дополненный BlenderPipeline.md. Отдельно дополнен существующий
  Tools/CombatUpgrade/README_RU.md (Tools не входил в этот hash baseline).
  [Сводка сохранности](Captures/TeamSetup/Preservation.json).
- Шесть TOML разобраны tomllib, все имена найдены свежим CLI в tool schema;
  QA smoke проверил наличие Skills и границы владения без правок и Editor calls.
- Полный build, браузер, Profiler и соединение с Roblox/Blender не запускались.
- В этом прогоне не запускались moveset/contact/forgiveness suites: они
  исследованы и включены в маршрут выбора проверок, их старые PASS не пересчитаны.

## Пример совместной задачи

Задача: «Удар Great Sword иногда проходит через противника; исправить регрессию,
не расширяя его досягаемость и не меняя баланс».

1. Gameplay Programmer читает контактный путь; Combat Designer при необходимости
   независимо уточняет ожидаемое пересечение окна и клипа (только чтение/контракт).
2. QA получает Editor, воспроизводит контакт и отдаёт время/клип/кадр/отчёт.
   Он владеет тестовым файлом; Programmer — HitDetection/CharacterCombat только
   если диагноз требует этих правок. Общих write paths нет.
3. Programmer делает адресный фикс. Главный агент последовательно импортирует
   код и передаёт Editor QA для нужного contact/core набора.
4. QA снимает Game View, проверяет исходный случай, отсутствие повторного урона
   и преждевременных попаданий. Главный Codex интегрирует результат и отчёт.
   Level/UI/Performance не запускаются, пока их самостоятельная работа не нужна.
