using NavesShooter.Core;
using UnityEngine;
using Random = UnityEngine.Random;

namespace NavesShooter.Asteroids
{
    // Órbita inclinada de un satélite alrededor de un cometa grande. Los ángulos van en radianes.
    public struct RockOrbit
    {
        public Vector2 Center;
        public float Radius;
        public float Inclination;  // respecto del plano de juego
        public float Axis;         // dirección en pantalla de los dos puntos donde la órbita cruza el plano
        public float Phase;        // posición en t = 0
        public float Speed;        // rad/s, con signo
        public float CrossDepth;   // el collider solo está activo con |z| menor que esto
    }

    // Roca en órbita: pasa por delante y por detrás del plano de juego, y solo choca o recibe disparos cuando lo cruza.
    // Rigidbody2D kinematic movido con MovePosition; la profundidad va solo en el hijo `Visual`. La posición sale del
    // reloj de juego, así un grupo que se desactiva y vuelve a aparecer no salta. Un impacto la rompe como a un cometa
    // chico (mismo evento Asteroid.Destroyed).
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public class OrbitingRock : MonoBehaviour, IDamageable
    {
        [SerializeField, Tooltip("Hijo con la malla: gira en 3D y lleva la profundidad.")] private MeshFilter visual;

        private Rigidbody2D body;
        private CircleCollider2D circle;
        private LargeCometField owner;
        private int cometIndex;
        private int slot;
        private RockOrbit orbit;
        private Vector3 tumbleAxis;
        private float tumbleSpeed;
        private bool pendingFirstStep;

        private void Reset()
        {
            var rb = GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            circle = GetComponent<CircleCollider2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            circle.sharedMaterial = Asteroid.BounceMaterial;
        }

        // Activación desde el pool, después de pool.Get.
        public void Launch(LargeCometField field, int comet, int rockSlot, in RockOrbit newOrbit, AsteroidCatalog.Rock rock,
            float radius, float spinDegrees)
        {
            owner = field;
            cometIndex = comet;
            slot = rockSlot;
            orbit = newOrbit;

            circle.radius = radius;
            visual.sharedMesh = rock.mesh;
            Transform model = visual.transform;
            model.localScale = Vector3.one * (radius / rock.areaRadius);
            model.localRotation = Random.rotationUniform;
            tumbleAxis = Random.onUnitSphere;
            tumbleSpeed = spinDegrees;

            Vector3 position = PositionAt(Time.time);
            // Mismo truco que Asteroid: sin interpolar hasta el primer paso, para no cruzar la pantalla al reusarla.
            body.interpolation = RigidbodyInterpolation2D.None;
            pendingFirstStep = true;
            transform.SetPositionAndRotation((Vector2)position, Quaternion.identity);
            body.position = position;
            body.rotation = 0f;
            model.localPosition = new Vector3(0f, 0f, position.z);
            circle.enabled = Mathf.Abs(position.z) < orbit.CrossDepth;
        }

        private void Update()
        {
            Transform model = visual.transform;
            model.localPosition = new Vector3(0f, 0f, PositionAt(Time.time).z);
            model.Rotate(tumbleAxis, tumbleSpeed * Time.deltaTime, Space.Self);
        }

        private void FixedUpdate()
        {
            if (pendingFirstStep)
            {
                body.interpolation = RigidbodyInterpolation2D.Interpolate;
                pendingFirstStep = false;
            }

            Vector3 position = PositionAt(Time.fixedTime);
            body.MovePosition(position);
            circle.enabled = Mathf.Abs(position.z) < orbit.CrossDepth;
        }

        public void TakeHit()
        {
            if (pendingFirstStep || !gameObject.activeSelf || !circle.enabled) return;

            var info = new AsteroidDestroyed(body.position, VelocityAt(Time.fixedTime), HitSource.Ramming);
            owner.DestroyRock(cometIndex, slot);
            Asteroid.NotifyDestroyed(info);
        }

        private Vector3 PositionAt(float time)
        {
            float angle = orbit.Phase + orbit.Speed * time;
            float along = Mathf.Cos(angle) * orbit.Radius;
            float side = Mathf.Sin(angle) * orbit.Radius;
            Vector2 offset = Rotate(along, side * Mathf.Cos(orbit.Inclination));
            return new Vector3(orbit.Center.x + offset.x, orbit.Center.y + offset.y, side * Mathf.Sin(orbit.Inclination));
        }

        private Vector2 VelocityAt(float time)
        {
            float angle = orbit.Phase + orbit.Speed * time;
            float speed = orbit.Speed * orbit.Radius;
            return Rotate(-Mathf.Sin(angle) * speed, Mathf.Cos(angle) * speed * Mathf.Cos(orbit.Inclination));
        }

        private Vector2 Rotate(float x, float y)
        {
            float cos = Mathf.Cos(orbit.Axis);
            float sin = Mathf.Sin(orbit.Axis);
            return new Vector2(x * cos - y * sin, x * sin + y * cos);
        }
    }
}
