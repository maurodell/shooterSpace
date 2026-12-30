using NavesShooter.Asteroids;
using NavesShooter.Background;
using NavesShooter.Core;
using NavesShooter.Enemies;
using NavesShooter.Player;
using UnityEngine;

namespace NavesShooter.Level
{
    // Final del nivel, de la llegada al resumen. Empieza cuando el GameManager pasa a Jumping (LevelManager, al llegar
    // al reactor):
    // 1. Llegada (`arriveDuration`): los cometas chicos y los enemigos activos explotan, los controles táctiles se
    //    desvanecen, la nave, con piloto automático, va encima del mineral mirando en la dirección del nivel, la cámara
    //    se centra en el reactor y las columnas terminan de abrirse.
    // 2. Toma (`takeDuration`): el mineral viaja a la nave, que empieza a brillar en verde; primera onda; el reactor
    //    empieza a apagarse (ReactorVisual).
    // 3. Carga (`chargeDuration`): la nave retrocede y brilla más, y aparece "SALTO A LA LUZ".
    // 4. Partida (`departDuration`): la nave acelera en la dirección del nivel; segunda onda, hiperespacio en el fondo
    //    (StarfieldParallax.Warp), zoom hacia adentro con sacudida creciente y, al final, un destello blanco que cubre
    //    la pantalla. En el pico la nave y el reactor desaparecen y el GameManager pasa a LevelCompleted (resumen,
    //    juego congelado).
    // Durante el resumen el destello se desvanece y el fondo sigue en hiperespacio a `cruiseWarp` (tiempo sin escalar).
    // Al reiniciar (nivel siguiente) todo vuelve a su estado normal y el hiperespacio se frena en `exitDuration`.
    public class LevelEndSequence : MonoBehaviour
    {
        private enum Phase { None, Arrive, Take, Charge, Depart, Summary, Exit }

