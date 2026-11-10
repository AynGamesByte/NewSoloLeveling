using UnityEngine;

namespace SoloLeveling.Combat.Editor
{
    public static partial class PrismHubBuilder
    {
        // Explicit editor recipes. Floors are at Y=0 and all storefronts face local -Z.
        static void BuildMarket()
        {
            BuildPrismWeaponStore();
            BuildPrismPremiumStage();
            BuildPrismChampionWall();
        }

        static void BuildPrismWeaponStore()
        {
            var root = G(null, "WeaponMegaStore");
            var booth = G(root, "Cobalt_Cyan_Weapon_Booth");
            B(booth, "Ink shadow foundation", "Ink", new Vector3(0, -.1f, 0), new Vector3(10.4f, .2f, 8.1f), solid: true);
            B(booth, "Purple stud stage", "Violet", new Vector3(0, .1f, 0), new Vector3(10.1f, .2f, 7.8f));
            foreach (float x in new[] { -4.85f, 4.85f })
            {
                Glow(booth, "Cyan stage rail", "Cyan", new Vector3(x, .24f, 0), new Vector3(.16f, .1f, 7.4f), power: 1.1f);
                B(booth, "Blue side wall", "Blue", new Vector3(x, 1.75f, 1.8f), new Vector3(.3f, 3.1f, 4), solid: true);
                B(booth, "Big side foot", "Indigo", new Vector3(x, .55f, -2.75f), new Vector3(.85f, .7f, .85f));
                B(booth, "Orange front column", "Orange", new Vector3(x, 2.15f, -2.75f), new Vector3(.43f, 3.4f, .45f), solid: true);
                Glow(booth, "Column energy strip", "Cyan", new Vector3(x, 2.3f, -3.02f), new Vector3(.14f, 2.6f, .1f), power: 1.2f);
                B(booth, "Oversized column cap", "Gold", new Vector3(x, 3.9f, -2.75f), new Vector3(.84f, .33f, .86f));
            }
            B(booth, "Backwall", "Indigo", new Vector3(0, 2.2f, 3.6f), new Vector3(9.6f, 4, .3f), solid: true);
            for (int i = 0; i < 7; i++)
            {
                B(booth, "Backwall stud stripe " + i, i % 2 == 0 ? "Blue" : "Violet", new Vector3(-4.1f + i * 1.36f, 2.3f, 3.39f), new Vector3(.72f, 3.5f, .16f));
                B(booth, "Front canopy slab " + i, i % 2 == 0 ? "Cyan" : "White", new Vector3(-4.2f + i * 1.4f, 4.03f, -1.25f), new Vector3(1.39f, .3f, 4.4f), new Vector3(-6, 0, 0));
                B(booth, "Square canopy tassel " + i, i % 2 == 0 ? "Cyan" : "Sky", new Vector3(-4.2f + i * 1.4f, 3.65f, -3.43f), new Vector3(1.34f, .47f, .18f));
            }
            B(booth, "Flat toyshop roof", "Blue", new Vector3(0, 4.5f, 1.3f), new Vector3(10.6f, .45f, 5.3f));
            Glow(booth, "Roof front light", "Cyan", new Vector3(0, 4.29f, -1.4f), new Vector3(10.7f, .12f, .12f), power: 1.25f);
            B(booth, "Sign silhouette rim", "Ink", new Vector3(0, 4.96f, -1.61f), new Vector3(6.9f, 1.4f, .3f));
            B(booth, "Sign orange face", "Orange", new Vector3(0, 4.96f, -1.81f), new Vector3(6.48f, 1.08f, .13f));
            Label(booth, "ОРУЖИЕ lettering", "ОРУЖИЕ", new Vector3(0, 5.03f, -1.9f), .82f);
            foreach (float side in new[] { -1f, 1f })
            {
                B(booth, "Sign star cross", "Gold", new Vector3(side * 3.77f, 5.04f, -1.74f), new Vector3(.66f, .66f, .3f), new Vector3(0, 0, 45));
                Glow(booth, "Sign star center", "Yellow", new Vector3(side * 3.77f, 5.04f, -1.93f), new Vector3(.25f, .25f, .12f), new Vector3(0, 0, 45), 1.1f);
            }

            var crest = G(root, "Giant_Crossed_Weapon_Crest");
            foreach (int side in new[] { -1, 1 })
            {
                var blade = G(crest, "Giant roof sword " + side);
                blade.localPosition = new Vector3(side * .5f, 5.45f, 1.3f);
                blade.localRotation = Quaternion.Euler(0, 0, side * 34);
                PmSword(blade, side < 0 ? "Cyan" : "Lime", "Gold", 1.1f, true);
            }
            B(crest, "Sword crest diamond", "Orange", new Vector3(0, 6.75f, .98f), new Vector3(1.2f, 1.2f, .5f), new Vector3(0, 0, 45));
            Glow(crest, "Sword crest heart", "Yellow", new Vector3(0, 6.75f, .68f), new Vector3(.56f, .56f, .2f), new Vector3(0, 0, 45), 1.2f);

            var interior = G(root, "Vendor_Counter_and_Inventory");
            B(interior, "Counter solid carcass", "Indigo", new Vector3(-.6f, .85f, -2.15f), new Vector3(6.1f, 1.3f, .9f), solid: true);
            B(interior, "Counter gold worktop", "Gold", new Vector3(-.6f, 1.56f, -2.15f), new Vector3(6.5f, .18f, 1.1f));
            for (int i = 0; i < 6; i++)
            {
                B(interior, "Counter purple armor panel " + i, i % 2 == 0 ? "Purple" : "Violet", new Vector3(-3.1f + i, .85f, -2.66f), new Vector3(.87f, 1.08f, .1f));
                Glow(interior, "Counter diamond marker " + i, "Cyan", new Vector3(-3.1f + i, .93f, -2.74f), new Vector3(.18f, .18f, .07f), new Vector3(0, 0, 45), .9f);
            }
            PmVendor(interior, new Vector3(.1f, .2f, -.55f));
            for (int i = 0; i < 3; i++)
            {
                float x = -3.05f + i * 2.3f;
                B(interior, "Weapon rack black backing " + i, "Ink", new Vector3(x, 2.5f, 3.14f), new Vector3(1.55f, 2.8f, .22f));
                B(interior, "Weapon rack bright frame " + i, i == 1 ? "Orange" : "Cyan", new Vector3(x, 3.98f, 3.07f), new Vector3(1.85f, .18f, .24f));
                var sword = G(interior, "Display weapon rack " + (i + 1));
                sword.localPosition = new Vector3(x, 1.4f, 2.85f);
                PmSword(sword, i == 1 ? "Orange" : "Ice", "Gold", .67f, false);
                Anchor(sword, "WeaponDisplayAnchor_" + (i + 1), new Vector3(0, 1.4f, -.15f));
            }
            B(interior, "Energy forge pedestal", "Slate", new Vector3(3.65f, .66f, .4f), new Vector3(1.65f, .95f, 1.9f), solid: true);
            B(interior, "Forge dark rim", "Ink", new Vector3(3.65f, 1.2f, .4f), new Vector3(1.92f, .18f, 2.1f));
            Glow(interior, "Forge hot core", "Orange", new Vector3(3.65f, 1.34f, .4f), new Vector3(1.45f, .12f, 1.6f), power: 1.5f);
            B(interior, "Forge floating metal", "Ice", new Vector3(3.65f, 1.7f, .4f), new Vector3(1.04f, .2f, .65f), new Vector3(0, 16, -10));
            for (int i = 0; i < 3; i++)
            {
                B(interior, "Energy capsule foot " + i, "Blue", new Vector3(-4.25f, .38f, .25f + i * .9f), new Vector3(.6f, .4f, .6f));
                Glow(interior, "Energy capsule " + i, i % 2 == 0 ? "Cyan" : "Lime", new Vector3(-4.25f, 1.02f, .25f + i * .9f), new Vector3(.37f, .9f, .37f), power: 1.2f);
                B(interior, "Capsule cap " + i, "Gold", new Vector3(-4.25f, 1.52f, .25f + i * .9f), new Vector3(.54f, .16f, .54f));
            }
            PmCrate(interior, new Vector3(-4.07f, .2f, -2.55f), .83f);
            PmCrate(interior, new Vector3(-4.07f, 1.03f, -2.55f), .59f);
            for (int i = 0; i < 5; i++) B(interior, "Counter gold stack " + i, "Gold", new Vector3(-2.4f + (i % 3) * .3f, 1.74f + (i / 3) * .18f, -2.2f), new Vector3(.24f, .17f, .3f));
            Spark(root, "Forge square embers", "Orange", new Vector3(3.65f, 1.52f, .4f), .55f, 10);
            Anchor(root, "NPC_WeaponMerchant", new Vector3(.1f, .2f, -.55f));
            Anchor(root, "Interaction_WeaponMerchant", new Vector3(0, .2f, -3.4f));
            Save(root, "WeaponMegaStore");
        }

