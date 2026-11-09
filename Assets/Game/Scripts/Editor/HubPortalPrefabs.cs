using UnityEngine;

namespace SoloLeveling.Combat.Editor
{
    public static partial class HubSceneBuilder
    {
        // Authored portal pictures and seals only: there is deliberately no travel or unlock code.
        static void BuildPortalPrefabs()
        {
            string[] biomes = { "Forest", "Conifer", "Autumn", "Winter", "Dead", "Volcanic" };
            string[] titles = { "ЛЕС", "СКАЛИСТЫЙ БОР", "ОСЕННИЙ ЛЕС", "ЗИМНИЙ ЛЕС", "МЁРТВАЯ ЗЕМЛЯ", "ЗЕМЛЯ ВУЛКАНОВ" };
            string[] stones = { "Cream02", "PineStone02", "Cream02", "Snow02", "AshStone02", "Basalt02" };
            string[] accents = { "Green03", "Pine02", "Amber03", "Ice02", "Purple02", "Lava02" };
            string[] glows = { "green", "cyan", "gold", "cyan", "purple", "lava" };
            for (int i = 0; i < biomes.Length; i++)
            {
                Transform root = G(null, "Portal_" + biomes[i]);
                PortalArchitecture(root, titles[i], stones[i], accents[i], glows[i]);
                PortalPicture(root, i);
                PortalGarden(root, i);
                if (i >= 2) PortalSeal(root);
                else
                {
                    Transform available = G(root, "Available_Visual_Only");
                    Label(available, "Available plaque", "ОТКРЫТ", new Vector3(0, .49f, -1.13f), .27f,
                        new Color(.87f, .98f, .88f));
                    for (int j = 0; j < 3; j++)
                        Glow(available, "Path rune " + j, glows[i], new Vector3(0, .225f, -2.05f + j * .45f),
                            new Vector3(.17f, .025f, .17f), new Vector3(0, 45, 0));
                }
                Anchor(root, "PortalDestinationAnchor", new Vector3(0, .23f, .1f));
                Anchor(root, "InteractionAnchor", new Vector3(0, .23f, -2.8f));
                Save(root, "Portal_" + biomes[i]);
            }
        }

