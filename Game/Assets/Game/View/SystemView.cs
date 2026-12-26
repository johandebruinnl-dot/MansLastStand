using System.Collections.Generic;
using System.Linq;
using MLS.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MLS
{
    /// <summary>One star system: sun, planets, colonies, the shipyard and the fleets that are there.</summary>
    public class SystemView
    {
        class Body { public BodyDef d; public int i; public Transform t, spin; public float r, orbit, angle; public Material mat; public List<GameObject> bases = new List<GameObject>(); } class FleetV { public int id; public string sig; public Transform t; public List<ShipView> ships = new List<ShipView>(); public Vector3 p; public float head, len, cut; public bool digs; }
        public int Sys = -1, SelBody = -1, SelFleet, HoverBody = -1, HoverFleet; public readonly Rig rig = new Rig { min = 14, max = 900, smooth = 6 }; public readonly Transform root; readonly Game g; readonly Fx fx; readonly List<Body> bodies = new List<Body>(); readonly Dictionary<int, FleetV> fleets = new Dictionary<int, FleetV>(); Transform holder, star; ModelView yard, station; readonly List<ModelView> plats = new List<ModelView>(); Color starC; Vector2 down; Matrix4x4[] belt; Mesh beltMesh; Material beltMat; float yaw0;
        public SystemView(Game g, Fx fx, Transform parent) { this.g = g; this.fx = fx; root = new GameObject("System").transform; root.SetParent(parent, false); root.gameObject.SetActive(false); }
        public void Enter(int sys) { root.gameObject.SetActive(true); if (Sys != sys) Load(sys); Look.Space(-rig.at.normalized, starC, Tint(sys), 1.8f, sys * 0.8f, 260, 0.6f, 4000); }
        public void Leave() => root.gameObject.SetActive(false);
        public static Color Tint(int sys) { switch (sys % 5) { case 0: return new Color(0.75f, 0.85f, 1.1f); case 1: return new Color(1.1f, 0.75f, 0.85f); case 2: return new Color(0.65f, 1.05f, 1.0f); case 3: return new Color(1.15f, 0.65f, 0.95f); default: return new Color(1.1f, 0.9f, 0.7f); } }
        static float Radius(BodyDef d) => d.moonOf >= 0 ? d.size * 5 : 3.2f + d.size * 6;

        void Load(int sys)
        {
            if (holder != null) Object.Destroy(holder.gameObject); holder = new GameObject("s" + sys).transform; holder.SetParent(root, false); bodies.Clear(); fleets.Clear(); plats.Clear(); yard = station = null; Sys = sys; SelBody = -1; SelFleet = 0; var d = g.SDef(sys); starC = Look.StarColor(d.star); var rng = new Rng((uint)(sys * 77 + 5));
            star = ModelLib.Shape(ModelLib.Sphere, Look.Glow(null, 4, false, starC * (d.star == "H" ? 1.4f : 3.0f)), holder, "star").transform; star.localScale = Vector3.one * (d.star == "M" ? 13 : d.star == "A" ? 21 : 17);
            for (int i = 0; i < d.bodies.Count; i++)
            {
                var b = d.bodies[i]; var v = new Body { d = b, i = i, r = Radius(b), orbit = b.moonOf >= 0 ? 0 : b.orbit * 62 + 12, angle = rng.Range(0, 6.28f) }; v.t = new GameObject(b.name).transform; v.t.SetParent(holder, false); if (b.field) { v.mat = new Material(Look.Planet("barren")); var am = ModelLib.Spawn("asteroids", 0, v.t); am.transform.localScale = Vector3.one * v.r * 0.95f; am.transform.localRotation = Quaternion.Euler(8, rng.Range(0, 360), 5); v.spin = am.transform; bodies.Add(v); continue; }
                v.mat = new Material(Look.Planet(b.type)); var r = ModelLib.Shape(ModelLib.Sphere, v.mat, v.t, "ball"); v.spin = r.transform; r.transform.localScale = Vector3.one * v.r; r.transform.localRotation = Quaternion.Euler(b.type == "ringed" ? 20 : 12, rng.Range(0, 360), 0);
                float air = v.mat.GetFloat("_RimAmt"); if (air > 0.3f) { var am = Look.Glow(null, 1, true, new Color(v.mat.GetColor("_Rim").r, v.mat.GetColor("_Rim").g, v.mat.GetColor("_Rim").b, air * 1.1f)); am.SetVector("_P", new Vector4(1.9f, 2.6f, 0, 0)); ModelLib.Shape(ModelLib.Sphere, am, v.t, "air").transform.localScale = Vector3.one * v.r * 1.09f; }
                if (b.type == "ringed") { var rm = Look.Glow("pl_rings", 5, false, Color.white); rm.SetVector("_P", new Vector4(0.62f, 1.0f, v.r, 0)); var ring = ModelLib.Shape(RingMesh(), rm, v.t, "rings"); ring.transform.localScale = Vector3.one * v.r * 2.35f; ring.transform.localRotation = Quaternion.Euler(20, 0, 6); } bodies.Add(v);
            }
            if (sys == 0) { yard = ModelLib.Spawn("shipyard", 0, holder); yard.transform.localScale = Vector3.one * 0.062f; var rk = ModelLib.Get("rock1").parts[0]; beltMesh = rk.mesh; beltMat = Look.Mat("rock", 0); belt = new Matrix4x4[420]; for (int i = 0; i < belt.Length; i++) { float a = rng.Range(0, 6.283f), q = 238 + (rng.Range(-13, 13) + rng.Range(-13, 13)) * 0.6f; belt[i] = Matrix4x4.TRS(new Vector3(Mathf.Cos(a) * q, rng.Range(-3, 3), Mathf.Sin(a) * q), Quaternion.Euler(rng.Range(0, 360), rng.Range(0, 360), 0), Vector3.one * rng.Range(0.12f, 0.75f)); } } else belt = null;
            if (d.owner == 6) station = ModelLib.Spawn("hivestation", 6, holder); else if (d.owner >= 3) station = ModelLib.Spawn("tradestation", d.owner, holder); if (station != null) station.transform.localScale = Vector3.one * (d.owner == 6 ? 0.22f : 0.2f);
            int f = Home(); Place((float)g.S.time); rig.Set(bodies[f].t.position, LitYaw(f), 16, 58); SelBody = f;
        }
        static Mesh ring; public static Mesh RingMesh() { if (ring != null) return ring; var v = new List<Vector3>(); var t = new List<int>(); const int n = 128; for (int i = 0; i <= n; i++) { float a = i * Mathf.PI * 2 / n; v.Add(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.58f); v.Add(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 1.02f); } for (int i = 0; i < n; i++) { int a = i * 2; t.AddRange(new[] { a, a + 1, a + 2, a + 2, a + 1, a + 3 }); } ring = new Mesh(); ring.SetVertices(v); ring.SetTriangles(t, 0); ring.RecalculateNormals(); ring.RecalculateBounds(); return ring; }
        int Home() { var d = g.SDef(Sys); for (int i = 0; i < d.bodies.Count; i++) if (d.bodies[i].home) return i; var s = g.S.systems[Sys]; for (int i = 0; i < s.bodies.Count; i++) if (s.bodies[i].colony != null) return i; return 0; }
        public Vector3 BodyPos(int i) => bodies[i].t.position; public float BodyRadius(int i) => bodies[i].r;
        void Place(float now) { foreach (var b in bodies) if (b.d.moonOf < 0) { float a = b.angle + now * 0.010f / Mathf.Pow(b.d.orbit, 1.5f); b.t.localPosition = new Vector3(Mathf.Cos(a) * b.orbit, 0, Mathf.Sin(a) * b.orbit); } foreach (var b in bodies) if (b.d.moonOf >= 0) { var p = bodies[b.d.moonOf]; float a = b.angle + now * 0.03f; b.t.localPosition = p.t.localPosition + new Vector3(Mathf.Cos(a), 0.12f, Mathf.Sin(a)) * (p.r * 1.35f + 13); } }

        public void Tick(float dt)
        {
            float now = (float)g.S.time + g.Alpha * Game.Dt; var before = SelBody >= 0 ? bodies[SelBody].t.position : Vector3.zero; Place(now); bool follow = SelBody >= 0 && SelFleet == 0; if (follow) { var mv = bodies[SelBody].t.position - before; rig.at += mv; rig.wantAt += mv; } star.Rotate(0, 2 * dt, 0);
            foreach (var b in bodies) { b.spin.Rotate(0, (b.d.field ? -0.7f : -1.6f) * dt, 0, Space.Self); var c = g.S.systems[Sys].bodies[b.i].colony; int want = c == null ? 0 : Mathf.Clamp(1 + (int)c.level, 1, 6); while (b.bases.Count > want) { Object.Destroy(b.bases[b.bases.Count - 1]); b.bases.RemoveAt(b.bases.Count - 1); } while (b.bases.Count < want) { int k = b.bases.Count; var v = ModelLib.Spawn("colonybase", c.faction, b.spin); float la = 0.32f + 0.16f * Mathf.Sin(k * 2.2f), lo = k * 0.34f + b.i; var n = new Vector3(Mathf.Cos(lo) * Mathf.Cos(la), Mathf.Sin(la), Mathf.Sin(lo) * Mathf.Cos(la)); v.transform.localPosition = n * 0.997f; v.transform.localRotation = Quaternion.FromToRotation(Vector3.up, n); v.transform.localScale = Vector3.one * (0.55f / b.r * 0.11f); b.bases.Add(v.gameObject); } }
            fx.Spot("glow", Vector3.zero, star.localScale.x * 9, starC * 0.55f); fx.Spot("star", Vector3.zero, star.localScale.x * 15, starC * 0.30f); if (yard != null) Yard(dt); if (station != null) { var h = bodies[Home()]; station.transform.position = h.t.position + new Vector3(h.r + 8, 3, -4); station.transform.Rotate(0, 8 * dt, 0); }
            if (belt != null) for (int k = 0; k < belt.Length; k += 420) Graphics.RenderMeshInstanced(new RenderParams(beltMat) { worldBounds = new Bounds(Vector3.zero, Vector3.one * 700) }, beltMesh, 0, belt, belt.Length, 0);
            Fleets(dt); foreach (var b in bodies) if (b.d.field) { if (b.i == SelBody) Orbit(Vector3.zero, b.orbit, new Color(0.45f, 0.42f, 0.35f, 0.3f)); } else if (b.d.moonOf < 0) Orbit(Vector3.zero, b.orbit, new Color(0.25f, 0.45f, 0.75f, b.i == SelBody ? 0.42f : 0.20f)); else Orbit(bodies[b.d.moonOf].t.position, bodies[b.d.moonOf].r * 1.35f + 13, new Color(0.25f, 0.45f, 0.75f, 0.12f));
            Input(); rig.Orbit(!In.OverUi); float ud = Time.unscaledDeltaTime; Vector3 go = Vector3.zero; if (In.Hold(Key.W)) go.z++; if (In.Hold(Key.S)) go.z--; if (In.Hold(Key.A)) go.x--; if (In.Hold(Key.D)) go.x++; if (go != Vector3.zero) { rig.wantAt += Quaternion.Euler(0, rig.yaw, 0) * go * rig.dist * ud * 0.9f; rig.wantAt = Vector3.ClampMagnitude(rig.wantAt, 480); } rig.Apply(ud);
            var from = -rig.at; from.y = 14; Look.Sun.transform.rotation = Quaternion.LookRotation(-from.normalized); Tags();
        }
        void Orbit(Vector3 c, float r, Color col) { int n = r > 60 ? 160 : 48; float w = Mathf.Max(0.10f, rig.dist * 0.0016f); var a = c + new Vector3(r, 0, 0); for (int i = 1; i <= n; i++) { float t = i * Mathf.PI * 2 / n; var b = c + new Vector3(Mathf.Cos(t) * r, 0, Mathf.Sin(t) * r); fx.Line("line", a, b, w, col); a = b; } }
        void Yard(float dt)
        {
            var e = bodies.Find(b => b.d.home); var y = g.S.yard; yard.Show(y.ordered); yard.transform.position = e.t.position + new Vector3(e.r + 11, 3.5f, -5); yard.transform.rotation = Quaternion.Euler(0, 35, 0); yard.State(y.done ? 1000 : yard.transform.position.y - 1.3f + 4.0f * y.progress, 0); var s = yard.Part("spin"); if (s != null) s.Rotate(0, 0, 9 * dt); if (y.ordered && (!y.done || y.queue.Count > 0) && Random.value < dt * 9) fx.Sparks(yard.transform.TransformPoint(new Vector3(Random.Range(-14f, 14f), Random.Range(-8f, 8f), Random.Range(-40f, 40f))), 3, 1.6f, new Color(0.7f, 1.2f, 2.0f), 0.05f, 0);
            while (plats.Count < y.platforms) { var p = ModelLib.Ship("platform", g.PlatformStats().parts.Select(c => c?.id).ToList(), 0, holder); p.transform.localScale = Vector3.one * 0.075f; plats.Add(p.view); } while (plats.Count > y.platforms) { Object.Destroy(plats[plats.Count - 1].gameObject); plats.RemoveAt(plats.Count - 1); } for (int i = 0; i < plats.Count; i++) { float a = i * 1.57f + 0.8f + (float)g.S.time * 0.01f; plats[i].transform.position = e.t.position + new Vector3(Mathf.Cos(a), 0.18f, Mathf.Sin(a)) * (e.r + 6.5f); plats[i].transform.rotation = Quaternion.Euler(0, -a * 57 + 90, 0); }
        }
        /// <summary>Where a ship waits near a world.</summary>
        Vector3 Near(int i, int k) { var b = bodies[i]; float a = 3.9f + k * 0.62f, r = i == Home() ? b.r + 13 + 5 * (k % 2) : b.r * (b.d.field ? 1.5f : 1.1f) + 3.2f; return b.t.position + new Vector3(Mathf.Cos(a) * r, i == Home() ? 2.5f + (k % 3) * 2.2f : b.r * 0.25f + 0.6f, Mathf.Sin(a) * r); }
        Vector3 Anchor(Fleet f, int k)
        {
            if (f.leg != "")
            {
                int h0 = g.Harbour(Sys); if (h0 < 0) h0 = Home(); int a0 = f.site < 0 ? h0 : f.site; if (f.leg == "out" && f.goal >= 0 || f.leg == "home") { int b0 = f.leg == "out" ? f.goal : h0; Vector3 p0 = Near(a0, k), p1 = Near(b0, k); float t = Mathf.SmoothStep(0, 1, f.trip), d = (p1 - p0).magnitude; var side = Vector3.Cross(p1 - p0, Vector3.up).normalized; return Vector3.Lerp(p0, p1, t) + (side * 0.10f + Vector3.up * 0.05f) * d * Mathf.Sin(t * Mathf.PI); }
                return Near(a0, k);
            }
            if (f.site >= 0 && f.colonize < 0) return Near(f.site, k);
            if (f.colonize >= 0) { var c = bodies[f.colonize]; return c.t.position + new Vector3(0, c.r * 0.4f, 0) + (rig.at - c.t.position).normalized * 0.1f + Quaternion.Euler(0, 40, 0) * Vector3.back * (c.r + Mathf.Lerp(7, 1.2f, f.work)); } var h = bodies[Home()]; float a = (f.faction == 0 ? 3.5f : 0.6f) + k * 0.62f; float r = h.r + 13 + 5 * (k % 2); return h.t.position + new Vector3(Mathf.Cos(a) * r, 2.5f + (k % 3) * 2.2f, Mathf.Sin(a) * r);
        }
        void Fleets(float dt)
        {
            int k = 0, e = 0; var seen = new HashSet<int>(); foreach (var f in g.S.fleets)
            {
                if (f.sys != Sys || f.path.Count > 0 || f.ships.Count == 0) continue; seen.Add(f.id); string sig = string.Join(",", f.ships.Select(s => s.design)); var want = Anchor(f, f.faction == 0 ? k++ : e++);
                if (!fleets.TryGetValue(f.id, out var v) || v.sig != sig) { bool fresh = v == null; if (v != null) Object.Destroy(v.t.gameObject); else v = new FleetV { id = f.id, p = want + new Vector3(0, 0, -40) }; v.sig = sig; v.ships.Clear(); v.t = new GameObject("fleet").transform; v.t.SetParent(holder, false); fleets[f.id] = v; Form(f, v); if (fresh && !loading) { fx.SpaceBoom(want, 1.2f, new Color(0.4f, 0.9f, 1.8f), true); } }
                var old = v.p; bool fly = f.leg == "out" || f.leg == "home"; v.p = Vector3.Lerp(v.p, want, 1 - Mathf.Exp((fly ? -5f : -1.6f) * dt)); var mv = v.p - old; if (SelFleet == f.id && f.faction == 0 && !loading) { rig.at += mv; rig.wantAt += mv; } float sp = mv.magnitude / Mathf.Max(0.001f, dt); v.digs = (f.leg == "dig" || f.leg == "survey") && f.goal >= 0; float head = v.digs ? Mathf.Atan2(bodies[f.goal].t.position.x - v.p.x, bodies[f.goal].t.position.z - v.p.z) : sp > 1.4f ? Mathf.Atan2(mv.x, mv.z) : Mathf.Atan2(want.x - bodies[Home()].t.position.x, want.z - bodies[Home()].t.position.z) + 1.4f; v.head = Mathf.LerpAngle(v.head, head * Mathf.Rad2Deg, 1 - Mathf.Exp(-2 * dt)); v.t.position = v.p; v.t.rotation = Quaternion.Euler(0, v.head, 0); for (int i = 0; i < v.ships.Count; i++) { v.ships[i].Thrust(Mathf.Clamp01(0.12f + sp * 0.12f), dt); if (i < f.ships.Count) v.ships[i].view.State(1000, (1 - f.ships[i].hp) * 0.9f); }
                if (SelFleet == f.id || HoverFleet == f.id) fx.Flat("sel", v.p + Vector3.down * 1.2f, v.len * 1.15f + 3.2f, SelFleet == f.id ? new Color(0.25f, 1, 0.75f, 0.9f) : new Color(1, 1, 1, 0.4f)); if (f.colonize >= 0) fx.Bar(v.p + Vector3.up * 3, 5, f.work, new Color(0.3f, 1, 0.6f, 1), 0.4f); if (v.digs) Dig(f, v, dt);
            }
            foreach (var id in fleets.Keys.Where(x => !seen.Contains(x)).ToList()) { if (!loading) fx.SpaceBoom(fleets[id].p, 1.0f, new Color(0.4f, 0.9f, 1.8f), true); Object.Destroy(fleets[id].t.gameObject); fleets.Remove(id); if (SelFleet == id) SelFleet = 0; } loading = false;
        }
        /// <summary>A barge at work: the drill turns, the beam cuts, stones fly off. Somebody who only looks sends a thin blue line around.</summary>
        void Dig(Fleet f, FleetV v, float dt)
        {
            var b = bodies[f.goal]; bool dig = f.leg == "dig"; fx.Bar(v.p + Vector3.up * 1.9f, 2.8f, f.work, dig ? new Color(1, 0.75f, 0.3f, 1) : new Color(0.35f, 0.8f, 1, 1), 0.2f); var from = v.p + v.t.forward * 1.9f; var hit = b.t.position + (v.p - b.t.position).normalized * b.r * (b.d.field ? 0.42f : 1.0f); if (!dig) { float a = Time.time * 1.7f; hit += Vector3.Cross((v.p - b.t.position).normalized, Vector3.up) * Mathf.Sin(a) * b.r * 0.6f + Vector3.up * Mathf.Cos(a * 1.3f) * b.r * 0.4f; }
            fx.Line("line", from, hit, dig ? 0.16f + 0.05f * Mathf.Sin(Time.time * 31) : 0.10f, dig ? new Color(1.8f, 1.0f, 0.35f, 0.9f) : new Color(0.3f, 0.9f, 1.7f, 0.7f)); fx.Spot("glow", hit, dig ? 2.6f : 1.4f, dig ? new Color(1.6f, 0.8f, 0.25f) : new Color(0.25f, 0.8f, 1.5f)); if (!dig || Main.I.Paused) return; v.cut -= dt; if (v.cut <= 0) { v.cut = 0.07f; fx.Sparks(hit, 3, 2.2f, new Color(1.7f, 1.0f, 0.45f), 0.05f, 0); } foreach (var s in v.ships) foreach (var p in s.view.parts) if (p.Key.EndsWith(".spin")) p.Value.Rotate(0, 0, 420 * dt, Space.Self);
        }
        bool loading = true;
        void Form(Fleet f, FleetV v)
        {
            var l = f.ships.Select(s => g.DesignById(s.design)).OrderByDescending(d => g.Db.Hull(d.hull).length).Take(24).ToList(); float x = 0, z = 0, row = 0; int n = 0; float wide = 0; foreach (var d in l) { var s = ModelLib.Ship(d.hull, d.parts, f.faction, v.t, d.skin); float len = 2.2f + 0.048f * g.Db.Hull(d.hull).length; s.transform.localScale = Vector3.one * (len / s.length); float w = len * 0.55f + 1.2f; float side = n % 2 == 0 ? 1 : -1; s.transform.localPosition = new Vector3(side * x, (n % 3 - 1) * 0.5f, -z - Mathf.Abs(x) * 0.5f); if (n % 2 == 0) x += w; row = Mathf.Max(row, len); wide = Mathf.Max(wide, Mathf.Abs(x)); n++; if (x > 8) { x = 0; z += row * 0.9f + 1; row = 0; } v.ships.Add(s); } v.len = Mathf.Max(5, wide * 2 + 2);
        }
        static string Digs(BodyDef d) => string.Join(", ", d.dig.OrderByDescending(x => x.Value).Take(3).Select(x => Goods.Name[Goods.Index(x.Key)]));
        void Tags()
        {
            var h = Main.I.Hud; foreach (var b in bodies) { var c = g.S.systems[Sys].bodies[b.i].colony; string t = b.d.name; bool big = rig.dist < 260 || b.d.moonOf < 0; if (!big) continue; if (c != null) t += $"\n<size=12>{(c.faction == 0 ? "Colony, level " + (int)c.level : g.FDef(c.faction).@short)}</size>"; else if (b.d.home) t += "\n<size=12>Home</size>"; else if (!g.S.systems[Sys].bodies[b.i].known) { if (g.S.yard.done || Sys != 0) t += "\n<size=12>?</size>"; } else if (b.d.dig.Count > 0 && (b.i == SelBody || SelFleet != 0)) t += $"\n<size=12>{Digs(b.d)}</size>"; if (b.d.field && b.i != SelBody && SelFleet == 0 && rig.dist > 420) continue; h.Tag(b.t.position + Vector3.down * (b.r * 1.15f), t, c != null || b.d.home ? new Color(0.45f, 0.9f, 1) : new Color(0.72f, 0.78f, 0.86f, 0.85f), b.d.moonOf >= 0 ? 13 : 15, -6); }
            foreach (var v in fleets.Values) { var f = g.FleetById(v.id); if (f == null) continue; h.Tag(v.p + Vector3.up * 2.6f, $"{f.name}\n<size=12>{(f.faction == 0 && (g.IsBarge(f) || f.leg != "") ? g.Doing(f) : $"{f.ships.Count} ship{(f.ships.Count == 1 ? "" : "s")}, strength {g.Strength(f):0}")}</size>", f.faction == 0 ? new Color(0.5f, 1, 0.8f) : Look.Team(f.faction) + new Color(0.25f, 0.25f, 0.25f), 14, 12); } if (yard != null && g.S.yard.ordered) h.Tag(yard.transform.position + Vector3.up * 3.2f, g.S.yard.done ? "Orbital Shipyard" : $"Shipyard {g.S.yard.progress * 100:0}%", new Color(0.6f, 0.85f, 1), 14, 8);
        }
        public bool OverYard;
        void Input()
        {
            HoverBody = -1; HoverFleet = 0; OverYard = false; if (In.OverUi) return; var m = In.Pos; float best = 1e9f; foreach (var v in fleets.Values) { var p = Look.Cam.WorldToScreenPoint(v.p); if (p.z < 0) continue; float d = ((Vector2)p - m).magnitude; float r = Mathf.Max(24, v.len * 0.5f / p.z * Screen.height * 1.2f); if (d < r && d < best) { best = d; HoverFleet = v.id; } }
            if (HoverFleet == 0 && yard != null && g.S.yard.ordered) { var p = Look.Cam.WorldToScreenPoint(yard.transform.position); OverYard = p.z > 0 && ((Vector2)p - m).magnitude < Mathf.Max(26, 5f / p.z * Screen.height); } if (HoverFleet == 0 && !OverYard) foreach (var b in bodies) { var p = Look.Cam.WorldToScreenPoint(b.t.position); if (p.z < 0) continue; float d = ((Vector2)p - m).magnitude; float r = Mathf.Max(18, b.r / p.z * Screen.height * 1.25f); if (d < r && d < best) { best = d; HoverBody = b.i; } }
            foreach (var b in bodies) b.mat.SetFloat("_Hover", b.i == HoverBody ? 0.55f : 0); if (In.Down(0)) down = m; if (In.Up(0) && (m - down).magnitude < 8) { if (HoverFleet != 0) { if (g.FleetById(HoverFleet)?.faction == 0) FocusFleet(HoverFleet); else SelFleet = HoverFleet; Main.I.Sfx.Ui("select"); } else if (OverYard) { Main.I.Hud.ShowYard(); Main.I.Sfx.Ui("select"); } else if (HoverBody >= 0) { SelFleet = 0; FocusBody(HoverBody); Main.I.Sfx.Ui("select"); } else SelFleet = 0; }
            if (In.Up(1) && rig.dragged < 6 && SelFleet != 0 && HoverBody >= 0) { var f = g.FleetById(SelFleet); if (f != null && f.faction == 0) { var hb = g.S.systems[Sys].bodies[HoverBody]; bool settle = f.ships.Any(s => g.Stats(s.design).colony) && hb.known; string p = settle ? g.Settle(SelFleet, HoverBody) : g.SendTo(SelFleet, HoverBody); Main.I.Hud.Say(p); if (p == "") Main.I.Sfx.Ui("order"); } }
        }
        /// <summary>Direction to look at a world so that most of the side we see is in the light.</summary>
        float LitYaw(int i) { var p = bodies[i].t.position; return Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg - 48; }
        public void FocusBody(int i) { float lit = LitYaw(i); if (Mathf.Abs(Mathf.DeltaAngle(rig.wantYaw, lit + 48)) > 70) rig.wantYaw = lit; SelBody = i; rig.wantAt = bodies[i].t.position; rig.wantDist = Mathf.Clamp(bodies[i].r * 5.2f + 14, 30, 160); }
        public void FocusFleet(int id) { if (fleets.TryGetValue(id, out var v)) { SelFleet = id; float out_ = Mathf.Atan2(v.p.x, v.p.z) * Mathf.Rad2Deg; if (Mathf.Abs(Mathf.DeltaAngle(rig.wantYaw, out_)) > 75) rig.wantYaw = out_ - 48; rig.wantAt = v.p; rig.wantDist = 30; rig.wantPitch = 14; } }
        public void Destroy() => Object.Destroy(root.gameObject);
    }

    /// <summary>The map of the stars.</summary>
    public class GalaxyView
    {
        const float K = 4.2f; public readonly Rig rig = new Rig { min = 60, max = 720, smooth = 6, lowPitch = 8, highPitch = 88 }; public readonly Transform root; readonly Game g; readonly Fx fx; readonly List<Transform> stars = new List<Transform>(); public int Sel = 0, SelFleet, Hover = -1, HoverFleet; readonly Dictionary<int, (string sig, ShipView v)> icons = new Dictionary<int, (string, ShipView)>(); readonly Dictionary<int, Vector3> at = new Dictionary<int, Vector3>(); Vector2 down; float lastClick;
        public Vector3 Pos(int s) { var d = g.SDef(s); return new Vector3(d.x, d.y, d.z) * K; }
        public GalaxyView(Game g, Fx fx, Transform parent)
        {
            this.g = g; this.fx = fx; root = new GameObject("Galaxy").transform; root.SetParent(parent, false); foreach (var d in g.Db.galaxy) { var c = Look.StarColor(d.star); var r = ModelLib.Shape(ModelLib.Sphere, Look.Glow(null, 4, false, c * (d.star == "H" ? 1.6f : 3.2f)), root, d.name); r.transform.localPosition = Pos(d.id); r.transform.localScale = Vector3.one * (d.star == "A" ? 4.6f : d.star == "M" ? 2.8f : 3.7f); stars.Add(r.transform); } rig.Set(new Vector3(40, 0, 60), 0, 52, 430); root.gameObject.SetActive(false);
        }
        public void Enter() { root.gameObject.SetActive(true); Look.Space(new Vector3(-0.5f, 0.7f, -0.5f), new Color(0.85f, 0.92f, 1), new Color(0.9f, 1.0f, 1.35f), 3.2f, 2.2f, 300, 1, 6000); }
        public void Leave() => root.gameObject.SetActive(false);
        bool Known(int s) => g.S.systems[s].visited || g.SDef(s).links.Any(l => g.S.systems[l].visited) || (s == 13 && g.S.signal);
        public void Tick(float dt)
        {
            float w = rig.dist * 0.0036f; for (int i = 0; i < stars.Count; i++) { var p = Pos(i); var d = g.SDef(i); var s = g.S.systems[i]; bool kn = Known(i); var c = Look.StarColor(d.star); fx.Spot("glow", p, 26, c * (kn ? 0.85f : 0.3f)); fx.Spot("star", p, 42, c * (kn ? 0.5f : 0.15f)); foreach (int l in d.links) if (l > i) { bool a = Known(i) && Known(l); fx.Line("line", p, Pos(l), w, new Color(0.25f, 0.55f, 0.95f, a ? 0.42f : 0.10f)); } int own = s.owner; if (own >= 0 && (s.visited || own == 0 || own == 6 && g.S.signal)) { var t = own == 0 ? new Color(0.25f, 0.8f, 1.5f) : Look.GlowC[own]; fx.Flat("sel", p, 30, new Color(t.r, t.g, t.b, 0.75f)); fx.Flat("glow", p, 70, t * 0.16f); } if (i == Sel) fx.Flat("sel", p, 22 + Mathf.Sin(Time.unscaledTime * 3), new Color(1, 1, 1, 0.8f), Time.unscaledTime * 0.4f); if (i == Hover && i != Sel) fx.Flat("sel", p, 20, new Color(1, 1, 1, 0.35f)); }
            Fleets(dt); Input(); rig.Orbit(!In.OverUi); float ud = Time.unscaledDeltaTime; Vector3 go = Vector3.zero; if (In.Hold(Key.W)) go.z++; if (In.Hold(Key.S)) go.z--; if (In.Hold(Key.A)) go.x--; if (In.Hold(Key.D)) go.x++; rig.wantAt += Quaternion.Euler(0, rig.yaw, 0) * go * rig.dist * ud * 0.9f; if (In.Held(2)) rig.wantAt -= Quaternion.Euler(0, rig.yaw, 0) * new Vector3(In.Delta.x, 0, In.Delta.y) * rig.dist * 0.001f; rig.wantAt = Vector3.ClampMagnitude(rig.wantAt, 480); rig.Apply(ud); Tags();
        }
        void Fleets(float dt)
        {
            var seen = new HashSet<int>(); var n = new Dictionary<int, int>(); foreach (var f in g.S.fleets)
            {
                if (f.ships.Count == 0) continue; bool mine = f.faction == 0; bool vis = mine || Main.I.NoFog || (f.path.Count > 0 ? f.role == "armada" || f.role == "raid" : g.S.systems[f.sys].visited); if (!vis) continue; seen.Add(f.id); var top = f.ships.Select(s => g.DesignById(s.design)).OrderByDescending(d => g.Db.Hull(d.hull).length).First(); string sig = top.id.ToString(); if (!icons.TryGetValue(f.id, out var ic) || ic.sig != sig) { if (ic.v != null) Object.Destroy(ic.v.gameObject); ic = (sig, ModelLib.Ship(top.hull, top.parts, f.faction, root)); icons[f.id] = ic; ic.v.transform.localScale = Vector3.one * (13f / ic.v.length); }
                Vector3 p; Quaternion q; if (f.path.Count > 0) { var a = Pos(f.sys); var b = Pos(f.path[0]); p = Vector3.Lerp(a, b, f.progress) + Vector3.up * 3; q = Quaternion.LookRotation(b - a); var from = p; for (int i = 0; i < f.path.Count; i++) { var to = Pos(f.path[i]) + Vector3.up * 3; fx.Line("line", from, to, rig.dist * 0.005f, mine ? new Color(0.2f, 1, 0.7f, 0.65f) : new Color(1, 0.2f, 0.15f, 0.7f)); from = to; } ic.v.Thrust(1, dt); } else { n.TryGetValue(f.sys, out int k); n[f.sys] = k + 1; float an = -0.6f - k * 0.75f + (mine ? 0 : 3.1f); p = Pos(f.sys) + new Vector3(Mathf.Cos(an) * 18, 2, Mathf.Sin(an) * 18); q = Quaternion.Euler(0, 90 - an * 57.3f + 90, 0); ic.v.Thrust(0.1f, dt); }
                at[f.id] = p; ic.v.transform.position = p; ic.v.transform.rotation = q; if (SelFleet == f.id || HoverFleet == f.id) fx.Flat("sel", p + Vector3.down * 1.5f, 21, SelFleet == f.id ? new Color(0.25f, 1, 0.75f, 0.95f) : new Color(1, 1, 1, 0.4f));
            }
            foreach (int id in icons.Keys.Where(x => !seen.Contains(x)).ToList()) { Object.Destroy(icons[id].v.gameObject); icons.Remove(id); at.Remove(id); if (SelFleet == id) SelFleet = 0; }
            if (SelFleet != 0 && Hover >= 0) { var f = g.FleetById(SelFleet); if (f != null && f.faction == 0 && f.sys != Hover) { int s = f.path.Count > 0 ? f.path[0] : f.sys; var from = Pos(s); foreach (int i in g.Route(s, Hover)) { fx.Line("line", from + Vector3.up, Pos(i) + Vector3.up, rig.dist * 0.006f, g.FleetHasWarp(f) ? new Color(0.3f, 1, 0.8f, 0.7f) : new Color(1, 0.4f, 0.2f, 0.7f)); from = Pos(i); } } }
        }
        void Tags()
        {
            var h = Main.I.Hud; for (int i = 0; i < stars.Count; i++) { if (!Known(i)) continue; var s = g.S.systems[i]; var d = g.SDef(i); string t = d.name; string sub = !s.visited ? (i == 13 ? "Sarrakh Dominion" : "Unvisited") : s.owner > 0 ? g.FDef(s.owner).name : s.bodies.Any(b => b.colony != null && b.colony.faction == 0) ? s.bodies.Count(b => b.colony != null) + " colonies" : i == 0 ? "Home" : s.explored ? "Charted" : $"Survey {Mathf.Min(99, s.survey * 100):0}%"; if (i == 0 && s.bodies.Any(b => b.colony != null && b.colony.faction == 0)) sub = "Home, " + sub; var c = s.owner > 0 ? Look.Team(s.owner) + new Color(0.2f, 0.2f, 0.2f) : s.owner == 0 ? new Color(0.5f, 0.88f, 1) : new Color(0.75f, 0.8f, 0.88f, s.visited ? 1 : 0.6f); h.Tag(Pos(i) + Vector3.down * 4, $"{t}\n<size=12>{sub}</size>", c, 16, -26); }
            foreach (var x in at) { var f = g.FleetById(x.Key); if (f == null) continue; h.Tag(x.Value + Vector3.up * 3, f.faction == 0 ? f.name : $"{f.name} ({g.Strength(f):0})", f.faction == 0 ? new Color(0.5f, 1, 0.8f) : g.AtWar(f.faction) ? new Color(1, 0.5f, 0.4f) : new Color(1, 0.85f, 0.5f), 13, 32); }
        }
        void Input()
        {
            Hover = -1; HoverFleet = 0; if (In.OverUi) return; var m = In.Pos; float best = 26; foreach (var x in at) { var p = Look.Cam.WorldToScreenPoint(x.Value); if (p.z > 0 && ((Vector2)p - m).magnitude < best) { best = ((Vector2)p - m).magnitude; HoverFleet = x.Key; } } if (HoverFleet == 0) { best = 34; for (int i = 0; i < stars.Count; i++) { if (!Known(i)) continue; var p = Look.Cam.WorldToScreenPoint(Pos(i)); if (p.z > 0 && ((Vector2)p - m).magnitude < best) { best = ((Vector2)p - m).magnitude; Hover = i; } } }
            if (In.Down(0)) down = m; if (In.Up(0) && (m - down).magnitude < 8) { if (HoverFleet != 0) { SelFleet = HoverFleet; Main.I.Sfx.Ui("select"); } else if (Hover >= 0) { bool dbl = Sel == Hover && Time.unscaledTime - lastClick < 0.4f; lastClick = Time.unscaledTime; Sel = Hover; Main.I.Sfx.Ui("select"); if (dbl && g.S.systems[Sel].visited) Main.I.GoSystem(Sel); } else SelFleet = 0; }
            if (In.Up(1) && rig.dragged < 6 && SelFleet != 0 && Hover >= 0) { var f = g.FleetById(SelFleet); if (f != null && f.faction == 0) { string p = g.MoveFleet(SelFleet, Hover); Main.I.Hud.Say(p); if (p == "") Main.I.Sfx.Ui("order"); } }
        }
        public void FocusSystem(int s) { Sel = s; rig.wantAt = Pos(s); rig.wantDist = Mathf.Min(rig.wantDist, 330); } public void Destroy() => Object.Destroy(root.gameObject);
    }
}
