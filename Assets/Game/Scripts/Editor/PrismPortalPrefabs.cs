using UnityEngine;

namespace SoloLeveling.Combat.Editor
{
    // Editor-time cube recipes. The frame, miniature world and seal stay editable.
    public static partial class PrismHubBuilder
    {
        static void BuildWorlds()
        {
            string[] names = { "Forest", "Conifer", "Autumn", "Winter", "Dead", "Volcanic" };
            string[] titles = { "ЛЕС", "СКАЛИСТЫЙ БОР", "ОСЕННИЙ ЛЕС", "ЗИМНИЙ ЛЕС", "МЁРТВАЯ ЗЕМЛЯ", "ВУЛКАНЫ" };
            string[] body = { "Emerald", "Slate", "Rose", "Blue", "Indigo", "Ink" };
            string[] accents = { "Lime", "Cyan", "Gold", "Ice", "Magenta", "Orange" };
            for (int i = 0; i < names.Length; i++)
            {
                var r = G(null, "Portal_" + names[i]);
                PrismPortalFrame(r, titles[i], body[i], accents[i], i);
                PrismPortalLandscape(r, i);
                PrismPortalSilhouette(r, i);
                if (i >= 2) PrismPortalSeal(r);
                else
                {
                    B(r, "Available status plaque", "Ink", new Vector3(0, .44f, -2.28f), new Vector3(2.25f, .47f, .16f));
                    Label(r, "Available text", "ОТКРЫТ", new Vector3(0, .46f, -2.39f), .27f, "Lime");
                    for (int j = 0; j < 3; j++)
                        Glow(r, "Entry chevron " + j, accents[i], new Vector3(0, .2f, -1.82f + j * .46f), new Vector3(.25f, .07f, .25f), new Vector3(0, 45, 0));
                }
                Spark(r, "World motes", accents[i], new Vector3(0, 2.5f, -.3f), 1.35f, 16);
                Anchor(r, "PortalDestinationAnchor", new Vector3(0, .2f, .9f));
                Anchor(r, "InteractionAnchor", new Vector3(0, .2f, -3.05f));
                Save(r, "Portal_" + names[i]);
            }
        }

        static void PrismPortalFrame(Transform r, string title, string body, string accent, int index)
        {
            B(r, "Broad stud footing", "Indigo", new Vector3(0, .08f, 0), new Vector3(6.7f, .16f, 5.3f), solid: true);
            B(r, "Bright rim footing", accent, new Vector3(0, .18f, -.05f), new Vector3(6.3f, .09f, 4.9f));
            B(r, "Portal threshold", "Ink", new Vector3(0, .27f, -.6f), new Vector3(4.6f, .1f, 3.3f));
            foreach (float side in new[] { -1f, 1f })
            {
                B(r, "Pylon shoe", body, new Vector3(side * 2.5f, .5f, .25f), new Vector3(1.1f, .7f, 1.65f), solid: true);
                B(r, "Main stud pylon", body, new Vector3(side * 2.53f, 2.9f, .25f), new Vector3(.72f, 4.6f, 1.3f), solid: true);
                Glow(r, "Inner power seam", accent, new Vector3(side * 2.1f, 2.91f, -.49f), new Vector3(.13f, 4.64f, .14f));
                for (int band = 0; band < 3; band++)
                {
                    B(r, "Pylon bright collar", accent, new Vector3(side * 2.53f, 1.13f + band * 1.67f, -.03f), new Vector3(.94f, .22f, 1.55f));
                    B(r, "Collar white inset", "White", new Vector3(side * 2.53f, 1.13f + band * 1.67f, -.84f), new Vector3(.48f, .11f, .08f));
                }
                B(r, "Capital", "White", new Vector3(side * 2.53f, 5.26f, .2f), new Vector3(1.12f, .35f, 1.6f));
            }
            B(r, "Stepped arch lintel", body, new Vector3(0, 5.56f, .2f), new Vector3(5.82f, .43f, 1.7f), solid: true);
            Glow(r, "Header underside", accent, new Vector3(0, 5.29f, -.62f), new Vector3(4.05f, .12f, .14f));
            B(r, "Floating title backing", "Ink", new Vector3(0, 6.22f, -.65f), new Vector3(6.6f, .72f, .25f));
            B(r, "Title top highlight", accent, new Vector3(0, 6.62f, -.65f), new Vector3(6.75f, .12f, .32f));
            Label(r, "Destination title", title, new Vector3(0, 6.25f, -.815f), index == 1 || index == 4 ? .4f : .46f, "White");
            B(r, "World number tab", accent, new Vector3(-2.68f, 5.9f, -.84f), new Vector3(.75f, .39f, .16f));
            Label(r, "World index", (index + 1).ToString("00"), new Vector3(-2.68f, 5.92f, -.94f), .24f, "Ink");

            // Layered opaque light architecture avoids overlapping transparent portal planes.
            B(r, "Portal shadow depth", "Ink", new Vector3(0, 2.78f, 1.13f), new Vector3(3.84f, 4.68f, .28f));
            B(r, "Distant world color", body, new Vector3(0, 2.83f, .95f), new Vector3(3.55f, 4.42f, .12f));
            PrismPortalDiamond(r, "Outer dimensional diamond", accent, new Vector3(0, 3.04f, .78f), 1.44f, .08f);
            PrismPortalDiamond(r, "Inner dimensional diamond", "White", new Vector3(0, 3.04f, .65f), .9f, .045f);
            Glow(r, "Hanging navigation star", accent, new Vector3(0, 4.78f, .46f), Vector3.one * .36f, new Vector3(20, 25, 45));
            for (int k = 0; k < 4; k++)
                B(r, "Portal depth pixels", accent, new Vector3(-1.5f + k * .93f, 3.62f + (k % 2) * .49f, .45f), Vector3.one * .14f, new Vector3(10, k * 25, 30));
        }

