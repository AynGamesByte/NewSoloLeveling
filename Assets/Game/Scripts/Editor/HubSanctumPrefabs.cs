using UnityEngine;

namespace SoloLeveling.Combat.Editor
{
    public static partial class HubSceneBuilder
    {
        static void BuildSanctumPrefabs()
        {
            BuildLevelingSanctum();
            BuildRebirthSanctum();
        }

        static void BuildLevelingSanctum()
        {
            Transform root = G(null, "LevelingSanctum");
            Transform basework = G(root, "Restorative_Astral_Basin");
            B(basework, "Square garden foundation", "Cream03", new Vector3(0, .07f, .2f), new Vector3(7.7f, .14f, 7.2f), solid: true);
            B(basework, "Inner stone inlay", "Cream01", new Vector3(0, .155f, .2f), new Vector3(6.5f, .03f, 6.2f));
            B(basework, "Diamond lower step", "Blue03", new Vector3(0, .31f, .4f), new Vector3(3.55f, .3f, 3.55f), new Vector3(0, 45, 0), true);
            B(basework, "Cream upper step", "Cream02", new Vector3(0, .51f, .4f), new Vector3(3.1f, .12f, 3.1f), new Vector3(0, 45, 0), true);
            B(basework, "Basin shadow", "Blue03", new Vector3(0, .63f, .4f), new Vector3(2.23f, .15f, 2.23f), new Vector3(0, 45, 0));
            Glow(basework, "Still astral water", "cyan", new Vector3(0, .715f, .4f), new Vector3(1.99f, .025f, 1.99f), new Vector3(0, 45, 0));
            for (int i = 0; i < 4; i++)
            {
                Transform rim = G(basework, "Basin gold rim " + i);
                rim.localPosition = new Vector3(0, 0, .4f);
                rim.localRotation = Quaternion.Euler(0, 45 + i * 90, 0);
                B(rim, "Coping stone", "Cream02", new Vector3(0, .78f, 1.26f), new Vector3(2.77f, .3f, .3f));
                B(rim, "Gold edge", "Gold02", new Vector3(0, .94f, 1.26f), new Vector3(2.83f, .055f, .34f));
                Glow(rim, "Diamond rune", "gold", new Vector3(0, .82f, 1.425f), new Vector3(.16f, .16f, .04f), new Vector3(0, 0, 45));
            }

            Transform relic = G(root, "Suspended_Astral_Hourglass");
            B(relic, "Hourglass lower cap", "Gold03", new Vector3(0, 1.2f, .4f), new Vector3(1.5f, .18f, 1.5f), new Vector3(0, 45, 0));
            B(relic, "Hourglass lower inner cap", "Cream01", new Vector3(0, 1.35f, .4f), new Vector3(1.2f, .12f, 1.2f), new Vector3(0, 45, 0));
            B(relic, "Hourglass upper cap", "Gold02", new Vector3(0, 3.92f, .4f), new Vector3(1.52f, .16f, 1.52f), new Vector3(0, 45, 0));
            B(relic, "Hourglass upper inner cap", "Cream01", new Vector3(0, 3.77f, .4f), new Vector3(1.2f, .12f, 1.2f), new Vector3(0, 45, 0));
            for (int side = -1; side <= 1; side += 2)
                for (int depth = -1; depth <= 1; depth += 2)
                {
                    B(relic, "Hourglass corner stave " + side + "/" + depth, "Blue03", new Vector3(side * .73f, 2.57f, .4f + depth * .73f), new Vector3(.13f, 2.57f, .13f));
                    B(relic, "Stave brass clasp " + side + "/" + depth, "Gold02", new Vector3(side * .73f, 2.57f, .4f + depth * .73f), new Vector3(.2f, .23f, .2f));
                }
            // A faceted block hourglass, rather than a stock bonfire or a plain glowing cube.
            for (int tier = 0; tier < 4; tier++)
            {
                float width = 1.02f - tier * .22f;
                B(relic, "Upper astral funnel " + tier, tier % 2 == 0 ? "Ice02" : "Water02", new Vector3(0, 3.49f - tier * .22f, .4f),
                    new Vector3(width, .23f, width), new Vector3(0, 45, 0));
                B(relic, "Golden memory pile " + tier, tier % 2 == 0 ? "Gold01" : "Amber02", new Vector3(0, 1.56f + tier * .22f, .4f),
                    new Vector3(width, .23f, width), new Vector3(0, 45, 0));
            }
            Glow(relic, "Flowing ember filament", "gold", new Vector3(0, 2.58f, .4f), new Vector3(.11f, .66f, .11f));
            Glow(relic, "Astral heart", "cyan", new Vector3(0, 4.35f, .4f), new Vector3(.42f, .42f, .42f), new Vector3(20, 35, 35));
            for (int i = 0; i < 5; i++)
            {
                float a = (i * 72 + 18) * Mathf.Deg2Rad;
                B(relic, "Suspended memory mote " + i, i % 2 == 0 ? "Gold01" : "Ice01",
                    new Vector3(Mathf.Cos(a) * 1.18f, 2.4f + .4f * Mathf.Sin(a * 2), .4f + Mathf.Sin(a) * 1.18f),
                    new Vector3(.13f, .13f, .13f), new Vector3(25, i * 27, 30));
            }

            Transform rest = G(root, "Quiet_Resting_Corners");
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 2.86f;
                B(rest, "Seat slab " + side, "Brown02", new Vector3(x, .63f, .35f), new Vector3(.62f, .19f, 2.3f), solid: true);
                B(rest, "Seat cushion " + side, "Blue02", new Vector3(x, .76f, .35f), new Vector3(.56f, .08f, 2.07f));
                B(rest, "Seat back " + side, "Brown03", new Vector3(x + side * .34f, 1.07f, .35f), new Vector3(.13f, .76f, 2.3f));
                for (int end = -1; end <= 1; end += 2)
                    B(rest, "Seat leg " + side + "/" + end, "Cream03", new Vector3(x, .38f, .35f + end * .82f), new Vector3(.5f, .32f, .29f));
                B(rest, "Rest planter " + side, "Cream03", new Vector3(side * 2.55f, .41f, 2.67f), new Vector3(1.1f, .55f, .94f));
                B(rest, "Rest hedge " + side, "Canopy02", new Vector3(side * 2.55f, .98f, 2.67f), new Vector3(1.02f, .62f, .84f));
                B(rest, "Small planter blossom " + side, "Pink02", new Vector3(side * 2.45f, 1.33f, 2.64f), new Vector3(.22f, .18f, .24f));
            }
            B(root, "Source title plaque", "Blue03", new Vector3(0, .47f, -2.61f), new Vector3(3.67f, .55f, .23f));
            B(root, "Source plaque brass top", "Gold02", new Vector3(0, .77f, -2.61f), new Vector3(3.85f, .075f, .29f));
            Label(root, "Source name", "ИСТОЧНИК СИЛЫ", new Vector3(0, .48f, -2.755f), .4f, new Color(.98f, .94f, .79f));
            Anchor(root, "InteractionAnchor", new Vector3(0, .17f, -3.17f));
            Save(root, "LevelingSanctum");
        }

