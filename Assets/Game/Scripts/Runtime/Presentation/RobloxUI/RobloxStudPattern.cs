using UnityEngine;
using UnityEngine.UI;

namespace SoloLeveling.Combat
{
    // One static UI mesh instead of a hierarchy of individual stud objects or extra textures.
    [AddComponentMenu("UI/Roblox/Stud Pattern")]
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class RobloxStudPattern : MaskableGraphic
    {
        public Sprite surfaceSprite;
        [Min(16)] public float spacing = 36;
        [Min(4)] public float studSize = 14;
        public override Texture mainTexture => surfaceSprite ? surfaceSprite.texture : s_WhiteTexture;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            float cell = Mathf.Max(16, spacing), size = Mathf.Min(studSize, cell * .65f);
            Vector2 uv = surfaceSprite ? new Vector2(surfaceSprite.textureRect.center.x / surfaceSprite.texture.width,
                surfaceSprite.textureRect.center.y / surfaceSprite.texture.height) : Vector2.one * .5f;
            int count = 0;
            for (float y = rect.yMin + 9; y + size < rect.yMax - 7; y += cell)
                for (float x = rect.xMin + 9; x + size < rect.xMax - 7; x += cell)
                {
                    if (++count > 1400) return;
                    Quad(mesh, new Rect(x + 1, y - 2, size, size), new Color(0, 0, 0, .42f) * color, uv);
                    Quad(mesh, new Rect(x, y, size, size), new Color(1, 1, 1, .32f) * color, uv);
                    Quad(mesh, new Rect(x, y + size - 2, size, 2), new Color(1, 1, 1, .7f) * color, uv);
                    Quad(mesh, new Rect(x, y, 2, size), new Color(1, 1, 1, .3f) * color, uv);
                }
        }

        static void Quad(VertexHelper mesh, Rect rect, Color tint, Vector2 uv)
        {
            int first = mesh.currentVertCount;
            mesh.AddVert(new Vector3(rect.xMin, rect.yMin), tint, uv);
            mesh.AddVert(new Vector3(rect.xMin, rect.yMax), tint, uv);
            mesh.AddVert(new Vector3(rect.xMax, rect.yMax), tint, uv);
            mesh.AddVert(new Vector3(rect.xMax, rect.yMin), tint, uv);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }
    }
}
