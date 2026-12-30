using NavesShooter.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NavesShooter.UI.Menu
{
    // Panel de la misión temporal (reglas en TimedMission): cuenta regresiva y planeta de la ventana.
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

        private const string Clock = "<mspace=0.62em>{0:00}</mspace>:<mspace=0.62em>{1:00}</mspace>:<mspace=0.62em>{2:00}</mspace>";

        private int shownSecond = -1;
        private int target = -1;
        private bool shownClaimed;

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
            long now = TimedMission.Now;
            int elapsed = (int)(now % TimedMission.WindowSeconds);
            ring.Show(elapsed * 60 / TimedMission.WindowSeconds, Mathf.PingPong(Time.unscaledTime, 1f));
            if (elapsed == shownSecond) return;
            shownSecond = elapsed;
            SetClock(left, TimedMission.WindowSeconds - elapsed);
            SetClock(elapsedLabel, elapsed);
            ShowTarget(TimedMission.Target(now, catalog.PlayableCount()), PlayerProgress.TimedClaimed(TimedMission.Window(now)));
        }

        private static void SetClock(TMP_Text text, int seconds) =>
            text.SetText(Clock, seconds / 3600, seconds % 3600 / 60, seconds % 60);

        private void ShowTarget(int planet, bool claimed)
        {
            if (planet == target && claimed == shownClaimed) return;
            target = planet;
            shownClaimed = claimed;
            string name = catalog.planets[planet].displayName;
            bool chosen = PlayerProgress.Planet == planet;
            planetName.text = name;
            chooseLabel.text = claimed ? "×2 YA COBRADO" : chosen ? name + " YA ES TU MISIÓN" : "ELEGIR " + name;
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
