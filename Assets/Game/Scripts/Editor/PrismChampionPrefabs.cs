using UnityEngine;

namespace SoloLeveling.Combat.Editor
{
    public static partial class PrismHubBuilder
    {
        static void BuildPrismChampionWall()
        {
            var root = G(null, "ChampionWall");
            B(root, "Leaderboard dark footing", "Ink", new Vector3(0, -.1f, 0), new Vector3(13.5f, .2f, 8.1f), solid: true);
            B(root, "Purple champion stage", "Violet", new Vector3(0, .1f, 0), new Vector3(13.2f, .2f, 7.9f));
            foreach (float side in new[] { -1f, 1f })
            {
                B(root, "Rear trophy tower foot", "Indigo", new Vector3(side * 6.1f, .56f, 2.6f), new Vector3(1.1f, .75f, 1.15f), solid: true);
                B(root, "Cobalt score tower", "Blue", new Vector3(side * 6.1f, 5.23f, 2.6f), new Vector3(.7f, 8.9f, .75f), solid: true);
                Glow(root, "Cyan score tower seam", "Cyan", new Vector3(side * 6.1f, 5.45f, 2.17f), new Vector3(.19f, 8.4f, .11f), power: 1.2f);
                B(root, "Tower orange capital", "Orange", new Vector3(side * 6.1f, 9.9f, 2.6f), new Vector3(1.2f, .35f, 1.1f));
                Glow(root, "Score tower floating jewel", "Cyan", new Vector3(side * 6.1f, 10.45f, 2.6f), new Vector3(.48f, .62f, .48f), new Vector3(0, 0, 45), 1.25f);
                Glow(root, "Champion stage side rail", "Cyan", new Vector3(side * 6.38f, .27f, 0), new Vector3(.16f, .12f, 7.3f), power: .9f);
            }

            var board = G(root, "Leaderboard_Board_Editable_Rows");
            B(board, "Deep board silhouette", "Ink", new Vector3(0, 8.22f, 2.65f), new Vector3(12.55f, 4.62f, .52f), solid: true);
            B(board, "Violet board surround", "Purple", new Vector3(0, 8.22f, 2.32f), new Vector3(12.2f, 4.32f, .16f));
            B(board, "Dark score face", "Indigo", new Vector3(0, 8.22f, 2.2f), new Vector3(11.72f, 3.94f, .12f));
            Glow(board, "Leaderboard top luminous edge", "Cyan", new Vector3(0, 10.58f, 2.39f), new Vector3(12.5f, .13f, .25f), power: 1.2f);
            B(board, "Big orange heading bar", "Orange", new Vector3(0, 9.73f, 2.07f), new Vector3(11.55f, 1.08f, .1f));
            Label(board, "Hunters top title", "ТОП ОХОТНИКОВ", new Vector3(0, 9.83f, 1.98f), .69f);
            Label(board, "Ranking column headings", "МЕСТО        ИГРОК                 РЕЙТИНГ", new Vector3(0, 9.05f, 1.99f), .26f, "Ice");
            for (int row = 0; row < 5; row++)
            {
                float y = 8.58f - row * .47f;
                B(board, "Leaderboard row face " + (row + 1), row % 2 == 0 ? "Blue" : "Slate", new Vector3(0, y, 2.03f), new Vector3(11.28f, .405f, .065f));
                Label(board, "Rank_" + (row + 1), (row + 1).ToString("00"), new Vector3(-5.03f, y + .01f, 1.97f), .29f, row == 0 ? "Yellow" : "White");
                Label(board, "PlayerSlot_" + (row + 1), "—", new Vector3(-.55f, y + .01f, 1.97f), .3f);
                Label(board, "ScoreSlot_" + (row + 1), "—", new Vector3(4.83f, y + .01f, 1.97f), .3f);
                Anchor(board, "LeaderboardRow_" + (row + 1), new Vector3(0, y, 1.9f));
            }
            B(board, "Crown plinth", "Gold", new Vector3(0, 10.83f, 2.5f), new Vector3(3.4f, .3f, .65f));
            for (int i = -1; i <= 1; i++)
            {
                B(board, "Crown proud tooth " + i, "Gold", new Vector3(i * 1.1f, 11.2f + (i == 0 ? .18f : 0), 2.5f), new Vector3(.46f, .73f, .55f), new Vector3(0, 0, -i * 15));
                Glow(board, "Crown jewel " + i, i == 0 ? "Cyan" : "Pink", new Vector3(i * 1.1f, 11.22f + (i == 0 ? .18f : 0), 2.18f), new Vector3(.2f, .2f, .12f), new Vector3(0, 0, 45), 1.1f);
            }

            for (int place = 1; place <= 3; place++)
            {
                float x = place == 1 ? 0 : place == 2 ? -4.05f : 4.05f;
                float height = place == 1 ? 1.26f : place == 2 ? .96f : .72f;
                string accent = place == 1 ? "Gold" : place == 2 ? "Cyan" : "Pink";
                var podium = G(root, "Champion_Podium_" + place); podium.localPosition = new Vector3(x, .2f, -1.8f);
                B(podium, "Black plinth foot", "Ink", new Vector3(0, .15f, 0), new Vector3(3.45f, .3f, 3.45f), solid: true);
                B(podium, "Saturated pedestal body", place == 1 ? "Orange" : place == 2 ? "Blue" : "Magenta", new Vector3(0, .24f + height * .5f, 0), new Vector3(3.1f, height, 3.1f), solid: true);
                B(podium, "Bright pedestal upper ledge", accent, new Vector3(0, height + .33f, 0), new Vector3(3.4f, .2f, 3.4f));
                B(podium, "Inset stage center", "Indigo", new Vector3(0, height + .47f, 0), new Vector3(3.03f, .08f, 3.03f));
                PmAuraFrame(podium, accent, new Vector3(0, height + .55f, 0), 1.36f);
                B(podium, "Large rank plaque rim", accent, new Vector3(0, .26f + height * .5f, -1.62f), new Vector3(1.2f, .73f, .15f));
                B(podium, "Rank plaque black inset", "Ink", new Vector3(0, .26f + height * .5f, -1.72f), new Vector3(.95f, .55f, .1f));
                Label(podium, "PodiumRank_" + place, place.ToString(), new Vector3(0, .29f + height * .5f, -1.8f), .48f);
                var statue = G(podium, place == 1 ? "Gold_Sword_Champion" : place == 2 ? "Silver_Shield_Champion" : "Bronze_Caster_Champion");
                statue.localPosition = new Vector3(0, height + .54f, 0);
                PmChampionFigure(statue, place);
                Spark(podium, "Champion motes " + place, accent, new Vector3(0, height + .7f, 0), 1.3f, 9);
                Anchor(podium, "ChampionAppearance_" + place, new Vector3(0, height + .54f, 0));
            }
            Anchor(root, "Interaction_Leaderboard", new Vector3(0, .2f, -4.4f));
            Save(root, "ChampionWall");
        }

