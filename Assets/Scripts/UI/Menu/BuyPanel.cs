using System;
using NavesShooter.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NavesShooter.UI.Menu
{
    // Compra de un nivel de un componente: efecto, precio y, si no alcanza, cuánto falta.
    public class BuyPanel : MonoBehaviour
    {
        [SerializeField] private HoloPopup popup;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text effect;
        [SerializeField] private Button cancelButton;
        [SerializeField] private Button buyButton;
        [SerializeField] private CanvasGroup buyGroup;
        [SerializeField] private CrystalLabel buyLabel;

        private static readonly string[] Roman = { "0", "I", "II", "III", "IV", "V" };

        private Action buy;

        private void Awake()
        {
            cancelButton.onClick.AddListener(popup.Close);
            buyButton.onClick.AddListener(Buy);
        }

        public void Open(UpgradeDefinition upgrade, int level, int cost, int minerals, Action onBuy)
        {
            if (HoloPopup.AnyOpen) return;
            buy = onBuy;
            popup.Open();
            icon.sprite = upgrade.icon;
            title.text = upgrade.displayName;
            levelText.text = level > 0 ? "NIVEL " + Numeral(level) + " › " + Numeral(level + 1) : "NIVEL " + Numeral(1);
            effect.text = upgrade.effect;
            int missing = cost - minerals;
            buyButton.interactable = missing <= 0;
            buyGroup.alpha = missing > 0 ? UiMotion.Light(0.5f) : 1f;
            buyLabel.Show(missing > 0 ? "FALTAN " + missing : "COMPRAR " + cost, true);
        }

        private static string Numeral(int level) => level < Roman.Length ? Roman[level] : level.ToString();

        // Un solo pedido por apertura: el segundo toque de un doble toque no compra.
        private void Buy()
        {
            Action action = buy;
            buy = null;
            if (action == null) return;
            action();
            popup.Close();
        }
    }
}