        static void PrismPortalDiamond(Transform parent, string name, string color, Vector3 p, float radius, float width)
        {
            var ring = G(parent, name); ring.localPosition = p; ring.localRotation = Quaternion.Euler(0, 0, 45);
            foreach (float s in new[] { -1f, 1f })
            {
                Glow(ring, "Vertical diamond edge", color, new Vector3(s * radius, 0, 0), new Vector3(width, radius * 2, width));
                Glow(ring, "Horizontal diamond edge", color, new Vector3(0, s * radius, 0), new Vector3(radius * 2, width, width));
            }
        }

        static void PrismPortalLandscape(Transform r, int biome)
        {
            var w = G(r, "Miniature_World_" + biome); w.localPosition = new Vector3(0, .37f, -.05f);
            string ground = new[] { "Leaf", "Stone", "Gold", "Ice", "Purple", "Red" }[biome];
            B(w, "Miniature ground", ground, new Vector3(0, .12f, .25f), new Vector3(3.7f, .24f, 1.65f));
            if (biome == 0)
            {
                PrismWindowOak(w, new Vector3(-.83f, .2f, -.03f), "Lime", 1);
                PrismWindowOak(w, new Vector3(1.02f, .2f, .47f), "Emerald", .74f);
                B(w, "Tiny pool", "Cyan", new Vector3(.2f, .25f, -.47f), new Vector3(1.1f, .06f, .52f));
                for (int i = 0; i < 3; i++) B(w, "Flower squares", i % 2 == 0 ? "Pink" : "Yellow", new Vector3(-1.3f + i * 1.12f, .42f, -.65f), Vector3.one * .2f);
            }
            else if (biome == 1)
            {
                PrismWindowPine(w, new Vector3(-1.02f, .2f, -.1f), "Emerald", 1);
                PrismWindowPine(w, new Vector3(.83f, .2f, .44f), "Teal", .83f);
                B(w, "Tall jagged crag", "Slate", new Vector3(.15f, 1.05f, .45f), new Vector3(.8f, 1.85f, .66f), new Vector3(0, -12, 9));
                B(w, "Pale cliff cap", "Stone", new Vector3(.04f, 2.05f, .45f), new Vector3(.77f, .34f, .7f));
                B(w, "Foreground crag", "Stone", new Vector3(.32f, .59f, -.25f), new Vector3(.8f, .72f, .65f), new Vector3(0, 20, 0));
            }
            else if (biome == 2)
            {
                PrismWindowOak(w, new Vector3(-.6f, .2f, .15f), "Orange", 1.1f);
                PrismWindowOak(w, new Vector3(1.05f, .2f, .4f), "Red", .7f);
                B(w, "Golden fallen leaf bank", "Yellow", new Vector3(-.5f, .3f, -.55f), new Vector3(2.2f, .12f, .6f));
                for (int i = 0; i < 5; i++) B(w, "Suspended amber leaf", i % 2 == 0 ? "Gold" : "Rose", new Vector3(-1.3f + i * .6f, 1.2f + (i % 3) * .51f, -.58f), new Vector3(.2f, .07f, .3f), new Vector3(15, 20 * i, 30));
            }
            else if (biome == 3)
            {
                PrismWindowPine(w, new Vector3(-1.05f, .2f, .1f), "White", .84f);
                for (int i = 0; i < 3; i++)
                {
                    B(w, "Glacier tier", i % 2 == 0 ? "Cyan" : "Ice", new Vector3(.6f + i * .23f, .52f + i * .57f, .45f), new Vector3(1.7f - i * .4f, .7f, .94f));
                    Glow(w, "Ice facet", "White", new Vector3(.8f + i * .2f, .7f + i * .57f, -.05f), new Vector3(.14f, .49f, .08f));
                }
                B(w, "Snow bank", "White", new Vector3(0, .38f, -.56f), new Vector3(2.8f, .25f, .5f));
            }
            else if (biome == 4)
            {
                Ray(w, "Dead pale tree trunk", "Ice", new Vector3(-.7f, .2f, .1f), new Vector3(-.7f, 2.4f, .1f), .23f);
                Ray(w, "Dead branch left", "White", new Vector3(-.7f, 1.25f, .1f), new Vector3(-1.4f, 2.1f, .1f), .14f);
                Ray(w, "Dead branch right", "White", new Vector3(-.7f, 1.7f, .1f), new Vector3(.05f, 2.3f, .1f), .13f);
                B(w, "Tombstone", "Slate", new Vector3(.8f, .82f, .2f), new Vector3(.8f, 1.3f, .32f), new Vector3(0, 0, -8));
                Glow(w, "Tombstone rune", "Magenta", new Vector3(.8f, .98f, -.01f), new Vector3(.13f, .45f, .08f));
                B(w, "Wicked ground crystal", "Magenta", new Vector3(.1f, .7f, -.5f), new Vector3(.37f, .9f, .37f), new Vector3(0, 25, -18));
            }
            else
            {
                for (int i = 0; i < 4; i++) B(w, "Miniature volcano tier", i % 2 == 0 ? "Ink" : "Slate", new Vector3(.1f, .52f + i * .4f, .35f), new Vector3(2.65f - i * .57f, .48f, 1.13f - i * .15f));
                Glow(w, "Volcano crater", "Orange", new Vector3(.1f, 1.98f, .35f), new Vector3(.5f, .15f, .52f));
                Glow(w, "Bright lava fall", "Yellow", new Vector3(.1f, 1.14f, -.29f), new Vector3(.16f, 1.45f, .1f));
                Glow(w, "Lava bank", "Orange", new Vector3(.3f, .3f, -.52f), new Vector3(2.55f, .08f, .46f));
                for (int i = 0; i < 4; i++) Glow(w, "Drifting volcano ember", i % 2 == 0 ? "Yellow" : "Red", new Vector3(-1.3f + i * .7f, 2.2f + (i % 2) * .58f, .15f), Vector3.one * .14f, new Vector3(0, 0, 45));
            }
        }

