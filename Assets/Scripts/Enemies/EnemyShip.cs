using System;
using NavesShooter.Core;
using NavesShooter.Weapons;
using UnityEngine;
using Random = UnityEngine.Random;

namespace NavesShooter.Enemies
{
    // Nave enemiga destruida, tal como estaba al explotar. No se emite cuando vuelve al pool por distancia o reinicio.
    public readonly struct EnemyDestroyed
    {
        public readonly Vector2 Position;
        public readonly Vector2 Velocity;
        public readonly int Points;
        // Lo destruyó el choque con la nave (HitSource.Ram), no un disparo: no suelta cristales.
        public readonly bool Rammed;
        // Bombardero pesado: explosión más grande y más cristales.
        public readonly bool Heavy;

        public EnemyDestroyed(Vector2 position, Vector2 velocity, int points, bool rammed, bool heavy)
        {
            Position = position;
            Velocity = velocity;
            Points = points;
            Rammed = rammed;
            Heavy = heavy;
        }
    }

    // Enemigo básico "Cazador": caza 3D (lo visual está en EnemyVisual y EngineFlames) que, como el jugador, avanza siempre hacia donde apunta y gira con
    // velocidad angular limitada (con aceleración), así se lo puede esquivar cortándole el giro.
    // Estados: Approach (vuela hacia el jugador), Attack (dentro de `attackRange`, más lento, dispara ráfagas cortas
    // hacia donde apunta con algo de imprecisión, solo si el jugador está dentro de `fireCone`) y Reposition (si quedó a
    // menos de `tooClose`, se abre en diagonal alejándose y vuelve a entrar). Esquiva los obstáculos inmóviles (cometas
    // grandes, casco de la nave nodriza) con un circle cast hacia adelante; los cuerpos dinámicos (cometas chicos) no
    // cuentan como obstáculo. Vida en Health: destella al recibir un impacto y al morir vuelve al pool y avisa por
    // `Destroyed` (explosión, puntaje). Sale del pool con `Launch`, que resetea todo su estado y le da los valores de
    // balance (sección Enemies o HeavyEnemies del GameConfig, la pasa el spawner). El bombardero pesado es este mismo
    // componente en otro prefab, con `heavy` marcado.
    [RequireComponent(typeof(Rigidbody2D), typeof(PolygonCollider2D))]
    [RequireComponent(typeof(Health))]
    public class EnemyShip : MonoBehaviour, IThrustSource
    {
        public enum State { Approach, Attack, Reposition }

        // Se invoca después de devolver la nave al pool.
        public static event Action<EnemyDestroyed> Destroyed;

        [Header("Tipo")]
        [SerializeField, Tooltip("Bombardero pesado.")] private bool heavy;

        [Header("Disparo")]
        [SerializeField, Tooltip("Bocas en coordenadas locales; los disparos de la ráfaga se alternan entre ellas.")]
        private Vector2[] muzzles = { new Vector2(0f, 0.55f) };

        [Header("Esquive")]
        [SerializeField, Tooltip("Layers con obstáculos a esquivar. Solo cuentan los cuerpos que no son dinámicos.")]
        private LayerMask avoidLayers;

        [Header("Forma")]
        [SerializeField, Tooltip("Vértices locales del collider. La punta mira a +Y.")]
        private Vector2[] shape =
        {
            new Vector2(0f, 0.55f),
            new Vector2(0.45f, -0.4f),
            new Vector2(0f, -0.12f),
            new Vector2(-0.45f, -0.4f),
        };

        private static readonly RaycastHit2D[] Hits = new RaycastHit2D[8];

        private Rigidbody2D body;
        private Health health;
        private EnemyVisual visual;
        private GameConfig.EnemySettings settings;
        private ObjectPool<EnemyShip> pool;
        private ObjectPool<Projectile> projectiles;
        private Transform target;
        private GameManager gameManager;
        private float stateTime;
        private float speed;
        private float angularSpeed;
        private int burstLeft;
        private float fireTimer;
        private int nextMuzzle;
        private float cruiseSpeed;
        private Vector2 repositionDirection;
        private bool pendingFirstStep;
        private float fireRateScale = 1f;
        private float inaccuracyScale = 1f;