        static void BuildPrismPremiumStage()
        {
            var root = G(null, "PremiumRelicStage");
            B(root, "Premium dark undercut", "Ink", new Vector3(0, -.1f, 0), new Vector3(10.6f, .2f, 8.2f), solid: true);
            B(root, "Pink stud showroom floor", "Magenta", new Vector3(0, .1f, 0), new Vector3(10.3f, .2f, 8));
            foreach (float side in new[] { -1f, 1f })
            {
                Glow(root, "Hot pink side rail", "Pink", new Vector3(side * 4.95f, .25f, 0), new Vector3(.17f, .14f, 7.6f), power: 1.1f);
                B(root, "Showroom heavy corner", "Purple", new Vector3(side * 4.5f, .62f, 2.6f), new Vector3(1, .86f, 1));
                B(root, "Pink zig tower", "Magenta", new Vector3(side * 4.5f, 3.6f, 2.6f), new Vector3(.54f, 5.2f, .65f), solid: true);
                Glow(root, "Tower cyan vein", "Cyan", new Vector3(side * 4.5f, 3.6f, 2.23f), new Vector3(.16f, 4.55f, .1f), power: 1.3f);
                B(root, "Tower gold cap", "Gold", new Vector3(side * 4.5f, 6.34f, 2.6f), new Vector3(1.15f, .28f, 1));
                Glow(root, "Tower crown gem", "Pink", new Vector3(side * 4.5f, 6.9f, 2.6f), new Vector3(.58f, .76f, .58f), new Vector3(0, 0, side * 25), 1.3f);
            }
            B(root, "Showroom back shadow panel", "Indigo", new Vector3(0, 3.32f, 3.48f), new Vector3(8.8f, 5.7f, .27f), solid: true);
            for (int i = 0; i < 3; i++)
            {
                B(root, "Prismatic rear display stripe " + i, i == 1 ? "Magenta" : "Violet", new Vector3((i - 1) * 2.9f, 3.3f, 3.29f), new Vector3(2.45f, 5.3f, .13f));
                Glow(root, "Display constellation gem " + i, i == 1 ? "Gold" : "Cyan", new Vector3((i - 1) * 2.9f, 5.5f, 3.13f), new Vector3(.35f, .35f, .13f), new Vector3(0, 0, 45), 1.1f);
            }
            B(root, "Premium marquee black silhouette", "Ink", new Vector3(0, 6.32f, .48f), new Vector3(8.8f, 1.28f, .5f));
            B(root, "Premium marquee pink face", "Magenta", new Vector3(0, 6.32f, .16f), new Vector3(8.42f, .94f, .16f));
            Glow(root, "Marquee upper gold rail", "Gold", new Vector3(0, 7.04f, .45f), new Vector3(9.3f, .16f, .7f), power: 1.15f);
            Label(root, "Relics title", "РЕЛИКВИИ", new Vector3(0, 6.36f, .045f), .84f);
            B(root, "Crown middle step", "Gold", new Vector3(0, 7.32f, 1.6f), new Vector3(4.8f, .32f, 1.2f));
            for (int i = -1; i <= 1; i++)
            {
                B(root, "Huge crown tooth " + i, "Gold", new Vector3(i * 1.55f, 7.95f + (i == 0 ? .28f : 0), 1.6f), new Vector3(.62f, 1.35f, .75f), new Vector3(0, 0, -i * 14));
                Glow(root, "Crown tooth jewel " + i, i == 0 ? "Cyan" : "Pink", new Vector3(i * 1.55f, 8.17f + (i == 0 ? .28f : 0), 1.18f), new Vector3(.37f, .37f, .15f), new Vector3(0, 0, 45), 1.25f);
            }
            for (int i = 0; i < 3; i++)
            {
                string accent = i == 0 ? "Cyan" : i == 1 ? "Gold" : "Pink";
                var stand = G(root, "Relic_Display_" + (i + 1)); stand.localPosition = new Vector3((i - 1) * 3.1f, 0, -.2f);
                B(stand, "Ink pedestal foot", "Ink", new Vector3(0, .35f, 0), new Vector3(2.7f, .3f, 3.1f), solid: true);
                B(stand, "Large colorful pedestal", i == 1 ? "Orange" : "Purple", new Vector3(0, .95f, 0), new Vector3(2.4f, 1, 2.7f), solid: true);
                B(stand, "Gold upper shelf", "Gold", new Vector3(0, 1.5f, 0), new Vector3(2.65f, .18f, 2.9f));
                B(stand, "Dark weapon deck", "Indigo", new Vector3(0, 1.63f, 0), new Vector3(2.3f, .1f, 2.5f));
                PmAuraFrame(stand, accent, new Vector3(0, 1.74f, 0), 1.13f);
                B(stand, "Price plaque gold frame", "Gold", new Vector3(0, .9f, -1.42f), new Vector3(1.85f, .66f, .2f));
                B(stand, "Price plaque black face", "Ink", new Vector3(0, .9f, -1.56f), new Vector3(1.64f, .47f, .1f));
                Label(stand, "PriceSlot_" + (i + 1), "— ₽", new Vector3(0, .92f, -1.64f), .39f, "White");
                var weapon = G(stand, "Premium_Weapon_" + (i + 1)); weapon.localPosition = new Vector3(0, 1.85f, .15f);
                if (i == 0) PmLightningBlade(weapon);
                else if (i == 1) PmSunHalberd(weapon);
                else PmStarStaff(weapon);
                foreach (float side in new[] { -1f, 1f })
                {
                    Glow(stand, "Small aura rising shard", accent, new Vector3(side * .94f, 2.6f, .52f), new Vector3(.12f, 1.7f, .12f), new Vector3(0, 0, -side * 8), .9f);
                    Glow(stand, "Suspended aura square", accent, new Vector3(side * .98f, 3.65f, .5f), new Vector3(.24f, .24f, .24f), new Vector3(15, side * 20, 45), 1.1f);
                }
                Spark(stand, "Relic cube aura " + (i + 1), accent, new Vector3(0, 2.4f, 0), 1.1f, 12);
                Anchor(stand, "PriceAnchor_" + (i + 1), new Vector3(0, .92f, -1.8f));
                Anchor(stand, "WeaponAnchor_" + (i + 1), new Vector3(0, 1.85f, .15f));
            }
            for (int i = 0; i < 4; i++)
            {
                B(root, "Front gold gift stack " + i, i % 2 == 0 ? "Gold" : "Yellow", new Vector3(-4.6f + (i % 2) * .45f, .42f + (i / 2) * .35f, -3.2f), new Vector3(.38f, .33f, .4f));
                B(root, "Pink gift ribbon " + i, "Magenta", new Vector3(-4.6f + (i % 2) * .45f, .42f + (i / 2) * .35f, -3.43f), new Vector3(.09f, .34f, .08f));
            }
            Anchor(root, "Interaction_PremiumRelics", new Vector3(0, .2f, -3.6f));
            Save(root, "PremiumRelicStage");
        }

