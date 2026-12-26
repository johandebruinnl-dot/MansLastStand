using System;
using System.Collections.Generic;

namespace MLS.Sim
{
    /// <summary>
    /// The continent: heights, water, where you can drive and build, and what lies in the ground. Pure function of the seed.
    /// Seed <see cref="Old"/> is the one map of every game before 0.8.0 and may never change; every other seed gives a land of its own:
    /// one of eight shapes, its own coast, and the three powers in other corners. Roads between the powers keep every place in reach.
    /// </summary>
    public class WorldMap
    {
        public const float Half = 400, Cell = 4; public const int N = 200, Old = 11;
        public readonly int seed; /// <summary>Where the three powers live: we, Volkar, Meridian.</summary>
        public V2[] Bases = { new V2(-228, -218), new V2(236, 214), new V2(248, -196) };
        /// <summary>The way a power looks, in degrees: towards the middle of the land.</summary>
        public int Facing(int f) { if (seed == Old) return f == 0 ? 45 : 225; if (f < 0 || f > 2) return 225; var b = Bases[f]; return b.x < 0 ? (b.y < 0 ? 45 : 135) : b.y < 0 ? 315 : 225; }
        /// <summary>What kind of land this is: chain, straits, sea, rivers, mesas, lakes, crater or fjords.</summary>
        public string shape = "chain"; public int Tries { get; private set; }
        public static readonly string[] Shapes = { "chain", "straits", "sea", "rivers", "mesas", "lakes", "crater", "fjords" };
        public readonly List<V2> deposits = new List<V2>(); /// <summary>Places where a quarry can stand.</summary>
        public readonly List<V2> rocks = new List<V2>();
        readonly bool[] drivable = new bool[N * N], buildable = new bool[N * N]; bool[] reach;

