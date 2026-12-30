using UnityEngine;

namespace NavesShooter.Core
{
    // Efecto de las mejoras compradas para la nave elegida, sobre los valores de GameConfig / AmmoConfig (que nunca se
    // modifican): cada sistema de la nave multiplica o suma lo que lee de acá. Con todo en nivel 0 es neutro. Los niveles
    // se leen una vez, la primera vez que se piden: durante la partida no se puede comprar. Va en PlayerShip.
    public class ShipStats : MonoBehaviour
    {
        [SerializeField] private MenuCatalog catalog;

        // Ids de los UpgradeDefinition.
        private const string Motor = "motor";
        private const string Cannon = "canon";
        private const string Magazine = "cargador";
        private const string Armor = "blindaje";
        private const string Magnet = "iman";
        private const string Shield = "escudo";
        private const string Recycler = "reciclador";

        private bool loaded;
        private float speed, fireRate, ammo, health, magnet, protection, regen;

        public float SpeedScale { get { Load(); return 1f + speed; } }
        public float FireRateScale { get { Load(); return 1f + fireRate; } }
        public int BonusAmmo { get { Load(); return Mathf.RoundToInt(ammo); } }
        public int BonusHealth { get { Load(); return Mathf.RoundToInt(health); } }
        public float MagnetScale { get { Load(); return 1f + magnet; } }
        public float BonusProtection { get { Load(); return protection; } }
        public float RegenScale { get { Load(); return 1f + regen; } }

        private void Load()
        {
            if (loaded) return;
            loaded = true;
            ShipDefinition ship = catalog != null ? catalog.SelectedShip() : null;
            if (ship == null)
            {
                Debug.LogError($"{nameof(ShipStats)}: falta asignar el MenuCatalog.", this);
                return;
            }
            speed = Bonus(ship, Motor);
            fireRate = Bonus(ship, Cannon);
            ammo = Bonus(ship, Magazine);
            health = Bonus(ship, Armor);
            magnet = Bonus(ship, Magnet);
            protection = Bonus(ship, Shield);
            regen = Bonus(ship, Recycler);
        }

        // Nivel comprado (con el tope de la nave) × lo que suma cada uno.
        private float Bonus(ShipDefinition ship, string id)
        {
            foreach (UpgradeDefinition upgrade in catalog.upgrades)
                if (upgrade.id == id) return ship.Level(upgrade) * upgrade.perLevel;
            return 0f;
        }
    }
}
