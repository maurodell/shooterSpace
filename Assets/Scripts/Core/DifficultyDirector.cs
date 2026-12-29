using UnityEngine;

namespace NavesShooter.Core
{
    public enum ThreatKind { SmallComet, Enemy, HeavyEnemy }

    // Traduce el progreso hacia la nave nodriza (LevelManager.Progress) en los parámetros de dificultad, con las curvas
    // de la LevelDefinition: cantidad y velocidad de cometas chicos, tamaño de oleada, intervalos y agresividad enemiga,
    // y la densidad de cometas grandes a lo largo del recorrido (esa se lee por posición, no por progreso actual).
    // Además lleva el presupuesto de amenaza: cada amenaza activa cerca del jugador cuesta (`smallCometCost`, `enemyCost`, `heavyEnemyCost`, GameConfig)
    // y los spawners solo crean algo si entra en `Budget`. Los spawners informan cuántas tienen activas (todas están cerca:
    // las lejanas vuelven al pool) y cuántas tienen comprometidas sin crear todavía (los enemigos que faltan de la oleada
    // en curso): los cometas no pueden gastar lo comprometido por la oleada. Las naves livianas y pesadas son una sola oleada: lo
    // reservado por unas no bloquea a las otras (si no, podrían trabarse entre sí).
    // Cada vuelta completa a la lista de niveles (LevelManager.Cycle) endurece las curvas: más amenazas y presupuesto,
    // más velocidad y agresividad, menos espera y más cometas grandes; el efecto se acota a `maxCycles` vueltas.
    // Lee siempre el nivel actual del LevelManager (cambia al pasar de nivel, sin recargar la escena).
    // Corre antes que los spawners para que lean los valores del frame actual.
    [DefaultExecutionOrder(-50)]
    public class DifficultyDirector : MonoBehaviour
    {
        [SerializeField] private LevelManager levelManager;
        [SerializeField, Tooltip("Costos de amenaza e incremento por vuelta (sección Threat).")] private GameConfig config;

        private const int KindCount = 3;
        private readonly int[] activeCounts = new int[KindCount];
        private readonly int[] reservedCounts = new int[KindCount];
        private LevelDefinition CurrentLevel => levelManager.Level;
        private GameConfig.ThreatSettings Threat => config.Threat;

        public float Progress { get; private set; }
        public int SmallCometCount { get; private set; }
        public float SmallCometSpeed { get; private set; } = 1f;
        public int MaxEnemies { get; private set; }
        // Cuántas naves de la oleada son pesadas (cada una ocupa el lugar de una liviana).
        public int HeavyEnemies { get; private set; }
        public float EnemySpawnInterval { get; private set; } = 1f;
        public float WaveBreak { get; private set; }
        public float EnemyFireRate { get; private set; } = 1f;
        public float EnemyInaccuracy { get; private set; } = 1f;
        public int Budget { get; private set; }

        public float ArrivalClearRadius => CurrentLevel != null ? CurrentLevel.ArrivalClearRadius : 0f;

        // Vueltas que cuentan para el incremento de dificultad.
        public int Cycle => Mathf.Min(levelManager.Cycle, Threat.maxCycles);

        // Costo de todo lo activo.
        public int UsedBudget
        {
            get
            {
                int used = 0;
                for (int i = 0; i < KindCount; i++) used += activeCounts[i] * Cost((ThreatKind)i);
                return used;
            }
        }

        public int ActiveCount(ThreatKind kind) => activeCounts[(int)kind];
        public int ReservedCount(ThreatKind kind) => reservedCounts[(int)kind];

        public int Cost(ThreatKind kind)
        {
            switch (kind)
            {
                case ThreatKind.SmallComet: return Threat.smallCometCost;
                case ThreatKind.Enemy: return Threat.enemyCost;
                default: return Threat.heavyEnemyCost;
            }
        }

        private void Awake()
        {
            if (levelManager == null || levelManager.Level == null || config == null)
            {
                Debug.LogError($"{nameof(DifficultyDirector)}: falta el LevelManager, su nivel o el GameConfig.", this);
                enabled = false;
                return;
            }

            Evaluate();
        }

        private void Update() => Evaluate();

        private void Evaluate()
        {
            float t = Progress = levelManager.Progress;
            float count = 1f + Threat.countPerCycle * Cycle;
            float aggression = 1f + Threat.aggressionPerCycle * Cycle;
            SmallCometCount = Mathf.Max(0, Mathf.RoundToInt(CurrentLevel.SmallCometCount.Evaluate(t) * count));
            SmallCometSpeed = Mathf.Max(0.05f, CurrentLevel.SmallCometSpeed.Evaluate(t) * aggression);
            MaxEnemies = Mathf.Max(0, Mathf.RoundToInt(CurrentLevel.MaxEnemies.Evaluate(t) * count));
            HeavyEnemies = Mathf.Clamp(Mathf.RoundToInt(CurrentLevel.HeavyEnemies.Evaluate(t) * count), 0, MaxEnemies);
            EnemySpawnInterval = Mathf.Max(0.1f, CurrentLevel.EnemySpawnInterval.Evaluate(t) / aggression);
            WaveBreak = Mathf.Max(0f, CurrentLevel.WaveBreak.Evaluate(t) / aggression);
            EnemyFireRate = Mathf.Max(0.05f, CurrentLevel.EnemyFireRate.Evaluate(t) * aggression);
            EnemyInaccuracy = Mathf.Max(0f, CurrentLevel.EnemyInaccuracy.Evaluate(t) / aggression);
            Budget = Mathf.Max(0, Mathf.RoundToInt(CurrentLevel.ThreatBudget.Evaluate(t) * count));
        }

        // Densidad de cometas grandes (0–1) en el punto del recorrido con ese progreso. Sin nivel, la del medio.
        public float LargeCometDensityAt(float progress) =>
            CurrentLevel != null ? Mathf.Clamp01(CurrentLevel.LargeCometDensity.Evaluate(Mathf.Clamp01(progress)) + Threat.densityPerCycle * Cycle) : 0.5f;

        // Los spawners lo llaman al cambiar su cantidad activa (y después de crear cada amenaza, para que el próximo
        // pedido del mismo frame ya la cuente).
        public void ReportActive(ThreatKind kind, int count) => activeCounts[(int)kind] = Mathf.Max(0, count);

        // Amenazas de ese tipo que el spawner ya decidió crear pero todavía no aparecieron.
        public void ReportReserved(ThreatKind kind, int count) => reservedCounts[(int)kind] = Mathf.Max(0, count);

        // Si una amenaza más de ese tipo entra en el presupuesto, sin tocar lo comprometido por los otros tipos.
        public bool CanAfford(ThreatKind kind)
        {
            int reservedByOthers = 0;
            for (int i = 0; i < KindCount; i++)
            {
                var other = (ThreatKind)i;
                if (other == kind || (IsEnemy(kind) && IsEnemy(other))) continue;
                reservedByOthers += reservedCounts[i] * Cost(other);
            }
            return UsedBudget + reservedByOthers + Cost(kind) <= Budget;
        }

        private static bool IsEnemy(ThreatKind kind) => kind != ThreatKind.SmallComet;
    }
}