        static void PortalArchitecture(Transform root, string title, string stone, string accent, string glow)
        {
            Transform masonry = G(root, "Shared_Stepped_Arch");
            B(masonry, "Foundation", "Stone04", new Vector3(0, .07f, .2f), new Vector3(7.6f, .14f, 4.8f), solid: true);
            B(masonry, "Pale threshold", "Cream02", new Vector3(0, .17f, -.55f), new Vector3(5.8f, .12f, 2.7f), solid: true);
            B(masonry, "Brass sill inlay", "Gold02", new Vector3(0, .238f, -1.62f), new Vector3(4.95f, .015f, .075f));
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 2.17f;
                B(masonry, "Pillar square foot " + side, "Cream03", new Vector3(x, .48f, .3f), new Vector3(1.25f, .5f, 1.36f), solid: true);
                B(masonry, "Pillar shaft " + side, stone, new Vector3(x, 2.83f, .38f), new Vector3(.8f, 4.2f, .95f), solid: true);
                B(masonry, "Recessed shaft face " + side, "Cream01", new Vector3(x, 2.85f, -.124f), new Vector3(.49f, 3.62f, .07f));
                B(masonry, "Column capital " + side, "Cream02", new Vector3(x, 4.92f, .3f), new Vector3(1.12f, .34f, 1.25f), solid: true);
                B(masonry, "Gold capital lip " + side, "Gold03", new Vector3(x, 5.1f, .3f), new Vector3(1.19f, .07f, 1.32f));
                for (int band = 0; band < 3; band++)
                    B(masonry, "Column block joint " + side + "/" + band, "Cream03", new Vector3(x, 1.5f + band * 1.12f, -.17f), new Vector3(.82f, .065f, .055f));
                B(masonry, "Inlaid gem backing " + side, "Gold03", new Vector3(x, 3.16f, -.2f), new Vector3(.36f, .36f, .08f), new Vector3(0, 0, 45));
                Glow(masonry, "Portal affinity gem " + side, glow, new Vector3(x, 3.16f, -.255f), new Vector3(.21f, .21f, .07f), new Vector3(0, 0, 45));
                B(masonry, "Arch shoulder " + side, stone, new Vector3(side * 1.68f, 5.28f, .35f), new Vector3(.66f, .68f, 1.05f), solid: true);
                B(masonry, "Upper stepped shoulder " + side, "Cream02", new Vector3(side * 1.15f, 5.59f, .35f), new Vector3(.7f, .6f, 1.05f), solid: true);
                B(masonry, "Top shoulder cap " + side, accent, new Vector3(side * 1.15f, 5.92f, .35f), new Vector3(.81f, .1f, 1.18f));
            }
            B(masonry, "Upper arch bridge", stone, new Vector3(0, 5.77f, .35f), new Vector3(2.1f, .58f, 1.05f), solid: true);
            B(masonry, "Keystone", "Gold02", new Vector3(0, 5.64f, -.25f), new Vector3(.56f, .71f, .17f));
            Glow(masonry, "Keystone heart", glow, new Vector3(0, 5.65f, -.355f), new Vector3(.25f, .25f, .06f), new Vector3(0, 0, 45));
            B(masonry, "Nameplate shadow", "Brown04", new Vector3(0, 6.27f, .1f), new Vector3(5.65f, .75f, .55f));
            B(masonry, "Nameplate face", "Blue03", new Vector3(0, 6.28f, -.205f), new Vector3(5.36f, .56f, .1f));
            B(masonry, "Nameplate gold top", "Gold02", new Vector3(0, 6.61f, .06f), new Vector3(5.82f, .1f, .68f));
            Label(masonry, "Region name", title, new Vector3(0, 6.28f, -.281f), title.Length > 12 ? .4f : .48f,
                new Color(.98f, .94f, .79f));
            for (int side = -1; side <= 1; side += 2)
            {
                B(masonry, "Threshold post " + side, "Cream03", new Vector3(side * 2.96f, .55f, -1.15f), new Vector3(.55f, .65f, .6f), solid: true);
                B(masonry, "Threshold post cap " + side, accent, new Vector3(side * 2.96f, .94f, -1.15f), new Vector3(.64f, .14f, .7f));
            }
        }

