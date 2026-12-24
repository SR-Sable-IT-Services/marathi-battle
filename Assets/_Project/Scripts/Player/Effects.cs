using GanimiKava.Content;
using UnityEngine;

namespace GanimiKava.Player
{
    /// <summary>Simple particle effects built from data, standing in until effect art exists.</summary>
    public static class Effects
    {
        /// <summary>A one-off puff that removes itself.</summary>
        public static void Burst(FeedbackTuning feedback, EffectId id, Vector3 position)
        {
            var effect = feedback.effects.Find(e => e.id == id);
            var particles = Make(effect, position, Quaternion.Euler(-90f, 0f, 0f));

            var emission = particles.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)effect.count) });
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = effect.size;

            particles.Play();
            Object.Destroy(particles.gameObject, effect.lifeSeconds + 0.5f);
        }

        /// <summary>Keeps emitting over a circle, for a number of seconds or (0) until destroyed.</summary>
        public static GameObject Area(FeedbackTuning feedback, EffectId id, Vector3 position, float radius, float seconds)
        {
            var effect = feedback.effects.Find(e => e.id == id);
            var falling = id == EffectId.Rain;
            var particles = Make(effect, position, Quaternion.Euler(falling ? 90f : -90f, 0f, 0f));

            var emission = particles.emission;
            emission.rateOverTime = effect.count;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(radius * 1.6f, radius * 1.6f, 0.1f);

            particles.Play();
            if (seconds > 0f) Object.Destroy(particles.gameObject, seconds);
            return particles.gameObject;
        }

        private static ParticleSystem Make(Effect effect, Vector3 position, Quaternion rotation)
        {
            var host = new GameObject($"Effect_{effect.id}");
            host.transform.SetPositionAndRotation(position, rotation);
            var particles = host.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = particles.main;
            main.startSize = effect.size;
            main.startSpeed = effect.speed;
            main.startLifetime = effect.lifeSeconds;
            main.gravityModifier = effect.gravity;
            main.maxParticles = Mathf.Max(effect.count, Mathf.CeilToInt(effect.count * effect.lifeSeconds)) + 1;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            // Borrowed from a primitive, so the shader is sure to be in the build.
            ColorUtility.TryParseHtmlString(effect.color, out var colour);
            var sample = LevelBuilder.Shape(PrimitiveType.Quad, "Sample", Vector3.zero, Vector3.one, colour, false);
            var renderer = host.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = sample.GetComponent<Renderer>().sharedMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Object.Destroy(sample);
            return particles;
        }
    }
}
