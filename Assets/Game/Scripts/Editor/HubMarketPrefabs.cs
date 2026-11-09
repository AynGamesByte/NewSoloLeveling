using UnityEngine;

namespace SoloLeveling.Combat.Editor
{
    // Editor-time cube recipes. Fronts face -Z; the roots sit on the hub ground.
    public static partial class HubSceneBuilder
    {
        static void BuildMarketPrefabs()
        {
            BuildWeaponMerchant();
            BuildPremiumAtelier();
            BuildHallOfChampions();
        }

        static void BuildWeaponMerchant()
        {
            var root = G(null, "WeaponMerchant");
            var house = G(root, "Timber_and_Cream_Workshop");
            B(house, "Stone foundation", "Stone03", new Vector3(0, -.12f, 0), new Vector3(11, .36f, 8), solid: true);
            B(house, "Warm floor", "Cream02", new Vector3(0, .08f, 0), new Vector3(10.6f, .12f, 7.6f));
            B(house, "Back plaster", "Cream01", new Vector3(0, 2.45f, 3.6f), new Vector3(9.8f, 4.6f, .35f), solid: true);
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * 4.8f;
                B(house, "Side plaster " + side, "Cream02", new Vector3(x, 2.45f, 1.5f), new Vector3(.35f, 4.6f, 4.5f), solid: true);
                for (int k = 0; k < 3; k++)
                    B(house, "Oak upright " + side + " " + k, "Bark02", new Vector3(x - side * .06f, 2.45f, -.65f + k * 2.1f), new Vector3(.36f, 4.8f, .36f));
                B(house, "Oak wall sill " + side, "Bark02", new Vector3(x, .48f, 1.5f), new Vector3(.5f, .35f, 4.7f));
                B(house, "Oak eave beam " + side, "Bark01", new Vector3(x, 4.7f, 1.5f), new Vector3(.5f, .42f, 4.7f));
                B(house, "Porch column " + side, "Bark02", new Vector3(side * 4.4f, 1.95f, -3.15f), new Vector3(.45f, 3.7f, .45f), solid: true);
                B(house, "Porch foot " + side, "Stone03", new Vector3(side * 4.4f, .45f, -3.15f), new Vector3(.68f, .8f, .68f));
                Ray(house, "Porch knee brace " + side, "Bark01", new Vector3(side * 4.4f, 2.8f, -3.15f), new Vector3(side * 3.5f, 3.65f, -3.15f), .25f);
            }
            for (int i = -1; i <= 1; i++)
                B(house, "Back timber " + i, "Bark02", new Vector3(i * 4.55f, 2.4f, 3.36f), new Vector3(.32f, 4.8f, .28f));
            Ray(house, "Back diagonal left", "Bark02", new Vector3(-4.4f, .65f, 3.3f), new Vector3(-.2f, 4.4f, 3.3f), .2f);
            Ray(house, "Back diagonal right", "Bark02", new Vector3(4.4f, .65f, 3.3f), new Vector3(.2f, 4.4f, 3.3f), .2f);

            var roof = G(root, "Stepped_Cobalt_Roof");
            for (int level = 0; level < 6; level++)
            {
                float width = 10.8f - level * 1.65f;
                B(roof, "Blue tile course " + level, level % 2 == 0 ? "Blue02" : "Blue01", new Vector3(0, 4.8f + level * .46f, 1.45f), new Vector3(width, .49f, 6.1f));
                B(roof, "Front gold tile edge " + level, "Gold02", new Vector3(0, 4.62f + level * .46f, -1.65f), new Vector3(width + .14f, .13f, .18f));
            }
            B(roof, "Ridge cap", "Blue03", new Vector3(0, 7.65f, 1.45f), new Vector3(.65f, .3f, 6.3f));
            B(roof, "Ridge finial", "Gold02", new Vector3(0, 8.0f, -1.7f), new Vector3(.4f, .85f, .4f), new Vector3(0, 45, 0));
            B(roof, "Chimney shaft", "Stone04", new Vector3(3.3f, 6.0f, 2.3f), new Vector3(1.1f, 5.4f, 1.1f));
            B(roof, "Chimney collar", "Cream02", new Vector3(3.3f, 8.65f, 2.3f), new Vector3(1.4f, .35f, 1.4f));
            B(roof, "Chimney opening", "Bark03", new Vector3(3.3f, 8.86f, 2.3f), new Vector3(.88f, .1f, .88f));

