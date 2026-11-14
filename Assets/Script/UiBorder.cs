using UnityEngine;
using UnityEngine.UI;

namespace WarThunderClone
{
    internal sealed class UiBorder : MaskableGraphic
    {
        [SerializeField] internal float thickness = 2f;

        private static void AddQuad(VertexHelper vertices,
                                    Rect area,
                                    Color32 color)
        {
            int start = vertices.currentVertCount;
            vertices.AddVert(new Vector3(area.xMin, area.yMin),
                             color,
                             Vector2.zero);
            vertices.AddVert(new Vector3(area.xMin, area.yMax),
                             color,
                             Vector2.zero);
            vertices.AddVert(new Vector3(area.xMax, area.yMax),
                             color,
                             Vector2.zero);
            vertices.AddVert(new Vector3(area.xMax, area.yMin),
                             color,
                             Vector2.zero);
            
            vertices.AddTriangle(start,
                                 start + 1,
                                 start + 2);
            vertices.AddTriangle(start,
                                 start + 2,
                                 start + 3);
        }

        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            vertices.Clear();
            
            Rect area = rectTransform.rect;
            AddQuad(vertices,
                    new Rect(area.xMin,
                             area.yMin,
                             thickness,
                             area.height),
                    color);
            AddQuad(vertices,
                    new Rect(area.xMax - thickness,
                             area.yMin,
                             thickness,
                             area.height),
                    color);
            AddQuad(vertices,
                    new Rect(area.xMin + thickness,
                             area.yMin,
                             area.width - thickness * 2f,
                             thickness),
                    color);
            AddQuad(vertices,
                    new Rect(area.xMin + thickness,
                             area.yMax - thickness,
                             area.width - thickness * 2f,
                             thickness),
                    color);
        }
    }
}