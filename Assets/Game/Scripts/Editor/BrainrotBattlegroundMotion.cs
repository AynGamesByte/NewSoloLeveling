using System.Collections.Generic;

namespace SoloLeveling.Combat.Editor
{
    public static partial class BrainrotBattlegroundSetup
    {
        // Position keys are offsets of Visual/Motion, never actor displacement.
        // Runtime movement follows the same normalized windows through CharacterCombat.
        // Ambient motion stays quiet across a crowd; attacks retain the large
        // silhouette changes and sharp deformation authored below.
        static Dictionary<string, UnityEngine.AnimationClip> AuthorLocomotionClips(BrainrotCombatTuning tuning)
        {
            var clips = new Dictionary<string, UnityEngine.AnimationClip>();
            clips["Idle"] = Clip(tuning, "Idle", 2.2f, true,
                P(0), P(.25f, .018f, pitch:-1.5f, roll:-.75f, stretch:.995f),
                P(.5f, .035f, pitch:.8f, roll:.6f, stretch:1.008f),
                P(.75f, .015f, pitch:-1, roll:1, stretch:.998f), P(1));
            clips["Walk"] = Clip(tuning, "Walk", 1.1f, true,
                P(0, pitch:6, roll:2), P(.12f, -.025f, pitch:8, roll:4, stretch:.98f),
                P(.27f, .085f, pitch:4, yaw:-2, roll:-1, stretch:1.025f),
                P(.43f, -.02f, pitch:8, roll:-4, stretch:.98f),
                P(.62f, .08f, pitch:4, yaw:2, roll:1, stretch:1.025f),
                P(.84f, -.02f, pitch:8, roll:4, stretch:.985f), P(1, pitch:6, roll:2));
            clips["Run"] = Clip(tuning, "Run", .60f, true,
                P(0, z:.01f, pitch:14, roll:4, stretch:1.01f),
                P(.13f, -.045f, z:-.01f, pitch:20, roll:6, stretch:.97f),
                P(.30f, .16f, z:.045f, pitch:16, roll:-3, stretch:1.045f),
                P(.49f, -.04f, z:.01f, pitch:20, roll:-6, stretch:.975f),
                P(.72f, .15f, z:.045f, pitch:16, roll:3, stretch:1.04f),
                P(.87f, -.035f, z:0, pitch:18, roll:6, stretch:.98f),
                P(1, z:.01f, pitch:14, roll:4, stretch:1.01f));
            return clips;
        }

        static Dictionary<string, UnityEngine.AnimationClip> AuthorClips(BrainrotCombatTuning tuning)
        {
            var clips = AuthorLocomotionClips(tuning);
            foreach (var clip in AuthorCombatClips(tuning)) clips.Add(clip.Key, clip.Value);
            return clips;
        }

