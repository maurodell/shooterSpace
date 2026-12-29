using NavesShooter.Core;
using UnityEngine;

namespace NavesShooter.UI.Menu
{
    // Une los HUB: START sale a la partida y, al cambiar el progreso o la misión, se vuelve a dibujar lo que depende
    // de eso.
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] private MissionMap missionMap;
        [SerializeField] private StartButton startButton;
        [SerializeField] private MenuIntro intro;
        [SerializeField] private BaseHub baseHub;

        private void Awake() => startButton.Button.onClick.AddListener(Launch);

        public void Refresh()
        {
            missionMap.Refresh();
            baseHub.Refresh();
        }

        // La partida se carga mientras se cierran los HUB y se activa con la pantalla en negro.
        private void Launch()
        {
            if (intro.Launching || HoloPopup.AnyOpen) return;
            startButton.SetLaunching();
            AsyncOperation load = SceneFlow.PreloadGame();
            intro.Launch(() => load.allowSceneActivation = true);
        }
    }
}
