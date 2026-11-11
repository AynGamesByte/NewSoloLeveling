using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static partial class BrainrotBattlegroundChecks
    {
        [MenuItem("Tools/Brainrots/Check Parry Reliability")]
        public static void RunParryAudit() => RunParryAudit("Review");

        public static void RunParryAudit(string label)
        {
            SessionState.SetBool(Pending + ".ParryAudit", true);
            SessionState.SetString(Pending + ".ParryLabel", label);
            Run();
        }

        static IEnumerator ParryAudit()
        {
            foreach (var actor in Object.FindObjectsByType<CharacterCombat>(FindObjectsSortMode.None))
                if (!actor.GetComponent<PlayerController>()) actor.gameObject.SetActive(false);
            player = Object.FindFirstObjectByType<PlayerController>().GetComponent<CharacterCombat>();
            foreach (var feedback in Object.FindObjectsByType<CombatFeedback>(FindObjectsSortMode.None))
            { feedback.hitStopScale = 0; feedback.cameraImpactScale = 0; }
            player.GetComponent<CombatFeelTarget>().enabled = false;
            floor = GameObject.CreatePrimitive(PrimitiveType.Cube); temporary.Add(floor); floor.layer = 10;
            floor.transform.position = new Vector3(0, -.5f, 1000); floor.transform.localScale = new Vector3(120, 1, 120);
            ResetPlayer(); yield return .1f;
            report.AppendLine("Actual Pipi Kiwi; isolated idle defender; press 120ms after the commitment cue (60ms for Heavy).");

            // A calm held block, release and a deliberate fresh press. The previous
            // press's cooldown is over; no attacking/dodging/stagger obscures eligibility.
            player.SetGuard(true); yield return player.deflectCooldown + .1f;
            player.SetGuard(false); yield return .08f;
            player.SetGuard(true);
            Check(player.DeflectReady, "A fresh press 80ms after releasing a settled guard can parry");
            player.SetGuard(false);

            var probe = Spawn(new Vector3(0, .06f, 1001.5f));
            probe.GetComponent<CombatFeelTarget>().enabled = false;
            ResetPlayer(); player.SetGuard(true);
            float closes = Time.time + player.deflectWindow;
            while (Time.time <= closes) yield return null;
            Check(player.ReceiveHit(probe.Combat, probe.Combat.weapon.light, player.AimPoint) == HitResult.Deflected,
                "Contact sampled across the closing frame preserves a timed parry");

            ResetPlayer(); player.SetGuard(true);
            player.ReceiveHit(probe.Combat, probe.Combat.weapon.light, player.AimPoint);
            player.SetGuard(false); yield return .13f; player.SetGuard(true);
            Check(player.DeflectReady, "A successful parry permits a fresh follow-up after its recovery");

            ResetPlayer(); player.SetGuard(true); player.SetGuard(false); player.SetGuard(true);
            Check(!player.DeflectReady, "Empty rapid presses retain the anti-spam cooldown");
            yield return player.deflectCooldown + .1f; player.SetGuard(true);
            Check(!player.DeflectReady && player.IsGuarding, "Holding guard never automatically rearms parrying");
            Check(player.ReceiveHit(probe.Combat, probe.Combat.weapon.light, player.AimPoint) == HitResult.Blocked,
                "An expired timed guard remains a normal held block");
            Remove(probe);

            var committed = typeof(BrainrotTelegraph).GetField("commitmentCue", BindingFlags.Instance | BindingFlags.NonPublic);
            foreach (int variant in new[] { 0, 1, 2, 3, -2, 4, 5, 6, 7, 8 })
            {
                ResetPlayer();
                float distance = variant == 3 || variant == 5 || variant == 8 ? 3 : 1.5f;
                var ai = Spawn(new Vector3(0, .06f, 1000 + distance));
                ai.GetComponent<CombatFeelTarget>().enabled = false;
                if (variant == 5)
                {
                    ai.enabled = true; yield return .03f; SetAi(ai, "nextAttack", Time.time + 100);
                    System.Array.Clear((float[])typeof(BrainrotEnemy).GetField("cooldownUntil", PrivateInstance).GetValue(ai), 0, 10);
                }
                bool started = variant == 5 ? ai.TryBeginBullRush() : variant == -2 ? ai.Combat.TryAttack(true) : ai.Combat.TryAttackVariant(variant);
                Check(started, "Starts idle-defender parry case " + variant);
                var telegraph = ai.GetComponent<BrainrotTelegraph>();
                float cueAt = -1, pressedAt = -1, limit = Time.time + 5;
                while (Time.time < limit && ai.Combat.hitDetection.ContactCount == 0)
                {
                    if (cueAt < 0 && (bool)committed.GetValue(telegraph)) cueAt = Time.time;
                    if (cueAt >= 0 && pressedAt < 0 && Time.time >= cueAt + (variant == -2 ? .06f : .12f))
                    { pressedAt = Time.time; player.SetGuard(true); }
                    yield return null;
                }
                bool parried = pressedAt >= 0 && player.LastDeflectTime >= pressedAt;
                report.AppendLine("variant=" + variant + ", cue-to-contact=" + (Time.time - cueAt).ToString("F3")
                    + ", press-to-contact=" + (Time.time - pressedAt).ToString("F3")
                    + ", normalized=" + ai.Combat.AttackNormalizedTime.ToString("F3") + ", result=" + player.LastResult);
                Check(ai.Combat.hitDetection.ContactCount > 0 && parried && Mathf.Approximately(player.Health.Current, player.Health.maximum),
                    "Responding to the commitment cue parries single attack " + variant);
                Directory.CreateDirectory("Library/ParryReliability");
                File.WriteAllText(activeReport + ".progress", report.ToString());
                Remove(ai); player.SetGuard(false); yield return .1f;
            }
        }
    }
}
