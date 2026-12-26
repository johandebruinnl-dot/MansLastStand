using System.Collections.Generic;
using System.Linq;
using MLS.Sim;
using UnityEngine;

namespace MLS
{
    /// <summary>The opening film. It is played by the game itself; shots, words and times are in intro.json, the pictures follow from the time.</summary>
    public class IntroView
    {
        public class Film { public float length; public string music = ""; public List<Shot> shots = new List<Shot>(); }
        public class Shot { public string id = "", scene = "", on = ""; public bool free; public float side; public float at, len, fadeIn, fadeOut, fov = 40; public float[] from, to; public List<Cue> cue = new List<Cue>(); public List<Line> lines = new List<Line>(); }
        public class Cue { public float at; public string @do = ""; } public class Line { public float at, len; public string text = "", style = ""; }

        public readonly Film film; public float T; public bool Done => T >= film.length; public Shot Now { get; private set; } readonly Fx fx; readonly Transform root; readonly Game ground, fight; readonly EarthView earth; readonly BattleView battle; int cue; readonly HashSet<string> did = new HashSet<string>(); float clock;
        readonly Dictionary<string, Transform> sets = new Dictionary<string, Transform>(); readonly List<(ShipView v, Vector3 p, Vector3 go, float roll, string set)> ships = new List<(ShipView, Vector3, Vector3, float, string)>(); readonly List<(Transform t, Vector3 turn)> spin = new List<(Transform, Vector3)>(); Vector3 last;
        static readonly Vector3 SunDawn = new Vector3(0.50f, 0.10f, 0.86f).normalized, SunYard = new Vector3(-0.72f, 0.40f, -0.38f).normalized, SunRing = new Vector3(0.62f, 0.34f, -0.55f).normalized, SunWake = new Vector3(0.80f, 0.46f, -0.16f).normalized; float turn; readonly V2 field; readonly Homeland home;

        public IntroView(Database db, Fx fx, Transform parent, Homeland home = null)
        {
            this.fx = fx; this.home = home; film = Json.Read<Film>(Resources.Load<TextAsset>("Data/intro").text); root = new GameObject("Intro").transform; root.SetParent(parent, false); ground = Game.Stage(db); if (home != null) ground.S.home = new Homeland { world = home.world, moon = home.moon, sun = home.sun, climate = home.climate, land = WorldMap.Old }; field = ground.StageField(); earth = new EarthView(ground, fx, root); earth.ground.Clear(field, 46); var h1 = ground.Map.Bases[1]; for (float d = 56; d < 190; d += 9) earth.ground.Clear(h1 + (new V2(0, 0) - h1).Norm * d, 13); earth.Leave(); fight = Game.StageBattle(db); if (home != null) fight.S.home = home; battle = new BattleView(fight, fx, root); foreach (var b in battle.sim.Ships) if (b.st.hull.length > 30) b.hp *= 8; battle.Warm(9); battle.root.gameObject.SetActive(false); Dawn(); Yard(); Ring(); Wake(); foreach (var s in sets.Values) s.gameObject.SetActive(false); foreach (var s in film.shots) if (s.on == "rocket") { float a = FreeTurn(s); for (float yy = s.from[3]; yy <= s.to[3] + 0.1f; yy += 3) for (float d = 30; d < s.to[5] + 10; d += 10) { var q = Pad - Quaternion.Euler(0, yy + a, 0) * Vector3.forward * d; earth.ground.Clear(new V2(q.x, q.z), 13); } }
        }

