using System;
using NavesShooter.Core;
using UnityEngine;

namespace NavesShooter.Background
{
    // Planeta de fondo (modelo 3D lejano) para la cámara en perspectiva. Muestra el del nivel actual: busca en el
    // catálogo el PlanetDefinition cuyo `level` es ese nivel y toma su malla y su material (sin él, lo oculta).
    // Se ubica según el recorrido: queda centrado en pantalla, corrido `screenOffset`, cuando la cámara pasa por
    // `progress` del camino A→B. `screenOffset` está en unidades del plano del gameplay (lo que se ve en z = 0) y se
    // escala con la profundidad; el radio igual (`apparentRadius`), así el tamaño en pantalla no depende de la z.
    // Se reubica al cargar cada nivel (LevelLoaded). Gira despacio sobre su eje.
    public class PlanetField : MonoBehaviour
    {
        [Serializable]
        public class Planet
        {
            public Transform transform;
            [Tooltip("Profundidad (z del mundo).")] public float depth = 500f;
            [Tooltip("Progreso del recorrido A→B (0–1) en el que queda en su lugar de la pantalla.")]
            [Range(0f, 1f)] public float progress = 0.5f;
            [Tooltip("Desplazamiento desde el centro de la pantalla en ese momento, en unidades del plano del gameplay.")]
            public Vector2 screenOffset = new Vector2(3f, 4f);
            [Tooltip("Radio visto en el plano del gameplay, en unidades.")]
            [Min(0.01f)] public float apparentRadius = 2f;
            [Tooltip("Giro sobre su eje, en grados/s.")] public float spin = 3f;
            [Tooltip("Inclinación del eje de giro, en grados.")] public Vector2 tilt = new Vector2(20f, 0f);
        }

        [SerializeField] private Camera targetCamera;
        [SerializeField] private LevelManager levelManager;
        [SerializeField, Tooltip("Para saber qué planeta corresponde a cada nivel.")] private MenuCatalog catalog;
        [SerializeField] private Planet planet = new Planet();
        [SerializeField, Tooltip("Orden de dibujo, detrás de las estrellas cercanas.")]
        private int sortingOrder = -115;

        private MeshFilter meshFilter;
        private MeshRenderer meshRenderer;
        private float spinAngle;

        private void Start()
        {
            if (targetCamera == null) targetCamera = Camera.main;
            if (planet.transform != null)
            {
                meshFilter = planet.transform.GetComponent<MeshFilter>();
                meshRenderer = planet.transform.GetComponent<MeshRenderer>();
            }
            if (targetCamera == null || levelManager == null || catalog == null || meshFilter == null || meshRenderer == null)
            {
                Debug.LogError("PlanetField: falta asignar la cámara, el LevelManager, el catálogo o el planeta.", this);
                enabled = false;
                return;
            }
            meshRenderer.sortingOrder = sortingOrder;
            levelManager.LevelLoaded += Place;
            Place();
        }

        private void OnDestroy()
        {
            if (levelManager != null) levelManager.LevelLoaded -= Place;
        }

        private void Update()
        {
            spinAngle += planet.spin * Time.deltaTime;
            planet.transform.rotation = Quaternion.Euler(planet.tilt.x, planet.tilt.y, 0f) * Quaternion.Euler(0f, spinAngle, 0f);
        }

        private void Place()
        {
            PlanetDefinition definition = DefinitionOf(levelManager.Level);
            bool visible = definition != null && definition.backgroundMesh != null && definition.backgroundMaterial != null;
            meshRenderer.enabled = visible;
            if (!visible) return;
            // Compartidos: no crean copias al cambiar de nivel.
            meshFilter.sharedMesh = definition.backgroundMesh;
            meshRenderer.sharedMaterial = definition.backgroundMaterial;

            // Distancia de la cámara al plano del gameplay: ahí las medidas son las que se ven.
            float gameplayDistance = Mathf.Max(0.01f, -targetCamera.transform.position.z);
            float scale = (planet.depth - targetCamera.transform.position.z) / gameplayDistance;
            Vector2 camera = Vector2.Lerp(levelManager.StartPoint, levelManager.TargetPoint, planet.progress);
            Vector2 position = camera + planet.screenOffset * scale;
            planet.transform.position = new Vector3(position.x, position.y, planet.depth);
            // Las mallas miden 1 de diámetro.
            planet.transform.localScale = Vector3.one * (2f * planet.apparentRadius * scale);
        }

        private PlanetDefinition DefinitionOf(LevelDefinition level)
        {
            foreach (PlanetDefinition definition in catalog.planets)
                if (definition != null && definition.level == level) return definition;
            return null;
        }
    }
}
