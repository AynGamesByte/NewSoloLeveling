using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static partial class CombatPlayModeChecks
    {
        [MenuItem("Tools/Combat/Check Hybrid Zone Progression")]
        public static void RunHybridZones()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (EditorApplication.isPlaying || scene.isDirty || scene.path != "Assets/Game/Scenes/ForestTest.unity")
                throw new InvalidOperationException("Open clean ForestTest in Edit Mode.");
            SessionState.SetBool("CombatPrototype.Hybrid", true); SessionState.SetBool(Pending, true);
            EditorApplication.EnterPlaymode();
        }
        static void GainHybridTestLevel(CharacterProgression progression, int target)
        {
            long cost = -progression.Experience;
            var config = progression.GetComponent<CharacterStats>().Config;
            if (!config) throw new InvalidOperationException("Expected the player's progression configuration.");
            for (int level = progression.Level; level < target; level++) cost += config.ExperienceForLevel(level);
            if (cost > 0) progression.AddExperience((int)cost);
        }
        static IEnumerator HybridZoneChecks()
        {
            Directory.CreateDirectory("Captures/HybridZones");
            var input = Object.FindFirstObjectByType<PlayerController>(); var player = input.GetComponent<CharacterCombat>();
            var spawner = Object.FindFirstObjectByType<BrainrotSpawner>(); var ui = Object.FindFirstObjectByType<CombatUI>();
            var switcher = player.GetComponent<WeaponSwitcher>(); var progression = player.Progression;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BrainrotContentSetup.Prefabs + "/Common/Pipi Kiwi.prefab");
            var created = new List<BrainrotEnemy>(); GameObject target = null;
            bool inputBefore = input.enabled, spawnBefore = spawner.enabled, readoutBefore = ui.selectNearbyEnemy;
            var activationBefore = spawner.zones.Select(z => z.spawnActivationDistance).ToArray();
            foreach (var z in spawner.zones) z.spawnActivationDistance = 0; // This suite explicitly fills all bands.
            int weaponBefore = switcher.CurrentIndex; var enemyBefore = ui.enemy; var randomBefore = UnityEngine.Random.state;
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var levelField = typeof(CharacterProgression).GetField("level", flags);
            var xpField = typeof(CharacterProgression).GetField("experience", flags);
            var pointsField = typeof(CharacterProgression).GetField("unspentPoints", flags);
            var strengthField = typeof(CharacterStats).GetField("strength", flags);
            object originalLevel = levelField.GetValue(progression), originalXp = xpField.GetValue(progression), originalPoints = pointsField.GetValue(progression);
            object originalStrength = strengthField.GetValue(player.Stats);
            input.enabled = false; spawner.enabled = false;
            foreach (var old in Object.FindObjectsByType<BrainrotEnemy>(FindObjectsSortMode.None)) Object.Destroy(old.gameObject);
            player.Respawn(); yield return .2f;
            try
            {
                var zones = spawner.zones.OrderBy(z => z.minimumLevel).ToArray(); var deep = zones[2];
                Check(zones.Length == 3 && zones.Sum(z => z.population) == 24 && zones.SelectMany(z => z.spawnPoints).Distinct().Count() == 32,
                    "Existing forest retains thirty-two points and twenty-four planned residents across three local bands");
                Check(zones[0].minimumLevel == 1 && zones[0].maximumLevel == 5 && zones[1].minimumLevel == 6 && zones[1].maximumLevel == 12
                    && deep.minimumLevel == 13 && deep.maximumLevel == 20 && zones.All(z => z.RegionMaximumLevel == 20),
                    "Forest edge, middle and depths have fixed ordinary level bands under one region ceiling");
                Check(!zones[0].allowEmpowered && !zones[1].allowEmpowered && deep.EmpoweredQuota == 4,
                    "Only four deep slots can be empowered, leaving twenty ordinary residents");
                var allPrefabs = AssetDatabase.FindAssets("t:Prefab", new[] { BrainrotContentSetup.Prefabs })
                    .Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)).GetComponent<BrainrotEnemy>()).ToArray();
                Check(allPrefabs.Length == 70 && allPrefabs.All(a => a.empoweredMarker && !a.empoweredMarker.activeSelf),
                    "Seventy enemy prefabs contain editable badges hidden for ordinary spawns");
                foreach (var zone in zones)
                {
                    for (int i = 0; i < zone.population; i++)
                    {
                        bool spawned = zone.TrySpawn(player, out var actor);
                        Check(spawned, zone.name + ": actual safe spawn " + i);
                        actor.enabled = false; created.Add(actor);
                    }
                }
                Check(created.Count == 24 && created.All(a => !a.IsEmpowered && a.SpawnInitialized && !a.empoweredMarker.activeSelf),
                    "A new player receives only ordinary residents with frozen spawn contexts");
                foreach (var zone in zones)
                    Check(created.Where(a => a.transform.parent == zone.transform).All(a => a.level >= zone.minimumLevel && a.level <= zone.maximumLevel),
                        zone.name + ": actual residents stay within the local level band");
                var snapshot = created.First(a => a.transform.parent == deep.transform);
                snapshot.Combat.Health.Damage(1); float hp = snapshot.Combat.Health.Current; int levelBefore = snapshot.level;
                int rewardBefore = snapshot.Combat.experienceReward;
                GainHybridTestLevel(progression, 25);
                Check(progression.Level == 25 && !deep.EmpoweredUnlocked(player), "Empowered spawns remain locked through player level twenty-five");
                snapshot.ApplyLevel(100); snapshot.InitializeSpawn(100, true, 5);
                Check(snapshot.level == levelBefore && !snapshot.IsEmpowered && snapshot.Combat.Health.Current == hp && snapshot.Combat.experienceReward == rewardBefore,
                    "Level gains and repeated initialization cannot relevel, convert or heal a living resident");
                GainHybridTestLevel(progression, 26);
                Check(deep.EmpoweredUnlocked(player) && !deep.TrySpawn(player, out _) && deep.EmpoweredCount == 0,
                    "Unlocking empowered variants leaves a full ordinary population intact");
                snapshot.Combat.Health.Damage(999999);
                int beforeReplacement = deep.ActiveCount;
                bool replaced = deep.TrySpawn(player, out var firstEmpowered);
                Check(beforeReplacement == deep.population - 1 && replaced, "A natural vacancy allows a new empowered replacement");
                firstEmpowered.enabled = false; created.Add(firstEmpowered);
                Check(firstEmpowered.IsEmpowered && firstEmpowered.level >= 21 && firstEmpowered.level <= 26,
                    "First empowered replacement uses the player's current level band");
                int frozenEmpoweredLevel = firstEmpowered.level; float frozenEmpoweredHp = firstEmpowered.Combat.Health.maximum;
                GainHybridTestLevel(progression, 100);
                Check(firstEmpowered.level == frozenEmpoweredLevel && firstEmpowered.Combat.Health.maximum == frozenEmpoweredHp,
                    "An empowered resident also keeps its original level after later player growth");
                foreach (var actor in created.Where(a => a && a.transform.parent == deep.transform && !a.Combat.Health.IsDead).ToArray())
                    actor.Combat.Health.Damage(999999);
                yield return .15f;
                for (int i = 0; i < deep.population; i++)
                {
                    Check(deep.TrySpawn(player, out var actor), "Level-one-hundred deep refill " + i);
                    actor.enabled = false; created.Add(actor);
                }
                var deepLive = created.Where(a => a && !a.Combat.Health.IsDead && a.transform.parent == deep.transform).ToArray();
                Check(deepLive.Length == 8 && deepLive.Count(a => a.IsEmpowered) == 4 && deep.EmpoweredCount == 4,
                    "Deep refill deterministically respects the four-empowered population quota");
                Check(deepLive.Where(a => a.IsEmpowered).All(a => a.level >= 70 && a.level <= 100)
                    && deepLive.Where(a => !a.IsEmpowered).All(a => a.level >= 13 && a.level <= 20),
                    "At player level one hundred only empowered spawns scale to seventy through one hundred");
                Check(created.Count(a => a && !a.Combat.Health.IsDead) == 24 && zones[0].ActiveCount == 8 && zones[1].ActiveCount == 8,
                    "Player growth preserves the ordinary edge and middle population");
                Check(Mathf.Abs(deep.OrdinaryExperienceScale(player) - .05f) < .001f
                    && deepLive.Where(a => !a.IsEmpowered).All(a => a.Combat.experienceReward >= 1 && a.Combat.experienceReward <= 5)
                    && deepLive.Where(a => a.IsEmpowered).All(a => a.Combat.experienceReward >= 700),
                    "Overlevelled ordinary rewards fade while empowered rewards remain worthwhile");
                var empowered = deepLive.First(a => a.IsEmpowered);
                empowered.GetSpawnClearance(empowered.level, out var center, out var radius, out var height);
                var capsule = empowered.GetComponent<CharacterController>();
                Check(Mathf.Abs(capsule.radius - radius) < .001f && Mathf.Abs(capsule.height - height) < .001f
                    && Vector3.Distance(capsule.center, center) < .001f && empowered.VisualSizeMultiplier <= 2,
                    "Spawn clearance matches the actual enlarged capsule and respects the two-times size limit");
                player.Respawn(); Place(player, empowered.transform.position + Vector3.back * 7, Quaternion.identity);
                empowered.transform.rotation = Quaternion.Euler(0, 180, 0);
                ui.selectNearbyEnemy = false; ui.enemy = empowered.Combat; yield return .25f;
                Check(empowered.empoweredMarker.activeInHierarchy && ui.enemyStatus.text.Contains("EMPOWERED") && ui.enemyStatus.color.g < 1,
                    "Empowered enemies are identifiable before combat through their authored badge and gold HUD label");
                ScreenCapture.CaptureScreenshot("Captures/HybridZones/Empowered.png"); yield return .1f;

                // Public allocation API: model a level100 player investing all99 points in Strength.
                bool allocated = true;
                while (progression.UnspentPoints > 0)
                    if (!progression.TrySpendPoint(CharacterAttribute.Strength)) { allocated = false; break; }
                Check(allocated && Mathf.Abs(player.Strength - 109) < .1f, "Reference build reaches level100 Strength109 through normal point allocation");
                player.Respawn(); switcher.Select(0); yield return .1f;
                int[] hitCounts = new int[3], rewards = new int[3];
                for (int variant = 0; variant < 3; variant++)
                {
                    target = Object.Instantiate(prefab);
                    var actor = target.GetComponent<BrainrotEnemy>(); actor.enabled = false; actor.corpseLifetime = 100;
                    actor.InitializeSpawn(variant == 0 ? 5 : 100, variant == 2, variant == 0 ? .05f : 1);
                    target.GetComponent<BrainrotKnockback>().enabled = false;
                    var combat = actor.Combat; rewards[variant] = combat.experienceReward;
                    while (!combat.Health.IsDead && hitCounts[variant] < 14)
                    {
                        player.Respawn(); Place(player, new Vector3(5, .04f, 29), Quaternion.identity);
                        Place(combat, new Vector3(5, .06f, 30.7f), Quaternion.Euler(0, 180, 0)); yield return .08f;
                        float before = combat.Health.Current; player.TryAttack(false);
                        while (player.IsAttacking) yield return null;
                        Check(combat.Health.Current < before, "Reference build attack registers on variant " + variant);
                        hitCounts[variant]++;
                    }
                    Check(combat.Health.IsDead, "Reference build defeats variant " + variant + " in " + hitCounts[variant] + " actual contacts");
                    if (variant == 2) Check(!actor.empoweredMarker.activeSelf, "Defeating an empowered enemy hides its badge");
                    Object.Destroy(target); target = null; yield return null;
                }
                Check(hitCounts[0] <= 2 && hitCounts[1] >= 3 && hitCounts[1] <= 5 && hitCounts[2] >= 6 && hitCounts[2] <= 10,
                    "Measured ordinary hits meet old-zone1-2, current-zone3-5 and empowered6-10 targets");
                Check(rewards[2] / (float)hitCounts[2] > rewards[1] / (float)hitCounts[1]
                    && rewards[1] / (float)hitCounts[1] > rewards[0] / (float)hitCounts[0],
                    "Experience per measured attack favours current-level and empowered enemies over old-zone farming");
            }
            finally
            {
                if (target) Object.Destroy(target);
                foreach (var actor in created) if (actor) Object.Destroy(actor.gameObject);
                levelField.SetValue(progression, originalLevel); xpField.SetValue(progression, originalXp); pointsField.SetValue(progression, originalPoints);
                strengthField.SetValue(player.Stats, originalStrength);
                for (int i = 0; i < spawner.zones.Length; i++) spawner.zones[i].spawnActivationDistance = activationBefore[i];
                player.Respawn(); switcher.Select(weaponBefore); input.enabled = inputBefore; spawner.enabled = spawnBefore;
                ui.selectNearbyEnemy = readoutBefore; ui.enemy = enemyBefore; UnityEngine.Random.state = randomBefore;
            }
            yield return .2f;
        }
    }
}
