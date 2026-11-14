using System;
using System.Linq;
using SoloLeveling.Combat;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SoloLeveling.Brainrots.Editor
{
    // Static UI authoring only. Existing combat HUD and previously authored assets are preserved.
    public static class BrainrotPolishUIAuthoring
    {
        public const string RootName = "Brainrot Hotbar";
        public const string HotbarPrefabPath = "Assets/Game/Prefabs/UI/Brainrots/BrainrotHotbar.prefab";
        public const string InfoPrefabPath = "Assets/Game/Prefabs/UI/Brainrots/WordlUI_BR_INFO.prefab";
        public const string PromptPrefabPath = "Assets/Game/Prefabs/UI/Brainrots/BrainrotInteractionPrompt.prefab";
        static RobloxUITheme theme;

        public static BrainrotHotbarUI Apply(BrainrotEconomy economy)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("Author brainrot UI in idle Edit Mode.");
            if (!economy) throw new ArgumentNullException(nameof(economy));
            var canvas = GameObject.Find("Combat HUD");
            if (!canvas || !canvas.GetComponent<Canvas>()) throw new InvalidOperationException("The existing Combat HUD Canvas is required.");
            LoadTheme();
            EnsureInfoPrefab();
            var existing = canvas.transform.Find(RootName);
            BrainrotHotbarUI ui;
            if (existing)
            {
                ui = existing.GetComponent<BrainrotHotbarUI>();
                if (!ui) throw new InvalidOperationException("Existing hotbar hierarchy has no view; preserve manual edits.");
            }
            else
            {
                var prefab = EnsureHotbarPrefab();
                var root = (GameObject)PrefabUtility.InstantiatePrefab(prefab, canvas.transform);
                root.name = RootName;
                Undo.RegisterCreatedObjectUndo(root, "Author five brainrot slots and E prompt");
                ui = root.GetComponent<BrainrotHotbarUI>();
            }
            ui.economy = economy;
            ui.playerInput = Object.FindFirstObjectByType<PlayerController>();
            EditorUtility.SetDirty(ui);
            PrefabUtility.RecordPrefabInstancePropertyModifications(ui);
            EditorSceneManager.MarkSceneDirty(economy.gameObject.scene);
            return ui;
        }

        static void LoadTheme()
        {
            theme = AssetDatabase.LoadAssetAtPath<RobloxUITheme>("Assets/Game/UI/RobloxProgression/RobloxUITheme.asset");
            if (!theme || !theme.font || !theme.surface) throw new InvalidOperationException("Existing Roblox UI theme/font is missing.");
            EnsureFolder("Assets/Game/Prefabs/UI/Brainrots");
        }

        static GameObject EnsureHotbarPrefab()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(HotbarPrefabPath);
            if (existing) return existing;
            var root = Node(RootName, null); Fill(root);
            try
            {
                var ui = root.gameObject.AddComponent<BrainrotHotbarUI>();
                var bar = Node("Five Carry Slots", root);
                Anchor(bar, new Vector2(.5f, 0), new Vector2(0, 16), new Vector2(550, 120), new Vector2(.5f, 0));
                var caption = UIText(bar, "Selection Hint", "Z / X — ВЫБРАТЬ    ·    УДЕРЖИВАЙ E — ДЕЙСТВИЕ", 15);
                Stretch(caption.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 21));
                var cells = Node("Cells", bar);
                Stretch(cells, Vector2.zero, Vector2.one, new Vector2(0, 26), Vector2.zero);
                var layout = cells.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                layout.spacing = 9; layout.childControlWidth = layout.childControlHeight = true;
                layout.childForceExpandWidth = layout.childForceExpandHeight = true;
                ui.slots = new BrainrotHotbarSlot[5];
                for (int i = 0; i < 5; i++)
                {
                    var cell = Node("Slot " + (i + 1), cells);
                    var size = cell.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
                    size.flexibleWidth = 1; size.minWidth = 70;
                    var slot = cell.gameObject.AddComponent<BrainrotHotbarSlot>();
                    slot.outline = Background(cell, slot.idleColor);
                    var inner = Node("Inner", cell); Fill(inner, 3);
                    Background(inner, new Color(.04f, .055f, .075f, .91f));
                    var number = UIText(inner, "Slot Number", (i + 1).ToString(), 13, TextAlignmentOptions.TopLeft);
                    Stretch(number.rectTransform, Vector2.zero, Vector2.one, new Vector2(7, 4), new Vector2(-5, -3));
                    number.color = new Color(.68f, .73f, .81f);
                    var icon = Node("Icon", inner);
                    Anchor(icon, new Vector2(.5f, .66f), Vector2.zero, new Vector2(49, 49), Vector2.one * .5f);
                    slot.icon = icon.gameObject.AddComponent<UnityEngine.UI.Image>();
                    slot.icon.preserveAspect = true; slot.icon.raycastTarget = false; slot.icon.enabled = false;
                    slot.title = UIText(inner, "Name", "Пусто", 14);
                    slot.title.textWrappingMode = TextWrappingModes.Normal;
                    Stretch(slot.title.rectTransform, Vector2.zero, new Vector2(1, .32f), new Vector2(5, 3), new Vector2(-5, 0));
                    ui.slots[i] = slot;
                }
                ui.message = UIText(root, "Interaction Message", "", 24);
                Anchor(ui.message.rectTransform, new Vector2(.5f, 0), new Vector2(0, 174), new Vector2(820, 44), Vector2.one * .5f);
                var promptPrefab = EnsurePromptPrefab();
                var prompt = (GameObject)PrefabUtility.InstantiatePrefab(promptPrefab, root);
                ui.prompt = prompt.transform as RectTransform;
                ui.promptGroup = prompt.GetComponent<CanvasGroup>();
                ui.promptAction = prompt.transform.Find("Action").GetComponent<TMP_Text>();
                ui.holdProgress = prompt.transform.Find("Hold Track/Hold Progress").GetComponent<UnityEngine.UI.Image>();
                prompt.SetActive(false);
                return PrefabUtility.SaveAsPrefabAsset(root.gameObject, HotbarPrefabPath);
            }
            finally { Object.DestroyImmediate(root.gameObject); }
        }

        static GameObject EnsurePromptPrefab()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PromptPrefabPath);
            if (existing) return existing;
            var root = Node("Brainrot Interaction Prompt", null);
            Anchor(root, Vector2.one * .5f, Vector2.zero, new Vector2(335, 76), Vector2.one * .5f);
            try
            {
                Background(root, new Color(.025f, .035f, .045f, .78f));
                var group = root.gameObject.AddComponent<CanvasGroup>();
                group.interactable = false; group.blocksRaycasts = false;
                var key = Node("E Key", root);
                Anchor(key, new Vector2(0, .5f), new Vector2(9, 0), new Vector2(55, 55), new Vector2(0, .5f));
                Background(key, new Color(.15f, .17f, .19f, .98f));
                var face = Node("Key Face", key); Fill(face, 4);
                Background(face, new Color(.40f, .43f, .46f, .98f));
                var keyText = UIText(face, "Key Text", "E", 38); Fill(keyText.rectTransform);
                var action = UIText(root, "Action", "Взять", 32, TextAlignmentOptions.MidlineLeft);
                Stretch(action.rectTransform, Vector2.zero, Vector2.one, new Vector2(79, 6), new Vector2(-13, -5));
                var track = Node("Hold Track", root);
                Stretch(track, Vector2.zero, new Vector2(1, 0), new Vector2(7, 3), new Vector2(-7, 8));
                Background(track, new Color(0, 0, 0, .4f));
                var fill = Node("Hold Progress", track); Fill(fill);
                var image = Background(fill, new Color(.4f, 1, .28f));
                image.type = UnityEngine.UI.Image.Type.Filled;
                image.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal; image.fillOrigin = 0; image.fillAmount = 0;
                return PrefabUtility.SaveAsPrefabAsset(root.gameObject, PromptPrefabPath);
            }
            finally { Object.DestroyImmediate(root.gameObject); }
        }

        public static BrainrotInfoView EnsureInfoPrefab()
        {
            if (!theme) LoadTheme();
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(InfoPrefabPath);
            if (existing) return existing.GetComponent<BrainrotInfoView>();
            var root = new GameObject("WordlUI_BR_INFO");
            try
            {
                var info = root.AddComponent<BrainrotInfoView>();
                info.nameText = WorldText(root.transform, "BR_NAME", "Брейнрот", 3.4f, .42f, 5.5f, .42f, Color.white);
                info.rarityText = WorldText(root.transform, "BR_RARITY", "Обычный", 2.9f, 0, 5.2f, .36f, Color.white);
                info.incomeText = WorldText(root.transform, "BR_INCOME", "1.11 опыта/с", 4.4f, -.45f, 5.5f, .55f, new Color(.2f, 1, .1f));
                info.ttlText = WorldText(root.transform, "BR_TTL", "120 с", 3.6f, .92f, 4, .45f, new Color(1, .16f, .12f));
                info.ttlText.gameObject.SetActive(false);
                return PrefabUtility.SaveAsPrefabAsset(root, InfoPrefabPath).GetComponent<BrainrotInfoView>();
            }
            finally { Object.DestroyImmediate(root); }
        }

        static TMP_Text WorldText(Transform parent, string name, string value, float size, float y, float width, float height, Color color)
        {
            var rect = Node(name, parent); rect.localPosition = new Vector3(0, y, 0); rect.sizeDelta = new Vector2(width, height);
            var text = rect.gameObject.AddComponent<TextMeshPro>();
            Style(text, value, size, TextAlignmentOptions.Center); text.color = color;
            var renderer = text.GetComponent<MeshRenderer>(); renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return text;
        }
        static TMP_Text UIText(Transform parent, string name, string value, float size, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            var rect = Node(name, parent);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>(); Style(text, value, size, alignment); return text;
        }
        static void Style(TMP_Text text, string value, float size, TextAlignmentOptions alignment)
        {
            text.font = theme.font; if (theme.outlinedText) text.fontSharedMaterial = theme.outlinedText;
            text.text = value; text.fontSize = size; text.fontSizeMax = size; text.fontSizeMin = size * .72f;
            text.enableAutoSizing = true; text.alignment = alignment; text.color = Color.white;
            text.textWrappingMode = TextWrappingModes.NoWrap; text.overflowMode = TextOverflowModes.Ellipsis;
            text.raycastTarget = false; text.extraPadding = true;
        }
        static UnityEngine.UI.Image Background(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.sprite = theme.surface; image.type = UnityEngine.UI.Image.Type.Sliced;
            image.color = color; image.raycastTarget = false; return image;
        }
        static RectTransform Node(string name, Transform parent)
        {
            var result = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            if (parent) result.SetParent(parent, false); return result;
        }
        static void Fill(RectTransform rect, float inset = 0)
            => Stretch(rect, Vector2.zero, Vector2.one, Vector2.one * inset, -Vector2.one * inset);
        static void Stretch(RectTransform rect, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        { rect.anchorMin = min; rect.anchorMax = max; rect.pivot = Vector2.one * .5f; rect.offsetMin = offsetMin; rect.offsetMax = offsetMax; }
        static void Anchor(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size, Vector2 pivot)
        { rect.anchorMin = rect.anchorMax = anchor; rect.anchoredPosition = position; rect.sizeDelta = size; rect.pivot = pivot; }
        static void EnsureFolder(string path)
        {
            string current = "Assets";
            foreach (string part in path.Split('/').Skip(1))
            { string next = current + "/" + part; if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, part); current = next; }
        }
    }
}
