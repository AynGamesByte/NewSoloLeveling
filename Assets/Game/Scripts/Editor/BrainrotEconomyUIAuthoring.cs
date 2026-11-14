using System;
using System.Linq;
using SoloLeveling.Combat;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SoloLeveling.Brainrots.Editor
{
    // One-time, editable uGUI authoring. Does not change the existing combat HUD.
    public static class BrainrotEconomyUIAuthoring
    {
        const string RootName = "Brainrot Economy UI";
        const string RowPath = "Assets/Game/Prefabs/UI/Brainrots/BrainrotListRow.prefab";
        static RobloxUITheme theme;
        static readonly Color Ink = new Color(.055f, .025f, .105f);
        static readonly Color Panel = new Color(.15f, .065f, .29f);
        static readonly Color Green = new Color(.21f, .67f, .19f);
        static readonly Color Blue = new Color(.08f, .44f, .7f);
        static readonly Color Red = new Color(.69f, .12f, .28f);

        public static BrainrotEconomyUI Apply(BrainrotEconomy economy)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("Author brainrot UI in Edit Mode after compilation.");
            if (!economy) throw new ArgumentNullException(nameof(economy));
            var canvas = GameObject.Find("Combat HUD");
            if (!canvas || !canvas.GetComponent<Canvas>()) throw new InvalidOperationException("The existing Combat HUD Canvas is required.");
            var existing = canvas.transform.Find(RootName);
            if (existing)
            {
                var old = existing.GetComponent<BrainrotEconomyUI>();
                if (!old) throw new InvalidOperationException("Existing brainrot UI root has no controller; preserve it for review.");
                old.economy = economy; EditorUtility.SetDirty(old); return old;
            }
            theme = AssetDatabase.LoadAssetAtPath<RobloxUITheme>("Assets/Game/UI/RobloxProgression/RobloxUITheme.asset");
            if (!theme || !theme.surface || !theme.font) throw new InvalidOperationException("Existing Roblox UI theme/font is missing.");
            var rowPrefab = EnsureRowPrefab();
            var root = Node(RootName, canvas.transform); Fill(root);
            Undo.RegisterCreatedObjectUndo(root.gameObject, "Author brainrot economy UI");
            var ui = root.gameObject.AddComponent<BrainrotEconomyUI>();
            ui.economy = economy; ui.playerInput = Object.FindFirstObjectByType<PlayerController>();
            ui.progressionUI = Object.FindFirstObjectByType<CharacterProgressionUI>();
            ui.world = Object.FindFirstObjectByType<BrainrotWorldController>();
            ui.rowPrefab = rowPrefab;
            BuildHud(root, ui); BuildWindow(root, ui);
            EditorUtility.SetDirty(ui);
            EditorSceneManager.MarkSceneDirty(economy.gameObject.scene);
            return ui;
        }

        static BrainrotListRow EnsureRowPrefab()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(RowPath);
            if (existing)
            {
                var existingRow = existing.GetComponent<BrainrotListRow>();
                if (!existingRow) throw new InvalidOperationException("Existing brainrot row prefab lacks its presentation component.");
                return existingRow;
            }
            EnsureFolder("Assets/Game/Prefabs/UI/Brainrots");
            var root = Node("Brainrot List Row", null); root.sizeDelta = new Vector2(320, 88);
            var layout = root.gameObject.AddComponent<LayoutElement>(); layout.preferredHeight = 88; layout.minHeight = 88;
            var row = root.gameObject.AddComponent<BrainrotListRow>();
            row.background = Background(root, Panel, true);
            row.button = root.gameObject.AddComponent<UnityEngine.UI.Button>(); row.button.targetGraphic = row.background;
            var colors = row.button.colors; colors.highlightedColor = new Color(1.35f, 1.3f, 1.5f); colors.selectedColor = new Color(1.5f, 1.4f, 1.8f);
            colors.pressedColor = new Color(.8f, .8f, 1); row.button.colors = colors;
            var iconRect = Node("Icon", root); Anchor(iconRect, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(8, 0), new Vector2(58, 58), new Vector2(0, .5f));
            row.icon = iconRect.gameObject.AddComponent<UnityEngine.UI.Image>(); row.icon.preserveAspect = true; row.icon.raycastTarget = false;
            row.title = Text(root, "Name", "БРЕЙНРОТ", 21);
            Stretch(row.title.rectTransform, new Vector2(0, .48f), Vector2.one, new Vector2(76, 1), new Vector2(-10, -7));
            row.detail = Text(root, "Details", "УР. 1 · $ 1/с", 15);
            Stretch(row.detail.rectTransform, Vector2.zero, new Vector2(1, .48f), new Vector2(76, 5), new Vector2(-10, -1));
            row.detail.textWrappingMode = TextWrappingModes.Normal;
            PrefabUtility.SaveAsPrefabAsset(root.gameObject, RowPath);
            Object.DestroyImmediate(root.gameObject);
            return AssetDatabase.LoadAssetAtPath<GameObject>(RowPath).GetComponent<BrainrotListRow>();
        }

        static void BuildHud(RectTransform root, BrainrotEconomyUI ui)
        {
            var hud = Node("Economy HUD", root);
            Anchor(hud, Vector2.one, Vector2.one, new Vector2(-20, -146), new Vector2(350, 130), Vector2.one);
            Background(hud, new Color(.075f, .035f, .15f, .94f));
            ui.currency = Text(hud, "Currencies", "$ 0    КРИСТАЛЛЫ 0", 21);
            Stretch(ui.currency.rectTransform, new Vector2(0, .62f), Vector2.one, new Vector2(14, 0), new Vector2(-14, -5));
            ui.capacityLabel = Text(hud, "Capacity", "РЮКЗАК 0 / 1", 17);
            Stretch(ui.capacityLabel.rectTransform, new Vector2(0, .37f), new Vector2(1, .65f), new Vector2(14, 0), new Vector2(-14, 0));
            ui.openButton = Button(hud, "Open Brainrots", "[ B ] БРЕЙНРОТЫ", Blue);
            Stretch((RectTransform)ui.openButton.transform, Vector2.zero, new Vector2(1, .36f), new Vector2(8, 6), new Vector2(-8, 0));
            ui.interactionHint = Text(root, "Interaction Hint", "", 23, TextAlignmentOptions.Center);
            Anchor(ui.interactionHint.rectTransform, new Vector2(.5f, .28f), new Vector2(.5f, .28f), Vector2.zero, new Vector2(1000, 84), Vector2.one * .5f);
            ui.interactionHint.textWrappingMode = TextWrappingModes.Normal;
        }

        static void BuildWindow(RectTransform root, BrainrotEconomyUI ui)
        {
            var overlay = Node("Brainrot Window", root); Fill(overlay); ui.panel = overlay.gameObject;
            var canvas = overlay.gameObject.AddComponent<Canvas>(); canvas.overrideSorting = true; canvas.sortingOrder = 75;
            overlay.gameObject.AddComponent<GraphicRaycaster>();
            Background(overlay, new Color(.025f, .01f, .05f, .85f), true);
            var safe = Node("SafeArea", overlay); Fill(safe);
            var frame = Node("WindowFrame", safe);
            Anchor(frame, Vector2.one * .5f, Vector2.one * .5f, Vector2.zero, new Vector2(1280, 780), Vector2.one * .5f);
            var fit = overlay.gameObject.AddComponent<RobloxResponsiveWindow>(); fit.safeArea = safe; fit.designFrame = frame; fit.designSize = new Vector2(1280, 780);
            Background(frame, theme.outline);
            var art = Node("Window Art", frame); Fill(art, 5); Background(art, theme.purpleBottom);
            var top = Node("Header", art);
            Stretch(top, new Vector2(0, 1), Vector2.one, new Vector2(12, -88), new Vector2(-12, -12));
            var image = Background(top, Color.white);
            var gradient = top.gameObject.AddComponent<RobloxUIGradient>(); gradient.top = theme.goldTop; gradient.bottom = theme.goldBottom;
            var title = Text(top, "Title", "БРЕЙНРОТЫ", 37); Stretch(title.rectTransform, Vector2.zero, Vector2.one, new Vector2(22, 4), new Vector2(-104, -4));
            ui.closeButton = Button(top, "Close", "X", Red);
            Anchor((RectTransform)ui.closeButton.transform, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-12, 0), new Vector2(60, 54), new Vector2(1, .5f));
            var tabs = Node("Tabs", art); Stretch(tabs, new Vector2(0, 1), Vector2.one, new Vector2(18, -146), new Vector2(-18, -100));
            Horizontal(tabs, 10);
            ui.inventoryTab = Button(tabs, "Base Tab", "БАЗА И РЮКЗАК", Blue); Flexible((RectTransform)ui.inventoryTab.transform, 1, 46);
            ui.collectionTab = Button(tabs, "Collection Tab", "КОЛЛЕКЦИЯ", new Color(.5f, .18f, .7f)); Flexible((RectTransform)ui.collectionTab.transform, 1, 46);
            var body = Node("Body", art); Stretch(body, Vector2.zero, Vector2.one, new Vector2(18, 110), new Vector2(-18, -160));
            BuildInventoryPage(body, ui); BuildCollectionPage(body, ui);
            var footer = Node("Footer", art); Stretch(footer, Vector2.zero, new Vector2(1, 0), new Vector2(18, 16), new Vector2(-18, 96));
            ui.messageLabel = Text(footer, "Result Message", "База приносит доход только от установленных брейнротов.", 19);
            Stretch(ui.messageLabel.rectTransform, new Vector2(0, .58f), Vector2.one, new Vector2(4, 0), new Vector2(-4, 0));
            var actions = Node("Actions", footer); Stretch(actions, Vector2.zero, new Vector2(1, .55f), Vector2.zero, Vector2.zero); Horizontal(actions, 12);
            ui.collectAllButton = Button(actions, "Collect All", "СОБРАТЬ ВСЁ", Green); Flexible((RectTransform)ui.collectAllButton.transform, 1, 42);
            ui.capacityButton = Button(actions, "Upgrade Capacity", "+ МЕСТО В РЮКЗАКЕ", Blue); Flexible((RectTransform)ui.capacityButton.transform, 1, 42);
            BuildConfirmation(overlay, ui);
            overlay.gameObject.SetActive(false);
        }

        static void BuildInventoryPage(RectTransform parent, BrainrotEconomyUI ui)
        {
            var page = Node("Inventory And Pens", parent); Fill(page); ui.inventoryPage = page.gameObject; Horizontal(page, 12);
            var inventory = Column(page, "Inventory", .9f); Label(inventory, "РЮКЗАК", 26, 30);
            ui.inventoryContent = Scroll(inventory, "Inventory Scroll");
            var instructions = Text(inventory, "Carry Instructions", "Победите брейнрота → удерживайте E рядом с добычей → установите на базе.", 17);
            instructions.textWrappingMode = TextWrappingModes.Normal; Height(instructions.rectTransform, 76);
            var pens = Column(page, "Pens", .9f); Label(pens, "ЗАГОНЫ БАЗЫ", 26, 30);
            ui.slotContent = Scroll(pens, "Pens Scroll");
            var penInstructions = Text(pens, "Pen Instructions", "Рядом с загоном: E — установить / забрать\nY — доход · U — улучшить · F — меню", 16);
            penInstructions.textWrappingMode = TextWrappingModes.Normal; Height(penInstructions.rectTransform, 76);
            var details = Column(page, "Selected Details", 1.18f); Label(details, "УПРАВЛЕНИЕ", 26, 30);
            ui.inventorySummary = Text(details, "Inventory Summary", "РЮКЗАК ПУСТ", 19); ui.inventorySummary.textWrappingMode = TextWrappingModes.Normal; Height(ui.inventorySummary.rectTransform, 88);
            var inventoryActions = Row(details, "Inventory Actions", 40);
            ui.dropButton = Button(inventoryActions, "Drop", "ВЫБРОСИТЬ", Blue); Flexible((RectTransform)ui.dropButton.transform);
            ui.sellInventoryButton = Button(inventoryActions, "Sell Inventory", "ПРОДАТЬ", Red); Flexible((RectTransform)ui.sellInventoryButton.transform);
            ui.slotSummary = Text(details, "Pen Summary", "ВЫБЕРИТЕ ЗАГОН", 19); ui.slotSummary.textWrappingMode = TextWrappingModes.Normal; Height(ui.slotSummary.rectTransform, 128);
            ui.placeButton = Button(details, "Place Or Swap", "УСТАНОВИТЬ / ОБМЕНЯТЬ", Blue); Height((RectTransform)ui.placeButton.transform, 42);
            var takeActions = Row(details, "Take And Collect", 40);
            ui.takeButton = Button(takeActions, "Take", "ЗАБРАТЬ", Blue); Flexible((RectTransform)ui.takeButton.transform);
            ui.collectButton = Button(takeActions, "Collect", "СОБРАТЬ", Green); Flexible((RectTransform)ui.collectButton.transform);
            var slotActions = Row(details, "Upgrade And Sell", 46);
            ui.upgradeButton = Button(slotActions, "Upgrade", "УЛУЧШИТЬ", Green); Flexible((RectTransform)ui.upgradeButton.transform, 1.35f);
            ui.sellSlotButton = Button(slotActions, "Sell Pen", "ПРОДАТЬ", Red); Flexible((RectTransform)ui.sellSlotButton.transform, .8f);
        }

        static void BuildCollectionPage(RectTransform parent, BrainrotEconomyUI ui)
        {
            var page = Node("Collection", parent); Fill(page); ui.collectionPage = page.gameObject; Horizontal(page, 14);
            var list = Column(page, "Discovered Brainrots", 2);
            ui.collectionSummary = Text(list, "Progress", "ОТКРЫТО 0 / 87", 21); ui.collectionSummary.textWrappingMode = TextWrappingModes.Normal; Height(ui.collectionSummary.rectTransform, 56);
            ui.collectionContent = Scroll(list, "Collection Scroll");
            var rewards = Column(page, "Rarity Rewards", 1); Label(rewards, "ЗА ПОЛНЫЙ НАБОР", 24, 30);
            ui.rewardButtons = new UnityEngine.UI.Button[7]; ui.rewardLabels = new TMP_Text[7];
            for (int i = 0; i < 7; i++)
            {
                var button = Button(rewards, "Rarity Reward " + i, BrainrotEconomyUI.RarityName((BrainrotRarity)i), Blue);
                Height((RectTransform)button.transform, 55);
                ui.rewardButtons[i] = button; ui.rewardLabels[i] = button.GetComponentInChildren<TMP_Text>();
                ui.rewardLabels[i].fontSize = 17; ui.rewardLabels[i].fontSizeMax = 17; ui.rewardLabels[i].fontSizeMin = 15;
                ui.rewardLabels[i].textWrappingMode = TextWrappingModes.Normal;
            }
            page.gameObject.SetActive(false);
        }

        static void BuildConfirmation(RectTransform parent, BrainrotEconomyUI ui)
        {
            var overlay = Node("Sale Confirmation", parent); Fill(overlay); ui.confirmation = overlay.gameObject;
            Background(overlay, new Color(.025f, .01f, .05f, .9f), true);
            var safe = Node("SafeArea", overlay); Fill(safe);
            var box = Node("Confirmation Box", safe);
            Anchor(box, Vector2.one * .5f, Vector2.one * .5f, Vector2.zero, new Vector2(680, 350), Vector2.one * .5f);
            Background(box, Panel);
            var fit = overlay.gameObject.AddComponent<RobloxResponsiveWindow>(); fit.safeArea = safe; fit.designFrame = box; fit.designSize = new Vector2(680, 350);
            ui.confirmationLabel = Text(box, "Confirmation", "ПРОДАТЬ БРЕЙНРОТА?", 25, TextAlignmentOptions.Center);
            Stretch(ui.confirmationLabel.rectTransform, new Vector2(0, .3f), Vector2.one, new Vector2(22, 0), new Vector2(-22, -18));
            ui.confirmationLabel.textWrappingMode = TextWrappingModes.Normal;
            var buttons = Node("Confirm Actions", box); Stretch(buttons, Vector2.zero, new Vector2(1, .25f), new Vector2(22, 22), new Vector2(-22, 0));
            Horizontal(buttons, 14);
            ui.cancelButton = Button(buttons, "Cancel", "ОСТАВИТЬ", Blue); Flexible((RectTransform)ui.cancelButton.transform);
            ui.confirmButton = Button(buttons, "Confirm", "ПРОДАТЬ", Red); Flexible((RectTransform)ui.confirmButton.transform);
            overlay.gameObject.SetActive(false);
        }

        static RectTransform Column(Transform parent, string name, float flex)
        {
            var rect = Node(name, parent); Background(rect, new Color(.075f, .03f, .16f, .85f)); Flexible(rect, flex);
            var group = rect.gameObject.AddComponent<VerticalLayoutGroup>(); group.padding = new RectOffset(10, 10, 8, 8); group.spacing = 8;
            group.childControlWidth = group.childControlHeight = true; group.childForceExpandWidth = true; group.childForceExpandHeight = false;
            return rect;
        }
        static RectTransform Row(Transform parent, string name, float height)
        { var rect = Node(name, parent); Height(rect, height); Horizontal(rect, 8); return rect; }
        static void Horizontal(RectTransform rect, float spacing)
        {
            var group = rect.gameObject.AddComponent<HorizontalLayoutGroup>(); group.spacing = spacing;
            group.childControlWidth = group.childControlHeight = true; group.childForceExpandWidth = true; group.childForceExpandHeight = true;
        }
        static void Label(Transform parent, string value, float size, float height)
        { var text = Text(parent, value, value, size); Height(text.rectTransform, height); }
        static RectTransform Scroll(Transform parent, string name)
        {
            var root = Node(name, parent); var size = root.gameObject.AddComponent<LayoutElement>(); size.flexibleHeight = 1; size.minHeight = 60;
            var scroll = root.gameObject.AddComponent<ScrollRect>(); scroll.horizontal = false; scroll.vertical = true; scroll.scrollSensitivity = 28;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var viewport = Node("Viewport", root); Fill(viewport);
            Background(viewport, new Color(1, 1, 1, .01f), true); var mask = viewport.gameObject.AddComponent<Mask>(); mask.showMaskGraphic = false;
            var content = Node("Content", viewport); content.anchorMin = new Vector2(0, 1); content.anchorMax = Vector2.one; content.pivot = new Vector2(.5f, 1);
            content.anchoredPosition = Vector2.zero; content.sizeDelta = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>(); layout.spacing = 7;
            layout.childControlWidth = layout.childControlHeight = true; layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>(); fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport; scroll.content = content; return content;
        }
        static UnityEngine.UI.Button Button(Transform parent, string name, string value, Color color)
        {
            var rect = Node(name, parent); var image = Background(rect, color, true);
            var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic = image;
            var colors = button.colors; colors.highlightedColor = new Color(1.2f, 1.2f, 1.15f); colors.selectedColor = new Color(1.35f, 1.25f, 1.05f);
            colors.pressedColor = new Color(.75f, .75f, .85f); colors.disabledColor = new Color(.4f, .36f, .45f, .8f); button.colors = colors;
            var text = Text(rect, "Label", value, 20, TextAlignmentOptions.Center); Fill(text.rectTransform, 5); text.textWrappingMode = TextWrappingModes.Normal;
            return button;
        }
        static UnityEngine.UI.Image Background(RectTransform rect, Color color, bool raycast = false)
        {
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>(); image.sprite = theme.surface;
            image.type = UnityEngine.UI.Image.Type.Sliced; image.color = color; image.raycastTarget = raycast; return image;
        }
        static TMP_Text Text(Transform parent, string name, string value, float size, TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft)
        {
            var rect = Node(name, parent); var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = theme.font; if (theme.outlinedText) text.fontSharedMaterial = theme.outlinedText;
            text.text = value; text.color = Color.white; text.fontSize = size; text.fontSizeMax = size; text.fontSizeMin = size * .8f;
            text.enableAutoSizing = true; text.alignment = alignment; text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis; text.raycastTarget = false; text.extraPadding = true; return text;
        }
        static RectTransform Node(string name, Transform parent)
        {
            var result = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            if (parent) result.SetParent(parent, false); return result;
        }
        static void Fill(RectTransform rect, float inset = 0)
        { Stretch(rect, Vector2.zero, Vector2.one, Vector2.one * inset, Vector2.one * -inset); }
        static void Stretch(RectTransform rect, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        { rect.anchorMin = min; rect.anchorMax = max; rect.pivot = Vector2.one * .5f; rect.offsetMin = offsetMin; rect.offsetMax = offsetMax; }
        static void Anchor(RectTransform rect, Vector2 min, Vector2 max, Vector2 position, Vector2 size, Vector2 pivot)
        { rect.anchorMin = min; rect.anchorMax = max; rect.pivot = pivot; rect.anchoredPosition = position; rect.sizeDelta = size; }
        static void Height(RectTransform rect, float height)
        { var item = rect.gameObject.GetComponent<LayoutElement>() ?? rect.gameObject.AddComponent<LayoutElement>(); item.preferredHeight = height; item.minHeight = height; }
        static void Flexible(RectTransform rect, float width = 1, float height = -1)
        {
            var item = rect.gameObject.GetComponent<LayoutElement>() ?? rect.gameObject.AddComponent<LayoutElement>(); item.flexibleWidth = width;
            if (height >= 0) { item.preferredHeight = height; item.minHeight = height; }
        }
        static void EnsureFolder(string path)
        {
            string current = "Assets";
            foreach (string part in path.Split('/').Skip(1))
            { string next = current + "/" + part; if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, part); current = next; }
        }
    }
}
