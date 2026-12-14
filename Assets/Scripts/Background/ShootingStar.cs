using NavesShooter.Core;
using UnityEngine;

namespace NavesShooter.Background
{
    // Estrella fugaz de fondo: avanza en línea recta dejando un TrailRenderer, y al terminar su vuelo deja de emitir y
    // espera a que la estela se desvanezca antes de volver al pool. `Launch` es la activación del pool: limpia la estela
    // (si no, la primera franja une la posición vieja con la nueva, cruzando la pantalla) y resetea timers.
    // El brillo y el alfa se aplican con un MaterialPropertyBlock sobre `_Color` (el tinte HDR del material), sin tocar
    // el material compartido ni el degradé de la estela.
    [RequireComponent(typeof(TrailRenderer))]
    public class ShootingStar : MonoBehaviour
    {
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private TrailRenderer trail;
        private MaterialPropertyBlock block;
        private Color baseColor = Color.white;
        private ObjectPool<ShootingStar> pool;
        private Vector3 velocity;
        private float flightRemaining;
        private float fadeRemaining;

        private void Awake()
        {
            trail = GetComponent<TrailRenderer>();
            block = new MaterialPropertyBlock();
            Material material = trail.sharedMaterial;
            if (material != null && material.HasProperty(ColorId)) baseColor = material.GetColor(ColorId);
        }

        // `widthScale` agranda la estela para que a la profundidad del lanzamiento se vea del ancho configurado.
        // `brightness` multiplica el color del material; `alpha` su transparencia.
        public void Launch(ObjectPool<ShootingStar> pool, Vector3 velocity, float flightTime, float widthScale, float baseWidth,
            float brightness, float alpha)
        {
            this.pool = pool;
            this.velocity = velocity;
            flightRemaining = flightTime;
            fadeRemaining = trail.time;
            trail.widthMultiplier = baseWidth * widthScale;

            Color tint = baseColor * brightness;
            tint.a = baseColor.a * alpha;
            trail.GetPropertyBlock(block);
            block.SetColor(ColorId, tint);
            trail.SetPropertyBlock(block);

            trail.Clear();
            trail.emitting = true;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            transform.position += velocity * dt;

            if (flightRemaining > 0f)
            {
                flightRemaining -= dt;
                if (flightRemaining <= 0f) trail.emitting = false;
                return;
            }

            fadeRemaining -= dt;
            if (fadeRemaining <= 0f) pool.Release(this);
        }
    }
}
