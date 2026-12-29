using System.Collections.Generic;
using NavesShooter.Core;
using UnityEngine;

namespace NavesShooter.Asteroids
{
    // Campo de cometas grandes a lo largo del recorrido de A a B. Tamaños, separaciones y franja salen de la sección
    // LargeComets del GameConfig. Se genera una sola vez al empezar, con la semilla del
    // nivel (siempre el mismo campo para el mismo nivel), sobre una franja de `halfWidth` a cada lado de la recta A→B.
    // Distribución Poisson disk (Bridson) con separación variable: ningún par de centros a menos de `spacing`, que
    // depende de la densidad del DifficultyDirector en ese punto del recorrido (más ralo al principio, más denso hacia el
    // final), y además ningún par de bordes a menos de `minGap`, así siempre quedan pasillos navegables. El radio de cada
    // cometa se elige después de ver a sus vecinos: cerca de otro cometa, de A o de la nave nodriza sale más chico, o el
    // candidato se descarta. Alrededor de B queda la zona de llegada (LevelDefinition.ArrivalClearRadius) sin cometas.
    // Todos los cometas son datos; solo los que están a menos de `activationRadius` de la cámara tienen un GameObject
    // del pool. Se buscan con una grilla espacial, y se desactivan recién a `activationRadius + hysteresis` para que no
    // parpadeen en el borde. Al pasar de nivel (LevelManager.LevelLoaded) devuelve todo al pool y genera el campo nuevo.
    // Con el campo ya generado, una fracción de los cometas recibe rocas en órbita, solo donde la órbita entra sin cerrar
    // pasillos. Las rocas destruidas no vuelven hasta reiniciar o cambiar de nivel.
    public class LargeCometField : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] private LevelManager levelManager;
        [SerializeField, Tooltip("Tamaños, separación, pasillos y franja de los cometas (sección LargeComets).")]
        private GameConfig config;
        [SerializeField, Tooltip("Densidad a lo largo del recorrido y zona de llegada.")] private DifficultyDirector director;
        [SerializeField] private LargeComet cometPrefab;
        [SerializeField, Tooltip("Roca en órbita.")] private OrbitingRock rockPrefab;
        [SerializeField, Tooltip("Mallas de las rocas en órbita.")] private AsteroidCatalog catalog;
        [SerializeField, Tooltip("Al reiniciar la partida vuelven las rocas destruidas.")] private GameManager gameManager;
        [SerializeField, Tooltip("Centro de la activación. Si está vacío usa Camera.main.")] private Camera targetCamera;

        [Header("Zona")]
        [SerializeField, Min(0f), Tooltip("Cuánto se extiende el campo detrás de A.")] private float behindStart = 12f;
        [SerializeField, Min(0f), Tooltip("Cuánto se extiende el campo más allá de B.")] private float beyondTarget = 20f;

        [Header("Distribución")]
        [SerializeField, Range(1, 60), Tooltip("Candidatos que se prueban alrededor de cada cometa (k de Bridson). Más = más compacto.")]
        private int candidatesPerPoint = 20;

        [Header("Activación (desde la cámara)")]
        [SerializeField, Min(0f), Tooltip("Cometas más cerca que esto tienen GameObject. Cubre el despawn de los cometas chicos " +
            "para que reboten contra los grandes también fuera de la vista. Nunca menor que la semidiagonal visible + radio máximo.")]
        private float activationRadius = 24f;
        [SerializeField, Min(0f), Tooltip("Distancia extra antes de desactivar.")] private float hysteresis = 4f;
        [SerializeField, Min(0)] private int initialPoolSize = 48;
        [SerializeField, Min(0)] private int rockPoolSize = 32;

        private const float CellSize = 8f;       // grilla espacial para la activación (unidades)
        private const float ViewMargin = 1f;     // entre el cometa y el borde visible al activarse
        private const int SeedAttempts = 50;
        private const float OrbitMargin = 0.1f;  // aire entre la roca en órbita y su núcleo

        private LargeCometData[] comets = new LargeCometData[0];
        private LargeComet[] instances = new LargeComet[0];
        private readonly List<int> active = new List<int>();
        private readonly Dictionary<Vector2Int, List<int>> cells = new Dictionary<Vector2Int, List<int>>();
        private ObjectPool<LargeComet> pool;
        private ObjectPool<OrbitingRock> rockPool;
        private OrbitingRock[] rocks = new OrbitingRock[0]; // `rocksPerComet` casillas por cometa
        private int[] destroyedRocks = new int[0];          // bits por cometa
        private int rocksPerComet;
        private float maxOccupied;
        private readonly AsteroidShape.ShapeRandom orbitRandom = new AsteroidShape.ShapeRandom(0);

        private GameConfig.LargeCometSettings Settings => config.LargeComets;

        // Después de generar el campo (al empezar y al pasar de nivel): lo que se ubique evitando los cometas se arma acá.
        public event System.Action Generated;

        public int Count => comets.Length;
        public int ActiveCount => active.Count;
        public int OrbitCount { get; private set; }

        private float MaxRockRadius => config.Asteroids.radius * Settings.satelliteSize.y;

        // Si un círculo de radio `clearance` en `position` no toca ningún cometa ni la zona de sus rocas en órbita.
        // Vale para todo el campo, no solo para los activos.
        public bool IsClear(Vector2 position, float clearance)
        {
            float reach = clearance + maxOccupied;
            Vector2Int min = Cell(position - Vector2.one * reach);
            Vector2Int max = Cell(position + Vector2.one * reach);
            for (int x = min.x; x <= max.x; x++)
            {
                for (int y = min.y; y <= max.y; y++)
                {
                    if (!cells.TryGetValue(new Vector2Int(x, y), out List<int> cell)) continue;
                    foreach (int index in cell)
                    {
                        float limit = comets[index].Occupied + clearance;
                        if ((comets[index].Position - position).sqrMagnitude < limit * limit) return false;
                    }
                }
            }
            return true;
        }

        private void Awake()
        {
            if (levelManager == null || director == null || cometPrefab == null || config == null || rockPrefab == null ||
                catalog == null)
            {
                Debug.LogError($"{nameof(LargeCometField)}: faltan referencias (LevelManager, director, prefabs, catálogo o GameConfig).", this);
                enabled = false;
                return;
            }

            if (targetCamera == null) targetCamera = Camera.main;
            pool = new ObjectPool<LargeComet>(cometPrefab, initialPoolSize, new GameObject("LargeComets").transform);
            rockPool = new ObjectPool<OrbitingRock>(rockPrefab, rockPoolSize, new GameObject("OrbitingRocks").transform);
        }

        // En Start: el LevelManager ya ubicó la nave nodriza en su Awake.
        private void Start()
        {
            if (levelManager.Level == null) return;
            Generate();
        }

        private void OnEnable()
        {
            if (levelManager != null) levelManager.LevelLoaded += Regenerate;
            if (gameManager != null) gameManager.Restarted += OnRestarted;
        }

        private void OnDisable()
        {
            if (levelManager != null) levelManager.LevelLoaded -= Regenerate;
            if (gameManager != null) gameManager.Restarted -= OnRestarted;
        }

        // Nivel nuevo: los cometas activos vuelven al pool y se activan los del campo nuevo en el próximo Update.
        private void Regenerate()
        {
            ReleaseAll();
            Generate();
        }

        // Todo vuelve al pool (se reactiva en el próximo Update) y las rocas destruidas reaparecen.
        private void OnRestarted()
        {
            ReleaseAll();
            System.Array.Clear(destroyedRocks, 0, destroyedRocks.Length);
        }

        private void ReleaseAll()
        {
            pool.ReleaseAll();
            rockPool.ReleaseAll();
            active.Clear();
            System.Array.Clear(instances, 0, instances.Length);
            System.Array.Clear(rocks, 0, rocks.Length);
        }

        internal void DestroyRock(int comet, int slot)
        {
            destroyedRocks[comet] |= 1 << slot;
            int i = comet * rocksPerComet + slot;
            rockPool.Release(rocks[i]);
            rocks[i] = null;
        }

        private void ReleaseRocks(int comet)
        {
            if (comets[comet].OrbitRadius <= 0f) return;
            for (int i = comet * rocksPerComet; i < (comet + 1) * rocksPerComet; i++)
            {
                if (rocks[i] == null) continue;
                rockPool.Release(rocks[i]);
                rocks[i] = null;
            }
        }

        // Todo el grupo sale de `OrbitSeed`: mismo plano y velocidad (así no se chocan entre ellas) y fases repartidas.
        private void ActivateRocks(int comet)
        {
            LargeCometData data = comets[comet];
            if (data.OrbitRadius <= 0f) return;

            orbitRandom.Reset(data.OrbitSeed);
            int count = orbitRandom.Next(Settings.orbitCount.x, Settings.orbitCount.y + 1);
            float inclination = AsteroidShape.Range(orbitRandom, Settings.orbitInclination.x, Settings.orbitInclination.y) * Mathf.Deg2Rad;
            float axis = AsteroidShape.Range(orbitRandom, 0f, 2f * Mathf.PI);
            float speed = AsteroidShape.Range(orbitRandom, Settings.orbitSpeed.x, Settings.orbitSpeed.y) * Mathf.Deg2Rad;
            if (orbitRandom.NextFloat() < 0.5f) speed = -speed;
            float phase = AsteroidShape.Range(orbitRandom, 0f, 2f * Mathf.PI);
            float minRadius = Mathf.Min(data.OrbitRadius, data.Radius + MaxRockRadius + OrbitMargin);

            for (int slot = 0; slot < count && slot < rocksPerComet; slot++)
            {
                float radius = config.Asteroids.radius * AsteroidShape.Range(orbitRandom, Settings.satelliteSize.x, Settings.satelliteSize.y);
                var orbit = new RockOrbit
                {
                    Center = data.Position,
                    Radius = AsteroidShape.Range(orbitRandom, Mathf.Max(minRadius, data.OrbitRadius * 0.85f), data.OrbitRadius),
                    Inclination = inclination,
                    Axis = axis,
                    Phase = phase + 2f * Mathf.PI * (slot + AsteroidShape.Range(orbitRandom, -0.2f, 0.2f)) / count,
                    Speed = speed,
                    CrossDepth = Settings.crossDepth,
                };
                // Las más chicas usan los guijarros.
                AsteroidClass kind = radius < config.Asteroids.radius * 0.7f ? AsteroidClass.Pebble : AsteroidClass.Small;
                AsteroidCatalog.Rock rock = catalog.Get(kind, orbitRandom.Next(0, catalog.Count(kind)));
                float spin = AsteroidShape.Range(orbitRandom, config.Asteroids.spinRange.x, config.Asteroids.spinRange.y);

                if ((destroyedRocks[comet] & (1 << slot)) != 0) continue;

                OrbitingRock instance = rockPool.Get(data.Position, Quaternion.identity);
                instance.Launch(this, comet, slot, orbit, rock, radius, spin);
                rocks[comet * rocksPerComet + slot] = instance;
            }
        }

        private void Update()
        {
            Vector2 center = targetCamera.transform.position;
            float activate = EffectiveActivationRadius(targetCamera);
            float deactivate = activate + hysteresis;
            float deactivateSqr = deactivate * deactivate;

            for (int i = active.Count - 1; i >= 0; i--)
            {
                int index = active[i];
                if ((comets[index].Position - center).sqrMagnitude <= deactivateSqr) continue;
                pool.Release(instances[index]);
                instances[index] = null;
                ReleaseRocks(index);
                active[i] = active[active.Count - 1];
                active.RemoveAt(active.Count - 1);
            }

            float activateSqr = activate * activate;
            Vector2Int min = Cell(center - Vector2.one * activate);
            Vector2Int max = Cell(center + Vector2.one * activate);
            for (int x = min.x; x <= max.x; x++)
            {
                for (int y = min.y; y <= max.y; y++)
                {
                    if (!cells.TryGetValue(new Vector2Int(x, y), out List<int> cell)) continue;
                    foreach (int index in cell)
                    {
                        if (instances[index] != null || (comets[index].Position - center).sqrMagnitude > activateSqr) continue;
                        LargeComet comet = pool.Get(comets[index].Position, Quaternion.identity);
                        comet.Activate(comets[index]);
                        instances[index] = comet;
                        active.Add(index);
                        ActivateRocks(index);
                    }
                }
            }
        }

        // Bridson con restricciones extra. Trabaja en coordenadas locales de la franja: x a lo ancho (derecha de A→B),
        // y a lo largo (0 en A, `Distance` en B).
        private void Generate()
        {
            LevelDefinition level = levelManager.Level;
            System.Random random = level.CreateRandom(RandomStream.LargeComets);

            Vector2 origin = levelManager.StartPoint;
            Vector2 forward = level.Direction;
            Vector2 right = new Vector2(forward.y, -forward.x);
            float minY = -behindStart;
            float maxY = level.Distance + beyondTarget;

            // Separación entre centros en la posición y local: la del progreso de ese punto (0 en A, 1 en B).
            float SpacingAt(float y) => Mathf.Lerp(Settings.sparseSpacing, Settings.denseSpacing, director.LargeCometDensityAt(y / level.Distance));
            float minSpacing = Mathf.Min(Settings.sparseSpacing, Settings.denseSpacing);
            float maxSpacing = Mathf.Max(Settings.sparseSpacing, Settings.denseSpacing);

            // Exclusiones (en locales): A, la zona de llegada alrededor de B, la zona de acople y el casco de la nave nodriza.
            var exclusions = new List<Vector3> { new Vector3(0f, 0f, Settings.startClearance) };
            var mothership = levelManager.Mothership;
            if (mothership != null)
            {
                exclusions.Add(ToLocal(mothership.DockPosition, origin, right, forward, director.ArrivalClearRadius));
                exclusions.Add(ToLocal(mothership.DockPosition, origin, right, forward, mothership.DockRadius + Settings.targetClearance));
                exclusions.Add(ToLocal(mothership.transform.position, origin, right, forward, mothership.HullRadius + Settings.targetClearance));
            }

            // Con celdas de lado (separación mínima)/√2 cabe a lo sumo un centro por celda.
            float cellSize = minSpacing / Mathf.Sqrt(2f);
            int columns = Mathf.Max(1, Mathf.CeilToInt(2f * Settings.halfWidth / cellSize));
            int rows = Mathf.Max(1, Mathf.CeilToInt((maxY - minY) / cellSize));
            var grid = new int[columns * rows];
            for (int i = 0; i < grid.Length; i++) grid[i] = -1;
            int reachCells = Mathf.CeilToInt(Mathf.Max(maxSpacing, 2f * Settings.radiusRange.y + Settings.minGap) / cellSize);

            var positions = new List<Vector2>();
            var radii = new List<float>();
            var spacings = new List<float>();
            var open = new List<int>();

            bool TryAdd(Vector2 p)
            {
                if (p.x < -Settings.halfWidth || p.x >= Settings.halfWidth || p.y < minY || p.y >= maxY) return false;

                float spacing = SpacingAt(p.y);
                float allowed = Settings.radiusRange.y;
                foreach (Vector3 exclusion in exclusions)
                    allowed = Mathf.Min(allowed, Vector2.Distance(p, exclusion) - exclusion.z);

                int cx = Mathf.Min(columns - 1, (int)((p.x + Settings.halfWidth) / cellSize));
                int cy = Mathf.Min(rows - 1, (int)((p.y - minY) / cellSize));
                for (int y = Mathf.Max(0, cy - reachCells); y <= Mathf.Min(rows - 1, cy + reachCells); y++)
                {
                    for (int x = Mathf.Max(0, cx - reachCells); x <= Mathf.Min(columns - 1, cx + reachCells); x++)
                    {
                        int other = grid[y * columns + x];
                        if (other < 0) continue;
                        float distance = Vector2.Distance(p, positions[other]);
                        // La mayor de las dos: un punto del tramo denso no invade el ralo vecino.
                        if (distance < Mathf.Max(spacing, spacings[other])) return false;
                        allowed = Mathf.Min(allowed, distance - radii[other] - Settings.minGap);
                    }
                }

                if (allowed < Settings.radiusRange.x) return false;

                grid[cy * columns + cx] = positions.Count;
                open.Add(positions.Count);
                positions.Add(p);
                spacings.Add(spacing);
                radii.Add(AsteroidShape.Range(random, Settings.radiusRange.x, allowed));
                return true;
            }

            for (int attempt = 0; attempt < SeedAttempts; attempt++)
            {
                var seed = new Vector2(AsteroidShape.Range(random, -Settings.halfWidth, Settings.halfWidth),
                    AsteroidShape.Range(random, minY, maxY));
                if (TryAdd(seed)) break;
            }

            // Cada punto abierto prueba candidatos en el anillo [spacing, 2·spacing] de su separación; si ninguno entra, se cierra.
            while (open.Count > 0)
            {
                int pick = random.Next(open.Count);
                Vector2 from = positions[open[pick]];
                float spacing = spacings[open[pick]];
                bool added = false;
                for (int k = 0; k < candidatesPerPoint && !added; k++)
                {
                    float angle = AsteroidShape.Range(random, 0f, 2f * Mathf.PI);
                    float distance = AsteroidShape.Range(random, spacing, 2f * spacing);
                    added = TryAdd(from + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance);
                }
                if (added) continue;
                open[pick] = open[open.Count - 1];
                open.RemoveAt(open.Count - 1);
            }

            comets = new LargeCometData[positions.Count];
            instances = new LargeComet[positions.Count];
            cells.Clear();
            for (int i = 0; i < positions.Count; i++)
            {
                float spin = AsteroidShape.Range(random, Settings.spinRange.x, Settings.spinRange.y);
                comets[i] = new LargeCometData
                {
                    Position = origin + right * positions[i].x + forward * positions[i].y,
                    Radius = radii[i],
                    BaseAngle = AsteroidShape.Range(random, 0f, 360f),
                    Spin = random.NextDouble() < 0.5 ? spin : -spin,
                    ShapeSeed = random.Next(),
                    Occupied = radii[i],
                };

                Vector2Int key = Cell(comets[i].Position);
                if (!cells.TryGetValue(key, out List<int> cell)) cells.Add(key, cell = new List<int>());
                cell.Add(i);
            }

            AssignOrbits(level, positions, exclusions);
            Generated?.Invoke();
        }

        // Después de generar, con su propio azar: el campo de cada nivel no cambia. La órbita (más su roca) tiene que
        // respetar `minGap` con los vecinos y las mismas exclusiones que los cometas.
        private void AssignOrbits(LevelDefinition level, List<Vector2> positions, List<Vector3> exclusions)
        {
            rocksPerComet = Mathf.Clamp(Settings.orbitCount.y, 0, 31);
            rocks = new OrbitingRock[comets.Length * rocksPerComet];
            destroyedRocks = new int[comets.Length];
            maxOccupied = Settings.radiusRange.y;
            OrbitCount = 0;

            System.Random random = level.CreateRandom(RandomStream.Orbits);
            var candidates = new List<int>();
            for (int i = 0; i < positions.Count; i++)
            {
                if (positions[i].y >= Settings.orbitStartProgress * level.Distance) candidates.Add(i);
            }
            int target = Mathf.RoundToInt(candidates.Count * Settings.orbitChance);

            while (OrbitCount < target && candidates.Count > 0)
            {
                int pick = random.Next(candidates.Count);
                int i = candidates[pick];
                candidates[pick] = candidates[candidates.Count - 1];
                candidates.RemoveAt(candidates.Count - 1);

                float available = float.MaxValue;
                foreach (Vector3 exclusion in exclusions)
                    available = Mathf.Min(available, Vector2.Distance(positions[i], exclusion) - exclusion.z);
                for (int other = 0; other < positions.Count; other++)
                {
                    if (other == i) continue;
                    float gap = Vector2.Distance(positions[i], positions[other]) - comets[other].Occupied - Settings.minGap;
                    available = Mathf.Min(available, gap);
                }

                float core = comets[i].Radius;
                float min = Mathf.Max(core * Settings.orbitRadiusFactor.x, core + MaxRockRadius + OrbitMargin);
                if (available < min + MaxRockRadius) continue;

                float max = Mathf.Max(min, core * Settings.orbitRadiusFactor.y);
                comets[i].OrbitRadius = Mathf.Min(AsteroidShape.Range(random, min, max), available - MaxRockRadius);
                comets[i].OrbitSeed = random.Next();
                comets[i].Occupied = comets[i].OrbitRadius + MaxRockRadius;
                maxOccupied = Mathf.Max(maxOccupied, comets[i].Occupied);
                OrbitCount++;
            }
        }

        // (x local, y local, radio libre).
        private static Vector3 ToLocal(Vector2 world, Vector2 origin, Vector2 right, Vector2 forward, float clearRadius)
        {
            Vector2 offset = world - origin;
            return new Vector3(Vector2.Dot(offset, right), Vector2.Dot(offset, forward), clearRadius);
        }

        private static Vector2Int Cell(Vector2 position) =>
            new Vector2Int(Mathf.FloorToInt(position.x / CellSize), Mathf.FloorToInt(position.y / CellSize));

        private float EffectiveActivationRadius(Camera cam)
        {
            return Mathf.Max(activationRadius, CameraView.HalfDiagonal(cam) + Settings.radiusRange.y + ViewMargin);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.55f, 0.45f, 1f, 0.6f);
            foreach (LargeCometData comet in comets)
            {
                Gizmos.DrawWireSphere(comet.Position, comet.Radius);
                if (comet.OrbitRadius > 0f) Gizmos.DrawWireSphere(comet.Position, comet.Occupied);
            }

            Camera cam = targetCamera != null ? targetCamera : Camera.main;
            if (cam == null || config == null) return;
            Vector3 center = cam.transform.position;
            center.z = 0f;
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(center, EffectiveActivationRadius(cam));
        }
    }
}
