using NavesShooter.Asteroids;
using NavesShooter.Enemies;
using UnityEngine;

namespace NavesShooter.Core
{
    // Estadísticas del intento actual del nivel, para el resumen: tiempo jugado (solo en Playing, con tiempo escalado:
    // la pausa no cuenta) y naves enemigas y cometas chicos destruidos (solo en Playing: lo que explota al acoplarse no cuenta).
    // Vuelven a 0 al reiniciar (muerte o nivel siguiente).
    public class LevelStats : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;

        public float Elapsed { get; private set; }
        public int EnemiesDestroyed { get; private set; }
        public int SmallCometsDestroyed { get; private set; }

        private void OnEnable()
        {
            EnemyShip.Destroyed += OnEnemyDestroyed;
            Asteroid.Destroyed += OnAsteroidDestroyed;
            if (gameManager != null) gameManager.Restarted += ResetStats;
        }

        private void OnDisable()
        {
            EnemyShip.Destroyed -= OnEnemyDestroyed;
            Asteroid.Destroyed -= OnAsteroidDestroyed;
            if (gameManager != null) gameManager.Restarted -= ResetStats;
        }

        private void Update()
        {
            if (gameManager == null || gameManager.State == GameState.Playing) Elapsed += Time.deltaTime;
        }

        private void OnEnemyDestroyed(EnemyDestroyed destroyed)
        {
            if (gameManager == null || gameManager.State == GameState.Playing) EnemiesDestroyed++;
        }

        private void OnAsteroidDestroyed(AsteroidDestroyed destroyed)
        {
            if (gameManager == null || gameManager.State == GameState.Playing) SmallCometsDestroyed++;
        }

        private void ResetStats()
        {
            Elapsed = 0f;
            EnemiesDestroyed = 0;
            SmallCometsDestroyed = 0;
        }
    }
}
