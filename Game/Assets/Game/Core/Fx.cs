using System.Collections.Generic;
using UnityEngine;

namespace MLS
{
    /// <summary>Smoke, fire, sparks, beams, rings and bars. All flat quads, collected per picture into one mesh each frame.</summary>
    public class Fx
    {
        public struct P { public Vector3 p, v; public float age, life, s0, s1, rot, spin, drag, rise, len; public Color c0, c1; public byte mode; } // mode 0 faces the camera, 1 flat on the ground, 2 line from p to v, 3 stretched along its speed
        class Batch { public Material mat; public readonly List<P> live = new List<P>(), now = new List<P>(); public Mesh mesh = new Mesh(); public readonly List<Vector3> v = new List<Vector3>(); public readonly List<Color> c = new List<Color>(); public readonly List<Vector2> u = new List<Vector2>(); public readonly List<int> t = new List<int>(); public int max = 3000; }
        readonly Dictionary<string, Batch> all = new Dictionary<string, Batch>(); class Lamp { public Light l; public float life, age, power; } readonly List<Lamp> lamps = new List<Lamp>(); readonly Transform root;
        public Fx(Transform root)
        {
            this.root = root; void B(string k, string tex, bool add, bool over = false, float soft = 0, bool lit = false) { var b = new Batch { mat = Look.Glow(tex, 0, add, Color.white, over, soft) }; b.mesh.MarkDynamic(); if (lit) b.mat.SetVector("_P", new Vector4(1, 0, 0, 0)); all[k] = b; }
            B("smoke", "smoke", false, false, 0.35f, true); B("dark", "smoke", false, false, 0.35f); B("fire", "fire", true, false, 0.35f); B("glow", "glow", true); B("flash", "flash", true); B("star", "star", true); B("ring", "ring", true); B("scorch", "scorch", false); B("beam", "soft", true); B("sel", "ring", false); B("line", "soft", true); B("bar", "white", false, true); B("mark", "ring", true, true); B("dot", "glow", true, true); all["scorch"].mat.renderQueue = 2900; all["sel"].mat.renderQueue = 2950; all["bar"].mat.renderQueue = 3600;
            for (int i = 0; i < 7; i++) { var l = new GameObject("lamp").AddComponent<Light>(); l.transform.SetParent(root); l.type = LightType.Point; l.shadows = LightShadows.None; l.enabled = false; lamps.Add(new Lamp { l = l }); }
        }
        public void Clear() { foreach (var b in all.Values) { b.live.Clear(); b.now.Clear(); } foreach (var l in lamps) { l.l.enabled = false; l.life = 0; } }
        public void Add(string batch, P p) { var b = all[batch]; if (b.live.Count < b.max) b.live.Add(p); }
        public void Now(string batch, P p) => all[batch].now.Add(p);

        // ---------------------------------------------------------------- simple shapes for one frame
        public void Line(string batch, Vector3 a, Vector3 b, float w, Color c, Color? end = null) => Now(batch, new P { p = a, v = b, s0 = w, s1 = w, c0 = c, c1 = end ?? c, mode = 2, life = 1 });
        public void Spot(string batch, Vector3 p, float size, Color c, float rot = 0) => Now(batch, new P { p = p, s0 = size, s1 = size, c0 = c, c1 = c, rot = rot, life = 1 });
        public void Flat(string batch, Vector3 p, float size, Color c, float rot = 0) => Now(batch, new P { p = p, s0 = size, s1 = size, c0 = c, c1 = c, rot = rot, mode = 1, life = 1 });
        public void Bar(Vector3 p, float w, float fill, Color c, float h = 0.5f)
        {
            var r = Look.Cam.transform.right; var a = p - r * w * 0.5f; Line("bar", a - r * 0.1f, a + r * (w + 0.1f), h * 1.5f, new Color(0, 0, 0, 0.62f)); if (fill > 0) Line("bar", a, a + r * w * Mathf.Clamp01(fill), h, c);
        }