        static void PrismWindowOak(Transform p, Vector3 at, string leaves, float scale)
        {
            var r = G(p, "Tiny cubic oak"); r.localPosition = at; r.localScale = Vector3.one * scale;
            B(r, "Tiny oak trunk", "Wood", new Vector3(0, 1, 0), new Vector3(.27f, 1.9f, .3f));
            B(r, "Tiny oak crown", leaves, new Vector3(0, 2, 0), new Vector3(1.45f, .76f, .9f));
            B(r, "Tiny oak crown top", leaves == "Lime" ? "Leaf" : "Gold", new Vector3(.1f, 2.55f, .03f), new Vector3(.9f, .4f, .7f));
            Ray(r, "Tiny oak branch", "Wood", new Vector3(0, 1.1f, 0), new Vector3(.65f, 1.8f, 0), .2f);
        }

        static void PrismWindowPine(Transform p, Vector3 at, string needles, float scale)
        {
            var r = G(p, "Tiny stepped pine"); r.localPosition = at; r.localScale = Vector3.one * scale;
            B(r, "Tiny pine trunk", "Wood", new Vector3(0, .65f, 0), new Vector3(.21f, 1.2f, .23f));
            for (int i = 0; i < 4; i++) B(r, "Tiny pine needle tier", needles, new Vector3(0, .9f + i * .43f, 0), new Vector3(1.28f - i * .27f, .5f, .84f - i * .15f));
        }

