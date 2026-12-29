using UnityEngine;
using UnityEngine.UI;

namespace NavesShooter.UI.Menu
{
    // Órbitas del mapa: elipses (punteadas si el planeta está bloqueado, naranja la elegida) con un pulso que recorre
    // las desbloqueadas. Los radios son fracciones del rect, como en js/hub-mission.js.
    public class OrbitGraphic : MaskableGraphic
    {
        public struct Orbit
        {
            public Vector2 radius;
            public float angle;
            public bool locked;
            public bool selected;
            public float progress; // 0-1: cuánto de la elipse está trazado
        }

        [SerializeField] private Vector2 center = new Vector2(0.5f, 0.46f);

        private const int Segments = 96;
        private const float Feather = 0.8f;
        private static readonly Color Orange = new Color32(0xE0, 0x92, 0x2F, 0xFF);
        private static readonly Color Far = new Color32(0x70, 0x92, 0xB2, 0xFF);
        private static readonly Color Near = new Color32(0xC4, 0xD6, 0xE4, 0xFF);
        private static readonly Color White = new Color32(0xE8, 0xF2, 0xFA, 0xFF);

        private Orbit[] orbits;
        private float clock;

        public Vector2 Center => center;

        // El array se lee en cada redibujo: el que llama lo actualiza y vuelve a pasarlo.
        public void Draw(Orbit[] values, float time)
        {
            orbits = values;
            clock = time;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (orbits == null) return;
            // La elegida se dibuja última, encima de las demás.
            for (int i = 0; i < orbits.Length; i++)
                if (!orbits[i].selected) DrawOrbit(vh, i);
            for (int i = 0; i < orbits.Length; i++)
                if (orbits[i].selected) DrawOrbit(vh, i);
        }

        private void DrawOrbit(VertexHelper vh, int index)
        {
            Orbit orbit = orbits[index];
            if (orbit.progress <= 0f) return;
            Rect rect = rectTransform.rect;
            var middle = new Vector2(rect.xMin + center.x * rect.width, rect.yMin + center.y * rect.height);
            var radius = new Vector2(orbit.radius.x * rect.width, orbit.radius.y * rect.height);
            float start = orbit.angle * Mathf.Deg2Rad;
            float sweep = orbit.progress * 2f * Mathf.PI;

            if (orbit.selected) Arc(vh, orbit, middle, radius, start, sweep, 12f, true);
            Arc(vh, orbit, middle, radius, start, sweep, orbit.selected ? 4f : 3f, false);

            if (orbit.locked || orbit.progress < 1f) return;
            float head = start - clock * (0.5f - index * 0.07f);
            for (int n = 0; n < 9; n++)
            {
                Color tint = orbit.selected ? Orange : White;
                tint.a = UiMotion.Light((1f - n / 9f) * 0.9f);
                Disc(vh, middle + Point(radius, head + n * 0.03f), 5f - n * 0.4f, tint);
            }
        }

        private static Vector2 Point(Vector2 radius, float angle) => new Vector2(radius.x * Mathf.Cos(angle), radius.y * Mathf.Sin(angle));

        // Se recorre en sentido horario desde `start`. Punteada: trazos de 10 y huecos de 12 medidos sobre el arco.
        private void Arc(VertexHelper vh, Orbit orbit, Vector2 middle, Vector2 radius, float start, float sweep, float width, bool halo)
        {
            int count = Mathf.Max(1, Mathf.CeilToInt(Segments * orbit.progress));
            Vector2 from = Point(radius, start);
            float travelled = 0f;
            for (int i = 1; i <= count; i++)
            {
                Vector2 to = Point(radius, start - sweep * i / count);
                float length = Vector2.Distance(from, to);
                if (!orbit.locked)
                    Segment(vh, middle, radius, from, to, width, orbit, halo);
                else if (length > 0f)
                {
                    float done = 0f;
                    while (done < length)
                    {
                        float phase = Mathf.Repeat(travelled + done, 22f);
                        bool dash = phase < 10f;
                        float step = Mathf.Max(0.01f, Mathf.Min((dash ? 10f : 22f) - phase, length - done));
                        if (dash)
                            Segment(vh, middle, radius, Vector2.Lerp(from, to, done / length), Vector2.Lerp(from, to, (done + step) / length), width, orbit, halo);
                        done += step;
                    }
                }
                travelled += length;
                from = to;
            }
        }

        // Más apagada lejos (arriba) que cerca (abajo).
        private Color Tint(Orbit orbit, float height, bool halo)
        {
            float t = Mathf.Clamp01(0.5f - height * 0.5f); // 0 = arriba de la órbita
            Color tint;
            float alpha;
            if (halo)
            {
                tint = Orange;
                alpha = 0.13f;
            }
            else if (orbit.selected)
            {
                tint = Orange;
                alpha = Mathf.Lerp(0.55f, 1f, t);
            }
            else
            {
                tint = Color.Lerp(Far, Near, t);
                alpha = Mathf.Lerp(orbit.locked ? 0.4f : 0.65f, orbit.locked ? 0.45f : 0.95f, t);
            }
            tint.a = UiMotion.Light(alpha);
            return tint * color;
        }

        private void Segment(VertexHelper vh, Vector2 middle, Vector2 radius, Vector2 a, Vector2 b, float width, Orbit orbit, bool halo)
        {
            Vector2 direction = (b - a).normalized;
            var normal = new Vector2(-direction.y, direction.x);
            float inner = Mathf.Max(0f, width * 0.5f - Feather * 0.5f);
            float outer = inner + Feather;
            float height = Mathf.Max(1f, radius.y);
            Color32 solidA = Tint(orbit, a.y / height, halo), solidB = Tint(orbit, b.y / height, halo);
            Color32 clearA = solidA, clearB = solidB;
            clearA.a = clearB.a = 0;

            int first = vh.currentVertCount;
            Vertex(vh, middle + a + normal * outer, clearA);
            Vertex(vh, middle + a + normal * inner, solidA);
            Vertex(vh, middle + a - normal * inner, solidA);
            Vertex(vh, middle + a - normal * outer, clearA);
            Vertex(vh, middle + b + normal * outer, clearB);
            Vertex(vh, middle + b + normal * inner, solidB);
            Vertex(vh, middle + b - normal * inner, solidB);
            Vertex(vh, middle + b - normal * outer, clearB);
            for (int row = 0; row < 3; row++)
            {
                vh.AddTriangle(first + row, first + row + 4, first + row + 5);
                vh.AddTriangle(first + row, first + row + 5, first + row + 1);
            }
        }

        private void Disc(VertexHelper vh, Vector2 position, float radius, Color32 tint)
        {
            const int sides = 10;
            int first = vh.currentVertCount;
            Vertex(vh, position, tint);
            for (int i = 0; i < sides; i++)
            {
                float a = i * 2f * Mathf.PI / sides;
                Vertex(vh, position + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius, tint);
            }
            for (int i = 0; i < sides; i++) vh.AddTriangle(first, first + 1 + i, first + 1 + (i + 1) % sides);
        }

        private static void Vertex(VertexHelper vh, Vector2 position, Color32 tint) => vh.AddVert(position, tint, Vector2.zero);
    }
}