        public State CurrentState { get; private set; }
        public bool Heavy => heavy;
        // Velocidad de giro (grados/s, positivo = antihorario).
        public float TurnRate => angularSpeed;
        public bool IsBraking => speed - cruiseSpeed > BrakeMargin;
        public float Thrust => IsBraking ? BrakingThrust : 1f;
        public float SpeedFraction => cruiseSpeed > 0f ? Mathf.Clamp01(speed / cruiseSpeed) : 1f;

        private const float BrakeMargin = 0.15f;   // unidades/s por encima de la buscada
        private const float BrakingThrust = 0.25f;

        private void Reset()
        {
            var rb = GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 0f;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            health = GetComponent<Health>();
            visual = GetComponent<EnemyVisual>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0f;
            body.linearDamping = 0f;
            body.angularDamping = 0f;
            health.Damaged += OnDamaged;
            health.Died += OnDied;
            ApplyShape();
        }

        private void OnDestroy()
        {
            health.Damaged -= OnDamaged;
            health.Died -= OnDied;
        }

        // Activación desde el pool, después de pool.Get (que ya la ubicó mirando hacia el jugador). Agresividad según la
        // dificultad: `fireRate` divide la espera entre ráfagas y `inaccuracyMultiplier` escala el desvío de cada disparo.
        public void Launch(ObjectPool<EnemyShip> owner, ObjectPool<Projectile> projectilePool, Transform player, GameManager manager,
            GameConfig.EnemySettings balance, float fireRate = 1f, float inaccuracyMultiplier = 1f)
        {
            pool = owner;
            settings = balance;
            projectiles = projectilePool;
            target = player;
            gameManager = manager;
            fireRateScale = Mathf.Max(fireRate, 0.05f);
            inaccuracyScale = Mathf.Max(inaccuracyMultiplier, 0f);

            health.Configure(settings.maxHealth, 0f);
            health.Restore();
            CurrentState = State.Approach;
            stateTime = 0f;
            speed = cruiseSpeed = settings.approachSpeed;
            angularSpeed = 0f;
            burstLeft = 0;
            fireTimer = settings.firstBurstDelay;
            nextMuzzle = 0;
            if (visual != null) visual.ResetState();

            // Mismo caso que Asteroid: sin interpolar hasta el primer paso, para no dibujarse entre la pose vieja y la nueva.
            body.interpolation = RigidbodyInterpolation2D.None;
            pendingFirstStep = true;
            body.position = transform.position;
            body.rotation = transform.eulerAngles.z;
            body.linearVelocity = (Vector2)transform.up * speed;
            body.angularVelocity = 0f;
        }

        private void FixedUpdate()
        {
            if (pendingFirstStep)
            {
                body.interpolation = RigidbodyInterpolation2D.Interpolate;
                pendingFirstStep = false;
            }

            Vector2 position = body.position;
            Vector2 forward = Forward(body.rotation);
            Vector2 desired = forward;
            float targetSpeed = settings.approachSpeed;

            // Sin jugador (muerto) sigue de largo.
            if (HasTarget)
            {
                Vector2 toTarget = (Vector2)target.position - position;
                UpdateState(toTarget, forward);
                switch (CurrentState)
                {
                    case State.Approach: desired = toTarget; break;
                    case State.Attack: desired = toTarget; targetSpeed = settings.attackSpeed; break;
                    case State.Reposition: desired = repositionDirection; targetSpeed = settings.repositionSpeed; break;
                }
            }

            desired = Avoid(position, forward, desired, ref targetSpeed);

            cruiseSpeed = targetSpeed;
            speed = Mathf.MoveTowards(speed, targetSpeed, settings.linearAcceleration * Time.fixedDeltaTime);
            angularSpeed = Mathf.MoveTowards(angularSpeed, TurnSpeedTowards(desired), settings.angularAcceleration * Time.fixedDeltaTime);
            body.angularVelocity = angularSpeed;
            body.linearVelocity = forward * speed;
        }

