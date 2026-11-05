using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SoloLeveling.Combat.Editor
{
    // Targeted authoring: adds only progression components and a static uGUI panel.
    public static class CharacterProgressionSetup
    {
        public const string ConfigPath = "Assets/Game/Configs/CharacterProgression.asset";
        const string PlayerPath = "Assets/Game/Prefabs/Characters/Player.prefab";

        [MenuItem("Tools/RPG/Install Character Progression")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before installing progression.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("Installation requires clean scenes; existing unsaved changes are preserved.");

            var originalScenes = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                var config = AssetDatabase.LoadAssetAtPath<CharacterProgressionData>(ConfigPath);
                if (!config)
                {
                    config = ScriptableObject.CreateInstance<CharacterProgressionData>();
                    AssetDatabase.CreateAsset(config, ConfigPath);
                }
                var prefab = PrefabUtility.LoadPrefabContents(PlayerPath);
                try
                {
                    ConfigurePlayer(prefab.GetComponent<CharacterCombat>(), config);
                    PrefabUtility.SaveAsPrefabAsset(prefab, PlayerPath);
                }
                finally { PrefabUtility.UnloadPrefabContents(prefab); }

                foreach (string path in new[] { CombatSceneBuilder.ScenePath, "Assets/Game/Scenes/ForestTest.unity" })
                {
                    var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                    var players = UnityEngine.Object.FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
                    if (players.Length != 1) throw new InvalidOperationException("Expected one player in " + path);
                    var player = players[0].GetComponent<CharacterCombat>();
                    ConfigurePlayer(player, config);
                    var hud = UnityEngine.Object.FindFirstObjectByType<CombatUI>();
                    if (!hud || !hud.GetComponent<Canvas>()) throw new InvalidOperationException("Existing Combat HUD is missing in " + path);
                    ConfigureUI(hud, player);
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
                AssetDatabase.SaveAssetIfDirty(config);
            }
            finally { EditorSceneManager.RestoreSceneManagerSetup(originalScenes); }
            Debug.Log("Character progression installed in Player, CombatTest and ForestTest. C opens attributes. Balance is provisional.");
        }

        public static void ConfigurePlayer(CharacterCombat player, CharacterProgressionData config)
        {
            if (!player) throw new ArgumentNullException(nameof(player));
            var stats = player.GetComponent<CharacterStats>();
            if (!stats)
            {
                using (var data = new SerializedObject(player))
                {
                    int strength = Mathf.RoundToInt(data.FindProperty("baseStrength").floatValue);
                    stats = player.gameObject.AddComponent<CharacterStats>();
                    stats.Configure(config, strength, config.startingAttribute, config.startingAttribute,
                        config.startingAttribute, player.GetComponent<Health>().maximum,
                        player.GetComponent<Posture>().maximum);
                }
            }
            if (!player.GetComponent<CharacterProgression>()) player.gameObject.AddComponent<CharacterProgression>();
        }

        public static void ConfigureUI(CombatUI hud, CharacterCombat player)
        {
            if (hud.GetComponent<CharacterProgressionUI>()) return;
            if (!hud.GetComponent<GraphicRaycaster>()) hud.gameObject.AddComponent<GraphicRaycaster>();
            var systems = UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None);
            if (systems.Length > 1) throw new InvalidOperationException("Multiple EventSystems found; select the intended UI system first.");
            if (systems.Length == 0)
            {
                const string inputPath = "Assets/Game/Settings/Input/ProjectInput.inputactions";
                var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(inputPath);
                if (!actions) throw new InvalidOperationException("Existing project UI input actions are missing.");
                var references = AssetDatabase.LoadAllAssetsAtPath(inputPath);
                InputActionReference Reference(string action) => Array.Find(references,
                    asset => asset is InputActionReference && asset.name == "UI/" + action) as InputActionReference
                    ?? throw new InvalidOperationException("Missing persistent UI action reference: " + action);
                var system = new GameObject("UI EventSystem");
                system.SetActive(false);
                system.AddComponent<EventSystem>();
                var module = system.AddComponent<InputSystemUIInputModule>();
                module.actionsAsset = actions;
                module.point = Reference("Point"); module.leftClick = Reference("Click");
                module.rightClick = Reference("RightClick"); module.middleClick = Reference("MiddleClick");
                module.scrollWheel = Reference("ScrollWheel"); module.move = Reference("Navigate");
                module.submit = Reference("Submit"); module.cancel = Reference("Cancel");
                module.trackedDevicePosition = Reference("TrackedDevicePosition");
                module.trackedDeviceOrientation = Reference("TrackedDeviceOrientation");
                system.SetActive(true);
            }
            else if (!systems[0].GetComponent<InputSystemUIInputModule>())
                throw new InvalidOperationException("The existing EventSystem must use the project's Input System.");

            var ui = hud.gameObject.AddComponent<CharacterProgressionUI>();
            ui.player = player;
            var panel = new GameObject("Character Progression", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(VerticalLayoutGroup));
            panel.transform.SetParent(hud.transform, false);
            var rect = (RectTransform)panel.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(550, 660);
            panel.GetComponent<UnityEngine.UI.Image>().color = new Color(.025f, .04f, .06f, .98f);
            var layout = panel.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(24, 24, 20, 20);
            layout.spacing = 10;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
            Label(panel.transform, "Heading", "CHARACTER", 26, 40);
            ui.summary = Label(panel.transform, "Level and Experience", "", 19, 60);
            Row(panel.transform, "Strength", out ui.strengthValue, out ui.strengthButton);
            Row(panel.transform, "Dexterity", out ui.dexterityValue, out ui.dexterityButton);
            Row(panel.transform, "Posture", out ui.postureValue, out ui.postureButton);
            Row(panel.transform, "Vitality", out ui.vitalityValue, out ui.vitalityButton);
            ui.equipment = Label(panel.transform, "Equipment and Resources", "", 16, 100);
            Label(panel.transform, "Controls", "C / ESC CLOSE  ·  GAME CONTINUES", 13, 24).color = new Color(.65f, .73f, .8f);
            ui.closeButton = Button(panel.transform, "Close", "CLOSE", 42);
            ui.panel = panel;
            panel.SetActive(false);
            var hint = Label(hud.transform, "Character Hint", "[ C ]  CHARACTER", 14, 24);
            var hintRect = hint.rectTransform;
            hintRect.anchorMin = hintRect.anchorMax = hintRect.pivot = Vector2.zero;
            hintRect.anchoredPosition = new Vector2(30, 22); hintRect.sizeDelta = new Vector2(280, 24);
        }

        [MenuItem("Tools/RPG/Grant One Level (Play Mode)")]
        public static void GrantOneLevel()
        {
            if (!EditorApplication.isPlaying) throw new InvalidOperationException("Grant XP only in Play Mode.");
            var player = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
            var progression = player ? player.GetComponent<CharacterProgression>() : null;
            if (!progression || progression.IsMaxLevel) return;
            long remaining = progression.ExperienceToNextLevel - progression.Experience;
            progression.AddExperience((int)Math.Min(int.MaxValue, remaining));
        }

        [MenuItem("Tools/RPG/Author Test Progression Button")]
        public static void ApplyTestProgressionButton()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty
                || scene.path != "Assets/Game/Scenes/ForestTest.unity")
                throw new InvalidOperationException("Open the saved ForestTest scene in Edit Mode first.");
            var ui = UnityEngine.Object.FindFirstObjectByType<CharacterProgressionUI>();
            if (!ui || !ui.panel || !ui.player || !ui.closeButton)
                throw new InvalidOperationException("Existing character progression UI is missing.");
            var button = ui.testProgressionButton;
            if (!button)
            {
                var existing = ui.panel.transform.Find("Test Level Boost");
                if (existing) button = existing.GetComponent<UnityEngine.UI.Button>();
                if (existing && !button) throw new InvalidOperationException("Test Level Boost exists without a Button.");
            }
            if (!button)
            {
                button = Button(ui.panel.transform, "Test Level Boost", "TEST +10 LEVELS  [ F8 ]", 42);
                Undo.RegisterCreatedObjectUndo(button.gameObject, "Add test progression button");
                // Keep the current panel layout and leave room for one additional row.
                var panelRect = (RectTransform)ui.panel.transform;
                Undo.RecordObject(panelRect, "Fit test progression row");
                panelRect.sizeDelta = new Vector2(panelRect.sizeDelta.x, Mathf.Max(panelRect.sizeDelta.y, 712));
            }
            Undo.RecordObject(ui, "Connect test progression button");
            ui.enableTestProgression = true;
            ui.testProgressionButton = button;
            button.gameObject.SetActive(true);
            int closeIndex = ui.closeButton.transform.GetSiblingIndex();
            if (button.transform.GetSiblingIndex() < closeIndex) closeIndex--;
            button.transform.SetSiblingIndex(closeIndex);
            var hint = ui.transform.Find("Character Hint")?.GetComponent<UnityEngine.UI.Text>();
            if (hint)
            {
                Undo.RecordObject(hint, "Show progression test shortcut");
                hint.text = "[ C ]  CHARACTER    [ F8 ]  TEST +10 LEVELS";
                Undo.RecordObject(hint.rectTransform, "Fit progression test shortcut");
                hint.rectTransform.sizeDelta = new Vector2(Mathf.Max(hint.rectTransform.sizeDelta.x, 520), hint.rectTransform.sizeDelta.y);
                EditorUtility.SetDirty(hint);
            }
            EditorUtility.SetDirty(ui);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        static UnityEngine.UI.Text Label(Transform parent, string name, string text, int fontSize, float height)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Text), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var label = go.GetComponent<UnityEngine.UI.Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = fontSize; label.text = text;
            label.color = new Color(.9f, .94f, .98f); label.alignment = TextAnchor.MiddleLeft;
            label.raycastTarget = false;
            var sizing = go.GetComponent<LayoutElement>();
            sizing.minHeight = sizing.preferredHeight = height;
            return label;
        }
        static void Row(Transform parent, string name, out UnityEngine.UI.Text label, out UnityEngine.UI.Button button)
        {
            var go = new GameObject(name + " Row", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var layout = go.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 12; layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = false; layout.childForceExpandHeight = true;
            go.GetComponent<LayoutElement>().preferredHeight = 42;
            label = Label(go.transform, name + " Value", "", 21, 42);
            label.GetComponent<LayoutElement>().flexibleWidth = 1;
            button = Button(go.transform, name + " Increase", "+", 42);
            button.GetComponent<LayoutElement>().preferredWidth = 58;
        }
        static UnityEngine.UI.Button Button(Transform parent, string name, string text, float height)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<UnityEngine.UI.Image>(); image.color = new Color(.13f, .28f, .34f);
            var button = go.GetComponent<UnityEngine.UI.Button>(); button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(.65f, .9f, 1); colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = new Color(.38f, .42f, .46f, .6f); button.colors = colors;
            go.GetComponent<LayoutElement>().preferredHeight = height;
            var label = Label(go.transform, "Label", text, 19, height);
            label.alignment = TextAnchor.MiddleCenter;
            label.rectTransform.anchorMin = Vector2.zero; label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            return button;
        }
    }
}