        static Dictionary<string, UnityEngine.AnimationClip> AuthorCombatClips(BrainrotCombatTuning tuning)
        {
            var clips = new Dictionary<string, UnityEngine.AnimationClip>();

            // A held backward silhouette, one explosive release, then a visible overrun.
            clips["LightAttack"] = Clip(tuning, "LightAttack", .90f, false,
                P(0), P(.10f, -.16f, -.28f, -32, roll:-7, stretch:.76f),
                P(.24f, -.30f, -.64f, -70, roll:-12, stretch:.62f),
                P(.29f, -.29f, -.62f, -68, roll:-12, stretch:.64f),
                P(.34f, .08f, .45f, 48, roll:4, stretch:1.38f),
                P(.39f, .07f, .68f, 62, roll:7, stretch:1.30f),
                P(.44f, -.08f, .70f, 66, roll:8, stretch:.90f),
                P(.56f, -.14f, .50f, 39, roll:12, stretch:.78f),
                P(.72f, .12f, .10f, -13, roll:-4, stretch:1.15f), P(.88f), P(1));
            // Right is a broad, single off-axis whip. Left has a fake-out and delayed snap.
            clips["RightAttack"] = Clip(tuning, "RightAttack", 1.02f, false,
                P(0), P(.11f, -.13f, -.20f, -21, -36, -32, .81f, -.20f),
                P(.27f, -.25f, -.40f, -38, -112, -61, .64f, -.48f),
                P(.32f, -.23f, -.38f, -37, -112, -61, .66f, -.46f),
                P(.38f, .07f, .25f, 31, -31, -28, 1.40f, .16f),
                P(.435f, .12f, .52f, 52, 63, 36, 1.28f, .46f),
                P(.49f, -.04f, .39f, 43, 104, 61, .86f, .36f),
                P(.60f, -.16f, .22f, 20, 119, 68, .71f, .27f),
                P(.76f, .10f, .04f, -15, -17, -12, 1.14f, -.08f), P(.91f), P(1));
            clips["LeftAttack"] = Clip(tuning, "LeftAttack", 1.06f, false,
                P(0), P(.08f, -.18f, -.12f, -14, 48, 25, .70f, .20f),
                P(.19f, .15f, -.23f, -27, 92, 54, 1.15f, .44f),
                P(.25f, .09f, -.24f, -24, 92, 54, 1.09f, .44f),
                P(.34f, -.28f, -.39f, -46, 129, 69, .62f, .54f),
                P(.395f, -.24f, -.35f, -40, 129, 69, .65f, .51f),
                P(.43f, .05f, .22f, 28, 42, 30, 1.39f, -.15f),
                P(.485f, .11f, .56f, 58, -78, -47, 1.31f, -.49f),
                P(.54f, -.09f, .40f, 42, -128, -66, .78f, -.36f),
                P(.64f, -.11f, .19f, 24, -140, -56, .76f, -.30f),
                P(.73f, .14f, .04f, -21, 25, 18, 1.19f, .11f), P(.88f), P(1));
            clips["AirAttack"] = Clip(tuning, "AirAttack", 1.25f, false,
                P(0), P(.10f, -.35f, -.13f, -38, roll:-12, stretch:.60f),
                P(.16f, -.35f, -.17f, -42, roll:-14, stretch:.60f),
                P(.26f, 2.04f, -.14f, -53, roll:-20, stretch:1.43f),
                P(.39f, 2.6f, -.10f, -35, roll:-17, stretch:1.17f),
                P(.51f, 2.6f, -.08f, -28, roll:-14, stretch:1.10f),
                P(.58f, 2.425f, .02f, 24, roll:8, stretch:1.31f),
                P(.64f, 1.05f, .29f, 69, roll:11, stretch:1.43f),
                P(.68f, .05f, .48f, 80, roll:10, stretch:.67f),
                P(.72f, -.17f, .37f, 62, roll:5, stretch:.61f),
                P(.79f, -.08f, .19f, 38, stretch:.77f),
                P(.87f, .19f, .02f, -19, stretch:1.17f), P(.96f), P(1));
            clips["HeavyAttack"] = Clip(tuning, "HeavyAttack", 1.85f, false,
                P(0), P(.09f, -.35f, -.06f, -36, roll:-8, stretch:.60f),
                P(.16f, -.35f, -.10f, -40, roll:-9, stretch:.60f),
                P(.27f, 2.1f, pitch:-19, yaw:180, roll:19, stretch:1.44f),
                P(.39f, 3.03f, pitch:17, yaw:1000, roll:24, stretch:1.20f),
                P(.48f, 3.15f, pitch:13, yaw:1440, roll:7, stretch:1.07f),
                P(.59f, 3.15f, pitch:13, yaw:1440, roll:7, stretch:1.07f),
                P(.65f, 2.96f, pitch:38, yaw:1440, stretch:1.26f),
                P(.69f, 1.54f, pitch:25, yaw:1440, stretch:1.32f),
                P(.72f, .10f, pitch:42, yaw:1440, stretch:.72f),
                P(.76f, .06f, pitch:38, yaw:1440, stretch:.76f),
                P(.84f, -.02f, pitch:18, yaw:1440, stretch:.87f),
                P(.90f, .12f, pitch:-8, yaw:1440, stretch:1.12f), P(1, yaw:1440));

            // Accelerating yaw builds the threat before three distinct impact beats.
            clips["TornadoAttack"] = Clip(tuning, "TornadoAttack", 1.85f, false,
                P(0), P(.08f, -.26f, -.10f, -24, -25, -28, .64f),
                P(.18f, .10f, 0, 32, 55, -41, 1.24f),
                P(.27f, .17f, .04f, 52, 190, -44, 1.34f),
                P(.34f, .14f, .06f, 63, 400, -42, 1.40f),
                P(.40f, .08f, .09f, 69, 665, -48, 1.27f),
                P(.46f, .11f, .08f, 57, 960, -39, 1.34f),
                P(.51f, .14f, .10f, 69, 1220, -46, 1.40f),
                P(.57f, .08f, .11f, 65, 1530, -46, 1.28f),
                P(.63f, .10f, .08f, 58, 1840, -40, 1.35f),
                P(.68f, .13f, .10f, 71, 2100, -48, 1.40f),
                P(.74f, .04f, .10f, 67, 2400, -45, 1.26f),
                P(.80f, -.12f, .09f, 31, 2530, -70, .70f, -.48f),
                P(.87f, .07f, 0, -20, 2540, 34, 1.13f, .21f),
                P(.94f, 0, 0, 10, 2520, -12, .96f, -.06f), P(1, yaw:2520));
            // Two physical retreat dashes are performed by AI before this clip starts.
            // Plant and hold the aim after the two retreats, then keep one straight
            // forward silhouette through contact. The skid and turn happen after it.
            clips["BullRush"] = Clip(tuning, "BullRush", 1.20f, false,
                P(0), P(.10f, -.13f, -.06f, 27, stretch:.82f),
                P(.18f, -.20f, -.10f, 41, stretch:.72f),
                P(.31f, -.20f, -.10f, 41, stretch:.72f),
                P(.39f, -.20f, -.10f, 43, stretch:.72f),
                P(.425f, -.22f, -.11f, 46, stretch:.70f),
                P(.46f, .02f, .07f, 65, stretch:1.27f),
                P(.54f, .04f, .10f, 72, roll:2, stretch:1.23f),
                P(.68f, .03f, .10f, 70, roll:-2, stretch:1.20f),
                P(.74f, .02f, .13f, 72, stretch:1.17f),
                P(.80f, -.12f, .24f, 58, roll:12, stretch:.85f),
                P(.855f, -.14f, .15f, 28, yaw:24, roll:17, stretch:.80f),
                P(.92f, .06f, .02f, -8, yaw:-8, roll:-5, stretch:1.10f),
                P(.97f), P(1));
            // Low horizontal sweep has no vertical jump/hang silhouette of HeavyAttack.
            // Raising the visual pivot compensates the tilt; lowering it buries the body.
            clips["SweepAttack"] = Clip(tuning, "SweepAttack", 1.16f, false,
                P(0), P(.12f, .12f, -.04f, 29, -35, -15, .76f),
                P(.29f, .62f, -.09f, 65, -130, -18, .68f, -.17f),
                P(.39f, .75f, -.07f, 82, -150, -12, .65f, -.20f),
                P(.46f, .75f, .04f, 82, -90, -12, .65f, -.07f),
                P(.51f, .75f, .13f, 82, 70, -12, .65f, .17f),
                P(.56f, .75f, .05f, 82, 220, -12, .65f, .20f),
                P(.63f, .65f, 0, 76, 335, -10, .68f, .08f),
                P(.72f, .17f, 0, -23, 360, 13, 1.30f),
                P(.83f, -.04f, pitch:9, yaw:360, roll:-6, stretch:.92f), P(1, yaw:360));
            // Three alternating whips form one continuous animation, with a larger third hit.
            clips["FrenzyAttack"] = Clip(tuning, "FrenzyAttack", 1.42f, false,
                P(0), P(.08f, -.24f, -.23f, -40, -65, -42, .63f, -.23f),
                P(.20f, -.21f, -.28f, -45, -104, -59, .64f, -.35f),
                P(.28f, .07f, .17f, 40, -20, -20, 1.38f, .13f),
                P(.34f, -.07f, .28f, 59, 91, 49, .75f, .35f),
                P(.40f, -.19f, -.14f, -23, 123, 62, .62f, .40f),
                P(.49f, .09f, .20f, 43, 17, 15, 1.40f, -.15f),
                P(.55f, -.07f, .34f, 62, -107, -52, .72f, -.38f),
                P(.61f, -.29f, -.20f, -64, -144, -66, .59f, -.45f),
                P(.66f, -.27f, -.18f, -63, -144, -66, .60f, -.43f),
                P(.70f, .12f, .33f, 56, -21, -13, 1.47f, .19f),
                P(.77f, -.16f, .61f, 81, 137, 67, .64f, .51f),
                P(.84f, -.14f, .32f, 43, 153, 58, .74f, .27f),
                P(.91f, .17f, .02f, -19, -18, -12, 1.23f), P(1));
            // Belly-first contact stays forward-pitched through the flattened miss hold.
            clips["BodySlam"] = Clip(tuning, "BodySlam", 1.65f, false,
                P(0), P(.10f, -.36f, -.08f, -33, roll:-6, stretch:.58f),
                P(.16f, -.36f, -.10f, -39, roll:-9, stretch:.58f),
                P(.27f, 2.75f, -.05f, -38, roll:-16, stretch:1.46f),
                P(.38f, 3.7f, 0, 65, yaw:25, roll:-11, stretch:1.19f),
                P(.50f, 3.7f, 0, 82, yaw:25, roll:-8, stretch:1.08f),
                P(.57f, 3.64f, .02f, 85, yaw:17, roll:-3, stretch:1.10f),
                P(.63f, 2.57f, .10f, 85, yaw:7, stretch:1.43f),
                P(.67f, .75f, .28f, 85, stretch:.62f),
                P(.73f, .73f, .31f, 87, roll:3, stretch:.62f),
                P(.84f, .73f, .25f, 87, roll:4, stretch:.63f),
                P(.89f, .69f, .19f, 81, roll:3, stretch:.67f),
                P(.94f, .28f, 0, 18, stretch:1.36f), P(1));

            clips["DodgeForward"] = Dash(tuning, "DodgeForward", 0, 1);
            clips["DodgeBackward"] = Dash(tuning, "DodgeBackward", 0, -1);
            clips["DodgeLeft"] = Dash(tuning, "DodgeLeft", -1, 0);
            clips["DodgeRight"] = Dash(tuning, "DodgeRight", 1, 0);
            clips["HitReaction"] = Clip(tuning, "HitReaction", .27f, false,
                P(0), P(.14f, .08f, -.17f, -42, roll:18, stretch:1.17f),
                P(.37f, -.14f, -.25f, -57, roll:23, stretch:.69f),
                P(.69f, .12f, -.03f, 17, roll:-9, stretch:1.19f), P(1));
            clips["GuardReaction"] = Clip(tuning, "GuardReaction", .30f, false,
                P(0), P(.15f, -.18f, -.20f, -49, roll:-26, stretch:.64f),
                P(.43f, .18f, -.10f, -24, roll:-11, stretch:1.24f),
                P(.70f, -.05f, 0, 8, roll:6, stretch:.92f), P(1));
            clips["Broken"] = Clip(tuning, "Broken", .65f, true,
                P(0, -.24f, pitch:46, roll:-24, stretch:.72f),
                P(.25f, -.30f, pitch:60, roll:17, stretch:.66f),
                P(.50f, -.19f, pitch:43, roll:28, stretch:.77f),
                P(.75f, -.28f, pitch:58, roll:-18, stretch:.68f),
                P(1, -.24f, pitch:46, roll:-24, stretch:.72f));
            // DeathPose rotates the parent Visual; this brief deformation settles to rest.
            clips["Dead"] = Clip(tuning, "Dead", .4f, false,
                P(0), P(.15f, .12f, pitch:-28, roll:17, stretch:1.18f),
                P(.44f, -.18f, pitch:21, roll:-12, stretch:.62f), P(.78f, -.03f, stretch:.91f), P(1));
            return clips;
        }

        static UnityEngine.AnimationClip Dash(BrainrotCombatTuning tuning, string name, float side, float forward)
            => Clip(tuning, name, .26f, false,
                P(0), P(.08f, -.14f, -.025f * forward, -10 * forward, roll:9 * side, stretch:.76f, x:-.025f * side),
                P(.20f, .04f, .08f * forward, 43 * forward, roll:-43 * side, stretch:1.22f, x:.08f * side),
                P(.46f, .03f, .08f * forward, 48 * forward, roll:-48 * side, stretch:1.18f, x:.08f * side),
                P(.68f, -.06f, .05f * forward, 29 * forward, roll:-29 * side, stretch:.94f, x:.05f * side),
                P(.82f, -.10f, .02f * forward, -7 * forward, roll:7 * side, stretch:.88f, x:.02f * side),
                P(.94f, .02f, pitch:-3 * forward, roll:3 * side, stretch:1.03f), P(1));
    }
}
