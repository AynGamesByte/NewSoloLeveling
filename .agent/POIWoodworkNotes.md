# Woodwork POI recipes

Source: `Assets/Game/Scripts/Editor/CubePOIWoodworkRecipes.json`.
11 recipes, 375 palette cube parts. All roots use meters, Y-up, ground pivot;
front facades face native -Z. Each recipe is `category: POI`.

| Recipe suffix | Approximate full visual footprint X x Z | Height | Cubes |
|---|---:|---:|---:|
| Cottage01_AmberHearth | 9.0 x 8.7 m | 8.3 m | 44 |
| Cottage02_RustWing | 10.4 x 8.1 m | 7.5 m | 52 |
| Cottage03_HarvestLonghouse | 10.3 x 9.1 m | 7.5 m | 45 |
| VillageWell | 4.3 x 3.9 m | 4.3 m | 32 |
| AbandonedLoggingShelter | 10.7 x 7.8 m | 5.8 m | 41 |
| SquaredLogStack | 8.1 x 4.1 m | 2.9 m | 29 |
| GiantSquareStump | 3.6 x 3.4 m | 1.5 m | 18 |
| TimberCart | 4.0 x 5.4 m | 2.6 m | 42 |
| CollapsedSawFrame | 3.0 x 3.1 m | 1.7 m | 15 |
| HouseholdCratesBarrel | 3.2 x 2.7 m | 2.3 m | 25 |
| AbandonedGardenPlot | 5.2 x 4.0 m | 1.3 m | 32 |

Footprints include roof overhangs, porches and cart shafts. Cottages are closed
physical masses. Keep their front porch edges clear of the village walking loop.
The shelter front is open, with the working bench in the rear half; preserve a
wide external route around it. The well basin is decorative above intact ground.
The low garden has no colliders. Small trim, roof slabs and loose tools have no
colliders; meaningful body masses, posts, crate bodies and loaded timbers do.

Executed file checks: JSON schema, all palette-prefab names exist, unique recipe
names, finite positive scales, all roofs axis-aligned, exact rotated part bounds.
No live Editor calls, scene/prefab edits, captures or route/collision checks were
performed by this recipe task. Parent owns Editor assembly and visual review.
