using System;

namespace GanimiKava.Gameplay
{
    public readonly struct Vec3
    {
        public readonly float X, Y, Z;

        public Vec3(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public float Length => (float)Math.Sqrt(X * X + Y * Y + Z * Z);
        public Vec3 Normalized => Length > 0.0001f ? this * (1f / Length) : new Vec3(0f, 0f, 0f);

        public static Vec3 operator +(Vec3 a, Vec3 b) => new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Vec3 operator -(Vec3 a, Vec3 b) => new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Vec3 operator *(Vec3 a, float s) => new Vec3(a.X * s, a.Y * s, a.Z * s);

        public static float Angle(Vec3 a, Vec3 b)
        {
            var x = a.Normalized;
            var y = b.Normalized;
            var dot = Math.Max(-1f, Math.Min(1f, x.X * y.X + x.Y * y.Y + x.Z * y.Z));
            return (float)(Math.Acos(dot) * 180.0 / Math.PI);
        }
    }
}
