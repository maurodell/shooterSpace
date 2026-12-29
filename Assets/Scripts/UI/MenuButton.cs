using NavesShooter.Core;
using UnityEngine;
using UnityEngine.UI;

namespace NavesShooter.UI
{
    // Botón MENÚ dentro de un panel de la partida (pausa, game over). Con `appearDelay` recién aparece y responde
    // pasado ese tiempo desde que se abre el panel, para no salir sin querer. Tiempo sin escalar.
    [RequireComponent(typeof(Button), typeof(CanvasGroup))]
    public class MenuButton : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float appearDelay;

        private Button button;
        private CanvasGroup group;
        private float shownAt;

        private void Awake()
        {
            button = GetComponent<Button>();
            group = GetComponent<CanvasGroup>();
            button.onClick.AddListener(SceneFlow.LoadMenu);
        }

        private void OnEnable()
        {
            shownAt = Time.unscaledTime;
            Refresh();
        }

        private void Update() => Refresh();

        private void Refresh()
        {
            bool ready = Time.unscaledTime - shownAt >= appearDelay;
            group.alpha = ready ? 1f : 0f;
            group.interactable = ready;
        }
    }
}
