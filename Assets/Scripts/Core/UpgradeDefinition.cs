using UnityEngine;

namespace NavesShooter.Core
{
    // Componente tecnológico que se compra para una nave. El precio de cada nivel es `cost` × nivel.
    [CreateAssetMenu(menuName = "NavesShooter/Upgrade Definition", fileName = "Upgrade_")]
    public class UpgradeDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        public Sprite icon;
        [Min(0)] public int cost = 100;
        [Min(0), Tooltip("Planetas completados (contando todas las vueltas) para habilitarlo.")] public int planetsRequired;
        [Tooltip("Texto del panel de compra.")] public string effect;
        [Tooltip("Cuánto suma cada nivel, en la unidad del efecto (fracción, puntos o segundos).")] public float perLevel;

        [Header("Barras de la nave: cuánto suma cada nivel, sobre 10")]
        public float barSpeed;
        public float barArmor;
        public float barAttack;
    }
}
