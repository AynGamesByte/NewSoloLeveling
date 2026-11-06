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
        [MenuItem("Tools/Combat/Check Dexterity Dodge Distance")]
        public static void RunDodgeDistance()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (EditorApplication.isPlaying || scene.isDirty || scene.path != "Assets/Game/Scenes/ForestTest.unity")
                throw new InvalidOperationException("Open saved ForestTest in Edit Mode.");
            SessionState.SetBool("CombatPrototype.DodgeDistance", true); SessionState.SetBool(Pending, true);
            EditorApplication.EnterPlaymode();
        }

        static IEnumerator DodgeDistanceChecks()
        {
            System.IO.Directory.CreateDirectory("Captures/DodgeDistance");
            var input = Object.FindFirstObjectByType<PlayerController>(); var player = input.GetComponent<CharacterCombat>();
            var scheduler = Object.FindFirstObjectByType<BrainrotSpawner>(); var switcher = player.GetComponent<WeaponSwitcher>();
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var dexterity = typeof(CharacterStats).GetField("dexterity", flags);
            int dexBefore = player.Stats.Dexterity, weaponBefore = switcher.CurrentIndex;
            bool inputBefore = input.enabled, spawnBefore = scheduler.enabled, baseBefore = input.BaseSpeedModeEnabled;
            float maxDistanceBefore = player.Stats.Config.maximumDodgeDistanceMultiplier;
            GameObject wall = null;
            input.enabled = scheduler.enabled = false;
            foreach (var actor in Object.FindObjectsByType<BrainrotEnemy>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.Destroy(actor.gameObject);
            player.Respawn(); yield return .15f;
            try
            {
                Check(switcher.weapons.Length == 8 && switcher.weapons.All(w => Mathf.Abs(w.weapon.dodge.distance - 5.1f) < .001f),
                    "All eight player dodge bases are5.1m, exactly1.5x the previous3.4m");
                var npcWeapon = AssetDatabase.LoadAssetAtPath<WeaponData>("Assets/Game/Configs/Brainrots/BrainrotAttacks.asset");
                Check(npcWeapon.dodge.distance == 1.4f, "NPC dodge distance remains its authored1.4m");
                Check(player.Stats.Config.maximumDodgeDistanceMultiplier == 2, "Editable Dexterity dodge-distance cap is2x");
                switcher.Select(0);
                float radius = player.GetComponent<CharacterController>().radius;
                float[] actualDistance = new float[4], actualTime = new float[4];
                int[] dex = { 10, 60, 110, int.MaxValue };
                for (int tier = 0; tier < dex.Length; tier++)
                {
                    dexterity.SetValue(player.Stats, dex[tier]); player.Respawn();
                    Place(player, new Vector3(5, .04f, 29), Quaternion.identity); yield return null;
                    player.GetComponent<CharacterController>().Move(Vector3.down * .15f);
                    float expected = tier == 0 ? 5.1f : tier == 1 ? 7.65f : 10.2f;
                    Check(Mathf.Abs(player.EffectiveDodgeDistance - expected) < .001f, "DEX" + dex[tier] + " resolves dodge distance" + expected);
                    Vector3 before = player.transform.position; float started = Time.time;
                    Check(player.TryDodge(Vector3.forward), "Actual dodge starts atDEX" + dex[tier]);
                    bool captured = false;
                    while (player.IsDodging)
                    {
                        if (tier == 2 && !captured && player.DodgeNormalizedTime > .25f)
                        { ScreenCapture.CaptureScreenshot("Captures/DodgeDistance/Maximum_Dash.png"); captured = true; }
                        yield return null;
                    }
                    actualDistance[tier] = Vector3.Dot(player.transform.position - before, Vector3.forward);
                    actualTime[tier] = Time.time - started;
                    Check(Mathf.Abs(actualDistance[tier] - expected) < .1f,
                        "MeasuredDEX" + dex[tier] + " travels" + actualDistance[tier] + "m within0.1m of" + expected);
                }
                Check(actualTime[2] < actualTime[0] * .85f && Mathf.Abs(actualDistance[2] - actualDistance[0] * 2) < .1f,
                    "Maximum Dexterity keeps the existing faster timing while doubling the new base distance");
                dexterity.SetValue(player.Stats, 0);
                Check(player.Stats.DodgeDistanceMultiplier == 1, "Dexterity below the starting attribute cannot shrink base dodge distance");
                dexterity.SetValue(player.Stats, 110); player.Stats.Config.maximumDodgeDistanceMultiplier = 99;
                Check(player.Stats.DodgeDistanceMultiplier == 2, "Runtime also enforces2x even for an out-of-range config value");
                player.Stats.Config.maximumDodgeDistanceMultiplier = maxDistanceBefore;
                float distance = player.EffectiveDodgeDistance;
                input.ToggleBaseSpeedMode();
                Check(player.EffectiveDodgeDistance == distance, "T base-running mode does not reduce the upgraded dodge distance");
                input.ToggleBaseSpeedMode();

                var directions = new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right };
                foreach (var direction in directions)
                {
                    player.Respawn(); Place(player, new Vector3(5, .04f, 29), Quaternion.identity); yield return null;
                    player.GetComponent<CharacterController>().Move(Vector3.down * .15f);
                    Vector3 before = player.transform.position; Check(player.TryDodge(direction), "Directional maximum dodge starts" + direction);
                    while (player.IsDodging) yield return null;
                    Check(Mathf.Abs(Vector3.Dot(player.transform.position - before, direction) - 10.2f) < .1f,
                        "Maximum distance is preserved in direction" + direction);
                }
                for (int weapon = 0; weapon < switcher.weapons.Length; weapon++)
                {
                    player.Respawn(); Check(switcher.Select(weapon), "Select distance-test weapon" + weapon);
                    Place(player, new Vector3(5, .04f, 29), Quaternion.identity); yield return null;
                    player.GetComponent<CharacterController>().Move(Vector3.down * .15f);
                    float invulnerableStart = player.weapon.dodge.invulnerableStart, invulnerableEnd = player.weapon.dodge.invulnerableEnd;
                    Vector3 before = player.transform.position; Check(player.TryDodge(Vector3.forward), "Weapon dodge starts" + weapon);
                    bool windowMatches = true;
                    while (player.IsDodging)
                    {
                        float t = player.DodgeNormalizedTime;
                        windowMatches &= player.IsDodgeInvulnerable == (t >= invulnerableStart && t <= invulnerableEnd);
                        yield return null;
                    }
                    Check(Mathf.Abs(player.transform.position.z - before.z - 10.2f) < .1f && windowMatches,
                        "Weapon" + weapon + " travels10.2m with its original normalized invulnerability window");
                }

                // Distance is captured once, so a mid-dash stat change affects only the next dash.
                player.Respawn(); Place(player, new Vector3(5, .04f, 29), Quaternion.identity); yield return null;
                player.GetComponent<CharacterController>().Move(Vector3.down * .15f);
                dexterity.SetValue(player.Stats, 10); Vector3 origin = player.transform.position;
                Check(player.TryDodge(Vector3.forward), "Mid-dash stat-change fixture starts"); dexterity.SetValue(player.Stats, 110);
                while (player.IsDodging) yield return null;
                Check(Mathf.Abs(player.transform.position.z - origin.z - 5.1f) < .1f, "An in-progress dodge keeps its captured distance");

                wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.layer = 10;
                wall.transform.position = new Vector3(5, 1.5f, 32); wall.transform.localScale = new Vector3(5, 3, .4f);
                player.Respawn(); Place(player, new Vector3(5, .04f, 29), Quaternion.identity); yield return null;
                player.GetComponent<CharacterController>().Move(Vector3.down * .15f);
                Check(player.TryDodge(Vector3.forward), "Maximum-distance collision probe starts");
                while (player.IsDodging) yield return null;
                Check(player.transform.position.z < 32 - .2f - radius + .05f && player.transform.position.z > 30,
                    "The longer faster dodge still stops at a wall instead of tunneling through it");
            }
            finally
            {
                if (wall) Object.Destroy(wall);
                player.Stats.Config.maximumDodgeDistanceMultiplier = maxDistanceBefore;
                dexterity.SetValue(player.Stats, dexBefore); player.Respawn(); switcher.Select(weaponBefore);
                if (input.BaseSpeedModeEnabled != baseBefore) input.ToggleBaseSpeedMode();
                input.enabled = inputBefore; scheduler.enabled = spawnBefore;
            }
        }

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
                Check(dodgeTimes[1] < dodgeTimes[0] * .8f && Mathf.Abs(dodgeTravel[1] - dodgeTravel[0] * 2) < .12f,
                    "Dexterity shortens dodge duration while doubling its upgraded base distance");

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
