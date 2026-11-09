using System;
using System.Linq;
using UnityEngine;

namespace SoloLeveling.Combat.Editor
{
    public static partial class HubSceneBuilder
    {
        static void BuildGardenPrefabs()
        {
            BuildFurniture(); BuildTownGround(); BuildHeartTree(); BuildGardenHouse(); BuildCollection();
        }

        static void Flower(Transform p, Vector3 at, string color, float s = 1)
        {
            B(p, "Flower stem", "Green02", at + Vector3.up * .28f * s, new Vector3(.09f, .5f, .09f) * s);
            B(p, "Flower leaves", "Green04", at + new Vector3(.06f, .2f, 0) * s, new Vector3(.35f, .1f, .18f) * s, new Vector3(0, 15, 15));
            B(p, "Four square petals", color, at + Vector3.up * .55f * s, new Vector3(.43f, .12f, .43f) * s);
            B(p, "Sunlit pollen", "Gold03", at + Vector3.up * .63f * s, Vector3.one * .16f * s);
        }

        static void BuildFurniture()
        {
            var r = G(null, "GardenBench");
            foreach (float x in new[] { -1.05f, 1.05f })
            {
                B(r, "Carved stone foot", "Cream02", new Vector3(x, .35f, 0), new Vector3(.45f, .7f, .8f), solid: true);
                B(r, "Back support", "Brown02", new Vector3(x, .9f, .32f), new Vector3(.18f, 1.3f, .18f));
                B(r, "Brass endcap", "Gold02", new Vector3(x, 1.56f, .32f), new Vector3(.26f, .13f, .24f));
            }
            for (int i = 0; i < 3; i++) B(r, "Warm wood seat plank", "Brown04", new Vector3(0, .73f, -.27f + i * .26f), new Vector3(2.65f, .16f, .23f), solid: true);
            for (int i = 0; i < 2; i++) B(r, "Backrest plank", "Brown04", new Vector3(0, 1.1f + i * .27f, .35f), new Vector3(2.6f, .21f, .13f));
            Save(r, "GardenBench");

            r = G(null, "LanternPost");
            B(r, "Square stone foot", "Cream02", new Vector3(0, .18f, 0), new Vector3(.8f, .36f, .8f), solid: true);
            B(r, "Dark teal shaft", "Blue01", new Vector3(0, 1.9f, 0), new Vector3(.22f, 3.4f, .22f), solid: true);
            B(r, "Gold shaft collar", "Gold02", new Vector3(0, 2.95f, 0), new Vector3(.35f, .12f, .35f));
            B(r, "Lantern bracket", "Blue01", new Vector3(.35f, 3.65f, 0), new Vector3(.9f, .18f, .18f));
            B(r, "Lantern crown", "Blue02", new Vector3(.65f, 3.48f, 0), new Vector3(.8f, .15f, .7f));
            Glow(r, "Warm lantern glass", "gold", new Vector3(.65f, 3.07f, 0), new Vector3(.5f, .65f, .48f));
            B(r, "Lantern base", "Blue01", new Vector3(.65f, 2.71f, 0), new Vector3(.68f, .16f, .65f));
            foreach (float x in new[] { .39f, .91f }) B(r, "Lantern mullion", "Gold01", new Vector3(x, 3.08f, -.26f), new Vector3(.06f, .73f, .06f));
            B(r, "Finial", "Gold02", new Vector3(.65f, 3.65f, 0), Vector3.one * .22f, new Vector3(0, 0, 45));
            Save(r, "LanternPost");

            r = G(null, "FlowerTrough");
            B(r, "Cream planter foot", "Cream02", new Vector3(0, .17f, 0), new Vector3(2.6f, .34f, 1.2f), solid: true);
            B(r, "Blue glazed planter", "Blue02", new Vector3(0, .45f, 0), new Vector3(2.4f, .45f, 1.02f));
            B(r, "Gold planter lip", "Gold02", new Vector3(0, .68f, 0), new Vector3(2.6f, .13f, 1.18f));
            B(r, "Living soil", "Brown01", new Vector3(0, .76f, 0), new Vector3(2.25f, .06f, .88f));
            for (int i = 0; i < 6; i++) Flower(r, new Vector3(-.95f + i * .38f, .78f, (i % 2) * .32f - .15f), i % 3 == 0 ? "Purple03" : i % 3 == 1 ? "Cream03" : "Rust05", .85f);
            Save(r, "FlowerTrough");

            r = G(null, "CubeTopiary");
            B(r, "Pot foot", "Cream02", new Vector3(0, .12f, 0), new Vector3(1.4f, .24f, 1.4f), solid: true);
            B(r, "Pot body", "Blue02", new Vector3(0, .48f, 0), new Vector3(1.15f, .7f, 1.15f));
            B(r, "Pot rim", "Gold02", new Vector3(0, .86f, 0), new Vector3(1.4f, .16f, 1.4f));
            B(r, "Clipped stem", "Brown03", new Vector3(0, 1.42f, 0), new Vector3(.22f, 1.05f, .22f));
            B(r, "Lower square crown", "Canopy02", new Vector3(0, 1.8f, 0), new Vector3(1.6f, 1.15f, 1.5f));
            B(r, "Upper crown", "Canopy03", new Vector3(.13f, 2.42f, .08f), new Vector3(1.15f, .65f, 1.05f));
            Save(r, "CubeTopiary");

            r = G(null, "WelcomeArch");
            foreach (float x in new[] { -4.25f, 4.25f })
            {
                B(r, "Footing", "Cream02", new Vector3(x, .25f, 0), new Vector3(1.5f, .5f, 1.5f), solid: true);
                B(r, "Timber gate post", "Brown02", new Vector3(x, 2.9f, 0), new Vector3(.55f, 5.2f, .6f), solid: true);
                B(r, "Gold carved cap", "Gold02", new Vector3(x, 5.45f, 0), new Vector3(.9f, .28f, .9f));
                B(r, "Blue pennant", "Blue03", new Vector3(x + (x < 0 ? -.7f : .7f), 4.3f, 0), new Vector3(1.1f, 1.8f, .12f));
                B(r, "Banner gold stripe", "Gold02", new Vector3(x + (x < 0 ? -.7f : .7f), 4.3f, -.08f), new Vector3(.13f, 1.7f, .08f));
            }
            B(r, "Hanging welcome board", "Brown02", new Vector3(0, 5.4f, 0), new Vector3(7.8f, 1.35f, .4f));
            B(r, "Board inlay", "Blue02", new Vector3(0, 5.4f, -.24f), new Vector3(7.25f, 1.03f, .1f));
            Label(r, "Town name", "ЗВЁЗДНЫЙ САД", new Vector3(0, 5.47f, -.31f), .63f);
            B(r, "Stepped roof 1", "Blue01", new Vector3(0, 6.2f, 0), new Vector3(9.7f, .35f, 1.5f));
            B(r, "Stepped roof 2", "Blue02", new Vector3(0, 6.47f, 0), new Vector3(8.8f, .25f, 1.2f));
            B(r, "Gold roof line", "Gold02", new Vector3(0, 6.64f, 0), new Vector3(8.2f, .12f, .7f));
            Save(r, "WelcomeArch");
        }

