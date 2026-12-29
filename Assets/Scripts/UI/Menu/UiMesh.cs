using UnityEngine;
using UnityEngine.UI;

namespace NavesShooter.UI.Menu
{
    // Trazos y discos para los Graphics del menú dibujados por código.
    public static class UiMesh
    {
        private const float Feather = 0.8f; // borde difuminado, en unidades del canvas

        public static void Line(VertexHelper vh, Vector2 a, Vector2 b, float width, Color32 tint)
        {
            Vector2 direction = (b - a).normalized;
            var normal = new Vector2(-direction.y, direction.x);
            float inner = Mathf.Max(0f, width * 0.5f - Feather * 0.5f);
            float outer = inner + Feather;
            Color32 clear = tint;
            clear.a = 0;

            int first = vh.currentVertCount;
            vh.AddVert(a + normal * outer, clear, Vector2.zero);
            vh.AddVert(a + normal * inner, tint, Vector2.zero);
            vh.AddVert(a - normal * inner, tint, Vector2.zero);
            vh.AddVert(a - normal * outer, clear, Vector2.zero);
            vh.AddVert(b + normal * outer, clear, Vector2.zero);
            vh.AddVert(b + normal * inner, tint, Vector2.zero);
            vh.AddVert(b - normal * inner, tint, Vector2.zero);
            vh.AddVert(b - normal * outer, clear, Vector2.zero);
            for (int row = 0; row < 3; row++)
            {
                vh.AddTriangle(first + row, first + row + 4, first + row + 5);
                vh.AddTriangle(first + row, first + row + 5, first + row + 1);
            }
        }

        public static void Disc(VertexHelper vh, Vector2 center, float radius, Color32 tint, int sides = 20)
        {
            int first = vh.currentVertCount;
            vh.AddVert(center, tint, Vector2.zero);
            for (int i = 0; i < sides; i++)
            {
                float a = i * 2f * Mathf.PI / sides;
                vh.AddVert(center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius, tint, Vector2.zero);
            }
            for (int i = 0; i < sides; i++) vh.AddTriangle(first, first + 1 + i, first + 1 + (i + 1) % sides);
        }

        public static void Circle(VertexHelper vh, Vector2 center, float radius, float width, Color32 tint, int sides = 32)
        {
            Vector2 from = center + new Vector2(radius, 0f);
            for (int i = 1; i <= sides; i++)
            {
                float a = i * 2f * Mathf.PI / sides;
                Vector2 to = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
                Line(vh, from, to, width, tint);
                from = to;
            }
        }
    }
}
