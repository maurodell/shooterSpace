using System;
using NavesShooter.Enemies;
using NavesShooter.Pickups;
using NavesShooter.Weapons;
using UnityEngine;
using UnityEngine.Serialization;
using Random = UnityEngine.Random;

namespace NavesShooter.Asteroids
{
    // Explosión de los cometas chicos destruidos: esquirlas de roca que salen del punto de ruptura, se frenan y se desvanecen
    // rápido. Cada chispa es un quad estirado según su velocidad (stretched billboard): a toda velocidad se ve como una
    // línea y, frenada, como un cuadradito. Un solo ParticleSystem para todas las explosiones: cada una emite con `Emit`
    // sobre el mismo sistema, así no hay instancias que crear ni pool que mantener, y todas se dibujan juntas.
    // También dibuja la explosión de las naves enemigas (EnemyShip.Destroyed, en rojo) y el destello de los proyectiles
    // que pegan contra algo indestructible (Projectile.Blocked), y las chispas ámbar de un cristal de munición recogido
    // (AmmoPickup.Collected).
    // El sistema se configura entero por código en Awake; lo que se edite en sus módulos desde el Inspector se pisa.
    [RequireComponent(typeof(ParticleSystem))]
    public class ExplosionEffect : MonoBehaviour
    {
        [Serializable]
        public struct BurstSettings
        {
            [Min(0), Tooltip("Chispas por explosión.")] public int count;
            [Tooltip("Radio del área de la que salen las chispas (unidades).")] public float spread;
            [Tooltip("Velocidad inicial mínima (x) y máxima (y), en unidades/s.")] public Vector2 speedRange;
            [Tooltip("Ancho mínimo (x) y máximo (y) de cada chispa (unidades).")] public Vector2 sizeRange;
            [Tooltip("Duración mínima (x) y máxima (y), en segundos.")] public Vector2 lifetimeRange;
        }

        [Header("Cometa chico")]
        [SerializeField, FormerlySerializedAs("small")] private BurstSettings asteroid = new BurstSettings
        {
            count = 10, spread = 0.2f, speedRange = new Vector2(1.5f, 4.5f), sizeRange = new Vector2(0.03f, 0.05f), lifetimeRange = new Vector2(0.25f, 0.45f),
        };

        [Header("Nave enemiga")]
        [SerializeField] private BurstSettings enemy = new BurstSettings
        {
            count = 28, spread = 0.3f, speedRange = new Vector2(2f, 7f), sizeRange = new Vector2(0.04f, 0.08f), lifetimeRange = new Vector2(0.35f, 0.75f),
        };
        [SerializeField] private BurstSettings heavyEnemy = new BurstSettings
        {
            count = 56, spread = 0.6f, speedRange = new Vector2(2f, 8f), sizeRange = new Vector2(0.05f, 0.1f), lifetimeRange = new Vector2(0.45f, 1f),
        };
        [SerializeField] private Color enemyColorA = new Color(1f, 0.2f, 0.08f);
        [SerializeField] private Color enemyColorB = new Color(1f, 0.75f, 0.3f);

        [Header("Destello de impacto (proyectil contra algo indestructible)")]
        [SerializeField] private BurstSettings impact = new BurstSettings
        {
            count = 6, spread = 0.05f, speedRange = new Vector2(1.5f, 4f), sizeRange = new Vector2(0.03f, 0.05f), lifetimeRange = new Vector2(0.1f, 0.22f),
        };
        [SerializeField, Range(0f, 1f), Tooltip("Fracción de la velocidad del proyectil con que el destello rebota hacia atrás.")]
        private float impactRecoil = 0.12f;
        [SerializeField] private Color impactColorA = new Color(1f, 0.9f, 0.15f);
        [SerializeField] private Color impactColorB = Color.white;

        [Header("Cristal de munición recogido")]
        [SerializeField] private BurstSettings pickup = new BurstSettings
        {
            count = 8, spread = 0.1f, speedRange = new Vector2(1f, 2.8f), sizeRange = new Vector2(0.03f, 0.05f), lifetimeRange = new Vector2(0.2f, 0.35f),
        };
        [SerializeField] private Color pickupColorA = new Color(1f, 0.72f, 0f);
        [SerializeField] private Color pickupColorB = new Color(1f, 0.92f, 0.55f);

        [Header("Movimiento")]
        [SerializeField, Range(0f, 1f), Tooltip("Fracción de la velocidad del asteroide que heredan las chispas.")]
        private float inheritVelocity = 0.4f;
        [SerializeField, Min(0f), Tooltip("Frenado de las chispas (1/s).")]
        private float drag = 4f;