        static void BuildRebirthSanctum()
        {
            Transform root = G(null, "RebirthSanctum");
            Transform dais = G(root, "Ritual_Dais");
            B(dais, "Sanctum foundation", "Cream03", new Vector3(0, .07f, .3f), new Vector3(8.1f, .14f, 7.3f), solid: true);
            B(dais, "Diamond ritual base", "Blue03", new Vector3(0, .28f, .65f), new Vector3(4.5f, .28f, 4.5f), new Vector3(0, 45, 0), true);
            B(dais, "Ivory upper dais", "Cream02", new Vector3(0, .49f, .65f), new Vector3(4.2f, .14f, 4.2f), new Vector3(0, 45, 0), true);
            B(dais, "Purple ritual tile", "Purple03", new Vector3(0, .57f, .65f), new Vector3(3.47f, .025f, 3.47f), new Vector3(0, 45, 0));
            for (int side = -1; side <= 1; side += 2)
            {
                B(dais, "Brazier stone " + side, "Cream03", new Vector3(side * 3.1f, .59f, -1.6f), new Vector3(.72f, .9f, .78f), solid: true);
                B(dais, "Brazier brass bowl " + side, "Gold02", new Vector3(side * 3.1f, 1.13f, -1.6f), new Vector3(.88f, .2f, .91f));
                Glow(dais, "Violet ember " + side, "purple", new Vector3(side * 3.1f, 1.55f, -1.6f), new Vector3(.35f, .62f, .35f), new Vector3(0, 45, 0));
                B(dais, "Ember heart " + side, "Pink01", new Vector3(side * 3.1f, 1.9f, -1.6f), new Vector3(.17f, .22f, .17f), new Vector3(15, 25, 20));
            }

            Transform cycle = G(root, "Broken_Cubic_Cycle");
            // A broken square halo is intentionally cubic and readable against the soft tree skyline.
            for (int side = -1; side <= 1; side += 2)
            {
                B(cycle, "Ring rooted foot " + side, "Cream03", new Vector3(side * 2.26f, .92f, 1.24f), new Vector3(1.08f, .7f, 1.12f), solid: true);
                B(cycle, "Ring lower side " + side, "Cream02", new Vector3(side * 2.43f, 2.08f, 1.24f), new Vector3(.64f, 1.66f, .87f), solid: true);
                B(cycle, "Side inlay " + side, "Gold02", new Vector3(side * 2.43f, 2.14f, .782f), new Vector3(.26f, 1.34f, .065f));
                B(cycle, "Ring offset elbow " + side, "Cream02", new Vector3(side * 2.11f, 3.2f, 1.24f), new Vector3(.91f, .68f, .87f), solid: true);
                B(cycle, "Ring upper shoulder " + side, "Cream01", new Vector3(side * 1.78f, 4.13f, 1.24f), new Vector3(.63f, 1.25f, .87f), solid: true);
                B(cycle, "Ring floating shoulder " + side, "Cream01", new Vector3(side * 1.39f, 5.05f, 1.24f), new Vector3(.85f, .58f, .87f), new Vector3(0, 0, side * -5));
                B(cycle, "Ring fractured top " + side, "Cream02", new Vector3(side * .79f, 5.57f, 1.24f), new Vector3(.67f, .51f, .87f), new Vector3(0, 0, side * -8));
                Glow(cycle, "Fracture jewel " + side, "purple", new Vector3(side * .72f, 5.59f, .738f), new Vector3(.2f, .2f, .1f), new Vector3(0, 0, 45));
                B(cycle, "Loose cycle fragment " + side, "Gold02", new Vector3(side * .42f, 6.18f, 1.24f), new Vector3(.25f, .4f, .34f), new Vector3(12, side * 18, side * 25));
            }
            B(cycle, "Suspended crown keystone", "Gold01", new Vector3(0, 6.58f, 1.24f), new Vector3(.39f, .39f, .39f), new Vector3(18, 35, 35));

            Transform soul = G(root, "World_Seed_And_Orbit");
            B(soul, "Dark central seed", "Purple03", new Vector3(0, 3.17f, .75f), new Vector3(1.2f, 1.2f, 1.2f), new Vector3(25, 30, 35));
            Glow(soul, "World seed heart", "purple", new Vector3(0, 3.17f, -.02f), new Vector3(.54f, .54f, .1f), new Vector3(0, 0, 45));
            for (int j = 0; j < 4; j++)
            {
                Transform orbit = G(soul, "Square orbit side " + j);
                orbit.localPosition = new Vector3(0, 3.17f, .75f);
                orbit.localRotation = Quaternion.Euler(0, 0, 45 + j * 90);
                B(orbit, "Gold orbit segment", "Gold02", new Vector3(0, 1.1f, 0), new Vector3(1.74f, .105f, .13f));
                B(orbit, "Satellite cube", "Cream01", new Vector3(.91f, 1.1f, 0), new Vector3(.25f, .25f, .25f), new Vector3(20, j * 20, 25));
            }
            for (int j = 0; j < 6; j++)
            {
                float a = (j * 60 - 30) * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Cos(a) * 2.55f, .7f, .65f + Mathf.Sin(a) * 2.55f);
                B(dais, "World cycle marker " + (j + 1), "Gold03", pos, new Vector3(.43f, .17f, .43f), new Vector3(0, 45, 0));
                if (j == 0) Glow(dais, "First world rune", "purple", pos + Vector3.up * .1f, new Vector3(.21f, .025f, .21f), new Vector3(0, 45, 0));
            }
            B(root, "Rebirth nameplate", "Blue03", new Vector3(0, .47f, -2.76f), new Vector3(3.76f, .55f, .23f));
            B(root, "Rebirth plaque brass top", "Gold02", new Vector3(0, .77f, -2.76f), new Vector3(3.94f, .075f, .29f));
            Label(root, "Rebirth name", "ПЕРЕРОЖДЕНИЕ", new Vector3(0, .48f, -2.905f), .42f, new Color(.98f, .94f, .79f));
            Anchor(root, "InteractionAnchor", new Vector3(0, .15f, -3.38f));
            Anchor(root, "WorldDifficultyDisplayAnchor", new Vector3(0, 1.45f, -.55f));
            Save(root, "RebirthSanctum");
        }
    }
}
