using UnityEngine;
using UnityEngine.UI;

namespace NavesShooter.UI
{
    // Barra de celdas inclinadas generada por código (munición del HUD). Las celdas llenas llevan un degradé vertical
    // (`color` arriba, `bottomColor` abajo) y un halo; las vacías, contorno y fondo tenues. La celda del límite se
    // llena en parte, con el corte paralelo a la inclinación. Todo se arma en el espacio "enderezado" de la celda y se
    // inclina al agregar los vértices. Los bordes llevan un difuminado de `feather` (la UI no tiene antialiasing).
    [RequireComponent(typeof(CanvasRenderer))]
    public class SegmentedBarGraphic : MaskableGraphic
    {
        [SerializeField, Range(1, 60)] private int cells = 20;
        [SerializeField, Range(0f, 1f)] private float fill = 1f;
        [SerializeField, Min(0f), Tooltip("Separación entre celdas.")] private float gap = 6f;
        [SerializeField, Tooltip("Cuánto se corre a la derecha el lado de arriba.")] private float skew = 8f;
        [SerializeField, Min(0f)] private float outline = 1.5f;
        [SerializeField, Min(0f), Tooltip("Difuminado de los bordes.")] private float feather = 0.8f;
        [SerializeField, Min(0f), Tooltip("Ancho del halo de las celdas llenas.")] private float glow = 8f;

        [Header("Colores (alfa en lineal)")]
        [SerializeField] private Color bottomColor = new Color(0.96f, 0.68f, 0.13f);
        [SerializeField, Range(0f, 1f)] private float glowAlpha = 0.12f;
        [SerializeField] private Color emptyOutline = new Color(1f, 0.72f, 0.18f, 0.25f);
        [SerializeField] private Color emptyFill = new Color(1f, 0.72f, 0.18f, 0.02f);

        public float Fill
        {
            get => fill;
            set
            {
                value = Mathf.Clamp01(value);
                if (fill == value) return;
                fill = value;
                SetVerticesDirty();
            }
        }

        public Color EmptyOutline
        {
            get => emptyOutline;
            set
            {
                if (emptyOutline == value) return;
                emptyOutline = value;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = GetPixelAdjustedRect();
            float slant = Mathf.Abs(skew);
            float width = (rect.width - slant - gap * (cells - 1)) / cells;
            if (width <= 0f || rect.height <= 0f) return;

            float left = rect.xMin + (skew < 0f ? slant : 0f);
            float filled = fill * cells;

            // Primero los halos, así el de una celda no se dibuja sobre la vecina.
            if (glow > 0f && glowAlpha > 0f)
            {
                for (int i = 0; i < cells; i++)
                {
                    float amount = Mathf.Clamp01(filled - i);
                    if (amount <= 0f) break;
                    float x = left + i * (width + gap);
                    Color inner = WithAlpha(color, color.a * glowAlpha);
                    AddRing(vh, rect, x, x + width * amount, rect.yMin, rect.yMax, 0f, glow, inner, WithAlpha(inner, 0f));
                }
            }

            for (int i = 0; i < cells; i++)
            {
                float amount = Mathf.Clamp01(filled - i);
                float x0 = left + i * (width + gap);
                float x1 = x0 + width;
                if (amount < 1f)
                {
                    AddQuad(vh, rect, x0, x1, rect.yMin, rect.yMax, emptyFill, emptyFill);
                    AddRing(vh, rect, x0, x1, rect.yMin, rect.yMax, -outline, 0f, emptyOutline, emptyOutline);
                    AddRing(vh, rect, x0, x1, rect.yMin, rect.yMax, 0f, feather, emptyOutline, WithAlpha(emptyOutline, 0f));
                }
                if (amount > 0f)
                {
                    x1 = x0 + width * amount;
                    AddQuad(vh, rect, x0, x1, rect.yMin, rect.yMax, WithAlpha(bottomColor, bottomColor.a * color.a), color);
                    AddRing(vh, rect, x0, x1, rect.yMin, rect.yMax, 0f, feather, color, WithAlpha(color, 0f));
                }
            }
        }

        private void AddQuad(VertexHelper vh, Rect rect, float x0, float x1, float y0, float y1, Color bottom, Color top)
        {
            int start = vh.currentVertCount;
            AddVertex(vh, rect, x0, y0, bottom);
            AddVertex(vh, rect, x0, y1, top);
            AddVertex(vh, rect, x1, y1, top);
            AddVertex(vh, rect, x1, y0, bottom);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start + 2, start + 3, start);
        }

        // Marco entre el rectángulo expandido `inner` y el expandido `outer` (negativo = hacia adentro).
        private void AddRing(VertexHelper vh, Rect rect, float x0, float x1, float y0, float y1, float inner, float outer,
            Color innerColor, Color outerColor)
        {
            int start = vh.currentVertCount;
            AddCorners(vh, rect, x0 - inner, x1 + inner, y0 - inner, y1 + inner, innerColor);
            AddCorners(vh, rect, x0 - outer, x1 + outer, y0 - outer, y1 + outer, outerColor);
            for (int i = 0; i < 4; i++)
            {
                int next = (i + 1) % 4;
                vh.AddTriangle(start + i, start + 4 + i, start + 4 + next);
                vh.AddTriangle(start + 4 + next, start + next, start + i);
            }
        }

        private void AddCorners(VertexHelper vh, Rect rect, float x0, float x1, float y0, float y1, Color c)
        {
            AddVertex(vh, rect, x0, y0, c);
            AddVertex(vh, rect, x0, y1, c);
            AddVertex(vh, rect, x1, y1, c);
            AddVertex(vh, rect, x1, y0, c);
        }

        private void AddVertex(VertexHelper vh, Rect rect, float x, float y, Color c) =>
            vh.AddVert(new Vector3(x + skew * (y - rect.yMin) / rect.height, y), c, Vector4.zero);

        private static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }
    }
}
