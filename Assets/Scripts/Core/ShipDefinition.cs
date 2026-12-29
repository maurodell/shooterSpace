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
    }
}
