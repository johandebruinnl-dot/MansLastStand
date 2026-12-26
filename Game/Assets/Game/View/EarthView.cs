using System.Collections.Generic;
using System.Linq;
using MLS.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MLS
{
    /// <summary>The home continent: buildings, vehicles, battles on the ground, and everything the player does with the mouse there.</summary>
    public class EarthView
    {
        class BView { public readonly List<ModelView> more = new List<ModelView>(); public int id, faction, size; public string type; public ModelView v; public string model; public float y, top, smoke, fire, rise; public V2 pos; public bool done, off; }
        class UView { public int id, faction; public string type; public ModelView v; public Vector3 p; public float head, aim, alt, walked, dust, crush; public bool air; public Quaternion tilt = Quaternion.identity; }
        class Missile { public Vector3 a, b; public float t, eta, arc, puff; public Color c; } class Wreck { public ModelView v; public float age, life, sink; public Vector3 p; } class Later { public float t; public System.Action act; }
        readonly Dictionary<int, BView> bs = new Dictionary<int, BView>(); readonly Dictionary<int, UView> us = new Dictionary<int, UView>(); readonly List<Missile> missiles = new List<Missile>(); readonly List<Wreck> wrecks = new List<Wreck>(); readonly List<Later> later = new List<Later>();
        public readonly Rig rig = new Rig { min = 26, max = 260, smooth = 10 }; public readonly Transform root; public Ground ground; readonly Game g; readonly Fx fx; readonly Material ghostOk, ghostBad, domeMat; ModelView ghost; public string Placing = ""; public string PlaceProblem = "";
        public readonly List<int> Sel = new List<int>(); public int SelB; readonly Dictionary<int, List<int>> groups = new Dictionary<int, List<int>>(); public bool AttackMove; Vector2 boxFrom; public bool Boxing; float lastClick; int lastClickId; public int Hover, HoverB; Texture2D fog; readonly float[] fogV = new float[100 * 100]; Color32[] fogPx = new Color32[100 * 100]; Vector2 midFrom; float fogT; public Rect BoxRect;
        float shake; readonly Dictionary<int, Transform> domes = new Dictionary<int, Transform>(); readonly System.Random rnd = new System.Random(3);

        public EarthView(Game g, Fx fx, Transform parent)
        {
            this.g = g; this.fx = fx; root = new GameObject("Earth").transform; root.SetParent(parent, false); ground = new Ground(g.Map, root, g.Home.climate); ghostOk = Look.Glow("white", 6, false, new Color(0.25f, 0.95f, 1.6f, 0.55f)); ghostBad = Look.Glow("white", 6, false, new Color(1.7f, 0.22f, 0.12f, 0.55f)); domeMat = Look.Glow("hex", 2, true, new Color(0.2f, 0.7f, 1.4f)); domeMat.SetVector("_P", new Vector4(0, 99, 0, 0.16f));
            fog = new Texture2D(100, 100, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; var b = g.Map.Bases[0]; rig.Set(ground.On(b), g.Map.Facing(0), 50, 120); Sync(true); Fog(10);
        }
        public void Enter() { root.gameObject.SetActive(true); Look.Earth(Climate.Of(g.Home.climate), g.Home.Earth ? "G" : g.SDef(0).star); Shader.SetGlobalTexture("_FowTex", fog); }
        public void Leave() { root.gameObject.SetActive(false); CancelPlacing(); Boxing = false; }
        public void Focus(V2 p, float dist = 0) { rig.wantAt = ground.On(p); if (dist > 0) rig.wantDist = dist; }

        // ---------------------------------------------------------------- keep the pictures equal to the game
        /// <summary>In the first age the Command Center is still a town hall.</summary>
        string ModelOf(Building b) => b.type == "hq" && b.faction == 0 && g.S.age == 1 ? "hq_town" : b.type;
        /// <summary>The old hall comes down in a cloud of dust and the new building rises in its place.</summary>
        void Renew(BView v, string model, bool show)
        {
            var old = v.v.gameObject; var p = v.v.transform.localPosition; var r = v.v.transform.localRotation; v.model = model; v.v = ModelLib.Spawn(model, v.faction, root); v.v.transform.localPosition = p; v.v.transform.localRotation = r; v.top = v.v.model.bounds.max.y; v.more.Clear(); Object.Destroy(old); if (!show) return; v.rise = 0.01f;
            for (int i = 0; i < 40; i++) { var q = p + new Vector3(Random.Range(-10f, 10f), Random.Range(0.5f, 9f), Random.Range(-10f, 10f)); fx.Smoke(q, 4.5f, new Color(0.46f, 0.41f, 0.34f, 0.55f), Random.Range(2f, 4.5f), new Vector3(Random.Range(-3f, 3f), Random.Range(0.6f, 2.5f), Random.Range(-3f, 3f))); }
        }
        void Sync(bool first = false)
        {
            foreach (var b in g.S.buildings) if (!bs.TryGetValue(b.id, out var v)) { var d = g.Db.Building(b.type); v = new BView { id = b.id, faction = b.faction, type = b.type, size = d.size, pos = b.pos, done = b.done }; v.y = ground.Flatten(b.pos, d.size); v.model = ModelOf(b); v.v = ModelLib.Spawn(v.model, b.faction, root); v.v.transform.localPosition = new Vector3(b.pos.x, v.y, b.pos.y); v.v.transform.localRotation = Quaternion.Euler(0, g.Map.Facing(b.faction), 0); if (d.weapon != null || g.Ground(d) != null) v.v.transform.localRotation = Quaternion.Euler(0, d.quarry ? 180 : 0, 0); v.top = v.v.model.bounds.max.y; bs[b.id] = v; if (v.done) Finished(v); }
            foreach (var u in g.S.units) if (!us.ContainsKey(u.id)) { var d = g.Db.Unit(u.type); var v = new UView { id = u.id, faction = u.faction, type = u.type, air = d.air, alt = d.air ? (d.hidden ? 11 : 15) : 0, p = new Vector3(u.pos.x, 0, u.pos.y), head = u.heading, aim = u.aim }; v.v = ModelLib.Spawn(u.type, u.faction, root); us[u.id] = v; }
            List<int> dead = null; foreach (var k in bs.Keys) if (g.BuildingById(k) == null) (dead = dead ?? new List<int>()).Add(k); if (dead != null) foreach (int k in dead) { var v = bs[k]; bs.Remove(k); if (v.v != null) Object.Destroy(v.v.gameObject); if (domes.TryGetValue(k, out var dm)) { Object.Destroy(dm.gameObject); domes.Remove(k); } if (SelB == k) SelB = 0; if (v.type == "mine" || v.type == "quarry") ground.ShowOre(v.pos); }
            dead = null; foreach (var k in us.Keys) if (g.UnitById(k) == null) (dead = dead ?? new List<int>()).Add(k); if (dead != null) foreach (int k in dead) { var v = us[k]; us.Remove(k); if (v.v != null) Object.Destroy(v.v.gameObject); Sel.Remove(k); }
        }
        void Finished(BView v) { if (v.type == "shield") { var r = ModelLib.Shape(ModelLib.Dome, domeMat, v.v.transform, "dome"); r.transform.localScale = Vector3.one * 34; domes[v.id] = r.transform; } }

        public void Tick(float dt, bool active)
        {
            Sync(); Fog(dt); float now = Time.time; bool run = !Main.I.Paused;
            foreach (var b in g.S.buildings)
            {
                var v = bs[b.id]; bool see = b.faction == 0 || g.Visible(b.pos) || (g.Explored(b.pos) && v.v.gameObject.activeSelf) || g.Explored(b.pos); v.v.Show(see); if (!see) continue; var d = g.Db.Building(b.type); if (b.done && !v.done) { v.done = true; Finished(v); } while (v.more.Count < b.level - 1 && b.done) { var add = ModelLib.Spawn($"{b.type}_l{v.more.Count + 2}", b.faction, v.v.transform); v.more.Add(add); } float hurt = b.done ? 1 - b.hp / d.hp : 0; string md = ModelOf(b); if (v.model != md) Renew(v, md, active); if (v.rise > 0) { if (run) v.rise += dt / 5.5f; if (v.rise >= 1) v.rise = 0; else if (active && Random.value < dt * 26) fx.Sparks(v.v.transform.TransformPoint(new Vector3(Random.Range(-1f, 1f) * v.size * 1.7f, v.top * v.rise, Random.Range(-1f, 1f) * v.size * 1.7f)), 6, 5, new Color(0.7f, 1.2f, 1.9f), 0.07f); } v.v.State(v.rise > 0 ? v.y - 0.2f + (v.top + 0.8f) * v.rise : b.done ? 1000 : v.y - 0.2f + (v.top + 0.8f) * b.progress, b.done ? Mathf.Clamp01(hurt * 1.15f) : 0); foreach (var a in v.more) { a.State(1000, Mathf.Clamp01(hurt * 1.15f)); if (run && active) a.Part("spin")?.Rotate(0, dt * 300, 0, Space.Self); } if (!active) continue; if (b.upgrade >= 0 && run && Random.value < dt * 7) fx.Sparks(v.v.transform.TransformPoint(new Vector3(Random.Range(-1f, 1f) * v.size * 1.7f, Random.Range(0.5f, v.top * 0.8f), Random.Range(-1f, 1f) * v.size * 1.7f)), 5, 5, new Color(1.4f, 1.0f, 0.5f), 0.07f);
                float yaw = v.v.transform.localEulerAngles.y; var t = v.v.Part("turret"); if (t != null) t.localRotation = Quaternion.Euler(0, b.heading * Mathf.Rad2Deg - yaw, 0); if (!b.done) { if (run && Random.value < dt * 5) { var q = v.v.transform.TransformPoint(new Vector3(Random.Range(-1f, 1f) * v.size * 1.7f, (v.top + 0.8f) * b.progress, Random.Range(-1f, 1f) * v.size * 1.7f)); fx.Sparks(q, 5, 5, new Color(1.4f, 1.0f, 0.5f), 0.07f); if (Random.value < 0.3f) fx.Dust(ground.On(b.pos) + new Vector3(Random.Range(-1f, 1f) * v.size * 2, 0.5f, Random.Range(-1f, 1f) * v.size * 2), 2); } continue; }
                float pf = b.faction == 0 && d.power < 0 ? g.PowerFactor : 1; var s = v.v.Part("spin"); if (s != null && run && b.type == "windmill") s.Rotate(0, 0, dt * 34, Space.Self); else if (s != null && run) s.Rotate(0, dt * (b.type == "mine" ? 210 : b.type == "shield" ? 60 : 26) * pf, 0, Space.Self); var sl = v.v.Part("slide"); if (sl != null) sl.localPosition = v.v.model.parts.Find(p => p.name == "slide").pivot + new Vector3(b.queue.Count > 0 ? Mathf.Sin(now * 0.9f) * 4.6f : 0, 0, 0);
                if (!run) continue; v.smoke -= dt; if (v.smoke <= 0 && See(b.pos)) { v.smoke = Random.Range(0.16f, 0.28f); var tr = v.v.transform; if (b.type == "power_coal") { Puff(tr, 3.6f, 14.8f, -3.2f, 1.3f, 0.16f); Puff(tr, 3.6f, 13.2f, 0.4f, 1.3f, 0.16f); } else if (b.type == "cottage") { v.smoke *= 2.4f; Puff(tr, -4.2f, 5.0f, 4.2f, 0.28f, 0.75f); Puff(tr, 4.2f, 5.3f, -4.0f, 0.28f, 0.75f); } else if (b.type == "factory") { Puff(tr, -4.6f, 13.8f, -4.6f, 0.8f, 0.34f); Puff(tr, -4.6f, 12.8f, -2.4f, 0.8f, 0.34f); } else if (b.type == "power_fission") { Puff(tr, -3.6f, 12.8f, -3.4f, 3.0f, 0.86f); Puff(tr, 4f, 11.8f, -3.6f, 2.8f, 0.86f); } }
                if (hurt > 0.45f) { v.fire -= dt; if (v.fire <= 0) { v.fire = Random.Range(0.05f, 0.16f) / hurt; var q = v.v.transform.position + new Vector3(Mathf.Sin(b.id * 7) * v.size, v.top * 0.35f, Mathf.Cos(b.id * 5) * v.size); fx.Fire(q + Random.insideUnitSphere, 2.2f, 0.7f, Vector3.up * 3); fx.Smoke(q + Vector3.up * 2, 1.6f, new Color(0.05f, 0.05f, 0.05f, 0.6f), 3.2f, new Vector3(1.2f, 4, 0.6f), 3.5f); } }
            }
            foreach (var u in g.S.units) Move(u, us[u.id], dt, run, active);
            for (int i = missiles.Count - 1; i >= 0; i--) { var m = missiles[i]; m.t += dt; float k = Mathf.Clamp01(m.t / m.eta); var p = Vector3.Lerp(m.a, m.b, k) + Vector3.up * m.arc * 4 * k * (1 - k); m.puff -= dt; if (m.puff <= 0) { m.puff = 0.025f; fx.Smoke(p, 0.45f, new Color(0.65f, 0.63f, 0.6f, 0.55f), 0.9f, Random.insideUnitSphere * 0.6f, 3); } fx.Spot("glow", p, 2.4f, m.c); if (k >= 1) missiles.RemoveAt(i); }
            for (int i = wrecks.Count - 1; i >= 0; i--) { var w = wrecks[i]; w.age += dt; if (w.age > w.life) { Object.Destroy(w.v.gameObject); wrecks.RemoveAt(i); continue; } float sk = Mathf.Max(0, w.age - w.life + w.sink) / w.sink; w.v.transform.localPosition = w.p + Vector3.down * sk * (w.v.model.bounds.max.y + 1); if (active && sk == 0 && Random.value < dt * 5) fx.Smoke(w.p + Vector3.up * 1.4f, 0.9f, new Color(0.05f, 0.05f, 0.05f, 0.5f), 2.4f, new Vector3(0.8f, 2.6f, 0.4f), 3.4f); }
            for (int i = later.Count - 1; i >= 0; i--) { later[i].t -= dt; if (later[i].t <= 0) { var a = later[i].act; later.RemoveAt(i); a(); } }
            if (!active) return; foreach (var x in domes) { var o = bs[x.Key]; x.Value.position = new Vector3(o.pos.x, o.y, o.pos.y); }
            Camera(dt); if (!Main.I.Cinema) Overlay(); ground.Draw();
        }
        void Puff(Transform t, float x, float y, float z, float s, float grey) => fx.Smoke(t.TransformPoint(new Vector3(x, y, z)), s, new Color(grey, grey, grey, 0.5f), 4.2f, new Vector3(1.5f, 2.6f, 0.8f) + Random.insideUnitSphere * 0.4f, 3.6f);
        bool See(V2 p) { var v = Look.Cam.WorldToViewportPoint(new Vector3(p.x, 5, p.y)); return v.z > 0 && v.x > -0.2f && v.x < 1.2f && v.y > -0.3f && v.y < 1.2f; }

        void Move(Unit u, UView v, float dt, bool run, bool active)
        {
            bool see = u.faction == 0 || g.Visible(u.pos); v.v.Show(see); var want = new Vector3(u.pos.x, 0, u.pos.y); var old = v.p; float k = 1 - Mathf.Exp(-11 * dt); v.p = (want - v.p).sqrMagnitude > 400 ? want : Vector3.Lerp(v.p, want, k); if (!see) return; float moved = (v.p - old).magnitude; v.walked += moved; v.head = Mathf.LerpAngle(v.head * Mathf.Rad2Deg, u.heading * Mathf.Rad2Deg, k) * Mathf.Deg2Rad; v.aim = Mathf.LerpAngle(v.aim * Mathf.Rad2Deg, u.aim * Mathf.Rad2Deg, k) * Mathf.Deg2Rad;
            float speed = moved / Mathf.Max(0.001f, dt); var tr = v.v.transform; float y = Mathf.Max(0, ground.Height(v.p.x, v.p.z)); var yaw = Quaternion.Euler(0, v.head * Mathf.Rad2Deg, 0); var d = g.Db.Unit(u.type);
            if (v.air) { y += v.alt + Mathf.Sin(Time.time * 1.3f + u.id) * 0.5f; v.tilt = Quaternion.Slerp(v.tilt, Quaternion.Euler(Mathf.Clamp(speed * 0.55f, 0, 14), 0, 0), 3 * dt); tr.localPosition = new Vector3(v.p.x, y, v.p.z); tr.localRotation = yaw * v.tilt; foreach (var n in Rotors) { var r = v.v.Part(n); if (r != null && run) r.Rotate(0, 1500 * dt * (n == "rotor1" ? 1 : -1), 0, Space.Self); } }
            else { bool legs = v.v.Legged; v.v.Walk(run ? moved : 0, dt); var nrm = legs ? Vector3.up : ground.Normal(v.p.x, v.p.z); v.tilt = Quaternion.Slerp(v.tilt, Quaternion.FromToRotation(Vector3.up, nrm), 7 * dt); tr.localPosition = new Vector3(v.p.x, y + v.v.Bounce, v.p.z); tr.localRotation = v.tilt * yaw; }
            var t = v.v.Part("turret"); if (t != null) t.localRotation = Quaternion.Euler(0, (v.aim - v.head) * Mathf.Rad2Deg, 0); float hurt = 1 - u.hp / d.hp; v.v.State(1000, hurt * 0.9f); if (!active || !run) return;
            if (!v.air && speed > 2) { v.dust -= dt * speed; if (v.dust <= 0) { v.dust = 2.2f; fx.Dust(tr.TransformPoint(new Vector3(Random.value < 0.5f ? -1.2f : 1.2f, 0.4f, -2)), 1.0f); } v.crush -= moved; if (v.crush <= 0) { v.crush = 1.5f; if (ground.Clear(u.pos, d.radius) > 0) { for (int i = 0; i < 4; i++) fx.Dust(v.v.transform.position + Random.insideUnitSphere * 2, 2); Main.I.Sfx.At("crush", v.p, 0.5f); } } }
            if (hurt > 0.55f && Random.value < dt * 8) fx.Smoke(tr.position + Vector3.up * 2, 0.7f, new Color(0.07f, 0.07f, 0.07f, 0.5f), 1.8f, new Vector3(0.6f, 2.4f, 0.4f), 3);
        }
        static readonly string[] Rotors = { "rotor1", "rotor2" };

        // ---------------------------------------------------------------- things that happen
        public void On(SimEvent e, bool active)
        {
            if (!active && e.type != "unitDead" && e.type != "buildingDead") return; bool see = g.Visible(e.a) || e.faction == 0;
            switch (e.type)
            {
                case "fire": { if (!g.Visible(e.a) && !g.Visible(e.b)) return; var to = Target(e.b); var from = Muzzle(e.id, e.a, to, out string type); var c = Look.GlowOf(e.faction); if (e.text == "energy") { fx.Beam(from, to, type == "laser" ? 0.42f : 0.30f, c * 1.6f, 0.22f); Main.I.Sfx.At("laser", from, 0.8f); } else if (e.text == "explosive") { missiles.Add(new Missile { a = from, b = to, eta = Mathf.Max(0.1f, e.f), arc = V2.Dist(e.a, e.b) * (type == "launcher" ? 0.22f : 0.06f), c = new Color(1.8f, 0.9f, 0.4f) }); fx.Muzzle(from, 1.1f, new Color(1.4f, 0.8f, 0.4f)); for (int i = 0; i < 3; i++) fx.Dust(from, 1.4f); Main.I.Sfx.At("rocket", from, 0.7f); } else { bool big = type.EndsWith("heavy") || type == "tank"; fx.Tracer(from, to, e.f, big ? 0.34f : 0.16f, new Color(2.4f, 1.5f, 0.6f), big ? 5 : 3); fx.Muzzle(from, big ? 1.5f : 0.7f, new Color(1.5f, 0.95f, 0.45f)); if (big) fx.Smoke(from, 0.8f, new Color(0.5f, 0.48f, 0.45f, 0.35f), 0.7f, (to - from).normalized * 4); Main.I.Sfx.At(big ? "cannon" : "gun", from, big ? 0.8f : 0.45f); } break; }
                case "hit": { if (!see && !g.Visible(e.a)) return; var p = Target(e.a); if (e.text == "explosive") { fx.Boom(p, 1.3f + e.f * 0.14f, p.y - ground.Height(p.x, p.z) < 5); Main.I.Sfx.At("boom_small", p, 0.7f); } else if (e.text == "energy") { fx.Sparks(p, 8, 7, Look.GlowOf(e.faction), 0.1f); fx.Smoke(p, 0.6f, new Color(0.3f, 0.3f, 0.3f, 0.4f), 0.8f, Vector3.up * 2); } else { fx.Sparks(p, 9, 9, new Color(1.5f, 1.0f, 0.5f), 0.09f); fx.Smoke(p, 0.7f, new Color(0.35f, 0.32f, 0.28f, 0.5f), 0.7f, Vector3.up * 2); } break; }
                case "unitDead": if (us.TryGetValue(e.id, out var u)) { us.Remove(e.id); Sel.Remove(e.id); if (active && g.Visible(e.a)) { var p = u.v.transform.position; bool big = u.type.EndsWith("heavy") || u.type == "strider"; fx.Boom(p + Vector3.up, big ? 4 : 2.6f, !u.air); Main.I.Sfx.At("boom", p, big ? 1 : 0.7f); Shake(big ? 0.7f : 0.35f, p); if (u.air) { fx.SpaceBoom(p, 2, new Color(1.5f, 0.7f, 0.3f), false); Object.Destroy(u.v.gameObject); } else { u.v.State(1000, 1); wrecks.Add(new Wreck { v = u.v, life = 16, sink = 5, p = p }); var t = u.v.Part("turret"); if (t != null) t.localRotation *= Quaternion.Euler(9, 40, 6); } } else Object.Destroy(u.v.gameObject); } break;
                case "buildingDead": if (bs.TryGetValue(e.id, out var b)) { bs.Remove(e.id); if (SelB == e.id) SelB = 0; if (b.type == "mine") ground.ShowOre(b.pos); if (domes.TryGetValue(e.id, out var dm)) { Object.Destroy(dm.gameObject); domes.Remove(e.id); } if (active && g.Visible(e.a)) { var p = b.v.transform.position; for (int i = 0; i < 4 + b.size; i++) { float s = b.size * 1.6f; var q = p + new Vector3(Random.Range(-s, s), Random.Range(0.5f, b.top * 0.6f), Random.Range(-s, s)); float w = i * 0.17f; later.Add(new Later { t = w, act = () => { fx.Boom(q, Random.Range(2.4f, 4.2f), false); Main.I.Sfx.At("boom", q, 0.9f); } }); } later.Add(new Later { t = 0.5f, act = () => { for (int i = 0; i < 26; i++) fx.Smoke(p + Random.insideUnitSphere * b.size * 2.4f, 4, new Color(0.34f, 0.31f, 0.28f, 0.6f), Random.Range(2.5f, 5f), new Vector3(Random.Range(-4f, 4f), Random.Range(1f, 4f), Random.Range(-4f, 4f)), 3); } }); b.v.State(1000, 1); wrecks.Add(new Wreck { v = b.v, life = 6, sink = 5.2f, p = p }); fx.Add("scorch", new Fx.P { p = p + Vector3.up * 0.3f, s0 = b.size * 8, s1 = b.size * 8, c0 = new Color(0, 0, 0, 0.8f), c1 = Color.clear, life = 90, mode = 1 }); Shake(1.2f, p); } else Object.Destroy(b.v.gameObject); } break;
                case "built": if (bs.TryGetValue(e.id, out var bb)) for (int i = 0; i < 14; i++) { float a = i * 0.45f; fx.Dust(new Vector3(bb.pos.x + Mathf.Cos(a) * bb.size * 2.2f, bb.y + 0.5f, bb.pos.y + Mathf.Sin(a) * bb.size * 2.2f), 2.2f); } break;
                case "launch": Launch(e.a); break; case "landing": Land(e.a, e.faction, g.UnitById(e.id)?.faction == 0); break;
            }
        }
        void Shake(float s, Vector3 p) { float d = (p - rig.at).magnitude; shake = Mathf.Min(1.4f, shake + s * Mathf.Clamp01(1.4f - d / 120)); }
        Vector3 Target(V2 p) { foreach (var u in us.Values) if (u.v.gameObject.activeSelf && Mathf.Abs(u.p.x - p.x) < 3.5f && Mathf.Abs(u.p.z - p.y) < 3.5f) return u.v.transform.position + Vector3.up * (u.air ? 0 : Mathf.Max(1.6f, u.v.model.bounds.max.y * 0.55f)); foreach (var b in bs.Values) if (Mathf.Abs(b.pos.x - p.x) < b.size * 2 && Mathf.Abs(b.pos.y - p.y) < b.size * 2) return new Vector3(p.x, b.y + Mathf.Min(4, b.top * 0.4f), p.y); return ground.On(p, 0.8f); }
        Vector3 Muzzle(int id, V2 at, Vector3 to, out string type)
        {
            if (us.TryGetValue(id, out var u)) { type = u.type; var t = u.v.Part("turret") ?? u.v.transform; Vector3 o; if (u.v.model.race != "") { var bx = u.v.Part("turret") != null ? u.v.model.parts.Find(q => q.name == "turret").mesh.bounds : u.v.model.bounds; return t.TransformPoint(new Vector3(0, bx.center.y, bx.max.z * 0.9f)); } switch (type) { case "tank": o = new Vector3(0, 0.4f, 4.4f); break; case "heavy": o = new Vector3(0, 0.7f, 6.3f); break; case "launcher": o = new Vector3(Random.Range(-0.8f, 0.8f), 1.7f, 1.6f); break; case "scout": o = new Vector3(0, 0.4f, 1.5f); break; case "gunship": o = new Vector3(Random.value < 0.5f ? -1.7f : 1.7f, -0.1f, 1.2f); break; case "strider": o = new Vector3(0, -0.4f, 2.6f); break; default: o = new Vector3(0, 0, 2); break; } return t.TransformPoint(o); }
            if (bs.TryGetValue(id, out var b)) { type = b.type; var t = b.v.Part("turret") ?? b.v.transform; return t.TransformPoint(type == "turret" ? new Vector3(Random.value < 0.5f ? -0.5f : 0.5f, 0.8f, 4.9f) : type == "sam" ? new Vector3(Random.value < 0.5f ? -1.5f : 1.5f, 1.8f, 1.8f) : new Vector3(0, 0.7f, 2.9f)); }
            type = ""; return ground.On(at, 1.8f);
        }
        void Launch(V2 at)
        {
            var b = bs.Values.FirstOrDefault(x => x.type == "spaceport" && V2.Dist(x.pos, at) < 5); if (b == null) return; var r = b.v.Part("rocket"); if (r == null) return; var c = Object.Instantiate(r.gameObject, root); c.transform.SetPositionAndRotation(r.position, r.rotation); r.gameObject.SetActive(false); Main.I.Sfx.At("launch", r.position, 1); Shake(0.8f, r.position); rockets.Add((c.transform, r, c.transform.position)); rocketT.Add(0);
        }
        readonly List<(Transform t, Transform pad, Vector3 p)> rockets = new List<(Transform, Transform, Vector3)>(); readonly List<float> rocketT = new List<float>();
        void Rockets(float dt)
        {
            for (int i = rockets.Count - 1; i >= 0; i--) { float t = rocketT[i] += dt; var r = rockets[i]; float y = t < 1.2f ? 0 : 1.9f * (t - 1.2f) * (t - 1.2f) + 0.10f * Mathf.Pow(t - 1.2f, 3); r.t.position = r.p + new Vector3(y * y * 0.0004f, y, 0); var n = r.t.position + Vector3.up * 0.4f; for (int k = 0; k < 3; k++) { fx.Fire(n + Random.insideUnitSphere * 0.6f + Vector3.down * k, 2.6f, 0.35f, Vector3.down * 22); fx.Smoke(n + Vector3.down * (2 + k * 2) + Random.insideUnitSphere, 2.6f, new Color(0.82f, 0.80f, 0.78f, 0.6f), t < 4 ? 5 : 3, (t < 3 ? new Vector3(Random.Range(-12f, 12f), 1, Random.Range(-12f, 12f)) : Vector3.down * 5), 4); } fx.Spot("glow", n + Vector3.down * 2, 22, new Color(1.6f, 0.9f, 0.4f, 0.9f)); if (t > 20) { Object.Destroy(r.t.gameObject); if (r.pad != null) r.pad.gameObject.SetActive(true); rockets.RemoveAt(i); rocketT.RemoveAt(i); } }
        }
        /// <summary>They come down in a streak of their own light. Friends land softly.</summary>
        void Land(V2 at, int f, bool friend) { var p = ground.On(at); var c = Look.GlowOf(f); var a = p + new Vector3(Random.Range(-50f, 50f), 260, Random.Range(-50f, 50f)); fx.Tracer(a, p, 0.7f, 1.6f, c * 1.5f, 60); later.Add(new Later { t = 0.7f, act = () => { fx.Lamp_(p + Vector3.up * 3, c, 900, 50, 0.8f); if (friend) { for (int i = 0; i < 14; i++) fx.Dust(p + new Vector3(Mathf.Cos(i * 0.45f) * 4, 0.5f, Mathf.Sin(i * 0.45f) * 4), 2.2f); Main.I.Sfx.At("boom_small", p, 0.6f); return; } fx.Boom(p, 4); Main.I.Sfx.At("boom", p, 1); Shake(0.8f, p); } }); }

        // ---------------------------------------------------------------- fog of war
        void Fog(float dt)
        {
            fogT -= dt; if (fogT > 0) return; fogT = 0.05f; float k = dt >= 1 ? 1 : 0.16f; const int N = 100; for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) { int q = j * N + i; float w = Main.I.NoFog ? 1 : g.visible[q] != 0 ? 1 : g.S.explored[q] != 0 ? 0.46f : 0; fogV[q] += (w - fogV[q]) * k; byte b = (byte)(fogV[q] * 255); fogPx[q] = new Color32(b, b, b, 255); } fog.SetPixels32(fogPx); fog.Apply(false);
        }

        // ---------------------------------------------------------------- camera and orders
        /// <summary>How high the rocket is now, for the camera of the opening film.</summary>
        public float RocketUp => rockets.Count > 0 ? rockets[0].t.position.y - rockets[0].p.y : 0;
        void Camera(float dt)
        {
            Rockets(dt); if (Main.I.Cinema) { rig.Apply(0); Settle(dt); return; } float ud = Time.unscaledDeltaTime; bool ui = In.OverUi; var m = In.Pos; float sp = rig.wantDist * 1.05f * ud; Vector3 go = Vector3.zero; if (In.Hold(Key.W) || In.Hold(Key.UpArrow)) go.z += 1; if (In.Hold(Key.S) || In.Hold(Key.DownArrow)) go.z -= 1; if (In.Hold(Key.A) && !In.Ctrl || In.Hold(Key.LeftArrow)) go.x -= 1; if (In.Hold(Key.D) || In.Hold(Key.RightArrow)) go.x += 1;
            if (Main.I.EdgeScroll && !In.Off && Application.isFocused) { if (m.x <= 2) go.x -= 1; if (m.x >= Screen.width - 3) go.x += 1; if (m.y <= 2) go.z -= 1; if (m.y >= Screen.height - 3) go.z += 1; } var fl = Quaternion.Euler(0, rig.yaw, 0); rig.wantAt += fl * Vector3.ClampMagnitude(go, 1) * sp; if (In.Down(2)) midFrom = m; if (In.Held(2)) { if (In.Shift) rig.wantYaw += In.Delta.x * 0.25f; else rig.wantAt -= fl * new Vector3(In.Delta.x, 0, In.Delta.y) * rig.dist * 0.0011f; } if (In.Hold(Key.Q)) rig.wantYaw += 80 * ud; if (In.Hold(Key.E)) rig.wantYaw -= 80 * ud;
            if (!ui && In.Scroll != 0) { float od = rig.wantDist; rig.wantDist = Mathf.Clamp(od * Mathf.Pow(0.86f, In.Scroll), rig.min, rig.max); if (In.Scroll > 0 && ground.Ray(Look.Cam.ScreenPointToRay(m), out var q)) rig.wantAt = Vector3.Lerp(rig.wantAt, q, (1 - rig.wantDist / od) * 0.8f); }
            rig.wantAt.x = Mathf.Clamp(rig.wantAt.x, -340, 340); rig.wantAt.z = Mathf.Clamp(rig.wantAt.z, -340, 340); rig.wantAt.y = Mathf.Max(0, ground.Height(rig.wantAt.x, rig.wantAt.z)); rig.wantPitch = Mathf.Lerp(34, 60, Mathf.InverseLerp(26, 170, rig.wantDist)); if (Main.I.CamLock) rig.wantPitch = Main.I.CamPitch; rig.Apply(ud); Settle(dt); Mouse(ui, m);
        }
        void Settle(float dt)
        {
            var ct = Look.Cam.transform; var cp = ct.position; float floor = Mathf.Max(0, ground.Height(cp.x, cp.z)) + 4; if (cp.y < floor) ct.position = new Vector3(cp.x, floor, cp.z); if (shake > 0.001f) { shake *= Mathf.Exp(-4 * dt); ct.position += Random.insideUnitSphere * shake * 0.9f; } Shader.SetGlobalFloat("_HazeDensity", 0.00115f * Mathf.Lerp(1.15f, 0.8f, Mathf.InverseLerp(40, 260, rig.dist))); Look.Sun.shadowNormalBias = Mathf.Lerp(0.4f, 1.1f, rig.dist / 260); var rp = UnityEngine.Rendering.Universal.UniversalRenderPipeline.asset; if (rp != null) rp.shadowDistance = Mathf.Clamp(rig.dist * 2.4f + 60, 120, 520);
        }

        public void StartPlacing(string type) { CancelPlacing(); Placing = type; ghost = ModelLib.Spawn(type, 0, root, false); ghost.Override(ghostOk); Sel.Clear(); SelB = 0; }
        public void CancelPlacing() { if (ghost != null) Object.Destroy(ghost.gameObject); ghost = null; Placing = ""; ground.Grid(false, Vector3.zero); }
        void Mouse(bool ui, Vector2 m)
        {
            Hover = HoverB = 0; bool hit = ground.Ray(Look.Cam.ScreenPointToRay(m), out var gp); var at = new V2(gp.x, gp.z);
            if (Placing != "")
            {
                var d = g.Db.Building(Placing); var spots = g.Ground(d); if (spots != null) { var q = spots.OrderBy(o => V2.Dist(o, at)).First(); if (V2.Dist(q, at) < 16) at = q; } var s = Game.Snap(at, d.size); PlaceProblem = g.PlacementProblem(Placing, s); if (PlaceProblem == "") PlaceProblem = g.BuildProblem(Placing); ghost.transform.localPosition = ground.On(s, 0.1f); ghost.transform.localRotation = Quaternion.Euler(0, d.quarry ? 180 : d.weapon != null || spots != null ? 0 : g.Map.Facing(0), 0); ghost.Override(PlaceProblem == "" ? ghostOk : ghostBad); ghost.Show(!ui && hit); ground.Grid(true, ghost.transform.localPosition); if (d.weapon != null) fx.Flat("ring", ghost.transform.localPosition + Vector3.up * 0.6f, d.weapon.range * 2.1f, new Color(0.3f, 0.8f, 1.2f, 0.5f));
                if (spots != null) foreach (var q in spots) if (g.Explored(q)) fx.Flat("ring", ground.On(q, 0.6f), 14 + Mathf.Sin(Time.unscaledTime * 4), d.quarry ? new Color(1.1f, 1.1f, 1.05f, 0.9f) : new Color(1.4f, 0.9f, 0.3f, 0.9f)); if (In.Down(1) || In.Key(Key.Escape)) { CancelPlacing(); Main.I.Sfx.Ui("back"); return; } if (In.Down(0) && !ui && hit) { string p = g.Build(Placing, s); if (p != "") { Main.I.Hud.Toast(p); Main.I.Sfx.Ui("deny"); } else { Main.I.Sfx.Ui("place"); if (!In.Shift || g.BuildProblem(Placing) != "") CancelPlacing(); } } return;
            }
            if (In.Key(Key.Escape) && AttackMove) AttackMove = false; if (!ui) Hover = PickUnit(m, 26); if (!ui && Hover == 0 && hit) HoverB = PickBuilding(gp, m);
            if (In.Down(0) && !ui) { if (AttackMove && Sel.Count > 0) { Order_(gp, m, true); AttackMove = false; return; } boxFrom = m; Boxing = true; }
            if (Boxing) { var a = Vector2.Min(boxFrom, m); BoxRect = new Rect(a, Vector2.Max(boxFrom, m) - a); if (!In.Held(0)) { Boxing = false; Select(BoxRect.size.magnitude > 9, gp, m); } }
            if (In.Down(1) && !ui && hit) { if (Sel.Count > 0) Order_(gp, m, false); else if (SelB != 0) { var b = g.BuildingById(SelB); if (b != null && b.faction == 0 && g.Db.Building(b.type).produces.Count > 0) { b.rally = at; Mark(gp, new Color(0.3f, 1.4f, 0.8f)); Main.I.Sfx.Ui("order"); } } }
            if (Sel.Count > 0) { if (In.Key(Key.F)) { AttackMove = true; } if (In.Key(Key.H)) { g.Command(Sel, Order.Hold, default); Main.I.Sfx.Ui("order"); } if (In.Key(Key.X)) g.Command(Sel, Order.Idle, default); } if (In.Key(Key.Delete) && SelB != 0) { g.Sell(SelB); SelB = 0; } if (In.Key(Key.Home) || In.Key(Key.Space) && !In.Shift) { var hq = g.S.buildings.FirstOrDefault(b => b.faction == 0 && b.type == "hq"); if (hq != null) Focus(hq.pos); }
            for (int i = 1; i <= 9; i++) if (In.Key(Key.Digit1 + (i - 1))) { if (In.Ctrl) groups[i] = Sel.ToList(); else if (groups.TryGetValue(i, out var l)) { var live = l.Where(x => g.UnitById(x) != null).ToList(); if (live.Count > 0) { bool same = live.Count == Sel.Count && live.All(Sel.Contains); Sel.Clear(); Sel.AddRange(live); SelB = 0; if (same) Focus(g.UnitById(live[0]).pos); Main.I.Sfx.Ui("select"); } } }
        }
        void Mark(Vector3 p, Color c) => fx.Add("ring", new Fx.P { p = p + Vector3.up * 0.7f, s0 = 9, s1 = 1.5f, c0 = c, c1 = c * 0.6f, life = 0.45f, mode = 1 });
        void Order_(Vector3 gp, Vector2 m, bool attackMove)
        {
            int e = PickUnit(m, 30, true); if (e == 0) { int b = PickBuilding(gp, m); if (b != 0 && g.Hostile(0, g.BuildingById(b).faction)) e = b; } bool atk = e != 0; if (atk) { var p = g.UnitById(e)?.pos ?? g.BuildingById(e).pos; g.Command(Sel, Order.Attack, p, e); Mark(ground.On(p), new Color(1.8f, 0.3f, 0.2f)); Main.I.Sfx.Ui("attack"); } else { g.Command(Sel, attackMove ? Order.AttackMove : Order.Move, new V2(gp.x, gp.z)); Mark(gp, attackMove ? new Color(1.8f, 0.7f, 0.2f) : new Color(0.3f, 1.4f, 0.8f)); Main.I.Sfx.Ui("order"); }
        }
        Vector2 Scr(UView v, out bool ok) { var p = Look.Cam.WorldToScreenPoint(v.v.transform.position + Vector3.up * (v.air ? 0 : Mathf.Max(1.2f, v.v.model.bounds.center.y))); ok = p.z > 0 && v.v.gameObject.activeSelf; return p; }
        int PickUnit(Vector2 m, float r, bool foes = false) { int id = 0; float best = Mathf.Max(r, 900f / Mathf.Max(20, rig.dist)); foreach (var v in us.Values) { if (foes && !g.Hostile(0, v.faction)) continue; var p = Scr(v, out bool ok); if (!ok) continue; float d = (p - m).magnitude; if (d < best) { best = d; id = v.id; } } return id; }
        int PickBuilding(Vector3 gp, Vector2 m) { foreach (var b in bs.Values) if (b.v.gameObject.activeSelf && Mathf.Abs(b.pos.x - gp.x) < b.size * 2 && Mathf.Abs(b.pos.y - gp.z) < b.size * 2) return b.id; var ray = Look.Cam.ScreenPointToRay(m); float best = 1e9f; int id = 0; foreach (var b in bs.Values) { if (!b.v.gameObject.activeSelf) continue; var bb = new Bounds(new Vector3(b.pos.x, b.y + Mathf.Min(12, b.top) * 0.5f, b.pos.y), new Vector3(b.size * 3.2f, Mathf.Min(12, b.top), b.size * 3.2f)); if (bb.IntersectRay(ray, out float d) && d < best) { best = d; id = b.id; } } return id; }
        void Select(bool box, Vector3 gp, Vector2 m)
        {
            var old = Sel.ToList(); if (!In.Shift) Sel.Clear(); SelB = 0; if (box) { foreach (var v in us.Values) if (v.faction == 0) { var p = Scr(v, out bool ok); if (ok && BoxRect.Contains(p) && !Sel.Contains(v.id)) Sel.Add(v.id); } if (Sel.Count > 1) { var arms = Sel.Where(i => g.UnitById(i).type != "scout").ToList(); if (arms.Count > 0) { Sel.Clear(); Sel.AddRange(arms); } } if (Sel.Count > 0) Main.I.Sfx.Ui("select"); return; }
            int u = PickUnit(m, 26); if (u != 0) { var x = g.UnitById(u); if (x.faction != 0) { Sel.Clear(); return; } bool dbl = u == lastClickId && Time.unscaledTime - lastClick < 0.35f; lastClick = Time.unscaledTime; lastClickId = u; if (dbl) foreach (var v in us.Values) { if (v.faction != 0 || v.type != x.type || Sel.Contains(v.id)) continue; var p = Scr(v, out bool ok); if (ok && p.x > 0 && p.y > 0 && p.x < Screen.width && p.y < Screen.height) Sel.Add(v.id); } if (!Sel.Contains(u)) Sel.Add(u); Main.I.Sfx.Ui("select"); return; }
            SelB = PickBuilding(gp, m); if (SelB != 0) { Sel.Clear(); Main.I.Sfx.Ui("select"); }
        }

        void Overlay()
        {
            var ok = new Color(0.25f, 1.0f, 0.75f, 0.9f); var bad = new Color(1.0f, 0.25f, 0.15f, 0.9f); foreach (var v in us.Values)
            {
                if (!v.v.gameObject.activeSelf) continue; var u = g.UnitById(v.id); if (u == null) continue; var d = g.Db.Unit(v.type); bool sel = Sel.Contains(v.id); var p = v.v.transform.position; if (sel || Hover == v.id) fx.Flat("sel", ground.On(u.pos, 0.5f), d.radius * 2.9f, sel ? ok : v.faction == 0 ? new Color(1, 1, 1, 0.5f) : bad); if (v.air) fx.Flat("scorch", ground.On(new V2(v.p.x, v.p.z), 0.4f), 6, new Color(0, 0, 0, 0.45f));
                if (sel || Hover == v.id || u.hp < d.hp * 0.98f) fx.Bar(p + Vector3.up * (v.air ? 4.2f : v.type == "heavy" ? 5.6f : Mathf.Max(4.2f, v.v.model.bounds.max.y + 1)), d.radius * 1.7f, u.hp / d.hp, v.faction == 0 ? Color.Lerp(new Color(1, 0.3f, 0.1f, 1), new Color(0.3f, 0.95f, 0.45f, 1), u.hp / d.hp) : new Color(1, 0.25f, 0.18f, 1), 0.004f * rig.dist); if (sel && u.order != Order.Idle && u.order != Order.Hold && u.path != null) fx.Line("line", p + Vector3.up * 0.5f, ground.On(u.goal, 0.7f), 0.25f, new Color(0.2f, 0.9f, 0.6f, 0.35f));
            }
            foreach (var v in bs.Values) { if (!v.v.gameObject.activeSelf) continue; var b = g.BuildingById(v.id); if (b == null) continue; var d = g.Db.Building(v.type); bool sel = SelB == v.id; float top = v.y + v.top + 1.5f; if (sel || HoverB == v.id) { fx.Flat("sel", new Vector3(v.pos.x, v.y + 0.75f, v.pos.y), v.size * 6.4f, sel ? ok : v.faction == 0 ? new Color(1, 1, 1, 0.13f) : bad); if (sel && d.weapon != null) fx.Flat("ring", new Vector3(v.pos.x, v.y + 1, v.pos.y), d.weapon.range * 2.1f, new Color(0.2f, 0.6f, 0.9f, 0.4f)); } if (!b.done) fx.Bar(new Vector3(v.pos.x, top, v.pos.y), v.size * 2.2f, b.progress, new Color(0.3f, 0.8f, 1, 1), 0.005f * rig.dist); else if (sel || HoverB == v.id || b.hp < d.hp * 0.98f) fx.Bar(new Vector3(v.pos.x, top, v.pos.y), v.size * 2.2f, b.hp / d.hp, v.faction == 0 ? new Color(0.3f, 0.95f, 0.45f, 1) : new Color(1, 0.25f, 0.18f, 1), 0.005f * rig.dist); if (sel && b.faction == 0 && d.produces.Count > 0) { fx.Line("line", new Vector3(v.pos.x, v.y + 1.5f, v.pos.y), ground.On(b.rally, 0.7f), 0.3f, new Color(0.3f, 0.9f, 0.6f, 0.5f)); fx.Flat("ring", ground.On(b.rally, 0.7f), 4, new Color(0.3f, 1.2f, 0.7f, 0.9f)); } }
        }
        public void Destroy() { Object.Destroy(root.gameObject); if (fog != null) Object.Destroy(fog); }
        public void Test_Look(V2 p, float yaw, float pitch, float dist) { rig.Set(ground.On(p), yaw, pitch, dist); }
    }
}
