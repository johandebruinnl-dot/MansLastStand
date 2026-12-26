using System.Collections.Generic;
using System.Linq;
using MLS.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MLS
{
    /// <summary>A base on another world, seen from the ground: the hub in the middle, homes around it, and seven places for buildings.</summary>
    public partial class BaseView
    {
        class Place { public string sig = "?"; public ModelView v, tube; public Vector3 p; public Quaternion q; }
        public int Sys = -1, Body = -1, SelSlot = -1, HoverSlot = -1; public readonly Rig rig = new Rig { min = 20, max = 210, smooth = 5, lowPitch = 3, highPitch = 80 }; public readonly Transform root; readonly Game g; readonly Fx fx; Transform holder; Place[] places; readonly List<ModelView> habs = new List<ModelView>(); ModelView core; ShipView lander; float land, rest; Vector2 down; Matrix4x4[][] stones; Material stoneMat; Transform planet; Color starC; string type = ""; float[] rx, rz, rr, rd;
        public BaseView(Game g, Fx fx, Transform parent, bool gate = false) { this.g = g; this.fx = fx; Gate = gate; root = new GameObject(gate ? "Gate" : "Base").transform; root.SetParent(parent, false); root.gameObject.SetActive(false); }
        public Colony C => Sys < 0 ? null : g.ColonyAt(Sys, Body); BodyDef D => g.SDef(Sys).bodies[Body];
        public void Leave() => root.gameObject.SetActive(false); public void Destroy() => Object.Destroy(root.gameObject);
        public void Enter(int sys, int body)
        {
            root.gameObject.SetActive(true); if (sys != Sys || body != Body || type != g.WorldType(sys, body)) Load(sys, body); Look.World(type, starC, SystemView.Tint(sys)); rig.Set(new Vector3(0, 7, 0), 24, 7, 150); rig.wantPitch = 15; rig.wantDist = 82; SelSlot = -1; if (Gate) { rig.Set(new Vector3(0, 7.5f, 0), 34, 6, 90); rig.wantYaw = 22; rig.wantPitch = 7; rig.wantDist = 46; }
        }

        // ---------------------------------------------------------------- the land
        static readonly Dictionary<string, float[]> Dust = new Dictionary<string, float[]>
        {
            ["moon"] = new[] { .20f, .195f, .19f, .43f, .42f, .40f, .30f, .29f, .28f }, ["barren"] = new[] { .23f, .19f, .155f, .47f, .40f, .33f, .33f, .28f, .23f }, ["desert"] = new[] { .30f, .125f, .06f, .58f, .30f, .165f, .36f, .19f, .12f }, ["ice"] = new[] { .42f, .52f, .62f, .80f, .87f, .93f, .46f, .54f, .62f }, ["lava"] = new[] { .055f, .050f, .050f, .15f, .12f, .11f, .10f, .085f, .08f }, ["toxic"] = new[] { .26f, .19f, .09f, .50f, .40f, .21f, .30f, .24f, .15f },
            ["ocean"] = new[] { .33f, .28f, .19f, .60f, .53f, .38f, .30f, .28f, .25f }, ["earth"] = new[] { .12f, .16f, .06f, .30f, .30f, .15f, .30f, .28f, .25f }, ["hive"] = new[] { .09f, .045f, .09f, .20f, .10f, .17f, .16f, .09f, .15f }, ["bloom"] = new[] { .075f, .125f, .035f, .20f, .25f, .085f, .27f, .24f, .25f }
        };
        bool Island => type == "ocean" || type == "earth";
        float Height(float x, float z, out Color c)
        {
            float r = Mathf.Sqrt(x * x + z * z), open = Mathf.SmoothStep(0, 1, (r - 40) / 40), y = open * ((M.Fbm(x * .011f + Sys * 3 + 7, z * .011f + Body * 5, 4, 91) - .5f) * 15 + (M.Fbm(x * .06f, z * .06f, 3, 17) - .5f) * 1.6f), rim = 0, deep = 0; bool smooth = type == "ocean" || type == "toxic";
            float hill = M.Fbm(x * .0062f + 11 + Sys, z * .0062f + Body, 5, 33); hill = 1 - Mathf.Abs(hill - .5f) * 2.6f; float far = Mathf.SmoothStep(0, 1, (r - 130) / 330); if (!Island) y += far * Mathf.Max(0, hill * hill) * (type == "ice" ? 38 : type == "toxic" ? 30 : 58); else y -= Mathf.SmoothStep(0, 1, (r - 78 - 26 * M.Noise(x * .012f + 4, z * .012f, 5)) / 90) * 26;
            for (int i = 0; i < rx.Length; i++) { float d = Mathf.Sqrt((x - rx[i]) * (x - rx[i]) + (z - rz[i]) * (z - rz[i])) / rr[i]; if (d > 2.4f) continue; float k = rd[i]; if (d < 1) { y += (d * d * d * 1.25f - 1) * k; deep = Mathf.Max(deep, (1 - d * d) * .9f); } else y += k * .25f * Mathf.Exp(-(d - 1) * 4.5f); rim = Mathf.Max(rim, Mathf.Exp(-Mathf.Abs(d - 1.05f) * 3)); }
            float ang = Mathf.Atan2(z, x), spoke = 99; for (int i = 0; i < 7; i++) { float a = Mathf.DeltaAngle(ang * Mathf.Rad2Deg, 360f / 7 * i + 90) * Mathf.Deg2Rad; spoke = Mathf.Min(spoke, Mathf.Abs(a) * r); } float worn = Mathf.Max(Mathf.SmoothStep(1, 0, (r - 12) / 14), Mathf.SmoothStep(1, 0, (Mathf.Abs(r - 25) - 5) / 6) * Mathf.SmoothStep(1, 0, (spoke - 5) / 6)); worn = Mathf.Max(worn, .8f * Mathf.SmoothStep(1, 0, (Mathf.Abs(r - 35) - 1.1f) / 1.5f)); if (Gate) worn = Mathf.Max(Mathf.SmoothStep(1, 0, (r - 13) / 12), z < 0 ? .85f * Mathf.SmoothStep(1, 0, (Mathf.Abs(x - z * -.45f) - 3.2f) / 3f) * Mathf.SmoothStep(1, 0, (r - 30) / 10) : 0);
            c = new Color(rim, Mathf.Clamp01(worn), smooth ? 0 : Mathf.Clamp01(deep), 1); return y;
        }
        void Load(int sys, int body)
        {
            if (holder != null) Object.Destroy(holder.gameObject); Sys = sys; Body = body; holder = new GameObject("w" + sys + "_" + body).transform; holder.SetParent(root, false); type = g.WorldType(sys, body); starC = Look.StarColor(g.SDef(sys).star); habs.Clear(); lander = null; land = rest = 0; var r = new Rng((uint)(sys * 911 + body * 37 + 3));
            int n = type == "moon" || type == "barren" ? 34 : type == "ice" || type == "desert" || type == "lava" ? 16 : 0; rx = new float[n]; rz = new float[n]; rr = new float[n]; rd = new float[n]; for (int i = 0; i < n; i++) { rr[i] = i < 5 ? r.Range(24, 52) : r.Range(3.5f, 15); float a = r.Range(0, 6.283f), q = r.Range(52, i < 5 ? 260 : 240) + rr[i] * 1.2f; rx[i] = Mathf.Cos(a) * q; rz[i] = Mathf.Sin(a) * q; rd[i] = rr[i] * r.Range(.16f, .27f); }
            const int S = 192, R = 120; var vs = new Vector3[(S + 1) * (R + 1)]; var cs = new Color[vs.Length]; for (int j = 0; j <= R; j++) { float q = Mathf.Pow(j / (float)R, 2.1f) * 1500 + j * .42f; for (int i = 0; i <= S; i++) { float a = i * Mathf.PI * 2 / S, x = Mathf.Cos(a) * q, z = Mathf.Sin(a) * q; vs[j * (S + 1) + i] = new Vector3(x, Height(x, z, out var c), z); cs[j * (S + 1) + i] = c; } }
            var tr = new int[S * R * 6]; int k = 0; for (int j = 0; j < R; j++) for (int i = 0; i < S; i++) { int a = j * (S + 1) + i, b = a + S + 1; tr[k++] = a; tr[k++] = a + 1; tr[k++] = b; tr[k++] = a + 1; tr[k++] = b + 1; tr[k++] = b; } var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = vs, colors = cs, triangles = tr }; m.RecalculateNormals(); var ns = m.normals; for (int j = 0; j <= R; j++) { int a = j * (S + 1), b = a + S; var q = (ns[a] + ns[b]).normalized; ns[a] = ns[b] = q; } m.normals = ns; m.RecalculateBounds();
            if (!Dust.TryGetValue(type, out var du)) du = Dust["barren"]; var mat = new Material(Look.Sh("Regolith")); mat.SetTexture("_Rock", Look.Tex("rock")); mat.SetTexture("_RockN", Look.Tex("rock_n")); mat.SetTexture("_Sand", Look.Tex("sand")); mat.SetTexture("_SandN", Look.Tex("sand_n")); mat.SetColor("_Low", new Color(du[0], du[1], du[2])); mat.SetColor("_High", new Color(du[3], du[4], du[5])); mat.SetColor("_Stone", new Color(du[6], du[7], du[8])); mat.SetFloat("_Wet", type == "ice" ? .8f : 0); mat.SetFloat("_Lava", type == "lava" ? 1 : type == "hive" ? .25f : 0); var land_ = ModelLib.Shape(m, mat, holder, "land"); land_.receiveShadows = true; land_.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            if (Island) { var w = new Material(Look.Sh("Water")); w.SetTexture("_WaveN", Look.Tex("waves_n")); const float W = 3000; var wm = new Mesh { vertices = new[] { new Vector3(-W, 0, -W), new Vector3(W, 0, -W), new Vector3(W, 0, W), new Vector3(-W, 0, W) }, triangles = new[] { 0, 2, 1, 0, 3, 2 } }; wm.RecalculateNormals(); ModelLib.Shape(wm, w, holder, "sea").transform.localPosition = new Vector3(0, -5, 0); }
            stoneMat = new Material(Look.Mat("rock", 0)); stoneMat.SetColor("_Color", new Color(du[6], du[7], du[8]) * 1.05f); stones = new Matrix4x4[3][]; for (int t = 0; t < 3; t++) { var l = new List<Matrix4x4>(); for (int i = 0; i < 260 && l.Count < 220; i++) { float a = r.Range(0, 6.283f), q = 44 + 210 * Mathf.Pow(r.F(), 1.6f), x = Mathf.Cos(a) * q, z = Mathf.Sin(a) * q, y = Height(x, z, out _); if (Island && y < -4.5f) continue; float s = r.Range(.12f, .42f) * (r.Chance(.07f) ? 3 : 1); l.Add(Matrix4x4.TRS(new Vector3(x, y - s * .3f, z), Quaternion.Euler(r.Range(0, 360), r.Range(0, 360), 0), Vector3.one * s)); } stones[t] = l.ToArray(); }
            planet = null; if (D.moonOf >= 0) { var pd = g.SDef(sys).bodies[D.moonOf]; var pm = Globe.Of(g, sys, D.moonOf, pd.type); var dir = new Vector3(.62f, .225f, 1).normalized; pm.SetVector("_SunPos", new Vector4(-.60f, .30f, -.42f, 0)); var ps = ModelLib.Shape(ModelLib.Sphere, pm, holder, "planet").transform; ps.localPosition = dir * 1900; ps.localScale = Vector3.one * (pd.type == "earth" ? 150 : 330); ps.localRotation = Quaternion.Euler(14, 40, 0); planet = ps; if (pd.type == "ringed") { var rm = Look.Glow("pl_rings", 5, false, Color.white); rm.SetVector("_P", new Vector4(.62f, 1.0f, 330, 0)); rm.SetVector("_SunPos", new Vector4(-.60f, .30f, -.42f, 0)); var ring = ModelLib.Shape(SystemView.RingMesh(), rm, holder, "rings").transform; ring.localPosition = ps.localPosition; ring.localScale = Vector3.one * 330 * 2.35f; ring.localRotation = Quaternion.Euler(18, 0, 14); } }
            Trees(r); if (Gate) { places = new Place[0]; LoadGate(); return; } core = ModelLib.Spawn("base_core", 0, holder); places = new Place[Game.MaxSlots]; for (int i = 0; i < places.Length; i++) { float a = Mathf.PI * 2 * i / 7 + Mathf.PI / 2; var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); places[i] = new Place { p = dir * 25, q = Quaternion.LookRotation(dir) }; } Sync(true);
        }
        class Wood { public Mesh mesh; public int sub; public Material mat; public Matrix4x4[] at; } readonly List<Wood> trees = new List<Wood>();
        /// <summary>Where somebody made a world green, trees stand between the stones.</summary>
        void Trees(Rng r)
        {
            trees.Clear(); if (type != "bloom") return; foreach (var id in new[] { "oak0", "oak1", "fir1" }) { var l = new List<Matrix4x4>(); for (int i = 0; i < 700 && l.Count < 130; i++) { float a = r.Range(0, 6.283f), q = 44 + 230 * Mathf.Pow(r.F(), 0.9f), x = Mathf.Cos(a) * q, z = Mathf.Sin(a) * q; if (M.Noise(x * .03f + 3, z * .03f, 8) < .46f) continue; l.Add(Matrix4x4.TRS(new Vector3(x, Height(x, z, out _) - .2f, z), Quaternion.Euler(0, r.Range(0, 360), 0), Vector3.one * r.Range(.55f, 1.0f))); } foreach (var p in ModelLib.Get(id).parts) for (int s = 0; s < p.mats.Length; s++) trees.Add(new Wood { mesh = p.mesh, sub = s, mat = Look.Mat(p.mats[s], 0), at = l.ToArray() }); }
        }
        void Sync(bool first)
        {
            var c = C; if (c == null) return; int slots = g.Slots(c); for (int i = 0; i < places.Length; i++)
            {
                var x = places[i]; var m = c.modules.FirstOrDefault(q => q.slot == i); string sig = m != null ? m.type : i < slots ? "site" : ""; if (sig == x.sig) continue; if (x.v != null) Object.Destroy(x.v.gameObject); if (x.tube != null) Object.Destroy(x.tube.gameObject); x.v = x.tube = null; x.sig = sig; if (sig == "") continue; x.v = ModelLib.Spawn("m_" + sig, 0, holder); x.v.transform.localPosition = x.p; x.v.transform.localRotation = x.q; if (m != null) { x.tube = ModelLib.Spawn("base_tube", 0, holder); x.tube.transform.localPosition = x.p.normalized * 13; x.tube.transform.localRotation = x.q; } if (!first && m == null) for (int k = 0; k < 10; k++) fx.Dust(x.p + new Vector3(Random.Range(-5f, 5f), .5f, Random.Range(-5f, 5f)), 2.5f);
            }
            int homes = 1 + (int)c.level; while (habs.Count > homes) { Object.Destroy(habs[habs.Count - 1].gameObject); habs.RemoveAt(habs.Count - 1); } while (habs.Count < homes) { int k = habs.Count; float a = Mathf.PI * 2 * (k * 3 % 7 + .5f) / 7 + Mathf.PI / 2; var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var h = ModelLib.Spawn("base_hab", 0, holder); h.transform.localPosition = dir * 13.4f; h.transform.localRotation = Quaternion.LookRotation(dir); habs.Add(h); if (!first) for (int q = 0; q < 14; q++) fx.Dust(dir * 13.4f + new Vector3(Random.Range(-4f, 4f), .5f, Random.Range(-4f, 4f)), 2.5f); }
        }

        // ---------------------------------------------------------------- every frame
        public void Tick(float dt)
        {
            var c = C; if (Gate) GateTick(dt); else { if (c == null) { Main.I.GoSystem(Sys); return; } Sync(false); } bool run = dt > 0; for (int i = 0; i < places.Length; i++)
            {
                var x = places[i]; if (x.v == null) continue; var m = c.modules.FirstOrDefault(q => q.slot == i); if (m != null)
                {
                    float top = x.v.model.bounds.max.y + 1; x.v.State(m.done ? 1000 : -.3f + top * m.progress, 0); x.tube.State(m.done ? 1000 : -.3f + top * Mathf.Min(1, m.progress * 3), 0); if (!m.done && run && Random.value < dt * 16) fx.Sparks(x.p + new Vector3(Random.Range(-4.5f, 4.5f), top * m.progress, Random.Range(-4.5f, 4.5f)), 4, 4, new Color(.8f, 1.3f, 2.0f), .06f, -4);
                    var s = x.v.Part("spin"); if (s != null && m.done && run) { s.Rotate(0, dt * (m.type == "drill" ? 240 : 40), 0, Space.Self); if (m.type == "drill" && Random.value < dt * 5) fx.Dust(x.p + new Vector3(Random.Range(-1.5f, 1.5f), .9f, Random.Range(-1.5f, 1.5f)), 1.1f); }
                }
                if (i == SelSlot || i == HoverSlot) fx.Flat("sel", x.p + Vector3.up * .35f, 15, i == SelSlot ? new Color(.25f, 1, .75f, .9f) : new Color(1, 1, 1, .45f));
            }
            if (!Gate) Lander(c, dt); var sun = new Vector3(-.60f, .46f, -.42f).normalized * 2400; fx.Spot("glow", sun, 900, starC * .5f); fx.Spot("star", sun, 620, starC * .55f); if (planet != null) planet.Rotate(0, dt * .5f, 0, Space.Self);
            for (int t = 0; t < 3; t++) if (stones[t].Length > 0) { var part = ModelLib.Get("rock" + t).parts[0]; Graphics.RenderMeshInstanced(new RenderParams(stoneMat) { worldBounds = new Bounds(Vector3.zero, Vector3.one * 700), shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On, receiveShadows = true }, part.mesh, 0, stones[t], stones[t].Length, 0); }
            foreach (var b in trees) Graphics.RenderMeshInstanced(new RenderParams(b.mat) { worldBounds = new Bounds(Vector3.zero, Vector3.one * 700), shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On, receiveShadows = true }, b.mesh, b.sub, b.at, b.at.Length, 0); Input(); rig.Orbit(!In.OverUi); float ud = Time.unscaledDeltaTime; Vector3 go = Vector3.zero; if (In.Hold(Key.W)) go.z++; if (In.Hold(Key.S)) go.z--; if (In.Hold(Key.A)) go.x--; if (In.Hold(Key.D)) go.x++; if (In.Hold(Key.Q)) rig.wantYaw += 70 * ud; if (In.Hold(Key.E)) rig.wantYaw -= 70 * ud; if (In.Key(Key.Space) && !In.Shift) { rig.wantAt = new Vector3(0, 7, 0); rig.wantDist = 82; }
            if (go != Vector3.zero) { var a = rig.wantAt + Quaternion.Euler(0, rig.yaw, 0) * go * rig.dist * ud * .8f; a.y = 0; a = Vector3.ClampMagnitude(a, 60); a.y = 7; rig.wantAt = a; } rig.Apply(ud); var cp = Look.Cam.transform.position; float gy = Height(cp.x, cp.z, out _) + 1.6f; if (cp.y < gy) Look.Cam.transform.position = new Vector3(cp.x, gy, cp.z); if (!Gate) Tags(c);
        }
        /// <summary>When there is a port, a barge comes down now and then, unloads, and leaves again.</summary>
        void Lander(Colony c, float dt)
        {
            var m = c.modules.FirstOrDefault(q => q.type == "port" && q.done); if (m == null) { if (lander != null) { Object.Destroy(lander.gameObject); lander = null; } return; } if (lander == null) { var f = g.Fit("barge", "mine"); lander = ModelLib.Ship("barge", f.parts, 0, holder); lander.transform.localScale = Vector3.one * (7.6f / lander.length); land = 0; rest = 3; }
            if (rest > 0) { rest -= dt; if (rest <= 0 && land >= 2) land = 0; } else land += dt / 9; if (land >= 1 && land - dt / 9 < 1 && rest <= 0 && land < 2) { land = 1.0001f; rest = 8; } if (land >= 2 && rest <= 0) rest = 12; float h = land < 1 ? 1 - Mathf.SmoothStep(0, 1, Mathf.Sqrt(land)) : land < 2 ? Mathf.Pow(land - 1, 2.2f) : 1; lander.view.Show(land < 2); var at = places[m.slot]; lander.transform.localPosition = at.p + at.q * new Vector3(0, 2.6f + h * 95, .6f + h * 60); lander.transform.localRotation = at.q * Quaternion.Euler(-h * 12, 0, 0); lander.Thrust(land < 1 ? .5f : rest > 0 ? 0 : .9f, dt); if (h < .05f && rest <= 0 && dt > 0) fx.Dust(at.p + new Vector3(Random.Range(-5f, 5f), 1, Random.Range(-5f, 5f)), 2.4f);
        }
        void Tags(Colony c)
        {
            var h = Main.I.Hud; h.Tag(new Vector3(0, 15.5f, 0), D.name + $"\n<size=12>{Mathf.RoundToInt(c.level * 40 + g.ModuleSum(c, d => d.pop))} thousand people</size>", new Color(.6f, .9f, 1), 16); for (int i = 0; i < places.Length; i++)
            {
                var x = places[i]; if (x.v == null) continue; var m = c.modules.FirstOrDefault(q => q.slot == i); if (m == null) { if (i == HoverSlot || i == SelSlot || c.modules.Count == 0) h.Tag(x.p + Vector3.up * 3, "Free place", new Color(.75f, .85f, .95f, .85f), 13); continue; } var d = g.Db.Module(m.type); if (!m.done) h.Tag(x.p + Vector3.up * (x.v.model.bounds.max.y + 2), $"{d.name}\n<size=12>{m.progress * 100:0}%</size>", new Color(1, .8f, .45f), 14); else if (i == HoverSlot || i == SelSlot) h.Tag(x.p + Vector3.up * (x.v.model.bounds.max.y + 2), d.name, new Color(.6f, .9f, 1), 14);
            }
        }
        public Vector3 SlotPos(int i) => places[i].p + Vector3.up;
        void Input()
        {
            HoverSlot = -1; if (In.OverUi) return; var ray = Look.Cam.ScreenPointToRay(In.Pos); float best = 1e9f; for (int i = 0; i < places.Length; i++) { if (places[i].v == null) continue; bool empty = places[i].sig == "site"; var b = new Bounds(places[i].p + Vector3.up * (empty ? 1 : 3), new Vector3(12, empty ? 2 : 6, 12)); if (b.IntersectRay(ray, out float d) && d < best) { best = d; HoverSlot = i; } }
            if (In.Down(0)) down = In.Pos; if (In.Up(0) && (In.Pos - down).magnitude < 8) { SelSlot = HoverSlot; if (HoverSlot >= 0) Main.I.Sfx.Ui("select"); }
        }
    }
}
