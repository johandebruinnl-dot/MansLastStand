using System;
using System.Collections.Generic;

namespace MLS.Sim
{
    /// <summary>A* over the 4 metre grid, followed by straightening.</summary>
    public class Pathfinder
    {
        const int N = WorldMap.N; readonly WorldMap map; public readonly int[] block = new int[N * N];
        readonly float[] g = new float[N * N]; readonly int[] from = new int[N * N], stamp = new int[N * N]; int run;
        readonly List<(float f, int n)> heap = new List<(float, int)>(4096);
        public Pathfinder(WorldMap m) { map = m; }
        public bool Free(int i, int j) => map.Drivable(i, j) && block[j * N + i] == 0;
        public bool Free(V2 p) => Free(WorldMap.Ix(p.x), WorldMap.Ix(p.y));

        public V2 Nearest(V2 p)
        {
            int ci = WorldMap.Ix(p.x), cj = WorldMap.Ix(p.y); if (Free(ci, cj)) return p;
            for (int r = 1; r < 40; r++)
            {
                float best = 1e9f; V2 b = p;
                for (int a = -r; a <= r; a++) for (int q = -r; q <= r; q++)
                {
                    if (Math.Max(Math.Abs(a), Math.Abs(q)) != r || !Free(ci + a, cj + q)) continue;
                    var c = WorldMap.Center(ci + a, cj + q); float d = (c - p).Sq; if (d < best) { best = d; b = c; }
                }
                if (best < 1e9f) return b;
            }
            return p;
        }

        public bool Line(V2 a, V2 b)
        {
            float d = V2.Dist(a, b); int n = Math.Max(1, (int)(d / 1.6f)); var side = new V2(-(b - a).Norm.y, (b - a).Norm.x) * 1.7f;
            for (int k = 0; k <= n; k++) { var p = a + (b - a) * (k / (float)n); if (!Free(p) || !Free(p + side) || !Free(p - side)) return false; }
            return true;
        }

        public List<V2> Find(V2 a, V2 b)
        {
            a = Nearest(a); b = Nearest(b); if (Line(a, b)) return new List<V2> { b };
            run++; heap.Clear();
            int s = WorldMap.Ix(a.y) * N + WorldMap.Ix(a.x), e = WorldMap.Ix(b.y) * N + WorldMap.Ix(b.x);
            g[s] = 0; from[s] = -1; stamp[s] = run; Push(H(s, e), s); int best = s; float bestH = H(s, e); int steps = 0;
            while (heap.Count > 0 && steps++ < 30000)
            {
                var (f, n) = Pop(); if (n == e) { best = e; break; }
                int i = n % N, j = n / N; float hn = H(n, e); if (f > g[n] + hn + 0.01f) continue; if (hn < bestH) { bestH = hn; best = n; }
                for (int a1 = -1; a1 <= 1; a1++) for (int b1 = -1; b1 <= 1; b1++)
                {
                    if (a1 == 0 && b1 == 0) continue; int x = i + a1, y = j + b1; if (!Free(x, y)) continue;
                    if (a1 != 0 && b1 != 0 && (!Free(i + a1, j) || !Free(i, j + b1))) continue;
                    int m = y * N + x; float c = g[n] + (a1 != 0 && b1 != 0 ? 1.414f : 1) + (Free(x + 1, y) && Free(x - 1, y) && Free(x, y + 1) && Free(x, y - 1) ? 0 : 0.8f);
                    if (stamp[m] == run && g[m] <= c) continue;
                    stamp[m] = run; g[m] = c; from[m] = n; Push(c + H(m, e), m);
                }
            }
            var raw = new List<V2>(); for (int n = best; n != -1 && raw.Count < 2000; n = from[n]) raw.Add(WorldMap.Center(n % N, n / N));
            raw.Reverse(); if (best == e) raw[raw.Count - 1] = b;
            var path = new List<V2>(); int at = 0; var cur = a;
            while (at < raw.Count - 1)
            {
                int far = at + 1; for (int k = Math.Min(raw.Count - 1, at + 45); k > at + 1; k -= 3) if (Line(cur, raw[k])) { far = k; break; }
                at = far; cur = raw[at]; path.Add(cur);
            }
            if (path.Count == 0) path.Add(raw[raw.Count - 1]);
            return path;
        }
        static float H(int a, int b) { int dx = Math.Abs(a % N - b % N), dy = Math.Abs(a / N - b / N); return Math.Max(dx, dy) + 0.414f * Math.Min(dx, dy); }
        void Push(float f, int n)
        {
            heap.Add((f, n)); int i = heap.Count - 1;
            while (i > 0) { int p = (i - 1) / 2; if (heap[p].f <= heap[i].f) break; (heap[p], heap[i]) = (heap[i], heap[p]); i = p; }
        }
        (float, int) Pop()
        {
            var r = heap[0]; int last = heap.Count - 1; heap[0] = heap[last]; heap.RemoveAt(last); int i = 0;
            while (true) { int l = 2 * i + 1, m = i; if (l < heap.Count && heap[l].f < heap[m].f) m = l; if (l + 1 < heap.Count && heap[l + 1].f < heap[m].f) m = l + 1; if (m == i) break; (heap[m], heap[i]) = (heap[i], heap[m]); i = m; }
            return r;
        }
    }
}