        private bool HasTarget => target != null && target.gameObject.activeInHierarchy;

        private void UpdateState(Vector2 toTarget, Vector2 forward)
        {
            stateTime += Time.fixedDeltaTime;
            float distance = toTarget.magnitude;

            switch (CurrentState)
            {
                case State.Approach:
                    if (distance < settings.tooClose) EnterReposition(toTarget, forward);
                    else if (distance < settings.attackRange) Enter(State.Attack);
                    break;
                case State.Attack:
                    if (distance < settings.tooClose) EnterReposition(toTarget, forward);
                    else if (distance > settings.disengageRange) Enter(State.Approach);
                    break;
                case State.Reposition:
                    if (distance > settings.repositionDistance || stateTime > settings.repositionMaxTime) Enter(State.Approach);
                    break;
            }
        }

        private void Enter(State state)
        {
            CurrentState = state;
            stateTime = 0f;
            if (state != State.Attack) return;
            burstLeft = 0;
            fireTimer = Mathf.Max(fireTimer, settings.firstBurstDelay);
        }

        // Huye en diagonal: alejarse del jugador desviado `repositionAngle`, hacia el lado más cercano a su rumbo
        // actual, así no tiene que dar media vuelta pasando por encima del jugador.
        private void EnterReposition(Vector2 toTarget, Vector2 forward)
        {
            Vector2 away = -toTarget.normalized;
            Vector2 left = Rotate(away, settings.repositionAngle);
            Vector2 right = Rotate(away, -settings.repositionAngle);
            repositionDirection = Vector2.Dot(left, forward) >= Vector2.Dot(right, forward) ? left : right;
            Enter(State.Reposition);
        }

        // Si hay un obstáculo inmóvil adelante, gira hacia el lado contrario a su centro y frena; cuanto más cerca, más fuerte.
        private Vector2 Avoid(Vector2 position, Vector2 forward, Vector2 desired, ref float targetSpeed)
        {
            if (avoidLayers.value == 0 || settings.lookAhead <= 0f) return desired;

            var filter = new ContactFilter2D { useLayerMask = true, layerMask = avoidLayers, useTriggers = false };
            int count = Physics2D.CircleCast(position, settings.avoidRadius, forward, filter, Hits, settings.lookAhead);

            float nearest = float.MaxValue;
            Collider2D obstacle = null;
            for (int i = 0; i < count; i++)
            {
                Rigidbody2D other = Hits[i].rigidbody;
                if (other != null && other.bodyType == RigidbodyType2D.Dynamic) continue;
                if (Hits[i].distance >= nearest) continue;
                nearest = Hits[i].distance;
                obstacle = Hits[i].collider;
            }
            if (obstacle == null) return desired;

            Vector2 toObstacle = (Vector2)obstacle.bounds.center - position;
            // Obstáculo a la izquierda del rumbo (producto cruz positivo): girar a la derecha, y viceversa.
            bool obstacleOnLeft = forward.x * toObstacle.y - forward.y * toObstacle.x > 0f;
            Vector2 sideways = obstacleOnLeft ? new Vector2(forward.y, -forward.x) : new Vector2(-forward.y, forward.x);

            float urgency = 1f - nearest / settings.lookAhead;
            targetSpeed *= Mathf.Lerp(1f, 0.5f, urgency);
            return Vector2.Lerp(desired.normalized, sideways, 0.5f + 0.5f * urgency);
        }

