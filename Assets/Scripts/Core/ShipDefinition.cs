using System;
using UnityEngine;

namespace NavesShooter.Core
{
    // Nave elegible. Sin `menuPrefab` está "en construcción" y no se puede elegir.
    [CreateAssetMenu(menuName = "NavesShooter/Ship Definition", fileName = "Ship_")]
    public class ShipDefinition : ScriptableObject
    {
        [Serializable]
        public struct UpgradeCap
        {
            public UpgradeDefinition upgrade;
            [Min(0)] public int maxLevel;
        }

        public string id;
        public string displayName;
        public string role;
        public GameObject menuPrefab;

        [Header("Valores de fábrica, sobre 10")]
        public float speed;
        public float armor;
        public float attack;

        public UpgradeCap[] caps = Array.Empty<UpgradeCap>();

        // Nivel máximo de `upgrade` en esta nave.
        public int Cap(UpgradeDefinition upgrade)
        {
            foreach (UpgradeCap cap in caps)
                if (cap.upgrade == upgrade) return cap.maxLevel;
            return 0;
        }

        // Nivel comprado, con el tope de la nave.
        public int Level(UpgradeDefinition upgrade) => Mathf.Min(Cap(upgrade), PlayerProgress.UpgradeLevel(id, upgrade.id));
    }
}
