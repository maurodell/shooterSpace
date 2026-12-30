using System;
using UnityEngine;

namespace NavesShooter.Core
{
    // Todo lo elegible del menú. Los planetas jugables (con nivel) van primero, en el orden en que se desbloquean.
    [CreateAssetMenu(menuName = "NavesShooter/Menu Catalog", fileName = "MenuCatalog")]
    public class MenuCatalog : ScriptableObject
    {
        public PlanetDefinition[] planets = Array.Empty<PlanetDefinition>();
        public ShipDefinition[] ships = Array.Empty<ShipDefinition>();
        public UpgradeDefinition[] upgrades = Array.Empty<UpgradeDefinition>();

        // Planetas con nivel.
        public int PlayableCount()
        {
            int count = 0;
            foreach (PlanetDefinition planet in planets)
                if (planet.level != null) count++;
            return count;
        }

        // La nave elegida o, si no hay, la primera con modelo.
        public int SelectedShipIndex()
        {
            for (int i = 0; i < ships.Length; i++)
                if (ships[i].id == PlayerProgress.Ship && ships[i].menuPrefab != null) return i;
            for (int i = 0; i < ships.Length; i++)
                if (ships[i].menuPrefab != null) return i;
            return 0;
        }

        public ShipDefinition SelectedShip() => ships.Length > 0 ? ships[SelectedShipIndex()] : null;
    }
}