        [Header("Referencias")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private LevelManager levelManager;
        [SerializeField] private ShipController ship;
        [SerializeField, Tooltip("Brillo de la nave del jugador.")] private NeonGlow shipGlow;
        [SerializeField] private AsteroidSpawner asteroidSpawner;
        [SerializeField] private EnemySpawner enemySpawner;
        [SerializeField] private StarfieldParallax starfield;
        [SerializeField] private CameraFollow cameraFollow;
        [SerializeField, Tooltip("Texto \"SALTO A LA LUZ\" (CanvasGroup del texto).")] private CanvasGroup jumpText;
        [SerializeField, Tooltip("Destello blanco a pantalla completa.")] private CanvasGroup flash;
        [SerializeField, Tooltip("Controles táctiles: se desvanecen durante el final del nivel.")] private CanvasGroup touchControls;

        [Header("Tiempos (s)")]
        [SerializeField, Min(0.01f)] private float arriveDuration = 1f;
        [SerializeField, Min(0.01f)] private float takeDuration = 1.1f;
        [SerializeField, Min(0.01f)] private float chargeDuration = 1.05f;
        [SerializeField, Min(0.01f)] private float departDuration = 1.3f;
        [SerializeField, Min(0.01f), Tooltip("Desvanecimiento del destello sobre el resumen.")] private float flashFadeOut = 0.6f;
        [SerializeField, Min(0.01f), Tooltip("Frenado del hiperespacio al empezar el nivel siguiente.")] private float exitDuration = 1.2f;
        [SerializeField, Min(0.01f), Tooltip("Fundido de los controles táctiles.")] private float controlsFade = 0.3f;

        [Header("Encuadre (desde B)")]
        [SerializeField, Tooltip("Punto que centra la cámara: con él entra el reactor entero.")]
        private Vector2 focusOffset = new Vector2(0f, -3.04f);
        [SerializeField, Tooltip("Punto al que va la nave: con la cámara en el foco se la ve encima del mineral, que está más lejos.")]
        private Vector2 shipOffset = new Vector2(0f, -0.81f);

        [Header("Nave")]
        [SerializeField, ColorUsage(false, true)] private Color glowColor = new Color(0.25f, 1.9f, 0.7f);
        [SerializeField, Range(0f, 1f), Tooltip("Brillo al terminar la toma.")] private float takeGlow = 0.3f;
        [SerializeField, Range(0f, 1f), Tooltip("Brillo al terminar la carga.")] private float chargeGlow = 0.8f;
        [SerializeField, Min(0f), Tooltip("Cuánto retrocede al cargar.")] private float backOff = 0.55f;
        [SerializeField, Min(0f), Tooltip("Aceleración de la partida (u/s²).")] private float launchAcceleration = 52f;

        [Header("Salto")]
        [SerializeField, Range(0.5f, 1f), Tooltip("Alto visible al final del salto, en fracción del normal (orthographicSize o fieldOfView).")]
        private float zoom = 0.88f;
        [SerializeField, Min(0f), Tooltip("Amplitud máxima de la sacudida de cámara (unidades).")] private float shakeAmplitude = 0.3f;
        [SerializeField, Min(0f), Tooltip("Frecuencia de la sacudida.")] private float shakeFrequency = 22f;
        [SerializeField, Min(0f), Tooltip("Segundos de la partida antes de que empiece el destello.")] private float flashDelay = 0.7f;
        [SerializeField, Range(0f, 1f), Tooltip("Hiperespacio durante el resumen.")] private float cruiseWarp = 0.5f;

        [Header("Texto")]
        [SerializeField, Min(0f), Tooltip("Pulsos por segundo del texto.")] private float textPulseRate = 2.5f;
        [SerializeField, Min(0f), Tooltip("Escala extra del texto en el pulso.")] private float textPulseScale = 0.06f;

        private Phase phase;
        private float time;
        private float exitStartWarp;
        // orthographicSize (ortográfica) o fieldOfView (perspectiva) sin zoom.
        private float baseLens;
        private Camera cam;
        private ReactorVisual reactorVisual;

        private void Awake()
        {
            if (cameraFollow != null)
            {
                cam = cameraFollow.GetComponent<Camera>();
                baseLens = cam.orthographic ? cam.orthographicSize : cam.fieldOfView;
            }
            SetText(0f, 1f);
            SetFlash(0f);
        }

        private void OnEnable()
        {
            if (gameManager == null) return;
            gameManager.StateChanged += OnStateChanged;
            gameManager.Restarted += OnRestarted;
        }

        private void OnDisable()
        {
            if (gameManager == null) return;
            gameManager.StateChanged -= OnStateChanged;
            gameManager.Restarted -= OnRestarted;
        }

        private void OnStateChanged(GameState state)
        {
            if (state == GameState.Jumping) Begin();
        }

        private void Begin()
        {
            if (asteroidSpawner != null) asteroidSpawner.ExplodeAll();
            if (enemySpawner != null) enemySpawner.ExplodeAll();

            // Mirando en la dirección del nivel (A→B).
            LevelDefinition level = levelManager.Level;
            Vector2 target = levelManager.TargetPoint;
            ship.StartAutopilot(target + shipOffset, level.DirectionAngle);
            if (starfield != null) starfield.WarpDirection = level.Direction;
            if (shipGlow != null) shipGlow.ModelColor = glowColor;

            if (cameraFollow != null) cameraFollow.SetFocus(target + focusOffset);

            reactorVisual = levelManager.Reactor.GetComponent<ReactorVisual>();
            if (reactorVisual != null) reactorVisual.BeginEnding();

            Next(Phase.Arrive);
        }

        private void Update()
        {
            UpdateControls();
            if (phase == Phase.None) return;

            bool unscaled = phase == Phase.Summary || phase == Phase.Exit;
            time += unscaled ? Time.unscaledDeltaTime : Time.deltaTime;

            switch (phase)
            {
                case Phase.Arrive:
                    if (time < arriveDuration) break;
                    if (reactorVisual != null) reactorVisual.TakeMineral(ship.transform, takeDuration);
                    Next(Phase.Take);
                    break;

                case Phase.Take:
                {
                    float k = Mathf.Clamp01(time / takeDuration);
                    SetGlow(takeGlow * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 1f, k)));
                    if (k < 1f) break;
                    LevelDefinition level = levelManager.Level;
                    ship.StartAutopilot(levelManager.TargetPoint + shipOffset - level.Direction * backOff, level.DirectionAngle);
                    Next(Phase.Charge);
                    break;
                }

                case Phase.Charge:
                {
                    float k = Mathf.Clamp01(time / chargeDuration);
                    SetGlow(Mathf.Lerp(takeGlow, chargeGlow, k * k));
                    SetText(Mathf.Clamp01(time / 0.3f), Pulse());
                    if (k < 1f) break;
                    ship.Launch(levelManager.Level.Direction, launchAcceleration);
                    if (reactorVisual != null) reactorVisual.DepartureWave();
                    Next(Phase.Depart);
                    break;
                }

                case Phase.Depart:
                {
                    float k = Mathf.Clamp01(time / departDuration);
                    SetGlow(chargeGlow);
                    SetText(1f - Mathf.Clamp01(k / 0.4f), Pulse());
                    if (starfield != null) starfield.Warp = k * k;
                    SetZoom(Mathf.Lerp(1f, zoom, Mathf.SmoothStep(0f, 1f, k)));
                    SetShake(shakeAmplitude * k);
                    SetFlash(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(flashDelay, departDuration, time)));
                    if (k >= 1f) Jumped();
                    break;
                }

