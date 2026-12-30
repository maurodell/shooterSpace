using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace NavesShooter.UI.Menu
{
    // Muestra solo un sector angular de un sprite: el destello que recorre el contorno de un ícono.
    [RequireComponent(typeof(CanvasRenderer))]
    public class SpriteArc : MaskableGraphic
    {
        [SerializeField] private Sprite sprite;
        [SerializeField, Tooltip("Centro del giro, en fracciones del rect.")] private Vector2 center = new Vector2(0.5f, 0.5f);
        [SerializeField, Tooltip("Grados donde empieza el recorrido (0 = derecha, antihorario).")] private float startAngle;
        [SerializeField, Range(0f, 1f), Tooltip("Largo del destello, como fracción de la vuelta.")] private float length = 0.09f;

        private const int Steps = 8;
        private float travel;

        public override Texture mainTexture => sprite != null ? sprite.texture : s_WhiteTexture;

        // 0-1: avance del destello, en sentido horario.
        public float Travel
        {
            set
            {
                if (Mathf.Approximately(travel, value)) return;
                travel = value;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (sprite == null) return;
            Rect rect = rectTransform.rect;
            Vector4 uv = DataUtility.GetOuterUV(sprite);
            Vector2 middle = new Vector2(rect.xMin + center.x * rect.width, rect.yMin + center.y * rect.height);
            float radius = rect.size.magnitude;
            float from = (startAngle - travel * 360f) * Mathf.Deg2Rad;
            float step = -length * 2f * Mathf.PI / Steps;

            AddVertex(vh, rect, uv, middle);
            for (int i = 0; i <= Steps; i++)
            {
                float a = from + step * i;
                AddVertex(vh, rect, uv, middle + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius);
            }
            for (int i = 0; i < Steps; i++) vh.AddTriangle(0, i + 1, i + 2);
        }

        // Los vértices salen del rect: la textura no se repite porque el borde del sprite es transparente y se recorta.
        private void AddVertex(VertexHelper vh, Rect rect, Vector4 uv, Vector2 position)
        {
            Vector2 p = position;
            Vector2 origin = new Vector2(rect.xMin + center.x * rect.width, rect.yMin + center.y * rect.height);
            Vector2 d = p - origin;
            // Recorta el rayo contra el rect.
            float k = 1f;
            if (d.x > 0f) k = Mathf.Min(k, (rect.xMax - origin.x) / d.x);
            if (d.x < 0f) k = Mathf.Min(k, (rect.xMin - origin.x) / d.x);
            if (d.y > 0f) k = Mathf.Min(k, (rect.yMax - origin.y) / d.y);
            if (d.y < 0f) k = Mathf.Min(k, (rect.yMin - origin.y) / d.y);
            p = origin + d * k;
            var t = new Vector2((p.x - rect.xMin) / rect.width, (p.y - rect.yMin) / rect.height);
            vh.AddVert(p, color, new Vector2(Mathf.Lerp(uv.x, uv.z, t.x), Mathf.Lerp(uv.y, uv.w, t.y)));
        }
    }
}
