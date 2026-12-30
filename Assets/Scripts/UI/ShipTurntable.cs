using UnityEngine;

namespace NavesShooter.UI
{
    /// <summary>Hace girar sola la nave en exhibición (menú). Usa tiempo sin escalar.</summary>
    public class ShipTurntable : MonoBehaviour
    {
        [SerializeField] private float degreesPerSecond = 25f;

        private void Update()
        {
            transform.Rotate(0f, degreesPerSecond * Time.unscaledDeltaTime, 0f, Space.Self);
        }
    }
}
