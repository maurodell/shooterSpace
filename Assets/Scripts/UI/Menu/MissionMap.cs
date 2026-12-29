using NavesShooter.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NavesShooter.UI.Menu
{
    // HUB 1: mapa del sistema (grilla, estrella, órbitas y planetas) y elección de la misión.
    public class MissionMap : MonoBehaviour
    {
        [SerializeField] private MenuCatalog catalog;
        [SerializeField] private HubPanel hub;
        [SerializeField] private RawImage grid;
        [SerializeField] private Material gridMaterial;
        [SerializeField] private Material planetMaterial;
        [SerializeField] private OrbitGraphic orbitGraphic;
        [SerializeField] private RectTransform star;
        [SerializeField, Tooltip("Uno por planeta del catálogo, en el mismo orden.")] private PlanetButton[] planets;
        [SerializeField] private CanvasGroup header;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text info;

        private const float WarningTime = 2.2f;
        private static readonly Color Orange = new Color32(0xE0, 0x92, 0x2F, 0xFF);
        private static readonly Color Ice = new Color32(0xC4, 0xD6, 0xE4, 0xFF);

        private OrbitGraphic.Orbit[] orbits;
        private Material material;
        private float elapsed = -1000f; // hasta que el HUB arranca no se ve nada
        private float warning;

        public event System.Action Refreshed;

        private void Awake()
        {
            material = new Material(gridMaterial) { hideFlags = HideFlags.DontSave };
            grid.material = material;
            hub.Opening += delay => elapsed = -delay;

            int count = Mathf.Min(planets.Length, catalog.planets.Length);
            orbits = new OrbitGraphic.Orbit[count];
            for (int i = 0; i < count; i++)
            {
                PlanetDefinition planet = catalog.planets[i];
                float angle = planet.angle * Mathf.Deg2Rad;
                Vector2 anchor = orbitGraphic.Center + new Vector2(planet.orbit.x * Mathf.Cos(angle), planet.orbit.y * Mathf.Sin(angle));
                planets[i].Init(planet, i, planetMaterial, anchor);
                orbits[i] = new OrbitGraphic.Orbit { radius = planet.orbit, angle = planet.angle };

                int index = i;
                planets[i].Button.onClick.AddListener(() => Select(index));
            }
            star.anchorMin = star.anchorMax = orbitGraphic.Center;
        }

        private void Start() => Refresh();

        private void OnDestroy()
        {
            if (material != null) Destroy(material);
        }

        public void Refresh()
        {
            int playable = 0;
            for (int i = 0; i < orbits.Length; i++)
            {
                PlanetState state = catalog.planets[i].level == null ? PlanetState.ComingSoon
                    : i < PlayerProgress.Completed ? PlanetState.Completed
                    : i == PlayerProgress.Completed ? PlanetState.Available : PlanetState.Locked;
                if (state != PlanetState.ComingSoon) playable++;
                bool selected = i == PlayerProgress.Planet;
                planets[i].Show(state, selected);
                orbits[i].locked = state == PlanetState.Locked || state == PlanetState.ComingSoon;
                orbits[i].selected = selected;
            }
            title.text = "SISTEMA " + (PlayerProgress.Cycle + 1) + " <space=0.6em><color=#39FF88>" + PlayerProgress.Completed + "/" + playable + "</color>";
            ShowMission();
            Refreshed?.Invoke();
        }

        private void ShowMission()
        {
            warning = 0f;
            info.color = Orange;
            info.text = "MISIÓN: " + catalog.planets[PlayerProgress.Planet].displayName;
        }

        private void Select(int index)
        {
            PlanetButton planet = planets[index];
            if (planet.State == PlanetState.Locked || planet.State == PlanetState.ComingSoon)
            {
                planet.Shake();
                info.color = Ice;
                info.text = planet.State == PlanetState.ComingSoon
                    ? planet.Definition.displayName + ": PRÓXIMAMENTE"
                    : "COMPLETÁ " + catalog.planets[index - 1].displayName + " PRIMERO";
                warning = WarningTime;
                return;
            }
            PlayerProgress.SelectPlanet(index);
            Refresh();
        }

        private void Update()
        {
            elapsed += UiMotion.DeltaTime;
            float clock = Time.unscaledTime;

            Rect rect = grid.rectTransform.rect;
            float far = rect.size.magnitude * 0.5f + 160f;
            float wave = UiMotion.Progress(elapsed, 0.4f, 0.9f);
            material.SetVector("_Size", rect.size);
            material.SetFloat("_Wave", wave * far);
            material.SetFloat("_Settled", wave >= 1f ? 1f : 0f);
            material.SetFloat("_Clock", clock);

            for (int i = 0; i < orbits.Length; i++)
            {
                orbits[i].progress = EaseCubic(UiMotion.Progress(elapsed, 0.8f + i * 0.12f, 0.7f));
                planets[i].Tick(elapsed, clock);
            }
            orbitGraphic.Draw(orbits, clock);

            float s = EaseCubic(UiMotion.Progress(elapsed, 0.6f, 0.5f)) * (1f + 0.05f * Mathf.Sin(clock * 1.7f));
            star.localScale = new Vector3(s, s, 1f);
            header.alpha = UiMotion.Light(UiMotion.Flicker(UiMotion.Progress(elapsed, 0.8f, 0.5f)));

            if (warning <= 0f) return;
            warning -= Time.unscaledDeltaTime;
            if (warning <= 0f) ShowMission();
        }

        private static float EaseCubic(float x) => 1f - Mathf.Pow(1f - x, 3f);
    }
}
