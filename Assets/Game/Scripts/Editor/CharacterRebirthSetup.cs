using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static class CharacterRebirthSetup
    {
        const string PrefabPath = "Assets/Game/Prefabs/UI/Roblox/RebirthInterface.prefab";
        static RobloxUITheme theme;

        [MenuItem("Tools/RPG/Rebirth/Author Rebirth Interface")]
        public static void Apply()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty || scene.path != "Assets/Game/Scenes/ForestTest.unity")
                throw new InvalidOperationException("Open saved ForestTest in Edit Mode.");
            var existingUI = Object.FindFirstObjectByType<CharacterProgressionUI>();
            if (!existingUI || !existingUI.player || !existingUI.GetComponent<Canvas>())
                throw new InvalidOperationException("The existing player progression UI and HUD Canvas are required.");
            var progression = existingUI.player.GetComponent<CharacterProgression>();
            if (!progression) throw new InvalidOperationException("Player progression is missing.");
            var world = Object.FindFirstObjectByType<SoloLeveling.Brainrots.BrainrotWorldController>();
            var rebirth = GameObject.Find("RebirthReactor");
            var upgrade = GameObject.Find("UpgradeEngine");
            if (!world || !rebirth || !upgrade || !rebirth.transform.Find("InteractionAnchor") || !upgrade.transform.Find("InteractionAnchor"))
                throw new InvalidOperationException("The existing hub stations, InteractionAnchors and hold-E controller are required.");
            theme = AssetDatabase.LoadAssetAtPath<RobloxUITheme>("Assets/Game/UI/RobloxProgression/RobloxUITheme.asset");
            if (!theme || !theme.surface || !theme.font || !theme.outlinedText)
                throw new InvalidOperationException("The existing Roblox UI theme is required.");
            Directory.CreateDirectory("Library/RebirthWork");
            File.Copy(scene.path, "Library/RebirthWork/ForestTest.BeforeRebirth." + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff") + ".unity");
            var ui = existingUI.GetComponentInChildren<CharacterRebirthUI>(true);
            if (!ui)
            {
                if (!AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath)) BuildPrefab();
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), existingUI.transform);
                Undo.RegisterCreatedObjectUndo(instance, "Add rebirth interface");
                ui = instance.GetComponent<CharacterRebirthUI>();
            }
            Undo.RecordObject(ui, "Bind rebirth interface");
            ui.progression = progression;
            ui.playerInput = existingUI.player.GetComponent<PlayerController>();
            ui.progressionUI = existingUI;
            ui.openFromWorldOnly = true;
            if (ui.openButton)
            {
                Undo.RecordObject(ui.openButton.gameObject, "Hide rebirth HUD shortcut");
                ui.openButton.gameObject.SetActive(false);
                PrefabUtility.RecordPrefabInstancePropertyModifications(ui.openButton.gameObject);
            }
            ui.panel.SetActive(false);
            ui.confirmation.SetActive(false);
            PrefabUtility.RecordPrefabInstancePropertyModifications(ui);
            Undo.RecordObject(existingUI, "Connect rebirth screen ownership");
            existingUI.rebirthUI = ui;
            existingUI.openFromWorldOnly = true;
            var hint = existingUI.transform.Find("Character Hint")?.GetComponent<UnityEngine.UI.Text>();
            if (hint)
            {
                Undo.RecordObject(hint, "Update station interaction hint");
                hint.text = "[ E ] HOLD AT UPGRADE / REBIRTH    [ F8 ] TEST +10 LEVELS";
                EditorUtility.SetDirty(hint);
            }
            var closeHint = existingUI.panel.transform.Find("SafeArea/WindowFrame/WindowArt/Close Hint")?.GetComponent<TMP_Text>();
            if (closeHint)
            {
                Undo.RecordObject(closeHint, "Update progression close hint");
                closeHint.text = "ESC — ЗАКРЫТЬ";
                PrefabUtility.RecordPrefabInstancePropertyModifications(closeHint);
            }
            var rebirthStation = ConnectStation(rebirth, ui, null);
            var upgradeStation = ConnectStation(upgrade, null, existingUI);
            Undo.RecordObject(world, "Bind hold-E service stations");
            world.serviceStations = new[] { rebirthStation, upgradeStation };
            EditorUtility.SetDirty(world);
            // Persistence is opt-in on the intended player, never on NPCs or transient test characters.
            var serialized = new SerializedObject(progression);
            serialized.FindProperty("persistenceEnabled").boolValue = true;
            serialized.ApplyModifiedProperties();
            PrefabUtility.RecordPrefabInstancePropertyModifications(progression);
            EditorUtility.SetDirty(ui);
            EditorUtility.SetDirty(existingUI);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Rebirth and progression windows bound to hub stations through hold E. Level requirement 20; player progression persistence enabled.");
        }

        static CharacterServiceStation ConnectStation(GameObject target, CharacterRebirthUI rebirth, CharacterProgressionUI progression)
        {
            var station = target.GetComponent<CharacterServiceStation>();
            if (!station) station = Undo.AddComponent<CharacterServiceStation>(target);
            Undo.RecordObject(station, "Bind character service station");
            station.interactionAnchor = target.transform.Find("InteractionAnchor");
            station.interactionDistance = 3.4f;
            station.rebirthUI = rebirth;
            station.progressionUI = progression;
            PrefabUtility.RecordPrefabInstancePropertyModifications(station);
            EditorUtility.SetDirty(station);
            return station;
        }

        static Color Hex(string value) { ColorUtility.TryParseHtmlString("#" + value, out var result); return result; }
        static RectTransform Node(string name, Transform parent = null)
        {
            var node = new GameObject(name, typeof(RectTransform));
            if (parent) node.transform.SetParent(parent, false);
            return (RectTransform)node.transform;
        }
        static void Fill(RectTransform rect, float inset = 0)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.one * inset; rect.offsetMax = Vector2.one * -inset;
        }
        static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(width, height);
        }
        static UnityEngine.UI.Image Surface(Transform parent, string name, Color color)
        {
            var rect = Node(name, parent); Fill(rect);
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.sprite = theme.surface; image.type = UnityEngine.UI.Image.Type.Sliced;
            image.color = color; image.raycastTarget = false;
            return image;
        }
        static RectTransform Plate(Transform parent, string name, Color top, Color bottom)
        {
            var rect = Node(name, parent);
            Surface(rect, "Shadow", theme.outline).rectTransform.anchoredPosition = new Vector2(0, -6);
            Surface(rect, "Outline", theme.outline);
            Fill(Surface(rect, "Rim", Color.Lerp(top, Color.white, .4f)).rectTransform, 4);
            var face = Surface(rect, "Face", Color.white); Fill(face.rectTransform, 9);
            var gradient = face.gameObject.AddComponent<RobloxUIGradient>(); gradient.top = top; gradient.bottom = bottom;
            return rect;
        }
        static TextMeshProUGUI Label(Transform parent, string name, string value, float size = 30, Color? color = null)
        {
            var rect = Node(name, parent); Fill(rect, 12);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = theme.font; label.fontSharedMaterial = theme.outlinedText;
            label.text = value; label.fontSize = size; label.fontSizeMax = size; label.fontSizeMin = size * .72f;
            label.enableAutoSizing = true; label.textWrappingMode = TextWrappingModes.Normal;
            label.overflowMode = TextOverflowModes.Ellipsis; label.alignment = TextAlignmentOptions.Center;
            label.color = color ?? Color.white; label.raycastTarget = false; label.extraPadding = true;
            return label;
        }
        static UnityEngine.UI.Button Button(Transform parent, string name, string text, Color top, Color bottom, out TMP_Text label)
        {
            var rect = Node(name, parent);
            var hit = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            hit.sprite = theme.surface; hit.type = UnityEngine.UI.Image.Type.Sliced; hit.color = Color.clear;
            var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = hit; button.transition = Selectable.Transition.None;
            var art = Plate(rect, "Visual", top, bottom); Fill(art);
            label = Label(art, "Label", text, 30);
            var feedback = rect.gameObject.AddComponent<RobloxButtonFeedback>();
            feedback.button = button; feedback.visual = art; feedback.visualGroup = art.gameObject.AddComponent<CanvasGroup>();
            return button;
        }
        static void Vertical(RectTransform rect, float spacing)
        {
            var layout = rect.gameObject.AddComponent<VerticalLayoutGroup>(); layout.spacing = spacing;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
        }
        static void Height(RectTransform rect, float value) => rect.gameObject.AddComponent<LayoutElement>().preferredHeight = value;
        static void Navigate(UnityEngine.UI.Button first, UnityEngine.UI.Button second)
        {
            first.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnDown = second, selectOnUp = second, selectOnRight = second, selectOnLeft = second };
            second.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnDown = first, selectOnUp = first, selectOnRight = first, selectOnLeft = first };
        }

        static void BuildPrefab()
        {
            var root = Node("Rebirth Interface"); Fill(root);
            try
            {
                var ui = root.gameObject.AddComponent<CharacterRebirthUI>();
                ui.openFromWorldOnly = true;
                TMP_Text label;
                ui.openButton = Button(root, "Open Rebirth", "ПЕРЕРОЖДЕНИЕ\n×1.0 XP  ·  1 / 20 ур.", Hex("28CFF2"), Hex("077DBD"), out label);
                ui.hudLabel = label; label.fontSize = label.fontSizeMax = 23;
                Place((RectTransform)ui.openButton.transform, 24, 210, 280, 82);
                ui.openButton.gameObject.SetActive(false);

                var panel = Node("Rebirth Window", root); Fill(panel); ui.panel = panel.gameObject;
                var canvas = panel.gameObject.AddComponent<Canvas>(); canvas.overrideSorting = true; canvas.sortingOrder = 60;
                panel.gameObject.AddComponent<GraphicRaycaster>();
                var backdrop = Surface(panel, "Backdrop", new Color(.025f, .01f, .06f, .8f)); backdrop.raycastTarget = true;
                var safe = Node("SafeArea", panel); Fill(safe);
                var frame = Node("WindowFrame", safe); frame.anchorMin = frame.anchorMax = frame.pivot = Vector2.one * .5f;
                frame.sizeDelta = new Vector2(1120, 540);
                var fit = panel.gameObject.AddComponent<RobloxResponsiveWindow>(); fit.safeArea = safe; fit.designFrame = frame; fit.designSize = frame.sizeDelta;
                var art = Plate(frame, "WindowArt", theme.purpleTop, theme.purpleBottom); Fill(art);
                var motion = panel.gameObject.AddComponent<RobloxWindowMotion>(); motion.target = art; motion.group = art.gameObject.AddComponent<CanvasGroup>();
                var header = Plate(art, "Header", theme.goldTop, theme.goldBottom); Place(header, 16, 16, 1088, 94);
                Label(header, "Title", "ПЕРЕРОЖДЕНИЕ", 55).rectTransform.offsetMax = new Vector2(-105, -8);
                ui.closeButton = Button(header, "Close", "×", Hex("FF6A7B"), Hex("E80729"), out label);
                Place((RectTransform)ui.closeButton.transform, 991, 6, 87, 80); label.fontSize = label.fontSizeMax = 54;

                var body = Node("Body", art); Place(body, 30, 128, 1060, 384); Vertical(body, 14);
                var cards = Node("Multipliers", body); Height(cards, 158);
                var columns = cards.gameObject.AddComponent<HorizontalLayoutGroup>(); columns.spacing = 12;
                columns.childControlWidth = columns.childControlHeight = true; columns.childForceExpandWidth = false; columns.childForceExpandHeight = true;
                var current = Plate(cards, "Current", Hex("54499B"), Hex("30235D"));
                current.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                ui.currentCount = Label(current, "Count", "Сейчас", 30); Place(ui.currentCount.rectTransform, 16, 13, 436, 39);
                ui.currentMultiplier = Label(current, "XP Multiplier", "×1.0 XP", 64, Hex("8AF4FF")); Place(ui.currentMultiplier.rectTransform, 16, 55, 436, 83);
                var arrow = Label(cards, "Arrow", "→", 62, Hex("FFED68"));
                var arrowSize = arrow.gameObject.AddComponent<LayoutElement>(); arrowSize.preferredWidth = 70; arrowSize.flexibleWidth = 0;
                var next = Plate(cards, "After Rebirth", Hex("22D4E2"), Hex("06729D"));
                next.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                ui.nextCount = Label(next, "Count", "После", 30); Place(ui.nextCount.rectTransform, 16, 13, 436, 39);
                ui.nextMultiplier = Label(next, "XP Multiplier", "×1.5 XP", 64, Hex("FFF26A")); Place(ui.nextMultiplier.rectTransform, 16, 55, 436, 83);

                var progress = Plate(body, "Level Requirement", Hex("11355D"), Hex("10223F")); Height(progress, 51);
                ui.levelFill = Surface(progress, "Fill", Hex("08BDE0")); Fill(ui.levelFill.rectTransform, 6);
                ui.levelFill.type = UnityEngine.UI.Image.Type.Filled; ui.levelFill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal; ui.levelFill.fillOrigin = 0; ui.levelFill.fillAmount = .05f;
                ui.levelRequirement = Label(progress, "Level", "УРОВЕНЬ 1 / 20", 29);
                ui.status = Label(body, "Status", "После перерождения уровень будет сброшен.", 28, Hex("F3DFFF")); Height(ui.status.rectTransform, 54);
                ui.rebirthButton = Button(body, "Rebirth", "ПЕРЕРОДИТЬСЯ", Hex("91F426"), Hex("15AE28"), out ui.actionLabel);
                Height((RectTransform)ui.rebirthButton.transform, 74);
                Navigate(ui.closeButton, ui.rebirthButton);

                var confirm = Node("Confirmation", frame); Fill(confirm); ui.confirmation = confirm.gameObject;
                Surface(confirm, "Dim", new Color(.025f, .01f, .06f, .94f)).raycastTarget = true;
                var box = Plate(confirm, "Confirm Surface", theme.purpleTop, theme.purpleBottom); Place(box, 90, 135, 940, 270);
                var warning = Label(box, "Title", "ПОДТВЕРДИТЬ ПЕРЕРОЖДЕНИЕ?", 37, Hex("FFF26A")); Place(warning.rectTransform, 25, 20, 890, 50);
                var explanation = Label(box, "Warning", "После перерождения уровень будет сброшен.", 28); Place(explanation.rectTransform, 30, 84, 880, 50);
                ui.cancelButton = Button(box, "Cancel", "ОТМЕНА", Hex("606A9E"), Hex("353D68"), out label);
                Place((RectTransform)ui.cancelButton.transform, 24, 176, 314, 70);
                ui.confirmButton = Button(box, "Confirm", "ДА, ПЕРЕРОДИТЬСЯ", Hex("91F426"), Hex("15AE28"), out label);
                Place((RectTransform)ui.confirmButton.transform, 358, 176, 558, 70);
                Navigate(ui.cancelButton, ui.confirmButton);
                ui.confirmation.SetActive(false); ui.panel.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root.gameObject, PrefabPath);
            }
            finally { Object.DestroyImmediate(root.gameObject); }
        }
    }
}
