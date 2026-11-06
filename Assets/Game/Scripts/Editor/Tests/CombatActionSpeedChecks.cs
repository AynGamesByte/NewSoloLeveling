using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static partial class CombatPlayModeChecks
    {
        [MenuItem("Tools/Combat/Check Dexterity Action Speed")]
        public static void RunActionSpeed()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (EditorApplication.isPlaying || scene.isDirty || scene.path != "Assets/Game/Scenes/ForestTest.unity")
                throw new InvalidOperationException("Open clean ForestTest in Edit Mode.");
            SessionState.SetBool("CombatPrototype.ActionSpeed", true); SessionState.SetBool(Pending, true);
            EditorApplication.EnterPlaymode();
        }

        static IEnumerator ActionSpeedChecks()
        {
            var input = Object.FindFirstObjectByType<PlayerController>(); var player = input.GetComponent<CharacterCombat>();
            var scheduler = Object.FindFirstObjectByType<BrainrotSpawner>(); var switcher = player.GetComponent<WeaponSwitcher>();
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var dexterity = typeof(CharacterStats).GetField("dexterity", flags); var strength = typeof(CharacterStats).GetField("strength", flags);
            var move = typeof(PlayerController).GetMethod("Move", flags); var late = typeof(PlayerController).GetMethod("LateUpdate", flags);
            int dexBefore = player.Stats.Dexterity, strBefore = player.Stats.Strength, weaponBefore = switcher.CurrentIndex;
            bool inputBefore = input.enabled, spawnBefore = scheduler.enabled;
            BrainrotEnemy target = null;
            input.enabled = scheduler.enabled = false;
            foreach (var actor in Object.FindObjectsByType<BrainrotEnemy>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.Destroy(actor.gameObject);
            player.Respawn(); yield return .15f;
            try
            {
                Check(input.runSpeed == 7.2f && input.maximumRunSpeed == 25, "Authored base run7.2 and maximum25 are applied");
                Check(switcher.weapons.All(w => w.weapon.dexterityDamageScaling == 0), "Player weapons separate Strength damage from Dexterity speed");
                float baseDamage = 0;
                int[] values = { 10, 60, 110, int.MaxValue };
                float[] runs = { 7.2f, 16.1f, 25, 25 };
                for (int i = 0; i < values.Length; i++)
                {
                    dexterity.SetValue(player.Stats, values[i]);
                    if (i == 0) baseDamage = player.WeaponDamageMultiplier;
                    Check(Mathf.Abs(input.EffectiveRunSpeed - runs[i]) < .01f, "Run speed follows capped Dexterity at " + values[i]);
                    Check(player.Stats.AttackSpeedMultiplier >= 1 && player.Stats.AttackSpeedMultiplier <= 2.15f
                        && player.Stats.DodgeSpeedMultiplier <= 1.5f && player.WeaponDamageMultiplier == baseDamage,
                        "Action caps stay bounded without adding damage at " + values[i]);
                }
                dexterity.SetValue(player.Stats, 110);
                Place(player, new Vector3(5, .04f, 29), Quaternion.identity); yield return null;
                move.Invoke(input, new object[] { Vector3.forward, true }); late.Invoke(input, null);
                Check(input.ActualPlanarVelocity.z > 24, "CharacterController actually runs at the maximum speed");
                yield return null;
                Vector3 before = player.transform.position;
                move.Invoke(input, new object[] { Vector3.back, true }); late.Invoke(input, null);
                Check(player.transform.position.z < before.z && input.ActualPlanarVelocity.z < -24, "Direction reverses immediately at maximum speed");
                yield return null;
                move.Invoke(input, new object[] { Vector3.zero, true }); late.Invoke(input, null);
                Check(input.ActualPlanarVelocity.sqrMagnitude < .001f, "Releasing movement stops immediately at maximum speed");
                yield return null;
                move.Invoke(input, new object[] { Vector3.forward, true }); late.Invoke(input, null);
                Check(player.TryAttack(false), "Running attack starts immediately");
                before = player.transform.position;
                move.Invoke(input, new object[] { Vector3.forward, true });
                float entrySpeed = (player.transform.position.z - before.z) / Mathf.Max(.0001f, Time.deltaTime);
                Check(entrySpeed > 20, "First attack movement sample preserves running pace instead of dropping to walk8percent");
                before = player.transform.position;
                move.Invoke(input, new object[] { Vector3.zero, true });
                Check(Vector3.Distance(before, player.transform.position) < .02f, "Attack entry retains no old direction after input release");
                player.SetGuard(true);
                Check(!player.IsAttacking && player.IsGuarding, "Guard still cancels a fast attack immediately");
                player.SetGuard(false); player.Respawn();

                float[] heights = new float[2], airTimes = new float[2], dodgeTimes = new float[2], dodgeTravel = new float[2];
                for (int variant = 0; variant < 2; variant++)
                {
                    dexterity.SetValue(player.Stats, variant == 0 ? 10 : 110);
                    Place(player, new Vector3(5, .04f, 29), Quaternion.identity); yield return null;
                    move.Invoke(input, new object[] { Vector3.zero, true });
                    input.RequestJump(); float started = Time.time, ground = player.transform.position.y;
                    move.Invoke(input, new object[] { Vector3.zero, true });
                    do
                    {
                        heights[variant] = Mathf.Max(heights[variant], player.transform.position.y - ground);
                        yield return null;
                        move.Invoke(input, new object[] { Vector3.zero, true });
                    } while ((!input.Grounded || input.VerticalSpeed > 0) && Time.time - started < 3);
                    airTimes[variant] = Time.time - started;
                    Check(input.Grounded && heights[variant] > .9f && player.transform.position.y > -.1f,
                        "Jump returns above the floor at Dexterity tier " + variant);
                    player.Respawn(); Place(player, new Vector3(5, .04f, 29), Quaternion.identity); yield return null;
                    move.Invoke(input, new object[] { Vector3.zero, true });
                    // The disabled input fixture does not apply gravity every frame after teleport.
                    player.GetComponent<CharacterController>().Move(Vector3.down * .15f);
                    before = player.transform.position; started = Time.time;
                    Check(player.TryDodge(Vector3.forward), "Dodge starts at Dexterity tier " + variant);
                    while (player.IsDodging) yield return null;
                    dodgeTimes[variant] = Time.time - started;
                    dodgeTravel[variant] = Vector3.Distance(before, player.transform.position);
                }
                Check(airTimes[1] < airTimes[0] * .9f && Mathf.Abs(heights[1] - heights[0]) < .2f,
                    "Dexterity shortens jump time while keeping the same height");
                Check(dodgeTimes[1] < dodgeTimes[0] * .8f && Mathf.Abs(dodgeTravel[1] - dodgeTravel[0]) < .12f,
                    "Dexterity shortens dodge duration while keeping its distance");

                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BrainrotContentSetup.Prefabs + "/Common/Pipi Kiwi.prefab");
                target = Object.Instantiate(prefab).GetComponent<BrainrotEnemy>(); target.enabled = false;
                target.GetComponent<BrainrotKnockback>().enabled = false; target.ApplyLevel(100);
                dexterity.SetValue(player.Stats, 10); strength.SetValue(player.Stats, 110);
                player.Respawn(); target.Combat.Respawn(); switcher.Select(0);
                Place(player, new Vector3(5, .04f, 29), Quaternion.identity);
                Place(target.Combat, new Vector3(5, .06f, 30.7f), Quaternion.Euler(0, 180, 0)); yield return .1f;
                float baseHp = target.Combat.Health.Current, baseStarted = Time.time, firstBaseContact = 0;
                player.TryAttack(false);
                while (player.IsAttacking)
                {
                    if (firstBaseContact == 0 && target.Combat.Health.Current < baseHp) firstBaseContact = Time.time - baseStarted;
                    yield return null;
                }
                Check(firstBaseContact > 0 && firstBaseContact < .3f, "Base first attack reaches actual contact quickly (seconds=" + firstBaseContact + ")");
                dexterity.SetValue(player.Stats, 110); strength.SetValue(player.Stats, 110);
                for (int i = 0; i < switcher.weapons.Length; i++)
                {
                    player.Respawn(); target.Combat.Respawn(); Check(switcher.Select(i), "Select speed-test weapon " + i);
                    Place(player, new Vector3(5, .04f, 29), Quaternion.identity);
                    Place(target.Combat, new Vector3(5, .06f, 30.7f), Quaternion.Euler(0, 180, 0)); yield return .1f;
                    float hp = target.Combat.Health.Current;
                    float started = Time.time, firstContact = 0;
                    Check(player.TryAttack(false), "Maximum-speed actual attack starts " + i);
                    while (player.IsAttacking)
                    {
                        if (firstContact == 0 && target.Combat.Health.Current < hp) firstContact = Time.time - started;
                        yield return null;
                    }
                    Check(target.Combat.Health.Current < hp, "Maximum-speed actual contact is sampled " + i);
                    if (i == 0) Check(firstContact > 0 && firstContact < firstBaseContact * .85f + .02f,
                        "Dexterity accelerates measured first contact (seconds=" + firstContact + ")");
                }
                Check(target.Combat.EffectiveAttackSpeed == target.Combat.weapon.baseAttackSpeed * target.Combat.weapon.StrengthSpeed(target.Combat.Strength),
                    "Enemy attack speed does not inherit the player's Dexterity");
            }
            finally
            {
                if (target) Object.Destroy(target.gameObject);
                dexterity.SetValue(player.Stats, dexBefore); strength.SetValue(player.Stats, strBefore);
                player.Respawn(); switcher.Select(weaponBefore); input.enabled = inputBefore; scheduler.enabled = spawnBefore;
            }
            yield return .1f;
        }
    }
}
