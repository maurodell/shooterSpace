using System;
using NavesShooter.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NavesShooter.UI.Menu
{
    // Misión temporal: ventanas fijas de 4 h en hora UTC (la misma cuenta para todos, sin servidor). Cada ventana
    // apunta a un planeta que se pueda jugar.
    public class TimedMissionPanel : MonoBehaviour
    {
        [SerializeField] private MenuCatalog catalog;
        [SerializeField] private MainMenuController menu;
        [SerializeField] private HoloPopup popup;
        [SerializeField] private Button openButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text left;
        [SerializeField] private TMP_Text elapsedLabel;
        [SerializeField] private TMP_Text planetName;
        [SerializeField] private TimedRingGraphic ring;
        [SerializeField] private Button chooseButton;
        [SerializeField] private CanvasGroup chooseGroup;
        [SerializeField] private TMP_Text chooseLabel;

        private const int Window = 4 * 3600;
        private const string Clock = "<mspace=0.62em>{0:00}</mspace>:<mspace=0.62em>{1:00}</mspace>:<mspace=0.62em>{2:00}</mspace>";

        private int shownSecond = -1;
        private int target = -1;

        private void Awake()
        {
            openButton.onClick.AddListener(Open);
            closeButton.onClick.AddListener(popup.Close);
            chooseButton.onClick.AddListener(Choose);
        }

        private void Open()
        {
            if (HoloPopup.AnyOpen) return;
            shownSecond = target = -1;
            popup.Open();
            Tick();
        }

        private void Update()
        {
            if (popup.isActiveAndEnabled) Tick();
        }

        private void Tick()
        {
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            int elapsed = (int)(now % Window);
            ring.Show(elapsed * 60 / Window, Mathf.PingPong(Time.unscaledTime, 1f));
            if (elapsed == shownSecond) return;
            shownSecond = elapsed;
            SetClock(left, Window - elapsed);
            SetClock(elapsedLabel, elapsed);
            ShowTarget((int)(now / Window % Unlocked()));
        }

        private static void SetClock(TMP_Text text, int seconds) =>
            text.SetText(Clock, seconds / 3600, seconds % 3600 / 60, seconds % 60);

        private int Unlocked()
        {
            int playable = 0;
            foreach (PlanetDefinition planet in catalog.planets)
                if (planet.level != null) playable++;
            return Mathf.Max(1, Mathf.Min(PlayerProgress.Completed + 1, playable));
        }

        private void ShowTarget(int planet)
        {
            if (planet == target) return;
            target = planet;
            string name = catalog.planets[planet].displayName;
            bool chosen = PlayerProgress.Planet == planet;
            planetName.text = name;
            chooseLabel.text = chosen ? name + " YA ES TU MISIÓN" : "ELEGIR " + name;
            chooseButton.interactable = !chosen;
            chooseGroup.alpha = chosen ? UiMotion.Light(0.55f) : 1f;
        }

        private void Choose()
        {
            if (target < 0) return;
            PlayerProgress.SelectPlanet(target);
            menu.Refresh();
            popup.Close();
        }
    }
}