        // ---------------------------------------------------------------- the sets in space
        Transform Set(string n) { var t = new GameObject(n).transform; t.SetParent(root, false); sets[n] = t; return t; }
        Transform Planet(Transform p, string type, Vector3 at, float r, Vector3 sun, Vector3 turn, float air = -1)
        {
            var o = new GameObject(type).transform; o.SetParent(p, false); o.localPosition = at; var m = type == "earth" ? Globe.Home(home) : new Material(Look.Planet(type)); m.SetVector("_SunPos", new Vector4(sun.x, sun.y, sun.z, 0)); var b = ModelLib.Shape(ModelLib.Sphere, m, o); b.transform.localScale = Vector3.one * r; b.transform.localRotation = Quaternion.Euler(turn); if (air < 0) air = m.GetFloat("_RimAmt");
            if (air > 0.3f) { var c = m.GetColor("_Rim"); var am = Look.Glow(null, 1, true, new Color(c.r, c.g, c.b, air)); am.SetVector("_P", new Vector4(1.9f, 2.6f, 0, 0)); am.SetVector("_SunPos", new Vector4(sun.x, sun.y, sun.z, 0)); ModelLib.Shape(ModelLib.Sphere, am, o, "air").transform.localScale = Vector3.one * r * 1.06f; } if (type == "ringed") { var rm = Look.Glow("pl_rings", 5, false, Color.white); rm.SetVector("_SunPos", new Vector4(sun.x, sun.y, sun.z, 0)); rm.SetVector("_P", new Vector4(0.62f, 1, r, 0)); var q = ModelLib.Shape(SystemView.RingMesh(), rm, o, "rings"); q.transform.localScale = Vector3.one * r * 2.35f; q.transform.localRotation = Quaternion.Euler(20, 0, 16); }
            spin.Add((b.transform, new Vector3(0, -0.5f, 0))); return o;
        }
        void Ship(string set, string hull, string parts, int f, Vector3 p, Vector3 go, float yaw, float scale = 1) { var v = ModelLib.Ship(hull, parts.Split(' '), f, sets[set]); v.transform.localPosition = p; v.transform.localRotation = Quaternion.Euler(0, yaw, 0); v.transform.localScale = Vector3.one * scale; ships.Add((v, p, go, yaw, set)); }
        const string Big = "lance railgun railgun plasma plasma pointdef pointdef torpedo beam torch torch torch torch antimattercore fusioncore fusioncore phase deflector plate plate targeting warpdrive", Mid = "railgun beam missile missile iondrive iondrive fusioncore pile deflector plate targeting repair", Small = "beam autocannon autocannon iondrive iondrive pile plate scanner", Tiny = "autocannon autocannon chemical fuelcell targeting";
        void Dawn() { var s = Set("dawn"); Planet(s, "earth", new Vector3(0, -760, 1250), 880, SunDawn, new Vector3(-28, 60, 12), 1.1f); Planet(s, "moon", new Vector3(-620, 330, 2300), 70, SunDawn, new Vector3(0, 40, 0)); }
        void Yard()
        {
            var s = Set("yard"); Planet(s, "earth", new Vector3(420, -640, 1000), 620, SunYard, new Vector3(-24, 95, 10), 1); Planet(s, "moon", new Vector3(-900, 420, 1900), 80, SunYard, new Vector3(0, 200, 0)); var y = ModelLib.Spawn("shipyard", 0, s); y.transform.localPosition = new Vector3(10, 0, 30); y.transform.localRotation = Quaternion.Euler(4, 24, 3); var sp = y.Part("spin"); if (sp != null) spin.Add((sp, new Vector3(0, 0, 7)));
            Ship("yard", "frigate", Mid, 0, new Vector3(10, -1, 34), new Vector3(1.6f, 0.2f, 3.6f), 24); Ship("yard", "battleship", Big, 0, new Vector3(-120, 26, 190), new Vector3(1.8f, 0, -1.2f), 122); Ship("yard", "corvette", Small, 0, new Vector3(-34, -14, -38), new Vector3(3.4f, 0.3f, 5), 34); Ship("yard", "pathfinder", "scanner chemical chemical fuelcell plate colony", 0, new Vector3(46, 16, -20), new Vector3(3, 0.6f, 6), 28); for (int i = 0; i < 3; i++) Ship("yard", "interceptor", Tiny, 0, new Vector3(-44 - i * 11, 8 + i * 3, -64 - i * 10), new Vector3(7, 0.8f, 9), 38);
        }
        void Ring()
        {
            var s = Set("ring"); var r = ModelLib.Spawn("ancientring", 4, s); r.transform.localRotation = Quaternion.Euler(6, -8, 4); spin.Add((r.transform, new Vector3(0, 0, 0.9f))); var sp = r.Part("spin"); if (sp != null) spin.Add((sp, new Vector3(0, 0, -5))); Planet(s, "ringed", new Vector3(-820, 190, 1900), 330, SunRing, new Vector3(12, 40, 18)); Planet(s, "ice", new Vector3(520, -260, 1500), 90, SunRing, new Vector3(0, 10, 0)); Ship("ring", "pathfinder", "scanner chemical chemical fuelcell plate scanner", 0, new Vector3(30, -6, -96), new Vector3(-2.0f, 0.35f, 5.6f), -20, 0.55f);
        }
        void Wake()
        {
            var s = Set("wake"); Planet(s, "hive", new Vector3(260, -210, 1500), 420, SunWake, new Vector3(0, 60, 14)); var r = new System.Random(8); float R(float a, float b) => a + (float)r.NextDouble() * (b - a); var go = new Vector3(0, 0, -11);
            Ship("wake", "battleship", Big, 6, new Vector3(0, 0, 60), go, 180, 1.15f); Ship("wake", "cruiser", Mid + " beam beam plate plate", 6, new Vector3(-115, -22, 130), go, 180); Ship("wake", "cruiser", Mid + " beam beam plate plate", 6, new Vector3(125, 18, 150), go, 180); for (int i = 0; i < 6; i++) Ship("wake", "frigate", Mid, 6, new Vector3((i % 2 == 0 ? -1 : 1) * R(60, 230), R(-60, 60), R(-30, 260)), go, 180); for (int i = 0; i < 12; i++) Ship("wake", "corvette", Small, 6, new Vector3((i % 2 == 0 ? -1 : 1) * R(40, 280), R(-80, 80), R(-60, 300)), go * R(0.95f, 1.15f), 180);
        }

