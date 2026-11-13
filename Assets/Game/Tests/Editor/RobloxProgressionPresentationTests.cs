using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NewSoloLeveling.Tests.Editor
{
    public sealed class RobloxProgressionPresentationTests
    {
        const string Window = "Assets/Game/Prefabs/UI/Roblox/ProgressionWindow.prefab";
        const string Theme = "Assets/Game/UI/RobloxProgression/RobloxUITheme.asset";

        [Test]
        public void SurfacesReuseOneSpriteAndStudGraphicsHaveRenderers()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Window);
            Assert.That(prefab, Is.Not.Null);
            using (var theme = new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>(Theme)))
            {
                var surface = theme.FindProperty("surface").objectReferenceValue;
                int surfaces = 0, studs = 0;
                foreach (var component in prefab.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (component.GetType().Name == "Image")
                    {
                        using (var image = new SerializedObject(component))
                        {
                            var sprite = image.FindProperty("m_Sprite").objectReferenceValue;
                            if (AssetDatabase.GetAssetPath(sprite).Contains("/Art/")) continue;
                            Assert.That(sprite, Is.EqualTo(surface), component.name);
                            surfaces++;
                        }
                    }
                    if (component.GetType().Name == "RobloxStudPattern")
                    {
                        Assert.That(component.GetComponent<CanvasRenderer>(), Is.Not.Null, component.name);
                        studs++;
                    }
                }
                Assert.That(surfaces, Is.GreaterThan(20));
                Assert.That(studs, Is.GreaterThanOrEqualTo(6));
            }
        }

        [Test]
        public void StyledViewIsBoundAndUsesStaticCyrillicFont()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Window);
            var view = prefab.GetComponents<MonoBehaviour>().Single(c => c.GetType().Name == "RobloxProgressionView");
            Assert.That(view.GetType().GetProperty("Ready").GetValue(view), Is.True);
            using (var theme = new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>(Theme)))
            using (var font = new SerializedObject(theme.FindProperty("font").objectReferenceValue))
            {
                var mode = font.FindProperty("m_AtlasPopulationMode");
                Assert.That(mode.enumNames[mode.enumValueIndex], Is.EqualTo("Static"));
                var characters = font.FindProperty("m_CharacterTable");
                string required = "ПРОКАЧКАСИЛАЛОВКОСТЬСТОЙКОСТЬЗДОРОВЬЕЁё×→";
                foreach (char character in required.Distinct())
                {
                    bool found = false;
                    for (int i = 0; i < characters.arraySize && !found; i++)
                        found = characters.GetArrayElementAtIndex(i).FindPropertyRelative("m_Unicode").longValue == character;
                    Assert.That(found, Is.True, "Missing glyph: " + character);
                }
                foreach (var text in prefab.GetComponentsInChildren<MonoBehaviour>(true).Where(c => c.GetType().Name == "TextMeshProUGUI"))
                    using (var data = new SerializedObject(text))
                        Assert.That(data.FindProperty("m_fontAsset").objectReferenceValue, Is.EqualTo(font.targetObject), text.name);
            }
        }
    }
}
