using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NavesShooter.UI.Menu
{
    // Texto con el cristal de minerales pegado (antes o después del texto); el conjunto queda centrado o alineado a
    // la derecha del rect. El cristal y el texto son hijos anclados en el mismo borde que la alineación.
    public class CrystalLabel : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        [SerializeField] private Image crystal;
        [SerializeField] private bool alignRight;

        private const float Gap = 0.3f;        // en tamaños de fuente
        private const float CrystalWidth = 0.62f;

        public TMP_Text Label => label;

        public void Show(string text, bool withCrystal, bool crystalAfter = false)
        {
            label.text = text;
            crystal.enabled = withCrystal;
            float size = label.fontSize;
            float textWidth = label.GetPreferredValues(text).x;
            float iconWidth = withCrystal ? size * CrystalWidth : 0f;
            float gap = withCrystal ? size * Gap : 0f;
            float total = textWidth + iconWidth + gap;
            float left = alignRight ? -total : -total * 0.5f;
            var anchor = new Vector2(alignRight ? 1f : 0.5f, 0.5f);

            RectTransform icon = crystal.rectTransform;
            icon.anchorMin = icon.anchorMax = anchor;
            icon.sizeDelta = new Vector2(iconWidth, size);
            icon.anchoredPosition = new Vector2(left + (crystalAfter ? textWidth + gap : 0f) + iconWidth * 0.5f, 0f);

            RectTransform rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.sizeDelta = new Vector2(textWidth + 4f, size * 1.4f);
            rect.anchoredPosition = new Vector2(left + (crystalAfter ? 0f : iconWidth + gap) + textWidth * 0.5f, 0f);
        }
    }
}
