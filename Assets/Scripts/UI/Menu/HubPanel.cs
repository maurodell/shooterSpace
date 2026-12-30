using UnityEngine;
using UnityEngine.UI;

namespace NavesShooter.UI.Menu
{
    // Un HUB del menú. Abrir: el marco crece desde el centro (a lo ancho y después a lo alto), pasa una línea de
    // barrido y el contenido se enciende con parpadeo. Cerrar es lo inverso. Tiempos de css/ui.css (.hub).
    public class HubPanel : MonoBehaviour
    {
        [SerializeField] private RectTransform frame;
        [SerializeField] private Image frameImage;
        [SerializeField] private CanvasGroup frameGroup;
        [SerializeField] private Image scan;
        [SerializeField] private CanvasGroup body;
        [SerializeField, Tooltip("Apagado: el contenido anima cada pieza por su cuenta.")] private bool flickerBody = true;

        private const float Margin = 14f;
        private const float HalfLine = 3f;
        private static readonly Color Ice = new Color32(0xC4, 0xD6, 0xE4, 0xFF);
        private static readonly Color White = new Color32(0xE8, 0xF2, 0xFA, 0xFF);
        private static readonly Color Closing = new Color(8 / 255f, 8 / 255f, 10 / 255f, 0.97f);

        private RectTransform rectTransform;
        private Color baseColor;
        private float time;
        private float delay;
        private bool closing;

        private void Awake()
        {
            rectTransform = (RectTransform)transform;
            baseColor = frameImage.color;
            Hide();
        }

        private void Hide()
        {
            frameGroup.alpha = 0f;
            body.alpha = 0f;
            body.blocksRaycasts = false;
            SetScan(0f, 0f);
            enabled = false;
        }

        // Empieza a abrirse dentro de `delay` segundos.
        public event System.Action<float> Opening;

        public void Open(float startDelay)
        {
            Play(false, startDelay);
            Opening?.Invoke(startDelay);
        }
        public void Close(float startDelay) => Play(true, startDelay);

        private void Play(bool close, float startDelay)
        {
            closing = close;
            delay = startDelay;
            time = 0f;
            body.blocksRaycasts = false;
            if (!close) Hide();
            frameImage.color = baseColor;
            enabled = true;
        }

        private void Update()
        {
            time += UiMotion.DeltaTime;
            float t = time - delay;
            if (t < 0f) return;
            if (closing) UpdateClose(t);
            else UpdateOpen(t);
        }

        private void UpdateOpen(float t)
        {
            float p = Mathf.Clamp01(t / 0.7f);
            float width = p < 0.45f ? UiMotion.EaseOut(p / 0.45f) : 1f;
            float height = p < 0.45f ? 0f : UiMotion.Snap((p - 0.45f) / 0.55f);
            SetFrame(width, height);
            frameGroup.alpha = Mathf.Clamp01(p / 0.1f);

            float s = UiMotion.Progress(t, 0.6f, 0.6f);
            float alpha = s < 0.1f ? s * 8f : s < 0.85f ? Mathf.Lerp(0.8f, 0.5f, (s - 0.1f) / 0.75f) : Mathf.Lerp(0.5f, 0f, (s - 0.85f) / 0.15f);
            SetScan(s, t < 0.6f ? 0f : alpha);

            float content = UiMotion.Progress(t, 0.8f, 0.5f);
            body.alpha = flickerBody ? UiMotion.Light(UiMotion.Flicker(content)) : 1f;

            if (t < 1.3f) return;
            body.blocksRaycasts = true;
            enabled = false;
        }

        private void UpdateClose(float t)
        {
            float content = Mathf.Clamp01(t / 0.25f);
            float alpha = content < 0.35f ? Mathf.Lerp(1f, 0.25f, content / 0.35f)
                : content < 0.55f ? Mathf.Lerp(0.25f, 0.8f, (content - 0.35f) / 0.2f)
                : Mathf.Lerp(0.8f, 0f, (content - 0.55f) / 0.45f);
            body.alpha = UiMotion.Light(alpha);
            SetScan(0f, 0f);

            float p = UiMotion.Progress(t, 0.15f, 0.65f);
            if (p < 0.55f)
            {
                SetFrame(1f, 1f - UiMotion.Bezier(p / 0.55f, 0.6f, 0f, 0.8f, 0.4f));
                frameImage.color = Color.Lerp(baseColor, Closing, p / 0.54f);
            }
            else
            {
                float x = UiMotion.EaseIn((p - 0.55f) / 0.45f);
                SetFrame(1f - x, 0f);
                frameImage.color = Color.Lerp(Ice, White, x);
            }
            frameGroup.alpha = p < 0.9f ? 1f : Mathf.Clamp01((1f - p) / 0.1f);

            if (p >= 1f) enabled = false;
        }

        // 0 = hecho una línea en el centro; 1 = abierto, a `Margin` del borde de la franja.
        private void SetFrame(float width, float height)
        {
            Vector2 size = rectTransform.rect.size;
            float x = Mathf.Lerp(size.x * 0.5f, Margin, width);
            float y = Mathf.Lerp(size.y * 0.5f - HalfLine, Margin, height);
            frame.offsetMin = new Vector2(x, y);
            frame.offsetMax = new Vector2(-x, -y);
        }

        // position: 0 = arriba del marco, 1 = abajo.
        private void SetScan(float position, float alpha)
        {
            RectTransform line = scan.rectTransform;
            line.anchorMin = new Vector2(0f, 1f - position);
            line.anchorMax = new Vector2(1f, 1f - position);
            Color color = Ice;
            color.a = UiMotion.Light(alpha);
            scan.color = color;
        }
    }
}