        static void BuildTownGround()
        {
            var r = G(null, "GardenIsland");
            float[] widths = { 48, 64, 76, 80, 80, 76, 78, 64 };
            for (int i = 0; i < widths.Length; i++)
            {
                float z = -34 + i * 10;
                B(r, "Deep ochre bedrock " + i, "Clay02", new Vector3(0, -4.2f, z), new Vector3(widths[i] - 4, 5.4f, 10));
                B(r, "Solid island soil " + i, "Earth02", new Vector3(0, -1.3f, z), new Vector3(widths[i], 2, 10), solid: true);
                B(r, "Thick grassy cap " + i, "Meadow01", new Vector3(0, -.15f, z), new Vector3(widths[i], .3f, 10), solid: true);
                foreach (float side in new[] { -1f, 1f })
                {
                    B(r, "Cubic cliff strata", "Clay03", new Vector3(side * (widths[i] * .5f - 1), -2.7f, z + .6f), new Vector3(3.1f, .65f, 9.2f));
                    B(r, "Moss shoulder", "Canopy02", new Vector3(side * (widths[i] * .5f - 1.8f), -.08f, z), new Vector3(3.5f, .16f, 9.5f));
                }
            }
            // The collection is an attached garden terrace, separated by a narrow water garden.
            B(r, "Collection foundation", "Earth02", new Vector3(59, -1.4f, -10), new Vector3(33, 2.8f, 44), solid: true);
            B(r, "Collection bedrock", "Clay02", new Vector3(59, -4.1f, -10), new Vector3(29, 4.8f, 40));
            B(r, "Collection grass", "Meadow01", new Vector3(59, -.1f, -10), new Vector3(33.4f, .2f, 44.4f), solid: true);
            B(r, "Water garden channel", "Water02", new Vector3(40.9f, -.3f, -10), new Vector3(4.1f, .18f, 37));
            B(r, "Water garden blue depth", "Water01", new Vector3(40.65f, -.28f, -11), new Vector3(1.7f, .12f, 31));
            for (int i = 0; i < 8; i++) B(r, "Water glint", "Water03", new Vector3(40.4f + (i % 3) * .6f, -.19f, -26 + i * 4.1f), new Vector3(.18f, .015f, 1.3f));
            Save(r, "GardenIsland");

            BuildUnifiedPaving();

            r = G(null, "GardenBridge");
            B(r, "Bridge accessible deck", "Brown03", new Vector3(0, .05f, 0), new Vector3(9.2f, .1f, 6.5f), solid: true);
            for (int i = 0; i < 17; i++) B(r, "Bridge planks", i % 3 == 0 ? "Brown04" : "Brown03", new Vector3(-4.3f + i * .53f, .12f, 0), new Vector3(.49f, .04f, 6.3f));
            foreach (float z in new[] { -3.1f, 3.1f })
            {
                for (int i = 0; i < 4; i++)
                {
                    B(r, "Bridge post", "Brown02", new Vector3(-4 + i * 2.65f, .73f, z), new Vector3(.28f, 1.46f, .28f), solid: true);
                    B(r, "Gold post cap", "Gold02", new Vector3(-4 + i * 2.65f, 1.5f, z), new Vector3(.4f, .12f, .4f));
                }
                B(r, "Timber handrail", "Brown04", new Vector3(0, 1.23f, z), new Vector3(9.2f, .16f, .2f), solid: true);
            }
            Save(r, "GardenBridge");
        }

