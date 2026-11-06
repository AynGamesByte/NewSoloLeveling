using System;
using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static partial class CombatPlayModeChecks
    {
        [MenuItem("Tools/Combat/Check Extended Weapon Reach")]
        public static void RunWeaponReach()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (EditorApplication.isPlaying || scene.isDirty || scene.path != "Assets/Game/Scenes/ForestTest.unity")
                throw new InvalidOperationException("Open clean ForestTest in Edit Mode.");
            SessionState.SetBool("CombatPrototype.WeaponReach", true); SessionState.SetBool(Pending, true);
            EditorApplication.EnterPlaymode();
        }
        static IEnumerator WeaponReachChecks()
        {
            System.IO.Directory.CreateDirectory("Captures/WeaponReach");
            var input = Object.FindFirstObjectByType<PlayerController>(); var player = input.GetComponent<CharacterCombat>();
            var spawner = Object.FindFirstObjectByType<BrainrotSpawner>(); var switcher = player.GetComponent<WeaponSwitcher>();
            var detection = player.hitDetection;
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var str = typeof(CharacterStats).GetField("strength", flags); var dex = typeof(CharacterStats).GetField("dexterity", flags);
            int strBefore = player.Stats.Strength, dexBefore = player.Stats.Dexterity, weaponBefore = switcher.CurrentIndex;
            bool inputBefore = input.enabled, spawnBefore = spawner.enabled;
            float extensionBefore = detection.tipExtension;
            BrainrotEnemy actor = null; GameObject markers = null, wall = null;
            Transform oldBase = null, oldTip = null, oldSecondBase = null, oldSecondTip = null;
            input.enabled = spawner.enabled = false;
            foreach (var old in Object.FindObjectsByType<BrainrotEnemy>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.Destroy(old.gameObject);
            player.Respawn(); str.SetValue(player.Stats, 110); dex.SetValue(player.Stats, 110);
            Place(player, new Vector3(5, .04f, 29), Quaternion.identity); yield return .15f;
            try
            {
                Check(detection.tipExtension == 2.5f, "Player adds2.5m past the weapon tip");
                actor = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(BrainrotContentSetup.Prefabs + "/Common/Pipi Kiwi.prefab")).GetComponent<BrainrotEnemy>();
                actor.enabled = false; actor.ApplyLevel(1); actor.Combat.Health.SetMaximum(10000, true);
                var enemy = actor.Combat; var recoil = actor.GetComponent<BrainrotKnockback>();
                Check(enemy.hitDetection.tipExtension == 0, "NPC weapon reach is unchanged");
                Place(enemy, new Vector3(5, .06f, 30.7f), Quaternion.Euler(0, 180, 0));
                float initial = enemy.transform.position.z;
                enemy.ReceiveHit(player, new AttackDefinition { healthDamage = 1, postureDamage = 0 }, enemy.AimPoint);
                while (recoil.IsActive) yield return null;
                Vector3 pushedPosition = enemy.transform.position;
                Check(pushedPosition.z - initial > 1.7f, "Target reaches the actual stronger knockback distance before reach checks");
                recoil.enabled = false;
                for (int weapon = 0; weapon < switcher.weapons.Length; weapon++)
                {
                    player.Respawn(); Check(switcher.Select(weapon), "Select extended-reach weapon " + weapon);
                    float thickness = detection.ContactRadius;
                    Vector3 start = detection.bladeBase.position, tip = detection.bladeTip.position;
                    detection.ExtendedBox(start, tip, out var center, out var half, out var rotation);
                    Vector3 span = Quaternion.Inverse(rotation) * (tip - start);
                    Check(Mathf.Abs(center.y - (start.y + tip.y) * .5f) < .00001f
                        && Mathf.Abs(half.x - (Mathf.Abs(span.x) * .5f + thickness)) < .00001f
                        && Mathf.Abs(half.y - (Mathf.Abs(tip.y - start.y) * .5f + thickness)) < .00001f
                        && Mathf.Abs(half.z * 2 - Mathf.Abs(span.z) - thickness * 2 - 2.5f) < .001f,
                        "Extension preserves height and contact thickness " + weapon);
                    if (detection.secondaryBase && detection.secondaryTip)
                    {
                        Vector3 a = detection.secondaryBase.position, b = detection.secondaryTip.position;
                        detection.ExtendedBox(a, b, out var secondaryCenter, out var secondaryHalf, out var secondaryRotation);
                        Vector3 secondarySpan = Quaternion.Inverse(secondaryRotation) * (b - a);
                        Check(Mathf.Abs(secondaryCenter.y - (a.y + b.y) * .5f) < .00001f
                            && Mathf.Abs(secondaryHalf.z * 2 - Mathf.Abs(secondarySpan.z) - thickness * 2 - 2.5f) < .001f,
                            "Second hand receives the same length-only extension " + weapon);
                    }
                    for (int variant = 0; variant <= player.weapon.LightAttackCount; variant++)
                    {
                        player.Respawn(); enemy.Respawn();
                        Place(player, new Vector3(5, .04f, 29), Quaternion.identity);
                        Place(enemy, pushedPosition, Quaternion.Euler(0, 180, 0)); yield return .08f;
                        float hp = enemy.Health.Current;
                        bool heavy = variant == player.weapon.LightAttackCount;
                        Check(heavy ? player.TryAttack(true) : player.TryAttackVariant(variant), "Reach attack starts " + weapon + "/" + variant);
                        bool windupDamage = false;
                        float closest = float.PositiveInfinity; string contactPose = "";
                        while (player.IsAttacking)
                        {
                            if (player.AttackNormalizedTime < player.CurrentAttack.activeStart - .03f && enemy.Health.Current < hp) windupDamage = true;
                            if (player.Phase == AttackPhase.Active)
                            {
                                Vector3 a = detection.bladeBase.position, b = detection.bladeTip.position;
                                detection.ExtendedBox(a, b, out var c, out var h, out var q);
                                Vector3 local = Quaternion.Inverse(q) * (enemy.GetComponent<CharacterController>().bounds.center - c);
                                local = new Vector3(Mathf.Clamp(local.x, -h.x, h.x), Mathf.Clamp(local.y, -h.y, h.y), Mathf.Clamp(local.z, -h.z, h.z));
                                Vector3 point = c + q * local;
                                Vector3 contact = enemy.GetComponent<CharacterController>().ClosestPoint(point);
                                float gap = Vector3.Distance(point, contact);
                                if (gap < closest)
                                {
                                    closest = gap; bool blocked = Physics.Linecast(a, contact, out var obstruction, detection.environmentMask, QueryTriggerInteraction.Ignore);
                                    contactPose = "t=" + player.AttackNormalizedTime + " base=" + a + " tip=" + b + " half=" + h + " blocked=" + blocked
                                        + (blocked ? " by=" + obstruction.collider.name : "");
                                }
                            }
                            yield return null;
                        }
                        Check(enemy.Health.Current < hp && !windupDamage, "Actual contact after knockback without windup damage " + weapon + "/" + variant
                            + " (gap=" + closest + ", " + contactPose + ")");
                    }
                }

                player.Respawn(); enemy.Respawn(); switcher.Select(0); recoil.enabled = true;
                Place(player, new Vector3(5, .04f, 29), Quaternion.identity); Place(enemy, new Vector3(5, .06f, 30.7f), Quaternion.Euler(0, 180, 0)); yield return .1f;
                float priorHp = enemy.Health.Current; int hits = 0; bool buffered = false, captured = false; float until = Time.time + 4;
                player.TryAttack(false); uint firstSequence = player.AttackSequence;
                while (player.IsAttacking && Time.time < until)
                {
                    if (enemy.Health.Current < priorHp) { hits++; priorHp = enemy.Health.Current; }
                    if (!buffered && player.AttackSequence == firstSequence && player.AttackNormalizedTime >= player.CurrentAttack.comboInputFrom)
                    { player.TryAttack(false); buffered = true; }
                    if (!captured && hits >= 2) { ScreenCapture.CaptureScreenshot("Captures/WeaponReach/Extended_Followup.png"); captured = true; }
                    yield return null;
                }
                Check(hits >= 2 && player.AttackSequence > firstSequence, "A real buffered combo reaches the enemy after its first-hit knockback");
                player.Respawn(); recoil.enabled = false; enemy.Respawn(); switcher.Select(0); yield return .1f;

                // Controlled low blade probes distinguish length from a wider/taller assist volume.
                oldBase = detection.bladeBase; oldTip = detection.bladeTip;
                oldSecondBase = detection.secondaryBase; oldSecondTip = detection.secondaryTip;
                markers = new GameObject("Temporary length-only contact markers");
                detection.bladeBase = new GameObject("Start").transform; detection.bladeBase.SetParent(markers.transform);
                detection.bladeTip = new GameObject("End").transform; detection.bladeTip.SetParent(markers.transform);
                detection.secondaryBase = detection.secondaryTip = null;
                detection.bladeBase.position = new Vector3(5, .6f, 29.3f); detection.bladeTip.position = new Vector3(5, .6f, 30);
                Action<Vector3> probe = position =>
                {
                    player.Respawn(); enemy.Respawn(); Place(player, new Vector3(5, .04f, 29), Quaternion.identity);
                    Place(enemy, position, Quaternion.Euler(0, 180, 0)); player.TryAttack(false); detection.Sample(player, true);
                };
                detection.tipExtension = 0; probe(new Vector3(5, .06f, 32));
                Check(enemy.Health.Current == enemy.Health.maximum, "Original short segment misses the distant probe"); player.SetGuard(true);
                detection.tipExtension = 2.5f; probe(new Vector3(5, .06f, 32));
                Check(enemy.Health.Current < enemy.Health.maximum, "Only the extended segment reaches the distant probe"); player.SetGuard(true);
                float side = detection.ContactRadius + actor.GetComponent<CharacterController>().radius + .2f;
                probe(new Vector3(5 + side, .06f, 32));
                Check(enemy.Health.Current == enemy.Health.maximum, "A target outside the original width still misses"); player.SetGuard(true);
                probe(new Vector3(5, .6f + detection.ContactRadius + .2f, 32));
                Check(enemy.Health.Current == enemy.Health.maximum, "A target above the original vertical span still misses"); player.SetGuard(true);
                probe(new Vector3(5, .06f, 29 + 1 + 2.5f + detection.ContactRadius + actor.GetComponent<CharacterController>().radius + .3f));
                Check(enemy.Health.Current == enemy.Health.maximum, "A target beyond the new tip still misses"); player.SetGuard(true);
                wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.layer = 10;
                wall.transform.position = new Vector3(5, .55f, 30.8f); wall.transform.localScale = new Vector3(4, .8f, .2f); Physics.SyncTransforms();
                probe(new Vector3(5, .06f, 32));
                Check(!detection.Obstructed(player, enemy) && enemy.Health.Current == enemy.Health.maximum,
                    "The extended blade stops at a low obstacle even when head-height sightline is clear"); player.SetGuard(true);
            }
            finally
            {
                if (oldBase)
                { detection.bladeBase = oldBase; detection.bladeTip = oldTip; detection.secondaryBase = oldSecondBase; detection.secondaryTip = oldSecondTip; }
                if (actor) Object.Destroy(actor.gameObject); if (markers) Object.Destroy(markers); if (wall) Object.Destroy(wall);
                detection.tipExtension = extensionBefore; str.SetValue(player.Stats, strBefore); dex.SetValue(player.Stats, dexBefore);
                player.Respawn(); switcher.Select(weaponBefore); input.enabled = inputBefore; spawner.enabled = spawnBefore;
            }
            yield return .1f;
        }
    }
}
