using System.Collections.Generic;
using GanimiKava.Content;
using GanimiKava.Gameplay;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace GanimiKava.Player
{
    /// <summary>Builds any level from its data: ground, cover, escape zones, light and weather, then the NavMesh.
    /// Shapes are placeholders until real terrain art exists.</summary>
    public static class LevelBuilder
    {
        // One material per colour, so the hundreds of scenery pieces can be drawn together.
        private static readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();

        public static void Build(Level level, Condition condition, SceneryTuning tuning)
        {
            var ground = Shape(PrimitiveType.Plane, "Ground", Vector3.zero, new Vector3(20f, 1f, 20f), new Color(0.45f, 0.36f, 0.22f), true);
            ground.isStatic = true;

            var scenery = new GameObject("Scenery");
            var random = new System.Random(1);
            foreach (var spot in level.coverSpots)
            {
                var centre = ToVector(spot.position);
                switch (spot.type)
                {
                    case CoverType.TallGrass: Scatter(PrimitiveType.Cube, spot, centre, 90, new Vector3(0.08f, 1.1f, 0.08f), new Color(0.75f, 0.7f, 0.25f), false, random, scenery.transform); break;
                    case CoverType.Bush: Scatter(PrimitiveType.Sphere, spot, centre, 9, Vector3.one * 1.2f, new Color(0.2f, 0.45f, 0.18f), false, random, scenery.transform); break;
                    case CoverType.TreeLine: Scatter(PrimitiveType.Cylinder, spot, centre, 7, new Vector3(0.5f, 2.5f, 0.5f), new Color(0.3f, 0.2f, 0.1f), true, random, scenery.transform); break;
                    case CoverType.Rock: Scatter(PrimitiveType.Cube, spot, centre, 3, new Vector3(1.3f, 1.2f, 1.1f), new Color(0.45f, 0.45f, 0.45f), true, random, scenery.transform); break;
                    case CoverType.Ridge: Scatter(PrimitiveType.Cube, spot, centre, 4, new Vector3(2.4f, 0.8f, 1.2f), new Color(0.35f, 0.28f, 0.2f), true, random, scenery.transform); break;
                }
            }

            Hills(level, tuning, random, scenery.transform);
            StaticBatchingUtility.Combine(scenery);

            var surface = new GameObject("NavMesh").AddComponent<NavMeshSurface>();
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();

            // After the NavMesh, so the markers are not walked on.
            foreach (var zone in level.escapeZones)
                Shape(PrimitiveType.Cylinder, "Escape", ToVector(zone.position) + Vector3.up * 0.02f,
                    new Vector3(zone.radius * 2f, 0.02f, zone.radius * 2f), new Color(0.2f, 0.7f, 0.25f), false);

            Weather(condition);
        }

        // Steep sides of the pass, with invisible walls so nobody leaves it.
        private static void Hills(Level level, SceneryTuning tuning, System.Random random, Transform parent)
        {
            var valley = Valley.Around(level, tuning.valleyMarginMetres);
            var rock = Colour(tuning.rockColor);
            var earth = Colour(tuning.earthColor);
            var leaf = Colour(tuning.leafColor);
            var height = tuning.hillHeightMetres;
            var spacing = tuning.hillSpacingMetres;
            float Vary(float from, float to) => from + (float)random.NextDouble() * (to - from);

            foreach (var side in new[] { -1f, 1f })
            {
                var edge = side < 0f ? valley.West : valley.East;
                for (var z = valley.South - spacing; z <= valley.North + spacing; z += spacing)
                {
                    var tall = height * Vary(0.6f, 1.25f);
                    var foot = Shape(PrimitiveType.Cube, "Cliff", new Vector3(edge + side * spacing * 0.6f, tall * 0.25f, z),
                        new Vector3(spacing * Vary(1f, 1.5f), tall * 0.6f, spacing * 1.3f), rock, false);
                    foot.transform.rotation = Quaternion.Euler(Vary(-8f, 8f), Vary(-25f, 25f), side * Vary(5f, 18f));
                    foot.transform.SetParent(parent);

                    var top = new Vector3(edge + side * spacing * 1.7f, tall * 0.55f, z + Vary(-2f, 2f));
                    var shoulder = Shape(PrimitiveType.Sphere, "Hill", top,
                        new Vector3(spacing * 2.4f, tall * 1.1f, spacing * 2.1f), earth, false);
                    shoulder.transform.SetParent(parent);

                    for (var i = 0; i < tuning.treesPerHill; i++)
                    {
                        var at = top + new Vector3(Vary(-spacing, 0.3f * spacing) * side, tall * 0.5f, Vary(-spacing, spacing) * 0.5f);
                        var tree = Shape(PrimitiveType.Sphere, "Crown", at, Vector3.one * Vary(1.4f, 2.6f), leaf, false);
                        tree.transform.SetParent(parent);
                    }
                }
                Barrier(new Vector3(edge, 3f, (valley.South + valley.North) / 2f),
                    new Vector3(1f, 6f, valley.North - valley.South));
            }
            // The road runs on beyond both ends; only the walls stop the hero there.
            foreach (var z in new[] { valley.South, valley.North })
                Barrier(new Vector3((valley.West + valley.East) / 2f, 3f, z), new Vector3(valley.East - valley.West, 6f, 1f));
        }

        private static void Barrier(Vector3 position, Vector3 size)
        {
            var wall = new GameObject("Boundary");
            wall.transform.position = position;
            wall.AddComponent<BoxCollider>().size = size;
        }

        private static void Weather(Condition condition)
        {
            var sun = Object.FindFirstObjectByType<Light>();
            if (sun == null || sun.type != LightType.Directional)
            {
                sun = new GameObject("Sun").AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            }
            sun.color = Colour(condition.sunColor);
            sun.intensity = condition.sunIntensity;

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Colour(condition.ambientColor);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Colour(condition.fogColor);
            RenderSettings.fogDensity = condition.fogDensity;
        }

        private static Color Colour(string hex) => ColorUtility.TryParseHtmlString(hex, out var colour) ? colour : Color.white;

        public static Vector3 ToVector(float[] p) => new Vector3(p[0], p[1], p[2]);

        public static GameObject Shape(PrimitiveType type, string name, Vector3 position, Vector3 scale, Color color, bool solid)
        {
            var shape = GameObject.CreatePrimitive(type);
            shape.name = name;
            shape.transform.position = position;
            shape.transform.localScale = scale;
            shape.GetComponent<Renderer>().sharedMaterial = MaterialFor(shape, color);
            // Immediate, because the NavMesh is built in this same frame.
            if (!solid) Object.DestroyImmediate(shape.GetComponent<Collider>());
            return shape;
        }

        private static Material MaterialFor(GameObject shape, Color color)
        {
            // Destroyed with a scene unload, so check before reusing.
            if (!materials.TryGetValue(color, out var material) || material == null)
                materials[color] = material = new Material(shape.GetComponent<Renderer>().sharedMaterial) { color = color };
            return material;
        }

        private static void Scatter(PrimitiveType type, CoverSpot spot, Vector3 centre, int count, Vector3 scale,
            Color color, bool solid, System.Random random, Transform parent)
        {
            for (var i = 0; i < count; i++)
            {
                var angle = (float)(random.NextDouble() * Mathf.PI * 2f);
                // Solid shapes sit on the rim so the middle of the cover stays walkable.
                var distance = spot.radius * (solid ? 1f : Mathf.Sqrt((float)random.NextDouble()));
                var offset = new Vector3(Mathf.Cos(angle) * distance, scale.y * 0.5f, Mathf.Sin(angle) * distance);
                var piece = Shape(type, spot.id, centre + offset, scale, color, solid);
                piece.transform.SetParent(parent);
                // Grass blades are too thin to be worth a shadow.
                if (spot.type == CoverType.TallGrass)
                    piece.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }
    }
}
