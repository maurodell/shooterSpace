using NavesShooter.Core;
using UnityEngine;
using UnityEngine.UI;

namespace NavesShooter.UI.Menu
{
    // Une los HUB: START sale a la partida y, al borrar el progreso, se vuelve a dibujar lo que depende de él.
    // El botón START es provisorio hasta la fase 4 del plan.
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] private MissionMap missionMap;
        [SerializeField] private Button startButton;
        [SerializeField] private MenuIntro intro;

        private void Awake() => startButton.onClick.AddListener(() => intro.Launch(SceneFlow.LoadGame));

        public void Refresh() => missionMap.Refresh();
    }
}