        static void BuildUnifiedPaving()
        {
            var r = G(null, "TownPaving");
            // One union of paving cells: junctions never have overlapping coplanar slabs.
            for (int x = -23; x <= 27; x++) for (int z = -24; z <= 25; z++)
            {
                var p = new Vector2(x * 1.5f, z * 1.5f);
                if (!Paved(p)) continue;
                B(r, "Paver mortar", "Stone03", new Vector3(p.x, .045f, p.y), new Vector3(1.5f, .09f, 1.5f));
                bool edge = !Paved(p + Vector2.right * 1.5f) || !Paved(p - Vector2.right * 1.5f)
                    || !Paved(p + Vector2.up * 1.5f) || !Paved(p - Vector2.up * 1.5f);
                string color = edge ? "Cream03" : (Mathf.Abs(x) + Mathf.Abs(z)) % 9 == 0 ? "Cream02" : "Cream01";
                B(r, "Honey limestone paver", color, new Vector3(p.x, .1f, p.y), new Vector3(1.47f, .055f, 1.47f));
            }
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4;
                B(r, "Plaza compass gold inlay", "Gold02", new Vector3(Mathf.Sin(a) * 7.5f, .132f, Mathf.Cos(a) * 7.5f), new Vector3(.3f, .025f, 1.5f), new Vector3(0, i * 45, 0));
            }
            Save(r, "TownPaving");
        }