        static void PmSword(Transform p, string blade, string trim, float scale, bool luminous)
        {
            var r = G(p, "Block_sword"); r.localScale = Vector3.one * scale;
            B(r, "Square pommel", trim, new Vector3(0, .1f, 0), new Vector3(.42f, .3f, .3f));
            B(r, "Ink grip", "Ink", new Vector3(0, .48f, 0), new Vector3(.23f, .62f, .25f));
            for (int i = 0; i < 3; i++) B(r, "Grip ring " + i, trim, new Vector3(0, .28f + i * .22f, 0), new Vector3(.29f, .07f, .3f));
            B(r, "Huge crossguard", trim, new Vector3(0, .89f, 0), new Vector3(1.35f, .23f, .36f));
            B(r, "Guard wing left", trim, new Vector3(-.65f, 1.03f, 0), new Vector3(.25f, .5f, .32f), new Vector3(0, 0, -22));
            B(r, "Guard wing right", trim, new Vector3(.65f, 1.03f, 0), new Vector3(.25f, .5f, .32f), new Vector3(0, 0, 22));
            B(r, "Wide blade", blade, new Vector3(0, 2.02f, 0), new Vector3(.6f, 2.1f, .2f));
            B(r, "Square diamond point", blade, new Vector3(0, 3.13f, 0), new Vector3(.43f, .43f, .2f), new Vector3(0, 0, 45));
            if (luminous) Glow(r, "Blade energy channel", blade, new Vector3(0, 2.08f, -.14f), new Vector3(.17f, 1.9f, .09f), power: 1.4f);
            else B(r, "Blade bright bevel", "White", new Vector3(-.22f, 2.02f, -.13f), new Vector3(.09f, 2.05f, .06f));
        }

