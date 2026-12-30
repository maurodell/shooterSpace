using System;
using NavesShooter.Core;
using UnityEngine;

namespace NavesShooter.Player
{
    // Estela de los propulsores de una nave: rayos violeta, celeste y rojo con arandelas de luz que se achican. Va en un hijo del prefab de la nave, con sus propias toberas; el nivel sale
    // del IThrustSource del padre (nave del jugador o enemiga): crece al acelerar (con un empujón extra mientras gana velocidad) y se apaga al soltar.
    // En el salto a la luz acompaña el brillo de NeonGlow. Todas las estelas son una sola malla (un quad por tobera) y
    // el shader FuegoMotor las dibuja y las estira con `_Level`. Se oculta junto con el modelo (parpadeo de la invulnerabilidad).
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class EngineFlames : MonoBehaviour
    {
        [Serializable]
        public struct Nozzle
        {
            [Tooltip("Boca de la tobera en coordenadas locales (la estela sale hacia -Y).")] public Vector3 position;
            [Min(0f)] public float width;
            [Min(0f), Tooltip("Largo de la estela a nivel 1.")] public float length;
        }

        [SerializeField, Tooltip("Modelo de la nave: si está oculto, la estela también.")] private Renderer model;
        [SerializeField] private Nozzle[] nozzles = Array.Empty<Nozzle>();
        [SerializeField, Range(0f, 1f), Tooltip("Estela con la nave a la deriva (0 = apagada).")] private float idleLevel;
        [SerializeField, Min(0f), Tooltip("Largo extra mientras todavía está ganando velocidad.")] private float accelerationBoost = 0.5f;
        [SerializeField, Min(0.1f), Tooltip("Rapidez con que se enciende (1/s).")] private float riseRate = 12f;
        [SerializeField, Min(0.1f), Tooltip("Rapidez con que se apaga (1/s).")] private float fallRate = 6f;

        // Ancho del quad en anchos de tobera (las arandelas y los rayos se salen un poco): igual a QUAD_WIDTH del shader.
        private const float QuadWidth = 2f;

        private static readonly int LevelId = Shader.PropertyToID("_Level");
        private IThrustSource ship;
        private NeonGlow glow;
        private MeshRenderer flames;
        private MaterialPropertyBlock block;
        private Mesh mesh;
        private float level;

        public float Level => level;

        private void Awake()
        {
            ship = GetComponentInParent<IThrustSource>(true);
            glow = GetComponentInParent<NeonGlow>(true);
            flames = GetComponent<MeshRenderer>();
            block = new MaterialPropertyBlock();
            Build();
        }

        // La nave se reactiva al reaparecer: arranca sin estela.
        private void OnEnable()
        {
            level = 0f;
            flames.enabled = false;
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }

        private void LateUpdate()
        {
            float target = idleLevel;
            if (ship != null && ship.Thrust > 0f)
                target = Mathf.Max(idleLevel, ship.Thrust * (1f + accelerationBoost * (1f - ship.SpeedFraction)));
            if (glow != null) target = Mathf.Max(target, glow.Glow * (1f + accelerationBoost));

            float rate = target > level ? riseRate : fallRate;
            level = Mathf.Lerp(level, target, 1f - Mathf.Exp(-rate * Time.deltaTime));

            bool shown = level > 0.02f && (model == null || model.enabled);
            if (flames.enabled != shown) flames.enabled = shown;
            if (!shown) return;
            block.SetFloat(LevelId, level);
            flames.SetPropertyBlock(block);
        }

        private void Build()
        {
            int count = nozzles.Length;
            var vertices = new Vector3[count * 4];
            var uv = new Vector2[count * 4];
            var data = new Vector3[count * 4];
            var triangles = new int[count * 6];
            var bounds = new Bounds();
            for (int i = 0; i < count; i++)
            {
                Nozzle nozzle = nozzles[i];
                for (int c = 0; c < 4; c++)
                {
                    int v = i * 4 + c;
                    float side = (c & 1) == 0 ? -1f : 1f;
                    vertices[v] = nozzle.position + new Vector3(side * nozzle.width * 0.5f * QuadWidth, 0f, 0f);
                    uv[v] = new Vector2(side, c >> 1);
                    data[v] = new Vector3(nozzle.length, i * 0.37f, nozzle.width * 0.5f);
                }

                int t = i * 6;
                triangles[t] = i * 4;
                triangles[t + 1] = i * 4 + 1;
                triangles[t + 2] = i * 4 + 2;
                triangles[t + 3] = i * 4 + 2;
                triangles[t + 4] = i * 4 + 1;
                triangles[t + 5] = i * 4 + 3;

                // El shader estira la estela: los límites cubren el largo máximo, también detrás de la boca.
                float reach = nozzle.length * (1f + accelerationBoost) + nozzle.width;
                var area = new Bounds(nozzle.position, new Vector3(nozzle.width * QuadWidth, reach * 2f, 0.01f));
                if (i == 0) bounds = area;
                else bounds.Encapsulate(area);
            }

            mesh = new Mesh { name = "EngineFlames", vertices = vertices, uv = uv, triangles = triangles };
            mesh.SetUVs(1, data);
            mesh.bounds = bounds;
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }
    }
}
