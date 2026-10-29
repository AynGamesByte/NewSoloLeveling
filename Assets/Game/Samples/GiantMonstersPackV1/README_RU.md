# Купленный Giant Monsters Pack V1 в Unity

Это импорт купленного пака из `Downloads/Giant_Monsters_Pack_V1/Giant Monsters Pack V1`. Он хранится отдельно от ранее созданных моделей `GiantMonsters`.

## Готовые ассеты

- Префабы: `Assets/Game/Prefabs/Monsters/GiantMonstersPackV1/`.
- FBX с ригами и встроенными анимациями: `Assets/Game/Art/Monsters/GiantMonstersPackV1/Models/`.
- Исходные текстуры и иконки: `Assets/Game/Art/Monsters/GiantMonstersPackV1/Textures/` и `Icons/`.
- Материалы URP: `Assets/Game/Materials/Monsters/GiantMonstersPackV1/`.
- Animator Controllers: `Assets/Game/Animations/Monsters/GiantMonstersPackV1/`.
- Сцена просмотра всех моделей: `Assets/Game/Samples/GiantMonstersPackV1/GiantMonstersPackV1_Preview.unity`.

В паке 12 моделей: GiantSpider, Broodmother, GiantScorpion, MantisStalker, DireWolf, Hellhound, Basilisk, DreadBear, KingCobra, GiantCentipede, Sandworm, AbyssSerpent.

У каждой по 9 клипов: **Idle, Walk, Run, Attack, Skill, Roar, Hit, Death, Spawn**. Всего 108. Риги Generic. Idle/Walk/Run зациклены по метаданным автора; остальные клипы одноразовые. Длительности взяты из купленных GLB, а не из предыдущего созданного пака.

## Использование

Перетащите нужный префаб из `Prefabs/Monsters/GiantMonstersPackV1` в свою сцену. По умолчанию он проигрывает Idle в Play Mode.

В сцене `GiantMonstersPackV1_Preview` в Play Mode доступны кнопки **Next animation >** (переключает все 12 моделей по кругу через девять клипов) и **Replay** (повторяет текущий клип с начала). Над кнопками отображаются название анимации и её номер. После Spawn переключение возвращается к Idle.

У каждого Animator Controller есть девять состояний с названиями клипов. Они доступны для прямого вызова из игровой логики, например:

```csharp
Animator animator = monster.GetComponentInChildren<Animator>();
animator.CrossFadeInFixedTime("Attack", 0.12f);
// После завершения действия игровая логика переключает состояние обратно.
```

Переходы, параметры, боевые события, хитбоксы и AI подключаются под правила вашей игры. Импортированные префабы содержат визуальную модель, риг, материалы и Animator. Они не используют текущий гуманоидный EnemyAI автоматически.

Root Motion выключен: перемещение игрового объекта остаётся за игровой логикой. Поворот визуального дочернего объекта на 180 градусов приводит модели к направлению +Z; масштаб купленных моделей сохранён. Не сбрасывайте Transform визуального дочернего объекта, если хотите сохранить эту ориентацию.

Для просмотра конкретного клипа выберите FBX в `Models`, откройте вкладку Animation, выберите клип и запустите встроенное превью Unity. В префабе Animator находится на дочерней FBX-модели. Исходные кости доступны для редактирования и привязки эффектов.

## Что сделано при переносе

Автор поставляет анимированные GLB и отдельные `.rbxmx` для Roblox. GLB содержат полноценную skinned mesh, кости, текстурный атлас и все девять анимаций. Они переведены в FBX штатными импортёром glTF и экспортёром FBX Blender без создания новых движений или изменения геометрии. `.rbxmx` для Unity не требуются.

В FBX явно записаны постоянные значения каналов, которые GLB хранит неявно. Это предотвращает перенос позы из предыдущего клипа. Экспорт выполняется с частотой 60 кадров/с; последний кадр удерживается до следующей целой границы кадра (добавление менее 1/60 секунды), чтобы финальная поза не терялась при экспорте. Положения всех костей на четырёх отметках каждого клипа сопоставлены в Unity с независимым вычислением исходных GLB; проверка прошла. Общая геометрия пака — 16 836 треугольников.

Из GLB извлечены оригинальные PNG-атласы. Настроены URP/Lit, двухстороннее отображение и Alpha Cutoff 0.05 из исходных материалов. Маленькие цветовые атласы используют Point/Clamp без mipmaps и сжатия, чтобы не смешивались соседние цвета.

Исходные GLB сохранены в `Tools/PurchasedGiantMonsters/Source/GLB_Animated/`, контрольные суммы, длительности и образцы поз — в `manifest.json`. Конвертированные Blender-файлы доступны в `ConvertedBlender/`.

Инструмент повторного импорта: `Tools → Monsters → Purchased Pack → Import and Prepare Assets`. Проверка и сцена просмотра: `Build Preview and Validate`. Скрипт расположен в `Assets/Game/Scripts/Editor/PurchasedGiantMonstersImporter.cs` и работает только в редакторе.

Отчёты: `unity-import.txt`, `unity-validation.txt`. Скриншоты из Unity: `Review/`.