        static void PmLightningBlade(Transform r)
        {
            PmSword(r, "Ice", "Cyan", .95f, true);
            B(r, "Lightning left serration", "Cyan", new Vector3(-.47f, 2.2f, 0), new Vector3(.75f, .25f, .24f), new Vector3(0, 0, 25));
            B(r, "Lightning right serration", "Cyan", new Vector3(.47f, 2.55f, 0), new Vector3(.75f, .25f, .24f), new Vector3(0, 0, 25));
            Glow(r, "Blade central rune", "Lime", new Vector3(0, 1.78f, -.18f), new Vector3(.25f, .25f, .12f), new Vector3(0, 0, 45), 1.3f);
        }

        static void PmSunHalberd(Transform r)
        {
            B(r, "Halberd long gold shaft", "Gold", new Vector3(0, 1.55f, 0), new Vector3(.21f, 3.1f, .24f));
            for (int i = 0; i < 4; i++) B(r, "Halberd grip collar " + i, "Orange", new Vector3(0, .22f + i * .55f, 0), new Vector3(.32f, .18f, .34f));
            B(r, "Halberd hammer neck", "Orange", new Vector3(0, 2.77f, 0), new Vector3(.66f, .7f, .4f));
            B(r, "Sun axe front head", "Gold", new Vector3(.63f, 2.99f, 0), new Vector3(.95f, .95f, .35f), new Vector3(0, 0, 45));
            B(r, "Sun axe back spike", "Gold", new Vector3(-.69f, 2.87f, 0), new Vector3(.85f, .28f, .33f), new Vector3(0, 0, -18));
            Glow(r, "Sun axe luminous cutting edge", "Yellow", new Vector3(.98f, 3.13f, -.04f), new Vector3(.28f, 1.2f, .23f), new Vector3(0, 0, -29), 1.4f);
            B(r, "Halberd spear tip", "Ice", new Vector3(0, 3.6f, 0), new Vector3(.36f, .8f, .25f));
            Glow(r, "Sun rune", "Orange", new Vector3(.61f, 2.99f, -.24f), new Vector3(.38f, .38f, .13f), new Vector3(0, 0, 45), 1.3f);
        }

