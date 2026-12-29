using UnityEngine;

namespace NavesShooter.UI.Menu
{
    // Textura de puntos de un planeta para NavesShooter/MenuPlanet: puntos en espiral de Fibonacci y conexiones entre
    // algunos vecinos, en proyección longitud/latitud. R = punto, G = punto grande, B = conexión.
    public static class PlanetDots
    {
        private const int Width = 512;
        private const int Height = 256;

        // radius: radio de referencia del planeta, en unidades, para que los puntos midan como en la maqueta.
        public static Texture2D Build(int points, int seed, float radius)
        {
            var pixels = new Color32[Width * Height];
            var random = new System.Random(seed);
            var positions = new Vector2[points]; // longitud, latitud
            var sizes = new float[points];
            for (int n = 0; n < points; n++)
            {
                float y = 1f - 2f * (n + 0.5f) / points;
                positions[n] = new Vector2(Mathf.Repeat(n * 2.39996f + Mathf.PI, 2f * Mathf.PI) - Mathf.PI, Mathf.Asin(y));
                double a = random.NextDouble(), b = random.NextDouble();
                sizes[n] = (0.5f + (float)(a * b) * 1.6f) * 2f;
            }

            int[] steps = { 21, 34, 55 };
            for (int n = 0; n < 80; n++)
            {
                int from = random.Next(points);
                int to = from + steps[random.Next(steps.Length)];
                if (to < points) Line(pixels, positions[from], positions[to], 1.2f / radius);
            }

            for (int n = 0; n < points; n++)
                Dot(pixels, positions[n], sizes[n] * 0.5f / radius, sizes[n] > 3f ? 1 : 0);

            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false, true)
            {
                name = "PlanetDots",
                wrapModeU = TextureWrapMode.Repeat,
                wrapModeV = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        // Cuadrado de semilado `half` radianes; en longitud se ensancha según la latitud para que se vea cuadrado.
        private static void Dot(Color32[] pixels, Vector2 at, float half, int channel)
        {
            float texelX = 2f * Mathf.PI / Width, texelY = Mathf.PI / Height;
            float halfX = half / Mathf.Max(0.05f, Mathf.Cos(at.y));
            float cx = (at.x + Mathf.PI) / texelX, cy = (at.y + Mathf.PI * 0.5f) / texelY;
            float hx = halfX / texelX, hy = half / texelY;
            for (int y = Mathf.FloorToInt(cy - hy); y <= Mathf.FloorToInt(cy + hy); y++)
            {
                if (y < 0 || y >= Height) continue;
                float coverY = Mathf.Clamp01(Mathf.Min(y + 1f, cy + hy) - Mathf.Max(y, cy - hy));
                for (int x = Mathf.FloorToInt(cx - hx); x <= Mathf.FloorToInt(cx + hx); x++)
                {
                    float cover = coverY * Mathf.Clamp01(Mathf.Min(x + 1f, cx + hx) - Mathf.Max(x, cx - hx));
                    Set(pixels, x, y, channel, cover);
                }
            }
        }

        private static void Line(Color32[] pixels, Vector2 a, Vector2 b, float width)
        {
            float delta = Mathf.DeltaAngle(a.x * Mathf.Rad2Deg, b.x * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            int count = Mathf.CeilToInt(new Vector2(delta, b.y - a.y).magnitude * Height / Mathf.PI * 2f) + 1;
            for (int i = 0; i <= count; i++)
            {
                float t = i / (float)count;
                float longitude = a.x + delta * t, latitude = Mathf.Lerp(a.y, b.y, t);
                if (longitude > Mathf.PI) longitude -= 2f * Mathf.PI;
                else if (longitude < -Mathf.PI) longitude += 2f * Mathf.PI;
                Dot(pixels, new Vector2(longitude, latitude), width * 0.5f, 2);
            }
        }

        private static void Set(Color32[] pixels, int x, int y, int channel, float cover)
        {
            int index = y * Width + (x % Width + Width) % Width;
            Color32 pixel = pixels[index];
            byte value = (byte)Mathf.RoundToInt(cover * 255f);
            if (channel == 0) pixel.r = (byte)Mathf.Max(pixel.r, value);
            else if (channel == 1) pixel.g = (byte)Mathf.Max(pixel.g, value);
            else pixel.b = (byte)Mathf.Max(pixel.b, value);
            pixels[index] = pixel;
        }
    }
}