        static bool Paved(Vector2 p)
        {
            float x = p.x, z = p.y;
            if (Mathf.Abs(x) <= 12 && Mathf.Abs(z) <= 12 && Mathf.Abs(x) + Mathf.Abs(z) <= 18) return true;
            if (Mathf.Abs(x) <= 3 && z >= -35 && z <= 34) return true;
            if (x >= -21 && x <= -12 && ((z >= -12 && z <= -2) || (z >= 5 && z <= 15))) return true;
            if (x >= -18 && x <= -13 && z >= -14 && z <= 25) return true;
            if (x >= -16 && x <= -8 && Mathf.Abs(z) <= 3) return true;
            if (x >= 8 && x <= 40 && z >= -6.5f && z <= -1.5f) return true;
            if (x >= 24 && x <= 29 && z >= -6 && z <= 24) return true;
            if (x >= 13 && x <= 22 && z >= -17 && z <= -10) return true;
            if (SegmentDistance(p,new Vector2(8,-8),new Vector2(15,-14)) < 2.2f) return true;
            if (SegmentDistance(p,new Vector2(-6,-9),new Vector2(-12,-21)) < 2.4f) return true;
            Vector2[] gallery = {new Vector2(-27,17),new Vector2(-17,25),new Vector2(-6,30),new Vector2(6,30),new Vector2(17,25),new Vector2(27,17)};
            for(int i=1;i<gallery.Length;i++)if(SegmentDistance(p,gallery[i-1],gallery[i]) < 3) return true;
            return false;
        }

        static float SegmentDistance(Vector2 p,Vector2 a,Vector2 b)
        {
            Vector2 d=b-a;return Vector2.Distance(p,a+d*Mathf.Clamp01(Vector2.Dot(p-a,d)/d.sqrMagnitude));
        }