            var porch = G(root, "Striped_Porch_and_Sign");
            for (int stripe = 0; stripe < 10; stripe++)
            {
                float x = -4.5f + stripe;
                B(porch, "Canopy stripe " + stripe, stripe % 2 == 0 ? "Cream01" : "Blue02", new Vector3(x, 3.93f, -2.45f), new Vector3(.99f, .18f, 3.3f), new Vector3(-10, 0, 0));
                B(porch, "Canopy tassel " + stripe, stripe % 2 == 0 ? "Cream02" : "Blue03", new Vector3(x, 3.52f, -4.05f), new Vector3(.97f, .42f, .16f));
            }
            B(porch, "Sign gold rim", "Gold02", new Vector3(0, 4.58f, -1.82f), new Vector3(5.7f, 1.14f, .22f));
            B(porch, "Sign wood face", "Bark03", new Vector3(0, 4.58f, -1.96f), new Vector3(5.42f, .9f, .12f));
            Label(porch, "Weapon shop lettering", "ОРУЖЕЙНАЯ", new Vector3(0, 4.57f, -2.05f), .55f);
            B(porch, "Counter carcass", "Bark01", new Vector3(-.4f, .85f, -2.35f), new Vector3(6.4f, 1.5f, .85f), solid: true);
            B(porch, "Counter edge", "Gold02", new Vector3(-.4f, 1.63f, -2.35f), new Vector3(6.75f, .14f, 1.1f));
            for (int i = 0; i < 8; i++)
                B(porch, "Counter panel " + i, i % 2 == 0 ? "Brown03" : "Brown02", new Vector3(-3.2f + i * .8f, .85f, -2.81f), new Vector3(.71f, 1.24f, .1f));
            B(porch, "Folded cloth", "Blue02", new Vector3(.8f, 1.75f, -2.35f), new Vector3(1.7f, .13f, .8f));
            B(porch, "Coin tray", "Bark03", new Vector3(-1.6f, 1.78f, -2.35f), new Vector3(.75f, .15f, .55f));
            for (int i = 0; i < 3; i++) B(porch, "Coin stack " + i, "Gold01", new Vector3(-1.8f + i * .22f, 1.9f, -2.35f), new Vector3(.16f, .12f + i * .05f, .17f));
            Anchor(root, "NPC_WeaponMerchant", new Vector3(0, .15f, -.65f));
            Anchor(root, "Interaction_WeaponMerchant", new Vector3(0, .15f, -3.5f));