        static void PrismPortalSilhouette(Transform r, int biome)
        {
            foreach (float s in new[] { -1f, 1f })
            {
                if (biome == 0)
                {
                    B(r, "Living tree side trunk", "Wood", new Vector3(s * 2.92f, 2.2f, .73f), new Vector3(.35f, 3.8f, .6f));
                    B(r, "Giant square leaf shoulder", "Leaf", new Vector3(s * 2.55f, 4.4f, .54f), new Vector3(1.65f, 1.25f, 1.5f));
                    B(r, "Lime leaf crest", "Lime", new Vector3(s * 2.04f, 5.17f, .6f), new Vector3(1.5f, .63f, 1.3f));
                    B(r, "Golden square fruit", "Gold", new Vector3(s * 2.9f, 3.8f, -.34f), new Vector3(.28f, .39f, .28f), new Vector3(0, 0, 45));
                }
                else if (biome == 1)
                {
                    B(r, "Rocky shoulder pillar", "Slate", new Vector3(s * 2.94f, 1.75f, .8f), new Vector3(.7f, 2.8f, 1.4f), new Vector3(0, 0, s * -7));
                    B(r, "Cyan cliff facet", "Cyan", new Vector3(s * 3.05f, 2.15f, -.04f), new Vector3(.15f, 2.05f, .12f), new Vector3(0, 0, s * -7));
                    for (int i = 0; i < 3; i++) B(r, "Conifer arch needles", i % 2 == 0 ? "Emerald" : "Teal", new Vector3(s * 2.65f, 4.2f + i * .55f, .7f), new Vector3(1.5f - i * .35f, .65f, 1.5f - i * .25f));
                }
                else if (biome == 2)
                {
                    for (int i = 0; i < 4; i++) B(r, "Giant autumn wreath leaf", i % 2 == 0 ? "Orange" : "Gold", new Vector3(s * (2.7f - i * .2f), 1.45f + i * 1.2f, .65f), new Vector3(.9f, 1.23f, .72f), new Vector3(0, 0, s * (18 + i * 7)));
                    B(r, "Red leaf vein", "Red", new Vector3(s * 2.95f, 3.6f, -.04f), new Vector3(.16f, 2.3f, .15f), new Vector3(0, 0, s * 20));
                }
                else if (biome == 3)
                {
                    for (int i = 0; i < 4; i++) B(r, "Faceted ice shoulder", i % 2 == 0 ? "Ice" : "Cyan", new Vector3(s * (2.9f - i * .08f), 1.25f + i * 1.18f, .65f), new Vector3(.7f - i * .08f, 1.4f, 1.1f - i * .15f), new Vector3(0, 0, s * -5));
                    B(r, "Snow pylon cap", "White", new Vector3(s * 2.53f, 5.49f, .25f), new Vector3(1.3f, .24f, 1.75f));
                    Glow(r, "Frost diamond", "Cyan", new Vector3(s * 2.63f, 3.66f, -.9f), new Vector3(.4f, .4f, .14f), new Vector3(0, 0, 45));
                }
                else if (biome == 4)
                {
                    B(r, "Huge pale bone", "White", new Vector3(s * 2.95f, 2.55f, .7f), new Vector3(.38f, 4.4f, .66f), new Vector3(0, 0, s * -7));
                    B(r, "Bone shoulder joint", "Ice", new Vector3(s * 2.72f, 4.79f, .7f), new Vector3(.75f, .75f, .88f), new Vector3(0, 0, 12));
                    for (int i = 0; i < 3; i++) B(r, "Magenta rib spike", "Magenta", new Vector3(s * 3.01f, 1.55f + i * 1.02f, .15f), new Vector3(.85f, .22f, .45f), new Vector3(0, 0, s * -24));
                    B(r, "Bone gate fang", "White", new Vector3(s * .85f, 5.04f, -.57f), new Vector3(.35f, .66f, .35f));
                }
                else
                {
                    for (int i = 0; i < 4; i++)
                    {
                        B(r, "Basalt knuckle", i % 2 == 0 ? "Ink" : "Slate", new Vector3(s * 2.87f, .8f + i * 1.18f, .6f), new Vector3(.88f, .92f, 1.4f));
                        Glow(r, "Lava seam", i % 2 == 0 ? "Orange" : "Red", new Vector3(s * 2.87f, 1.36f + i * 1.18f, -.14f), new Vector3(.9f, .17f, .12f));
                    }
                    B(r, "Volcano curved horn", "Ink", new Vector3(s * 2.62f, 5.41f, .58f), new Vector3(.45f, 1.2f, .7f), new Vector3(0, 0, s * -26));
                    Glow(r, "Lava horn tip", "Yellow", new Vector3(s * 2.39f, 5.95f, .58f), new Vector3(.23f, .23f, .4f), new Vector3(0, 0, s * -26));
                }
            }
            if (biome == 0) B(r, "Leaf crown above portal", "Lime", new Vector3(0, 6.43f, .78f), new Vector3(2.7f, .75f, 1.35f));
            if (biome == 1) B(r, "Mountain tooth above portal", "Stone", new Vector3(0, 6.35f, .8f), new Vector3(.85f, 1.15f, .9f), new Vector3(0, 0, 8));
            if (biome == 2) B(r, "Maple crown leaf", "Orange", new Vector3(0, 6.37f, .7f), new Vector3(.85f, .85f, .65f), new Vector3(0, 0, 45));
            if (biome == 3)
            {
                B(r, "Crystal crown vertical", "Ice", new Vector3(0, 6.42f, .75f), new Vector3(.23f, 1.0f, .5f));
                B(r, "Crystal crown cross", "White", new Vector3(0, 6.42f, .75f), new Vector3(.9f, .23f, .5f));
            }
            if (biome == 4)
            {
                B(r, "Cubic skull crown", "White", new Vector3(0, 6.41f, .68f), new Vector3(1.12f, .84f, .78f));
                foreach (float side in new[] { -1f, 1f }) B(r, "Skull eye", "Ink", new Vector3(side * .27f, 6.47f, .25f), new Vector3(.26f, .25f, .09f));
            }
            if (biome == 5)
            {
                B(r, "Volcanic crown", "Ink", new Vector3(0, 6.28f, .65f), new Vector3(1.7f, .78f, 1.05f));
                Glow(r, "Volcanic crown eruption", "Orange", new Vector3(0, 6.83f, .65f), new Vector3(.65f, .34f, .65f), new Vector3(0, 15, 0));
            }
        }