        static readonly List<WorldMap> made = new List<WorldMap>();
        /// <summary>The land of this seed. A map never changes, so the last few are kept and shared.</summary>
        public static WorldMap Of(int seed)
        {
            lock (made) { var had = made.Find(m => m.seed == seed); if (had != null) return had; } var n = new WorldMap(seed); lock (made) { if (made.Find(m => m.seed == seed) == null) made.Add(n); if (made.Count > 12) made.RemoveAt(0); } return n;
        }
        public WorldMap(int seed)
        {
            this.seed = seed; if (seed == Old) { Cells(); Deposits(); return; }
            for (Tries = 1; Tries <= 12; Tries++) { Draw(seed, Tries); Cells(); Reach(); if (!Open()) continue; deposits.Clear(); rocks.Clear(); Deposits(); if (deposits.Count >= 23 && rocks.Count >= 18 && Rich()) return; }
        }
        void Cells()
        {
            for (int j = 0; j < N; j++) for (int i = 0; i < N; i++)
            {
                var c = Center(i, j); float h = Height(c.x, c.y); float s = Slope(c.x, c.y);
                bool edge = i < 3 || j < 3 || i > N - 4 || j > N - 4;
                drivable[j * N + i] = !edge && h > 0.6f && s < 0.62f;
                buildable[j * N + i] = !edge && h > 1.4f && s < 0.24f;
            }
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

        public float Height(float x, float z) => seed == Old ? OldHeight(x, z) : NewHeight(x, z);

        // ---------------------------------------------------------------- the land of the games before 0.8.0
        float OldHeight(float x, float z)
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

        // ---------------------------------------------------------------- a land of its own
        int s; float ox, oz, freq, tall, coast, wide, bays, axX, axZ, axO, cx, cz, cr, isle; const int G = 101; readonly float[] road = new float[G * G], river = new float[G * G];

        void Draw(int seed, int attempt)
        {
            var r = new Rng((uint)(seed * 48271 + attempt * 7717 + 3)); s = (int)(r.Next() & 0xFFFFF); shape = Shapes[new Rng((uint)(seed * 6007 + 19)).Int(Shapes.Length)]; if (attempt > 8) shape = "lakes";
            ox = r.Range(-60, 60); oz = r.Range(-60, 60); freq = r.Range(0.85f, 1.25f); tall = r.Range(0.75f, 1.2f); coast = r.Range(24, 46); wide = r.Range(8, 12); bays = r.Range(60, 150); if (shape == "fjords") coast = r.Range(62, 80);
            // we live in one corner, Volkar in the one across, Meridian in one of the other two
            float sx = r.Chance(0.5f) ? 1 : -1, sz = r.Chance(0.5f) ? 1 : -1; bool side = r.Chance(0.5f); V2 At(float x, float z) => new V2(x * r.Range(208, 250), z * r.Range(208, 250)); Bases = new[] { At(sx, sz), At(-sx, -sz), side ? At(-sx, sz) : At(sx, -sz) };
            float a = (Bases[1] - Bases[0]).Heading + r.Range(-0.5f, 0.5f); axX = (float)Math.Sin(a); axZ = (float)Math.Cos(a); axO = r.Range(-45, 45); cx = r.Range(-45, 45); cz = r.Range(-45, 45); cr = r.Range(112, 150); isle = r.Chance(0.6f) ? r.Range(24, 44) : 0;
            // roads: two between us and Volkar, one between all others
            var l = new List<V2[]>(); void Road(V2 p, V2 q, float bend) { var m = (p + q) * 0.5f; var d = (q - p).Norm; m += new V2(-d.y, d.x) * bend; m = new V2(M.Clamp(m.x, -225, 225), M.Clamp(m.y, -225, 225)); l.Add(Curve(p, m, q, 14)); }
            float b0 = r.Range(70, 260), b1 = -r.Range(70, 260); Road(Bases[0], Bases[1], b0); Road(Bases[0], Bases[1], b1); Road(Bases[0], Bases[2], r.Range(-80, 80)); Road(Bases[1], Bases[2], r.Range(-80, 80)); Far(l, road);
            var w = new List<V2[]>(); if (shape == "rivers") for (int k = 0; k < 3; k++) { float t = r.Range(0, 6.2832f), u = t + 3.1416f + r.Range(-0.9f, 0.9f); var p = V2.FromHeading(t) * 420; var q = V2.FromHeading(u) * 420; var m = new V2(r.Range(-150, 150), r.Range(-150, 150)); var line = Curve(p, m, q, 26); for (int i = 1; i < line.Length - 1; i++) line[i] += new V2(r.Range(-20, 20), r.Range(-20, 20)); w.Add(line); } Far(w, river);
        }
        static V2[] Curve(V2 a, V2 m, V2 b, int n) { var l = new V2[n + 1]; for (int i = 0; i <= n; i++) { float t = i / (float)n; l[i] = a * ((1 - t) * (1 - t)) + m * (2 * t * (1 - t)) + b * (t * t); } return l; }
        /// <summary>How far every place is from the nearest of these lines, on a coarse grid.</summary>
        static void Far(List<V2[]> lines, float[] to)
        {
            float step = 2 * Half / (G - 1); for (int j = 0; j < G; j++) for (int i = 0; i < G; i++)
            {
                var p = new V2(-Half + i * step, -Half + j * step); float best = 1e9f; foreach (var l in lines) for (int k = 0; k + 1 < l.Length; k++) { var d = l[k + 1] - l[k]; var q = p - l[k]; float t = M.Clamp01((q.x * d.x + q.y * d.y) / Math.Max(1e-4f, d.Sq)); best = Math.Min(best, (q - d * t).Sq); }
                to[j * G + i] = Math.Min(900, (float)Math.Sqrt(best));
            }
        }
        static float Read(float[] g, float x, float z)
        {
            float u = M.Clamp((x + Half) / (2 * Half) * (G - 1), 0, G - 1.001f), v = M.Clamp((z + Half) / (2 * Half) * (G - 1), 0, G - 1.001f); int i = (int)u, j = (int)v; u -= i; v -= j; int k = j * G + i; return (g[k] * (1 - u) + g[k + 1] * u) * (1 - v) + (g[k + G] * (1 - u) + g[k + G + 1] * u) * v;
        }
        float Ridge(float x, float z, float f, int at) => 1 - Math.Abs(M.Fbm(x * f + ox, z * f + oz, 4, s + at) * 2 - 1);

        float NewHeight(float x, float z)
        {
            float n = M.Fbm(x * 0.0062f * freq + ox, z * 0.0062f * freq + oz, 5, s), h = 4.8f + (n - 0.42f) * 30, rough = M.Fbm(x * 0.03f, z * 0.03f, 3, s + 9), mount = 0, wet = 1;
            switch (shape)
            {
                case "chain": { float d = (x * axX + z * axZ - axO) / 200; mount = M.Smooth(0.70f, 0.99f, Ridge(x, z, 0.0048f, 5)) * (float)Math.Exp(-d * d * 1.6f); break; }
                case "straits": { float c = Math.Abs(M.Fbm(x * 0.0036f + oz, z * 0.0036f + ox, 4, s + 51) * 2 - 1); wet = M.Smooth(0.035f, 0.13f, c); mount = 0.55f * M.Smooth(0.86f, 0.99f, Ridge(x, z, 0.0055f, 5)); break; }
                case "sea": { float d = Off(x, z, cx, cz, 34); wet = Math.Max(M.Smooth(cr * 0.74f, cr * 1.05f, d), isle > 0 ? 1 - M.Smooth(isle, isle * 2, d) : 0); mount = 0.75f * M.Smooth(0.78f, 0.99f, Ridge(x, z, 0.0052f, 5)) * M.Smooth(cr, cr * 1.4f, d); if (isle > 0) mount = Math.Max(mount, 0.5f * (1 - M.Smooth(0, isle, d))); break; }
                case "rivers": wet = M.Smooth(8, 25, Read(river, x, z) + 9 * (M.Fbm(x * 0.03f + 5, z * 0.03f, 2, s + 61) - 0.5f)); mount = 0.6f * M.Smooth(0.84f, 0.99f, Ridge(x, z, 0.0050f, 5)); break;
                case "mesas": { float t = M.Fbm(x * 0.0085f + oz, z * 0.0085f + ox, 4, s + 71); h = 4.8f + (n - 0.42f) * 14 + (M.Smooth(0.535f, 0.565f, t) * 19 + M.Smooth(0.61f, 0.635f, t) * 17 + M.Smooth(0.69f, 0.71f, t) * 14) * tall; break; }
                case "lakes": wet = M.Smooth(0.36f, 0.44f, M.Fbm(x * 0.0105f + oz, z * 0.0105f + ox, 4, s + 81)); mount = 0.5f * M.Smooth(0.86f, 0.99f, Ridge(x, z, 0.0060f, 5)); break;
                case "crater": { float d = Off(x, z, cx, cz, 16), k = (d - cr) / (d < cr ? 17 : 40); mount = 0.62f * (float)Math.Exp(-k * k) * (0.75f + 0.5f * n); if (d < cr * 0.9f) h = M.Lerp(2.6f + (n - 0.42f) * 10, h, M.Smooth(cr * 0.55f, cr * 0.9f, d)); if (isle > 0) wet = M.Smooth(isle * 0.8f, isle * 1.5f, d); else mount += 0.42f * (float)Math.Exp(-d * d / 900); break; }
                case "fjords": mount = 0.85f * M.Smooth(0.76f, 0.99f, Ridge(x, z, 0.0062f, 5)); break;
            }
            h += mount * tall * (54 + 26 * rough) + M.Fbm(x * 0.03f, z * 0.03f, 3, s + 21) * 2.2f - 1; h = M.Lerp(-5.5f, h, wet);
            // the sea around it all
            float p = Math.Max(Math.Abs(x), Math.Abs(z)), o = Math.Min(Math.Abs(x), Math.Abs(z)); float edge = p + 40 * M.Smooth(0.5f, 1, o / Math.Max(1, p)) + coast * (M.Fbm(x * 0.012f + ox, z * 0.012f + oz, 4, s + 41) - 0.5f) * 2 + bays * Math.Max(0, M.Fbm(x * 0.0052f + oz, z * 0.0052f - ox, 3, s + 43) - 0.40f) * 2.4f - 14; h = M.Lerp(h, -12, M.Smooth(312, 392, edge));
            // the roads: a pass through the hills, a dam through the water
            float far = Read(road, x, z) + 12 * (M.Fbm(x * 0.02f, z * 0.02f, 2, s + 91) - 0.5f) * 2; h = M.Lerp(4.3f + (n - 0.5f) * 8, h, M.Smooth(wide, wide + 30, far));
            foreach (var b in Bases) { float r = (float)Math.Sqrt((x - b.x) * (x - b.x) + (z - b.y) * (z - b.y)); if (r > 170) continue; r += 46 * (M.Fbm(x * 0.017f + oz, z * 0.017f + ox, 3, s + 47) - 0.5f); h = M.Lerp(6.2f + (n - 0.5f) * 3f, h, M.Smooth(68, 122, r)); }
            return h;
        }
        float Off(float x, float z, float ax, float az, float noise) { float dx = x - ax, dz = z - az; return (float)Math.Sqrt(dx * dx + dz * dz) + noise * (M.Fbm(x * 0.012f + 7, z * 0.012f + 2, 3, s + 31) - 0.5f) * 2; }

        /// <summary>Every place that a tank can reach from our base.</summary>
        void Reach()
        {
            reach = new bool[N * N]; var q = new Queue<int>(); int at = Ix(Bases[0].y) * N + Ix(Bases[0].x); reach[at] = true; q.Enqueue(at);
            while (q.Count > 0) { int k = q.Dequeue(), i = k % N, j = k / N; void Go(int a, int b) { if (Drivable(a, b) && !reach[b * N + a]) { reach[b * N + a] = true; q.Enqueue(b * N + a); } } Go(i - 1, j); Go(i + 1, j); Go(i, j - 1); Go(i, j + 1); }
        }
        /// <summary>Can a tank drive from here to there? Always yes on the old map.</summary>
        public bool Reachable(V2 p) => reach == null || reach[Ix(p.y) * N + Ix(p.x)];
        /// <summary>The three can reach each other, and everybody has room to build a town.</summary>
        bool Open() { foreach (var b in Bases) if (!Reachable(b) || Room(b) < 900) return false; return true; }
        /// <summary>How many squares there are to build on around this place.</summary>
        public int Room(V2 b) { int n = 0; for (int j = Ix(b.y - 100); j <= Ix(b.y + 100); j++) for (int i = Ix(b.x - 100); i <= Ix(b.x + 100); i++) if (buildable[j * N + i] && (reach == null || reach[j * N + i]) && V2.Dist(Center(i, j), b) < 100) n++; return n; }
        bool Rich() { foreach (var b in Bases) { int m = 0, q = 0; foreach (var d in deposits) if (V2.Dist(d, b) < 120) m++; foreach (var d in rocks) if (V2.Dist(d, b) < 110) q++; if (m < 5 || q < 3) return false; } return true; }

        void Deposits()
        {
            foreach (var b in Bases)
            {
                float toC = (new V2(0, 0) - b).Heading;
                Add(b + V2.FromHeading(toC + 1.25f) * 44); Add(b + V2.FromHeading(toC - 1.15f) * 47); Add(b + V2.FromHeading(toC + 0.1f) * 62);
                Add(b + V2.FromHeading(toC + 0.75f) * 98); Add(b + V2.FromHeading(toC - 0.7f) * 104);
            }
            var r = new Rng((uint)((seed == Old ? seed : s) * 7919 + 13));
            for (int k = 0; k < 500 && deposits.Count < 25; k++) Add(new V2(r.Range(-300, 300), r.Range(-300, 300)), 58);
            foreach (var b in Bases) { float toC = (new V2(0, 0) - b).Heading; Add(b + V2.FromHeading(toC + 0.62f) * 46, 22, rocks); Add(b + V2.FromHeading(toC - 0.55f) * 52, 22, rocks); Add(b + V2.FromHeading(toC + 2.4f) * 58, 22, rocks); Add(b + V2.FromHeading(toC - 1.7f) * 84, 22, rocks); }
            for (int k = 0; k < 500 && rocks.Count < 22; k++) Add(new V2(r.Range(-300, 300), r.Range(-300, 300)), 40, rocks);
        }

        void Add(V2 p, float apart = 22, List<V2> list = null)
        {
            for (int k = 0; k < 60; k++)
            {
                var q = p + V2.FromHeading(k * 2.4f) * (k * 0.8f);
                int i = Ix(q.x), j = Ix(q.y); var c = Center(i, j); bool ok = Reachable(c);
                for (int a = -2; a <= 2 && ok; a++) for (int b = -2; b <= 2 && ok; b++) ok = Buildable(i + a, j + b);
                if (!ok) continue;
                foreach (var d in deposits) if (V2.Dist(d, c) < apart) { ok = false; break; } foreach (var d in rocks) if (V2.Dist(d, c) < apart) { ok = false; break; }
                foreach (var b in Bases) if (V2.Dist(b, c) < 24) ok = false;
                if (ok) { (list ?? deposits).Add(c); return; }
            }
        }
    }
}
