using System;
using System.Collections.Generic;

namespace MLS.Sim
{
    /// <summary>The continent: heights, water, where you can drive and build, and metal deposits. Pure function of the seed.</summary>
    public class WorldMap
    {
        public const float Half = 400, Cell = 4; public const int N = 200;
        public readonly int seed;
        public static readonly V2[] Bases = { new V2(-228, -218), new V2(236, 214), new V2(248, -196) };
        public readonly List<V2> deposits = new List<V2>(); /// <summary>Places where a quarry can stand.</summary>
        public readonly List<V2> rocks = new List<V2>();
        readonly bool[] drivable = new bool[N * N], buildable = new bool[N * N];

        public WorldMap(int seed)
        {
            this.seed = seed;
            for (int j = 0; j < N; j++) for (int i = 0; i < N; i++)
            {
                var c = Center(i, j); float h = Height(c.x, c.y); float s = Slope(c.x, c.y);
                bool edge = i < 3 || j < 3 || i > N - 4 || j > N - 4;
                drivable[j * N + i] = !edge && h > 0.6f && s < 0.62f;
                buildable[j * N + i] = !edge && h > 1.4f && s < 0.24f;
            }
            Deposits();
        }

        public static V2 Center(int i, int j) => new V2(-Half + (i + 0.5f) * Cell, -Half + (j + 0.5f) * Cell);
        public static int Ix(float v) => Math.Max(0, Math.Min(N - 1, (int)((v + Half) / Cell)));
        public bool Drivable(int i, int j) => i >= 0 && j >= 0 && i < N && j < N && drivable[j * N + i];
        public bool Buildable(int i, int j) => i >= 0 && j >= 0 && i < N && j < N && buildable[j * N + i];

        public float Slope(float x, float z)
        {
            const float e = 2;
            float dx = (Height(x + e, z) - Height(x - e, z)) / (2 * e), dz = (Height(x, z + e) - Height(x, z - e)) / (2 * e);
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }

        public float Height(float x, float z)
        {
            float n = M.Fbm(x * 0.0062f + 9.3f, z * 0.0062f - 4.1f, 5, seed);
            float h = 4.5f + (n - 0.42f) * 30f;
            // mountain spine across the middle, with passes
            float ridge = 1 - Math.Abs(M.Fbm(x * 0.0048f + 40, z * 0.0048f + 11, 4, seed + 5) * 2 - 1);
            float d = (x * 0.62f + z * 0.78f) / 210f;                        // distance from the diagonal between the powers
            float spine = (float)Math.Exp(-d * d * 1.5f);
            float pass = M.Smooth(26, 70, Math.Abs(x - 60 - 26 * (float)Math.Sin(z * 0.02f))) * M.Smooth(26, 74, Math.Abs(x + 205 + 18 * (float)Math.Sin(z * 0.017f))) * M.Smooth(24, 64, Math.Abs(x - 268));
            float mount = M.Smooth(0.72f, 0.99f, ridge) * spine * pass;
            h += mount * (52 + 26 * M.Fbm(x * 0.03f, z * 0.03f, 3, seed + 9));
            // small hills everywhere
            h += M.Fbm(x * 0.03f, z * 0.03f, 3, seed + 21) * 2.2f - 1.0f;
            // a lake in the north-west and the sea around the land
            float lx = x + 190, lz = z - 205; float lake = (float)Math.Sqrt(lx * lx + lz * lz * 1.5f) + 26 * (M.Fbm(x * 0.02f, z * 0.02f, 3, seed + 31) - 0.5f) * 2;
            h = M.Lerp(-5.5f, h, M.Smooth(48, 96, lake));
            float edge = Math.Max(Math.Abs(x), Math.Abs(z)) + 34 * (M.Fbm(x * 0.012f, z * 0.012f, 3, seed + 41) - 0.5f) * 2;
            h = M.Lerp(h, -12, M.Smooth(318, 396, edge));
            // flat ground for the three powers
            foreach (var b in Bases)
            {
                float r = (float)Math.Sqrt((x - b.x) * (x - b.x) + (z - b.y) * (z - b.y));
                h = M.Lerp(6.2f + (n - 0.5f) * 3f, h, M.Smooth(62, 128, r));
            }
            return h;
        }

        void Deposits()
        {
            foreach (var b in Bases)
            {
                float toC = (new V2(0, 0) - b).Heading;
                Add(b + V2.FromHeading(toC + 1.25f) * 44); Add(b + V2.FromHeading(toC - 1.15f) * 47); Add(b + V2.FromHeading(toC + 0.1f) * 62);
                Add(b + V2.FromHeading(toC + 0.75f) * 98); Add(b + V2.FromHeading(toC - 0.7f) * 104);
            }
            var r = new Rng((uint)(seed * 7919 + 13));
            for (int k = 0; k < 500 && deposits.Count < 25; k++) Add(new V2(r.Range(-300, 300), r.Range(-300, 300)), 58);
            foreach (var b in Bases) { float toC = (new V2(0, 0) - b).Heading; Add(b + V2.FromHeading(toC + 0.62f) * 46, 22, rocks); Add(b + V2.FromHeading(toC - 0.55f) * 52, 22, rocks); Add(b + V2.FromHeading(toC + 2.4f) * 58, 22, rocks); Add(b + V2.FromHeading(toC - 1.7f) * 84, 22, rocks); }
            for (int k = 0; k < 500 && rocks.Count < 22; k++) Add(new V2(r.Range(-300, 300), r.Range(-300, 300)), 40, rocks);
        }

        void Add(V2 p, float apart = 22, List<V2> list = null)
        {
            for (int k = 0; k < 60; k++)
            {
                var q = p + V2.FromHeading(k * 2.4f) * (k * 0.8f);
                int i = Ix(q.x), j = Ix(q.y); var c = Center(i, j); bool ok = true;
                for (int a = -2; a <= 2 && ok; a++) for (int b = -2; b <= 2 && ok; b++) ok = Buildable(i + a, j + b);
                if (!ok) continue;
                foreach (var d in deposits) if (V2.Dist(d, c) < apart) { ok = false; break; } foreach (var d in rocks) if (V2.Dist(d, c) < apart) { ok = false; break; }
                foreach (var b in Bases) if (V2.Dist(b, c) < 24) ok = false;
                if (ok) { (list ?? deposits).Add(c); return; }
            }
        }
    }
}
