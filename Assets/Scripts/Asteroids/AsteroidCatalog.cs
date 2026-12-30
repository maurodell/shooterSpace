using System;
using System.Collections.Generic;
using UnityEngine;

namespace NavesShooter.Asteroids
{
    public enum AsteroidClass { Large, Small, Pebble }

    /// <summary>
    /// Mallas de asteroides con su contorno 2D visto desde la cámara, calculado en el Editor.
    /// </summary>
    [CreateAssetMenu(menuName = "NavesShooter/Asteroid Catalog", fileName = "AsteroidCatalog")]
    public class AsteroidCatalog : ScriptableObject
    {
        [Serializable]
        public class Rock
        {
            public Mesh mesh;
            public AsteroidClass kind;
            [Tooltip("Envolvente convexa con el modelo ya rotado, en unidades de malla, antihoraria.")]
            public Vector2[] outline;
            [Tooltip("Distancia máxima del contorno al origen.")]
            public float outlineRadius;
            [Tooltip("Radio del círculo con la misma área que el contorno.")]
            public float areaRadius;
        }

        [Tooltip("Rotación que pone la malla mirando a la cámara.")]
        public Vector3 modelEuler = new Vector3(-90f, 0f, 0f);
        public Rock[] rocks = Array.Empty<Rock>();

        [NonSerialized] private Rock[][] byClass;

        public int Count(AsteroidClass kind) => ByClass(kind).Length;

        public Rock Get(AsteroidClass kind, int index) => ByClass(kind)[index];

        // Se arma una sola vez, así elegir una roca en la partida no aloca.
        private Rock[] ByClass(AsteroidClass kind)
        {
            if (byClass == null)
            {
                byClass = new Rock[3][];
                for (int k = 0; k < byClass.Length; k++)
                    byClass[k] = Array.FindAll(rocks, rock => rock.kind == (AsteroidClass)k);
            }
            return byClass[(int)kind];
        }

#if UNITY_EDITOR
        const int MaxOutlinePoints = 16;

        [ContextMenu("Calcular contornos")]
        public void ComputeOutlines()
        {
            var rotation = Quaternion.Euler(modelEuler);
            foreach (var rock in rocks)
            {
                if (rock.mesh == null) continue;

                var points = new List<Vector2>();
                foreach (var vertex in rock.mesh.vertices) points.Add(rotation * vertex);

                var hull = ConvexHull(points);
                Simplify(hull, MaxOutlinePoints);

                rock.outline = hull.ToArray();
                rock.outlineRadius = 0f;
                float doubleArea = 0f;
                for (int i = 0; i < hull.Count; i++)
                {
                    rock.outlineRadius = Mathf.Max(rock.outlineRadius, hull[i].magnitude);
                    doubleArea += Cross(Vector2.zero, hull[i], hull[(i + 1) % hull.Count]);
                }
                rock.areaRadius = Mathf.Sqrt(doubleArea / (2f * Mathf.PI));
            }
            UnityEditor.EditorUtility.SetDirty(this);
        }

        // Cadena monótona (Andrew); devuelve los puntos en sentido antihorario.
        static List<Vector2> ConvexHull(List<Vector2> points)
        {
            points.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            var hull = new List<Vector2>();
            for (int pass = 0; pass < 2; pass++)
            {
                int start = hull.Count;
                foreach (var p in points)
                {
                    while (hull.Count >= start + 2 && Cross(hull[hull.Count - 2], hull[hull.Count - 1], p) <= 0f)
                        hull.RemoveAt(hull.Count - 1);
                    hull.Add(p);
                }
                hull.RemoveAt(hull.Count - 1);
                points.Reverse();
            }
            return hull;
        }

        // Saca de a uno el vértice que menos área aporta.
        static void Simplify(List<Vector2> hull, int maxPoints)
        {
            while (hull.Count > maxPoints)
            {
                int best = 0;
                float bestArea = float.MaxValue;
                for (int i = 0; i < hull.Count; i++)
                {
                    float area = Cross(hull[(i + hull.Count - 1) % hull.Count], hull[i], hull[(i + 1) % hull.Count]);
                    if (area >= bestArea) continue;
                    bestArea = area;
                    best = i;
                }
                hull.RemoveAt(best);
            }
        }

        static float Cross(Vector2 o, Vector2 a, Vector2 b) => (a.x - o.x) * (b.y - o.y) - (a.y - o.y) * (b.x - o.x);
#endif
    }
}