        static void PmStarStaff(Transform r)
        {
            B(r, "Purple relic staff", "Purple", new Vector3(0, 1.46f, 0), new Vector3(.22f, 2.92f, .24f));
            for (int i = 0; i < 4; i++) B(r, "Staff gold collar " + i, "Gold", new Vector3(0, .2f + i * .65f, 0), new Vector3(.37f, .12f, .37f));
            B(r, "Star outer diamond", "Pink", new Vector3(0, 3.1f, 0), new Vector3(1.4f, 1.4f, .35f), new Vector3(0, 0, 45));
            B(r, "Star inner void", "Indigo", new Vector3(0, 3.1f, -.23f), new Vector3(.87f, .87f, .15f), new Vector3(0, 0, 45));
            Glow(r, "Star cyan heart", "Cyan", new Vector3(0, 3.1f, -.35f), new Vector3(.52f, .52f, .21f), new Vector3(0, 0, 45), 1.6f);
            foreach (float side in new[] { -1f, 1f })
            {
                B(r, "Star orbit arm", "Gold", new Vector3(side * .83f, 3.1f, 0), new Vector3(.5f, .16f, .23f));
                Glow(r, "Orbit end jewel", "Pink", new Vector3(side * 1.03f, 3.1f, 0), new Vector3(.24f, .24f, .3f), new Vector3(0, 0, 45), 1.25f);
            }
        }