        static void PrismPortalSeal(Transform parent)
        {
            var r = G(parent, "Closed_Seal");
            for (int diagonal = -1; diagonal <= 1; diagonal += 2)
                for (int i = 0; i < 9; i++)
                {
                    float x = -1.72f + i * .43f, y = 2.78f + diagonal * x;
                    B(r, "Golden square chain link", i % 2 == 0 ? "Gold" : "Yellow", new Vector3(x, y, -.79f), new Vector3(.49f, .13f, .13f), new Vector3(0, 0, diagonal * 45));
                }
            B(r, "Huge padlock body", "Gold", new Vector3(0, 2.64f, -.94f), new Vector3(1.02f, .88f, .34f));
            B(r, "Padlock bright bottom", "Yellow", new Vector3(0, 2.27f, -1.13f), new Vector3(.9f, .12f, .1f));
            foreach (float s in new[] { -1f, 1f }) B(r, "Padlock shackle upright", "White", new Vector3(s * .32f, 3.19f, -.92f), new Vector3(.15f, .52f, .16f));
            B(r, "Padlock shackle top", "White", new Vector3(0, 3.46f, -.92f), new Vector3(.78f, .15f, .16f));
            B(r, "Padlock keyhole", "Ink", new Vector3(0, 2.7f, -1.14f), new Vector3(.17f, .38f, .09f));
            B(r, "Closed status plaque", "Ink", new Vector3(0, .44f, -2.28f), new Vector3(2.58f, .47f, .16f));
            Label(r, "Closed text", "ЗАКРЫТО", new Vector3(0, .46f, -2.39f), .27f, "Gold");
        }
    }
}
