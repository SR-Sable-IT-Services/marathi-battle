using System;
using GanimiKava.Content;

namespace GanimiKava.Gameplay
{
    /// <summary>Makes a placeholder sound from its description.</summary>
    public static class Synth
    {
        public static float[] Render(Sound sound, int sampleRate)
        {
            var samples = new float[Math.Max(1, (int)(sound.seconds * sampleRate))];
            var random = new Random(7);
            var starts = sound.beats.Count > 0 ? sound.beats.ToArray() : new[] { 0f };
            Array.Sort(starts);

            for (var b = 0; b < starts.Length; b++)
            {
                var from = (int)(starts[b] * sampleRate);
                var to = b + 1 < starts.Length ? (int)(starts[b + 1] * sampleRate) : samples.Length;
                var length = (to - from) / (float)sampleRate;
                var phase = 0.0;
                for (var i = from; i < to && i < samples.Length; i++)
                {
                    var t = (i - from) / (float)sampleRate;
                    var hz = sound.startHz + (sound.endHz - sound.startHz) * (t / length);
                    phase += 2.0 * Math.PI * hz / sampleRate;
                    // A little of the octave and twelfth gives a brassy edge.
                    var tone = (Math.Sin(phase) + 0.4 * Math.Sin(phase * 2) + 0.2 * Math.Sin(phase * 3)) / 1.6;
                    var noise = random.NextDouble() * 2.0 - 1.0;

                    var envelope = Math.Exp(-sound.decay * t);
                    if (t < sound.attackSeconds) envelope *= t / sound.attackSeconds;
                    // Fade the end of each beat so it does not click.
                    envelope *= Math.Min(1.0, (length - t) / 0.01);

                    var value = (tone * (1f - sound.noise) + noise * sound.noise) * envelope * sound.volume;
                    samples[i] = (float)Math.Max(-1.0, Math.Min(1.0, value));
                }
            }
            return samples;
        }
    }
}