        // ---------------------------------------------------------------- playing
        public void Seek(float t) { T = t; }
        public void Tick(float real, float dt)
        {
            T += real; Shot s = null; foreach (var q in film.shots) if (T >= q.at) s = q; if (s == null) s = film.shots[0]; if (s != Now) Cut(s); clock += dt; float t = T - s.at; while (cue < s.cue.Count && s.cue[cue].at <= t) Do(s.cue[cue++].@do);
            float k = Mathf.Clamp01(t / s.len); k = Mathf.Lerp(k, Mathf.SmoothStep(0, 1, k), 0.6f); float L(int i) => Mathf.Lerp(s.from[i], s.to[i], k); var at = Anchor(s) + new Vector3(L(0), L(1), L(2)); float yaw = L(3) + turn, pitch = L(4), dist = L(5); if (s.on == "rocket") { var foot = Pad; var eye = foot - Quaternion.Euler(0, yaw, 0) * Vector3.forward * dist; eye.y = Mathf.Max(0, earth.ground.Height(eye.x, eye.z)) + pitch; var d = at - eye; dist = d.magnitude; pitch = -Mathf.Asin(d.y / dist) * Mathf.Rad2Deg; }
            if (s.scene == "earth") { ground.Advance(dt); foreach (var e in ground.Events) earth.On(e, true); ground.Events.Clear(); earth.rig.Set(at, yaw, pitch, dist); Look.Cam.fieldOfView = s.fov; earth.Tick(dt, true); }
            else if (s.scene == "battle") { at -= Quaternion.Euler(0, yaw, 0) * Vector3.right * dist * s.side; battle.rig.Set(at, yaw, pitch, dist); Look.Cam.fieldOfView = s.fov; battle.Tick(dt); }
            else { var q = Quaternion.Euler(pitch, yaw, 0); Look.Cam.transform.SetPositionAndRotation(at - q * Vector3.forward * dist, q); Look.Cam.fieldOfView = s.fov; Space(s.scene, dt); }
        }
        void Cut(Shot s)
        {
            Now = s; cue = 0; clock = 0; turn = s.free ? FreeTurn(s) : 0; fx.Clear(); bool e = s.scene == "earth"; if (e != earth.root.gameObject.activeSelf || e) { if (e) earth.Enter(); else earth.Leave(); } battle.root.gameObject.SetActive(s.scene == "battle"); foreach (var q in sets) q.Value.gameObject.SetActive(q.Key == s.scene); switch (s.scene)
            {
                case "battle": battle.Enter(); break; case "dawn": Look.Space(SunDawn, new Color(1, 0.84f, 0.62f), new Color(0.70f, 0.82f, 1.15f), 1.5f, 0.4f, 900, 1, 9000); break; case "yard": Look.Space(SunYard, new Color(1, 0.86f, 0.68f), new Color(0.75f, 0.85f, 1.15f), 1.2f, 1.1f, 900, 1, 9000); break; case "ring": Look.Space(SunRing, new Color(0.95f, 0.95f, 1), new Color(0.75f, 1.0f, 1.2f), 2.2f, 2.6f, 700, 1, 9000); break; case "wake": Look.Space(SunWake, new Color(1, 0.62f, 0.72f), new Color(1.35f, 0.45f, 0.75f), 2.6f, 3.4f, 900, 1, 9000); break;
            }
        }
        void Do(string what)
        {
            if (!did.Add(what)) return; switch (what) { case "march": ground.StageMarch(); ground.Advance(0.1f); break; case "fight": ground.StageFight(field); for (int i = 0; i < 24; i++) ground.Advance(0.1f); break; case "launch": ground.StageLaunch(); break; }
        }
        /// <summary>Turns the camera until no building stands between it and what we want to see.</summary>
        float FreeTurn(Shot s)
        {
            string on = s.on == "rocket" ? "spaceport" : s.on; var b = ground.S.buildings.FirstOrDefault(x => x.faction == 0 && x.type == on); if (b == null) return 0; float best = 0, most = -1e9f; for (int i = 0; i < 37; i++)
            {
                float t = (i + 1) / 2 * (i % 2 == 0 ? 10 : -10), free = 60; foreach (float yaw in new[] { s.from[3], (s.from[3] + s.to[3]) / 2, s.to[3] }) { var dir = V2.FromHeading((yaw + t) * Mathf.Deg2Rad); for (float d = 6; d < s.from[5] + 8; d += 3) { var p = b.pos - dir * d; foreach (var o in ground.S.buildings) if (o != b) free = Mathf.Min(free, V2.Dist(o.pos, p) - ground.Db.Building(o.type).size * 2.6f - 2); } }
                float score = Mathf.Min(free, 7) * 12 - Mathf.Abs(t); if (score > most) { most = score; best = t; }
            }
            return best;
        }
        Vector3 Pad { get { var b = ground.S.buildings.First(x => x.faction == 0 && x.type == "spaceport"); return earth.ground.On(b.pos); } }
        Vector3 Anchor(Shot s)
        {
            switch (s.on)
            {
                case "": return Vector3.zero; case "front": return earth.ground.On(field); case "column": { var u = ground.S.units.Where(x => x.faction == 1 && x.order == Order.Move).ToList(); if (u.Count == 0) return last; var c = new V2(u.Average(x => x.pos.x), u.Average(x => x.pos.y)); return last = earth.ground.On(c); }
                case "flag": return battle.Where(0); case "foe": return battle.Where(1); case "rocket": return Pad + Vector3.up * earth.RocketUp; default: { var b = ground.S.buildings.FirstOrDefault(x => x.faction == 0 && x.type == s.on); return b == null ? Vector3.zero : earth.ground.On(b.pos); }
            }
        }
        void Space(string set, float dt)
        {
            foreach (var q in spin) if (q.t.gameObject.activeInHierarchy) q.t.Rotate(q.turn * dt, UnityEngine.Space.Self); for (int i = 0; i < ships.Count; i++) { var s = ships[i]; if (s.set != set) continue; s.v.transform.localPosition = s.p + s.go * clock + new Vector3(0, Mathf.Sin(clock * 0.5f + i) * 0.6f, 0); s.v.transform.localRotation = Quaternion.Euler(Mathf.Sin(clock * 0.4f + i) * 0.8f, s.roll, Mathf.Sin(clock * 0.3f + i * 2) * 2.2f); s.v.Thrust(set == "wake" ? 0.9f : 0.6f, dt); }
            var sun = set == "dawn" ? SunDawn : set == "yard" ? SunYard : set == "ring" ? SunRing : SunWake; var c = set == "wake" ? new Color(1.3f, 0.35f, 0.6f) : new Color(1.3f, 0.95f, 0.65f); if (set == "dawn") { fx.Spot("glow", sun * 5000, 3000, c); fx.Spot("flash", sun * 5000, 420, Color.white * 2.2f, 0.4f); } else fx.Spot("glow", sun * 5000, 2400, c * 0.7f);
            if (set == "ring" && Random.value < dt * 26) fx.Add("glow", new Fx.P { p = new Vector3(Random.Range(-44f, 44f), Random.Range(-44f, 44f), Random.Range(-7f, 7f)), v = Random.insideUnitSphere * 2.4f, s0 = 0.2f, s1 = 1.4f, c0 = new Color(0.8f, 0.6f, 1.5f, 0.9f), c1 = Color.clear, life = 3.4f });
        }
        public void Destroy() { earth.Destroy(); battle.Destroy(); Object.Destroy(root.gameObject); fx.Clear(); }
    }
}
