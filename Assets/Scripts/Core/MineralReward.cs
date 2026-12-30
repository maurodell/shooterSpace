using UnityEngine;

namespace NavesShooter.Core
{
    // Minerales por completar un nivel (GameConfig, sección Economy): premio fijo más un extra por enemigo y por cometa
    // chico destruidos, multiplicado si era el planeta de la misión temporal. Se cobra al acoplarse, junto con el avance
    // del planeta; morir no da nada. El resumen muestra `Last`.
    public class MineralReward : MonoBehaviour
    {
        [SerializeField] private LevelManager levelManager;
        [SerializeField] private LevelStats stats;
        [SerializeField] private GameConfig config;
        [SerializeField, Tooltip("Para saber cuántos planetas son jugables (misión temporal).")] private MenuCatalog catalog;

        public int Last { get; private set; }
        public bool LastTimedBonus { get; private set; }

        private void OnEnable()
        {
            if (levelManager != null) levelManager.Completing += Award;
        }

        private void OnDisable()
        {
            if (levelManager != null) levelManager.Completing -= Award;
        }

        // Antes de que se registre el planeta: al registrarlo cambia a cuál apunta la misión temporal.
        private void Award()
        {
            Last = 0;
            LastTimedBonus = false;
            if (stats == null || config == null || catalog == null) return;

            GameConfig.EconomySettings economy = config.Economy;
            int amount = economy.levelReward + economy.perEnemy * stats.EnemiesDestroyed
                + economy.perSmallComet * stats.SmallCometsDestroyed;

            long now = TimedMission.Now;
            if (levelManager.LevelIndex == TimedMission.Target(now, catalog.PlayableCount())
                && PlayerProgress.TryClaimTimedWindow(TimedMission.Window(now)))
            {
                amount *= economy.timedMultiplier;
                LastTimedBonus = true;
            }

            Last = amount;
            PlayerProgress.AddMinerals(amount);
        }
    }
}
