using NavesShooter.Asteroids;
using NavesShooter.Core;
using NavesShooter.Enemies;
using TMPro;
using UnityEngine;

namespace NavesShooter.UI
{
    // Puntaje de la partida: suma los puntos de cada cometa chico destruido (GameConfig, sección Asteroids) (los grandes son indestructibles) y los
    // puntos de cada nave enemiga destruida (EnemyDestroyed.Points).
    // Solo cuenta en Playing: un proyectil que siga en vuelo tras la muerte no suma. Vuelve a 0 al reiniciar.
    public class ScoreCounter : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;
        [SerializeField] private TMP_Text label;

        [SerializeField, Tooltip("Puntos por cometa chico (sección Asteroids).")] private GameConfig config;

        [SerializeField, Tooltip("Para anotar en el ranking en qué planeta se jugó.")] private LevelManager levelManager;

        public int Score { get; private set; }

        private void Start() => Refresh();

        private void OnEnable()
        {
            Asteroid.Destroyed += OnAsteroidDestroyed;
            EnemyShip.Destroyed += OnEnemyDestroyed;
            if (gameManager != null)
            {
                gameManager.Restarted += ResetScore;
                gameManager.StateChanged += OnStateChanged;
            }
        }

        private void OnDisable()
        {
            Asteroid.Destroyed -= OnAsteroidDestroyed;
            EnemyShip.Destroyed -= OnEnemyDestroyed;
            if (gameManager != null)
            {
                gameManager.Restarted -= ResetScore;
                gameManager.StateChanged -= OnStateChanged;
            }
        }

        // El intento termina al morir o al acoplarse (Jumping).
        private void OnStateChanged(GameState state)
        {
            if (levelManager != null && (state == GameState.GameOver || state == GameState.Jumping))
                PlayerProgress.RecordRun(levelManager.LevelIndex, levelManager.Cycle, Score);
        }

        private void OnAsteroidDestroyed(AsteroidDestroyed destroyed) => Add(config != null ? config.Asteroids.points : 0);

        private void OnEnemyDestroyed(EnemyDestroyed destroyed) => Add(destroyed.Points);

        private void Add(int amount)
        {
            if (gameManager != null && gameManager.State != GameState.Playing) return;
            Score += amount;
            Refresh();
        }

        private void ResetScore()
        {
            Score = 0;
            Refresh();
        }

        private void Refresh()
        {
            if (label == null) return;
            // Miles separados con espacio fino, sin armar strings.
            if (Score < 1000) label.SetText("{0}", Score);
            else if (Score < 1000000) label.SetText("{0}<space=0.22em>{1:000}", (float)(Score / 1000), (float)(Score % 1000));
            else label.SetText("{0}<space=0.22em>{1:000}<space=0.22em>{2:000}", (float)(Score / 1000000), (float)(Score / 1000 % 1000), (float)(Score % 1000));
        }
    }
}
