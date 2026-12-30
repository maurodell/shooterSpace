using NavesShooter.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NavesShooter.UI.Menu
{
    // Ranking: las mejores partidas guardadas en el teléfono y, abajo, la última.
    public class RankingPanel : MonoBehaviour
    {
        [SerializeField] private MenuCatalog catalog;
        [SerializeField] private HoloPopup popup;
        [SerializeField] private Button openButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text[] positions;
        [SerializeField] private TMP_Text[] names;
        [SerializeField] private TMP_Text[] scores;
        [SerializeField, Tooltip("Fila de la última partida; se oculta si no hay ninguna.")] private GameObject lastRow;
        [SerializeField] private TMP_Text lastName;
        [SerializeField] private TMP_Text lastScore;

        private void Awake()
        {
            openButton.onClick.AddListener(Open);
            closeButton.onClick.AddListener(popup.Close);
        }

        private void Open()
        {
            if (HoloPopup.AnyOpen) return;
            Fill();
            popup.Open();
        }

        private void Fill()
        {
            var best = PlayerProgress.BestRuns;
            for (int i = 0; i < names.Length; i++)
            {
                bool used = i < best.Count;
                positions[i].SetText("{0}", i + 1);
                names[i].text = used ? Name(best[i]) : i == 0 ? "SIN PARTIDAS" : "-";
                scores[i].text = used ? Score(best[i].score) : "";
            }
            var last = PlayerProgress.LastRun;
            lastRow.SetActive(last.score > 0);
            if (last.score <= 0) return;
            lastName.text = Name(last);
            lastScore.text = Score(last.score);
        }

        private string Name(PlayerProgress.Run run)
        {
            int planet = Mathf.Clamp(run.planet, 0, catalog.planets.Length - 1);
            string name = catalog.planets[planet].displayName;
            return run.cycle > 0 ? name + " <color=#80A4C4>S" + (run.cycle + 1) + "</color>" : name;
        }

        private static string Score(int score) => score.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', '.');
    }
}
