using UnityEngine;

namespace NavesShooter.Enemies
{
    // Lo visual de una nave enemiga 3D, separado de la IA (EnemyShip): inclinación al girar, basculado de los motores
    // (opuestos al girar, los dos hacia abajo al frenar) y destello blanco al recibir daño (`_Glow` de NaveLit, con un
    // MaterialPropertyBlock que se quita al terminar). EnemyShip llama `ResetState` al salir del pool y `Flash` al recibir un impacto.
    [RequireComponent(typeof(EnemyShip))]
    public class EnemyVisual : MonoBehaviour
    {
        [Header("Partes")]
        [SerializeField, Tooltip("Hijo que se inclina; no afecta al collider.")] private Transform visual;
        [SerializeField, Tooltip("Motor que bascula (opcional).")] private Transform leftMotor;
        [SerializeField, Tooltip("Motor que bascula (opcional).")] private Transform rightMotor;
        [SerializeField, Tooltip("Mallas que destellan al recibir daño.")] private Renderer[] renderers = new Renderer[0];

        [Header("Inclinación")]
        [SerializeField, Range(0f, 80f)] private float maxBank = 41.4f;
        [SerializeField, Min(1f), Tooltip("Velocidad de giro (°/s) con la que la inclinación es completa.")]
        private float fullBankTurnRate = 75f;

        [Header("Motores")]
        [SerializeField, Range(0f, 90f)] private float motorTurnAngle = 30f;
        [SerializeField, Range(0f, 90f)] private float motorBrakeAngle = 55f;
        [SerializeField, Min(0.1f)] private float motorSmoothing = 8f;
        [SerializeField, Min(0.1f)] private float brakeSmoothing = 5f;

        [Header("Daño")]
        [SerializeField, Min(0.01f), Tooltip("Segundos que dura el destello.")] private float flashDuration = 0.25f;

        private static readonly int GlowId = Shader.PropertyToID("_Glow");

        private EnemyShip ship;
        private MaterialPropertyBlock block;
        private float brake;
        private float leftAngle;
        private float rightAngle;
        private float flashTime;

        private void Awake()
        {
            ship = GetComponent<EnemyShip>();
            block = new MaterialPropertyBlock();
        }

        // Al salir del pool: sin inclinación, motores rectos y sin destello.
        public void ResetState()
        {
            brake = 0f;
            leftAngle = 0f;
            rightAngle = 0f;
            flashTime = 0f;
            if (visual != null) visual.localRotation = Quaternion.identity;
            if (leftMotor != null) leftMotor.localRotation = Quaternion.identity;
            if (rightMotor != null) rightMotor.localRotation = Quaternion.identity;
            ClearGlow();
        }

        public void Flash()
        {
            flashTime = flashDuration;
            SetGlow(1f);
        }

        private void LateUpdate()
        {
            float bank = Mathf.Clamp(ship.TurnRate / fullBankTurnRate, -1f, 1f);
            if (visual != null) visual.localRotation = Quaternion.Euler(0f, maxBank * bank, 0f);

            float dt = Time.deltaTime;
            brake = Mathf.Lerp(brake, ship.IsBraking ? 1f : 0f, 1f - Mathf.Exp(-brakeSmoothing * dt));
            float follow = 1f - Mathf.Exp(-motorSmoothing * dt);
            leftAngle = Mathf.Lerp(leftAngle, motorTurnAngle * bank - motorBrakeAngle * brake, follow);
            rightAngle = Mathf.Lerp(rightAngle, -motorTurnAngle * bank - motorBrakeAngle * brake, follow);
            if (leftMotor != null) leftMotor.localRotation = Quaternion.Euler(leftAngle, 0f, 0f);
            if (rightMotor != null) rightMotor.localRotation = Quaternion.Euler(rightAngle, 0f, 0f);

            if (flashTime <= 0f) return;
            flashTime -= dt;
            if (flashTime > 0f) SetGlow(flashTime / flashDuration);
            else ClearGlow();
        }

        private void SetGlow(float glow)
        {
            block.SetFloat(GlowId, glow);
            foreach (Renderer part in renderers) part.SetPropertyBlock(block);
        }

        private void ClearGlow()
        {
            foreach (Renderer part in renderers) part.SetPropertyBlock(null);
        }
    }
}
