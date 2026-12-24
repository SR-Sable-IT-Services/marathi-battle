using GanimiKava.Content;
using UnityEngine;

namespace GanimiKava.Player
{
    /// <summary>Placeholder shapes for a level's cover spots. LevelBuilder (step 8) replaces this.</summary>
    public static class Playground
    {
        public static void Build(Level level)
        {
            var ground = Shape(PrimitiveType.Plane, "Ground", Vector3.zero, new Vector3(20f, 1f, 20f), new Color(0.45f, 0.36f, 0.22f), true);
            ground.isStatic = true;

            var random = new System.Random(1);
            foreach (var spot in level.coverSpots)
            {
                var centre = ToVector(spot.position);
                switch (spot.type)
                {
                    case CoverType.TallGrass: Scatter(PrimitiveType.Cube, spot, centre, 90, new Vector3(0.08f, 1.1f, 0.08f), new Color(0.75f, 0.7f, 0.25f), false, random); break;
                    case CoverType.Bush: Scatter(PrimitiveType.Sphere, spot, centre, 9, Vector3.one * 1.2f, new Color(0.2f, 0.45f, 0.18f), false, random); break;
                    case CoverType.TreeLine: Scatter(PrimitiveType.Cylinder, spot, centre, 7, new Vector3(0.5f, 2.5f, 0.5f), new Color(0.3f, 0.2f, 0.1f), true, random); break;
                    case CoverType.Rock: Scatter(PrimitiveType.Cube, spot, centre, 3, new Vector3(1.3f, 1.2f, 1.1f), new Color(0.45f, 0.45f, 0.45f), true, random); break;
                    case CoverType.Ridge: Scatter(PrimitiveType.Cube, spot, centre, 4, new Vector3(2.4f, 0.8f, 1.2f), new Color(0.35f, 0.28f, 0.2f), true, random); break;
                }
            }
        }

        public static Vector3 ToVector(float[] p) => new Vector3(p[0], p[1], p[2]);

        public static GameObject Shape(PrimitiveType type, string name, Vector3 position, Vector3 scale, Color color, bool solid)
        {
            var shape = GameObject.CreatePrimitive(type);
            shape.name = name;
            shape.transform.position = position;
            shape.transform.localScale = scale;
            shape.GetComponent<Renderer>().material.color = color;
            // Immediate, because the NavMesh is built in this same frame.
            if (!solid) Object.DestroyImmediate(shape.GetComponent<Collider>());
            return shape;
        }

        private static void Scatter(PrimitiveType type, CoverSpot spot, Vector3 centre, int count, Vector3 scale,
            Color color, bool solid, System.Random random)
        {
            for (var i = 0; i < count; i++)
            {
                var angle = (float)(random.NextDouble() * Mathf.PI * 2f);
                // Solid shapes sit on the rim so the middle of the cover stays walkable.
                var distance = spot.radius * (solid ? 1f : Mathf.Sqrt((float)random.NextDouble()));
                var offset = new Vector3(Mathf.Cos(angle) * distance, scale.y * 0.5f, Mathf.Sin(angle) * distance);
                Shape(type, spot.id, centre + offset, scale, color, solid);
            }
        }
    }
}
