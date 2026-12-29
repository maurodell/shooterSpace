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
    }
}
