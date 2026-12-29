using UnityEngine;
using UnityEngine.UI;

namespace NavesShooter.UI.Menu
{
    // Anillo de la misión temporal: 60 marcas (una cada 4 minutos; violeta = tiempo pasado) y un cronómetro al centro.
    // Medidas del SVG de la maqueta, viewBox de 200 con el centro en el medio.
    [RequireComponent(typeof(CanvasRenderer))]
    public class TimedRingGraphic : MaskableGraphic
    {
        private const int Ticks = 60;
        private static readonly Color Past = new Color32(0x8C, 0x73, 0xFF, 0xFF);
        private static readonly Color Pending = new Color32(0x3E, 0x4B, 0x5A, 0xFF);
        private static readonly Color White = new Color32(0xE8, 0xF2, 0xFA, 0xFF);

        private int lit = -1;
        private float blink;

        // lit: marcas pasadas; la siguiente titila entre blanco (blink = 0) y violeta (1).
        public void Show(int litTicks, float blinkPhase)
        {
            lit = litTicks;
            blink = blinkPhase;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = rectTransform.rect;
            float unit = rect.width / 200f;
            Vector2 middle = rect.center;
            for (int i = 0; i < Ticks; i++)
            {
                float a = (90f - (i + 0.5f) * 360f / Ticks) * Mathf.Deg2Rad;
                var direction = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Color tint = i < lit ? Past : i == lit ? Color.Lerp(White, Past, blink) : Pending;
                UiMesh.Line(vh, middle + direction * (72f * unit), middle + direction * (96f * unit), 5f * unit, tint);
            }

            // Cronómetro: a 0.36 de su tamaño.
            float s = 0.36f * unit;
            float width = 13f * s;
            Color32 white = White;
            UiMesh.Circle(vh, middle + new Vector2(0f, -10f) * s, 62f * s, width, white);
            Line(vh, middle, s, width, -20f, -92f, 20f, -92f);
            Line(vh, middle, s, width, 0f, -92f, 0f, -52f);
            Line(vh, middle, s, width, 52f, -50f, 66f, -64f);
            Line(vh, middle, s, width, 0f, 10f, 0f, -26f);
        }

        // Coordenadas del SVG (Y hacia abajo).
        private static void Line(VertexHelper vh, Vector2 middle, float s, float width, float x1, float y1, float x2, float y2) =>
            UiMesh.Line(vh, middle + new Vector2(x1, -y1) * s, middle + new Vector2(x2, -y2) * s, width, (Color32)White);
    }
}
