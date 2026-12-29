using System.Collections.Generic;
using NavesShooter.Core;
using NavesShooter.Weapons;
using UnityEngine;
using UnityEngine.Serialization;

namespace NavesShooter.Enemies
{
    // Hace aparecer naves enemigas en oleadas, con los valores del DifficultyDirector según el progreso: cada oleada
    // tiene `MaxEnemies` naves (las simultáneas como máximo), que aparecen de a una cada `EnemySpawnInterval` segundos y
    // solo si entran en el presupuesto de amenaza (las que faltan quedan reservadas: los cometas chicos no les ocupan
    // el lugar). Cuando ya no queda ninguna de la oleada (destruidas o perdidas de vista) hay `WaveBreak` segundos de
    // calma antes de la siguiente. De cada oleada, `HeavyEnemies` naves son bombarderos pesados (se fija al empezarla y
    // salen primero). Con `MaxEnemies` en 0 (arranque del nivel) no empieza ninguna oleada. Aparecen
    // en el mismo anillo fuera de la vista que los cometas chicos, preferentemente por delante del jugador en la
    // dirección de la nave nodriza (`forwardChance`, dentro de ±`forwardSpread`), mirando hacia él. Nunca encima de un
    // cometa (los grandes cercanos a la cámara siempre tienen collider), de la nave nodriza ni de otro enemigo.
    // Las que se alejan más de `despawnDistance` vuelven al pool sin explotar. Es dueño de los pools de las naves y
    // de sus proyectiles (compartido por todas). Solo actúa en Playing.
    public class EnemySpawner : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] private EnemyShip enemyPrefab;
        [SerializeField, Tooltip("Bombardero pesado.")] private EnemyShip heavyPrefab;
        [SerializeField] private Projectile projectilePrefab;
        [SerializeField, Tooltip("Centro del anillo de spawn y del despawn. Si está vacío usa Camera.main.")]
        private Camera targetCamera;
        [SerializeField, Tooltip("A quién persiguen.")] private Transform player;
        [SerializeField, Tooltip("Da la dirección hacia la nave nodriza (B).")] private LevelManager levelManager;
        [SerializeField] private GameManager gameManager;
        [SerializeField, Tooltip("Tamaño de oleada, intervalos, agresividad y presupuesto de amenaza.")]
        private DifficultyDirector director;
        [SerializeField, Tooltip("Naves (secciones Enemies y HeavyEnemies) y oleadas y ubicación (sección EnemySpawner).")] private GameConfig config;

        [Header("Ubicación")]
        [SerializeField, Tooltip("Layers sobre las que no se puede aparecer (cometas, nave nodriza, otros enemigos).")]
        private LayerMask blockingLayers;

        [Header("Pool")]
        [SerializeField, Min(0), FormerlySerializedAs("maxEnemies"), Tooltip("Naves precreadas. El pool crece si se agotan.")]
        private int initialPoolSize = 4;
        [SerializeField, Min(0), Tooltip("Naves pesadas precreadas.")] private int heavyPoolSize = 2;
        [SerializeField, Min(0), Tooltip("Proyectiles enemigos precreados. El pool crece si se agotan.")]
        private int projectilePoolSize = 24;

        private const float ViewMargin = 1f;     // entre la nave y el borde visible al aparecer
        private const float DespawnMargin = 1f;
        private const int SpawnAttempts = 8;

        private readonly List<EnemyShip> active = new List<EnemyShip>();
        private ObjectPool<EnemyShip> pool;
        private ObjectPool<EnemyShip> heavyPool;
        private ObjectPool<Projectile> projectilePool;
        private float timer;
        private bool inWave;
        private int waveRemaining;
        private int heavyRemaining;

        public int ActiveCount => active.Count;
        public bool InWave => inWave;
        public int WaveSize { get; private set; }
        // Naves de la oleada en curso que todavía no aparecieron.
        public int WaveRemaining => waveRemaining;
        // Segundos hasta que pueda empezar la próxima oleada (0 durante una oleada).
        public float CalmRemaining => inWave ? 0f : Mathf.Max(timer, 0f);

        private void Awake()
        {
            if (enemyPrefab == null || heavyPrefab == null || projectilePrefab == null || player == null || director == null || config == null)
            {
                Debug.LogError($"{nameof(EnemySpawner)}: faltan referencias (prefabs, jugador, director o GameConfig).", this);
                enabled = false;
                return;
            }

            if (targetCamera == null) targetCamera = Camera.main;
            Transform root = new GameObject("Enemies").transform;
            pool = new ObjectPool<EnemyShip>(enemyPrefab, initialPoolSize, root);
            heavyPool = new ObjectPool<EnemyShip>(heavyPrefab, heavyPoolSize, root);
            projectilePool = new ObjectPool<Projectile>(projectilePrefab, projectilePoolSize, new GameObject("EnemyProjectiles").transform);
            timer = config.EnemySpawner.initialDelay;
        }

        private void OnEnable()
        {
            if (gameManager != null) gameManager.Restarted += DespawnAll;
        }

        private void OnDisable()
        {
            if (gameManager != null) gameManager.Restarted -= DespawnAll;
        }

        // Al reiniciar: todo al pool sin explotar ni sumar puntos, se corta la oleada y vuelve a esperar `initialDelay`.
        private void DespawnAll()
        {
            pool.ReleaseAll();
            heavyPool.ReleaseAll();
            projectilePool.ReleaseAll();
            active.Clear();
            timer = config.EnemySpawner.initialDelay;
            inWave = false;
            waveRemaining = 0;
            heavyRemaining = 0;
            WaveSize = 0;
            ReportActive();
            ReportReserved();
        }

        // Final del nivel (acople): las naves activas explotan (emiten `Destroyed`; fuera de Playing no suman puntaje),
        // los proyectiles en vuelo desaparecen y se corta la oleada.
        public void ExplodeAll()
        {
            foreach (EnemyShip enemy in active) enemy.Explode();
            DespawnAll();
        }

        private void Update()
        {
            if (gameManager != null && gameManager.State != GameState.Playing) return;

            Vector2 center = targetCamera.transform.position;
            float despawn = EffectiveDespawnDistance(targetCamera);
            float despawnSqr = despawn * despawn;
            foreach (EnemyShip enemy in active)
            {
                if (((Vector2)enemy.transform.position - center).sqrMagnitude > despawnSqr)
                    enemy.Despawn();
            }
            RemoveInactive();
            ReportActive();

            timer = Mathf.Max(timer - Time.deltaTime, 0f);
            if (!inWave)
            {
                // Calma (o tramo sin enemigos: la oleada empieza apenas el progreso la permite).
                if (timer > 0f || director.MaxEnemies == 0) return;
                inWave = true;
                WaveSize = waveRemaining = director.MaxEnemies;
                heavyRemaining = director.HeavyEnemies;
            }

            if (waveRemaining > 0)
            {
                // Sin presupuesto o sin lugar libre espera, con la nave reservada, y reintenta el frame siguiente.
                // Si el presupuesto bajó (el jugador volvió atrás) y ni con la escena vacía entraría una pesada, sale una
                // liviana en su lugar: la oleada no puede quedar trabada.
                if (heavyRemaining > 0 && director.Budget < director.Cost(ThreatKind.HeavyEnemy)) heavyRemaining = 0;
                bool heavy = heavyRemaining > 0;
                if (timer <= 0f && director.CanAfford(heavy ? ThreatKind.HeavyEnemy : ThreatKind.Enemy) && TrySpawn(center, heavy))
                {
                    waveRemaining--;
                    if (heavy) heavyRemaining--;
                    timer = director.EnemySpawnInterval;
                    ReportActive();
                }
            }
            else if (active.Count == 0)
            {
                inWave = false;
                timer = director.WaveBreak;
            }

            ReportReserved();
        }

        private void ReportActive()
        {
            int heavies = 0;
            foreach (EnemyShip enemy in active)
                if (enemy.Heavy) heavies++;
            director.ReportActive(ThreatKind.Enemy, active.Count - heavies);
            director.ReportActive(ThreatKind.HeavyEnemy, heavies);
        }

        private void ReportReserved()
        {
            director.ReportReserved(ThreatKind.Enemy, waveRemaining - heavyRemaining);
            director.ReportReserved(ThreatKind.HeavyEnemy, heavyRemaining);
        }

        // Saca de la lista las que volvieron al pool (destruidas o por distancia). El orden no importa: swap-remove.
        private void RemoveInactive()
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                if (active[i].gameObject.activeSelf) continue;
                int last = active.Count - 1;
                active[i] = active[last];
                active.RemoveAt(last);
            }
        }

        // Si ningún intento encuentra lugar libre, reintenta el frame siguiente.
        private bool TrySpawn(Vector2 center, bool heavy)
        {
            float inner = InnerSpawnRadius(targetCamera);
            Vector2 forward = ForwardDirection();

            for (int attempt = 0; attempt < SpawnAttempts; attempt++)
            {
                Vector2 direction = Random.value < config.EnemySpawner.forwardChance
                    ? Rotate(forward, Random.Range(-config.EnemySpawner.forwardSpread, config.EnemySpawner.forwardSpread))
                    : Random.insideUnitCircle.normalized;
                if (direction.sqrMagnitude < 0.0001f) continue;

                Vector2 position = center + direction * Random.Range(inner, inner + config.EnemySpawner.spawnRingWidth);
                if (Physics2D.OverlapCircle(position, config.EnemySpawner.spawnClearance, blockingLayers) != null) continue;

                Vector2 toPlayer = (Vector2)player.position - position;
                float angle = Mathf.Atan2(-toPlayer.x, toPlayer.y) * Mathf.Rad2Deg;
                ObjectPool<EnemyShip> owner = heavy ? heavyPool : pool;
                EnemyShip enemy = owner.Get(position, Quaternion.Euler(0f, 0f, angle));
                enemy.Launch(owner, projectilePool, player, gameManager, heavy ? config.HeavyEnemies : config.Enemies,
                    director.EnemyFireRate, director.EnemyInaccuracy);
                active.Add(enemy);
                return true;
            }

            return false;
        }

        // Del jugador hacia B; sin nivel, hacia donde apunta el jugador.
        private Vector2 ForwardDirection()
        {
            if (levelManager != null)
            {
                Vector2 toTarget = levelManager.TargetPoint - (Vector2)player.position;
                if (toTarget.sqrMagnitude > 0.0001f) return toTarget.normalized;
            }
            return player.up;
        }

        private static Vector2 Rotate(Vector2 v, float degrees) => (Vector2)(Quaternion.Euler(0f, 0f, degrees) * v);

        // Semidiagonal del área visible más el margen: el enemigo aparece siempre fuera de la vista.
        private float InnerSpawnRadius(Camera cam)
        {
            return Mathf.Max(config.EnemySpawner.spawnRadius, CameraView.HalfDiagonal(cam) + ViewMargin);
        }

        private float EffectiveDespawnDistance(Camera cam)
        {
            return Mathf.Max(config.EnemySpawner.despawnDistance, InnerSpawnRadius(cam) + config.EnemySpawner.spawnRingWidth + DespawnMargin);
        }

        private void OnDrawGizmosSelected()
        {
            Camera cam = targetCamera != null ? targetCamera : Camera.main;
            if (cam == null || config == null) return;

            Vector3 center = cam.transform.position;
            center.z = 0f;
            float inner = InnerSpawnRadius(cam);
            Gizmos.color = new Color(1f, 0.3f, 0.1f);
            Gizmos.DrawWireSphere(center, inner);
            Gizmos.DrawWireSphere(center, inner + config.EnemySpawner.spawnRingWidth);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(center, EffectiveDespawnDistance(cam));
        }
    }
}