        // ---------------------------------------------------------------- effects
        static float R(float a, float b) => Random.Range(a, b); static Vector3 Dir => Random.onUnitSphere;
        public void Lamp_(Vector3 p, Color c, float power, float range, float life) { Lamp best = null; foreach (var l in lamps) if (best == null || l.life - l.age < best.life - best.age) best = l; best.l.transform.position = p; best.l.color = c; best.l.range = range; best.power = power; best.life = life; best.age = 0; best.l.enabled = true; best.l.intensity = power; }
        public void Beam(Vector3 a, Vector3 b, float w, Color c, float life) { Add("beam", new P { p = a, v = b, s0 = w, s1 = w * 0.2f, c0 = c, c1 = c * 0.02f, life = life, mode = 2 }); Add("beam", new P { p = a, v = b, s0 = w * 0.35f, s1 = 0, c0 = Color.white * 2.5f, c1 = c * 0.2f, life = life * 0.8f, mode = 2 }); Add("glow", new P { p = b, s0 = w * 9, s1 = w * 3, c0 = c * 0.8f, c1 = Color.clear, life = life }); Add("glow", new P { p = a, s0 = w * 6, s1 = w * 2, c0 = c * 0.6f, c1 = Color.clear, life = life }); }
        public void Tracer(Vector3 a, Vector3 b, float eta, float w, Color c, float len) { var d = b - a; if (eta < 0.02f) eta = 0.02f; Add("beam", new P { p = a, v = d / eta, s0 = w, s1 = w, len = len, c0 = c, c1 = c, life = eta, mode = 3 }); }
        public void Muzzle(Vector3 p, float s, Color c) { Add("flash", new P { p = p, s0 = s * 2.2f, s1 = s * 1.2f, rot = R(0, 6), c0 = c * 1.5f, c1 = Color.clear, life = 0.07f }); Add("glow", new P { p = p, s0 = s * 4, s1 = s * 2, c0 = c * 0.5f, c1 = Color.clear, life = 0.1f }); }
        public void Sparks(Vector3 p, int n, float speed, Color c, float size = 0.12f, float gravity = -14) { for (int i = 0; i < n; i++) Add("beam", new P { p = p, v = Dir * speed * R(0.3f, 1) + Vector3.up * (gravity < 0 ? speed * 0.4f : 0), s0 = size, s1 = size * 0.3f, len = size * 7, rise = gravity, c0 = c * 2, c1 = c * 0.1f, life = R(0.25f, 0.8f), mode = 3, drag = 0.7f }); }
        public void Smoke(Vector3 p, float s, Color c, float life, Vector3 v, float grow = 3, string b = "smoke") => Add(b, new P { p = p, v = v, s0 = s, s1 = s * grow, rot = R(0, 6), spin = R(-0.3f, 0.3f), drag = 0.35f, c0 = c, c1 = new Color(c.r, c.g, c.b, 0), life = life });
        public void Fire(Vector3 p, float s, float life, Vector3 v) => Add("fire", new P { p = p, v = v, s0 = s * 0.6f, s1 = s * 1.3f, rot = R(0, 6), spin = R(-1, 1), c0 = new Color(1.6f, 1.0f, 0.55f, 1), c1 = new Color(0.8f, 0.15f, 0.02f, 0), life = life, drag = 0.5f });
        /// <summary>Explosion on the ground, s about the radius in metres.</summary>
        public void Boom(Vector3 p, float s, bool scorch = true)
        {
            Add("flash", new P { p = p, s0 = s * 2.5f, s1 = s * 4, rot = R(0, 6), c0 = new Color(2.4f, 1.7f, 1.0f, 1), c1 = Color.clear, life = 0.12f }); Add("glow", new P { p = p, s0 = s * 6, s1 = s * 3, c0 = new Color(1.2f, 0.6f, 0.22f, 0.8f), c1 = Color.clear, life = 0.35f }); int n = Mathf.Clamp((int)(5 + s * 3), 5, 26);
            for (int i = 0; i < n; i++) { var d = Dir; d.y = Mathf.Abs(d.y); Fire(p + d * s * 0.3f, s * R(0.7f, 1.3f), R(0.35f, 0.8f), d * s * R(0.8f, 2.2f)); Smoke(p + d * s * 0.4f, s * R(0.6f, 1.0f), new Color(0.10f, 0.095f, 0.09f, 0.75f), R(1.2f, 3.2f), d * s * R(0.5f, 1.3f) + Vector3.up * s * R(0.4f, 1.1f), 2.6f); }
            Sparks(p, (int)(6 + s * 5), 6 + s * 5, new Color(1.6f, 0.8f, 0.3f, 1), 0.05f + s * 0.035f); if (s > 1.4f) Lamp_(p + Vector3.up * s, new Color(1, 0.6f, 0.3f), s * s * 26, s * 14, 0.45f); if (scorch) Add("scorch", new P { p = p + Vector3.up * 0.25f, s0 = s * 3, s1 = s * 3, rot = R(0, 6), c0 = new Color(0, 0, 0, 0.8f), c1 = new Color(0, 0, 0, 0), life = 40, mode = 1 });
        }
        public void Dust(Vector3 p, float s) => Smoke(p, s, new Color(0.42f, 0.36f, 0.27f, 0.20f), R(0.8f, 1.6f), new Vector3(R(-0.5f, 0.5f), R(0.3f, 1), R(-0.5f, 0.5f)), 3.2f);
        /// <summary>Explosion in space: no smoke columns, a flash, a shock ring and glowing pieces.</summary>
        public void SpaceBoom(Vector3 p, float s, Color tint, bool ring = true)
        {
            Add("flash", new P { p = p, s0 = s * 2, s1 = s * 5, rot = R(0, 6), c0 = new Color(2.6f, 2.2f, 1.8f, 1), c1 = Color.clear, life = 0.22f }); Add("glow", new P { p = p, s0 = s * 7, s1 = s * 4, c0 = tint * 1.3f, c1 = Color.clear, life = 0.7f }); float near = Mathf.Clamp01((p - Look.Cam.transform.position).magnitude / (s * 16) - 0.6f); if (ring && near > 0.05f) Add("ring", new P { p = p, s0 = s * 0.5f, s1 = s * 9, c0 = tint * 0.75f * near, c1 = Color.clear, life = 0.9f, rot = R(0, 6) }); int n = Mathf.Clamp((int)(6 + s * 0.7f), 6, 30);
            for (int i = 0; i < n; i++) { var d = Dir; Fire(p + d * s * 0.35f, s * R(0.5f, 1.2f), R(0.5f, 1.4f), d * s * R(0.3f, 1.1f)); Smoke(p + d * s * 0.4f, s * R(0.4f, 0.8f), new Color(0.05f, 0.045f, 0.05f, 0.55f), R(1.2f, 2.8f), d * s * R(0.2f, 0.8f), 2.2f, "dark"); } Sparks(p, Mathf.Clamp((int)(8 + s), 8, 60), s * 3.2f, new Color(1.6f, 0.9f, 0.4f, 1), 0.05f + s * 0.02f, 0); Lamp_(p, new Color(1, 0.7f, 0.4f), s * s * 40, s * 22, 0.7f);
        }

