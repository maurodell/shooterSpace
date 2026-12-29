using UnityEngine;
using UnityEngine.UI;

namespace NavesShooter.UI.Menu
{
    // Ruta hasta el planeta de la misión temporal, con una nave que la recorre. Curvas del SVG de la maqueta,
    // viewBox de 430 × 240.
    [RequireComponent(typeof(CanvasRenderer))]
    public class TimedRouteGraphic : MaskableGraphic
    {
        private const float Period = 7f;
        private const float Arrival = 0.85f; // fracción del período en la que llega; el resto espera
        private const int Segments = 48;
        private static readonly Color Violet = new Color32(0x8C, 0x73, 0xFF, 0xFF);
        private static readonly Color Steel = new Color32(0x80, 0xA4, 0xC4, 0xFF);
        private static readonly Color Slate = new Color32(0x3E, 0x4B, 0x5A, 0xFF);
        private static readonly Color Dark = new Color32(0x11, 0x14, 0x18, 0xFF);
        private static readonly Color White = new Color32(0xE8, 0xF2, 0xFA, 0xFF);

        private Vector2 origin;
        private float unit;

        private void Update() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = rectTransform.rect;
            unit = rect.width / 430f;
            origin = new Vector2(rect.xMin, rect.yMax);

            Curve(vh, new Vector2(46, 20), new Vector2(220, 20), new Vector2(360, 76), new Vector2(404, 196), 3f, Slate, 1f, true);
            Curve(vh, new Vector2(46, 74), new Vector2(180, 74), new Vector2(296, 118), new Vector2(336, 206), 3f, Slate, 1f, true);

            Vector2 a = new Vector2(46, 46), b = new Vector2(200, 46), c = new Vector2(330, 96), d = new Vector2(372, 200);
            float travel = Mathf.Clamp01(Mathf.Repeat(Time.unscaledTime / Period, 1f) / Arrival);
            Curve(vh, a, b, c, d, 3f, Steel, 1f, false);
            Curve(vh, a, b, c, d, 6f, Violet, travel, false);

            Stop(vh, a, 13f, 5f);
            Stop(vh, d, 24f, 11f);

            Vector2 position = Point(Bezier(a, b, c, d, travel));
            Vector2 forward = (Point(Bezier(a, b, c, d, travel + 0.01f)) - position).normalized;
            var side = new Vector2(-forward.y, forward.x);
            Color32 tint = White;
            int first = vh.currentVertCount;
            vh.AddVert(position + forward * (16f * unit), tint, Vector2.zero);
            vh.AddVert(position + (side * 10f - forward * 11f) * unit, tint, Vector2.zero);
            vh.AddVert(position - forward * (5f * unit), tint, Vector2.zero);
            vh.AddVert(position - (side * 10f + forward * 11f) * unit, tint, Vector2.zero);
            vh.AddTriangle(first, first + 1, first + 2);
            vh.AddTriangle(first, first + 2, first + 3);
        }

        private Vector2 Point(Vector2 svg) => origin + new Vector2(svg.x, -svg.y) * unit;

        private static Vector2 Bezier(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t)
        {
            float u = 1f - t;
            return u * u * u * a + 3f * u * u * t * b + 3f * u * t * t * c + t * t * t * d;
        }

        private void Curve(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, float width, Color32 tint, float end, bool dashed)
        {
            if (end <= 0f) return;
            int count = Mathf.CeilToInt(Segments * end);
            Vector2 from = Point(a);
            for (int i = 1; i <= count; i++)
            {
                Vector2 to = Point(Bezier(a, b, c, d, end * i / count));
                // Punteada: un tramo sí y uno no.
                if (!dashed || i % 2 == 1) UiMesh.Line(vh, from, to, width * unit, tint);
                from = to;
            }
        }

        private void Stop(VertexHelper vh, Vector2 at, float radius, float dot)
        {
            Vector2 center = Point(at);
            UiMesh.Disc(vh, center, radius * unit, Dark);
            UiMesh.Circle(vh, center, radius * unit, 3f * unit, White);
            UiMesh.Disc(vh, center, dot * unit, White);
        }
    }
}
