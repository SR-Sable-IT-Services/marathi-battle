using System;
using System.Collections.Generic;
using GanimiKava.Content;

namespace GanimiKava.Gameplay
{
    public static class Concealment
    {
        /// <summary>0 = in plain sight, 1 = fully hidden. Only a crouching unit inside cover is hidden.</summary>
        public static float At(float x, float z, bool crouching, bool moving, IReadOnlyList<CoverSpot> spots,
            float movingMultiplier)
        {
            if (!crouching) return 0f;

            var best = 0f;
            foreach (var spot in spots)
            {
                var dx = x - spot.position[0];
                var dz = z - spot.position[2];
                if (dx * dx + dz * dz <= spot.radius * spot.radius) best = Math.Max(best, spot.concealment);
            }
            return moving ? best * movingMultiplier : best;
        }
    }
}