        [Header("Aspecto")]
        [SerializeField, Tooltip("Material de las chispas (Neon.mat). Vacío: deja el que tenga el renderer.")]
        private Material material;
        [SerializeField, Tooltip("Cada chispa toma un color al azar entre estos dos.")]
        private Color colorA = new Color(0.45f, 0.38f, 0.4f);
        [SerializeField] private Color colorB = new Color(0.8f, 0.73f, 0.75f);
        [SerializeField, Min(0f), Tooltip("Largo de la chispa quieta, en múltiplos de su ancho.")]
        private float lengthScale = 1f;
        [SerializeField, Min(0f), Tooltip("Largo extra por unidad/s de velocidad.")]
        private float velocityScale = 0.05f;
        [SerializeField] private int sortingOrder = 10;
        [SerializeField, Min(1)] private int maxParticles = 600;

        private ParticleSystem particles;

        // Al agregar el componente deja el sistema configurado también en la escena, para que no emita por su cuenta
        // (los valores por defecto de un ParticleSystem nuevo emiten en loop desde que arranca).
        private void Reset() => Configure();

        private void Awake()
        {
            Configure();
            // Sistema en loop sin emisión propia: queda corriendo y solo simula lo que llega por Emit.
            particles.Play();
        }

        private void OnEnable()
        {
            Asteroid.Destroyed += OnAsteroidDestroyed;
            EnemyShip.Destroyed += OnEnemyDestroyed;
            Projectile.Blocked += OnProjectileBlocked;
            AmmoPickup.Collected += OnPickupCollected;
        }

        private void OnDisable()
        {
            Asteroid.Destroyed -= OnAsteroidDestroyed;
            EnemyShip.Destroyed -= OnEnemyDestroyed;
            Projectile.Blocked -= OnProjectileBlocked;
            AmmoPickup.Collected -= OnPickupCollected;
        }

        private void OnPickupCollected(PickupCollected collected)
        {
            Explode(collected.Position, collected.Velocity, pickup, pickupColorA, pickupColorB);
        }

        private void OnAsteroidDestroyed(AsteroidDestroyed destroyed)
        {
            Explode(destroyed.Position, destroyed.Velocity, asteroid, colorA, colorB);
        }

        private void OnEnemyDestroyed(EnemyDestroyed destroyed)
        {
            Explode(destroyed.Position, destroyed.Velocity, destroyed.Heavy ? heavyEnemy : enemy, enemyColorA, enemyColorB);
        }

        private void OnProjectileBlocked(Vector2 position, Vector2 velocity)
        {
            Emit(position, -velocity * impactRecoil, impact, impactColorA, impactColorB);
        }

        // Explosión con ráfaga y colores propios (p. ej. la nave del jugador, en cian), sobre el mismo sistema.
        public void Explode(Vector2 position, Vector2 velocity, BurstSettings burst, Color colorA, Color colorB)
        {
            Emit(position, velocity * inheritVelocity, burst, colorA, colorB);
        }

        private void Emit(Vector2 position, Vector2 inherited, BurstSettings burst, Color colorA, Color colorB)
        {
            var emit = new ParticleSystem.EmitParams { applyShapeToPosition = false };

            for (int i = 0; i < burst.count; i++)
            {
                float angle = Random.Range(0f, 2f * Mathf.PI);
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

                emit.position = position + direction * Random.Range(0f, burst.spread);
                emit.velocity = direction * Random.Range(burst.speedRange.x, burst.speedRange.y) + inherited;
                emit.startSize = Random.Range(burst.sizeRange.x, burst.sizeRange.y);
                emit.startLifetime = Random.Range(burst.lifetimeRange.x, burst.lifetimeRange.y);
                emit.startColor = Color.Lerp(colorA, colorB, Random.value);
                particles.Emit(emit, 1);
            }
        }

        [ContextMenu("Configurar sistema")]
        private void Configure()
        {
            particles = GetComponent<ParticleSystem>();
            var main = particles.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0f;
            main.maxParticles = maxParticles;

            var emission = particles.emission;
            emission.enabled = false;
            var shape = particles.shape;
            shape.enabled = false;

            // Alfa de 1 a 0 a lo largo de la vida: se desvanecen mientras se frenan.
            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.4f), new GradientAlphaKey(0f, 1f) });
            var colorOverLifetime = particles.colorOverLifetime;
            colorOverLifetime.enabled = true;
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(fade);

            var sizeOverLifetime = particles.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.4f));

            // Solo frenado: el límite es tan alto que nunca recorta.
            var limitVelocity = particles.limitVelocityOverLifetime;
            limitVelocity.enabled = true;
            limitVelocity.limit = 1000f;
            limitVelocity.drag = drag;
            limitVelocity.multiplyDragByParticleSize = false;
            limitVelocity.multiplyDragByParticleVelocity = false;

            var particleRenderer = GetComponent<ParticleSystemRenderer>();
            particleRenderer.renderMode = ParticleSystemRenderMode.Stretch;
            particleRenderer.lengthScale = lengthScale;
            particleRenderer.velocityScale = velocityScale;
            particleRenderer.cameraVelocityScale = 0f;
            particleRenderer.sortingOrder = sortingOrder;
            if (material != null) particleRenderer.sharedMaterial = material;
        }
    }
}
