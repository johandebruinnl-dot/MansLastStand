using System;

namespace MLS.Sim
{
    public struct V2
    {
        public float x, y;
        public V2(float x, float y) { this.x = x; this.y = y; }
        public static V2 operator +(V2 a, V2 b) => new V2(a.x + b.x, a.y + b.y);
        public static V2 operator -(V2 a, V2 b) => new V2(a.x - b.x, a.y - b.y);
        public static V2 operator *(V2 a, float f) => new V2(a.x * f, a.y * f);
        public float Len => (float)Math.Sqrt(x * x + y * y);
        public float Sq => x * x + y * y;
        public V2 Norm { get { float l = Len; return l < 1e-5f ? new V2(0, 1) : new V2(x / l, y / l); } }
        public static float Dist(V2 a, V2 b) => (a - b).Len;
        /// <summary>Heading in radians, 0 = +y (north), clockwise.</summary>
        public float Heading => (float)Math.Atan2(x, y);
        public static V2 FromHeading(float h) => new V2((float)Math.Sin(h), (float)Math.Cos(h));
    }

    public static class M
    {
        public const float PI = 3.14159265f;
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        public static float Clamp01(float v) => Clamp(v, 0, 1);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float Smooth(float a, float b, float x) { float t = Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }
        public static float Turn(float from, float to, float max)
        {
            float d = to - from;
            while (d > PI) d -= 2 * PI; while (d < -PI) d += 2 * PI;
            return from + Clamp(d, -max, max);
        }
        public static float AngleDiff(float a, float b) { float d = a - b; while (d > PI) d -= 2 * PI; while (d < -PI) d += 2 * PI; return Math.Abs(d); }
        public static float Hash(int x, int y, int seed)
        {
            unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777215f; }
        }
        public static float Noise(float x, float y, int seed)
        {
            int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y); float fx = x - xi, fy = y - yi;
            fx = fx * fx * fx * (fx * (fx * 6 - 15) + 10); fy = fy * fy * fy * (fy * (fy * 6 - 15) + 10);
            float a = Hash(xi, yi, seed), b = Hash(xi + 1, yi, seed), c = Hash(xi, yi + 1, seed), d = Hash(xi + 1, yi + 1, seed);
            return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
        }
        public static float Fbm(float x, float y, int oct, int seed)
        {
            float s = 0, a = 0.5f, n = 0;
            for (int i = 0; i < oct; i++) { s += a * Noise(x, y, seed + i * 17); n += a; a *= 0.5f; float t = x * 1.6f - y * 1.2f; y = x * 1.2f + y * 1.6f; x = t; }
            return s / n;
        }
    }

    /// <summary>Small random generator whose state is part of the save.</summary>
    public class Rng
    {
        public uint s = 1;
        public Rng() { }
        public Rng(uint seed) { s = seed == 0 ? 1u : seed; for (int i = 0; i < 8; i++) Next(); }
        public uint Next() { unchecked { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s; } }
        public float F() => (Next() & 0xFFFFFF) / 16777216f;
        public float Range(float a, float b) => a + (b - a) * F();
        public int Int(int n) => n <= 0 ? 0 : (int)(Next() % (uint)n);
        public bool Chance(float p) => F() < p;
    }
}