        static void PmChampionFigure(Transform p, int place)
        {
            string body = place == 1 ? "Gold" : place == 2 ? "Stone" : "Orange";
            string edge = place == 1 ? "Yellow" : place == 2 ? "Ice" : "Tan";
            string shadow = place == 1 ? "Orange" : place == 2 ? "Slate" : "Brown";
            // Slightly asymmetrical poses and armor preserve a clear block-person silhouette.
            Vector3 hipL = new Vector3(-.28f, 1, 0), hipR = new Vector3(.28f, 1, 0);
            Vector3 footL = new Vector3(place == 2 ? -.64f : -.34f, .18f, place == 2 ? -.28f : -.08f);
            Vector3 footR = new Vector3(place == 2 ? .56f : .34f, .18f, place == 2 ? .35f : .13f);
            Ray(p, "Left armored leg", body, hipL, footL, .43f);
            Ray(p, "Right armored leg", body, hipR, footR, .43f);
            B(p, "Left square boot", shadow, footL + new Vector3(0, -.06f, -.12f), new Vector3(.54f, .23f, .7f));
            B(p, "Right square boot", shadow, footR + new Vector3(0, -.06f, -.12f), new Vector3(.54f, .23f, .7f));
            B(p, "Large armored torso", body, new Vector3(0, 1.55f, 0), new Vector3(1.12f, 1.14f, .58f), new Vector3(0, 0, place == 2 ? -8 : 4));
            B(p, "Armor chest panel", edge, new Vector3(0, 1.67f, -.34f), new Vector3(.78f, .65f, .12f), new Vector3(0, 0, place == 2 ? -8 : 4));
            B(p, "Chest diamond dark bezel", shadow, new Vector3(0, 1.7f, -.43f), new Vector3(.36f, .36f, .12f), new Vector3(0, 0, 45));
            Glow(p, "Champion chest gem", place == 1 ? "Cyan" : place == 2 ? "Blue" : "Pink", new Vector3(0, 1.7f, -.51f), new Vector3(.2f, .2f, .1f), new Vector3(0, 0, 45), .95f);
            B(p, "Belt", shadow, new Vector3(0, 1.05f, -.02f), new Vector3(1.19f, .19f, .67f));
            B(p, "Belt buckle", edge, new Vector3(0, 1.05f, -.39f), new Vector3(.32f, .25f, .1f));
            B(p, "Champion square head", body, new Vector3(0, 2.46f, -.02f), new Vector3(.77f, .76f, .67f));
            B(p, "Helmet dark visor", shadow, new Vector3(0, 2.47f, -.39f), new Vector3(.65f, .26f, .12f));
            foreach (float side in new[] { -1f, 1f })
            {
                B(p, "Champion visor eye", place == 1 ? "Cyan" : place == 2 ? "White" : "Yellow", new Vector3(side * .18f, 2.49f, -.47f), new Vector3(.16f, .08f, .07f));
                B(p, "Exaggerated shoulder armor", edge, new Vector3(side * .69f, 1.98f, .01f), new Vector3(.55f, .49f, .7f), new Vector3(0, 0, -side * 10));
            }
            B(p, "Confident square grin", edge, new Vector3(0, 2.22f, -.4f), new Vector3(.32f, .06f, .06f));
            B(p, "Helmet top band", shadow, new Vector3(0, 2.87f, 0), new Vector3(.89f, .18f, .77f));
            Vector3 shoulderL = new Vector3(-.65f, 1.83f, 0), shoulderR = new Vector3(.65f, 1.83f, 0);
            Vector3 handL, handR;
            if (place == 1)
            {
                handL = new Vector3(-1.12f, 1.16f, -.24f);
                handR = new Vector3(1.02f, 2.83f, -.12f);
                for (int i = -1; i <= 1; i++)
                {
                    B(p, "Golden crown tooth " + i, "Yellow", new Vector3(i * .3f, 3.15f + (i == 0 ? .12f : 0), 0), new Vector3(.18f, .48f, .23f));
                    B(p, "Crown jewel " + i, "Cyan", new Vector3(i * .3f, 3.13f, -.15f), new Vector3(.1f, .15f, .08f));
                }
                var sword = G(p, "Champion raised radiant sword"); sword.localPosition = handR + new Vector3(0, -.4f, 0);
                sword.localRotation = Quaternion.Euler(0, 0, -12); PmSword(sword, "Gold", "Orange", .72f, true);
                B(p, "Golden elbow armor", edge, new Vector3(.86f, 2.3f, -.06f), new Vector3(.52f, .4f, .53f), new Vector3(0, 0, -25));
                B(p, "Champion short cape", "Orange", new Vector3(0, 1.64f, .42f), new Vector3(1.15f, 1.37f, .16f), new Vector3(8, 0, 0));
            }
            else if (place == 2)
            {
                handL = new Vector3(-1.06f, 1.8f, -.57f); handR = new Vector3(1.04f, 1.25f, -.47f);
                B(p, "Helmet swept blue plume", "Blue", new Vector3(.1f, 3.13f, .1f), new Vector3(.31f, .58f, .65f), new Vector3(0, 0, -16));
                var shield = G(p, "Forward greatshield"); shield.localPosition = handL; shield.localRotation = Quaternion.Euler(-8, -17, -17);
                B(shield, "Shield silver border", "Ice", Vector3.zero, new Vector3(1.12f, 1.48f, .26f));
                B(shield, "Shield blue panel", "Blue", new Vector3(0, 0, -.18f), new Vector3(.84f, 1.22f, .15f));
                B(shield, "Shield gold cross upright", "Gold", new Vector3(0, 0, -.28f), new Vector3(.16f, 1.1f, .1f));
                B(shield, "Shield gold cross horizontal", "Gold", new Vector3(0, .16f, -.28f), new Vector3(.7f, .16f, .1f));
                Glow(shield, "Shield central star", "Cyan", new Vector3(0, .15f, -.36f), new Vector3(.32f, .32f, .1f), new Vector3(0, 0, 45), 1.05f);
                var sword = G(p, "Low sweeping silver blade"); sword.localPosition = handR;
                sword.localRotation = Quaternion.Euler(-65, 0, -51); PmSword(sword, "Ice", "Blue", .53f, false);
                B(p, "Silver forward knee guard", "Ice", new Vector3(-.48f, .56f, -.32f), new Vector3(.56f, .4f, .27f), new Vector3(0, 0, -10));
            }
            else
            {
                handL = new Vector3(-1.13f, 2.43f, -.23f); handR = new Vector3(.92f, 1.4f, -.17f);
                B(p, "Bronze hood peak", "Orange", new Vector3(0, 3.02f, .06f), new Vector3(.64f, .42f, .71f));
                B(p, "Mage square robe hem", "Brown", new Vector3(0, .77f, .05f), new Vector3(1.35f, .5f, .85f));
                Ray(p, "Bronze arcane staff", "Tan", new Vector3(.99f, .12f, -.15f), new Vector3(.99f, 3.28f, -.15f), .19f);
                B(p, "Staff outer orange diamond", "Orange", new Vector3(.99f, 3.38f, -.15f), new Vector3(.83f, .83f, .31f), new Vector3(0, 0, 45));
                Glow(p, "Staff pink center", "Pink", new Vector3(.99f, 3.38f, -.35f), new Vector3(.4f, .4f, .13f), new Vector3(0, 0, 45), 1.2f);
                Glow(p, "Spell held above palm", "Pink", handL + Vector3.up * .5f, new Vector3(.49f, .49f, .49f), new Vector3(25, 25, 35), 1.35f);
                foreach (float side in new[] { -1f, 1f }) B(p, "Spell orbit fragment", "Gold", handL + new Vector3(side * .4f, .52f, .05f), new Vector3(.14f, .22f, .14f), new Vector3(0, 0, side * 25));
            }
            Ray(p, "Left extended block arm", body, shoulderL, handL, .4f);
            Ray(p, "Right extended block arm", body, shoulderR, handR, .4f);
            B(p, "Left hand", edge, handL, new Vector3(.4f, .36f, .39f));
            B(p, "Right hand", edge, handR, new Vector3(.4f, .36f, .39f));
        }
    }
}
