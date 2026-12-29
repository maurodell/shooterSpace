using NavesShooter.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NavesShooter.UI.Menu
{
    public enum PlanetState { Locked, Available, Completed, ComingSoon }

    // Un planeta del mapa: esfera de partículas, atmósfera, mira de selección, candado o tilde y etiqueta.
    public class PlanetButton : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private FitToParent fit;
        [SerializeField, Tooltip("Lo que crece al aparecer: atmósfera, esfera y mira.")] private RectTransform visual;
        [SerializeField] private Image halo;
        [SerializeField] private RawImage sphere;
        [SerializeField] private Image reticle;
        [SerializeField, Tooltip("Candado, tilde y etiqueta: entran con parpadeo.")] private CanvasGroup details;
        [SerializeField] private RectTransform lockIcon;
        [SerializeField] private GameObject checkIcon;
        [SerializeField] private RectTransform labelBack;
        [SerializeField] private TMP_Text label;

        private const float Margin = 3f; // lo que la malla de la esfera sobresale para que entre el contorno
        private const float ShakeTime = 0.35f;
        private static readonly Color Orange = new Color32(0xE0, 0x92, 0x2F, 0xFF);
        private static readonly Color Green = new Color32(0x39, 0xFF, 0x88, 0xFF);
        private static readonly Color Outline = new Color32(0xB2, 0xCE, 0xE4, 0xFF);
        private static readonly Color Far = new Color32(0x70, 0x92, 0xB2, 0xFF);
        private static readonly Color Haze = new Color32(0x1E, 0x24, 0x2A, 0xFF);
        private static readonly Color Steel = new Color32(0x3E, 0x4B, 0x5A, 0xFF);

        private Material material;
        private Texture2D dots;
        private int index;
        private float shake = ShakeTime;

        public Button Button => button;
        public PlanetDefinition Definition { get; private set; }
        public PlanetState State { get; private set; }
        public bool Selected { get; private set; }

        public void Init(PlanetDefinition planet, int planetIndex, Material sphereMaterial, Vector2 anchor)
        {
            Definition = planet;
            index = planetIndex;
            var rect = (RectTransform)transform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = Vector2.zero;
            fit.Configure(planet.size, planet.fit);

            dots = PlanetDots.Build(planet.points, planetIndex + 11, planet.size * 0.5f);
            material = new Material(sphereMaterial) { hideFlags = HideFlags.DontSave };
            material.SetFloat("_Tilt", planet.tilt);
            material.SetFloat("_Margin", Margin);
            sphere.texture = dots;
            sphere.material = material;
        }

        private void OnDestroy()
        {
            if (material != null) Destroy(material);
            if (dots != null) Destroy(dots);
        }

        public void Show(PlanetState state, bool selected)
        {
            State = state;
            Selected = selected;
            bool locked = state == PlanetState.Locked || state == PlanetState.ComingSoon;
            bool completed = state == PlanetState.Completed;

            halo.enabled = !locked;
            halo.color = selected ? Orange : completed ? Green : Outline;
            reticle.enabled = selected;
            lockIcon.gameObject.SetActive(locked);
            checkIcon.SetActive(completed);

            material.SetVector("_Core", locked ? Haze : Steel);
            Color ring = locked ? Far : completed ? Green : Outline;
            ring.a = locked ? 0.5f : 0.95f;
            material.SetVector("_Ring", ring);
            material.SetFloat("_RingWidth", locked ? 2f : 3.5f);
            material.SetFloat("_Dim", locked ? 0.3f : 1f);
            material.SetFloat("_Selected", selected ? 1f : 0f);

            string name = selected ? "#E0922F" : locked ? "#80A4C4" : "#E8F2FA";
            string detail = completed ? "#39FF88" : locked ? "#80A4C4" : "#C4D6E4";
            string text = state == PlanetState.Completed ? "COMPLETADO" : state == PlanetState.Available ? "DISPONIBLE"
                : state == PlanetState.Locked ? "BLOQUEADO" : "PRÓXIMAMENTE";
            label.text = "<color=" + name + ">" + Definition.displayName + "</color>\n<size=25><color=" + detail + ">" + text + "</color></size>";
            Vector2 size = label.GetPreferredValues(label.text);
            labelBack.sizeDelta = new Vector2(size.x + 24f, size.y + 8f);
        }

        public void Shake() => shake = 0f;

        // elapsed: segundos desde que arrancó el HUB (tiempos T_PLANET y .planet de la maqueta).
        public void Tick(float elapsed, float clock)
        {
            float p = 1f - Mathf.Pow(1f - UiMotion.Progress(elapsed, 1.2f + index * 0.15f, 0.45f), 3f);
            visual.localScale = new Vector3(p, p, 1f);
            details.alpha = UiMotion.Light(UiMotion.Flicker(UiMotion.Progress(elapsed, 1.4f + index * 0.15f, 0.45f)));

            float radius = ((RectTransform)transform).rect.width * 0.5f;
            bool locked = State == PlanetState.Locked || State == PlanetState.ComingSoon;
            material.SetFloat("_Radius", radius);
            material.SetFloat("_Yaw", locked ? index : index + clock * 0.22f);
            material.SetFloat("_Clock", clock);

            if (Selected)
            {
                RectTransform mira = reticle.rectTransform;
                float side = 2f * (radius + 16f + 2.5f * Mathf.Sin(clock * 3f)) * 100f / 88f;
                mira.sizeDelta = new Vector2(side, side);
                mira.localEulerAngles = new Vector3(0f, 0f, -clock * 0.35f * Mathf.Rad2Deg);
            }

            if (!locked) return;
            shake = Mathf.Min(shake + UiMotion.DeltaTime, ShakeTime);
            float s = shake / ShakeTime;
            // Ida y vuelta: izquierda en 20% y 60%, derecha en 40% y 80%.
            float offset = s < 0.2f ? -s / 0.2f : s < 0.8f ? Mathf.PingPong((s - 0.2f) / 0.2f, 1f) * 2f - 1f : (1f - s) / 0.2f;
            lockIcon.anchoredPosition = new Vector2(offset * 0.09f * radius, 0f);
        }
    }
}
