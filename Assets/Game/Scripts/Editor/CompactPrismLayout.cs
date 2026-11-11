using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SoloLeveling.Combat.Editor
{
    public static partial class PrismHubBuilder
    {
        // Scene-only layout. Parent supplies an 80 x 64 m floor at local Y=0;
        // Forest connection is at (0,0,32). No asset, camera or scene saves here.
        public static Transform CreateCompactPrismLayout(Transform parent)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Compact Prism layout requires Edit Mode.");
            if (!parent || !parent.gameObject.scene.IsValid())
                throw new ArgumentException("Provide an editable scene parent.", nameof(parent));
            if (parent.Find("CompactPrism_Hub_Layout"))
                throw new InvalidOperationException("Compact layout already exists; preserve its manual edits.");

            string[] biomes = { "Forest", "Conifer", "Autumn", "Winter", "Dead", "Volcanic" };
            var required = new List<string>
            {
                "CentralPrismTotem", "PlayerArrivalPad", "WeaponMegaStore",
                "PremiumRelicStage", "ChampionWall", "UpgradeEngine", "RebirthReactor",
                "PersonalTrainingCollection", "SimulatorTree", "PrismLamp", "NeonCrystalPlanter"
            };
            required.AddRange(biomes.Select(b => "Portal_" + b));
            foreach (string prefab in required)
                if (!AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/" + prefab + ".prefab"))
                    throw new InvalidOperationException("Missing existing Prism prefab: " + prefab);

            var layout = G(parent, "CompactPrism_Hub_Layout");
            Undo.RegisterCreatedObjectUndo(layout.gameObject, "Place compact Prism hub");
            try
            {
                var targets = G(layout, "WalkTargets_NoGameplay");
                var services = G(layout, "Services_PrefabInstances");
                Place(services, "PlayerArrivalPad", new Vector3(0, 0, -26));
                Place(services, "CentralPrismTotem", new Vector3(-10.5f, 0, -8));
                // Turn the storefronts toward the arrival plaza so the first view reads
                // their signs and displays. Service geometry retains its authored scale.
                var shop = Place(services, "WeaponMegaStore", new Vector3(-28, 0, -23), 225);
                var premium = Place(services, "PremiumRelicStage", new Vector3(28, 0, -23), 135);
                var upgrade = Place(services, "UpgradeEngine", new Vector3(13, 0, -24), 150);
                var rebirth = Place(services, "RebirthReactor", new Vector3(27, 0, -9), 90);
                var champions = Place(services, "ChampionWall", new Vector3(-30, 0, -5), -90);

                CompactTarget(targets, "Arrival", new Vector3(0, .2f, -26));
                foreach (float z in new[] { -18f, -8f, 4f, 18f, 28f, 32f })
                    CompactTarget(targets, "Spine_" + z.ToString("0", System.Globalization.CultureInfo.InvariantCulture), new Vector3(0, .2f, z));
                CompactTarget(targets, "Crystal_South", new Vector3(-10.5f, .2f, -15));
                CompactTarget(targets, "Crystal_North", new Vector3(-10.5f, .2f, -1));
                CompactTarget(targets, "Crystal_West", new Vector3(-17.5f, .2f, -8));
                CompactTarget(targets, "Crystal_East", new Vector3(-3.5f, .2f, -8));
                CompactTargetRelative(targets, "WeaponShop_Approach", shop, new Vector3(0, .2f, -5.5f));
                CompactTargetFromAnchor(targets, "WeaponShop_Counter", shop, "Interaction_WeaponMerchant");
                CompactTargetRelative(targets, "Premium_Approach", premium, new Vector3(0, .2f, -5.5f));
                CompactTargetFromAnchor(targets, "Premium_Relics", premium, "Interaction_PremiumRelics");
                CompactTargetRelative(targets, "Upgrade_Approach", upgrade, new Vector3(0, .2f, -5.3f));
                CompactTargetFromAnchor(targets, "Upgrade", upgrade, "InteractionAnchor");
                CompactTargetRelative(targets, "Rebirth_Approach", rebirth, new Vector3(0, .2f, -5.6f));
                CompactTargetFromAnchor(targets, "Rebirth", rebirth, "InteractionAnchor");
                CompactTargetFromAnchor(targets, "Leaderboard", champions, "Interaction_Leaderboard");

                var gallery = G(layout, "SixWorldPortalGallery");
                for (int i = 0; i < biomes.Length; i++)
                {
                    float x = -31 + (i % 3) * 10;
                    float z = i < 3 ? 9 : 23;
                    var portal = Place(gallery, "Portal_" + biomes[i], new Vector3(x, 0, z));
                    CompactTargetFromAnchor(targets, "Portal_" + biomes[i], portal, "InteractionAnchor");
                }

                CompactTrainingCollection(layout, targets);

                // Explicit junctions keep validation routes on the open aisles rather than
                // cutting diagonally through stalls, the crystal or projection plinths.
                CompactTarget(targets, "West_Market_Junction", new Vector3(-20, .2f, -17.5f));
                CompactTarget(targets, "West_Champion_Junction", new Vector3(-23, .2f, -5));
                CompactTarget(targets, "Portal_Front_Aisle", new Vector3(-21, .2f, 4));
                CompactTarget(targets, "Portal_Middle_Aisle", new Vector3(-21, .2f, 17));
                CompactTarget(targets, "Portal_West_Aisle", new Vector3(-36, .2f, 17));
                CompactTarget(targets, "Portal_East_Aisle", new Vector3(-5.5f, .2f, 17));
                foreach (float z in new[] { -17.5f, -5f, 14.5f, 17f, 24.5f })
                    CompactTarget(targets, "East_Aisle_" + z.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture), new Vector3(7.5f, .2f, z));

                var dressing = G(layout, "CompactStreetDressing_PrefabInstances");
                Place(dressing, "SimulatorTree", new Vector3(-36, 0, -14), 20, .8f);
                Place(dressing, "SimulatorTree", new Vector3(36, 0, -14), 160, .8f);
                Place(dressing, "PrismLamp", new Vector3(-5, 0, -18));
                Place(dressing, "PrismLamp", new Vector3(5, 0, -18), 180);
                Place(dressing, "PrismLamp", new Vector3(-4.5f, 0, 25));
                Place(dressing, "PrismLamp", new Vector3(4.5f, 0, 25), 180);
                Place(dressing, "NeonCrystalPlanter", new Vector3(-19, 0, -17));
                Place(dressing, "NeonCrystalPlanter", new Vector3(20, 0, -17), 180);
                return layout;
            }
            catch
            {
                // Only the new owned subtree is removed if a required authored child changed.
                UnityEngine.Object.DestroyImmediate(layout.gameObject);
                throw;
            }
        }

        public static Transform[] GetCompactPrismWalkTargets(Transform layoutRoot)
        {
            var targets = layoutRoot ? layoutRoot.Find("WalkTargets_NoGameplay") : null;
            if (!targets) return Array.Empty<Transform>();
            return targets.Cast<Transform>().Where(t => t.name.StartsWith("WalkTarget_", StringComparison.Ordinal)).ToArray();
        }

        static void CompactTrainingCollection(Transform layout, Transform targets)
        {
            var collection = Place(layout, "PersonalTrainingCollection", new Vector3(23, 0, 0));
            collection.name = "CompactPersonalTrainingCollection";
            PrefabUtility.RecordPrefabInstancePropertyModifications(collection.gameObject);

            var retained = new HashSet<string>(StringComparer.Ordinal)
            {
                "Collection entry tower", "Entry tower light pipe", "Gold tower crest",
                "Training collection title body", "Training collection title hot pink top",
                "Training collection title", "Training rule identity",
                "Expansion banner", "Expansion title", "PersonalBaseOwnerAnchor", "BaseExpansionAnchor"
            };
            foreach (Transform child in collection)
            {
                bool slot = child.name.StartsWith("ProjectionSlot_", StringComparison.Ordinal)
                    || child.name.StartsWith("ExpansionSlot_", StringComparison.Ordinal);
                bool keep = slot || retained.Contains(child.name);
                child.gameObject.SetActive(keep);
                PrefabUtility.RecordPrefabInstancePropertyModifications(child.gameObject);
                if (keep) CompactEnableOwnedSourceRenderers(child, collection);

                // The old collection's baked surfaces remain in the prefab, inactive on
                // this instance. Their former 31 x 46 m walls must not retain collisions.
                if (!keep || slot) continue;
                if (child.name.StartsWith("Expansion ", StringComparison.Ordinal))
                    child.localPosition += new Vector3(0, 0, -4.1f);
                else if (child.name == "PersonalBaseOwnerAnchor")
                    child.localPosition = new Vector3(0, .2f, -6);
                else if (child.name == "BaseExpansionAnchor")
                    child.localPosition = new Vector3(0, .2f, 17);
                else
                    child.localPosition += new Vector3(0, 0, 5.5f);
                PrefabUtility.RecordPrefabInstancePropertyModifications(child);
            }

            for (int row = 0; row < 2; row++)
            for (int col = 0; col < 4; col++)
            {
                int index = row * 4 + col + 1;
                var slot = CompactRequiredChild(collection, "ProjectionSlot_" + index.ToString("00"));
                slot.localPosition = new Vector3(-10.5f + col * 7, 0, row == 0 ? 3 : 10);
                slot.localRotation = Quaternion.Euler(0, row == 0 ? 0 : 180, 0);
                PrefabUtility.RecordPrefabInstancePropertyModifications(slot);
                var stand = slot.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "TrainingStandAnchor");
                if (!stand) throw new InvalidOperationException(slot.name + " lost its training anchor.");
                CompactTarget(targets, "Projection_" + index.ToString("00") + "_TrainingMat", layout.InverseTransformPoint(stand.position));

                int futureIndex = row * 4 + col + 9;
                var future = CompactRequiredChild(collection, "ExpansionSlot_" + futureIndex.ToString("00"));
                future.localPosition = new Vector3(-10.5f + col * 7, 0, row == 0 ? 20.5f : 27.5f);
                future.localRotation = Quaternion.identity;
                PrefabUtility.RecordPrefabInstancePropertyModifications(future);
                CompactTarget(targets, "Expansion_" + futureIndex.ToString("00"), layout.InverseTransformPoint(future.TransformPoint(new Vector3(0, .2f, -3))));
            }
            CompactTarget(targets, "Training_Entrance", new Vector3(23, .2f, -4));
            CompactTarget(targets, "Training_Front_Aisle", new Vector3(23, .2f, -1.8f));
            CompactTarget(targets, "Training_Rear_Aisle", new Vector3(23, .2f, 16.8f));
            CompactTarget(targets, "Training_Expansion_Aisle", new Vector3(23, .2f, 24));
        }

        static void CompactEnableOwnedSourceRenderers(Transform group, Transform collection)
        {
            foreach (var renderer in group.GetComponentsInChildren<MeshRenderer>(true))
            {
                // Nested station/projection prefabs already own their correct baked display.
                // Enabling their source cubes would draw every surface twice.
                if (PrefabUtility.GetNearestPrefabInstanceRoot(renderer.gameObject) != collection.gameObject) continue;
                renderer.enabled = true;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
        }

        static Transform CompactRequiredChild(Transform parent, string name)
        {
            var child = parent.Find(name);
            if (!child) throw new InvalidOperationException("Missing authored Prism child: " + name);
            return child;
        }

        static void CompactTargetFromAnchor(Transform targets, string name, Transform instance, string anchorName)
        {
            var anchor = instance.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == anchorName);
            if (!anchor) throw new InvalidOperationException(instance.name + " lost " + anchorName);
            CompactTarget(targets, name, targets.parent.InverseTransformPoint(anchor.position));
        }

        static void CompactTargetRelative(Transform targets, string name, Transform instance, Vector3 localPosition)
        {
            CompactTarget(targets, name, targets.parent.InverseTransformPoint(instance.TransformPoint(localPosition)));
        }

        static Transform CompactTarget(Transform targets, string name, Vector3 localPosition)
        {
            return Anchor(targets, "WalkTarget_" + name, localPosition);
        }
    }
}