        // Igual que la nave del jugador: la velocidad angular que permite frenar justo en el ángulo objetivo.
        private float TurnSpeedTowards(Vector2 direction)
        {
            if (direction.sqrMagnitude < 0.0001f) return 0f;
            float targetAngle = Mathf.Atan2(-direction.x, direction.y) * Mathf.Rad2Deg;
            float delta = Mathf.DeltaAngle(body.rotation, targetAngle);
            float distance = Mathf.Abs(delta);
            // Mathf.Min anidado: la sobrecarga de tres argumentos es `params` y aloca un array en cada llamada.
            float turnSpeed = Mathf.Min(Mathf.Min(settings.maxTurnSpeed, Mathf.Sqrt(2f * settings.angularAcceleration * distance)), distance / Time.fixedDeltaTime);
            return Mathf.Sign(delta) * turnSpeed;
        }

        private void Update()
        {
            if (gameManager != null && gameManager.State != GameState.Playing) return;
            if (CurrentState != State.Attack || !HasTarget || projectiles == null) return;

            fireTimer -= Time.deltaTime;
            if (fireTimer > 0f) return;

            if (burstLeft == 0)
            {
                // Espera a tener al jugador delante para empezar la ráfaga.
                Vector2 toTarget = target.position - transform.position;
                if (Vector2.Angle(transform.up, toTarget) > settings.fireCone)
                {
                    fireTimer = 0f;
                    return;
                }
                burstLeft = settings.burstCount;
            }

            Fire();
            burstLeft--;
            fireTimer += burstLeft > 0 ? settings.burstInterval : settings.burstCooldown / fireRateScale;
        }

        private void Fire()
        {
            // Pose interpolada del transform (la que se ve), así el proyectil sale de la punta dibujada.
            float spread = settings.inaccuracy * inaccuracyScale;
            Vector2 direction = Rotate(transform.up, Random.Range(-spread, spread));
            Vector2 origin = transform.TransformPoint(muzzles[nextMuzzle]);
            nextMuzzle = (nextMuzzle + 1) % muzzles.Length;
            Vector2 velocity = direction * settings.projectileSpeed + body.linearVelocity;

            float angle = Mathf.Atan2(-velocity.x, velocity.y) * Mathf.Rad2Deg;
            Projectile projectile = projectiles.Get(origin, Quaternion.Euler(0f, 0f, angle));
            projectile.Launch(projectiles, velocity, settings.projectileLifetime);
        }

        private void OnDamaged(Health _)
        {
            if (!health.IsDead && visual != null) visual.Flash();
        }

        private void OnDied(Health _) => Explode();

        // Vuelve al pool y avisa por `Destroyed` (explosión, puntaje). También sin daño, al terminar el nivel.
        public void Explode()
        {
            if (!gameObject.activeSelf) return;
            var info = new EnemyDestroyed(body.position, body.linearVelocity, settings.points, HitSource.Ramming, heavy);
            Despawn();
            Destroyed?.Invoke(info);
        }

        public void Despawn()
        {
            if (pool != null) pool.Release(this);
            else gameObject.SetActive(false);
        }

        // Sin recarga de dominio al entrar en Play, los estáticos sobreviven entre sesiones.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Destroyed = null;

        // Rotación 0 = +Y, positiva = antihoraria (convención de Rigidbody2D.rotation).
        private static Vector2 Forward(float rotation)
        {
            float radians = rotation * Mathf.Deg2Rad;
            return new Vector2(-Mathf.Sin(radians), Mathf.Cos(radians));
        }

        private static Vector2 Rotate(Vector2 v, float degrees) => (Vector2)(Quaternion.Euler(0f, 0f, degrees) * v);

        // Copia `shape` al collider. Se llama en Awake; desde el menú contextual para previsualizar en el Editor.
        [ContextMenu("Aplicar forma")]
        public void ApplyShape()
        {
            var polygon = GetComponent<PolygonCollider2D>();
            polygon.pathCount = 1;
            polygon.SetPath(0, shape);
        }

        private void OnDrawGizmosSelected()
        {
            if (settings == null) return;
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, settings.attackRange);
            Gizmos.color = new Color(1f, 0.5f, 0f);
            Gizmos.DrawWireSphere(transform.position, settings.tooClose);
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(transform.position, transform.position + transform.up * settings.lookAhead);
        }
    }
}
