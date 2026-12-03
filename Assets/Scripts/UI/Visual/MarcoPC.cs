using UnityEngine;
using UnityEngine.UI;

namespace RiftHuntersAR.UI.Visual
{
    // Silueta de seis vertices: esquinas recortadas, borde y franja lateral.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MarcoPC : MaskableGraphic
    {
        public Color borde = new Color(.18f, .65f, .82f, .55f);
        public float corte = 14;
        public float grosor = 1;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            float c = Mathf.Min(corte, Mathf.Min(r.width, r.height) * .3f);
            Vector2[] puntos = {
                new Vector2(r.xMin + c, r.yMin), new Vector2(r.xMax, r.yMin),
                new Vector2(r.xMax, r.yMax - c), new Vector2(r.xMax - c, r.yMax),
                new Vector2(r.xMin, r.yMax), new Vector2(r.xMin, r.yMin + c)
            };
            vh.AddVert(r.center, color, Vector2.zero);
            foreach (var p in puntos) vh.AddVert(p, color, Vector2.zero);
            for (int i = 0; i < 6; i++) vh.AddTriangle(0, (i + 1) % 6 + 1, i + 1);
            for (int i = 0; i < 6; i++)
            {
                Vector2 a = puntos[i], b = puntos[(i + 1) % 6];
                Vector2 normal = new Vector2(-(b - a).y, (b - a).x).normalized * grosor;
                int v = vh.currentVertCount;
                vh.AddVert(a, borde, Vector2.zero); vh.AddVert(b, borde, Vector2.zero);
                vh.AddVert(b + normal, borde, Vector2.zero); vh.AddVert(a + normal, borde, Vector2.zero);
                vh.AddTriangle(v, v + 2, v + 1); vh.AddTriangle(v, v + 3, v + 2);
            }
        }
    }
}
