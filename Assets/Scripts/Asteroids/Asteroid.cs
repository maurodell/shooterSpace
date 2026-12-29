using System;
using NavesShooter.Core;
using UnityEngine;
using Random = UnityEngine.Random;

namespace NavesShooter.Asteroids
{
    // Cometa chico destruido por un impacto, tal como estaba al romperse. No se emite cuando vuelve al pool por distancia.
    public readonly struct AsteroidDestroyed
    {
        public readonly Vector2 Position;
        public readonly Vector2 Velocity;
        // Lo rompió el choque con la nave (HitSource.Ram), no un disparo: no suelta cristales.
        public readonly bool Rammed;

        public AsteroidDestroyed(Vector2 position, Vector2 velocity, bool rammed)
        {
            Position = position;
            Velocity = velocity;
            Rammed = rammed;
        }
    }

    // Cometa chico en movimiento: roca 3D con malla, tamaño, orientación y eje de giro al azar en cada salida del pool.
    // El collider es un círculo, porque la silueta cambia al girar en 3D; ese giro es solo visual (hijo `Visual`).
    // Rigidbody2D dinámico sin gravedad ni amortiguación: conserva la velocidad con que se lanza y rebota sin perder
    // energía (también contra los cometas grandes, que son kinematic). Un impacto lo devuelve al pool y avisa por
    // `Destroyed` (explosión, puntaje); no se divide. Radio, velocidad y giro salen de la sección Asteroids del
    // GameConfig, que le pasa el spawner en `Launch`.
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public class Asteroid : MonoBehaviour, IDamageable
    {
        // Se invoca después de devolver el cometa al pool.
        public static event Action<AsteroidDestroyed> Destroyed;

        [Header("Aspecto")]
        [SerializeField] private AsteroidCatalog catalog;
        [SerializeField, Tooltip("Hijo con la malla: es lo único que gira en 3D.")] private MeshFilter visual;

        // Compartido por los cometas chicos y los grandes: sin fricción y rebote total, para que los choques no los frenen.
        private static PhysicsMaterial2D bounceMaterial;

        internal static PhysicsMaterial2D BounceMaterial
        {
            get
            {
                if (bounceMaterial == null)
                    bounceMaterial = new PhysicsMaterial2D("AsteroidBounce") { friction = 0f, bounciness = 1f };
                return bounceMaterial;
            }
        }

        private Rigidbody2D body;
        private CircleCollider2D circle;
        private ObjectPool<Asteroid> pool;
        private bool pendingFirstStep;
        private Vector3 tumbleAxis;
        private float tumbleSpeed;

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
            circle = GetComponent<CircleCollider2D>();

            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0f;
            body.linearDamping = 0f;
            body.angularDamping = 0f;
            body.useAutoMass = true;
            circle.sharedMaterial = BounceMaterial;
        }

        // Activación desde el pool: resetea todo el estado de la instancia reutilizada. Llamar después de pool.Get, que
        // ya la ubicó y le dio la rotación inicial. Velocidad y giro salen al azar de los rangos de `settings`; la
        // velocidad se multiplica por `speedScale` (dificultad).
        public void Launch(ObjectPool<Asteroid> owner, Vector2 direction, GameConfig.AsteroidSettings settings, float speedScale = 1f)
        {
            pool = owner;
            ApplyRock(settings);

            // La instancia suele venir de un Release en el mismo frame: con interpolación, el transform se dibujaría
            // entre la pose vieja (lejos, del otro lado de la cámara) y la nueva, cruzando la pantalla. Sin interpolar
            // hasta el primer paso de física, la pose previa queda en el punto de spawn.
            body.interpolation = RigidbodyInterpolation2D.None;
            pendingFirstStep = true;
            body.position = transform.position;
            body.rotation = transform.eulerAngles.z;
            body.linearVelocity = direction.normalized * (Random.Range(settings.speedRange.x, settings.speedRange.y) * speedScale);
            float spin = Random.Range(settings.spinRange.x, settings.spinRange.y);
            body.angularVelocity = Random.value < 0.5f ? spin : -spin;
        }

        private void ApplyRock(GameConfig.AsteroidSettings settings)
        {
            AsteroidCatalog.Rock rock = catalog.Get(AsteroidClass.Small, Random.Range(0, catalog.Count(AsteroidClass.Small)));
            float radius = settings.radius * Random.Range(settings.sizeRange.x, settings.sizeRange.y);
            circle.radius = radius;

            visual.sharedMesh = rock.mesh;
            Transform model = visual.transform;
            model.localScale = Vector3.one * (radius / rock.areaRadius);
            model.localRotation = Random.rotationUniform;
            tumbleAxis = Random.onUnitSphere;
            tumbleSpeed = Random.Range(settings.spinRange.x, settings.spinRange.y);
        }

        private void Update()
        {
            visual.transform.Rotate(tumbleAxis, tumbleSpeed * Time.deltaTime, Space.Self);
        }

        private void FixedUpdate()
        {
            if (!pendingFirstStep) return;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            pendingFirstStep = false;
        }

        // Ignora impactos antes de su primer paso de física: la instancia puede haber salido del pool en el lugar de
        // otro cometa recién roto, y un callback atrasado de ese paso no debe romperla sin que nada la haya tocado.
        public void TakeHit()
        {
            if (pendingFirstStep || !gameObject.activeSelf) return;

            var info = new AsteroidDestroyed(body.position, body.linearVelocity, HitSource.Ramming);
            Despawn();
            Destroyed?.Invoke(info);
        }

        // Para las rocas en órbita (OrbitingRock): valen lo mismo que un cometa chico destruido.
        internal static void NotifyDestroyed(AsteroidDestroyed info) => Destroyed?.Invoke(info);

        // Sin recarga de dominio al entrar en Play, los estáticos sobreviven entre sesiones.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Destroyed = null;

        public void Despawn()
        {
            if (pool != null) pool.Release(this);
            else gameObject.SetActive(false);
        }
    }
}
