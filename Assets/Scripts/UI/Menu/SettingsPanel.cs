using NavesShooter.Core;
using UnityEngine;
using UnityEngine.UI;

namespace NavesShooter.UI.Menu
{
    // Ajustes: vibración, joystick y borrar progreso, con la confirmación en el mismo panel.
    public class SettingsPanel : MonoBehaviour
    {
        [SerializeField] private HoloPopup popup;
        [SerializeField] private MainMenuController menu;
        [SerializeField] private Button openButton;
        [SerializeField, Tooltip("Engranaje del botón: gira un diente por toque.")] private RectTransform gear;
        [SerializeField] private Button closeButton;
        [SerializeField] private GameObject mainView;
        [SerializeField] private GameObject confirmView;

        [Header("Vibración")]
        [SerializeField] private Button vibrationSwitch;
        [SerializeField] private Graphic vibrationFrame;
        [SerializeField] private Image vibrationBack;
        [SerializeField] private Image vibrationKnob;

        [Header("Joystick (fijo, flotante)")]
        [SerializeField] private Button[] joystickButtons;
        [SerializeField] private Graphic[] joystickFrames;
        [SerializeField] private Image[] joystickBacks;
        [SerializeField] private Graphic[] joystickLabels;

        [Header("Borrar progreso")]
        [SerializeField] private Button wipeButton;
        [SerializeField] private Button cancelButton;
        [SerializeField] private Button confirmButton;

        private const float KnobOff = 10f;
        private const float KnobOn = 96f;
        private static readonly Color Ice = new Color32(0xC4, 0xD6, 0xE4, 0xFF);
        private static readonly Color Steel = new Color32(0x70, 0x92, 0xB2, 0xFF);
        private static readonly Color Orange = new Color32(0xE0, 0x92, 0x2F, 0xFF);
        private static readonly Color Green = new Color32(0x39, 0xFF, 0x88, 0xFF);
        private static readonly Color Slate = new Color32(0x3E, 0x4B, 0x5A, 0xFF);

        private float gearAngle;

        private void Awake()
        {
            openButton.onClick.AddListener(Open);
            closeButton.onClick.AddListener(popup.Close);
            vibrationSwitch.onClick.AddListener(ToggleVibration);
            for (int i = 0; i < joystickButtons.Length; i++)
            {
                bool floating = i == 1;
                joystickButtons[i].onClick.AddListener(() =>
                {
                    GameSettings.FloatingJoystick = floating;
                    Refresh();
                });
            }
            wipeButton.onClick.AddListener(() => ShowConfirm(true));
            cancelButton.onClick.AddListener(() => ShowConfirm(false));
            confirmButton.onClick.AddListener(Wipe);
            popup.Back = () =>
            {
                if (!confirmView.activeSelf) return false;
                ShowConfirm(false);
                return true;
            };
        }

        private void Update()
        {
            float z = Mathf.MoveTowardsAngle(gear.localEulerAngles.z, gearAngle, 112f * UiMotion.DeltaTime);
            gear.localEulerAngles = new Vector3(0f, 0f, z);
            if (!popup.isActiveAndEnabled) return;
            RectTransform knob = vibrationKnob.rectTransform;
            float x = Mathf.MoveTowards(knob.anchoredPosition.x, GameSettings.Vibration ? KnobOn : KnobOff, 570f * UiMotion.DeltaTime);
            knob.anchoredPosition = new Vector2(x, knob.anchoredPosition.y);
        }

        private void Open()
        {
            if (HoloPopup.AnyOpen) return;
            gearAngle -= 45f;
            ShowConfirm(false);
            Refresh();
            RectTransform knob = vibrationKnob.rectTransform;
            knob.anchoredPosition = new Vector2(GameSettings.Vibration ? KnobOn : KnobOff, knob.anchoredPosition.y);
            popup.Open();
        }

        private void ShowConfirm(bool show)
        {
            mainView.SetActive(!show);
            confirmView.SetActive(show);
        }

        private void ToggleVibration()
        {
            GameSettings.Vibration = !GameSettings.Vibration;
            Refresh();
            Haptics.Vibrate(40);
        }

        private void Wipe()
        {
            PlayerProgress.Clear();
            menu.Refresh();
            popup.Close();
        }

        private void Refresh()
        {
            bool vibration = GameSettings.Vibration;
            vibrationFrame.color = vibration ? Green : Steel;
            vibrationBack.color = WithAlpha(vibration ? Green : Slate, vibration ? 0.12f : 0.25f);
            vibrationKnob.color = vibration ? Green : Steel;

            int selected = GameSettings.FloatingJoystick ? 1 : 0;
            for (int i = 0; i < joystickButtons.Length; i++)
            {
                bool on = i == selected;
                joystickFrames[i].color = on ? Orange : Steel;
                joystickBacks[i].color = WithAlpha(on ? Orange : Slate, on ? 0.16f : 0.25f);
                joystickLabels[i].color = on ? Orange : Ice;
            }
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = UiMotion.Light(alpha);
            return color;
        }
    }
}
