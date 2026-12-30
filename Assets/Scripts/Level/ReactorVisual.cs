using NavesShooter.Core;
using UnityEngine;

namespace NavesShooter.Level
{
    // Lo que se ve del reactor, separado de las reglas (Reactor). En reposo giran el anillo superior, el mineral y las
    // esquirlas, laten las luces, alternan los rayos y respira el halo. Con la nave a menos de `openRadius` se abren las
    // columnas; si se aleja, se cierran. En el final del nivel (LevelEndSequence): `TakeMineral` lleva el mineral a la
    // nave, lanza la primera onda y apaga halo y luces; `DepartureWave` lanza la segunda. Las piezas se buscan por
    // nombre bajo Pose/Modelo. Luces por MaterialPropertyBlock en tres grupos: reactor, vetas y núcleo. No anima con la
    // cámara lejos (salvo durante el final). Sin allocations por frame.
    public class ReactorVisual : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField, Tooltip("Radio de apertura (sección Reactor).")] private GameConfig config;
        [SerializeField, Tooltip("Nave del jugador: con ella cerca se abren las columnas.")] private Transform ship;

        [Header("Columnas")]
        [SerializeField, Range(0f, 60f)] private float openAngle = 38f;
        [SerializeField, Min(0.01f)] private float openDuration = 1.6f;

        [Header("Giro (grados/s)")]
        [SerializeField] private float ringSpin = 31.5f;
        [SerializeField, Tooltip("Vuelta extra del anillo superior al abrirse (grados).")] private float ringOpenTurn = 143f;
        [SerializeField] private float mineralSpin = 51.6f;
        [SerializeField] private float shardSpin = -97.4f;
        [SerializeField, Tooltip("Giro extra de las esquirlas mientras viajan a la nave (grados).")] private float shardTakeTurn = -516f;

        [Header("Mineral (unidades del modelo)")]
        [SerializeField] private float floatAmplitude = 0.225f;
        [SerializeField, Min(0f)] private float floatRate = 0.55f;
        [SerializeField] private float openLift = 1.1f;

        [Header("Ondas")]
        [SerializeField, Tooltip("Altura local de la primera onda sobre el reactor.")] private float waveHeight = 1.25f;
        [SerializeField, Tooltip("Profundidad de la segunda onda, de frente a la cámara.")] private float departureWaveDepth = 0.4f;

        [Header("Halo")]
        [SerializeField, Min(0f), Tooltip("`_Intensity` del material del halo.")] private float haloIntensity = 2f;
        [SerializeField, Min(0f), Tooltip("Cuánto crece el halo con las columnas abiertas.")] private float haloOpenBoost = 0.45f;

        [SerializeField, Min(0f), Tooltip("Sin animación con la cámara más lejos que esto de B.")] private float animateRange = 40f;

        private static readonly int EmissionId = Shader.PropertyToID("_Emission");
        private static readonly int TintId = Shader.PropertyToID("_Tint");
        private static readonly int IntensityId = Shader.PropertyToID("_Intensity");

        // Ejes locales de apertura de Columna_1..5 (Reactor_datos.json).
        private static readonly Vector3[] ColumnAxes =
        {
            new Vector3(1f, 0f, 0f),
            new Vector3(0.309f, 0f, 0.9511f),
            new Vector3(-0.809f, 0f, 0.5878f),
            new Vector3(-0.809f, 0f, -0.5878f),
            new Vector3(0.309f, 0f, -0.9511f),
        };

        // Momentos de la toma, en segundos desde TakeMineral.
        private const float HaloOffDelay = 0.4f, HaloOffTime = 1.2f;
        private const float DimDelay = 0.7f, DimTime = 1.1f;
        private const float TakeWaveDelay = 0.95f, TakeWaveTime = 0.7f, TakeWaveScale = 5.6f;
        private const float DepartureWaveTime = 0.6f, DepartureWaveScale = 4.4f;
        private const float WaveStartScale = 0.4f;

        private Camera cam;
        private Transform[] columns;
        private Transform ring, mineral, shards, wave;
        private Transform[] bolts;
        private Transform[] halos;
        private Renderer[] reactorParts, veinParts, coreParts, haloParts, haloRays;
        private Renderer sparks;
        private Vector3 mineralHome, shardsHome, waveHome, waveHomeScale;
        private Quaternion waveHomeRotation;
        private Vector3 mineralScale, shardsScale;
        private MaterialPropertyBlock block;

        private float clock;
        private float open;
        private bool ending;
        private Transform taker;
        private float takeDuration;
        private float takeTime;
        private float departureTime = -1f;

        private void Awake()
        {
            cam = Camera.main;
            block = new MaterialPropertyBlock();

            Transform model = transform.Find("Pose/Modelo");
            Transform pieces = model != null ? model.Find("Piezas") : null;
            Transform halo = model != null ? model.Find("Halo") : null;
            if (config == null || pieces == null || halo == null)
            {
                Debug.LogError($"{nameof(ReactorVisual)}: falta el GameConfig o las piezas bajo Pose/Modelo.", this);
                enabled = false;
                return;
            }

            columns = new Transform[ColumnAxes.Length];
            for (int i = 0; i < columns.Length; i++) columns[i] = pieces.Find("Columna_" + (i + 1));
            ring = pieces.Find("Anillo_Superior");
            mineral = pieces.Find("Mineral");
            shards = pieces.Find("Esquirlas");
            wave = pieces.Find("Onda");
            bolts = new[] { pieces.Find("Rayos_1"), pieces.Find("Rayos_2"), pieces.Find("Rayos_3") };

            mineralHome = mineral.localPosition;
            mineralScale = mineral.localScale;
            shardsHome = shards.localPosition;
            shardsScale = shards.localScale;
            waveHome = wave.localPosition;
            waveHomeScale = wave.localScale;
            waveHomeRotation = wave.localRotation;

            reactorParts = new[]
            {
                Part(pieces, "Base"), Part(pieces, "Anillo_Principal"), Part(pieces, "Anillo_Superior"),
                Part(pieces, "Columna_1"), Part(pieces, "Columna_2"), Part(pieces, "Columna_3"),
                Part(pieces, "Columna_4"), Part(pieces, "Columna_5"),
            };
            veinParts = new[] { Part(pieces, "Vetas") };
            coreParts = new[]
            {
                Part(pieces, "Mineral"), Part(pieces, "Esquirlas"), Part(pieces, "Onda"),
                Part(pieces, "Rayos_1"), Part(pieces, "Rayos_2"), Part(pieces, "Rayos_3"),
            };
            haloParts = new[] { Part(halo, "Halo_Aro"), Part(halo, "Halo_Bruma"), Part(halo, "Halo_Centro") };
            haloRays = new[] { Part(halo, "Halo_RayosA"), Part(halo, "Halo_RayosB") };
            halos = new[] { haloRays[0].transform, haloRays[1].transform };
            Transform sparksObject = transform.Find("Pose/Chispas");
            if (sparksObject != null) sparks = sparksObject.GetComponent<Renderer>();

            ResetState();
        }

        private static Renderer Part(Transform parent, string name) => parent.Find(name).GetComponent<Renderer>();

        // Cerrado, encendido y con mineral.
        public void ResetState()
        {
            if (columns == null) return;
            open = 0f;
            ending = false;
            taker = null;
            departureTime = -1f;

            mineral.localPosition = mineralHome;
            mineral.localScale = mineralScale;
            mineral.gameObject.SetActive(true);
            shards.localPosition = shardsHome;
            shards.localScale = shardsScale;
            shards.gameObject.SetActive(true);
            wave.gameObject.SetActive(false);
            SetHaloActive(true);
            Animate();
        }

        // Final del nivel: las columnas terminan de abrirse aunque la nave no esté a tiro.
        public void BeginEnding()
        {
            ending = true;
        }

        public void TakeMineral(Transform target, float duration)
        {
            taker = target;
            takeDuration = Mathf.Max(0.01f, duration);
            takeTime = 0f;
        }

        // Segunda onda, donde está el mineral en pantalla y de frente a la cámara.
        public void DepartureWave()
        {
            departureTime = 0f;
        }

        private void Update()
        {
            float delta = Time.deltaTime;
            clock += delta;
            if (taker != null) takeTime += delta;
            if (departureTime >= 0f) departureTime += delta;

            bool near = ship != null && ship.gameObject.activeInHierarchy &&
                        ((Vector2)(ship.position - transform.position)).sqrMagnitude <= config.Reactor.openRadius * config.Reactor.openRadius;
            open = Mathf.MoveTowards(open, ending || near ? 1f : 0f, delta / openDuration);

            if (!ending && cam != null &&
                ((Vector2)(cam.transform.position - transform.position)).sqrMagnitude > animateRange * animateRange) return;
            Animate();
        }

        private void Animate()
        {
            float opened = Mathf.SmoothStep(0f, 1f, open);
            bool taking = taker != null;
            float take = taking ? Ease(takeTime / takeDuration) : 0f;
            float dim = taking ? Ease((takeTime - DimDelay) / DimTime) : 0f;
            float haloOff = taking ? Ease((takeTime - HaloOffDelay) / HaloOffTime) : 0f;
            float beat = Mathf.Sin(clock * 2f * Mathf.PI * 1.1f);

            for (int i = 0; i < columns.Length; i++)
                columns[i].localRotation = Quaternion.AngleAxis(openAngle * opened, ColumnAxes[i]);
            ring.localRotation = Quaternion.AngleAxis(Mathf.Repeat(clock * ringSpin, 360f) + ringOpenTurn * opened, Vector3.down);

            float lift = floatAmplitude * Mathf.Sin(clock * 2f * Mathf.PI * floatRate) + openLift * opened;
            MoveCore(mineral, mineralHome, mineralScale, lift, take, Mathf.Repeat(clock * mineralSpin, 360f));
            MoveCore(shards, shardsHome, shardsScale, lift, take, Mathf.Repeat(clock * shardSpin, 360f) + shardTakeTurn * take * take);
            AnimateBolts(lift, taking ? takeTime / takeDuration : 0f);
            AnimateWave();

            float latido = 1f + 0.22f * beat + 0.55f * opened * (1f - take);
            float veins = 1f + 0.3f * Mathf.Sin(clock * 2f * Mathf.PI * 1.1f - 1.2f);
            SetLight(reactorParts, latido * (1f - 0.85f * dim), 1f - 0.45f * dim);
            SetLight(veinParts, veins * (1f - 0.9f * dim), 1f - 0.65f * dim);
            SetLight(coreParts, latido + 0.9f * take, 1f);

            AnimateHalo((1f + haloOpenBoost * opened) * (1f - haloOff), 1f - haloOff);
        }

        // Flota sobre su lugar y, al tomarlo, viaja hasta la nave achicándose.
        private void MoveCore(Transform piece, Vector3 home, Vector3 scale, float lift, float take, float angle)
        {
            piece.localPosition = home + Vector3.up * lift;
            piece.localRotation = Quaternion.AngleAxis(angle, Vector3.down);
            if (take <= 0f) return;

            piece.position = Vector3.Lerp(piece.position, taker.position, take);
            piece.localScale = scale * (1f - 0.9f * take);
            if (take >= 1f && piece.gameObject.activeSelf) piece.gameObject.SetActive(false);
        }

        // Uno por vez, cambiando 15 veces por segundo. Abierto, titilan a ratos; sin mineral, se apagan.
        private void AnimateBolts(float lift, float takeProgress)
        {
            int frame = (int)(clock * 30f);
            int current = frame / 2 % bolts.Length;
            bool visible = open < 0.12f || (takeProgress < 0.2f && frame / 3 % 2 == 0);
            for (int i = 0; i < bolts.Length; i++)
            {
                bool shown = visible && i == current;
                if (bolts[i].gameObject.activeSelf != shown) bolts[i].gameObject.SetActive(shown);
                if (shown) bolts[i].localPosition = Vector3.up * (lift * 0.3f);
            }
        }

        private void AnimateWave()
        {
            bool departing = departureTime >= 0f;
            float k = departing
                ? departureTime / DepartureWaveTime
                : taker != null ? (takeTime - TakeWaveDelay) / TakeWaveTime : -1f;
            bool shown = k >= 0f && k <= 1f;
            if (wave.gameObject.activeSelf != shown) wave.gameObject.SetActive(shown);
            if (!shown) return;

            float size = Mathf.Lerp(WaveStartScale, departing ? DepartureWaveScale : TakeWaveScale, Ease(k));
            wave.localScale = new Vector3(waveHomeScale.x * size, waveHomeScale.y, waveHomeScale.z * size);
            if (departing)
            {
                // La malla está en XZ: girada queda de frente a la cámara.
                wave.SetPositionAndRotation(transform.position + Vector3.forward * departureWaveDepth, Quaternion.Euler(-90f, 0f, 0f));
            }
            else
            {
                wave.localPosition = waveHome + Vector3.up * waveHeight;
                wave.localRotation = waveHomeRotation;
            }
        }

        private void AnimateHalo(float strength, float sparkStrength)
        {
            bool shown = strength >= 0.02f;
            if (haloParts[0].enabled != shown) SetHaloActive(shown);

            float pulse = strength * (1f + 0.12f * Mathf.Sin(clock * 2f * Mathf.PI * 1.1f));
            foreach (Renderer part in haloParts) SetIntensity(part, pulse);

            float sway = 0.05f * Mathf.Rad2Deg * Mathf.Sin(clock * 0.7f);
            for (int i = 0; i < haloRays.Length; i++)
            {
                halos[i].localRotation = Quaternion.AngleAxis(i == 0 ? sway : -sway, Vector3.up);
                SetIntensity(haloRays[i], pulse * (0.75f + 0.45f * Mathf.Sin(clock * 2.6f + i * 2.4f)));
            }

            if (sparks != null) SetIntensity(sparks, sparkStrength);
        }

        private void SetHaloActive(bool active)
        {
            foreach (Renderer part in haloParts) part.enabled = active;
            foreach (Renderer part in haloRays) part.enabled = active;
            if (sparks != null) sparks.enabled = active;
        }

        private void SetIntensity(Renderer part, float strength)
        {
            block.Clear();
            block.SetFloat(IntensityId, haloIntensity * strength);
            part.SetPropertyBlock(block);
        }

        private void SetLight(Renderer[] parts, float emission, float tint)
        {
            block.Clear();
            block.SetFloat(EmissionId, emission);
            block.SetColor(TintId, new Color(tint, tint, tint, 1f));
            foreach (Renderer part in parts) part.SetPropertyBlock(block);
        }

        private static float Ease(float k) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k));
    }
}
