using System.Collections.Generic;
using System.Linq;
using MLS.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MLS
{
    /// <summary>The drawing office: one hull, its slots, and the ship as it will look.</summary>
    public class DesignView
    {
        public readonly Rig rig = new Rig { min = 8, max = 500, smooth = 7 }; public readonly Transform root; readonly Game g; readonly Fx fx; public string Hull = ""; public List<string> Parts = new List<string>(); public int Slot = -1; public string Name = ""; public int Loaded, Skin; ShipView ship; string shown = ""; Material floor; float idle; public Vector2 offset;
        public DesignView(Game g, Fx fx, Transform parent) { this.g = g; this.fx = fx; root = new GameObject("Design").transform; root.SetParent(parent, false); root.gameObject.SetActive(false); }
        public void Enter() { root.gameObject.SetActive(true); Look.Studio(); if (Hull == "") { string h = g.FirstHull(); if (h != "") SetHull(h); } if (ship != null) Frame(); }
        public void Leave() => root.gameObject.SetActive(false);
        public void SetHull(string id) { Hull = id; Skin = 0; Loaded = 0; var h = g.Db.Hull(id); Parts = h.slots.Select(s => "").ToList(); Name = NewName(h.name); Slot = 0; }
        public void Load(Design d) { Hull = d.hull; Parts = d.parts.ToList(); Skin = d.skin; Name = d.name; Loaded = d.id; Slot = 0; }
        static readonly string[] Names = { "Vanguard", "Aurora", "Resolute", "Longbow", "Meridian Star", "Halcyon", "Ironclad", "Tempest", "Pathway", "Sentinel", "Morning Light", "Orion", "Bulwark", "Far Shore", "Defiant Hope", "Kingfisher", "Northwind", "Steadfast" };
        string NewName(string hull) { foreach (var n in Names.OrderBy(x => (x.Length * 7 + g.S.designs.Count * 5) % 17)) if (!g.S.designs.Any(d => d.name == n)) return n; return hull + " " + (g.S.designs.Count + 1); }
        void Frame() { rig.Set(Vector3.zero, 215, 18, ship.length * 1.45f); rig.min = ship.length * 0.5f; rig.max = ship.length * 3; Look.Cam.nearClipPlane = Mathf.Max(0.2f, ship.length * 0.02f); Look.Cam.farClipPlane = 6000; }
        public void Tick(float dt)
        {
            string key = Hull + string.Join(",", Parts) + Skin; if (Hull != "" && key != shown) { bool same = shown.StartsWith(Hull) && ship != null; shown = key; if (ship != null) Object.Destroy(ship.gameObject); ship = ModelLib.Ship(Hull, Parts, 0, root, Skin); if (!same) Frame(); } if (ship == null) return; ship.Thrust(0.25f, dt); float ud = Time.unscaledDeltaTime;
            rig.Orbit(!In.OverUi); if (In.Held(0) && !In.OverUi) { rig.wantYaw += In.Delta.x * 0.25f; rig.wantPitch = Mathf.Clamp(rig.wantPitch - In.Delta.y * 0.2f, -70, 80); idle = 0; } if (In.Held(1)) idle = 0; idle += ud; if (idle > 4) rig.wantYaw += 5 * ud; rig.Apply(ud); Look.Cam.transform.position += Look.Cam.transform.right * offset.x * rig.dist + Look.Cam.transform.up * offset.y * rig.dist;
            float L = ship.length; for (int i = 1; i <= 7; i++) Circle(L * 0.22f * i, new Color(0.15f, 0.40f, 0.65f, 0.22f - i * 0.026f), -L * 0.22f); for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; fx.Line("line", new Vector3(Mathf.Cos(a) * L * 0.22f, -L * 0.22f, Mathf.Sin(a) * L * 0.22f), new Vector3(Mathf.Cos(a) * L * 1.5f, -L * 0.22f, Mathf.Sin(a) * L * 1.5f), L * 0.004f, new Color(0.15f, 0.4f, 0.65f, 0.2f), Color.clear); }
            for (int i = 0; i < ship.slots.Length; i++) if (ship.slots[i] != null) { bool on = i == Slot, empty = Parts[i] == ""; var p = ship.slots[i].position; if (on) fx.Spot("mark", p, L * (0.10f + 0.01f * Mathf.Sin(Time.unscaledTime * 5)), new Color(0.4f, 1.6f, 1.9f)); else if (empty) fx.Spot("mark", p, L * 0.05f, new Color(1.5f, 0.6f, 0.2f, 0.8f)); if (!In.OverUi && In.Up(0)) { var s = Look.Cam.WorldToScreenPoint(p); if (s.z > 0 && ((Vector2)s - In.Pos).magnitude < 20) { Slot = i; Main.I.Sfx.Ui("select"); } } }
        }
        void Circle(float r, Color c, float y) { var a = new Vector3(r, y, 0); for (int i = 1; i <= 72; i++) { float t = i * Mathf.PI / 36; var b = new Vector3(Mathf.Cos(t) * r, y, Mathf.Sin(t) * r); fx.Line("line", a, b, ship.length * 0.004f, c); a = b; } }
        public void Destroy() => Object.Destroy(root.gameObject);
    }

    /// <summary>A space battle you can watch and command.</summary>
    public class BattleView
    {
        class SV { public BattleShip s; public ShipView v; public MeshRenderer bubble; public Material bm; public float hit; public Vector3 at; public float dying = -1, boom; public bool gone; public float[] last; } class Trail { public Vector3 off, prev; public float age, puff; }
        public readonly Rig rig = new Rig { min = 40, max = 1500, smooth = 5 }; public readonly Transform root; readonly Fx fx; readonly Game g; public readonly BattleSim sim; readonly Dictionary<int, SV> ships = new Dictionary<int, SV>(); readonly Dictionary<int, Trail> trails = new Dictionary<int, Trail>(); public readonly List<int> Sel = new List<int>(); public int Hover; Vector2 boxFrom; public bool Boxing, Attack, Paused; public Rect BoxRect; public float Speed = 1; public float after; public bool Follow = true; readonly List<Transform> planets = new List<Transform>(); float shake; public readonly int sys;

        public BattleView(Game g, Fx fx, Transform parent)
        {
            this.g = g; this.fx = fx; sys = g.S.battle.sys; root = new GameObject("Battle").transform; root.SetParent(parent, false); sim = g.OpenBattle(); foreach (var s in sim.Ships) { var v = new SV { s = s, v = ModelLib.Ship(s.st.hull.id, s.st.parts.Select(p => p?.id ?? "").ToList(), s.faction, root, Mathf.Max(0, g.Db.metals.IndexOf(s.st.metal))) }; v.v.transform.localScale = Vector3.one * (s.st.hull.length / v.v.length); v.last = new float[s.st.parts.Count]; if (s.st.shield > 0) { var c = Look.GlowOf(s.faction); v.bm = Look.Glow("hex", 2, true, c * 1.1f); v.bubble = ModelLib.Shape(ModelLib.Dome, v.bm, v.v.transform, "bubble"); var b = v.v.view.model.bounds; v.bubble.transform.localPosition = b.center; v.bubble.transform.localScale = new Vector3(b.extents.x * 1.35f + 1, b.extents.y * 1.5f + 1, b.extents.z * 1.2f + 1); v.bubble.enabled = false; } ships[s.id] = v; Pose(v, 1); }
            var d = g.SDef(sys); int n = d.bodies.FindIndex(b => b.home); if (n < 0) n = 0; if (d.bodies.Count > 0) { Planet(n, new Vector3(-1750, -1150, 2900), 1500); int m = d.bodies.FindIndex(b => b.moonOf == n); if (m >= 0) Planet(m, new Vector3(2400, 500, 2600), 210); }
            rig.Set(new Vector3(0, 0, -150), 20, 20, 880);
        }
        void Planet(int body, Vector3 at, float r)
        {
            string type = g.WorldType(sys, body); var m = Globe.Of(g, sys, body, type); m.SetVector("_SunPos", new Vector4(-0.25f, 0.5f, -0.65f, 0)); var o = new GameObject(type).transform; o.SetParent(root, false); o.localPosition = at; ModelLib.Shape(ModelLib.Sphere, m, o).transform.localScale = Vector3.one * r; o.GetChild(0).localRotation = Quaternion.Euler(14, 150, 8); float air = m.GetFloat("_RimAmt"); if (air > 0.3f) { var c = m.GetColor("_Rim"); var am = Look.Glow(null, 1, true, new Color(c.r, c.g, c.b, air)); am.SetVector("_P", new Vector4(1.9f, 2.6f, 0, 0)); am.SetVector("_SunPos", new Vector4(-0.25f, 0.5f, -0.65f, 0)); ModelLib.Shape(ModelLib.Sphere, am, o, "air").transform.localScale = Vector3.one * r * 1.06f; }
            if (type == "ringed") { var rm = Look.Glow("pl_rings", 5, false, Color.white); rm.SetVector("_SunPos", new Vector4(-0.25f, 0.5f, -0.65f, 0)); rm.SetVector("_P", new Vector4(0.62f, 1, r, 0)); } planets.Add(o);
        }
        public void Enter() { Look.Space(new Vector3(-0.25f, 0.5f, -0.65f), Look.StarColor(g.SDef(sys).star), SystemView.Tint(sys), 1.25f, sys * 0.8f + SystemView.Drift * 0.37f, 1500, 2, 9000); }
        Vector3 W(BattleShip s) => new Vector3(s.pos.x, s.y, s.pos.y);
        void Pose(SV v, float k) { var s = v.s; v.at = Vector3.Lerp(v.at, W(s), k); var t = v.v.transform; t.position = v.at; t.rotation = Quaternion.Slerp(t.rotation, Quaternion.Euler(0, s.heading * Mathf.Rad2Deg, s.roll * Mathf.Rad2Deg), k); }

        public void Tick(float dt)
        {
            float ud = Time.unscaledDeltaTime; float bt = Paused ? 0 : Mathf.Min(dt, 0.05f) * Speed; for (float left = bt; left > 0.0001f;) { float st = Mathf.Min(0.034f, left); left -= st; sim.Step(st); foreach (var e in sim.Events) On(e); sim.Events.Clear(); }
            if (sim.Finished) after += bt; foreach (var v in ships.Values) One(v, bt); Shots(bt); foreach (var p in planets) p.GetChild(0).Rotate(0, -0.25f * bt, 0, Space.Self); if (Main.I.Cinema) { rig.Apply(0); if (shake > 0.01f) { shake *= Mathf.Exp(-3.5f * ud); Look.Cam.transform.position += Random.insideUnitSphere * shake * 0.6f; } return; } Control(ud); Over();
        }
        /// <summary>Lets the battle run for a while before anybody looks.</summary>
        public void Warm(float seconds) { for (float t = 0; t < seconds; t += 0.034f) { sim.Step(0.034f); sim.Events.Clear(); } foreach (var v in ships.Values) { if (v.s.dead) { v.gone = true; v.v.gameObject.SetActive(false); } else Pose(v, 1); } }
        /// <summary>The largest living ship of a side, for the camera of the opening film.</summary>
        public Vector3 Where(int side) { SV best = null; foreach (var v in ships.Values) if (v.s.side == side && !v.gone && v.dying < 0 && !v.s.st.hull.@fixed && (best == null || v.s.st.hull.length > best.s.st.hull.length)) best = v; return best == null ? Vector3.zero : best.v.transform.position; }
        /// <summary>From inside a shield you do not look at a wall of hexagons.</summary>
        static bool Inside(Transform b) => b.InverseTransformPoint(Look.Cam.transform.position).magnitude < 1.25f;
        void One(SV v, float dt)
        {
            if (v.gone) return; var s = v.s; if (v.dying >= 0)
            {
                v.dying += dt; v.boom -= dt; float L = s.st.hull.length; v.v.transform.position += v.v.transform.forward * s.speed * 0.4f * dt; v.v.transform.Rotate(6 * dt, 3 * dt, 9 * dt); v.v.Thrust(0, dt); if (v.boom <= 0) { v.boom = Random.Range(0.10f, 0.32f); var p = v.v.transform.TransformPoint(new Vector3(Random.Range(-0.06f, 0.06f), Random.Range(-0.04f, 0.05f), Random.Range(-0.4f, 0.4f)) * v.v.length); fx.SpaceBoom(p, L * 0.05f + 1.5f, new Color(1.3f, 0.65f, 0.25f), false); Main.I.Sfx.At("boom_small", p, 0.5f, 900); }
                if (v.dying > 0.25f + L * 0.011f) { var p = v.v.transform.position; fx.SpaceBoom(p, L * 0.22f + 3, s.faction == 6 ? new Color(1.5f, 0.35f, 0.9f) : new Color(1.4f, 0.8f, 0.4f)); for (int i = 0; i < L * 0.12f + 3; i++) fx.Add("fire", new Fx.P { p = p + Random.insideUnitSphere * L * 0.3f, v = Random.onUnitSphere * Random.Range(4f, 26f), s0 = L * 0.05f, s1 = 0.4f, c0 = new Color(1.5f, 0.8f, 0.3f), c1 = Color.clear, life = Random.Range(1f, 3f), rot = i }); Main.I.Sfx.At(L > 60 ? "boom_big" : "boom", p, 1, 1400); Shake(L * 0.03f, p); v.gone = true; v.v.gameObject.SetActive(false); } return;
            }
            Pose(v, 1 - Mathf.Exp(-14 * Mathf.Max(dt, 0.0001f))); v.v.Thrust(s.st.hull.@fixed ? 0 : Mathf.Clamp01(0.2f + 0.8f * s.speed / Mathf.Max(1, s.st.speed)), dt); float hurt = 1 - s.hp / s.st.hp; v.v.view.State(1000, hurt); if (hurt > 0.5f && Random.value < dt * 6) fx.Fire(v.v.transform.TransformPoint(new Vector3(Random.Range(-0.05f, 0.05f), 0.03f, Random.Range(-0.3f, 0.3f)) * v.v.length), s.st.hull.length * 0.035f + 0.6f, 0.6f, Random.insideUnitSphere * 2);
            var t = sim.Get(s.target); if (t != null) for (int i = 0; i < v.v.weapons.Length; i++) if (v.v.weapons[i] != null) v.v.Aim(i, W(t), dt); if (v.bubble != null) { v.hit -= dt * 1.7f; v.bubble.enabled = v.hit > 0 && !Inside(v.bubble.transform); if (v.hit > 0) { var p = v.bm.GetVector("_P"); p.w = Mathf.Clamp01(v.hit); v.bm.SetVector("_P", p); } }
        }
        void On(BattleEvent e)
        {
            ships.TryGetValue(e.a, out var a); ships.TryGetValue(e.b, out var b); switch (e.type)
            {
                case "fire": { if (a == null || a.gone) return; var m = a.v.Muzzle(e.slot); var to = b != null ? b.v.transform.position + (e.hit ? Random.insideUnitSphere * b.s.st.hull.length * 0.12f : Random.onUnitSphere * (b.s.st.hull.length * 0.5f + 14)) : m; var c = Look.GlowOf(a.s.faction); float k = a.s.st.hull.length < 50 ? 0.8f : a.s.st.hull.length < 100 ? 1.2f : 1.7f;
                    if (e.comp == "beam") { fx.Beam(m, to, 0.9f * k, c * 1.5f, 0.32f); Main.I.Sfx.At("laser", m, 0.55f, 700); } else if (e.comp == "lance") { fx.Beam(m, to, 3.0f * k, c * 2.2f, 0.75f); fx.Lamp_(m, c, 6000, 120, 0.5f); Main.I.Sfx.At("lance", m, 1, 1200); Shake(0.5f, m); } else { trails[Newest(e)] = new Trail { off = m - W(a.s), prev = m }; var mc = e.comp == "plasma" ? c : e.comp == "railgun" ? new Color(0.7f, 1.1f, 2.0f) : new Color(1.5f, 0.95f, 0.45f); fx.Muzzle(m, (e.comp == "railgun" ? 3 : 1.6f) * k, mc); Main.I.Sfx.At(e.comp == "missile" || e.comp == "torpedo" ? "rocket" : e.comp == "plasma" ? "plasma" : e.comp == "railgun" ? "rail" : "gun", m, e.comp == "railgun" ? 0.8f : 0.35f, 700); } break; }
                case "hit": { var p = new Vector3(e.x, e.y, e.z); if (a != null) p = Vector3.Lerp(p, a.v.transform.position, 0.35f); if (e.comp == "torpedo") { fx.SpaceBoom(p, 7, new Color(1.0f, 0.8f, 1.8f)); Main.I.Sfx.At("boom", p, 0.8f, 900); } else if (e.kind == "explosive") { fx.SpaceBoom(p, 2.6f, new Color(1.4f, 0.7f, 0.3f), false); Main.I.Sfx.At("boom_small", p, 0.45f, 700); } else if (e.comp == "plasma") { fx.SpaceBoom(p, 3, b != null ? Look.GlowOf(b.s.faction) : Color.white, false); } else fx.Sparks(p, 7, 22, new Color(1.6f, 1.1f, 0.5f), 0.3f, 0); break; }
                case "shield": if (a?.bubble != null) { a.hit = 1; var from = b != null ? b.v.transform.position : a.v.transform.position + Vector3.up; var o = a.bubble.transform.InverseTransformPoint(from).normalized; a.bm.SetVector("_P", new Vector4(o.x, o.y, o.z, 1)); } break;
                case "pd": { if (a == null) return; var m = a.v.Muzzle(e.slot); var p = new Vector3(e.x, e.y, e.z); fx.Beam(m, p, 0.35f, new Color(1.6f, 1.2f, 0.5f), 0.10f); if (e.hit) fx.SpaceBoom(p, 1.6f, new Color(1.4f, 0.8f, 0.4f), false); break; }
                case "dead": if (a != null && a.dying < 0) { a.dying = 0; if (a.bubble != null) a.bubble.enabled = false; Sel.Remove(e.a); a.v.view.State(1000, 1); } break;
                case "fled": if (a != null) { fx.SpaceBoom(a.v.transform.position, 6, new Color(0.4f, 0.9f, 1.8f)); a.gone = true; a.v.gameObject.SetActive(false); Sel.Remove(e.a); Main.I.Sfx.At("warp", a.v.transform.position, 0.7f, 1200); } break;
            }
        }
        int Newest(BattleEvent e) { for (int i = sim.Shots.Count - 1; i >= 0; i--) if (sim.Shots[i].from == e.a && sim.Shots[i].comp == e.comp && !trails.ContainsKey(sim.Shots[i].id)) return sim.Shots[i].id; return -1; }
        void Shots(float dt)
        {
            foreach (var q in sim.Shots)
            {
                if (!trails.TryGetValue(q.id, out var t)) trails[q.id] = t = new Trail { prev = new Vector3(q.x, q.y, q.z) }; t.age += dt; var p = new Vector3(q.x, q.y, q.z) + t.off * Mathf.Exp(-t.age * 5); var c = Look.GlowOf(ships.TryGetValue(q.from, out var o) ? o.s.faction : 0); var dir = (p - t.prev).normalized; switch (q.comp)
                {
                    case "missile": case "torpedo": { bool big = q.comp == "torpedo"; fx.Spot("glow", p, big ? 15 : 6, big ? new Color(0.9f, 0.7f, 1.9f) : new Color(1.7f, 0.9f, 0.4f)); fx.Spot("flash", p, big ? 6 : 2.4f, Color.white * 1.6f, Time.time * 9); t.puff -= dt; if (t.puff <= 0 && dt > 0) { t.puff = 0.03f; fx.Smoke(p, big ? 1.8f : 0.8f, big ? new Color(0.45f, 0.35f, 0.65f, 0.4f) : new Color(0.42f, 0.42f, 0.45f, 0.4f), big ? 1.5f : 1.0f, Vector3.zero, 2.6f, "dark"); } break; }
                    case "plasma": fx.Spot("glow", p, 14, c * 1.2f); fx.Spot("flash", p, 6, Color.white * 1.4f, Time.time * 7); fx.Line("beam", p, p - dir * 16, 3, c, Color.clear); break; case "railgun": fx.Line("beam", p, p - dir * 60, 1.3f, new Color(0.8f, 1.3f, 2.4f), Color.clear); break; default: fx.Line("beam", p, p - dir * 15, 0.8f, new Color(2.2f, 1.5f, 0.6f), Color.clear); break;
                }
                t.prev = p;
            }
            if (trails.Count > 400) foreach (int k in trails.Keys.Where(k => !sim.Shots.Any(q => q.id == k)).ToList()) trails.Remove(k);
        }
        void Shake(float s, Vector3 p) => shake = Mathf.Min(5, shake + s * Mathf.Clamp01(1.5f - (p - Look.Cam.transform.position).magnitude / 900));
        void Control(float ud)
        {
            bool ui = In.OverUi; var m = In.Pos; rig.Orbit(!ui); Vector3 go = Vector3.zero; if (In.Hold(Key.W)) go.z++; if (In.Hold(Key.S)) go.z--; if (In.Hold(Key.A)) go.x--; if (In.Hold(Key.D)) go.x++; if (go != Vector3.zero) { Follow = false; rig.wantAt += Quaternion.Euler(0, rig.yaw, 0) * go * rig.dist * ud * 0.9f; } if (In.Key(Key.F)) Follow = true;
            if (Follow) { var c = Vector3.zero; float n = 0; foreach (var v in ships.Values) { if (v.gone || v.dying >= 0) continue; float w = Sel.Count > 0 ? (Sel.Contains(v.s.id) ? 1 : 0) : (1 + v.s.st.hull.length * 0.02f) * (v.s.side == 0 ? 1 : 0.3f); c += v.at * w; n += w; } if (n > 0) rig.wantAt = c / n; } rig.wantAt = Vector3.ClampMagnitude(rig.wantAt, 1200); rig.Apply(ud); if (shake > 0.01f) { shake *= Mathf.Exp(-3.5f * ud); Look.Cam.transform.position += Random.insideUnitSphere * shake; }
            Hover = 0; if (!ui) { float best = 30; foreach (var v in ships.Values) { if (v.gone || v.dying >= 0) continue; var p = Look.Cam.WorldToScreenPoint(v.at); if (p.z < 0) continue; float r = Mathf.Max(0, v.s.st.hull.length * 0.4f / p.z * Screen.height), d = ((Vector2)p - m).magnitude - r; if (d < best) { best = d; Hover = v.s.id; } } }
            if (In.Down(0) && !ui) { if (Attack && Sel.Count > 0) { Order_(m); Attack = false; return; } boxFrom = m; Boxing = true; } if (Boxing) { var a = Vector2.Min(boxFrom, m); BoxRect = new Rect(a, Vector2.Max(boxFrom, m) - a); if (!In.Held(0)) { Boxing = false; if (!In.Shift) Sel.Clear(); if (BoxRect.size.magnitude > 9) { foreach (var v in ships.Values) if (Mine(v)) { var p = Look.Cam.WorldToScreenPoint(v.at); if (p.z > 0 && BoxRect.Contains(p) && !Sel.Contains(v.s.id)) Sel.Add(v.s.id); } } else if (Hover != 0 && Mine(ships[Hover])) Sel.Add(Hover); if (Sel.Count > 0) Main.I.Sfx.Ui("select"); } }
            if (In.Up(1) && rig.dragged < 6 && !ui && Sel.Count > 0) Order_(m); if (In.Ctrl && In.Key(Key.A)) { Sel.Clear(); Sel.AddRange(ships.Values.Where(Mine).Select(v => v.s.id)); } if (In.Key(Key.H)) { sim.Command(Sel, Order.Hold, default, 0); Main.I.Sfx.Ui("order"); } if (In.Key(Key.X)) sim.Command(Sel, Order.Idle, default, 0);
        }
        static bool Mine(SV v) => v.s.side == 0 && !v.gone && v.dying < 0 && !v.s.st.hull.@fixed;
        void Order_(Vector2 m)
        {
            if (Hover != 0 && ships[Hover].s.side == 1) { sim.Command(Sel, Order.Attack, ships[Hover].s.pos, Hover); fx.Add("mark", new Fx.P { p = ships[Hover].at, s0 = 90, s1 = 30, c0 = new Color(1.8f, 0.3f, 0.2f), c1 = Color.clear, life = 0.5f }); Main.I.Sfx.Ui("attack"); return; }
            var r = Look.Cam.ScreenPointToRay(m); if (Mathf.Abs(r.direction.y) < 0.02f) return; float t = -r.origin.y / r.direction.y; if (t < 0) return; var p = r.GetPoint(t); sim.Command(Sel, Order.Move, new V2(p.x, p.z), 0); fx.Add("ring", new Fx.P { p = p, s0 = 70, s1 = 12, c0 = new Color(0.3f, 1.4f, 0.8f), c1 = Color.clear, life = 0.5f, mode = 1 }); Main.I.Sfx.Ui("order");
        }
        void Over()
        {
            foreach (var v in ships.Values)
            {
                if (v.gone || v.dying >= 0) continue; var s = v.s; bool sel = Sel.Contains(s.id); var up = Look.Cam.transform.up; float L = s.st.hull.length, h = rig.dist * 0.0045f; var p = v.at + up * (L * 0.22f + 6 + h * 2); float w = Mathf.Clamp(L * 0.42f, rig.dist * 0.03f, rig.dist * 0.10f); fx.Bar(p, w, s.hp / s.st.hp, s.side == 1 ? new Color(1, 0.26f, 0.18f, 1) : s.faction == 0 ? new Color(0.35f, 0.95f, 0.5f, 1) : new Color(0.9f, 0.85f, 0.35f, 1), h); if (s.st.shield > 0) fx.Bar(p + up * h * 1.7f, w, s.shield / s.st.shield, new Color(0.35f, 0.75f, 1, 1), h * 0.7f); if (sel || Hover == s.id) { float far = (v.at - Look.Cam.transform.position).magnitude, big = (L * 1.1f + 8) / Mathf.Max(1, far); fx.Spot("mark", v.at, L * 1.1f + 8, (sel ? new Color(0.2f, 1.0f, 0.7f, 0.7f) : s.side == 1 ? new Color(1.1f, 0.25f, 0.15f, 0.6f) : new Color(0.6f, 0.6f, 0.6f, 0.4f)) * Mathf.Clamp01(1.5f - big * 2.2f)); } if (sel && s.order == Order.Move) fx.Line("line", v.at, new Vector3(s.goal.x, 0, s.goal.y), h * 0.5f, new Color(0.2f, 0.9f, 0.6f, 0.4f)); if (sel && s.orderTarget != 0 && ships.TryGetValue(s.orderTarget, out var t)) fx.Line("line", v.at, t.at, h * 0.5f, new Color(1, 0.3f, 0.2f, 0.4f));
            }
        }
        public void Destroy() => Object.Destroy(root.gameObject);
    }

    /// <summary>Behind the main menu: Earth at dawn, and what we hope to build.</summary>
    public class MenuView
    {
        readonly Transform root; readonly Fx fx; readonly List<(ShipView v, Vector3 p, float s)> ships = new List<(ShipView, Vector3, float)>(); readonly Transform earth; readonly ModelView yard; float t; readonly Vector3 sun = new Vector3(-0.72f, 0.40f, -0.38f);
        public MenuView(Fx fx, Transform parent)
        {
            this.fx = fx; root = new GameObject("Menu").transform; root.SetParent(parent, false); earth = new GameObject("earth").transform; earth.SetParent(root, false); earth.localPosition = new Vector3(330, -480, 1150); var m = new Material(Look.Planet("earth")); m.SetVector("_SunPos", new Vector4(sun.x, sun.y, sun.z, 0)); var b = ModelLib.Shape(ModelLib.Sphere, m, earth); b.transform.localScale = Vector3.one * 620; b.transform.localRotation = Quaternion.Euler(-24, 95, 10); var am = Look.Glow(null, 1, true, new Color(0.3f, 0.55f, 1, 1.0f)); am.SetVector("_P", new Vector4(1.9f, 2.6f, 0, 0)); am.SetVector("_SunPos", new Vector4(sun.x, sun.y, sun.z, 0)); ModelLib.Shape(ModelLib.Sphere, am, earth, "air").transform.localScale = Vector3.one * 620 * 1.06f;
            yard = ModelLib.Spawn("shipyard", 0, root); yard.transform.localPosition = new Vector3(215, -22, 420); yard.transform.localRotation = Quaternion.Euler(6, -52, 4); void S(string h, string[] p, Vector3 at, float s) { var v = ModelLib.Ship(h, p, 0, root); ships.Add((v, at, s)); }
            S("battleship", new[] { "lance", "railgun", "railgun", "plasma", "plasma", "pointdef", "pointdef", "torpedo", "beam", "torch", "torch", "torch", "torch", "antimattercore", "fusioncore", "fusioncore", "phase", "deflector", "plate", "plate", "targeting", "warpdrive" }, new Vector3(70, 26, 250), 1); S("frigate", new[] { "railgun", "beam", "missile", "missile", "iondrive", "iondrive", "fusioncore", "pile", "deflector", "plate", "targeting", "repair" }, new Vector3(-30, 52, 330), 1.05f); S("corvette", new[] { "beam", "autocannon", "autocannon", "iondrive", "iondrive", "pile", "plate", "scanner" }, new Vector3(18, -12, 180), 1.1f); S("interceptor", new[] { "autocannon", "autocannon", "chemical", "fuelcell", "targeting" }, new Vector3(-6, 4, 78), 1.2f); S("interceptor", new[] { "autocannon", "autocannon", "chemical", "fuelcell", "targeting" }, new Vector3(13, 12, 96), 1.2f);
        }
        public void Enter() { root.gameObject.SetActive(true); Look.Space(sun, new Color(1, 0.86f, 0.68f), new Color(0.75f, 0.85f, 1.15f), 1.2f, 1.1f, 900, 1, 9000); }
        public void Leave() => root.gameObject.SetActive(false);
        public void Tick(float dt)
        {
            t += dt; Look.Cam.transform.SetPositionAndRotation(new Vector3(Mathf.Sin(t * 0.05f) * 9, 6 + Mathf.Sin(t * 0.08f) * 3, 0), Quaternion.Euler(1.2f, Mathf.Sin(t * 0.04f) * 2.4f + 3, 0)); earth.GetChild(0).Rotate(0, -0.35f * dt, 0, Space.Self); var y = yard.Part("spin"); if (y != null) y.Rotate(0, 0, 7 * dt); for (int i = 0; i < ships.Count; i++) { var s = ships[i]; s.v.transform.localPosition = s.p + new Vector3(Mathf.Sin(t * 0.21f + i * 2) * 1.8f, Mathf.Sin(t * 0.33f + i * 1.3f) * 1.4f, Mathf.Sin(t * 0.12f + i) * 7); s.v.transform.localRotation = Quaternion.Euler(Mathf.Sin(t * 0.33f + i) * 0.8f, 28 + Mathf.Sin(t * 0.2f + i) * 1.2f, Mathf.Sin(t * 0.21f + i * 2) * 2.4f); s.v.Thrust(0.75f, dt); } fx.Spot("glow", sun.normalized * 5000, 2600, new Color(1.2f, 0.85f, 0.55f) * 0.8f);
        }
    }
}
