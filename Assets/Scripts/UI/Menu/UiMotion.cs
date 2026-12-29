using UnityEngine;

namespace NavesShooter.UI.Menu
{
    // Curvas y fotogramas clave de las animaciones de la maqueta (css/ui.css), sin librería de tweening.
    public static class UiMotion
    {
        // Tope por frame: el primero después de cargar la escena es largo y se saltearía la animación.
        public static float DeltaTime => Mathf.Min(Time.unscaledDeltaTime, 0.05f);

        public static float Progress(float time, float delay, float duration) => Mathf.Clamp01((time - delay) / duration);

        public static float Ease(float x) => Bezier(x, 0.25f, 0.1f, 0.25f, 1f);
        public static float EaseIn(float x) => Bezier(x, 0.42f, 0f, 1f, 1f);
        public static float EaseOut(float x) => Bezier(x, 0f, 0f, 0.58f, 1f);
        public static float EaseInOut(float x) => Bezier(x, 0.42f, 0f, 0.58f, 1f);
        // La de las aperturas: cubic-bezier(.2, .8, .2, 1).
        public static float Snap(float x) => Bezier(x, 0.2f, 0.8f, 0.2f, 1f);

        // cubic-bezier(x1, y1, x2, y2) de CSS.
        public static float Bezier(float x, float x1, float y1, float x2, float y2)
        {
            if (x <= 0f) return 0f;
            if (x >= 1f) return 1f;
            float low = 0f, high = 1f, t = x;
            for (int i = 0; i < 16; i++)
            {
                if (Cubic(t, x1, x2) < x) low = t;
                else high = t;
                t = (low + high) * 0.5f;
            }
            return Cubic(t, y1, y2);
        }

        private static float Cubic(float t, float a, float b)
        {
            float u = 1f - t;
            return 3f * u * u * t * a + 3f * u * t * t * b + t * t * t;
        }

        // Parpadeo de encendido (@keyframes hub-flicker).
        public static float Flicker(float x)
        {
            if (x <= 0f) return 0f;
            if (x < 0.2f) return Mathf.Lerp(0f, 0.7f, x / 0.2f);
            if (x < 0.32f) return Mathf.Lerp(0.7f, 0.1f, (x - 0.2f) / 0.12f);
            if (x < 0.5f) return Mathf.Lerp(0.1f, 0.9f, (x - 0.32f) / 0.18f);
            if (x < 0.62f) return Mathf.Lerp(0.9f, 0.35f, (x - 0.5f) / 0.12f);
            return Mathf.Lerp(0.35f, 1f, (x - 0.62f) / 0.38f);
        }

        // Alfa de algo claro sobre fondo oscuro, como se ve en el navegador: la UI de Unity mezcla en lineal.
        public static float Light(float alpha) => Mathf.Pow(alpha, 2.2f);

        // Alfa de algo oscuro sobre fondo claro.
        public static float Dark(float alpha) => 1f - Mathf.Pow(1f - alpha, 2.2f);
    }
}
