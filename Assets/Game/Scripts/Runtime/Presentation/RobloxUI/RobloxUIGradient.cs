using UnityEngine;
using UnityEngine.UI;

namespace SoloLeveling.Combat
{
    [AddComponentMenu("UI/Roblox/Vertical Gradient")]
    public sealed class RobloxUIGradient : BaseMeshEffect
    {
        public Color top = Color.white;
        public Color bottom = Color.white;

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive()) return;
            Rect rect = graphic.rectTransform.rect;
            UIVertex vertex = default;
            for (int i = 0; i < mesh.currentVertCount; i++)
            {
                mesh.PopulateUIVertex(ref vertex, i);
                vertex.color = (Color)vertex.color * Color.Lerp(bottom, top,
                    Mathf.InverseLerp(rect.yMin, rect.yMax, vertex.position.y));
                mesh.SetUIVertex(vertex, i);
            }
        }
    }
}
