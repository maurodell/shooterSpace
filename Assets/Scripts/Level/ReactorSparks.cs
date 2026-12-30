using UnityEngine;

namespace NavesShooter.Level
{
    // Chispas que suben desde la base del reactor. Cada una recorre `rise` sobre el eje del reactor (-Z local) en toda su
    // vida, así ninguna cruza el plano de juego: la velocidad depende de la vida y por eso se emiten por código.
    // Los colores están dados en lineal; el shader del halo los vuelve a multiplicar por su intensidad y los pasa de sRGB
    // a lineal, así que acá se dividen por `shaderIntensity` y se codifican en sRGB.
    [RequireComponent(typeof(ParticleSystem))]
    public class ReactorSparks : MonoBehaviour
    {
        [SerializeField, Min(1)] private int count = 380;
        [SerializeField, Min(0f), Tooltip("Radio del disco de salida.")] private float radius = 4.83f;
        [SerializeField, Tooltip("Z local del suelo.")] private float floorZ = 1.23f;
        [SerializeField, Min(0f), Tooltip("Cuánto sube cada chispa en toda su vida.")] private float rise = 7f;
        [SerializeField, Range(0f, 1f), Tooltip("Cuánto se cierran hacia el eje al subir.")] private float inward = 0.25f;
        [SerializeField] private Vector2 lifetimeRange = new Vector2(3.6f, 10f);
        [SerializeField, Tooltip("Ancho del rombo (de punta a punta).")] private Vector2 sizeRange = new Vector2(0.095f, 0.223f);
        [SerializeField, Tooltip("Color lineal (puede pasar de 1).")] private Vector3 color = new Vector3(0.45f, 1.8f, 0.9f);
        [SerializeField, Tooltip("Color lineal de una de cada tres.")] private Vector3 lightColor = new Vector3(1.44f, 1.8f, 1.548f);
        [SerializeField, Min(0.01f), Tooltip("`_Intensity` del material del halo.")] private float shaderIntensity = 2f;

        private ParticleSystem system;
        private ParticleSystem.Particle[] buffer;
        private Color32 encoded;
        private Color32 encodedLight;
        private int emitted;

        private void Awake()
        {
            Setup();
        }

        private void OnEnable()
        {
            Prewarm();
        }

        private void Update()
        {
            for (int missing = count - system.particleCount; missing > 0; missing--) EmitOne();
        }

        // Llena el sistema con chispas repartidas a lo largo de su recorrido.
        [ContextMenu("Precalentar")]
        public void Prewarm()
        {
            Setup();
            system.Clear();
            for (int i = 0; i < count; i++) EmitOne();

            int alive = system.GetParticles(buffer);
            for (int i = 0; i < alive; i++)
            {
                float age = Random.value;
                ParticleSystem.Particle particle = buffer[i];
                particle.position += particle.velocity * (particle.startLifetime * age);
                particle.remainingLifetime = particle.startLifetime * (1f - age);
                buffer[i] = particle;
            }
            system.SetParticles(buffer, alive);
            system.Play();
        }

        private void Setup()
        {
            if (system == null) system = GetComponent<ParticleSystem>();
            if (buffer == null || buffer.Length != count) buffer = new ParticleSystem.Particle[count];
            encoded = Encode(color);
            encodedLight = Encode(lightColor);
        }

        private Color32 Encode(Vector3 linear)
        {
            Vector3 c = linear / shaderIntensity;
            return new Color(c.x, c.y, c.z, 1f).gamma;
        }

        private void EmitOne()
        {
            float angle = Random.value * 2f * Mathf.PI;
            float distance = radius * Mathf.Pow(Random.value, 0.8f);
            var start = new Vector3(Mathf.Cos(angle) * distance, Mathf.Sin(angle) * distance, floorZ);
            float lifetime = Random.Range(lifetimeRange.x, lifetimeRange.y);

            var emit = new ParticleSystem.EmitParams
            {
                position = start,
                velocity = new Vector3(-start.x * inward, -start.y * inward, -rise) / lifetime,
                startLifetime = lifetime,
                // El cuadrado va girado 45°: su diagonal es el ancho del rombo.
                startSize = Random.Range(sizeRange.x, sizeRange.y) / Mathf.Sqrt(2f),
                rotation = 45f,
                startColor = emitted++ % 3 == 0 ? encodedLight : encoded
            };
            system.Emit(emit, 1);
        }
    }
}
