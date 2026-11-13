using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static class RobloxProgressionSetup
    {
        const string Root = "Assets/Game/UI/RobloxProgression";
        const string Prefabs = "Assets/Game/Prefabs/UI/Roblox";
        const string WindowPath = Prefabs + "/ProgressionWindow.prefab";
        static RobloxUITheme theme;
        static readonly string[] IconNames = { "Strength", "Dexterity", "Posture", "Vitality", "Points", "AttackSpeed" };
        static Color Hex(string value) { ColorUtility.TryParseHtmlString("#" + value, out var color); return color; }

        [MenuItem("Tools/RPG/Roblox UI/Author Progression Window")]
        public static void Apply()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var ui = Object.FindFirstObjectByType<CharacterProgressionUI>();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty || scene.path != "Assets/Game/Scenes/ForestTest.unity")
                throw new InvalidOperationException("Open saved ForestTest in Edit Mode.");
            if (!ui || !ui.panel || ui.styledView) throw new InvalidOperationException("Expected the existing unstyled progression window.");
            Directory.CreateDirectory("Library/RobloxProgression");
            File.Copy(scene.path, "Library/RobloxProgression/ForestTest.BeforeUI.unity", false);
            EnsureFolders(Root); EnsureFolders(Prefabs);
            theme = BuildTheme();
            BuildPanelPrefab(); BuildButtonPrefab(); BuildRowPrefab(); BuildWindowPrefab();
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(WindowPath), ui.transform);
            Undo.RegisterCreatedObjectUndo(instance, "Author Roblox progression window");
            var view = instance.GetComponent<RobloxProgressionView>();
            Undo.RecordObject(ui, "Connect styled progression presentation");
            ui.panel.SetActive(false);
            ui.panel = instance; ui.styledView = view;
            ui.strengthButton = view.strength.upgradeButton; ui.dexterityButton = view.dexterity.upgradeButton;
            ui.postureButton = view.posture.upgradeButton; ui.vitalityButton = view.vitality.upgradeButton;
            ui.closeButton = instance.transform.Find("SafeArea/WindowFrame/WindowArt/Header/Close").GetComponent<UnityEngine.UI.Button>();
            ui.testProgressionButton = instance.transform.Find("SafeArea/WindowFrame/WindowArt/TestLevelBoost").GetComponent<UnityEngine.UI.Button>();
            instance.SetActive(false);
            EditorUtility.SetDirty(ui);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Authored reusable Roblox progression window; original hidden window and gameplay models preserved.");
        }

        static void EnsureFolders(string path)
        {
            string current = "Assets";
            foreach (string part in path.Split('/').Skip(1))
            { string next = current + "/" + part; if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, part); current = next; }
        }

        static RobloxUITheme BuildTheme()
        {
            var existing = AssetDatabase.LoadAssetAtPath<RobloxUITheme>(Root + "/RobloxUITheme.asset");
            if (existing) return existing;
            var result = ScriptableObject.CreateInstance<RobloxUITheme>();
            var original = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Square_Rounded.png");
            if (!original) throw new InvalidOperationException("The user's Square_Rounded sprite is required.");
            result.surface = Sprite.Create(original.texture, original.rect, new Vector2(.5f, .5f), original.pixelsPerUnit,
                0, SpriteMeshType.FullRect, new Vector4(22, 22, 22, 22));
            result.surface.name = "Shared Rounded Surface";
            AssetDatabase.CreateAsset(result.surface, Root + "/SharedRoundedSurface.asset");
            result.icons = new Sprite[IconNames.Length];
            for (int i = 0; i < IconNames.Length; i++)
            {
                string path = Root + "/Art/" + IconNames[i] + ".png";
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                if (!importer) throw new InvalidOperationException("Missing icon " + path);
                importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false; importer.alphaIsTransparency = true; importer.maxTextureSize = 512;
                importer.textureCompression = TextureImporterCompression.CompressedHQ; importer.npotScale = TextureImporterNPOTScale.None;
                importer.SaveAndReimport();
                result.icons[i] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            var source = AssetDatabase.LoadAssetAtPath<Font>("Assets/Feel/MMTools/Demos/MMTween/Fonts/Lato/TTF/Lato-Black.ttf");
            var font = TMP_FontAsset.CreateFontAsset(source, 72, 12, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, false);
            font.name = "Roblox Lato Black Cyrillic";
            string glyphs = new string(Enumerable.Range(32, 95).Select(c => (char)c).ToArray())
                + "АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюя×→·…— ";
            if (!font.TryAddCharacters(glyphs, out string missing)) Debug.LogWarning("UI font missing glyphs: " + missing);
            font.atlasPopulationMode = AtlasPopulationMode.Static;
            AssetDatabase.CreateAsset(font, Root + "/RobloxCyrillic.asset");
            font.material.name = "Roblox Cyrillic Base"; AssetDatabase.AddObjectToAsset(font.material, font);
            foreach (var texture in font.atlasTextures) { texture.name = "Roblox Cyrillic SDF"; AssetDatabase.AddObjectToAsset(texture, font); }
            result.font = font;
            result.outlinedText = new Material(font.material) { name = "Roblox Outlined Text" };
            result.outlinedText.EnableKeyword("OUTLINE_ON"); result.outlinedText.EnableKeyword("UNDERLAY_ON");
            result.outlinedText.SetFloat("_FaceDilate", .2f); result.outlinedText.SetFloat("_OutlineWidth", .16f); result.outlinedText.SetColor("_OutlineColor", Hex("10071F"));
            result.outlinedText.SetColor("_UnderlayColor", Hex("10071F")); result.outlinedText.SetFloat("_UnderlayOffsetY", -.65f);
            result.outlinedText.SetFloat("_UnderlayDilate", .12f); result.outlinedText.SetFloat("_UnderlaySoftness", .03f);
            AssetDatabase.CreateAsset(result.outlinedText, Root + "/RobloxOutlinedText.mat");
            result.outline = Hex("10071F"); result.purpleTop = Hex("661BC4"); result.purpleBottom = Hex("390879");
            result.goldTop = Hex("FFF25B"); result.goldBottom = Hex("FFB20B");
            result.rowTop = new[] { Hex("FFE747"), Hex("24F0FF"), Hex("E87AFF"), Hex("FF78B7") };
            result.rowBottom = new[] { Hex("FF9A09"), Hex("009DEB"), Hex("A52EED"), Hex("F62580") };
            AssetDatabase.CreateAsset(result, Root + "/RobloxUITheme.asset");
            AssetDatabase.SaveAssets(); return result;
        }

        static RectTransform Node(string name, Transform parent = null)
        {
            var node = new GameObject(name, typeof(RectTransform));
            if (parent) node.transform.SetParent(parent, false);
            return (RectTransform)node.transform;
        }

        static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(width, height);
        }

        static void Fill(RectTransform rect, float inset = 0)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.pivot = Vector2.one * .5f;
            rect.offsetMin = Vector2.one * inset; rect.offsetMax = Vector2.one * -inset;
        }

        static UnityEngine.UI.Image Surface(Transform parent, string name, float x, float y, float width, float height, Color color)
        {
            var rect = Node(name, parent); Place(rect, x, y, width, height);
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>(); image.sprite = theme.surface;
            image.type = UnityEngine.UI.Image.Type.Sliced; image.pixelsPerUnitMultiplier = 1.1f; image.color = color; image.raycastTarget = false;
            return image;
        }

        static void Gradient(UnityEngine.UI.Image image, Color top, Color bottom)
        { image.color = Color.white; var effect = image.gameObject.AddComponent<RobloxUIGradient>(); effect.top = top; effect.bottom = bottom; }

        static void Studs(Transform parent, float width, float height, Color tint, float alpha = .28f, float spacing = 36)
        {
            var rect = Node("Studs", parent); Place(rect, 12, 10, width - 24, height - 20);
            var studs = rect.gameObject.AddComponent<RobloxStudPattern>(); studs.surfaceSprite = theme.surface;
            studs.color = new Color(tint.r, tint.g, tint.b, alpha); studs.spacing = spacing; studs.studSize = 14; studs.raycastTarget = false;
        }

        static RectTransform Plate(Transform parent, string name, float width, float height, Color top, Color bottom, bool studs = true)
        {
            var root = Node(name, parent); root.sizeDelta = new Vector2(width, height);
            Surface(root, "Shadow", 0, 8, width, height, theme.outline);
            Surface(root, "Outline", 0, 0, width, height, theme.outline);
            Surface(root, "Rim", 5, 5, width - 10, height - 10, Color.Lerp(top, Color.white, .38f));
            var face = Surface(root, "Face", 10, 10, width - 20, height - 20, top); Gradient(face, top, bottom);
            if (studs) Studs(root, width, height, Color.Lerp(top, Color.white, .15f), name == "Window Surface" ? .18f : .28f);
            Surface(root, "Top Shine", 20, 11, width - 40, 3, new Color(1, 1, 1, .45f));
            return root;
        }

        static TextMeshProUGUI Text(Transform parent, string name, string value, float x, float y, float width, float height, float size,
            TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft, Color? tint = null)
        {
            var rect = Node(name, parent); Place(rect, x, y, width, height);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>(); label.font = theme.font; label.fontSharedMaterial = theme.outlinedText;
            label.text = value; label.fontSize = size; label.color = tint ?? Color.white; label.alignment = alignment;
            label.enableWordWrapping = false; label.overflowMode = TextOverflowModes.Ellipsis; label.raycastTarget = false;
            label.enableAutoSizing = true; label.fontSizeMax = size; label.fontSizeMin = size * .72f;
            label.extraPadding = true; return label;
        }

        static UnityEngine.UI.Image Icon(Transform parent, int index, float x, float y, float size)
        {
            var image = Surface(parent, IconNames[index] + " Icon", x, y, size, size, Color.white);
            image.sprite = theme.icons[index]; image.type = UnityEngine.UI.Image.Type.Simple; image.preserveAspect = true; return image;
        }

        static void Save(GameObject root, string path)
        { PrefabUtility.SaveAsPrefabAsset(root, path); Object.DestroyImmediate(root); }

        static void BuildPanelPrefab()
        {
            var panel = Plate(null, "Roblox Panel", 344, 132, theme.purpleTop, theme.purpleBottom);
            Save(panel.gameObject, Prefabs + "/Panel.prefab");
        }

        static void BuildButtonPrefab()
        {
            var root = Node("Roblox Action Button"); root.sizeDelta = new Vector2(110, 110);
            var hit = root.gameObject.AddComponent<UnityEngine.UI.Image>(); hit.sprite = theme.surface; hit.type = UnityEngine.UI.Image.Type.Sliced;
            hit.color = Color.clear;
            var button = root.gameObject.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic = hit; button.transition = Selectable.Transition.None;
            var art = Node("Visual", root); Fill(art);
            var plate = Plate(art, "Button Plate", 110, 104, Hex("80FF17"), Hex("04B900")); Place(plate, 0, 0, 110, 104);
            Surface(plate, "Glint", 16, 14, 20, 9, new Color(1, 1, 1, .9f));
            Text(plate, "Symbol", "+", 9, 4, 92, 88, 80, TextAlignmentOptions.Center);
            var group = art.gameObject.AddComponent<CanvasGroup>();
            var feedback = root.gameObject.AddComponent<RobloxButtonFeedback>(); feedback.button = button; feedback.visual = art; feedback.visualGroup = group;
            Save(root.gameObject, Prefabs + "/ActionButton.prefab");
        }

        static UnityEngine.UI.Button Button(Transform parent, string name, float x, float y, float size = 110)
        {
            var root = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/ActionButton.prefab"), parent);
            root.name = name; Place((RectTransform)root.transform, x, y, 110, 110); root.transform.localScale = Vector3.one * (size / 110);
            return root.GetComponent<UnityEngine.UI.Button>();
        }

        static void BuildRowPrefab()
        {
            var root = Node("Roblox Stat Row"); root.sizeDelta = new Vector2(924, 144);
            root.gameObject.AddComponent<LayoutElement>().preferredHeight = 144;
            var art = Node("Visual", root); Fill(art);
            var plate = Plate(art, "Plate", 924, 144, theme.rowTop[0], theme.rowBottom[0]); Place(plate, 0, 0, 924, 144);
            Icon(plate, 0, 19, 16, 112);
            Text(plate, "Title", "СИЛА", 145, 17, 470, 59, 48);
            Text(plate, "Description", "Урон по врагам", 147, 79, 425, 39, 28);
            Surface(plate, "Rank Badge", 663, 19, 130, 40, Hex("190D2C"));
            var row = root.gameObject.AddComponent<RobloxStatRow>();
            row.rank = Text(plate, "Rank", "УР. 10", 668, 17, 120, 40, 26, TextAlignmentOptions.Center);
            row.preview = Text(plate, "Preview", "×1.00 → <color=#9AFF28>×1.02</color>", 570, 73, 229, 49, 35, TextAlignmentOptions.MidlineRight);
            row.upgradeButton = Button(plate, "Upgrade", 807, 18, 105);
            var flash = Surface(art, "Upgrade Flash", 10, 10, 904, 124, new Color(1, 1, 1, .42f));
            var flashGroup = flash.gameObject.AddComponent<CanvasGroup>(); flashGroup.alpha = 0;
            row.upgradeFeedback = root.gameObject.AddComponent<RobloxUpgradePulse>(); row.upgradeFeedback.target = art; row.upgradeFeedback.flash = flashGroup;
            Save(root.gameObject, Prefabs + "/StatRow.prefab");
        }

        static void Vertical(RectTransform rect, float spacing)
        {
            var layout = rect.gameObject.AddComponent<VerticalLayoutGroup>(); layout.spacing = spacing;
            layout.childControlWidth = true; layout.childControlHeight = true;
            layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
        }

        static void Height(RectTransform rect, float height) => rect.gameObject.AddComponent<LayoutElement>().preferredHeight = height;

        static void BuildWindowPrefab()
        {
            var overlay = Node("Roblox Progression"); Fill(overlay);
            var canvas = overlay.gameObject.AddComponent<Canvas>(); canvas.overrideSorting = true; canvas.sortingOrder = 50;
            overlay.gameObject.AddComponent<GraphicRaycaster>();
            var dim = Surface(overlay, "Backdrop", 0, 0, 100, 100, new Color(.035f, .015f, .075f, .72f)); Fill(dim.rectTransform);
            dim.raycastTarget = true;
            var safe = Node("SafeArea", overlay); Fill(safe);
            var frame = Node("WindowFrame", safe); frame.anchorMin = frame.anchorMax = frame.pivot = Vector2.one * .5f;
            frame.sizeDelta = new Vector2(1344, 824);
            var art = Node("WindowArt", frame); Fill(art);
            var fit = overlay.gameObject.AddComponent<RobloxResponsiveWindow>(); fit.safeArea = safe; fit.designFrame = frame;
            var opening = overlay.gameObject.AddComponent<RobloxWindowMotion>(); opening.target = art; opening.group = art.gameObject.AddComponent<CanvasGroup>();
            var shell = Plate(art, "Window Surface", 1344, 824, theme.purpleTop, theme.purpleBottom); Place(shell, 0, 0, 1344, 824);
            var header = Plate(art, "Header", 1312, 110, theme.goldTop, theme.goldBottom); Place(header, 16, 16, 1312, 110);
            Icon(header, 0, 10, -14, 146);
            Text(header, "Title", "ПРОКАЧКА", 165, 9, 935, 87, 70);
            var close = Button(header, "Close", 1185, -5, 115);
            var closePlate = close.transform.Find("Visual/Button Plate");
            var closeGradient = closePlate.Find("Face").GetComponent<RobloxUIGradient>(); closeGradient.top = Hex("FF6A7B"); closeGradient.bottom = Hex("E80729");
            closePlate.Find("Rim").GetComponent<UnityEngine.UI.Image>().color = Hex("FFA4AF");
            closePlate.Find("Symbol").GetComponent<TextMeshProUGUI>().text = "×";
            var body = Node("Body", art); Place(body, 28, 144, 1288, 624);
            var columns = body.gameObject.AddComponent<HorizontalLayoutGroup>(); columns.spacing = 20;
            columns.childControlWidth = columns.childControlHeight = true; columns.childForceExpandWidth = false; columns.childForceExpandHeight = true;
            var left = Node("Summary", body); left.gameObject.AddComponent<LayoutElement>().preferredWidth = 344; Vertical(left, 16);
            var right = Node("Attributes", body); var rightSize = right.gameObject.AddComponent<LayoutElement>(); rightSize.preferredWidth = 924; rightSize.flexibleWidth = 1; Vertical(right, 16);
            var view = overlay.gameObject.AddComponent<RobloxProgressionView>();
            var levelCard = Plate(left, "Level", 344, 132, Hex("AC35F0"), Hex("6120AC")); Height(levelCard, 132);
            Text(levelCard, "Label", "УРОВЕНЬ", 21, 15, 233, 58, 40);
            view.level = Text(levelCard, "Value", "11", 245, 4, 80, 73, 66, TextAlignmentOptions.Center, Hex("FFEC29"));
            Surface(levelCard, "XP Outline", 18, 85, 308, 32, theme.outline);
            Gradient(Surface(levelCard, "XP Track", 23, 90, 298, 22, Hex("112C59")), Hex("163969"), Hex("121B40"));
            view.experienceFill = Surface(levelCard, "XP Fill", 23, 90, 298, 22, Color.white);
            view.experienceFill.type = UnityEngine.UI.Image.Type.Filled; view.experienceFill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            view.experienceFill.fillAmount = .18f; Gradient(view.experienceFill, Hex("73FFFF"), Hex("00C8F0"));
            view.experience = Text(levelCard, "XP Text", "0 / 600 XP", 20, 80, 304, 37, 24, TextAlignmentOptions.Center);
            var points = Plate(left, "Points", 344, 108, theme.goldTop, theme.goldBottom); Height(points, 108);
            Icon(points, 4, 13, 17, 77);
            Text(points, "Label", "ОЧКИ\nПРОКАЧКИ", 97, 18, 164, 71, 27);
            view.points = Text(points, "Value", "10", 258, 13, 73, 78, 58, TextAlignmentOptions.Center);
            var pointsFlash = Surface(points, "Points Flash", 9, 9, 326, 90, new Color(1, 1, 1, .3f));
            var pointsFlashGroup = pointsFlash.gameObject.AddComponent<CanvasGroup>(); pointsFlashGroup.alpha = 0;
            view.pointsFeedback = points.gameObject.AddComponent<RobloxUpgradePulse>();
            // Pulse only the number; layout continues to own the card transform.
            view.pointsFeedback.target = view.points.rectTransform; view.pointsFeedback.flash = pointsFlashGroup;
            var stats = Plate(left, "Statistics", 344, 352, Hex("2B1349"), Hex("150D2D"), false); Height(stats, 352);
            Text(stats, "Heading", "ХАРАКТЕРИСТИКИ", 14, 14, 316, 37, 27, TextAlignmentOptions.Center, Hex("E5ADFF"));
            string[] names = { "Макс. HP", "Стойкость", "Скорость", "Урон", "Скор. атаки" };
            int[] icons = { 3, 2, 1, 0, 5 };
            TMP_Text[] statLabels = new TMP_Text[5];
            for (int i = 0; i < names.Length; i++)
            {
                float y = 62 + i * 54;
                if (i > 0) Surface(stats, "Separator " + i, 19, y - 4, 306, 2, new Color(.64f, .33f, 1, .32f));
                Icon(stats, icons[i], 18, y, 42);
                Text(stats, "Label " + i, names[i], 72, y + 1, 163, 43, 25);
                statLabels[i] = Text(stats, "Value " + i, i < 2 ? "120" : i == 2 ? "7.2" : "×1.00", 235, y, 89, 44, 28, TextAlignmentOptions.MidlineRight);
            }
            view.healthStat = statLabels[0]; view.postureStat = statLabels[1]; view.movementStat = statLabels[2]; view.damageStat = statLabels[3]; view.attackSpeedStat = statLabels[4];
            string[] titles = { "СИЛА", "ЛОВКОСТЬ", "СТОЙКОСТЬ", "ЗДОРОВЬЕ" };
            string[] descriptions = { "Урон по врагам", "Скорость передвижения", "Устойчивость (Posture)", "Максимальное HP" };
            RobloxStatRow[] rows = new RobloxStatRow[4];
            for (int i = 0; i < 4; i++)
            {
                var rowRoot = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/StatRow.prefab"), right);
                rowRoot.name = IconNames[i] + " Row"; rows[i] = rowRoot.GetComponent<RobloxStatRow>();
                var plate = rowRoot.transform.Find("Visual/Plate");
                var gradient = plate.Find("Face").GetComponent<RobloxUIGradient>(); gradient.top = theme.rowTop[i]; gradient.bottom = theme.rowBottom[i];
                plate.Find("Rim").GetComponent<UnityEngine.UI.Image>().color = Color.Lerp(theme.rowTop[i], Color.white, .4f);
                plate.Find("Strength Icon").GetComponent<UnityEngine.UI.Image>().sprite = theme.icons[i];
                plate.Find("Title").GetComponent<TextMeshProUGUI>().text = titles[i];
                plate.Find("Description").GetComponent<TextMeshProUGUI>().text = descriptions[i];
            }
            view.strength = rows[0]; view.dexterity = rows[1]; view.posture = rows[2]; view.vitality = rows[3];
            Text(art, "Close Hint", "C / ESC — ЗАКРЫТЬ", 32, 784, 330, 24, 18, tint: Hex("E4C9FF"));
            view.requirements = Text(art, "Requirements", "Требования: СИЛ 10 / ЛОВ 10", 382, 782, 700, 27, 18, tint: Hex("ECD8FF"));
            var test = Plate(art, "TestLevelBoost", 220, 29, Hex("9655D8"), Hex("6537A0"), false); Place(test, 1090, 781, 220, 29);
            var testButton = test.gameObject.AddComponent<UnityEngine.UI.Button>(); testButton.targetGraphic = test.Find("Face").GetComponent<UnityEngine.UI.Image>();
            testButton.targetGraphic.raycastTarget = true;
            Text(test, "Label", "ТЕСТ +10 [F8]", 8, 0, 204, 29, 17, TextAlignmentOptions.Center);
            // Explicit focus order is stable across aspect ratios and point-budget state changes.
            for (int i = 0; i < rows.Length; i++)
            {
                var nav = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = i == 0 ? close : rows[i - 1].upgradeButton,
                    selectOnDown = i == 3 ? close : rows[i + 1].upgradeButton, selectOnLeft = close, selectOnRight = close };
                rows[i].upgradeButton.navigation = nav;
            }
            close.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = rows[3].upgradeButton, selectOnDown = rows[0].upgradeButton };
            Save(overlay.gameObject, WindowPath);
            AssetDatabase.SaveAssets();
        }
    }
}
