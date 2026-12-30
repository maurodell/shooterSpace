using NavesShooter.Core;
using UnityEngine;
using UnityEngine.UI;

namespace NavesShooter.UI
{
    // Barra de munición del HUD: celdas inclinadas ámbar (SegmentedBarGraphic). Solo escucha los eventos de Ammo; el
    // Update anima hacia el último valor recibido sin consultar la munición: el relleno sigue al objetivo con un lerp
    // exponencial, la recarga (de al menos `flashMinAmount`, así la regeneración pasiva de a 1 no destella) prende
    // `flash` y escala `cells` en un pulso, por debajo de `lowFraction` la barra parpadea lento y en 0 las celdas vacías
    // pasan a `emptyColor`, parpadean y aparece `emptyLabel`. Parpadeos y destello con CanvasRenderer.SetAlpha (sin
    // reconstruir mallas). Tiempo sin escalar: las animaciones terminan aunque el juego se congele.
    public class AmmoBar : MonoBehaviour
    {
        [SerializeField] private Ammo ammo;

        [Header("Partes")]
        [SerializeField, Tooltip("Se escala en el pulso de recarga (pivot al centro).")] private SegmentedBarGraphic cells;
        [SerializeField, Tooltip("Graphic blanco con la misma forma, sobre la barra.")] private Graphic flash;
        [SerializeField, Tooltip("Texto \"SIN CARGA\", activo solo en 0.")] private GameObject emptyLabel;

        [Header("Colores")]
        [SerializeField, Tooltip("Contorno de las celdas en 0.")] private Color emptyColor = new Color(1f, 0.35f, 0.24f, 0.7f);

        [Header("Animación")]
        [SerializeField, Min(0f), Tooltip("Rapidez con que el relleno alcanza el valor (1/s).")] private float fillSharpness = 18f;
        [SerializeField, Min(1), Tooltip("Recarga mínima que destella.")] private int flashMinAmount = 2;
        [SerializeField, Range(0f, 1f), Tooltip("Opacidad percibida del destello al empezar.")] private float flashAlpha = 0.85f;
        [SerializeField, Min(0.01f)] private float flashDuration = 0.2f;
        [SerializeField, Min(1f)] private float pulseScale = 1.03f;
        [SerializeField, Min(0.01f)] private float pulseDuration = 0.15f;
        [SerializeField, Range(0f, 1f), Tooltip("Por debajo de esta fracción la barra parpadea.")] private float lowFraction = 0.2f;
        [SerializeField, Min(0f), Tooltip("Parpadeos por segundo con poca munición.")] private float lowBlinkRate = 1.2f;
        [SerializeField, Range(0f, 1f), Tooltip("Opacidad percibida mínima del parpadeo.")] private float lowBlinkMin = 0.35f;
        [SerializeField, Min(0f), Tooltip("Parpadeos por segundo en 0.")] private float emptyBlinkRate = 2.5f;
        [SerializeField, Range(0f, 1f)] private float emptyBlinkMin = 0.2f;

        private Color normalOutline;
        private float targetFill;
        private float displayFill;
        private bool low;
        private bool empty;
        private float flashTime = -1f;
        private float pulseTime = -1f;
        private float blinkTime;

        private void Awake()
        {
            if (cells != null) normalOutline = cells.EmptyOutline;
            // Guardado con alfa 0 para que no tape la barra en el Editor; el destello lo anima con SetAlpha.
            if (flash != null)
            {
                Color c = flash.color;
                c.a = 1f;
                flash.color = c;
                flash.canvasRenderer.SetAlpha(0f);
            }
        }

        // En Start y no en OnEnable: el Awake de Ammo (que fija la munición inicial) ya corrió.
        private void Start()
        {
            if (ammo == null) return;
            SetValue(ammo.Current, ammo.Max);
            displayFill = targetFill;
            ApplyFill();
        }

        private void OnEnable()
        {
            if (ammo == null) return;
            ammo.OnAmmoChanged += SetValue;
            ammo.OnAmmoRefilled += OnRefilled;
        }

        private void OnDisable()
        {
            if (ammo == null) return;
            ammo.OnAmmoChanged -= SetValue;
            ammo.OnAmmoRefilled -= OnRefilled;
        }

        private void SetValue(int current, int max)
        {
            targetFill = max > 0 ? Mathf.Clamp01((float)current / max) : 0f;

            bool isEmpty = current <= 0;
            bool isLow = !isEmpty && targetFill < lowFraction;
            if (isEmpty == empty && isLow == low) return;

            if (isEmpty != empty)
            {
                if (cells != null) cells.EmptyOutline = isEmpty ? emptyColor : normalOutline;
                if (emptyLabel != null) emptyLabel.SetActive(isEmpty);
            }
            empty = isEmpty;
            low = isLow;
            blinkTime = 0f;
            if (cells != null) cells.canvasRenderer.SetAlpha(1f);
        }

        private void OnRefilled(int amount)
        {
            if (amount < flashMinAmount) return;
            flashTime = 0f;
            pulseTime = 0f;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (!Mathf.Approximately(displayFill, targetFill))
            {
                displayFill = Mathf.Lerp(displayFill, targetFill, 1f - Mathf.Exp(-fillSharpness * dt));
                if (Mathf.Abs(displayFill - targetFill) < 0.001f) displayFill = targetFill;
                ApplyFill();
            }

            if ((low || empty) && cells != null)
            {
                blinkTime += dt;
                float alpha = empty ? Blink(emptyBlinkRate, emptyBlinkMin) : Blink(lowBlinkRate, lowBlinkMin);
                cells.canvasRenderer.SetAlpha(Linear(alpha));
            }

            if (flashTime >= 0f && flash != null)
            {
                flashTime += dt;
                float k = Mathf.Clamp01(flashTime / flashDuration);
                flash.canvasRenderer.SetAlpha(Linear(flashAlpha * (1f - k) * (1f - k)));
                if (k >= 1f) flashTime = -1f;
            }

            if (pulseTime >= 0f && cells != null)
            {
                pulseTime += dt;
                float k = Mathf.Clamp01(pulseTime / pulseDuration);
                cells.rectTransform.localScale = Vector3.one * (1f + (pulseScale - 1f) * Mathf.Sin(Mathf.PI * k));
                if (k >= 1f) pulseTime = -1f;
            }
        }

        private void ApplyFill()
        {
            if (cells != null) cells.Fill = displayFill;
        }

        // Opacidad percibida entre `min` y 1, empezando en 1.
        private float Blink(float rate, float min) =>
            Mathf.Lerp(min, 1f, 0.5f + 0.5f * Mathf.Cos(blinkTime * rate * 2f * Mathf.PI));

        // El proyecto está en espacio lineal: el blending de UI es lineal (ver TouchControlFeedback.perceptualAlpha).
        private static float Linear(float alpha) =>
            QualitySettings.activeColorSpace == ColorSpace.Linear ? Mathf.GammaToLinearSpace(alpha) : alpha;
    }
}