            var tools = G(root, "Craft_and_Inventory");
            B(tools, "Weapon rack backboard", "Bark03", new Vector3(-2.35f, 2.65f, 3.1f), new Vector3(3.7f, 2.9f, .2f));
            for (int i = 0; i < 3; i++)
            {
                var sword = G(tools, "For_sale_sword_" + (i + 1));
                sword.localPosition = new Vector3(-3.55f + i * 1.2f, 1.3f, 2.82f);
                MarketSword(sword, i == 1 ? "Ice02" : "Stone01", "Gold02", 1.05f);
            }
            B(tools, "Forge masonry", "Stone04", new Vector3(3.3f, .7f, 2.7f), new Vector3(2.2f, 1.3f, 1.4f), solid: true);
            B(tools, "Forge charcoal", "Bark03", new Vector3(3.3f, 1.4f, 2.7f), new Vector3(1.7f, .15f, 1.0f));
            for (int i = 0; i < 4; i++) Glow(tools, "Ember " + i, "gold", new Vector3(2.75f + i * .36f, 1.52f, 2.65f + (i % 2) * .25f), new Vector3(.22f, .12f, .22f));
            B(tools, "Anvil stump", "Brown03", new Vector3(3.4f, .55f, .7f), new Vector3(1.3f, 1.05f, 1.25f), solid: true);
            B(tools, "Anvil foot", "Stone05", new Vector3(3.4f, 1.17f, .7f), new Vector3(1.2f, .25f, .9f));
            B(tools, "Anvil waist", "Stone04", new Vector3(3.4f, 1.5f, .7f), new Vector3(.55f, .5f, .65f));
            B(tools, "Anvil face", "Stone02", new Vector3(3.4f, 1.82f, .7f), new Vector3(1.6f, .22f, .85f));
            B(tools, "Anvil horn", "Stone03", new Vector3(4.3f, 1.74f, .7f), new Vector3(.6f, .18f, .45f));
            Ray(tools, "Hammer handle", "Brown04", new Vector3(3.2f, 1.98f, .4f), new Vector3(3.75f, 1.98f, .95f), .13f);
            B(tools, "Hammer head", "Stone03", new Vector3(3.75f, 1.98f, .95f), new Vector3(.48f, .3f, .25f), new Vector3(0, 45, 0));
            MarketCrate(tools, new Vector3(-4.45f, .1f, -1.5f), .8f);
            MarketCrate(tools, new Vector3(-4.45f, .9f, -1.5f), .65f);
            MarketBarrel(tools, new Vector3(4.45f, .1f, -1.5f));
            foreach (int side in new[] { -1, 1 }) MarketWindowBox(root, side);
            Save(root, "WeaponMerchant");
        }

