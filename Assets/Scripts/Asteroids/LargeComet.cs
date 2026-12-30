using System.Collections.Generic;
using UnityEngine;

namespace NavesShooter.Asteroids
{
    // Datos de un cometa grande del recorrido. Existen todos desde el arranque del nivel; solo los cercanos a la cámara
    // tienen instancia (LargeCometField). La forma sale siempre igual de `shapeSeed`.
    public struct LargeCometData
    {
        public Vector2 Position;
        public float Radius;
        public float BaseAngle;   // rotación en t = 0 (grados)
        public float Spin;        // giro visual (grados/s, con signo)
        public int ShapeSeed;     // elige la roca del catálogo
        public float OrbitRadius; // 0 = sin rocas en órbita
        public int OrbitSeed;
        public float Occupied;    // radio que reserva: el del cometa, o la órbita más la roca
    }

    // Cometa grande: obstáculo fijo e indestructible. Rigidbody2D kinematic que solo gira despacio en el plano de la
    // pantalla, para no verse muerto: el collider (contorno de la roca) gira con la malla, así lo que se ve es lo que
    // choca. La nave muere al tocarlo; los cometas chicos rebotan (kinematic = masa infinita); los proyectiles se
    // descartan con un destello (Projectile.Blocked). Sin interpolación: está quieto y el giro es tan lento que el paso
    // de física no se nota. La roca entra entera en el círculo de `Radius` que usa la distribución del campo.
    [RequireComponent(typeof(Rigidbody2D), typeof(PolygonCollider2D))]
    public class LargeComet : MonoBehaviour
    {
        [Header("Aspecto")]
        [SerializeField] private AsteroidCatalog catalog;
        [SerializeField, Tooltip("Hijo con la malla.")] private MeshFilter visual;
        [SerializeField, Range(0.1f, 1f), Tooltip("Aplasta la profundidad, para que la perspectiva no agrande la roca respecto del collider.")]
        private float depthScale = 0.6f;

        private readonly List<Vector2> points = new List<Vector2>(16);
        private readonly AsteroidShape.ShapeRandom shapeRandom = new AsteroidShape.ShapeRandom(0);
        private Rigidbody2D body;
        private PolygonCollider2D polygon;

        private void Reset()
        {
            var rb = GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.None;
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            polygon = GetComponent<PolygonCollider2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.interpolation = RigidbodyInterpolation2D.None;
            polygon.sharedMaterial = Asteroid.BounceMaterial;
        }

        // Activación desde el pool, después de pool.Get (que ya lo ubicó). La rotación sigue la del reloj de juego, así
        // un cometa que se desactiva y vuelve a aparecer no salta de ángulo.
        public void Activate(in LargeCometData data)
        {
            ApplyRock(data.Radius, data.ShapeSeed);
            float rotation = data.BaseAngle + data.Spin * Time.time;
            transform.SetPositionAndRotation(data.Position, Quaternion.Euler(0f, 0f, rotation));
            body.position = data.Position;
            body.rotation = rotation;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = data.Spin;
        }

        private void ApplyRock(float radius, int seed)
        {
            shapeRandom.Reset(seed);
            AsteroidCatalog.Rock rock = catalog.Get(AsteroidClass.Large, shapeRandom.Next(0, catalog.Count(AsteroidClass.Large)));
            float scale = radius / rock.outlineRadius;

            points.Clear();
            foreach (Vector2 point in rock.outline) points.Add(point * scale);
            polygon.pathCount = 1;
            polygon.SetPath(0, points);

            visual.sharedMesh = rock.mesh;
            Transform model = visual.transform;
            model.localRotation = Quaternion.Euler(catalog.modelEuler);
            // Con el modelo rotado -90° en X, la profundidad es el eje Y de la malla.
            model.localScale = new Vector3(scale, scale * depthScale, scale);
        }
    }
}
