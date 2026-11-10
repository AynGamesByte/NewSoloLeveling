using UnityEngine;

namespace SoloLeveling.Combat.Editor
{
    public static partial class PrismHubBuilder
    {
        static void BuildRituals()
        {
            PrismUpgradeEngine();
            PrismRebirthReactor();
        }

        static void PrismUpgradeEngine()
        {
            var r = G(null, "UpgradeEngine");
            B(r, "Violet stud stage", "Indigo", new Vector3(0, .08f, 0), new Vector3(8, .16f, 7), solid: true);
            B(r, "Lime stage border", "Lime", new Vector3(0, .2f, .2f), new Vector3(7.4f, .1f, 6.2f));
            B(r, "Dark equipment deck", "Ink", new Vector3(0, .31f, .3f), new Vector3(6.8f, .12f, 5.5f));
            B(r, "Central machine foot", "Violet", new Vector3(0, .75f, .6f), new Vector3(3.7f, .8f, 3.6f), solid: true);
            B(r, "Cyan deck flange", "Cyan", new Vector3(0, 1.19f, .6f), new Vector3(3.95f, .18f, 3.8f));
            B(r, "Machine chamber", "Indigo", new Vector3(0, 2.14f, .85f), new Vector3(2.7f, 1.8f, 2.7f));
            B(r, "Machine front inset", "Ink", new Vector3(0, 2.2f, -.56f), new Vector3(2.35f, 1.35f, .15f));
            Glow(r, "Bright power meter", "Lime", new Vector3(0, 2.09f, -.68f), new Vector3(1.45f, .23f, .08f));
            for (int i = 0; i < 4; i++)
            {
                B(r, "Meter separator", "Ink", new Vector3(-.56f + i * .38f, 2.09f, -.74f), new Vector3(.06f, .3f, .07f));
                Glow(r, "Front energy vent", "Cyan", new Vector3(-.78f + i * .53f, 1.66f, -.67f), new Vector3(.25f, .12f, .08f));
            }
            foreach (float side in new[] { -1f, 1f })
            {
                B(r, "Side reactor block", "Violet", new Vector3(side * 2.6f, 1.18f, 1.23f), new Vector3(1.3f, 1.8f, 1.7f), solid: true);
                Glow(r, "Side bright power core", "Cyan", new Vector3(side * 2.6f, 1.7f, 1.23f), new Vector3(.84f, 1.06f, 1.2f));
                B(r, "Side reactor top", "Lime", new Vector3(side * 2.6f, 2.33f, 1.23f), new Vector3(1.4f, .22f, 1.8f));
                for (int j = 0; j < 3; j++)
                {
                    B(r, "Exaggerated coil fin", "Violet", new Vector3(side * 2.6f, .7f + j * .53f, 1.23f), new Vector3(1.5f, .12f, 1.9f));
                    B(r, "Coil front inset", "Gold", new Vector3(side * 2.6f, .7f + j * .53f, .23f), new Vector3(.85f, .08f, .1f));
                }
                Ray(r, "Square cable rising", "Cyan", new Vector3(side * 1.1f, .7f, -.15f), new Vector3(side * 2.5f, .7f, -.15f), .22f);
                Ray(r, "Square cable to coil", "Cyan", new Vector3(side * 2.5f, .7f, -.15f), new Vector3(side * 2.5f, 1.7f, .35f), .22f);
                B(r, "Gold cable coupler", "Gold", new Vector3(side * 2.5f, .7f, -.15f), Vector3.one * .36f);
                B(r, "Standing boost pad", "Violet", new Vector3(side * 2.65f, .48f, -1.53f), new Vector3(1.55f, .16f, 1.8f));
                Glow(r, "Standing pad edge", "Lime", new Vector3(side * 2.65f, .59f, -1.53f), new Vector3(1.3f, .055f, 1.55f));
                B(r, "Standing pad top", "Indigo", new Vector3(side * 2.65f, .63f, -1.53f), new Vector3(1.1f, .04f, 1.3f));
                Anchor(r, "FuturePlayerStandingPad_" + side, new Vector3(side * 2.65f, .65f, -1.53f));
            }
            // Oversized floating gauntlet: large silhouette and readable progression icon.
            var fist = G(r, "Huge_Floating_Gauntlet"); fist.localPosition = new Vector3(0, 3.35f, .55f); fist.localRotation = Quaternion.Euler(-8, 12, -9);
            B(fist, "Gauntlet wrist", "Violet", new Vector3(0, .25f, 0), new Vector3(1.42f, .5f, 1.2f));
            Glow(fist, "Gauntlet bright cuff", "Cyan", new Vector3(0, .53f, 0), new Vector3(1.65f, .16f, 1.42f));
            B(fist, "Gauntlet palm", "Lime", new Vector3(0, 1.13f, 0), new Vector3(1.55f, 1.1f, 1.15f));
            B(fist, "Gauntlet front armor", "Yellow", new Vector3(0, 1.13f, -.62f), new Vector3(1.25f, .8f, .16f));
            for (int i = 0; i < 4; i++)
            {
                B(fist, "Four squared knuckles", "Lime", new Vector3(-.59f + i * .39f, 1.91f, -.12f), new Vector3(.34f, .72f, 1.04f));
                Glow(fist, "Knuckle cyan inset", "Cyan", new Vector3(-.59f + i * .39f, 1.92f, -.68f), new Vector3(.23f, .29f, .1f));
            }
            B(fist, "Folded giant thumb", "Gold", new Vector3(.94f, 1.18f, -.32f), new Vector3(.52f, .75f, .83f), new Vector3(0, 0, -20));
            Glow(r, "Levitation diamond", "Cyan", new Vector3(0, 3.2f, .55f), new Vector3(.65f, .65f, .65f), new Vector3(20, 35, 35));
            for (int ring = 0; ring < 2; ring++)
            {
                var orbit = G(r, "Square power orbit " + ring); orbit.localPosition = new Vector3(0, 3.16f + ring * .5f, .55f); orbit.localRotation = Quaternion.Euler(0, 20 + ring * 45, 0);
                foreach (float side in new[] { -1f, 1f })
                {
                    Glow(orbit, "Orbit X", ring == 0 ? "Cyan" : "Lime", new Vector3(side * 1.52f, 0, 0), new Vector3(.09f, .09f, 3.04f));
                    Glow(orbit, "Orbit Z", ring == 0 ? "Cyan" : "Lime", new Vector3(0, 0, side * 1.52f), new Vector3(3.04f, .09f, .09f));
                }
            }
            foreach (float side in new[] { -1f, 1f })
            {
                Glow(r, "Upward arrow shaft", "Lime", new Vector3(side * 2.23f, 4.65f, .9f), new Vector3(.23f, 1.6f, .25f));
                Glow(r, "Upward arrow left", "Lime", new Vector3(side * 2.23f - .27f, 5.31f, .9f), new Vector3(.23f, .8f, .25f), new Vector3(0, 0, -45));
                Glow(r, "Upward arrow right", "Lime", new Vector3(side * 2.23f + .27f, 5.31f, .9f), new Vector3(.23f, .8f, .25f), new Vector3(0, 0, 45));
            }
            B(r, "Upgrade title plaque", "Ink", new Vector3(0, .65f, -2.74f), new Vector3(4.5f, .77f, .25f));
            Label(r, "Upgrade title", "УСИЛЕНИЕ", new Vector3(0, .69f, -2.91f), .55f, "Lime");
            Label(r, "Upgrade machine subtitle", "СИЛА • НАВЫКИ", new Vector3(0, 2.58f, -.71f), .23f, "White");
            Spark(r, "Power square sparks", "Cyan", new Vector3(0, 4.1f, .55f), 1.45f, 24);
            Anchor(r, "InteractionAnchor", new Vector3(0, .2f, -3.72f));
            Anchor(r, "FutureUpgradeDisplayAnchor", new Vector3(0, 2.17f, -.86f));
            Save(r, "UpgradeEngine");
        }

