using NavesShooter.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NavesShooter.UI.Menu
{
    // Botón START: tres anillos que giran a distinta velocidad y núcleo quieto con la misión elegida. Entra girando
    // cuando abre su HUB y, al salir, los anillos aceleran. Tiempos de css/ui.css (#start) y js/launch.js.
    public class StartButton : MonoBehaviour
    {
        [SerializeField] private MenuCatalog catalog;
        [SerializeField] private HubPanel hub;
        [SerializeField] private MissionMap missionMap;
        [SerializeField] private Button button;
        [SerializeField, Tooltip("Dibujado a 460 unidades: se escala al tamaño del botón.")] private RectTransform content;
        [SerializeField] private CanvasGroup group;
        [SerializeField, Tooltip("Anillos A, B y C.")] private RectTransform[] rings;
        [SerializeField] private Image core;
        [SerializeField] private TMP_Text label;
        [SerializeField] private TMP_Text mission;

        private const float DesignSize = 460f;
        private const float MaxSpin = 22f;
        private const float SpinUpTime = 1f;
        private static readonly float[] TurnTimes = { 48f, -70f, 60f }; // segundos por vuelta; positivo = horario
        private static readonly Color White = new Color32(0xE8, 0xF2, 0xFA, 0xFF);
        private static readonly Color Orange = new Color32(0xE0, 0x92, 0x2F, 0xFF);

        private readonly float[] angles = new float[3];
        private float elapsed = -1000f;
        private float launch = -1f;

        public Button Button => button;

        private void Awake()
        {
            hub.Opening += delay => elapsed = -delay;
            missionMap.Refreshed += ShowMission;
        }

        private void Start() => ShowMission();

        public void SetLaunching()
        {
            launch = 0f;
            label.text = "SALIDA";
            label.color = Orange;
            label.fontSize = 53f;
        }

        private void ShowMission() => mission.text = catalog.planets[PlayerProgress.Planet].displayName;

        private void Update()
        {
            float delta = UiMotion.DeltaTime;
            elapsed += delta;

            float speed = 1f;
            if (launch >= 0f)
            {
                launch += delta;
                float k = Mathf.Clamp01(launch / SpinUpTime);
                speed = Mathf.Lerp(1f, MaxSpin, k * k);
                core.canvasRenderer.SetAlpha(UiMotion.Dark(Mathf.Lerp(0.92f, 0.5f, launch / 0.3f) / 0.92f));
            }
            for (int i = 0; i < rings.Length; i++)
            {
                angles[i] = Mathf.Repeat(angles[i] - 360f / TurnTimes[i] * speed * delta, 360f);
                rings[i].localEulerAngles = new Vector3(0f, 0f, angles[i]);
            }

            float p = UiMotion.Snap(UiMotion.Progress(elapsed, 0.8f, 0.9f));
            float scale = ((RectTransform)transform).rect.width / DesignSize * Mathf.Lerp(0.35f, 1f, p);
            content.localScale = new Vector3(scale, scale, 1f);
            content.localEulerAngles = new Vector3(0f, 0f, (1f - p) * 50f);
            group.alpha = UiMotion.Light(p);
        }
    }
}
