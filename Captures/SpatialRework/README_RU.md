# Переработка пространства

[Открыть галерею](index.html)

Сцена: `Assets/Game/Scenes/ForestTest.unity`. Бэкап: `Assets/Game/Scenes/Backups/ForestTest_BeforeSpatialRework_20261108_010006.unity`.

`Forest_PlayMode.png` — настоящий Game View с HUD и врагами в Play Mode. Остальные кадры `*_Game.png` сняты существующей игровой камерой из трёх точек каждого биома, без Overlay UI. Снимки `*_Aerial.png` показывают общую композицию; туман для них временно отключался и восстанавливался.

| Биом | Начальный вид | Средняя часть | Дальний участок | Общий вид |
| --- | --- | --- | --- | --- |
| Лес | [24 м](01_Forest_24_Game.png) | [70 м](01_Forest_70_Game.png) | [145 м](01_Forest_145_Game.png) | [Сверху](01_Forest_Aerial.png) |
| Хвойный | [24 м](02_Conifer_24_Game.png) | [70 м](02_Conifer_70_Game.png) | [145 м](02_Conifer_145_Game.png) | [Сверху](02_Conifer_Aerial.png) |
| Осенний | [24 м](03_Autumn_24_Game.png) | [70 м](03_Autumn_70_Game.png) | [145 м](03_Autumn_145_Game.png) | [Сверху](03_Autumn_Aerial.png) |
| Зимний | [24 м](04_Winter_24_Game.png) | [70 м](04_Winter_70_Game.png) | [145 м](04_Winter_145_Game.png) | [Сверху](04_Winter_Aerial.png) |
| Мёртвый | [24 м](05_Dead_24_Game.png) | [70 м](05_Dead_70_Game.png) | [145 м](05_Dead_145_Game.png) | [Сверху](05_Dead_Aerial.png) |
| Вулканический | [24 м](06_Volcanic_24_Game.png) | [70 м](06_Volcanic_70_Game.png) | [145 м](06_Volcanic_145_Game.png) | [Сверху](06_Volcanic_Aerial.png) |

Проверки: [геометрия](Validation.txt), [движение](Traversal.txt), [26 подъёмов](Ramps.txt), [боевые поляны](CombatSpace.txt), [сохранение настроек](GameplayPreservation.txt), [запуск игры](RuntimeSmoke.txt).