        static void BuildHeartTree()
        {
            var r = G(null, "HeartOfTheGarden");
            B(r, "Octagonal fountain plinth", "Cream01", new Vector3(0, .23f, 0), new Vector3(6.7f, .46f, 6.7f), new Vector3(0, 45, 0), true);
            B(r, "Fountain blue basin", "Blue02", new Vector3(0, .5f, 0), new Vector3(5.8f, .35f, 5.8f), new Vector3(0, 45, 0));
            B(r, "Still turquoise water", "Water02", new Vector3(0, .72f, 0), new Vector3(5.2f, .12f, 5.2f), new Vector3(0, 45, 0));
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4;
                B(r, "Cream fountain coping", "Cream03", new Vector3(Mathf.Sin(a) * 3.2f, .71f, Mathf.Cos(a) * 3.2f), new Vector3(2.6f, .3f, .48f), new Vector3(0, i * 45, 0), true);
                Glow(r, "Gold fountain rune", "gold", new Vector3(Mathf.Sin(a) * 3.38f, .48f, Mathf.Cos(a) * 3.38f), Vector3.one * .18f, new Vector3(0, i * 45, 45));
            }
            B(r, "Tree moss island", "Canopy02", new Vector3(0, .85f, 0), new Vector3(2.7f, .32f, 2.7f), new Vector3(0, 12, 0), true);
            int treeStart = r.childCount;
            B(r, "Ancient warm trunk", "Brown02", new Vector3(0, 3, 0), new Vector3(1.32f, 4.7f, 1.25f), new Vector3(0, 0, -6), true);
            B(r, "Bright trunk face", "Brown03", new Vector3(-.58f, 2.9f, -.15f), new Vector3(.28f, 4.2f, .95f), new Vector3(0, 0, -6));
            for (int i = 0; i < 5; i++)
            {
                float a = i * 72 * Mathf.Deg2Rad;
                Ray(r, "Visible reaching root", "Brown02", new Vector3(0, 1.05f, 0), new Vector3(Mathf.Sin(a) * 1.9f, .88f, Mathf.Cos(a) * 1.9f), .4f);
            }
            Ray(r, "Left lifted branch", "Brown02", new Vector3(-.2f, 3.8f, 0), new Vector3(-2.7f, 6.3f, .3f), .72f);
            Ray(r, "Right lifted branch", "Brown03", new Vector3(.2f, 4.2f, 0), new Vector3(2.8f, 6.7f, .1f), .67f);
            Ray(r, "Back branch", "Brown02", new Vector3(0, 4.5f, .2f), new Vector3(.3f, 7, 2.3f), .62f);
            var crowns = new[] { new Vector4(-3.3f, 6.6f, .2f, 3.8f), new Vector4(-1.3f, 7.6f, .8f, 4.2f), new Vector4(2.3f, 7.2f, .1f, 4.6f), new Vector4(.3f, 8.4f, 1.8f, 3.5f), new Vector4(0, 6.6f, -1.5f, 3.5f) };
            for (int i = 0; i < crowns.Length; i++)
            {
                var c = crowns[i];
                B(r, "Sculpted square canopy " + i, i % 2 == 0 ? "Canopy02" : "Canopy03", new Vector3(c.x, c.y, c.z), new Vector3(c.w, 1.8f, c.w * .82f));
                B(r, "Sunlit canopy tier " + i, "Canopy04", new Vector3(c.x + .15f, c.y + 1, c.z + .08f), new Vector3(c.w * .68f, .6f, c.w * .6f));
                foreach (float side in new[] { -1f, 1f }) B(r, "Cream cubic blossom", "Cream03", new Vector3(c.x + side * c.w * .33f, c.y + .4f, c.z - c.w * .4f), new Vector3(.6f, .42f, .32f));
            }
            for (int i = 0; i < 9; i++)
            {
                float a = i * 2.39996f;
                Glow(r, "Starfruit lantern", "gold", new Vector3(Mathf.Sin(a) * 2.6f, 4.3f + (i % 3) * .47f, Mathf.Cos(a) * 2.5f), new Vector3(.22f, .32f, .22f), new Vector3(0, 30, 45));
            }
            var silhouette = G(r, "Editable_tree_silhouette");
            foreach (var child in r.Cast<Transform>().Skip(treeStart).Where(t => t != silhouette).ToArray()) child.SetParent(silhouette, false);
            silhouette.localScale = new Vector3(1, .78f, 1);
            Anchor(r, "VisualFocus", new Vector3(0, 4, 0));
            Save(r, "HeartOfTheGarden");
        }

        static void BuildGardenHouse()
        {
            var r = G(null, "GardenTownhouse");
            B(r, "Plaster house body", "Cream02", new Vector3(0, 2.6f, 0), new Vector3(6.6f, 5.2f, 5.4f), solid: true);
            B(r, "Stone foundation", "Stone03", new Vector3(0, .3f, 0), new Vector3(7, .6f, 5.8f));
            foreach (float x in new[] { -3.25f, 0, 3.25f }) B(r, "Oak framing", "Brown02", new Vector3(x, 2.8f, -2.77f), new Vector3(.22f, 5, .18f));
            foreach (float y in new[] { .8f, 3.2f, 5.1f }) B(r, "Timber crosspiece", "Brown02", new Vector3(0, y, -2.79f), new Vector3(6.7f, .22f, .2f));
            B(r, "Arched square door", "Brown03", new Vector3(0, 1.45f, -2.9f), new Vector3(1.4f, 2.7f, .25f));
            B(r, "Door frame top", "Gold01", new Vector3(0, 2.88f, -3.05f), new Vector3(1.75f, .2f, .15f));
            B(r, "Brass handle", "Gold03", new Vector3(.4f, 1.45f, -3.08f), new Vector3(.12f, .12f, .09f));
            foreach (float x in new[] { -1.9f, 1.9f }) foreach (float y in new[] { 2f, 4.1f })
            {
                B(r, "Oak window frame", "Brown02", new Vector3(x, y, -2.91f), new Vector3(1.28f, 1.5f, .2f));
                B(r, "Warm window glass", "Gold03", new Vector3(x, y, -3.04f), new Vector3(.98f, 1.22f, .05f));
                B(r, "Cream mullion", "Cream03", new Vector3(x, y, -3.09f), new Vector3(.1f, 1.3f, .06f));
                B(r, "Cream transom", "Cream03", new Vector3(x, y, -3.09f), new Vector3(1.1f, .1f, .06f));
                B(r, "Blue shutter", "Blue02", new Vector3(x - .85f, y, -2.98f), new Vector3(.35f, 1.42f, .15f));
            }
            for (int i = 0; i < 7; i++) B(r, "Chunky stepped blue roof", i % 2 == 0 ? "Blue02" : "Blue03", new Vector3(0, 5.3f + i * .4f, 0), new Vector3(8 - i * .92f, .45f, 6.8f - i * .1f));
            B(r, "Roof gold ridge", "Gold02", new Vector3(0, 8.05f, 0), new Vector3(1.2f, .22f, 6.3f));
            B(r, "Tall stone chimney", "Cream01", new Vector3(2.2f, 6.9f, 1.5f), new Vector3(.9f, 3.1f, 1));
            B(r, "Chimney coping", "Cream03", new Vector3(2.2f, 8.5f, 1.5f), new Vector3(1.3f, .3f, 1.4f));
            Place(r, "FlowerTrough", new Vector3(-1.9f, .1f, -3.3f), 0, .75f);
            Place(r, "FlowerTrough", new Vector3(1.9f, .1f, -3.3f), 0, .75f);
            Save(r, "GardenTownhouse");
        }

        static void BuildCollection()
        {
            var r = G(null, "EchoPedestal");
            B(r, "Exhibition square base", "Stone02", new Vector3(0, .18f, 0), new Vector3(3.25f, .36f, 3.25f), solid: true);
            B(r, "Cream plinth", "Cream02", new Vector3(0, .5f, 0), new Vector3(2.9f, .4f, 2.9f), solid: true);
            B(r, "Dark display inset", "Blue01", new Vector3(0, .74f, 0), new Vector3(2.6f, .08f, 2.6f));
            foreach (float x in new[] { -1.15f, 1.15f }) foreach (float z in new[] { -1.15f, 1.15f }) Glow(r, "Projection locator", "cyan", new Vector3(x, .82f, z), Vector3.one * .18f);
            B(r, "Empty boss identity plate", "Brown02", new Vector3(0, .5f, -1.53f), new Vector3(2, .38f, .13f));
            // Three small inset windows reserve future projection-upgrade state, without behaviour.
            for (int i = 0; i < 3; i++) B(r, "Upgrade gem socket " + (i + 1), "Gold02", new Vector3(-.5f + i * .5f, .5f, -1.62f), new Vector3(.17f, .17f, .08f), new Vector3(0, 0, 45));
            B(r, "Rot collection spout", "Gold01", new Vector3(1.28f, .45f, -.75f), new Vector3(.45f, .2f, .3f));
            B(r, "Rot collection basin", "Blue02", new Vector3(1.6f, .2f, -.75f), new Vector3(.42f, .4f, .6f));
            Glow(r, "Stored rot visual", "green", new Vector3(1.6f, .42f, -.75f), new Vector3(.29f, .04f, .44f));
            Anchor(r, "BossProjectionAnchor", new Vector3(0, .8f, 0));
            Anchor(r, "UpgradeAnchor", new Vector3(0, .5f, -1.8f));
            Anchor(r, "RotCollectionAnchor", new Vector3(1.6f, .45f, -.75f));
            Save(r, "EchoPedestal");

            for (int type = 0; type < 4; type++)
            {
                r = G(null, "BossEcho_" + type);
                string c = type % 2 == 0 ? "Ice02" : "Purple02";
                if (type == 0)
                {
                    B(r, "Golem chest", c, new Vector3(0, 1.25f, 0), new Vector3(1.25f, 1.25f, .7f));
                    B(r, "Golem head", "Ice03", new Vector3(0, 2.25f, 0), new Vector3(.8f, .7f, .7f));
                    foreach (float x in new[] { -1f, 1f })
                    {
                        B(r, "Golem floating fist", c, new Vector3(x, 1.15f, -.1f), new Vector3(.6f, .7f, .7f), new Vector3(0, 0, -x * 12));
                        B(r, "Golem leg", c, new Vector3(x * .35f, .35f, 0), new Vector3(.45f, .6f, .55f));
                        Glow(r, "Golem eye", "cyan", new Vector3(x * .2f, 2.3f, -.38f), new Vector3(.13f, .13f, .08f));
                    }
                }
                else if (type == 1)
                {
                    B(r, "Stag head", c, new Vector3(0, 1.7f, -.3f), new Vector3(.7f, .9f, .7f));
                    B(r, "Stag torso", c, new Vector3(0, 1.05f, .3f), new Vector3(.85f, .9f, 1.25f));
                    foreach (float side in new[] { -1f, 1f })
                    {
                        Ray(r, "Antler branch", "Purple03", new Vector3(side * .23f, 2.1f, -.2f), new Vector3(side * .9f, 2.9f, 0), .14f);
                        Ray(r, "Antler tine", "Purple03", new Vector3(side * .6f, 2.55f, -.1f), new Vector3(side * 1.1f, 2.75f, -.1f), .12f);
                        foreach (float z in new[] { -.15f, .75f }) B(r, "Stag slender leg", c, new Vector3(side * .32f, .35f, z), new Vector3(.22f, .7f, .23f));
                    }
                }
                else if (type == 2)
                {
                    B(r, "Winged wyrm body", c, new Vector3(0, 1.15f, 0), new Vector3(.75f, 1.2f, .8f));
                    B(r, "Wyrm snout", "Ice03", new Vector3(0, 2, -.32f), new Vector3(.65f, .55f, 1.1f));
                    foreach (float side in new[] { -1f, 1f })
                    {
                        B(r, "Wyrm angled wing", c, new Vector3(side * .9f, 1.8f, .15f), new Vector3(1.3f, .2f, 1.3f), new Vector3(0, side * 18, side * 30));
                        B(r, "Wing trailing tip", "Ice03", new Vector3(side * 1.5f, 2.15f, .5f), new Vector3(.6f, .15f, .8f), new Vector3(0, side * 18, side * 30));
                    }
                    Ray(r, "Wyrm tail", c, new Vector3(0, .9f, .25f), new Vector3(.6f, .4f, 1.2f), .25f);
                }
                else
                {
                    B(r, "Crowned lich robe", c, new Vector3(0, .85f, 0), new Vector3(1.1f, 1.7f, .7f));
                    B(r, "Lich mask", "Purple03", new Vector3(0, 2.1f, 0), new Vector3(.75f, .65f, .65f));
                    for (int i = 0; i < 3; i++) B(r, "Lich crown spike", "Gold02", new Vector3(-.35f + i * .35f, 2.65f, 0), new Vector3(.2f, .6f + (i == 1 ? .25f : 0), .2f));
                    Ray(r, "Lich outstretched arm", c, new Vector3(.5f, 1.6f, 0), new Vector3(1.1f, 2.1f, -.2f), .3f);
                    Ray(r, "Lich staff", "Purple03", new Vector3(-1, .2f, 0), new Vector3(-1, 2.8f, 0), .13f);
                    Glow(r, "Lich staff gem", "purple", new Vector3(-1, 2.9f, 0), Vector3.one * .43f, new Vector3(0, 0, 45));
                }
                for (int i = 0; i < 4; i++) Glow(r, "Projection pixels", "cyan", new Vector3(-1.2f + i * .75f, .8f + (i % 3) * .6f, .8f), Vector3.one * .11f);
                Save(r, "BossEcho_" + type);
            }

            r = G(null, "CollectorsGarden");
            B(r, "Collection central avenue", "Cream01", new Vector3(0, .07f, 1), new Vector3(5.5f, .14f, 38));
            B(r, "Collection front walk", "Cream01", new Vector3(0, .08f, -11), new Vector3(28, .15f, 5));
            B(r, "Side entrance collection walk", "Cream01", new Vector3(0, .08f, 6), new Vector3(29, .15f, 3.5f));
            for (int row = 0; row < 2; row++) for (int col = 0; col < 4; col++)
            {
                float x = new[] { -10f, -5f, 5f, 10f }[col], z = -5 + row * 7;
                var slot = Place(r, "EchoPedestal", new Vector3(x, 0, z)); slot.name = "Active display slot " + (row * 4 + col + 1).ToString("00");
                if ((row == 0 && col % 2 == 0) || (row == 1 && col % 2 == 1))
                    Place(r, "BossEcho_" + (row * 2 + col / 2), new Vector3(x, .82f, z));
                B(r, "Slot walkway", "Cream01", new Vector3(x, .07f, z - 2.3f), new Vector3(4.4f, .1f, 1.1f));
                Label(r, "Collection slot plaque", (row * 4 + col + 1).ToString("00"), new Vector3(x, .55f, z - 1.67f), .2f);
            }
            for (int row = 0; row < 2; row++) for (int col = 0; col < 4; col++)
            {
                float x = new[] { -10f, -5f, 5f, 10f }[col], z = 10 + row * 6;
                var reserve = G(r, "Expansion plot " + (row * 4 + col + 9).ToString("00")); reserve.localPosition = new Vector3(x, 0, z);
                B(reserve, "Inset future foundation", "Stone03", new Vector3(0, .06f, 0), new Vector3(3.3f, .12f, 3.3f));
                B(reserve, "Unopened grassy slot", "Moss03", new Vector3(0, .15f, 0), new Vector3(2.9f, .1f, 2.9f));
                foreach (float xx in new[] { -1.45f, 1.45f }) foreach (float zz in new[] { -1.45f, 1.45f }) B(reserve, "Expansion corner marker", "Gold01", new Vector3(xx, .22f, zz), Vector3.one * .2f);
                Anchor(reserve, "FutureBossProjectionAnchor", new Vector3(0, .8f, 0));
            }
            // Garden boundary and framed future terraces are distinct from the active exhibition.
            foreach (float x in new[] { -14.4f, 14.4f })
            {
                if (x < 0)
                {
                    B(r, "West wall south of entrance", "Cream02", new Vector3(x, .6f, -6.5f), new Vector3(.65f, 1.2f, 20), solid: true);
                    B(r, "West wall north of entrance", "Cream02", new Vector3(x, .6f, 14.5f), new Vector3(.65f, 1.2f, 12), solid: true);
                    B(r, "South blue wall cap", "Blue02", new Vector3(x, 1.25f, -6.5f), new Vector3(.85f, .18f, 20));
                    B(r, "North blue wall cap", "Blue02", new Vector3(x, 1.25f, 14.5f), new Vector3(.85f, .18f, 12));
                }
                else
                {
                    B(r, "Low garden wall", "Cream02", new Vector3(x, .6f, 2), new Vector3(.65f, 1.2f, 37), solid: true);
                    B(r, "Wall blue cap", "Blue02", new Vector3(x, 1.25f, 2), new Vector3(.85f, .18f, 37));
                }
                for (int i = 0; i < 6; i++)
                {
                    if (x < 0 && i == 3) continue;
                    B(r, "Wall finial footing", "Cream03", new Vector3(x, 1.25f, -14 + i * 7), new Vector3(1.1f, .5f, 1.1f));
                    B(r, "Golden wall finial", "Gold02", new Vector3(x, 1.68f, -14 + i * 7), new Vector3(.4f, .5f, .4f), new Vector3(0, 45, 0));
                }
            }
            B(r, "Rear wall", "Cream02", new Vector3(0, .6f, 20.5f), new Vector3(29, 1.2f, .7f), solid: true);
            B(r, "Rear wall cap", "Blue02", new Vector3(0, 1.25f, 20.5f), new Vector3(29, .18f, .9f));
            foreach (float x in new[] { -12f, 12f }) for (int i = 0; i < 3; i++) Place(r, "FlowerTrough", new Vector3(x, 0, -10 + i * 9), 90, .7f);
            Place(r, "GardenBench", new Vector3(0, 0, 19), 180);
            foreach (float x in new[] { -3.5f, 3.5f }) Place(r, "LanternPost", new Vector3(x, 0, -13), x < 0 ? 0 : 180);
            foreach (float x in new[] { -3.4f, 3.4f }) B(r, "Garden welcome pillar", "Cream02", new Vector3(x, 2.5f, -15), new Vector3(.7f, 5, .7f), solid: true);
            B(r, "Collection header", "Blue01", new Vector3(0, 4.8f, -15), new Vector3(7.9f, 1, .3f));
            Label(r, "Collection title", "САД ЭХА", new Vector3(0, 4.87f, -15.2f), .62f);
            Label(r, "Collection subtitle", "КОЛЛЕКЦИЯ ПОБЕЖДЁННЫХ", new Vector3(0, 4.38f, -15.22f), .19f);
            B(r, "Expansion terrace lintel", "Brown02", new Vector3(0, 2.6f, 7), new Vector3(5, .65f, .25f));
            Label(r, "Expansion sign", "РАСШИРЕНИЕ САДА", new Vector3(0, 2.63f, 6.82f), .28f);
            Anchor(r, "BaseOwnerAnchor", new Vector3(0, .2f, -9));
            Anchor(r, "BaseExpansionAnchor", new Vector3(0, .2f, 7));
            Save(r, "CollectorsGarden");
        }
    }
}
