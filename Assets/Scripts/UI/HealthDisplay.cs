using NavesShooter.Core;
using UnityEngine;
using UnityEngine.UI;

namespace NavesShooter.UI
{
    // Vidas del jugador en el HUD: un corazón por punto de Health. Los puntos perdidos cambian al sprite apagado.
    // Se actualiza con Health.Changed.
    public class HealthDisplay : MonoBehaviour
    {
        [SerializeField] private Health health;
        [SerializeField, Tooltip("Un ícono por punto de vida, de izquierda a derecha.")] private Image[] icons;
        [SerializeField] private Sprite fullSprite;
        [SerializeField] private Sprite lostSprite;

        // En Start y no en OnEnable: el Awake de Health (que llena la vida) ya corrió.
        private void Start() => Refresh();

        private void OnEnable()
        {
            if (health != null) health.Changed += OnChanged;
        }

        private void OnDisable()
        {
            if (health != null) health.Changed -= OnChanged;
        }

        private void OnChanged(Health _) => Refresh();

        private void Refresh()
        {
            if (health == null || icons == null) return;
            int current = health.Current;
            for (int i = 0; i < icons.Length; i++)
                if (icons[i] != null) icons[i].sprite = i < current ? fullSprite : lostSprite;
        }
    }
}
