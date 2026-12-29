using UnityEngine;
using UnityEngine.EventSystems;

namespace NavesShooter.UI.Menu
{
    // Arrastre horizontal del carrusel: resistencia en los extremos, inercia corta y ajuste a la tarjeta más cercana
    // (o al final de la lista). Las tarjetas no reciben el click si hubo arrastre. Valores de js/hub-base.js.
    public class TechCarousel : MonoBehaviour, IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private RectTransform view;
        [SerializeField] private RectTransform track;
        [SerializeField, Tooltip("Ancho de tarjeta más separación.")] private float stride = 290f;

        private const float Threshold = 12f; // menos que esto es un toque, en unidades del canvas
        private const float Resistance = 0.35f;

        private Canvas canvas;
        private float x, target, from, travel, velocity, lastTime, viewWidth;
        private bool dragging;

        private float Min => Mathf.Min(0f, view.rect.width - track.rect.width);

        private void Awake() => canvas = GetComponentInParent<Canvas>().rootCanvas;

        public void ResetPosition() => x = target = 0f;

        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            eventData.useDragThreshold = true;
            EventSystem.current.pixelDragThreshold = Mathf.RoundToInt(Threshold * canvas.scaleFactor);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            dragging = true;
            from = x;
            travel = velocity = 0f;
            lastTime = Time.unscaledTime;
        }

        public void OnDrag(PointerEventData eventData)
        {
            float delta = eventData.delta.x / canvas.scaleFactor;
            float dt = Time.unscaledTime - lastTime;
            if (dt > 0f)
            {
                velocity = velocity * 0.6f + delta / dt * 0.4f;
                lastTime = Time.unscaledTime;
            }
            travel += delta;
            float min = Min;
            x = from + travel;
            if (x > 0f) x *= Resistance;
            else if (x < min) x = min + (x - min) * Resistance;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            dragging = false;
            if (Time.unscaledTime - lastTime > 0.08f) velocity = 0f; // soltó con el dedo quieto
            target = Snap(x + velocity * 0.22f);
        }

        private float Snap(float value)
        {
            float min = Min;
            value = Mathf.Clamp(value, min, 0f);
            float snapped = Mathf.Max(min, Mathf.Round(value / stride) * stride);
            return Mathf.Abs(value - min) < Mathf.Abs(value - snapped) ? min : snapped;
        }

        private void Update()
        {
            if (!Mathf.Approximately(viewWidth, view.rect.width))
            {
                viewWidth = view.rect.width;
                x = target = Snap(target);
            }
            if (!dragging) x = Mathf.Abs(target - x) < 0.5f ? target : x + (target - x) * (1f - Mathf.Exp(-9f * UiMotion.DeltaTime));
            track.anchoredPosition = new Vector2(x, track.anchoredPosition.y);
        }
    }
}
