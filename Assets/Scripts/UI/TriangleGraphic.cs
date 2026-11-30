using UnityEngine;
using UnityEngine.UI;

namespace StillCursed.UI
{
    /// <summary>PLACEHOLDER arrow: a plain triangle pointing up, drawn in code so it needs no sprite.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class TriangleGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            Rect rect = GetPixelAdjustedRect();

            vertices.Clear();
            vertices.AddVert(new Vector3(rect.xMin, rect.yMin), color, Vector2.zero);
            vertices.AddVert(new Vector3(rect.center.x, rect.yMax), color, Vector2.zero);
            vertices.AddVert(new Vector3(rect.xMax, rect.yMin), color, Vector2.zero);
            vertices.AddTriangle(0, 1, 2);
        }
    }
}
