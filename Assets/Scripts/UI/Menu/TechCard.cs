using NavesShooter.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NavesShooter.UI.Menu
{
    public enum TechState { Available, Poor, Max, Locked, Unavailable }

    // Tarjeta del carrusel de tecnologías (.tech de css/ui.css): marco con dos esquinas cortadas, ícono o candado,
    // nombre, precio y una marca por nivel.
    public class TechCard : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private Button button;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform content;
        [SerializeField] private HoloPolygonGraphic frame;
        [SerializeField, Tooltip("Relleno verde que se apaga al comprar.")] private HoloPolygonGraphic flash;
        [SerializeField] private Image icon;
        [SerializeField] private Image padlock;
        [SerializeField] private TMP_Text title;
        [SerializeField] private CrystalLabel price;
        [SerializeField] private HoloPolygonGraphic[] pips;

        private const float Cut = 26f;
        private const float Stroke = 3f;
        private const float ShakeTime = 0.35f;
        private const float FlashTime = 0.9f;
        private static readonly Color Steel = new Color32(0x70, 0x92, 0xB2, 0xFF);
        private static readonly Color Green = new Color32(0x39, 0xFF, 0x88, 0xFF);
        private static readonly Color Slate = new Color32(0x3E, 0x4B, 0x5A, 0xFF);
        private static readonly Color Muted = new Color32(0x80, 0xA4, 0xC4, 0xFF);
        private static readonly Color White = new Color32(0xE8, 0xF2, 0xFA, 0xFF);
        private static readonly Color Orange = new Color32(0xE0, 0x92, 0x2F, 0xFF);
        private static readonly Color Top = new Color32(0x1E, 0x24, 0x2A, 0xFF);
        private static readonly Color Bottom = new Color32(0x08, 0x08, 0x0A, 0xFF);

        private Color stroke = Steel;
        private Vector2 size;
        private float shake = ShakeTime;
        private float glow = FlashTime;
        private float pressed = 1f;

        public Button Button => button;
        public CanvasGroup Group => group;
        public RectTransform Content => content;

        public void Show(UpgradeDefinition upgrade, TechState state, int level, int cap, string priceText)
        {
            bool locked = state == TechState.Locked;
            stroke = state == TechState.Max ? Green : locked || state == TechState.Unavailable ? Slate : Steel;
            icon.sprite = upgrade.icon;
            icon.enabled = !locked;
            padlock.enabled = locked;
            title.text = upgrade.displayName;
            title.color = locked || state == TechState.Unavailable ? Muted : White;

            bool buyable = state == TechState.Available || state == TechState.Poor;
            Color priceColor = state == TechState.Max ? Green : buyable ? Orange : Muted;
            priceColor.a = state == TechState.Poor ? UiMotion.Light(0.55f) : 1f;
            price.Label.color = priceColor;
            price.Show(priceText, buyable);

            for (int i = 0; i < pips.Length; i++)
            {
                pips[i].gameObject.SetActive(i < cap);
                // Columna pegada arriba a la derecha, el primer nivel abajo.
                pips[i].rectTransform.anchoredPosition = new Vector2(-14f, -16f - (cap - 1 - i) * 15f);
                bool on = i < level;
                Color color = on ? Green : Steel;
                color.a = locked ? UiMotion.Light(0.4f) : 1f;
                pips[i].Configure("M1,1H17V8H1Z", new Vector2(18f, 9f), color, color, on, color, 2f);
            }
            size = Vector2.zero; // el marco se redibuja en el próximo Update
        }

        public void Shake() => shake = 0f;
        public void Flash() => glow = 0f;

        public void OnPointerDown(PointerEventData eventData) => pressed = 0.96f;
        public void OnPointerUp(PointerEventData eventData) => pressed = 1f;

        private void OnDisable() => pressed = 1f;

        private void Update()
        {
            Rect rect = ((RectTransform)transform).rect;
            if (rect.size != size) Layout(rect.size);

            float scale = Mathf.MoveTowards(content.localScale.x, pressed, 0.4f * UiMotion.DeltaTime);
            content.localScale = new Vector3(scale, scale, 1f);

            if (shake < ShakeTime)
            {
                shake += UiMotion.DeltaTime;
                float x = Mathf.Clamp01(shake / ShakeTime);
                float offset = x < 0.2f ? -x / 0.2f : x < 0.4f ? Mathf.Lerp(-1f, 1f, (x - 0.2f) / 0.2f)
                    : x < 0.6f ? Mathf.Lerp(1f, -1f, (x - 0.4f) / 0.2f) : x < 0.8f ? Mathf.Lerp(-1f, 1f, (x - 0.6f) / 0.2f)
                    : 1f - (x - 0.8f) / 0.2f;
                padlock.rectTransform.anchoredPosition = new Vector2(offset * 0.09f * padlock.rectTransform.sizeDelta.x, padlock.rectTransform.anchoredPosition.y);
            }

            if (glow <= FlashTime) glow += UiMotion.DeltaTime;
            flash.canvasRenderer.SetAlpha(1f - UiMotion.EaseOut(glow / FlashTime));
        }

        // El marco y las medidas dependen del alto del carrusel (cqh en la maqueta).
        private void Layout(Vector2 area)
        {
            size = area;
            float w = area.x, h = area.y, e = Stroke * 0.5f;
            string path = string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "M{0},{4}H{1}V{2}L{3},{5}H{4}V{0}Z", Cut, w - e, h - Cut, w - Cut, e, h - e);
            frame.Configure(path, area, Top, Bottom, true, stroke, Stroke);
            flash.Configure(path, area, Green, Bottom, true, Green, Stroke);

            float cqh = h + 20f;
            float iconSide = 0.4f * cqh, nameSize = Mathf.Min(29f, 0.15f * cqh), priceSize = Mathf.Min(30f, 0.15f * cqh), gap = 0.015f * cqh;
            float total = iconSide + nameSize * 1.1f + priceSize * 1.1f + gap * 2f;
            float y = total * 0.5f;
            Place(icon.rectTransform, y - iconSide * 0.5f, new Vector2(iconSide, iconSide));
            Place(padlock.rectTransform, y - iconSide * 0.5f, new Vector2(iconSide, iconSide));
            y -= iconSide + gap;
            title.fontSize = nameSize;
            Place(title.rectTransform, y - nameSize * 0.55f, new Vector2(w, nameSize * 1.4f));
            y -= nameSize * 1.1f + gap;
            price.Label.fontSize = priceSize;
            Place((RectTransform)price.transform, y - priceSize * 0.55f, new Vector2(w, priceSize * 1.4f));
            price.Show(price.Label.text, price.GetComponentInChildren<Image>().enabled);
        }

        private static void Place(RectTransform rect, float y, Vector2 size)
        {
            rect.sizeDelta = size;
            rect.anchoredPosition = new Vector2(0f, y);
        }
    }
}
