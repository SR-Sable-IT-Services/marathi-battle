using System;
using GanimiKava.Content;

namespace GanimiKava.Gameplay
{
    /// <summary>Where the hillsides go: just outside everything a level uses.</summary>
    public readonly struct Valley
    {
        public readonly float West, East, South, North;

        private Valley(float west, float east, float south, float north)
        {
            West = west;
            East = east;
            South = south;
            North = north;
        }

        public static Valley Around(Level level, float margin)
        {
            float west = 0f, east = 0f, south = 0f, north = 0f;
            void Include(float[] p, float radius)
            {
                west = Math.Min(west, p[0] - radius);
                east = Math.Max(east, p[0] + radius);
                south = Math.Min(south, p[2] - radius);
                north = Math.Max(north, p[2] + radius);
            }

            Include(level.heroSpawn.position, 0f);
            foreach (var spot in level.coverSpots) Include(spot.position, spot.radius);
            foreach (var trap in level.trapSpots) Include(trap.position, 0f);
            foreach (var zone in level.escapeZones) Include(zone.position, zone.radius);
            foreach (var path in level.paths)
            foreach (var point in path.points) Include(point, 0f);
            return new Valley(west - margin, east + margin, south - margin, north + margin);
        }
    }
}
