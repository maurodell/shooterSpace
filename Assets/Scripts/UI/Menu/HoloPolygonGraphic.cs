using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace NavesShooter.UI.Menu
{
    // Polígonos rectos de la maqueta (marcos, esquinas, adornos): relleno en degradé vertical y contorno, con los
    // mismos puntos del SVG. `path` admite M, L, H, V y Z en coordenadas absolutas del viewBox (Y hacia abajo), que
    // se estira al rect; los puntos pueden quedar fuera. El degradé va del borde superior al inferior del viewBox.
    [RequireComponent(typeof(CanvasRenderer))]
    public class HoloPolygonGraphic : MaskableGraphic
    {
        [SerializeField, TextArea] private string path = "M0,0H100V100H0Z";
        [SerializeField] private Vector2 viewBox = new Vector2(100f, 100f);
        [SerializeField] private bool fill;
        [SerializeField] private Color fillTop = Color.white;
        [SerializeField] private Color fillBottom = Color.white;
        [SerializeField, Min(0f), Tooltip("En unidades del viewBox. 0 = sin contorno.")] private float strokeWidth;
        [SerializeField] private Color strokeColor = Color.white;

        private const float Feather = 0.8f; // borde difuminado del contorno, en unidades del canvas
        private const float MiterLimit = 4f;

        private struct Shape
        {
            public Vector2[] points;
            public bool closed;
        }

        private List<Shape> shapes;
        private readonly List<int> remaining = new List<int>();

        public void Configure(string svgPath, Vector2 box, Color top, Color bottom, bool filled, Color stroke, float width)
        {
            path = svgPath;
            viewBox = box;
            fillTop = top;
            fillBottom = bottom;
            fill = filled;
            strokeColor = stroke;
            strokeWidth = width;
            raycastTarget = false;
            shapes = null;
            SetVerticesDirty();
        }

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            shapes = null;
            base.OnValidate();
        }
#endif

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (shapes == null) shapes = Parse(path);
            Rect rect = rectTransform.rect;
            var scale = new Vector2(rect.width / Mathf.Max(1f, viewBox.x), rect.height / Mathf.Max(1f, viewBox.y));
            foreach (Shape shape in shapes)
            {
                var points = new Vector2[shape.points.Length];
                for (int i = 0; i < points.Length; i++)
                    points[i] = new Vector2(rect.xMin + shape.points[i].x * scale.x, rect.yMax - shape.points[i].y * scale.y);
                if (fill) Fill(vh, points, rect);
                if (strokeWidth > 0f) Stroke(vh, points, shape.closed, strokeWidth * Mathf.Min(scale.x, scale.y));
            }
        }

        // Triangulación por orejas: alcanza para los polígonos simples de la maqueta.
        private void Fill(VertexHelper vh, Vector2[] p, Rect rect)
        {
            int n = p.Length;
            if (n < 3) return;
            float area = 0f;
            for (int i = 0; i < n; i++) area += Cross(p[i], p[(i + 1) % n]);
            float winding = area >= 0f ? 1f : -1f;

            int start = vh.currentVertCount;
            for (int i = 0; i < n; i++)
            {
                float t = Mathf.InverseLerp(rect.yMin, rect.yMax, p[i].y);
                vh.AddVert(p[i], (Color32)(Color.Lerp(fillBottom, fillTop, t) * color), Vector2.zero);
            }

            remaining.Clear();
            for (int i = 0; i < n; i++) remaining.Add(i);
            int guard = n * n;
            int index = 0;
            while (remaining.Count > 3 && guard-- > 0)
            {
                int count = remaining.Count;
                int a = remaining[index % count], b = remaining[(index + 1) % count], c = remaining[(index + 2) % count];
                if (IsEar(p, a, b, c, winding))
                {
                    vh.AddTriangle(start + a, start + b, start + c);
                    remaining.RemoveAt((index + 1) % count);
                }
                else index++;
            }
            if (remaining.Count == 3) vh.AddTriangle(start + remaining[0], start + remaining[1], start + remaining[2]);
        }

        private bool IsEar(Vector2[] p, int a, int b, int c, float winding)
        {
            if (Cross(p[b] - p[a], p[c] - p[b]) * winding < 0f) return false;
            foreach (int i in remaining)
            {
                if (i == a || i == b || i == c) continue;
                if (Cross(p[b] - p[a], p[i] - p[a]) * winding > 0f && Cross(p[c] - p[b], p[i] - p[b]) * winding > 0f &&
                    Cross(p[a] - p[c], p[i] - p[c]) * winding > 0f)
                    return false;
            }
            return true;
        }

        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        // Cuatro filas de vértices por punto (borde transparente, lleno, lleno, borde transparente).
        private void Stroke(VertexHelper vh, Vector2[] p, bool closed, float width)
        {
            int n = p.Length;
            if (n < 2) return;
            Color32 solid = strokeColor * color;
            Color32 clear = solid;
            clear.a = 0;
            float inner = Mathf.Max(0f, width * 0.5f - Feather * 0.5f);
            float outer = inner + Feather;

            int start = vh.currentVertCount;
            for (int i = 0; i < n; i++)
            {
                Vector2 incoming = closed || i > 0 ? (p[i] - p[(i + n - 1) % n]).normalized : (p[i + 1] - p[i]).normalized;
                Vector2 outgoing = closed || i < n - 1 ? (p[(i + 1) % n] - p[i]).normalized : incoming;
                Vector2 normal = new Vector2(-incoming.y, incoming.x);
                Vector2 miter = (normal + new Vector2(-outgoing.y, outgoing.x)).normalized;
                if (miter == Vector2.zero) miter = normal;
                float length = Mathf.Min(MiterLimit, 1f / Mathf.Max(0.001f, Vector2.Dot(miter, normal)));
                Vector2 offset = miter * length;
                vh.AddVert(p[i] + offset * outer, clear, Vector2.zero);
                vh.AddVert(p[i] + offset * inner, solid, Vector2.zero);
                vh.AddVert(p[i] - offset * inner, solid, Vector2.zero);
                vh.AddVert(p[i] - offset * outer, clear, Vector2.zero);
            }

            int segments = closed ? n : n - 1;
            for (int i = 0; i < segments; i++)
            {
                int a = start + i * 4, b = start + (i + 1) % n * 4;
                for (int row = 0; row < 3; row++)
                {
                    vh.AddTriangle(a + row, b + row, b + row + 1);
                    vh.AddTriangle(a + row, b + row + 1, a + row + 1);
                }
            }
        }

        private static List<Shape> Parse(string source)
        {
            var result = new List<Shape>();
            var points = new List<Vector2>();
            Vector2 cursor = Vector2.zero;
            char command = 'M';
            int i = 0;

            void Flush(bool closed)
            {
                if (points.Count > 1) result.Add(new Shape { points = points.ToArray(), closed = closed });
                points.Clear();
            }

            float Number()
            {
                while (i < source.Length && (source[i] == ',' || char.IsWhiteSpace(source[i]))) i++;
                int from = i;
                if (i < source.Length && source[i] == '-') i++;
                while (i < source.Length && (char.IsDigit(source[i]) || source[i] == '.')) i++;
                return float.Parse(source.Substring(from, i - from), CultureInfo.InvariantCulture);
            }

            try
            {
                while (i < source.Length)
                {
                    char c = source[i];
                    if (c == ',' || char.IsWhiteSpace(c))
                    {
                        i++;
                        continue;
                    }
                    if (char.IsLetter(c))
                    {
                        command = c;
                        i++;
                        if (command == 'Z')
                        {
                            Flush(true);
                            continue;
                        }
                        if (command == 'M') Flush(false);
                    }
                    if (command == 'H') cursor.x = Number();
                    else if (command == 'V') cursor.y = Number();
                    else
                    {
                        cursor.x = Number();
                        cursor.y = Number();
                    }
                    points.Add(cursor);
                }
                Flush(false);
            }
            catch (Exception e) when (e is FormatException || e is ArgumentException)
            {
                Debug.LogWarning("HoloPolygonGraphic: path inválido: " + source);
            }
            return result;
        }
    }
}
