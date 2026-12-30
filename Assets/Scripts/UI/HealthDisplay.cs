using NavesShooter.Core;
using UnityEngine;
using UnityEngine.UI;

namespace NavesShooter.UI
{
    // Vidas del jugador en el HUD: un corazón por punto de Health. Los puntos perdidos cambian al sprite apagado.
    // Se actualiza con Health.Changed. Con más vida que corazones en la escena (mejora de blindaje) copia el primero; la
    // fila queda alineada a la derecha y, si no entra en el ancho propio, se achica.
    public class HealthDisplay : MonoBehaviour
    {
        [SerializeField] private Health health;
        [SerializeField, Tooltip("Corazones de la escena, de izquierda a derecha (al menos dos: marcan tamaño y paso).")] private Image[] icons;
        [SerializeField] private Sprite fullSprite;
        [SerializeField] private Sprite lostSprite;

        // En Start y no en OnEnable: el Awake de Health (que llena la vida) ya corrió.
        private void Start()
        {
            Build();
            Refresh();
        }

        private void Build()
        {
            if (health == null || icons == null || icons.Length < 2) return;
            Vector2 size = icons[0].rectTransform.sizeDelta;
            float step = icons[1].rectTransform.anchoredPosition.x - icons[0].rectTransform.anchoredPosition.x;
            float width = ((RectTransform)transform).rect.width;

            int count = Mathf.Max(health.Max, icons.Length);
            int authored = icons.Length;
            System.Array.Resize(ref icons, count);
            for (int i = authored; i < count; i++)
            {
                icons[i] = Instantiate(icons[0], transform);
                icons[i].name = "Life_" + i;
            }

            // El último corazón llega al borde derecho; con `count` corazones la fila ocupa (count - 1) pasos más uno.
            float scale = Mathf.Min(1f, width / ((count - 1) * step + size.x));
            for (int i = 0; i < count; i++)
            {
                RectTransform rect = icons[i].rectTransform;
                rect.sizeDelta = size * scale;
                rect.anchoredPosition = new Vector2(width - (size.x * 0.5f + (count - 1 - i) * step) * scale,
                    rect.anchoredPosition.y);
                icons[i].enabled = i < health.Max;
            }
        }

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