        static void PmAuraFrame(Transform p, string color, Vector3 center, float radius)
        {
            for (int i = 0; i < 8; i++)
            {
                float a = (i * 45 + 22.5f) * Mathf.Deg2Rad;
                Glow(p, "Pedestal aura segment " + i, color, center + new Vector3(Mathf.Sin(a) * radius, 0, Mathf.Cos(a) * radius), new Vector3(.76f, .09f, .12f), new Vector3(0, i * 45 + 22.5f, 0), 1.1f);
            }
        }

        static void PmCrate(Transform parent, Vector3 position, float size)
        {
            var r = G(parent, "Toy supply crate"); r.localPosition = position;
            B(r, "Stud crate", "Orange", new Vector3(0, size * .5f, 0), Vector3.one * size);
            foreach (float side in new[] { -1f, 1f })
                B(r, "Crate blue brace", "Blue", new Vector3(side * size * .35f, size * .5f, -size * .51f), new Vector3(size * .15f, size, .07f));
            Ray(r, "Crate diagonal gold strap", "Gold", new Vector3(-size * .4f, size * .1f, -size * .56f), new Vector3(size * .4f, size * .9f, -size * .56f), size * .12f);
        }

        static void PmVendor(Transform p, Vector3 position)
        {
            var r = G(p, "WeaponMerchant_Visual_Roblox_NPC"); r.localPosition = position;
            foreach (float side in new[] { -1f, 1f })
            {
                B(r, "Vendor boot", "Indigo", new Vector3(side * .24f, .38f, .05f), new Vector3(.42f, .76f, .48f));
                B(r, "Vendor shoulder", "Orange", new Vector3(side * .61f, 1.43f, -.02f), new Vector3(.4f, .66f, .43f), new Vector3(0, 0, side * 8));
                B(r, "Vendor square hand", "Tan", new Vector3(side * .64f, 1.03f, -.12f), new Vector3(.31f, .28f, .35f));
            }
            B(r, "Vendor cyan jacket", "Cyan", new Vector3(0, 1.25f, 0), new Vector3(.85f, .93f, .5f));
            B(r, "Vendor purple apron", "Purple", new Vector3(0, 1.13f, -.29f), new Vector3(.65f, .85f, .1f));
            B(r, "Apron gold diamond", "Gold", new Vector3(0, 1.33f, -.37f), new Vector3(.3f, .3f, .08f), new Vector3(0, 0, 45));
            B(r, "Vendor block head", "Tan", new Vector3(0, 2.02f, 0), new Vector3(.64f, .61f, .58f));
            B(r, "Vendor smile", "Ink", new Vector3(0, 1.9f, -.315f), new Vector3(.25f, .06f, .035f));
            foreach (float side in new[] { -1f, 1f }) B(r, "Vendor eye", "Ink", new Vector3(side * .15f, 2.1f, -.315f), new Vector3(.08f, .1f, .035f));
            B(r, "Vendor big blue cap", "Blue", new Vector3(0, 2.39f, .03f), new Vector3(.81f, .22f, .73f));
            B(r, "Vendor cap visor", "Orange", new Vector3(0, 2.29f, -.42f), new Vector3(.84f, .1f, .4f));
            Glow(r, "Vendor hat gem", "Lime", new Vector3(0, 2.43f, -.36f), new Vector3(.18f, .18f, .1f), new Vector3(0, 0, 45), .9f);
        }
    }
}