        static void PortalPicture(Transform root, int biome)
        {
            Transform picture = G(root, "Portal_Vista_Editable_Cube_Mosaic");
            string[] skies = { "Blue01", "Blue02", "Cream01", "Ice01", "Purple03", "Rust05" };
            string[] floors = { "Meadow01", "PineGround", "Amber04", "Snow02", "AshGround", "Basalt03" };
            // The deep frame and separate foreground pieces give the portal a readable miniature-world depth.
            B(picture, "Recess shadow", "Blue03", new Vector3(0, 2.72f, .83f), new Vector3(3.48f, 4.9f, .25f));
            B(picture, "Distant sky", skies[biome], new Vector3(0, 3.1f, .65f), new Vector3(3.34f, 3.9f, .12f));
            B(picture, "Horizon", floors[biome], new Vector3(0, 1.05f, .45f), new Vector3(3.34f, 1.58f, .16f));
            B(picture, "Foreground ledge", floors[biome], new Vector3(0, .5f, .19f), new Vector3(3.37f, .5f, .28f));
            if (biome <= 2)
            {
                string trunk = biome == 1 ? "Pine03" : "Bark02";
                string[] leaves = biome == 0 ? new[] { "Canopy02", "Canopy03", "Canopy01" }
                    : biome == 1 ? new[] { "Pine02", "Pine01", "Pine03" }
                    : new[] { "Amber02", "Rust02", "Amber03" };
                for (int j = 0; j < 4; j++)
                {
                    float x = -1.26f + j * .84f;
                    float h = 2.2f + (j % 3) * .43f;
                    B(picture, "Vista trunk " + j, trunk, new Vector3(x, 1.1f + h * .37f, .27f), new Vector3(.18f, h * .86f, .2f));
                    for (int tier = 0; tier < 3; tier++)
                    {
                        float width = biome == 1 ? 1.02f - tier * .27f : .82f + (tier == 1 ? .22f : -.05f);
                        B(picture, "Vista canopy " + j + "/" + tier, leaves[(j + tier) % 3],
                            new Vector3(x + (tier == 1 && biome != 1 ? .12f : 0), 1.7f + h * .4f + tier * .43f, .09f - tier * .035f),
                            new Vector3(width, biome == 1 ? .53f : .46f, .22f));
                    }
                }
                if (biome == 1)
                    for (int j = 0; j < 3; j++)
                        B(picture, "Distant granite " + j, j % 2 == 0 ? "PineStone01" : "PineStone02",
                            new Vector3(-1.34f + j * 1.2f, 1.3f, -.12f), new Vector3(.6f + j * .08f, .7f + (j % 2) * .4f, .23f));
                B(picture, "Trail into picture", biome == 2 ? "Cream02" : "SummerPath", new Vector3(.1f, .83f, -.04f), new Vector3(.36f, 1.05f, .055f), new Vector3(0, 0, -13));
            }
            else if (biome == 3)
            {
                for (int j = 0; j < 3; j++)
                {
                    float x = -1.05f + j * 1.05f;
                    for (int tier = 0; tier < 4; tier++)
                        B(picture, "Snow peak " + j + "/" + tier, tier == 3 ? "Snow01" : "Ice02",
                            new Vector3(x, 1.2f + tier * .52f + (j % 2) * .26f, .24f - j * .025f), new Vector3(1.25f - tier * .27f, .59f, .28f));
                    B(picture, "Frozen foreground shard " + j, "Ice03", new Vector3(x + .1f, .93f, -.16f), new Vector3(.3f, .77f, .24f), new Vector3(0, 0, j * 9 - 10));
                }
                Glow(picture, "Polar star", "cyan", new Vector3(.9f, 4.36f, .1f), new Vector3(.2f, .2f, .07f), new Vector3(0, 0, 45));
            }
            else if (biome == 4)
            {
                B(picture, "Pale dead moon", "Cream01", new Vector3(.55f, 4.08f, .34f), new Vector3(.84f, .84f, .14f), new Vector3(0, 0, 45));
                for (int j = 0; j < 4; j++)
                {
                    float x = -1.24f + j * .83f;
                    float h = 1.4f + (j % 3) * .5f;
                    B(picture, "Bleached trunk " + j, "AshWood01", new Vector3(x, .87f + h * .5f, .09f), new Vector3(.19f, h, .2f), new Vector3(0, 0, j % 2 == 0 ? 9 : -7));
                    Ray(picture, "Dead branch " + j, "AshWood02", new Vector3(x, 1.6f, -.02f), new Vector3(x + (j % 2 == 0 ? -.38f : .37f), 2.14f + (j % 2) * .4f, -.02f), .12f);
                    B(picture, "Ash foreground stone " + j, "AshStone02", new Vector3(x, .82f, -.21f), new Vector3(.49f, .64f + (j % 2) * .28f, .25f));
                }
                Glow(picture, "Distant soul ember", "purple", new Vector3(-.24f, 2.5f, -.2f), new Vector3(.18f, .18f, .08f), new Vector3(0, 0, 45));
            }
            else
            {
                for (int j = 0; j < 5; j++)
                {
                    float x = -1.35f + j * .67f;
                    float h = 1.55f + (j == 2 ? 1.55f : j % 2 * .65f);
                    B(picture, "Basalt mountain " + j, j % 2 == 0 ? "Basalt01" : "Basalt02", new Vector3(x, .9f + h * .5f, .1f), new Vector3(.72f, h, .28f));
                    B(picture, "Mountain shoulder " + j, "Basalt03", new Vector3(x + .16f, .9f + h * .78f, -.06f), new Vector3(.39f, .72f, .1f));
                }
                Ray(picture, "Lava cascade A", "Lava02", new Vector3(0, 3.85f, -.12f), new Vector3(.32f, 2.4f, -.12f), .13f);
                Ray(picture, "Lava cascade B", "Lava01", new Vector3(.32f, 2.4f, -.12f), new Vector3(-.3f, 1.04f, -.12f), .12f);
                Glow(picture, "Volcano vent", "lava", new Vector3(0, 3.91f, -.17f), new Vector3(.47f, .13f, .07f));
                for (int j = 0; j < 3; j++)
                    B(picture, "Volcanic embers " + j, "Lava03", new Vector3(-.7f + .57f * j, 4.45f - .17f * j, .17f), new Vector3(.13f, .13f, .1f), new Vector3(0, 0, j * 20 + 15));
            }
            Transform lip = G(root, "Portal_Affinity_Inner_Rim");
            string[] rim = { "Green02", "Ice02", "Amber02", "Ice01", "Purple01", "Lava02" };
            for (int side = -1; side <= 1; side += 2)
                B(lip, "Vertical inner rim " + side, rim[biome], new Vector3(side * 1.73f, 2.6f, -.12f), new Vector3(.065f, 4.6f, .11f));
            B(lip, "Upper inner rim", rim[biome], new Vector3(0, 4.94f, -.12f), new Vector3(3.5f, .065f, .11f));
        }