        // ---------------------------------------------------------------- drawing
        public void Draw(float dt)
        {
            foreach (var l in lamps) if (l.l.enabled) { l.age += dt; if (l.age >= l.life) l.l.enabled = false; else { float k = 1 - l.age / l.life; l.l.intensity = l.power * k * k; } }
            var ct = Look.Cam.transform; Vector3 cr = ct.right, cu = ct.up, cp = ct.position;
            foreach (var b in all.Values)
            {
                for (int i = b.live.Count - 1; i >= 0; i--) { var p = b.live[i]; p.age += dt; if (p.age >= p.life) { b.live[i] = b.live[b.live.Count - 1]; b.live.RemoveAt(b.live.Count - 1); continue; } if (p.mode != 2) { p.p += p.v * dt; p.v *= Mathf.Exp(-p.drag * dt); p.v.y += p.rise * dt; } p.rot += p.spin * dt; b.live[i] = p; }
                if (b.live.Count + b.now.Count == 0) continue; b.v.Clear(); b.c.Clear(); b.u.Clear(); b.t.Clear(); foreach (var p in b.live) Put(b, p, cr, cu, cp); foreach (var p in b.now) Put(b, p, cr, cu, cp); b.now.Clear();
                b.mesh.Clear(); b.mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; b.mesh.SetVertices(b.v); b.mesh.SetColors(b.c); b.mesh.SetUVs(0, b.u); b.mesh.SetTriangles(b.t, 0, false); b.mesh.bounds = new Bounds(cp, Vector3.one * 20000); Graphics.RenderMesh(new RenderParams(b.mat) { worldBounds = b.mesh.bounds, layer = 0, camera = Look.Cam }, b.mesh, 0, Matrix4x4.identity);
            }
        }
        static void Put(Batch b, P p, Vector3 cr, Vector3 cu, Vector3 cp)
        {
            float t = p.age / p.life; float s = Mathf.Lerp(p.s0, p.s1, 1 - (1 - t) * (1 - t)) * 0.5f; var c = Color.Lerp(p.c0, p.c1, t); int i = b.v.Count; Vector3 x, y;
            if (p.mode >= 2)
            {
                Vector3 a = p.p, e = p.mode == 2 ? p.v : p.p - p.v.normalized * p.len; var side = Vector3.Cross(e - a, cp - (a + e) * 0.5f).normalized * s; b.v.Add(a - side); b.v.Add(a + side); b.v.Add(e + side); b.v.Add(e - side); if (p.mode == 2 && p.age == 0) { b.c.Add(p.c0); b.c.Add(p.c0); b.c.Add(p.c1); b.c.Add(p.c1); } else { var tail = p.mode == 3 ? new Color(c.r, c.g, c.b, 0) : c; b.c.Add(c); b.c.Add(c); b.c.Add(tail); b.c.Add(tail); }
            }
            else
            {
                float cs = Mathf.Cos(p.rot) * s, sn = Mathf.Sin(p.rot) * s; if (p.mode == 1) { x = new Vector3(cs, 0, sn); y = new Vector3(-sn, 0, cs); } else { x = cr * cs + cu * sn; y = cu * cs - cr * sn; } b.v.Add(p.p - x - y); b.v.Add(p.p + x - y); b.v.Add(p.p + x + y); b.v.Add(p.p - x + y); b.c.Add(c); b.c.Add(c); b.c.Add(c); b.c.Add(c);
            }
            b.u.Add(new Vector2(0, 0)); b.u.Add(new Vector2(1, 0)); b.u.Add(new Vector2(1, 1)); b.u.Add(new Vector2(0, 1)); b.t.Add(i); b.t.Add(i + 2); b.t.Add(i + 1); b.t.Add(i); b.t.Add(i + 3); b.t.Add(i + 2);
        }
    }
}
