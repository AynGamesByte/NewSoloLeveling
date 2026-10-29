using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static class WeaponGripFittingChecks
    {
        const string TemporaryProfile = CombatProjectPaths.FittingRoot + "/GripValidationTemporary.asset";

        [MenuItem("Tools/Combat/Check Visual Weapon Fitting")]
        public static void Run()
        {
            var report = new StringBuilder("Visual weapon fitting: persisted grips and recreated models\n");
            void Check(bool condition, string label)
            {
                if (!condition) throw new InvalidOperationException(label);
                report.AppendLine("PASS: " + label);
            }
            try
            {
                if (File.Exists(TemporaryProfile)) throw new InvalidOperationException("The temporary validation asset already exists; refusing to overwrite it.");
                WeaponGripFittingWindow.Open();
                var handles = WeaponGripFittingWindow.HandlesInStage();
                Check(handles.Length == 11, "Eight weapons have eleven independently adjustable hand mounts");
                var selected = Selection.activeGameObject.GetComponent<WeaponGripHandle>();
                report.AppendLine($"Scene view pivot={SceneView.lastActiveSceneView.pivot}, selected character={selected.characterModel.position}");
                Check(Vector3.Distance(SceneView.lastActiveSceneView.pivot, selected.characterModel.position) < 5, "Opening the fitting scene frames the selected character in Scene View");
                foreach (string name in CombatWeaponCatalogBuilder.WeaponNames)
                {
                    var handle = handles.First(h => h.loadout.name == name);
                    foreach (int pose in new[] { 0, 1, 2, 3, 4, 5, 6 })
                    {
                        var clip = WeaponGripFittingWindow.PoseClip(handle.loadout, pose);
                        Check(clip, name + " preview pose " + pose + " exists");
                        clip.SampleAnimation(handle.characterModel.gameObject, clip.length * .4f);
                    }
                    WeaponGripFittingWindow.PoseClip(handle.loadout, 0).SampleAnimation(handle.characterModel.gameObject, 0);
                }
                foreach (var handle in handles)
                {
                    var original = handle.profile;
                    string path = AssetDatabase.GetAssetPath(original);
                    string originalFile = File.ReadAllText(path);
                    var testProfile = Object.Instantiate(original); testProfile.name = "GripValidationTemporary";
                    AssetDatabase.CreateAsset(testProfile, TemporaryProfile);
                    string previousFile = File.ReadAllText(TemporaryProfile);
                    handle.profile = testProfile;
                    WeaponGripHandle recreated = null;
                    try
                    {
                        handle.transform.position += new Vector3(.13f, -.08f, .17f);
                        handle.transform.localRotation *= Quaternion.Euler(17, -26, 9);
                        handle.transform.localScale *= 1.21f;
                        var before = handle.geometry.localToWorldMatrix;
                        var contact = handle.bladeTip.position;
                        WeaponGripFittingWindow.SaveGrip(handle, false);
                        Check(File.ReadAllText(TemporaryProfile) != previousFile, original.name + " writes changed grip values to the asset on disk");
                        Check(MatrixDifference(before, handle.geometry.localToWorldMatrix) < .002f, original.name + " save preserves the visually adjusted weapon pose");
                        Check(Vector3.Distance(contact, handle.bladeTip.position) < .002f, original.name + " save preserves the weapon contact point");
                        bool left = handle.transform.parent.name == "LeftHand";
                        recreated = WeaponGripHandle.Create(testProfile, handle.transform.parent, handle.characterModel, null, left ? handle.loadout.leftMeshName : handle.loadout.rightMeshName, handle.loadout, false);
                        Check(MatrixDifference(before, recreated.geometry.localToWorldMatrix) < .002f, original.name + " recreates the same pose from saved data using the runtime mount");
                        // Reject a shape that the profile's single uniform scale cannot represent.
                        recreated.transform.localScale = Vector3.Scale(recreated.transform.localScale, new Vector3(1, 2, 1));
                        Check(!recreated.TryReadGrip(out _, out _, out _, out _), original.name + " refuses a nonuniform scale instead of losing the edit");
                    }
                    finally
                    {
                        if (recreated) Object.DestroyImmediate(recreated.gameObject);
                        handle.profile = original; handle.ReloadFromProfile();
                        AssetDatabase.DeleteAsset(TemporaryProfile);
                    }
                    Check(File.ReadAllText(path) == originalFile, original.name + " user profile remains unchanged by validation");
                }
                foreach (var handle in handles.Where(h => h.loadout.leftHandVisual))
                {
                    var enabledMeshes = handle.GetComponentsInChildren<Renderer>().Count(r => r.enabled);
                    Check(enabledMeshes > 0, handle.profile.name + " has visible geometry for its hand");
                }
                // Persist the generated preview with the original profiles, never the test clone.
                EditorSceneManager.SaveScene(handles[0].gameObject.scene);
                report.AppendLine("RESULT: PASS");
            }
            catch (Exception ex) { report.AppendLine("RESULT: FAIL\n" + ex); throw; }
            finally { File.WriteAllText("Library/CombatWeapons.fitting-tests.txt", report.ToString()); }
        }

        static float MatrixDifference(Matrix4x4 a, Matrix4x4 b)
        {
            float maximum = 0;
            for (int i = 0; i < 16; i++) maximum = Mathf.Max(maximum, Mathf.Abs(a[i] - b[i]));
            return maximum;
        }
    }
}