        static void PortalGarden(Transform root, int biome)
        {
            Transform garden = G(root, "Biome_Frame_Garden");
            string[] soil = { "Meadow01", "PineGround", "Amber04", "Snow02", "AshGround", "Basalt02" };
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 3.22f;
                B(garden, "Side garden " + side, soil[biome], new Vector3(x, .28f, 1.17f), new Vector3(1.52f, .28f, 2.25f));
                if (biome <= 2)
                {
                    string trunk = biome == 1 ? "Pine03" : "Bark02";
                    string[] leaf = biome == 0 ? new[] { "Canopy02", "Canopy01", "Canopy03" }
                        : biome == 1 ? new[] { "Pine01", "Pine02", "Pine03" }
                        : new[] { "Amber02", "Rust02", "Amber03" };
                    B(garden, "Living frame trunk " + side, trunk, new Vector3(x, 1.65f, 1.25f), new Vector3(.36f, 2.7f, .4f));
                    for (int tier = 0; tier < 3; tier++)
                        B(garden, "Cubic canopy " + side + "/" + tier, leaf[tier],
                            new Vector3(x + (biome == 1 ? 0 : side * .16f * (tier - 1)), 2.55f + tier * .57f, 1.23f + (tier % 2) * .16f),
                            new Vector3(biome == 1 ? 1.5f - tier * .4f : 1.42f - tier * .13f, .78f, biome == 1 ? 1.45f - tier * .39f : 1.32f));
                    if (biome == 0)
                    {
                        B(garden, "Lantern hanger " + side, "Brown03", new Vector3(x - side * .4f, 2.23f, .48f), new Vector3(.73f, .12f, .16f));
                        B(garden, "Lantern frame " + side, "Gold03", new Vector3(x - side * .7f, 1.89f, .48f), new Vector3(.3f, .44f, .3f));
                        Glow(garden, "Leaf lantern glow " + side, "gold", new Vector3(x - side * .7f, 1.89f, .285f), new Vector3(.2f, .28f, .07f));
                    }
                    if (biome == 1)
                        B(garden, "Granite shoulder " + side, "PineStone02", new Vector3(x, .75f, .27f), new Vector3(.93f, .92f, .74f), new Vector3(0, side * 13, 0));
                    if (biome == 2)
                        for (int j = 0; j < 3; j++)
                            B(garden, "Fallen amber leaves " + side + "/" + j, leaf[j], new Vector3(x - .5f + j * .4f, .45f, .26f + j * .43f), new Vector3(.35f, .06f, .29f), new Vector3(0, j * 23, 0));
                }
                else if (biome == 3)
                {
                    for (int j = 0; j < 3; j++)
                    {
                        float h = 1.25f + (j % 2) * 1.2f;
                        B(garden, "Ice shard " + side + "/" + j, j % 2 == 0 ? "Ice02" : "Ice03",
                            new Vector3(x + side * (.3f - j * .3f), .42f + h * .5f, .62f + j * .48f), new Vector3(.44f, h, .52f), new Vector3(0, 25 * j, side * (j - 1) * 10));
                        B(garden, "Snow drift " + side + "/" + j, "Snow01", new Vector3(x + side * (.2f - j * .25f), .51f, .52f + j * .47f), new Vector3(.7f, .26f, .73f));
                    }
                }
                else if (biome == 4)
                {
                    B(garden, "Petrified rib root " + side, "AshStone02", new Vector3(x, .66f, 1.2f), new Vector3(1.18f, .7f, 1.35f));
                    for (int j = 0; j < 3; j++)
                    {
                        float h = 1.4f + j * .47f;
                        B(garden, "Bleached rib " + side + "/" + j, "AshWood01", new Vector3(x + side * (.35f - j * .25f), .7f + h * .5f, .6f + j * .45f),
                            new Vector3(.27f, h, .33f), new Vector3(0, 0, side * (12 + j * 4)));
                        B(garden, "Rib tip " + side + "/" + j, "Cream01", new Vector3(x - side * (.02f + j * .29f), 1.97f + j * .4f, .6f + j * .45f), new Vector3(.37f, .3f, .36f));
                    }
                    Glow(garden, "Ash soulstone " + side, "purple", new Vector3(x, 1.08f, .25f), new Vector3(.27f, .32f, .26f), new Vector3(0, 25, 45));
                }
                else
                {
                    for (int j = 0; j < 3; j++)
                    {
                        float h = 1.2f + j * .74f;
                        B(garden, "Basalt organ pipe " + side + "/" + j, j % 2 == 0 ? "Basalt01" : "Basalt03",
                            new Vector3(x + side * (.33f - j * .27f), .4f + h * .5f, .55f + j * .51f), new Vector3(.54f, h, .68f));
                        B(garden, "Pipe lava seam " + side + "/" + j, "Lava02", new Vector3(x + side * (.33f - j * .27f), .6f + h * .37f, .195f + j * .51f), new Vector3(.065f, h * .57f, .028f));
                    }
                    Glow(garden, "Lava pool " + side, "lava", new Vector3(x, .43f, .2f), new Vector3(.73f, .035f, .59f));
                }
            }
        }

        static void PortalSeal(Transform root)
        {
            Transform seal = G(root, "Closed_Seal_Disable_When_Unlocked");
            Ray(seal, "Seal diagonal left", "Gold03", new Vector3(-1.5f, 1.03f, -.36f), new Vector3(1.5f, 4.43f, -.36f), .105f);
            Ray(seal, "Seal diagonal right", "Gold03", new Vector3(1.5f, 1.03f, -.36f), new Vector3(-1.5f, 4.43f, -.36f), .105f);
            B(seal, "Floating diamond seal", "Gold02", new Vector3(0, 2.72f, -.51f), new Vector3(.95f, .95f, .22f), new Vector3(0, 0, 45));
            B(seal, "Lock dark inset", "Blue03", new Vector3(0, 2.72f, -.68f), new Vector3(.65f, .65f, .13f), new Vector3(0, 0, 45));
            // Square shackle and solid cube body read as a lock from the gameplay camera.
            B(seal, "Lock body", "Gold01", new Vector3(0, 2.63f, -.79f), new Vector3(.42f, .34f, .1f));
            B(seal, "Lock shackle left", "Gold01", new Vector3(-.13f, 2.96f, -.79f), new Vector3(.075f, .31f, .1f));
            B(seal, "Lock shackle right", "Gold01", new Vector3(.13f, 2.96f, -.79f), new Vector3(.075f, .31f, .1f));
            B(seal, "Lock shackle top", "Gold01", new Vector3(0, 3.095f, -.79f), new Vector3(.31f, .075f, .1f));
            B(seal, "Lock keyhole", "Blue03", new Vector3(0, 2.63f, -.85f), new Vector3(.07f, .15f, .025f));
            B(seal, "Closed plaque", "Blue03", new Vector3(0, .53f, -.68f), new Vector3(2.37f, .42f, .17f));
            Label(seal, "Closed status", "ЗАКРЫТО", new Vector3(0, .54f, -.79f), .28f, new Color(.97f, .88f, .66f));
        }
    }
}
