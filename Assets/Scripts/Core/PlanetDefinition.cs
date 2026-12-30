using UnityEngine;

namespace NavesShooter.Core
{
    // Planeta del mapa del menú. Sin `level` se muestra como "próximamente" y no cuenta en el total.
    [CreateAssetMenu(menuName = "NavesShooter/Planet Definition", fileName = "Planet_")]
    public class PlanetDefinition : ScriptableObject
    {
        public string displayName;
        public LevelDefinition level;

        [Header("Fondo de la partida")]
        [Tooltip("Malla de 1 unidad de diámetro, polo norte en +Y.")] public Mesh backgroundMesh;
        public Material backgroundMaterial;

        [Header("Mapa (fracciones del HUB)")]
        public Vector2 orbit;
        [Tooltip("Grados, antihorario.")] public float angle;
        [Tooltip("Diámetro en unidades del Canvas.")] public float size = 100f;
        [Tooltip("Tope del diámetro como fracción del alto del HUB.")] public float fit = 0.15f;
        [Tooltip("Inclinación de la esfera de puntos, en radianes.")] public float tilt;
        [Tooltip("Puntos de la esfera.")] public int points = 600;
    }
}
