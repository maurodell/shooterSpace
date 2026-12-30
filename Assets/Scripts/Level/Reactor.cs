using System;
using NavesShooter.Core;
using UnityEngine;

namespace NavesShooter.Level
{
    // Reactor: destino del nivel (B). Solo las reglas; lo que se ve va en sus hijos. El origen es el mineral, así B, la
    // zona de llegada y el radar coinciden. Está detrás del plano de juego y no tiene collider sólido: nave, enemigos y
    // disparos pasan por encima. No gira con la dirección del nivel. Cuando el centro de la nave del jugador entra en
    // `arriveRadius` se dispara Reached. Se registra en el radar como objetivo.
    [RequireComponent(typeof(CircleCollider2D))]
    public class Reactor : MonoBehaviour
    {
        [SerializeField, Tooltip("Radio de llegada (sección Reactor).")] private GameConfig config;
        [SerializeField, Tooltip("Layers que completan el nivel al llegar. Las demás pasan sin contacto.")]
        private LayerMask arriveLayers;
        [SerializeField] private Color radarColor = new Color(0.3f, 1f, 0.45f);

        public event Action Reached;

        private void Awake()
        {
            if (config == null)
            {
                Debug.LogError($"{nameof(Reactor)}: falta el GameConfig.", this);
                enabled = false;
                return;
            }

            var zone = GetComponent<CircleCollider2D>();
            zone.isTrigger = true;
            zone.radius = config.Reactor.arriveRadius;
            zone.excludeLayers = ~arriveLayers.value;
        }

        private void OnEnable() => RadarRegistry.Register(transform, RadarContactType.Target, radarColor, Vector2.zero);

        private void OnDisable() => RadarRegistry.Unregister(transform);

        public void Place(Vector2 position) => transform.position = new Vector3(position.x, position.y, 0f);

        // Se exige que el centro de la nave esté dentro del círculo, no que lo roce. No filtra el estado de la partida:
        // lo hace el LevelManager.
        private void OnTriggerStay2D(Collider2D other)
        {
            if (!enabled || (arriveLayers.value & (1 << other.gameObject.layer)) == 0) return;
            Vector2 position = other.attachedRigidbody != null ? other.attachedRigidbody.position : (Vector2)other.transform.position;
            float radius = config.Reactor.arriveRadius;
            if ((position - (Vector2)transform.position).sqrMagnitude > radius * radius) return;
            Reached?.Invoke();
        }

        private void OnDrawGizmosSelected()
        {
            if (config == null) return;
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, config.Reactor.arriveRadius);
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, config.Reactor.openRadius);
        }
    }
}
