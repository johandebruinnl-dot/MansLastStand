using System.Collections.Generic;
using MLS.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace MLS
{
    /// <summary>The land: height mesh, sea, forests, rocks and metal deposits.</summary>
    public class Ground
    {
        const int HN = 401, CH = 8, Q = 50; const float Step = 2, Half = WorldMap.Half; public readonly WorldMap map; readonly float[] h = new float[HN * HN]; readonly Color[] col = new Color[HN * HN]; readonly Mesh[] chunks = new Mesh[CH * CH]; readonly HashSet<int> dirty = new HashSet<int>(); public readonly Transform root; readonly Material mat; readonly Climate clim; readonly bool old; readonly int woods;
        class Plant { public Vector3 p; public Matrix4x4 m; public Batch b; public int i; public bool gone; } class Batch { public Mesh mesh; public Material[] mats; public List<Matrix4x4> list = new List<Matrix4x4>(); public Matrix4x4[] arr; public Bounds bounds; public bool dirty = true; public bool shadows = true; } readonly List<Batch> batches = new List<Batch>(); readonly Dictionary<int, List<Plant>> cells = new Dictionary<int, List<Plant>>(); readonly List<(V2 p, ModelView v)> ore = new List<(V2, ModelView)>();
        public int Trees;

        public Ground(WorldMap map, Transform parent, string climate = "green")
        {
            this.map = map; clim = Climate.Of(climate); old = map.seed == WorldMap.Old; woods = old ? 77 : map.seed * 13 + 5; root = new GameObject("Ground").transform; root.SetParent(parent, false); mat = new Material(Look.Sh("Terrain")); foreach (var n in new[] { "Grass", "Dirt", "Rock", "Sand", "Snow" }) { mat.SetTexture("_" + n, Look.Tex(n.ToLower())); if (n != "Snow") mat.SetTexture("_" + n + "N", Look.Tex(n.ToLower() + "_n")); }
            mat.SetVector("_GrassT", clim.grass); mat.SetVector("_DirtT", clim.dirt); mat.SetVector("_SandT", clim.sand); mat.SetVector("_RockT", clim.rock); mat.SetVector("_SnowAt", new Vector4(clim.snowFrom, clim.snowTo, clim.bare, 0));
            for (int j = 0; j < HN; j++) for (int i = 0; i < HN; i++)
            {
                float x = -Half + i * Step, z = -Half + j * Step; h[j * HN + i] = map.Height(x, z); float d = 0; foreach (var b in map.Bases) d = Mathf.Max(d, Mathf.SmoothStep(1, 0, (V2.Dist(b, new V2(x, z)) - 16) / 46)); foreach (var b in map.deposits) d = Mathf.Max(d, Mathf.SmoothStep(1, 0, (V2.Dist(b, new V2(x, z)) - 4) / 9)); foreach (var b in map.rocks) d = Mathf.Max(d, 0.8f * Mathf.SmoothStep(1, 0, (V2.Dist(b, new V2(x, z)) - 3) / 8)); col[j * HN + i] = new Color(d, Forest(x, z), 0, 1);
            }
            for (int c = 0; c < CH * CH; c++) { var g = new GameObject("land"); g.transform.SetParent(root, false); chunks[c] = new Mesh(); g.AddComponent<MeshFilter>().sharedMesh = chunks[c]; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; Rebuild(c, true); }
            var sea = new GameObject("sea"); sea.transform.SetParent(root, false); var sm = new Mesh(); const float S = 5000; sm.vertices = new[] { new Vector3(-S, 0, -S), new Vector3(S, 0, -S), new Vector3(S, 0, S), new Vector3(-S, 0, S) }; sm.triangles = new[] { 0, 2, 1, 0, 3, 2 }; sm.RecalculateNormals(); sea.AddComponent<MeshFilter>().sharedMesh = sm; var sr = sea.AddComponent<MeshRenderer>(); var w = new Material(Look.Sh("Water")); w.SetTexture("_WaveN", Look.Tex("waves_n")); w.SetVector("_Deep", clim.deep); w.SetVector("_Shallow", clim.shallow); sr.sharedMaterial = w; sr.shadowCastingMode = ShadowCastingMode.Off;
            Plants(); foreach (var d in map.deposits) { var v = ModelLib.Spawn("deposit", 0, root); v.transform.localPosition = On(d); v.transform.localRotation = Quaternion.Euler(0, d.x * 7, 0); ore.Add((d, v)); } foreach (var d in map.rocks) { var v = ModelLib.Spawn("rocks", 0, root); v.transform.localPosition = On(d); v.transform.localRotation = Quaternion.Euler(0, d.x * 7, 0); ore.Add((d, v)); }
        }
        float Forest(float x, float z) => M.Smooth(0.50f, 0.62f, M.Fbm(x * 0.011f + 3, z * 0.011f + 8, 3, woods) + (old ? 0 : Mathf.Clamp((clim.forest - 1) * 0.06f, -0.03f, 0.06f)));

        // ---------------------------------------------------------------- height
        float At(int i, int j) => h[Mathf.Clamp(j, 0, HN - 1) * HN + Mathf.Clamp(i, 0, HN - 1)];
        public float Height(float x, float z) { float u = (x + Half) / Step, v = (z + Half) / Step; int i = Mathf.FloorToInt(u), j = Mathf.FloorToInt(v); u -= i; v -= j; return Mathf.Lerp(Mathf.Lerp(At(i, j), At(i + 1, j), u), Mathf.Lerp(At(i, j + 1), At(i + 1, j + 1), u), v); }
        public Vector3 On(V2 p, float up = 0) => new Vector3(p.x, Mathf.Max(0, Height(p.x, p.y)) + up, p.y);
        public Vector3 Normal(float x, float z) { const float e = 1.6f; return new Vector3(Height(x - e, z) - Height(x + e, z), 2 * e, Height(x, z - e) - Height(x, z + e)).normalized; }
        public bool Ray(Ray r, out Vector3 p)
        {
            float t = 0; p = r.origin; if (r.direction.y > -0.01f) return false; for (int k = 0; k < 700; k++) { p = r.origin + r.direction * t; float g = Mathf.Max(0, Height(p.x, p.z)); if (p.y <= g + 0.02f) return true; t += Mathf.Max(0.25f, (p.y - g) * 0.45f); if (t > 5000) return false; } return true;
        }
        /// <summary>Levels the ground for a building; earth is piled up or cut away around it.</summary>
        public float Flatten(V2 c, int size)
        {
            float r = size * 2 + 1.2f, soft = 6; float y = Height(c.x, c.y); int i0 = (int)((c.x - r - soft + Half) / Step), i1 = (int)((c.x + r + soft + Half) / Step) + 1, j0 = (int)((c.y - r - soft + Half) / Step), j1 = (int)((c.y + r + soft + Half) / Step) + 1;
            for (int j = Mathf.Max(0, j0); j <= Mathf.Min(HN - 1, j1); j++) for (int i = Mathf.Max(0, i0); i <= Mathf.Min(HN - 1, i1); i++)
            {
                float dx = Mathf.Max(0, Mathf.Abs(-Half + i * Step - c.x) - r), dz = Mathf.Max(0, Mathf.Abs(-Half + j * Step - c.y) - r); float d = Mathf.Sqrt(dx * dx + dz * dz) / soft; if (d > 1) continue; int k = j * HN + i; float a = 1 - Mathf.SmoothStep(0, 1, d); h[k] = Mathf.Lerp(h[k], y, a); var q = col[k]; q.r = Mathf.Max(q.r, a * 0.95f); col[k] = q; dirty.Add(Mathf.Min(CH - 1, j / Q) * CH + Mathf.Min(CH - 1, i / Q)); dirty.Add(Mathf.Min(CH - 1, Mathf.Max(0, j - 1) / Q) * CH + Mathf.Min(CH - 1, Mathf.Max(0, i - 1) / Q));
            }
            Clear(c, size * 2 + 3); foreach (var o in ore) if (V2.Dist(o.p, c) < size * 2 + 3) o.v.Show(false); return y;
        }
        public void ShowOre(V2 c) { foreach (var o in ore) if (V2.Dist(o.p, c) < 9) o.v.Show(true); }
        void Rebuild(int c, bool first)
        {
            int cx = c % CH * Q, cz = c / CH * Q, n = Q + 1; var v = new Vector3[n * n]; var nn = new Vector3[n * n]; var cc = new Color[n * n]; for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) { int a = cx + i, b = cz + j; v[j * n + i] = new Vector3(-Half + a * Step, At(a, b), -Half + b * Step); nn[j * n + i] = new Vector3(At(a - 1, b) - At(a + 1, b), 2 * Step, At(a, b - 1) - At(a, b + 1)).normalized; cc[j * n + i] = col[b * HN + a]; }
            var m = chunks[c]; m.vertices = v; m.normals = nn; m.colors = cc; if (first) { var t = new int[Q * Q * 6]; int k = 0; for (int j = 0; j < Q; j++) for (int i = 0; i < Q; i++) { int a = j * n + i; t[k++] = a; t[k++] = a + n; t[k++] = a + 1; t[k++] = a + 1; t[k++] = a + n; t[k++] = a + n + 1; } m.triangles = t; } m.RecalculateBounds();
        }

        // ---------------------------------------------------------------- trees and rocks
        void Plants()
        {
            var r = new Rng(old ? 4711u : (uint)(map.seed * 53 + 9)); const int G = 6; var by = new Dictionary<string, Batch>(); string[] ids = { "oak0", "oak1", "fir0", "fir1", "rock0", "rock1", "rock2" };
            for (float z = -Half + 6; z < Half - 6; z += 4.6f) for (float x = -Half + 6; x < Half - 6; x += 4.6f)
            {
                float px = x + r.Range(-2, 2), pz = z + r.Range(-2, 2), roll = r.F(); float y = Height(px, pz); if (y < 1.0f) continue; float slope = map.Slope(px, pz); var p = new V2(px, pz); float near = 999; foreach (var b in map.Bases) near = Mathf.Min(near, V2.Dist(b, p)); float dep = 999; foreach (var d in map.deposits) dep = Mathf.Min(dep, V2.Dist(d, p)); foreach (var d in map.rocks) dep = Mathf.Min(dep, V2.Dist(d, p)); if (near < 44 || dep < 13) continue;
                float f = Forest(px, pz); string id = null; float s = 1; if (y > 2.4f && y < 40 && slope < 0.55f && roll < f * 0.62f * Mathf.Min(1.15f, clim.forest) * Mathf.Clamp01((near - 40) / 50) + 0.010f * Mathf.Min(1.5f, clim.forest)) { bool fir = y + M.Noise(px * 0.02f, pz * 0.02f, 5) * 16 > clim.firs; id = (fir ? "fir" : "oak") + r.Int(2); s = r.Range(0.65f, 1.15f) * clim.big; } else if (roll > 0.988f - Mathf.Clamp01(slope) * 0.06f && slope < 1.3f) { id = "rock" + r.Int(3); s = r.Range(0.35f, 1.0f) * (slope > 0.4f ? 1.8f : 1); } if (id == null) continue;
                int gx = Mathf.Clamp((int)((px + Half) / (2 * Half) * G), 0, G - 1), gz = Mathf.Clamp((int)((pz + Half) / (2 * Half) * G), 0, G - 1); var part = ModelLib.Get(id).parts[0]; string key = id + gx + "," + gz; if (!by.TryGetValue(key, out var bt)) { bt = new Batch { mesh = part.mesh, mats = new Material[part.mats.Length], bounds = new Bounds(new Vector3(px, y, pz), Vector3.one * 20) }; for (int i = 0; i < bt.mats.Length; i++) bt.mats[i] = Leaf(part.mats[i]); by[key] = bt; batches.Add(bt); }
                var pos = new Vector3(px, y - (id[0] == 'r' ? 0.25f * s : 0), pz); var pl = new Plant { p = pos, m = Matrix4x4.TRS(pos, Quaternion.Euler(0, r.Range(0, 360), 0), Vector3.one * s), b = bt, i = bt.list.Count }; bt.list.Add(pl.m); bt.bounds.Encapsulate(new Bounds(pos + Vector3.up * 5, Vector3.one * 14)); int cell = Cell(px, pz); if (!cells.TryGetValue(cell, out var l)) cells[cell] = l = new List<Plant>(); l.Add(pl); if (id[0] != 'r') Trees++;
            }
        }
        /// <summary>Leaves and needles have the colour of the climate; everything else is as it always was.</summary>
        Material Leaf(string n) { var m = Look.Mat(n, 0); var c = n == "leaf" ? clim.leaf : n == "needle" ? clim.needle : n == "rock" ? clim.rock : default; if (c.a <= 0 || n == "rock") return m; if (own.TryGetValue(n, out var had)) return had; m = new Material(m); m.SetVector("_Hue", c); return own[n] = m; } readonly Dictionary<string, Material> own = new Dictionary<string, Material>();
        static int Cell(float x, float z) => (int)((z + Half) / 10) * 1000 + (int)((x + Half) / 10);
        public int Clear(V2 c, float radius)
        {
            int n = 0; for (float z = c.y - radius - 10; z <= c.y + radius + 10; z += 10) for (float x = c.x - radius - 10; x <= c.x + radius + 10; x += 10) if (cells.TryGetValue(Cell(x, z), out var l)) for (int i = l.Count - 1; i >= 0; i--) { var p = l[i]; if (Mathf.Abs(p.p.x - c.x) > radius || Mathf.Abs(p.p.z - c.y) > radius) continue; p.b.list[p.i] = Matrix4x4.Scale(Vector3.zero); p.b.dirty = true; l.RemoveAt(i); n++; } return n;
        }

        public void Grid(bool on, Vector3 c) { mat.SetFloat("_GridOn", on ? 1 : 0); mat.SetVector("_BuildCentre", c); }
        public void Draw()
        {
            if (dirty.Count > 0) { foreach (int c in dirty) Rebuild(c, false); dirty.Clear(); }
            foreach (var b in batches) { if (b.dirty) { b.arr = b.list.ToArray(); b.dirty = false; } for (int i = 0; i < b.mats.Length; i++) { var rp = new RenderParams(b.mats[i]) { worldBounds = b.bounds, shadowCastingMode = ShadowCastingMode.On, receiveShadows = true, camera = null }; for (int k = 0; k < b.arr.Length; k += 450) Graphics.RenderMeshInstanced(rp, b.mesh, i, b.arr, Mathf.Min(450, b.arr.Length - k), k); } }
        }
    }
}
