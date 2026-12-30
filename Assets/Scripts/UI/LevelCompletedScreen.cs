using System.Text;
using NavesShooter.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NavesShooter.UI
{
    // Resumen del nivel: en LevelCompleted (después del salto) muestra `panel` con el número de nivel, el puntaje, los
    // enemigos eliminados y el tiempo, con los botones SIGUIENTE (LevelManager.AdvanceLevel) y BASE (volver al menú).
    // El panel cubre toda la pantalla y queda encima de los controles táctiles. Los botones aparecen recién pasado
    // `inputDelay`, con tiempo sin escalar: el juego está congelado.
    public class LevelCompletedScreen : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;
        [SerializeField] private LevelManager levelManager;
        [SerializeField] private ScoreCounter score;
        [SerializeField] private LevelStats stats;
        [SerializeField] private MineralReward reward;
        [SerializeField, Tooltip("Raíz del resumen y del área de toque. Se activa solo en LevelCompleted.")]
        private GameObject panel;
        [SerializeField, Tooltip("\"NIVEL n COMPLETADO\".")] private TMP_Text title;
        [SerializeField, Tooltip("Puntaje, enemigos eliminados y tiempo.")] private TMP_Text statsLabel;
        [SerializeField, Tooltip("Grupo de los botones: aparece pasado `inputDelay`.")] private CanvasGroup actions;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button menuButton;
        [SerializeField, Min(0f), Tooltip("Segundos después de mostrar el resumen hasta que aparecen los botones.")]
        private float inputDelay = 1f;

        private readonly StringBuilder text = new StringBuilder(128);
        private float shownAt;

        private void Awake()
        {
            if (panel != null) panel.SetActive(false);
            if (nextButton != null) nextButton.onClick.AddListener(Next);
            if (menuButton != null) menuButton.onClick.AddListener(SceneFlow.LoadMenu);
        }

        private void OnEnable()
        {
            if (gameManager != null) gameManager.StateChanged += OnStateChanged;
        }

        private void OnDisable()
        {
            if (gameManager != null) gameManager.StateChanged -= OnStateChanged;
        }

        private void Update()
        {
            if (panel == null || !panel.activeSelf) return;
            ShowActions(Time.unscaledTime - shownAt >= inputDelay);
        }

        private void ShowActions(bool show)
        {
            if (actions == null) return;
            actions.alpha = show ? 1f : 0f;
            actions.interactable = show;
        }

        private void OnStateChanged(GameState state)
        {
            bool completed = state == GameState.LevelCompleted;
            if (completed)
            {
                shownAt = Time.unscaledTime;
                Fill();
                ShowActions(false);
            }
            if (panel != null) panel.SetActive(completed);
        }

        private void Fill()
        {
            if (title != null && levelManager != null) title.SetText("NIVEL {0} COMPLETADO", levelManager.LevelNumber);
            if (statsLabel == null) return;

            int seconds = stats != null ? Mathf.FloorToInt(stats.Elapsed) : 0;
            text.Clear();
            text.Append("PUNTAJE\n<size=160%><color=#FFFFFF>").Append(score != null ? score.Score : 0).Append("</color></size>\n\n");
            text.Append("ENEMIGOS ELIMINADOS\n<size=160%><color=#FFFFFF>").Append(stats != null ? stats.EnemiesDestroyed : 0).Append("</color></size>\n\n");
            text.Append("TIEMPO\n<size=160%><color=#FFFFFF>").Append(seconds / 60).Append(':').Append((seconds % 60).ToString("00")).Append("</color></size>");
            if (reward != null && reward.Last > 0)
            {
                text.Append("\n\nMINERALES\n<size=160%><color=#FFC84A>+").Append(reward.Last).Append("</color></size>");
                if (reward.LastTimedBonus) text.Append("\n<color=#FFC84A>×2 MISIÓN TEMPORAL</color>");
            }
            statsLabel.SetText(text);
        }

        private void Next()
        {
            if (gameManager == null || gameManager.State != GameState.LevelCompleted) return;
            if (levelManager != null) levelManager.AdvanceLevel();
            else gameManager.Restart();
        }
    }
}