        static void PrismRebirthReactor()
        {
            var r = G(null, "RebirthReactor");
            B(r, "Rebirth stage footing", "Indigo", new Vector3(0, .08f, 0), new Vector3(8, .16f, 8), solid: true);
            B(r, "Pink stage surround", "Pink", new Vector3(0, .22f, .3f), new Vector3(7.35f, .1f, 6.8f));
            B(r, "Dark rebirth platform", "Ink", new Vector3(0, .34f, .3f), new Vector3(6.7f, .13f, 6.2f));
            B(r, "Diamond reactor plinth", "Purple", new Vector3(0, .72f, .5f), new Vector3(3.5f, .65f, 3.5f), new Vector3(0, 45, 0), true);
            Glow(r, "Rebirth ground aura rim", "Magenta", new Vector3(0, 1.1f, .5f), new Vector3(3.85f, .12f, 3.85f), new Vector3(0, 45, 0));
            B(r, "White plinth top", "White", new Vector3(0, 1.21f, .5f), new Vector3(3.2f, .12f, 3.2f), new Vector3(0, 45, 0));
            B(r, "Power black inset", "Indigo", new Vector3(0, 1.3f, .5f), new Vector3(2.7f, .08f, 2.7f), new Vector3(0, 45, 0));
            foreach (float side in new[] { -1f, 1f })
            {
                B(r, "Side obelisk foot", "Gold", new Vector3(side * 3.15f, .75f, 1.05f), new Vector3(1.1f, .9f, 1.4f), solid: true);
                B(r, "Side purple obelisk", "Purple", new Vector3(side * 3.15f, 1.73f, 1.05f), new Vector3(.65f, 1.15f, .85f));
                Glow(r, "Pink obelisk top", "Magenta", new Vector3(side * 3.15f, 2.46f, 1.05f), new Vector3(.76f, .28f, .94f));
                B(r, "White wing root", "White", new Vector3(side * 1.95f, 3.1f, 1.17f), new Vector3(.45f, 2.5f, .7f), new Vector3(0, 0, side * -28));
                for (int feather = 0; feather < 4; feather++)
                {
                    B(r, "Huge geometric rebirth feather", feather % 2 == 0 ? "White" : "Ice", new Vector3(side * (2.18f + feather * .31f), 3.38f + feather * .57f, 1.2f), new Vector3(.4f, 1.8f - feather * .18f, .53f), new Vector3(0, 0, side * -29));
                    Glow(r, "Feather magenta tip", "Magenta", new Vector3(side * (2.18f + feather * .31f + .25f), 4.12f + feather * .49f, 1.2f), new Vector3(.28f, .22f, .5f), new Vector3(0, 0, side * -29));
                }
            }
            // The broken tilted square halo is the large world-cycle silhouette.
            var halo = G(r, "Broken_Rebirth_Halo"); halo.localPosition = new Vector3(0, 3.52f, .52f); halo.localRotation = Quaternion.Euler(0, 0, 45);
            B(halo, "Left halo upright", "Gold", new Vector3(-1.86f, 0, 0), new Vector3(.34f, 3.8f, .6f));
            B(halo, "Lower halo edge", "Gold", new Vector3(0, -1.86f, 0), new Vector3(3.8f, .34f, .6f));
            B(halo, "Top halo broken bar", "Gold", new Vector3(-.53f, 1.86f, 0), new Vector3(2.65f, .34f, .6f));
            B(halo, "Right halo broken upright", "Gold", new Vector3(1.86f, -.66f, 0), new Vector3(.34f, 2.4f, .6f));
            Glow(halo, "Detached upper halo fragment", "Yellow", new Vector3(1.66f, 1.96f, 0), new Vector3(.53f, .53f, .53f), new Vector3(0, 0, -18));
            Glow(halo, "Detached right halo fragment", "Magenta", new Vector3(2.04f, 1.02f, 0), new Vector3(.42f, .68f, .53f), new Vector3(0, 0, 15));
            var core = G(r, "World_Star_Core"); core.localPosition = new Vector3(0, 3.4f, .18f); core.localRotation = Quaternion.Euler(20, 32, 25);
            Glow(core, "Bright magenta world cube", "Magenta", Vector3.zero, Vector3.one * 1.33f);
            B(core, "World cube inner dark face", "Purple", new Vector3(0, 0, -.71f), new Vector3(.8f, .8f, .11f));
            Glow(core, "Core luminous diamond", "White", new Vector3(0, 0, -.82f), new Vector3(.42f, .42f, .12f), new Vector3(0, 0, 45));
            foreach (float side in new[] { -1f, 1f })
            {
                Glow(r, "Starburst vertical", "Pink", new Vector3(0, 3.4f + side * 1.16f, .13f), new Vector3(.14f, .63f, .14f));
                Glow(r, "Starburst horizontal", "Cyan", new Vector3(side * 1.16f, 3.4f, .13f), new Vector3(.63f, .14f, .14f));
                for (int diagonal = -1; diagonal <= 1; diagonal += 2)
                    Glow(r, "Starburst diagonal", "Gold", new Vector3(side * .91f, 3.4f + diagonal * .91f, .13f), new Vector3(.13f, .55f, .13f), new Vector3(0, 0, -side * diagonal * 45));
            }
            string[] worlds = { "Lime", "Cyan", "Orange", "Ice", "Purple", "Red" };
            for (int i = 0; i < worlds.Length; i++)
            {
                float angle = (i * 60 + 25) * Mathf.Deg2Rad;
                Vector3 p = new Vector3(Mathf.Cos(angle) * 2.03f, 3.4f + Mathf.Sin(angle) * 2.03f, -.24f);
                B(r, "World cycle jewel socket " + i, "Ink", p, Vector3.one * .61f, new Vector3(0, 0, 45));
                Glow(r, "World cycle jewel " + i, worlds[i], p + Vector3.back * .35f, Vector3.one * .36f, new Vector3(0, 0, 45));
                B(r, "Future world tier marker " + (i + 1), worlds[i], new Vector3(-1.75f + i * .7f, .52f, -2.34f), new Vector3(.47f, .14f, .45f));
            }
            B(r, "Rebirth title plaque", "Ink", new Vector3(0, .69f, -3.17f), new Vector3(6.3f, .81f, .25f));
            Label(r, "Rebirth title", "ПЕРЕРОЖДЕНИЕ", new Vector3(0, .73f, -3.34f), .48f, "Pink");
            Spark(r, "Rebirth star pixels", "Magenta", new Vector3(0, 3.5f, .2f), 1.8f, 24);
            Anchor(r, "InteractionAnchor", new Vector3(0, .2f, -4.2f));
            Anchor(r, "WorldDifficultyDisplayAnchor", new Vector3(0, 2.43f, -.88f));
            Save(r, "RebirthReactor");
        }
    }
}