        static void BuildPremiumAtelier()
        {
            var root = G(null, "PremiumAtelier");
            var pavilion = G(root, "Ivory_and_Turquoise_Pavilion");
            B(pavilion, "Foundation", "Stone03", new Vector3(0, -.11f, 0), new Vector3(10, .35f, 8), solid: true);
            B(pavilion, "Ivory floor", "Cream01", new Vector3(0, .1f, 0), new Vector3(9.6f, .12f, 7.6f));
            B(pavilion, "Gold entrance inlay", "Gold02", new Vector3(0, .18f, -3.5f), new Vector3(9.0f, .06f, .13f));
            B(pavilion, "Rear wall", "Cream02", new Vector3(0, 2.3f, 3.35f), new Vector3(9.2f, 4.4f, .3f), solid: true);
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 2.85f;
                B(pavilion, "Velvet niche " + i, "Blue03", new Vector3(x, 2.65f, 3.15f), new Vector3(2.35f, 3.45f, .13f));
                B(pavilion, "Niche crest " + i, "Gold02", new Vector3(x, 4.12f, 3.05f), new Vector3(.6f, .6f, .14f), new Vector3(0, 0, 45));
            }
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 })
            {
                Vector3 p = new Vector3(x * 4.35f, 0, z * 2.85f);
                B(pavilion, "Column base " + x + z, "Stone03", p + new Vector3(0, .35f, 0), new Vector3(.9f, .5f, .9f), solid: true);
                B(pavilion, "Ivory column " + x + z, "Cream01", p + new Vector3(0, 2.55f, 0), new Vector3(.5f, 4.1f, .5f), solid: true);
                B(pavilion, "Gold column foot " + x + z, "Gold02", p + new Vector3(0, .7f, 0), new Vector3(.65f, .16f, .65f));
                B(pavilion, "Gold capital " + x + z, "Gold02", p + new Vector3(0, 4.55f, 0), new Vector3(.85f, .3f, .85f));
            }
            for (int level = 0; level < 5; level++)
            {
                Vector3 size = new Vector3(10.7f - level * 1.7f, .43f, 8.4f - level * 1.35f);
                B(pavilion, "Roof gold rim " + level, "Gold02", new Vector3(0, 4.68f + level * .43f, .15f), size + new Vector3(.12f, -.31f, .12f));
                B(pavilion, "Turquoise roof " + level, level % 2 == 0 ? "Water02" : "Water03", new Vector3(0, 4.87f + level * .43f, .15f), size);
            }
            B(pavilion, "Roof jewel mount", "Gold01", new Vector3(0, 7.0f, .15f), new Vector3(.7f, .45f, .7f));
            Glow(pavilion, "Turquoise roof jewel", "cyan", new Vector3(0, 7.55f, .15f), new Vector3(.75f, 1.0f, .75f), new Vector3(0, 45, 25));
            B(pavilion, "Relics sign gold rim", "Gold02", new Vector3(0, 4.13f, -3.02f), new Vector3(5.5f, .85f, .22f));
            B(pavilion, "Relics sign face", "Blue03", new Vector3(0, 4.13f, -3.16f), new Vector3(5.25f, .65f, .12f));
            Label(pavilion, "Relics lettering", "РЕЛИКВИИ", new Vector3(0, 4.13f, -3.25f), .55f);

            var gallery = G(root, "Three_Authored_Weapon_Displays");
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 2.85f;
                var stand = G(gallery, "Display_" + (i + 1));
                stand.localPosition = new Vector3(x, .16f, .1f);
                B(stand, "Gold plinth foot", "Gold02", new Vector3(0, .12f, 0), new Vector3(2.0f, .24f, 2.0f), solid: true);
                B(stand, "Ivory plinth", "Cream02", new Vector3(0, .65f, 0), new Vector3(1.65f, .85f, 1.65f), solid: true);
                B(stand, "Velvet top", "Blue03", new Vector3(0, 1.12f, 0), new Vector3(1.85f, .15f, 1.85f));
                B(stand, "Gold price frame", "Gold02", new Vector3(0, .52f, -1.01f), new Vector3(1.35f, .5f, .12f));
                B(stand, "Editable price plaque", "Blue03", new Vector3(0, .52f, -1.09f), new Vector3(1.18f, .36f, .08f));
                Label(stand, "PriceSlot_" + (i + 1), "— ₽", new Vector3(0, .52f, -1.15f), .26f);
                Anchor(stand, "PriceAnchor_" + (i + 1), new Vector3(0, .52f, -1.16f));
                Anchor(stand, "WeaponAnchor_" + (i + 1), new Vector3(0, 1.2f, 0));
                Glow(stand, "Small display rune", i == 0 ? "cyan" : i == 1 ? "gold" : "purple", new Vector3(0, 1.21f, .15f), new Vector3(.5f, .05f, .5f), new Vector3(0, 45, 0));
                var weapon = G(stand, "ShowcaseWeapon");
                weapon.localPosition = new Vector3(0, 1.3f, 0);
                if (i == 0)
                {
                    MarketSword(weapon, "Ice01", "Gold01", 1.2f);
                    Glow(weapon, "Ice blade heart", "cyan", new Vector3(0, 1.6f, -.15f), new Vector3(.12f, 1.3f, .1f));
                    B(weapon, "Left ice wing", "Ice02", new Vector3(-.39f, .9f, 0), new Vector3(.6f, .18f, .2f), new Vector3(0, 0, 27));
                    B(weapon, "Right ice wing", "Ice02", new Vector3(.39f, .9f, 0), new Vector3(.6f, .18f, .2f), new Vector3(0, 0, -27));
                }
                else if (i == 1)
                {
                    Ray(weapon, "Sunlance shaft", "Bark03", new Vector3(0, .1f, 0), new Vector3(0, 2.4f, 0), .16f);
                    for (int k = 0; k < 4; k++) B(weapon, "Shaft gold binding " + k, "Gold02", new Vector3(0, .35f + k * .45f, 0), new Vector3(.24f, .12f, .24f));
                    B(weapon, "Sunlance spearhead", "Gold01", new Vector3(0, 2.6f, 0), new Vector3(.55f, .9f, .18f), new Vector3(0, 0, 45));
                    B(weapon, "Left flame barb", "Rust02", new Vector3(-.45f, 2.1f, 0), new Vector3(.22f, .9f, .18f), new Vector3(0, 0, -28));
                    B(weapon, "Right flame barb", "Rust02", new Vector3(.45f, 2.1f, 0), new Vector3(.22f, .9f, .18f), new Vector3(0, 0, 28));
                    Glow(weapon, "Sunlance core", "gold", new Vector3(0, 2.5f, -.13f), new Vector3(.25f, .38f, .12f), new Vector3(0, 0, 45));
                }
                else
                {
                    Ray(weapon, "Eclipse axe haft", "Purple03", new Vector3(0, .1f, 0), new Vector3(0, 2.55f, 0), .19f);
                    B(weapon, "Eclipse lower pommel", "Gold02", new Vector3(0, .1f, 0), new Vector3(.32f, .3f, .3f));
                    B(weapon, "Left axe blade", "Purple01", new Vector3(-.49f, 2.15f, 0), new Vector3(.77f, 1.0f, .22f), new Vector3(0, 0, -20));
                    B(weapon, "Right axe blade", "Purple01", new Vector3(.49f, 2.15f, 0), new Vector3(.77f, 1.0f, .22f), new Vector3(0, 0, 20));
                    B(weapon, "Left axe edge", "Ice02", new Vector3(-.85f, 2.03f, 0), new Vector3(.15f, 1.0f, .25f), new Vector3(0, 0, -20));
                    B(weapon, "Right axe edge", "Ice02", new Vector3(.85f, 2.03f, 0), new Vector3(.15f, 1.0f, .25f), new Vector3(0, 0, 20));
                    Glow(weapon, "Eclipse jewel", "purple", new Vector3(0, 2.19f, -.17f), new Vector3(.4f, .4f, .15f), new Vector3(0, 0, 45));
                }
            }
            Anchor(root, "NPC_PremiumCurator", new Vector3(3.6f, .16f, 1.9f));
            Anchor(root, "Interaction_PremiumAtelier", new Vector3(0, .16f, -3.4f));
            Save(root, "PremiumAtelier");
        }

        static void BuildHallOfChampions()
        {
            var root = G(null, "HallOfChampions");
            B(root, "Garden court foundation", "Stone03", new Vector3(0, -.13f, 0), new Vector3(14, .32f, 9), solid: true);
            B(root, "Ivory court paving", "Cream02", new Vector3(0, .065f, 0), new Vector3(13.65f, .1f, 8.65f));
            var board = G(root, "Editable_Leaderboard");
            B(board, "Leaderboard ivory surround", "Cream01", new Vector3(0, 6.75f, 2.65f), new Vector3(13.0f, 5.0f, .5f), solid: true);
            B(board, "Leaderboard gold inner rim", "Gold02", new Vector3(0, 6.75f, 2.33f), new Vector3(12.45f, 4.55f, .15f));
            B(board, "Leaderboard blue face", "Blue03", new Vector3(0, 6.75f, 2.2f), new Vector3(12.14f, 4.25f, .14f));
            foreach (int side in new[] { -1, 1 })
            {
                B(board, "Board pillar " + side, "Cream02", new Vector3(side * 6.35f, 2.3f, 2.65f), new Vector3(.7f, 4.5f, .8f), solid: true);
                B(board, "Board pillar cap " + side, "Gold02", new Vector3(side * 6.35f, 4.35f, 2.65f), new Vector3(.95f, .3f, 1.0f));
                B(board, "Banner pole " + side, "Bark03", new Vector3(side * 6.8f, 6.1f, 2.65f), new Vector3(.12f, 4.4f, .12f));
                B(board, "Long blue banner " + side, "Blue02", new Vector3(side * 6.8f, 6.6f, 2.75f), new Vector3(.8f, 2.9f, .13f));
                B(board, "Banner gold square " + side, "Gold01", new Vector3(side * 6.8f, 6.7f, 2.61f), new Vector3(.36f, .36f, .08f), new Vector3(0, 0, 45));
            }
            B(board, "Crown crest base", "Gold02", new Vector3(0, 9.45f, 2.6f), new Vector3(2.8f, .35f, .65f));
            for (int i = -1; i <= 1; i++)
                B(board, "Crown crest point " + i, "Gold01", new Vector3(i * .95f, 9.85f + (i == 0 ? .25f : 0), 2.6f), new Vector3(.45f, .85f, .55f), new Vector3(0, 0, -i * 15));
            Label(board, "Hall title", "ЗАЛ СЛАВЫ", new Vector3(0, 8.42f, 2.09f), .7f);
            Label(board, "Leaderboard columns", "МЕСТО      ИГРОК                    РЕЙТИНГ", new Vector3(0, 7.69f, 2.08f), .29f);
            for (int row = 0; row < 5; row++)
            {
                float y = 7.13f - row * .48f;
                B(board, "Row inset " + (row + 1), row % 2 == 0 ? "Blue02" : "Blue03", new Vector3(0, y, 2.08f), new Vector3(11.5f, .4f, .05f));
                Label(board, "Rank_" + (row + 1), (row + 1).ToString("00"), new Vector3(-4.9f, y, 2.035f), .3f);
                Label(board, "PlayerSlot_" + (row + 1), "—", new Vector3(-.4f, y, 2.035f), .3f);
                Label(board, "ScoreSlot_" + (row + 1), "—", new Vector3(4.7f, y, 2.035f), .3f);
                Anchor(board, "LeaderboardRow_" + (row + 1), new Vector3(0, y, 1.98f));
            }
            for (int place = 1; place <= 3; place++)
            {
                float x = place == 1 ? 0 : place == 2 ? -4.1f : 4.1f;
                float height = place == 1 ? 1.7f : place == 2 ? 1.2f : .9f;
                string metal = place == 1 ? "Gold02" : place == 2 ? "Stone04" : "Brown04";
                var podium = G(root, "Podium_" + place);
                podium.localPosition = new Vector3(x, .12f, -1.65f);
                B(podium, "Foot", "Stone04", new Vector3(0, .13f, 0), new Vector3(2.85f, .26f, 2.65f), solid: true);
                B(podium, "Pedestal body", "Cream01", new Vector3(0, height * .5f, 0), new Vector3(2.35f, height, 2.2f), solid: true);
                B(podium, "Metal plinth edge", metal, new Vector3(0, height + .07f, 0), new Vector3(2.65f, .18f, 2.5f));
                B(podium, "Number plaque", "Blue03", new Vector3(0, height * .52f, -1.13f), new Vector3(.9f, .58f, .1f));
                Label(podium, "Place_" + place, place.ToString(), new Vector3(0, height * .52f, -1.2f), .44f);
                Anchor(podium, "ChampionAppearance_" + place, new Vector3(0, height + .18f, 0));
                var statue = G(podium, place == 1 ? "Golden_Sword_Champion" : place == 2 ? "Silver_Shield_Champion" : "Bronze_Arcane_Champion");
                statue.localPosition = new Vector3(0, height + .18f, 0);
                MarketChampion(statue, metal, place);
            }
            Anchor(root, "Interaction_Leaderboard", new Vector3(0, .13f, -4.15f));
            Save(root, "HallOfChampions");
        }

        static void MarketSword(Transform parent, string blade, string trim, float scale)
        {
            var sword = G(parent, "Cube_Sword");
            sword.localScale = Vector3.one * scale;
            B(sword, "Pommel", trim, new Vector3(0, .1f, 0), new Vector3(.32f, .26f, .28f));
            B(sword, "Leather grip", "Bark03", new Vector3(0, .43f, 0), new Vector3(.19f, .5f, .2f));
            B(sword, "Crossguard", trim, new Vector3(0, .75f, 0), new Vector3(1.0f, .2f, .28f));
            B(sword, "Blade", blade, new Vector3(0, 1.62f, 0), new Vector3(.36f, 1.55f, .15f));
            B(sword, "Blade tip", blade, new Vector3(0, 2.43f, 0), new Vector3(.26f, .26f, .15f), new Vector3(0, 0, 45));
            B(sword, "Blade fuller", "Stone02", new Vector3(0, 1.62f, -.09f), new Vector3(.08f, 1.3f, .04f));
        }

        static void MarketCrate(Transform parent, Vector3 p, float size)
        {
            var crate = G(parent, "Oak supply crate");
            crate.localPosition = p;
            B(crate, "Box", "Brown02", new Vector3(0, size * .5f, 0), Vector3.one * size);
            foreach (int side in new[] { -1, 1 })
            {
                B(crate, "Front brace " + side, "Brown04", new Vector3(side * size * .36f, size * .5f, -size * .51f), new Vector3(size * .12f, size, .08f));
                B(crate, "Top brace " + side, "Brown04", new Vector3(side * size * .36f, size * 1.02f, 0), new Vector3(size * .12f, .06f, size));
            }
            Ray(crate, "Diagonal face", "Brown03", new Vector3(-size * .4f, size * .1f, -size * .55f), new Vector3(size * .4f, size * .9f, -size * .55f), size * .12f);
        }

        static void MarketBarrel(Transform parent, Vector3 p)
        {
            var barrel = G(parent, "Block barrel");
            barrel.localPosition = p;
            B(barrel, "Barrel staves", "Brown03", new Vector3(0, .55f, 0), new Vector3(.85f, 1.1f, .85f));
            B(barrel, "Barrel belly", "Brown02", new Vector3(0, .55f, 0), new Vector3(.98f, .7f, .98f));
            foreach (float y in new[] { .18f, .9f }) B(barrel, "Iron hoop " + y, "Stone04", new Vector3(0, y, 0), new Vector3(1.02f, .13f, 1.02f));
            B(barrel, "Barrel lid", "Brown01", new Vector3(0, 1.11f, 0), new Vector3(.8f, .08f, .8f));
        }

        static void MarketWindowBox(Transform parent, int side)
        {
            var window = G(parent, "Side_Window_" + side);
            window.localPosition = new Vector3(side * 4.99f, 2.8f, 1.5f);
            B(window, "Blue window inset", "Blue03", Vector3.zero, new Vector3(.1f, 1.4f, 1.5f));
            B(window, "Window mullion", "Cream01", new Vector3(side * .08f, 0, 0), new Vector3(.1f, 1.5f, .12f));
            B(window, "Window crossbar", "Cream01", new Vector3(side * .08f, 0, 0), new Vector3(.1f, .12f, 1.6f));
            B(window, "Flower box", "Brown03", new Vector3(side * .12f, -.95f, 0), new Vector3(.65f, .4f, 1.9f));
            for (int i = 0; i < 4; i++)
            {
                B(window, "Leaves " + i, "Green03", new Vector3(side * .16f, -.65f, -.65f + i * .45f), new Vector3(.45f, .22f, .4f));
                B(window, "Flower " + i, i % 2 == 0 ? "Pink01" : "Gold01", new Vector3(side * .17f, -.43f, -.65f + i * .45f), new Vector3(.2f, .2f, .2f), new Vector3(0, 20 + i * 13, 0));
            }
        }

        static void MarketChampion(Transform root, string metal, int place)
        {
            Vector3 hip = new Vector3(0, 1.05f, 0);
            Vector3 leftFoot = place == 2 ? new Vector3(-.55f, .12f, -.45f) : new Vector3(-.34f, .12f, 0);
            Vector3 rightFoot = place == 2 ? new Vector3(.65f, .12f, .45f) : new Vector3(.34f, .12f, .12f);
            B(root, "Left boot", metal, leftFoot, new Vector3(.62f, .28f, .9f));
            B(root, "Right boot", metal, rightFoot, new Vector3(.62f, .28f, .9f));
            Ray(root, "Left block leg", metal, leftFoot + Vector3.up * .13f, hip + Vector3.left * .3f, .5f);
            Ray(root, "Right block leg", metal, rightFoot + Vector3.up * .13f, hip + Vector3.right * .3f, .5f);
            B(root, "Block torso", metal, new Vector3(0, 1.72f, 0), new Vector3(1.27f, 1.25f, .66f), new Vector3(0, place == 2 ? -15 : 0, place == 2 ? -7 : 0));
            B(root, "Belt", place == 1 ? "Gold03" : "Stone04", new Vector3(0, 1.22f, -.02f), new Vector3(1.3f, .18f, .7f));
            B(root, "Belt buckle", "Gold02", new Vector3(0, 1.23f, -.4f), new Vector3(.3f, .25f, .12f));
            B(root, "Square head", metal, new Vector3(0, 2.72f, -.02f), new Vector3(.88f, .86f, .8f));
            B(root, "Visor shadow", place == 1 ? "Gold03" : "Stone04", new Vector3(0, 2.75f, -.44f), new Vector3(.58f, .16f, .05f));
            B(root, "Helmet brow", metal, new Vector3(0, 3.12f, -.04f), new Vector3(1.0f, .18f, .9f));
            B(root, "Cape", place == 1 ? "Gold03" : place == 2 ? "Stone03" : "Rust05", new Vector3(0, 1.7f, .46f), new Vector3(1.35f, 1.4f, .16f), new Vector3(-10, 0, 0));
            Vector3 leftShoulder = new Vector3(-.78f, 2.12f, 0), rightShoulder = new Vector3(.78f, 2.12f, 0);
            Vector3 leftHand, rightHand;
            if (place == 1)
            {
                leftHand = new Vector3(-1.18f, 1.55f, -.25f);
                rightHand = new Vector3(1.15f, 3.18f, 0);
                var sword = G(root, "Raised_victory_sword");
                sword.localPosition = rightHand - Vector3.up * .38f;
                sword.localEulerAngles = new Vector3(0, 0, -12);
                sword.localScale = Vector3.one * .82f;
                MarketSword(sword, "Gold01", "Gold03", 1);
                for (int i = -1; i <= 1; i++) B(root, "Crown tooth " + i, "Gold02", new Vector3(i * .32f, 3.34f, -.18f), new Vector3(.15f, i == 0 ? .48f : .31f, .45f));
                B(root, "Champion shield", "Gold03", new Vector3(-1.2f, 1.5f, -.4f), new Vector3(.75f, 1.1f, .2f), new Vector3(0, 0, -10));
            }
            else if (place == 2)
            {
                leftHand = new Vector3(-1.2f, 2.0f, -.75f);
                rightHand = new Vector3(1.24f, 1.72f, -.25f);
                B(root, "Forward shield", "Stone02", leftHand + new Vector3(0, 0, -.12f), new Vector3(1.15f, 1.5f, .22f), new Vector3(0, -20, -12));
                B(root, "Shield boss", "Gold02", leftHand + new Vector3(0, 0, -.3f), new Vector3(.35f, .35f, .14f), new Vector3(0, -20, 45));
                var sword = G(root, "Low_guard_sword");
                sword.localPosition = rightHand;
                sword.localEulerAngles = new Vector3(-65, 0, -40);
                MarketSword(sword, "Stone01", "Gold02", .67f);
                B(root, "Helmet plume", "Stone03", new Vector3(0, 3.4f, .1f), new Vector3(.23f, .6f, .55f));
            }
            else
            {
                leftHand = new Vector3(-1.3f, 2.7f, -.25f);
                rightHand = new Vector3(1.05f, 1.87f, -.2f);
                Ray(root, "Mage staff", "Rust05", new Vector3(1.1f, .1f, -.3f), new Vector3(1.1f, 3.5f, -.3f), .17f);
                B(root, "Staff outer rune", "Rust02", new Vector3(1.1f, 3.55f, -.3f), new Vector3(.74f, .74f, .22f), new Vector3(0, 0, 45));
                B(root, "Staff inner rune", "Gold01", new Vector3(1.1f, 3.55f, -.45f), new Vector3(.34f, .34f, .12f), new Vector3(0, 0, 45));
                B(root, "Casting cube", "Gold02", leftHand + Vector3.up * .46f, new Vector3(.36f, .36f, .36f), new Vector3(20, 30, 20));
                B(root, "Mage hood peak", "Rust03", new Vector3(0, 3.42f, .06f), new Vector3(.58f, .5f, .6f));
            }
            Ray(root, "Left block arm", metal, leftShoulder, leftHand, .47f);
            Ray(root, "Right block arm", metal, rightShoulder, rightHand, .47f);
            B(root, "Left hand", metal, leftHand, new Vector3(.48f, .45f, .48f));
            B(root, "Right hand", metal, rightHand, new Vector3(.48f, .45f, .48f));
            B(root, "Left shoulder plate", metal, leftShoulder, new Vector3(.65f, .45f, .84f));
            B(root, "Right shoulder plate", metal, rightShoulder, new Vector3(.65f, .45f, .84f));
        }
    }
}