                case Phase.Summary:
                {
                    float k = Mathf.Clamp01(time / flashFadeOut);
                    SetFlash(1f - k);
                    if (starfield != null) starfield.Warp = Mathf.Lerp(1f, cruiseWarp, k);
                    break;
                }

                case Phase.Exit:
                {
                    float k = Mathf.Clamp01(time / exitDuration);
                    if (starfield != null) starfield.Warp = exitStartWarp * (1f - k) * (1f - k);
                    if (k >= 1f) phase = Phase.None;
                    break;
                }
            }
        }

        // Pico del salto: la nave ya se fue, el destello cubre todo y empieza el resumen.
        private void Jumped()
        {
            SetShake(0f);
            SetFlash(1f);
            SetText(0f, 1f);
            ship.gameObject.SetActive(false);
            levelManager.Reactor.gameObject.SetActive(false);
            Next(Phase.Summary);
            gameManager.CompleteLevel();
        }

        // Muerte o nivel siguiente: todo a su estado normal. Si venía del resumen, el hiperespacio se frena de a poco.
        private void OnRestarted()
        {
            bool fromSummary = phase == Phase.Summary;
            exitStartWarp = starfield != null ? starfield.Warp : 0f;
            phase = fromSummary && exitStartWarp > 0f ? Phase.Exit : Phase.None;
            time = 0f;
            if (!fromSummary && starfield != null) starfield.Warp = 0f;

            levelManager.Reactor.gameObject.SetActive(true);
            var visual = levelManager.Reactor.GetComponent<ReactorVisual>();
            if (visual != null) visual.ResetState();
            if (shipGlow != null) shipGlow.ModelColor = null;
            if (cameraFollow != null) cameraFollow.ClearFocus();
            SetGlow(0f);
            SetShake(0f);
            SetFlash(0f);
            SetText(0f, 1f);
            SetZoom(1f);
        }

        private void Next(Phase next)
        {
            phase = next;
            time = 0f;
        }

        // Fuera del gameplay normal los controles no responden: se desvanecen y vuelven al reiniciar.
        private void UpdateControls()
        {
            if (touchControls == null) return;
            bool hidden = phase != Phase.None && phase != Phase.Exit;
            touchControls.alpha = Mathf.MoveTowards(touchControls.alpha, hidden ? 0f : 1f, Time.unscaledDeltaTime / controlsFade);
        }

        private float Pulse() => 1f + textPulseScale * Mathf.Sin(time * textPulseRate * 2f * Mathf.PI);

        private void SetGlow(float value)
        {
            if (shipGlow != null) shipGlow.Glow = value;
        }

        private void SetShake(float amplitude)
        {
            if (cameraFollow == null) return;
            if (amplitude <= 0f)
            {
                cameraFollow.ShakeOffset = Vector2.zero;
                return;
            }
            float t = Time.time * shakeFrequency;
            cameraFollow.ShakeOffset = new Vector2(Mathf.PerlinNoise(t, 0.37f) - 0.5f, Mathf.PerlinNoise(0.71f, t) - 0.5f) * (2f * amplitude);
        }

        // Alto visible en fracción del normal. En perspectiva el alto es proporcional a tan(fov/2).
        private void SetZoom(float factor)
        {
            if (cam == null) return;
            if (cam.orthographic)
            {
                cam.orthographicSize = baseLens * factor;
                return;
            }
            float halfTan = Mathf.Tan(baseLens * 0.5f * Mathf.Deg2Rad) * factor;
            cam.fieldOfView = 2f * Mathf.Atan(halfTan) * Mathf.Rad2Deg;
        }

        private void SetText(float alpha, float scale)
        {
            if (jumpText == null) return;
            jumpText.alpha = alpha;
            jumpText.transform.localScale = new Vector3(scale, scale, 1f);
            bool shown = alpha > 0f;
            if (jumpText.gameObject.activeSelf != shown) jumpText.gameObject.SetActive(shown);
        }

        private void SetFlash(float alpha)
        {
            if (flash == null) return;
            flash.alpha = alpha;
            bool shown = alpha > 0f;
            if (flash.gameObject.activeSelf != shown) flash.gameObject.SetActive(shown);
        }
    }
}
