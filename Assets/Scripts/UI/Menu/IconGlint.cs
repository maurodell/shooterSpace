using UnityEngine;
using UnityEngine.UI;

namespace NavesShooter.UI.Menu
{
    // Ícono con destello (.glint-halo y .glint-spark de css/ui.css): el halo respira y, cada tanto, un trazo corto
    // recorre el contorno.
    public class IconGlint : MonoBehaviour
    {
        [SerializeField] private Graphic halo;
        [SerializeField] private SpriteArc spark;
        [SerializeField] private Color haloColor = Color.white;
        [SerializeField] private Color haloPeak = Color.white;
        [SerializeField, Tooltip("Desfase en segundos, para que los íconos no destellen juntos.")] private float offset;

        private const float Period = 6f;

        private void Update()
        {
            float t = Mathf.Repeat((Time.unscaledTime + offset) / Period, 1f);

            float peak = t < 0.32f ? UiMotion.EaseInOut(t / 0.32f) : 1f - UiMotion.EaseInOut((t - 0.32f) / 0.28f);
            Color color = Color.Lerp(haloColor, haloPeak, peak);
            color.a = UiMotion.Light(Mathf.Lerp(0.55f, 1f, peak));
            halo.color = color;

            float alpha = t < 0.08f ? t / 0.08f : t < 0.32f ? 1f : Mathf.Clamp01((0.42f - t) / 0.1f);
            spark.canvasRenderer.SetAlpha(UiMotion.Light(alpha));
            if (alpha > 0f) spark.Travel = UiMotion.EaseInOut(t / 0.42f);
        }
    }
}
