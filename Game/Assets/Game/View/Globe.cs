using System.Collections.Generic;
using System.Threading.Tasks;
using MLS.Sim;
using UnityEngine;

namespace MLS
{
    /// <summary>
    /// A home world seen from space. Earth has its own painted map; every other world is computed here from its number:
    /// coasts, mountains, dry and green lands, ice, and the lights of the cities at night. The arithmetic runs beside the game, only the last step needs the main thread.
    /// </summary>
    public class Globe
    {
        public const int W = 1024, H = 512; public Color32[] map, relief, lights; public Climate climate; static readonly Dictionary<int, Globe> made = new Dictionary<int, Globe>(); Texture2D tMap, tRelief, tLights;

        static float Hash(int x, int y, int z, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + z * 1440662683 + s * 1274126177); h = (h ^ (h >> 13)) * 1274126177; h ^= h >> 16; return (h & 0xFFFFFF) / 16777216f; } }
        static float Noise(float x, float y, float z, int s)
        {
            int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y), k = Mathf.FloorToInt(z); float u = x - i, v = y - j, w = z - k; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); w = w * w * (3 - 2 * w); float L(float a, float b, float t) => a + (b - a) * t;
            return L(L(L(Hash(i, j, k, s), Hash(i + 1, j, k, s), u), L(Hash(i, j + 1, k, s), Hash(i + 1, j + 1, k, s), u), v), L(L(Hash(i, j, k + 1, s), Hash(i + 1, j, k + 1, s), u), L(Hash(i, j + 1, k + 1, s), Hash(i + 1, j + 1, k + 1, s), u), v), w);
        }
        static float Fbm(Vector3 p, float f, int oct, int s) { float a = 1, n = 0, w = 0; for (int o = 0; o < oct; o++) { n += a * Noise(p.x * f + o * 17.3f, p.y * f + o * 5.1f, p.z * f + o * 9.7f, s + o); w += a; a *= 0.5f; f *= 2.03f; } return n / w; }
        static float S(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }

        /// <summary>The globe of this number and climate; made once, and kept.</summary>
        public static Globe Of(int seed, string climate) { lock (made) if (made.TryGetValue(seed, out var g)) return g; var n = new Globe(seed, Climate.Of(climate)); lock (made) { if (made.Count > 24) made.Clear(); return made[seed] = n; } }
        Globe(int seed, Climate c)
        {
            climate = c; int s = seed * 7 + 1; var height = new float[W * H]; var land = new float[W * H]; var at = new Vector3[W * H]; var r = new Rng((uint)(seed * 9973 + 7)); float size = r.Range(1.25f, 2.1f), share = c.land + r.Range(-0.08f, 0.08f), ice = c.ice + r.Range(-5, 5); var shift = new Vector3(r.Range(-40, 40), r.Range(-40, 40), r.Range(-40, 40));
            Parallel.For(0, H, j =>
            {
                float la = Mathf.PI / 2 - (j + 0.5f) / H * Mathf.PI, y = Mathf.Sin(la), q = Mathf.Cos(la); for (int i = 0; i < W; i++)
                {
                    float lo = (i + 0.5f) / W * 2 * Mathf.PI - Mathf.PI; var p = new Vector3(q * Mathf.Cos(lo), y, q * Mathf.Sin(lo)); int k = (H - 1 - j) * W + i; at[k] = p; var o = p + shift; var bent = o + new Vector3(Fbm(o, 2.6f, 3, s + 50) - 0.5f, Fbm(o, 2.6f, 3, s + 60) - 0.5f, Fbm(o, 2.6f, 3, s + 70) - 0.5f) * 0.75f; height[k] = Fbm(bent, size, 8, s);
                }
            });
            // the sea level that leaves the wanted share of land
            var sorted = new float[W * H / 16]; int m = 0; for (int j = 0; j < H; j += 4) for (int i = 0; i < W; i += 4) sorted[m++] = Mathf.Abs(at[j * W + i].y) < 0.92f ? height[j * W + i] : 0.5f; System.Array.Sort(sorted, 0, m); float sea = sorted[Mathf.Clamp((int)(m * (1 - share)), 0, m - 1)];
            map = new Color32[W * H]; relief = new Color32[W * H]; lights = new Color32[W * H]; var up = new float[W * H];
            Parallel.For(0, H, j =>
            {
                for (int i = 0; i < W; i++)
                {
                    int k = j * W + i; var p = at[k]; var o = p + shift; float deg = Mathf.Abs(Mathf.Asin(Mathf.Clamp(p.y, -1, 1)) * Mathf.Rad2Deg), h = height[k] - sea, l = S(-0.004f, 0.006f, h); land[k] = l; float fine = Fbm(o, 26, 4, s + 90), wet = Fbm(o, 2.8f, 5, s + 100) + 0.20f * Mathf.Exp(-deg * deg / 160) - 0.22f * Mathf.Exp(-(deg - 25) * (deg - 25) / 90), ridge = 1 - Mathf.Abs(Fbm(o, 4.2f, 5, s + 110) * 2 - 1), rise = S(0.78f, 0.98f, ridge) * S(0.0f, 0.05f, h) + S(0.10f, 0.22f, h) * 0.5f;
                    var col = Color.Lerp(c.dry * (0.75f + 0.5f * fine), c.low * (0.6f + 0.8f * fine), S(0.38f, 0.56f, wet)); col = Color.Lerp(col, new Color(.34f, .31f, .28f) * (0.7f + 0.6f * fine), S(0.45f, 0.95f, rise) * 0.75f); float cold = S(ice - 6, ice + 6, deg + (fine - 0.5f) * 22 + (wet - 0.5f) * 20 + rise * 16); col = Color.Lerp(col, new Color(.86f, .90f, .94f), Mathf.Max(cold, S(1.15f, 1.5f, rise + deg / 130))); var w = Color.Lerp(c.sea, c.shelf, S(-0.075f, 0, h) * 0.9f + (fine - 0.5f) * 0.12f); float frozen = S(ice + 8, ice + 14, deg + (fine - 0.5f) * 16); w = Color.Lerp(w, new Color(.80f, .87f, .92f), frozen);
                    float fire = c.glow * l * S(0.80f, 0.93f, 1 - Mathf.Abs(Fbm(o, 7, 4, s + 130) * 2 - 1)) * S(0.50f, 0.62f, Fbm(o, 2, 3, s + 140)); col = Color.Lerp(w, col, l); map[k] = new Color(col.r, col.g, col.b, Mathf.Clamp01((1 - l) * (1 - frozen))); up[k] = l * (0.35f + rise * 1.5f + fine * 0.14f + Mathf.Max(0, h) * 3);
                    float coast = S(0.075f, 0.004f, h) * l, town = S(0.52f, 0.70f, Fbm(o, 5, 3, s + 150)) * (0.25f + coast) * l * (1 - cold) * (1 - S(0.4f, 0.8f, rise)), dot = Hash(i, j, 7, s) < town * 0.14f ? 0.35f + 0.65f * Hash(i, j, 9, s) : 0; float night = Mathf.Clamp01(dot + town * 0.10f); lights[k] = new Color(night + fire * 0.9f, night * 0.74f + fire * 0.22f, night * 0.42f + fire * 0.03f, 1);
                }
            });
            Parallel.For(0, H, j => { for (int i = 0; i < W; i++) { float q = Mathf.Max(0.15f, Mathf.Sqrt(1 - at[j * W + i].y * at[j * W + i].y)); float dx = (up[j * W + (i + 1) % W] - up[j * W + (i + W - 1) % W]) * 1.7f / q, dy = (up[Mathf.Min(H - 1, j + 1) * W + i] - up[Mathf.Max(0, j - 1) * W + i]) * 1.7f; var n = new Vector3(-dx, -dy, 1).normalized; relief[j * W + i] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1); } });
        }
        static Texture2D Put(Color32[] px, bool linear) { var t = new Texture2D(W, H, TextureFormat.RGBA32, true, linear) { wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp, anisoLevel = 6, filterMode = FilterMode.Trilinear }; t.SetPixels32(px); t.Apply(true, false); return t; }
        /// <summary>Paints this globe on a planet's material. Main thread only.</summary>
        public void On(Material m)
        {
            if (tMap == null) { tMap = Put(map, false); tRelief = Put(relief, true); tLights = Put(lights, false); } m.SetTexture("_Map", tMap); m.SetTexture("_MapN", tRelief); m.SetTexture("_Night", tLights); m.SetTexture("_Clouds", Look.Tex("pl_clouds")); m.SetFloat("_NightAmt", 1); m.SetFloat("_Ocean", 1); m.SetFloat("_GlowAmt", 0); m.SetFloat("_RimAmt", 0.85f); m.SetFloat("_CloudAmt", Mathf.Clamp(climate.clouds, 0.35f, 0.9f)); m.SetColor("_Rim", climate.rim); m.SetFloat("_Bump", 1.0f);
        }

        /// <summary>The home world of a game: Earth's own map, or a computed one.</summary>
        public static Material Home(Homeland h) { if (h == null || h.Earth) return new Material(Look.Planet("earth")); var m = new Material(Look.Planet("earth")); Of(h.land, h.climate).On(m); return m; }
        /// <summary>How a world looks from space. Living worlds that are not Earth have a face of their own too.</summary>
        public static Material Of(Game g, int sys, int body, string type) { var d = g.SDef(sys).bodies[body]; if (type != "earth") return new Material(Look.Planet(type)); if (sys == 0 && d.home) return Home(g.Home); var m = new Material(Look.Planet("earth")); int n = 17; foreach (char c in d.name) n = (n * 31 + c) & 0xFFFFF; Of(-1 - n, new[] { "green", "jungle", "teal", "autumn", "violet" }[n % 5]).On(m); if (!d.home) m.SetFloat("_NightAmt", 0); return m; }
    }
}
