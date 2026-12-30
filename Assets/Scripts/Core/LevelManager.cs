using System;
using NavesShooter.Level;
using NavesShooter.Player;
using UnityEngine;

namespace NavesShooter.Core
{
    // Arma el nivel actual de `levels`: la nave arranca en A (`startPoint`) mirando hacia B, y el reactor queda
    // en B, a `Distance` de A en la dirección del nivel. Al llegar al reactor empieza el salto (GameManager.BeginJump) y se guarda el nivel siguiente como alcanzado; al
    // terminar el resumen, `AdvanceLevel` lo carga y reinicia la partida. Después del último nivel vuelve al primero
    // con un ciclo más (`Cycle`), que el DifficultyDirector usa para endurecer las curvas.
    // Arranca en el planeta elegido en el menú y el avance se guarda en PlayerProgress: repetir un nivel ya
    // completado no hace retroceder lo desbloqueado.
    // Al morir, el GameManager reinicia el nivel actual: ShipLife conserva el punto de spawn (A) que se le fija acá.
    // Corre antes que el resto para que la nave ya esté en A cuando CameraFollow se centra en su Start.
    [DefaultExecutionOrder(-100)]
    public class LevelManager : MonoBehaviour
    {
        [SerializeField, Tooltip("Niveles en orden. Después del último se vuelve al primero con la dificultad incrementada.")]
        private LevelDefinition[] levels;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private ShipLife ship;
        [SerializeField] private Reactor reactor;
        [SerializeField, Tooltip("Punto de inicio (A) en el mundo.")] private Vector2 startPoint = Vector2.zero;
        [SerializeField, Tooltip("Usar el progreso guardado. Apagado (pruebas): arranca en el primer nivel, avanza en orden y no guarda.")]
        private bool loadSavedProgress = true;

        // Después de cambiar de nivel (reactor y punto A ya ubicados) y antes del reinicio del GameManager.
        public event Action LevelLoaded;
        // Al llegar al reactor, antes de registrar el planeta como completado. Solo si se usa el progreso guardado.
        public event Action Completing;

        private bool advancePending;
        private int nextIndex;
        private int nextCycle;

        public LevelDefinition Level { get; private set; }
        public int LevelIndex { get; private set; }
        // Vueltas completas a la lista de niveles: 0 la primera vez.
        public int Cycle { get; private set; }
        // Número de nivel para mostrar (1, 2, 3...), contando los ciclos.
        public int LevelNumber => Cycle * Mathf.Max(1, levels.Length) + LevelIndex + 1;
        public Reactor Reactor => reactor;
        public Vector2 StartPoint => startPoint;
        public Vector2 TargetPoint { get; private set; }
        public float TotalDistance => Level != null ? Level.Distance : 0f;

        // Distancia de la nave a B (con la nave muerta, desde donde murió).
        public float DistanceToTarget => ship != null ? Vector2.Distance(ship.transform.position, TargetPoint) : TotalDistance;

        // 0 en A, 1 en B. Alejarse de B más que la distancia total no baja de 0.
        public float Progress => TotalDistance > 0f ? Mathf.Clamp01(1f - DistanceToTarget / TotalDistance) : 0f;

        private void Awake()
        {
            if (levels == null || levels.Length == 0 || Array.IndexOf(levels, null) >= 0 || ship == null || reactor == null)
            {
                Debug.LogError($"{nameof(LevelManager)}: faltan referencias (niveles, nave o reactor).", this);
                enabled = false;
                return;
            }

            int index = 0, cycle = 0;
            if (loadSavedProgress)
            {
                index = Mathf.Clamp(PlayerProgress.Planet, 0, levels.Length - 1);
                cycle = PlayerProgress.Cycle;
            }
            Load(index, cycle);
        }

        private void OnEnable()
        {
            if (reactor != null) reactor.Reached += OnReached;
        }

        private void OnDisable()
        {
            if (reactor != null) reactor.Reached -= OnReached;
        }

        // Llegó al reactor: el nivel ya cuenta como completado (si se cierra el juego durante el salto o el
        // resumen, se continúa desde el siguiente).
        private void OnReached()
        {
            if (gameManager == null || gameManager.State != GameState.Playing) return;

            if (loadSavedProgress)
            {
                Completing?.Invoke();
                PlayerProgress.CompletePlanet(LevelIndex, levels.Length);
                nextIndex = Mathf.Clamp(PlayerProgress.Planet, 0, levels.Length - 1);
                nextCycle = PlayerProgress.Cycle;
            }
            else
            {
                nextIndex = (LevelIndex + 1) % levels.Length;
                nextCycle = nextIndex == 0 ? Cycle + 1 : Cycle;
            }
            advancePending = true;
            gameManager.BeginJump();
        }

        // Desde el resumen: carga el nivel alcanzado y reinicia la partida en su punto A.
        public void AdvanceLevel()
        {
            if (!advancePending || gameManager == null || gameManager.State != GameState.LevelCompleted) return;
            advancePending = false;
            Load(nextIndex, nextCycle);
            LevelLoaded?.Invoke();
            gameManager.Restart();
        }

        private void Load(int index, int cycle)
        {
            LevelIndex = index;
            Cycle = cycle;
            Level = levels[index];

            float angle = Level.DirectionAngle;
            TargetPoint = startPoint + Level.Direction * Level.Distance;
            reactor.Place(TargetPoint);
            ship.PlaceAtSpawn(startPoint, angle);
        }

#if UNITY_EDITOR
        private const float TestDistance = 15f;

        // F4, solo en el Editor: lleva la nave cerca de B para probar el final sin volar todo el nivel.
        private void Update()
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard == null || !keyboard.f4Key.wasPressedThisFrame) return;
            if (gameManager == null || gameManager.State != GameState.Playing || !ship.gameObject.activeInHierarchy) return;

            Vector2 position = TargetPoint - Level.Direction * TestDistance;
            var body = ship.GetComponent<Rigidbody2D>();
            body.position = position;
            body.rotation = Level.DirectionAngle;
            ship.transform.SetPositionAndRotation(new Vector3(position.x, position.y, ship.transform.position.z),
                Quaternion.Euler(0f, 0f, Level.DirectionAngle));
        }
#endif

        [ContextMenu("Borrar progreso guardado")]
        private void ClearSavedProgress() => PlayerProgress.Clear();

        private void OnDrawGizmosSelected()
        {
            LevelDefinition level = Level != null ? Level : levels != null && levels.Length > 0 ? levels[0] : null;
            if (level == null) return;
            Vector2 target = startPoint + level.Direction * level.Distance;
            Gizmos.color = Color.green;
            Gizmos.DrawLine(startPoint, target);
            Gizmos.DrawWireSphere(startPoint, 0.5f);
        }
    }
}
