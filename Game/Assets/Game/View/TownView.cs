using System.Collections.Generic;
using System.Linq;
using MLS.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MLS
{
    /// <summary>What a people built for itself: its city on its own world, its ships side by side, its soldiers on parade. Works in a game and from the main menu.</summary>
    public class TownView
    {
        public static readonly string[] Hulls = { "interceptor", "corvette", "frigate", "cruiser", "battleship" };
        class Lot { public string kind; public Vector3 p; public float yaw, s, r; }
        class Many { public Mesh mesh; public int sub; public Material mat; public Matrix4x4[] at; }
        class Walker { public ModelView v; public Vector3 p, to; public float head, speed, rest; }
        class Flyer { public ModelView v; public ShipView ship; public Vector3 c; public float r, h, a, w, bob; }
        class Item { public string name, line; public Vector3 p, tag; public float size; }

        public string Race = "", Mode = "city", World = "", Type = ""; public int Sel = -1; public readonly Rig rig = new Rig { min = 14, max = 420, smooth = 5, lowPitch = -4, highPitch = 85 };
        readonly Transform root; readonly Fx fx; Transform holder, sky; CultureDef cu; Rng rnd; Color starC, glow; int seed; float idle, puff, wide, seaY; bool floats, cloud, wet;
        readonly List<Lot> lots = new List<Lot>(); readonly List<Many> many = new List<Many>(); readonly List<Walker> walkers = new List<Walker>(); readonly List<Flyer> flyers = new List<Flyer>(); readonly List<Vector3> free = new List<Vector3>(); public readonly List<ShipView> Ships = new List<ShipView>(); readonly List<Item> items = new List<Item>(); readonly List<Vector3> motes = new List<Vector3>(); Vector3 parade;

        public TownView(Fx fx, Transform parent) { this.fx = fx; root = new GameObject("Town").transform; root.SetParent(parent, false); root.gameObject.SetActive(false); }
        public void Leave() => root.gameObject.SetActive(false); public void Destroy() => Object.Destroy(root.gameObject);
        public CultureDef Culture => cu; public int Count => Mode == "ships" ? 5 : Mode == "army" ? 3 : 0;

        // ---------------------------------------------------------------- where they live
        /// <summary>The world of a people: in a game the one it has there, otherwise the one it belongs to.</summary>
        static void HomeOf(CultureDef c, out string type, out string name, out string star)
        {
            type = c.world; name = c.home; star = "G"; var g = Main.I.G; SystemDef s = null; int body = -1; if (g != null) { var f = g.Peoples.FirstOrDefault(d => d.id > 2 && g.CultureOf(d.id).id == c.id); if (f != null) { s = g.SDef(g.HomeOf(f.id)); body = s.bodies.FindIndex(b => b.home); if (body >= 0) type = g.WorldType(g.HomeOf(f.id), body); } }
            if (s == null) { var f = Main.I.Db.factions.Find(d => d.key == c.id); if (f != null) s = Main.I.Db.galaxy.Find(q => q.owner == f.id); if (s != null) body = s.bodies.FindIndex(b => b.home); }
            if (s != null) { star = s.star; if (body < 0) body = 0; if (type == "") type = s.bodies[body].type; if (name == "") name = s.bodies[body].name; if (name == "") name = s.name; } if (type == "") type = "desert"; if (name == "") name = c.name;
        }
        public void Enter(string race, string mode = "city")
        {
            root.gameObject.SetActive(true); if (race != Race) Load(race); Set(mode);
        }
        /// <summary>city, ships or army.</summary>
        public void Set(string mode)
        {
            Mode = mode; Sel = -1; idle = 0; Fx_Clear(); holder.gameObject.SetActive(mode != "ships"); sky.gameObject.SetActive(mode == "ships"); if (mode == "ships") { Look.Space(new Vector3(-0.55f, 0.42f, -0.72f), starC, new Color(0.7f, 0.8f, 1.1f), 1.2f, 1.7f, 900, 0.5f, 9000); Fleet(); rig.min = 12; rig.max = 420; Home(false); return; }
            Look.World(cloud ? cu.id == "ilyxi" ? "storm" : "cloud" : Type, starC, new Color(0.8f, 0.85f, 1.1f)); bool dark = Type == "lava" || Type == "hive"; Look.Clear_(dark || Type == "toxic" ? .30f : .55f, dark ? .55f : Type == "toxic" ? .1f : 0); var a = UniversalRenderPipeline.asset; if (a != null) a.shadowDistance = 560; rig.min = mode == "army" ? 9 : 16; rig.max = 420; Home(false);
        }
        void Fx_Clear() => fx.Clear();
        /// <summary>Back to where everything is in view.</summary>
        public void Home(bool soft = true)
        {
            Sel = -1; Vector3 at; float yaw, pitch, dist; if (Mode == "ships") { at = new Vector3(22, 0, 0); yaw = 28; pitch = 15; dist = 296; } else if (Mode == "army") { at = parade + Vector3.up * 5; yaw = 14; pitch = 8; dist = 40; } else { at = new Vector3(0, floats ? 6 : 16, 0); yaw = 24; pitch = floats ? 14 : 17; dist = wide * 1.42f; }
            if (soft) { rig.wantAt = at; rig.wantDist = dist; rig.wantYaw = yaw; rig.wantPitch = pitch; } else { rig.Set(at, yaw, pitch, dist * 1.25f); rig.wantDist = dist; }
        }
        /// <summary>One ship or one kind of soldier from near by. In the city: 0 the great hall, 1 a tower, 2 a home, 3 what grows there.</summary>
        public void Focus(int i)
        {
            Sel = i; idle = -6; if (Mode == "city") { string k = new[] { "hall", "tower", "home", "wild" }[i]; var l = lots.Where(q => q.kind == k).OrderBy(q => (q.p - new Vector3(0, q.p.y, -wide * 0.5f)).sqrMagnitude).FirstOrDefault(); if (l == null) return; var b = ModelLib.Get(Race + "_" + k).bounds; rig.wantAt = l.p + Vector3.up * b.center.y * l.s; rig.wantDist = b.extents.magnitude * l.s * (k == "hall" ? 2.6f : 3.4f); rig.wantPitch = 12; return; }
            if (i >= items.Count) return; var it = items[i]; rig.wantAt = it.p; rig.wantDist = Mathf.Max(rig.min, it.size * (Mode == "ships" ? 1.75f : 2.6f)); rig.wantPitch = Mode == "ships" ? 16 : 8; if (Mode == "ships") rig.wantYaw = 38;
        }

        // ---------------------------------------------------------------- the land
        static readonly Dictionary<string, float[]> Dust = new Dictionary<string, float[]>
        {
            ["barren"] = new[] { .23f, .19f, .155f, .47f, .40f, .33f, .33f, .28f, .23f }, ["desert"] = new[] { .30f, .125f, .06f, .58f, .30f, .165f, .36f, .19f, .12f }, ["ice"] = new[] { .42f, .52f, .62f, .80f, .87f, .93f, .46f, .54f, .62f }, ["lava"] = new[] { .055f, .050f, .050f, .15f, .12f, .11f, .10f, .085f, .08f }, ["toxic"] = new[] { .26f, .19f, .09f, .50f, .40f, .21f, .30f, .24f, .15f },
            ["ocean"] = new[] { .33f, .28f, .19f, .60f, .53f, .38f, .30f, .28f, .25f }, ["earth"] = new[] { .10f, .15f, .05f, .25f, .29f, .12f, .30f, .28f, .25f }, ["hive"] = new[] { .09f, .045f, .09f, .20f, .10f, .17f, .16f, .09f, .15f }, ["bloom"] = new[] { .075f, .125f, .035f, .20f, .25f, .085f, .27f, .24f, .25f }, ["cloud"] = new[] { .60f, .47f, .36f, .92f, .82f, .70f, .92f, .82f, .70f }, ["storm"] = new[] { .15f, .12f, .21f, .40f, .35f, .50f, .40f, .35f, .50f }
        };
        /// <summary>The ground of these peoples looks different from the ground of others on the same kind of world.</summary>
        static readonly Dictionary<string, float[]> Own = new Dictionary<string, float[]>
        {
            ["lumen"] = new[] { .40f, .42f, .52f, .76f, .79f, .88f, .50f, .52f, .60f }, ["ulumi"] = new[] { .42f, .27f, .26f, .80f, .60f, .53f, .45f, .28f, .28f }, ["nommari"] = new[] { .11f, .12f, .14f, .28f, .30f, .33f, .20f, .21f, .23f }, ["ishari"] = new[] { .10f, .17f, .05f, .30f, .38f, .13f, .44f, .41f, .36f }, ["vaskar"] = new[] { .40f, .25f, .10f, .74f, .53f, .27f, .45f, .30f, .16f }, ["pell"] = new[] { .32f, .27f, .22f, .64f, .57f, .46f, .10f, .10f, .11f },
            ["sehrin"] = new[] { .36f, .33f, .56f, .74f, .71f, .92f, .42f, .36f, .62f }, ["tikankar"] = new[] { .09f, .09f, .105f, .25f, .25f, .28f, .16f, .16f, .18f }, ["corvane"] = new[] { .15f, .17f, .05f, .36f, .37f, .13f, .22f, .20f, .10f }, ["rustkin"] = new[] { .24f, .13f, .08f, .46f, .30f, .20f, .30f, .18f, .12f }, ["kithrik"] = new[] { .06f, .075f, .035f, .17f, .19f, .08f, .13f, .11f, .10f }
        };
        float Height(float x, float z, out Color c)
        {
            float r = Mathf.Sqrt(x * x + z * z), far = Mathf.SmoothStep(0, 1, (r - wide - 30) / 380), y; c = new Color(0, 0, 0, 1); if (cloud) { float n = M.Fbm(x * .008f + seed, z * .008f, 4, 91), b = 1 - Mathf.Abs(n - .5f) * 2; y = (b * b - .5f) * (14 + far * 66) + (M.Fbm(x * .03f, z * .03f, 3, 17) - .5f) * 5; return cu.id == "zefir" ? y - 52 : Mathf.Lerp(0, y, Mathf.SmoothStep(0, 1, (r - wide) / 60)) - .2f; }
            y = (M.Fbm(x * .011f + seed, z * .011f + 5, 4, 91) - .5f) * (3.5f + 13 * Mathf.SmoothStep(0, 1, (r - wide) / 60)); float hill = 1 - Mathf.Abs(M.Fbm(x * .0055f + 11 + seed, z * .0055f, 5, 33) - .5f) * 2.6f; if (wet) y -= Mathf.SmoothStep(0, 1, (r - wide - 6 - 30 * M.Noise(x * .012f + 4, z * .012f, 5)) / 90) * 26; else y += far * Mathf.Max(0, hill * hill) * (Type == "ice" ? 60 : Type == "earth" || Type == "bloom" ? 46 : 84); if (cu.id == "ommi") y = Mathf.Min(y, 0) - 7;
            float street = Mathf.SmoothStep(1, 0, (r - wide + 20) / 40) * .55f * M.Noise(x * .05f, z * .05f, 9); c.g = Mathf.Max(street, .85f * Mathf.SmoothStep(1, 0, (r - 44) / 12)); return y;
        }
        float Ground(float x, float z) { float y = Height(x, z, out _); return wet && cu.id == "ommi" ? seaY + .25f : y; }
        void Load(string race)
        {
            if (holder != null) Object.Destroy(holder.gameObject); if (sky != null) Object.Destroy(sky.gameObject); Race = race; cu = Main.I.Db.Culture(race); HomeOf(cu, out Type, out World, out string star); starC = Look.StarColor(star); glow = Look.GlowOf(race); seed = race.Sum(q => q) % 97; rnd = new Rng((uint)(race.Aggregate(17, (a, q) => a * 31 + q) & 0x7fffffff));
            holder = new GameObject("town " + race).transform; holder.SetParent(root, false); sky = new GameObject("fleet " + race).transform; sky.SetParent(root, false); lots.Clear(); many.Clear(); walkers.Clear(); flyers.Clear(); free.Clear(); Ships.Clear(); items.Clear(); motes.Clear(); cloud = Type == "gas" || Type == "ringed"; wet = Type == "ocean" || Type == "earth"; floats = race == "tamarin" || race == "zefir"; seaY = floats ? -64 : -3.6f;
            Plan(); Land(); Build(); People();
        }
        void Land()
        {
            const int S = 176, R = 110; var vs = new Vector3[(S + 1) * (R + 1)]; var cs = new Color[vs.Length]; float low = floats && !cloud ? seaY - 8 : 0; for (int j = 0; j <= R; j++) { float q = Mathf.Pow(j / (float)R, 1.8f) * 1700 + j * .5f; for (int i = 0; i <= S; i++) { float a = i * Mathf.PI * 2 / S, x = Mathf.Cos(a) * q, z = Mathf.Sin(a) * q; vs[j * (S + 1) + i] = new Vector3(x, Height(x, z, out var c) + low, z); cs[j * (S + 1) + i] = c; } }
            var tr = new int[S * R * 6]; int k = 0; for (int j = 0; j < R; j++) for (int i = 0; i < S; i++) { int a = j * (S + 1) + i, b = a + S + 1; tr[k++] = a; tr[k++] = a + 1; tr[k++] = b; tr[k++] = a + 1; tr[k++] = b + 1; tr[k++] = b; } var m = new Mesh { indexFormat = IndexFormat.UInt32, vertices = vs, colors = cs, triangles = tr }; m.RecalculateNormals(); var ns = m.normals; for (int j = 0; j <= R; j++) { int a = j * (S + 1), b = a + S; ns[a] = ns[b] = (ns[a] + ns[b]).normalized; } m.normals = ns; m.RecalculateBounds();
            string kind = cloud ? cu.id == "ilyxi" ? "storm" : "cloud" : Type; if (!Own.TryGetValue(Race, out var du) && !Dust.TryGetValue(kind, out du)) du = Dust["barren"]; var mat = new Material(Look.Sh("Regolith")); mat.SetTexture("_Rock", Look.Tex("rock")); mat.SetTexture("_RockN", Look.Tex("rock_n")); mat.SetTexture("_Sand", Look.Tex("sand")); mat.SetTexture("_SandN", Look.Tex("sand_n")); mat.SetColor("_Low", new Color(du[0], du[1], du[2])); mat.SetColor("_High", new Color(du[3], du[4], du[5])); mat.SetColor("_Stone", new Color(du[6], du[7], du[8])); mat.SetFloat("_Wet", Type == "ice" ? .8f : 0); mat.SetFloat("_Lava", Type == "lava" ? .8f : Type == "hive" ? .25f : 0);
            var land = ModelLib.Shape(m, mat, holder, "land"); land.receiveShadows = true; land.shadowCastingMode = ShadowCastingMode.On; if (wet) { var w = new Material(Look.Sh("Water")); w.SetTexture("_WaveN", Look.Tex("waves_n")); const float W = 3400; var wm = new Mesh { vertices = new[] { new Vector3(-W, 0, -W), new Vector3(W, 0, -W), new Vector3(W, 0, W), new Vector3(-W, 0, W) }, triangles = new[] { 0, 2, 1, 0, 3, 2 } }; wm.RecalculateNormals(); ModelLib.Shape(wm, w, holder, "sea").transform.localPosition = new Vector3(0, seaY, 0); }
            if (cloud || floats) return; var stone = new Material(Look.Mat("rock", 0)); stone.SetColor("_Color", new Color(du[6], du[7], du[8]) * 1.05f); for (int t = 0; t < 3; t++) { var l = new List<Matrix4x4>(); for (int i = 0; i < 400 && l.Count < 90; i++) { float a = rnd.Range(0, 6.283f), q = wide - 20 + 230 * Mathf.Pow(rnd.F(), 1.4f), x = Mathf.Cos(a) * q, z = Mathf.Sin(a) * q, y = Height(x, z, out _), s = rnd.Range(.2f, .7f) * (rnd.Chance(.1f) ? 3.4f : 1); if (wet && y < seaY - 1 || !Clear(x, z, s * 5)) continue; l.Add(Matrix4x4.TRS(new Vector3(x, y - s * .3f, z), Quaternion.Euler(rnd.Range(0, 360), rnd.Range(0, 360), 0), Vector3.one * s)); } if (l.Count > 0) many.Add(new Many { mesh = ModelLib.Get("rock" + t).parts[0].mesh, mat = stone, at = l.ToArray() }); }
        }

        // ---------------------------------------------------------------- the plan of the city
        bool Clear(float x, float z, float r) { foreach (var l in lots) { float dx = l.p.x - x, dz = l.p.z - z, q = l.r + r; if (dx * dx + dz * dz < q * q) return false; } return true; }
        bool Try(string kind, float x, float z, float yaw, float scale, float gap)
        {
            float r = Radius(kind) * scale; if (!Clear(x, z, r + gap)) return false; lots.Add(new Lot { kind = kind, p = new Vector3(x, 0, z), yaw = yaw, s = scale, r = r }); wide = Mathf.Max(wide, Mathf.Sqrt(x * x + z * z) + r); return true;
        }
        float Radius(string kind) { var b = ModelLib.Get(Race + "_" + kind).bounds; return Mathf.Max(b.extents.x, b.extents.z) * .96f; }
        /// <summary>Homes and towers find their places in the way of this people: rings, streets, rays, arms of a spiral, or groups.</summary>
        void Plan()
        {
            wide = 0; var t = cu.town; float hall = Radius("hall"), h = Radius("home"), w = Radius("tower"), sp = t.space, start = hall + 12 * sp; Try("hall", 0, 0, 180, 1, 0); int homes = 0, towers = 0; float Face(float x, float z) => Mathf.Atan2(-x, -z) * Mathf.Rad2Deg; float S() => rnd.Range(.88f, 1.16f);
            bool Tower(float x, float z) { if (towers >= t.towers || !Try("tower", x, z, Face(x, z), rnd.Range(.85f, 1.2f), 2.5f)) return false; towers++; return true; } bool Place(float x, float z, float yaw) { if (homes >= t.homes || !Try("home", x, z, yaw, S(), 1.6f * sp)) return false; homes++; return true; }
            if (t.plan == "ring")
            {
                float step = (h * 2 + 5) * sp; for (int k = 0; k < 9 && (homes < t.homes || towers < t.towers); k++) { float r = start + h + k * step * 1.18f; if (k % 2 == 1) for (int i = 0; i < 6; i++) { float a = (i + .5f * (k / 2)) * Mathf.PI / 3 + .26f; Tower(Mathf.Cos(a) * r, Mathf.Sin(a) * r); } int n = Mathf.FloorToInt(r * 6.283f / step); for (int i = 0; i < n; i++) { float a = i * 6.283f / n; if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, Mathf.Round(a * 3 / Mathf.PI) * 60)) * Mathf.Deg2Rad * r < 5 * sp) continue; Place(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 90 - a * Mathf.Rad2Deg + 180); } }
            }
            else if (t.plan == "grid")
            {
                float step = (h * 2 + 6) * sp; var l = new List<Vector2Int>(); for (int i = -12; i <= 12; i++) for (int j = -12; j <= 12; j++) l.Add(new Vector2Int(i, j)); foreach (var q in l.OrderBy(q => Mathf.Max(Mathf.Abs(q.x), Mathf.Abs(q.y)) + .01f * q.magnitude)) { float x = q.x * step + Mathf.Sign(q.x) * (q.x == 0 ? 0 : 3), z = q.y * step + Mathf.Sign(q.y) * (q.y == 0 ? 0 : 3); if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) < start) continue; if (q.x % 3 == 0 && q.y % 3 == 0 && Tower(x, z)) continue; if (q.x == 0 || q.y == 0) continue; Place(x, z, (q.x + q.y) % 2 == 0 ? 0 : 90); if (homes >= t.homes && towers >= t.towers) break; }
            }
            else if (t.plan == "spiral")
            {
                for (int k = 0; k < 900 && (homes < t.homes || towers < t.towers); k++) { int arm = k % 3; float d = k / 3 * .62f, r = start + h * 2 + 3 + d, a = arm * 2.094f + d * .021f * 1.6f; if (k / 3 % 22 == 14) Tower(Mathf.Cos(a) * r, Mathf.Sin(a) * r); for (int side = -1; side <= 1; side += 2) { float q = r + side * (h + 3) * sp; Place(Mathf.Cos(a) * q, Mathf.Sin(a) * q, Face(Mathf.Cos(a), Mathf.Sin(a)) + (side < 0 ? 180 : 0)); } }
            }
            else if (t.plan == "star")
            {
                const int rays = 7; for (int k = 0; k < 40 && (homes < t.homes || towers < t.towers); k++) for (int i = 0; i < rays; i++) { float a = i * 6.283f / rays + .22f, r = start + h + k * (h * 2 + 3.5f) * sp; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); var s = new Vector2(-d.y, d.x); if (k % 4 == 3) Tower(d.x * r, d.y * r); for (int q = -1; q <= 1; q += 2) { var p = d * r + s * q * (h + 5.5f) * sp; Place(p.x, p.y, Mathf.Atan2(-s.x * q, -s.y * q) * Mathf.Rad2Deg); if (k > 2) { p = d * r + s * q * (h * 3 + 9) * sp; Place(p.x, p.y, Mathf.Atan2(-s.x * q, -s.y * q) * Mathf.Rad2Deg); } } }
            }
            else
            {
                int groups = Mathf.Max(5, t.towers); for (int i = 0; i < groups; i++) { float a = i * 2.39996f, r = start + w + 10 + 21 * Mathf.Sqrt(i) * sp * 1.25f; for (int q = 0; q < 14; q++) { if (Tower(Mathf.Cos(a) * r, Mathf.Sin(a) * r)) break; r += 6; } }
                var mid = lots.Where(q => q.kind == "tower").ToList(); for (int k = 0; k < 40 && homes < t.homes; k++) foreach (var m in mid) { float a = k * 2.39996f + m.p.x, r = m.r + h + 3 + k * 1.5f * sp; Place(m.p.x + Mathf.Cos(a) * r, m.p.z + Mathf.Sin(a) * r, Mathf.Atan2(-Mathf.Cos(a), -Mathf.Sin(a)) * Mathf.Rad2Deg + rnd.Range(-20, 20)); }
            }
            parade = new Vector3(0, 0, -(wide + 30)); var wild = ModelLib.Get(Race + "_wild"); int tris = Mathf.Max(1, wild.parts.Sum(p => (int)p.mesh.GetIndexCount(0) / 3)), want = Mathf.Clamp(260000 / tris, 24, floats ? 40 : 150); float wr = Radius("wild"); for (int i = 0; i < want * 8 && want > 0; i++) { float a = rnd.Range(0, 6.283f), q = hall * .9f + (wide + 90 - hall) * Mathf.Sqrt(rnd.F()), x = Mathf.Cos(a) * q, z = Mathf.Sin(a) * q; if ((new Vector2(x, z) - new Vector2(0, parade.z)).magnitude < 34 || Mathf.Abs(x) < 46 && z < parade.z + 20 || !Clear(x, z, wr + 1)) continue; if (wet && !floats && cu.id != "ommi" && q > wide + 4) continue; float s = rnd.Range(.7f, 1.7f); lots.Add(new Lot { kind = "wild", p = new Vector3(x, 0, z), yaw = rnd.Range(0, 360), s = s, r = wr * s * .7f }); want--; }
        }
        void Build()
        {
            foreach (var l in lots) { float y = Ground(l.p.x, l.p.z); if (floats) y = l.kind == "hall" ? 0 : l.kind == "tower" ? rnd.Range(-6, 12) : l.kind == "home" ? rnd.Range(-16, 24) : rnd.Range(-26, 34); else if (l.kind != "hall") { float e = l.r * .6f; if (!(wet && cu.id == "ommi")) y = Mathf.Min(y, Mathf.Min(Ground(l.p.x + e, l.p.z), Mathf.Min(Ground(l.p.x - e, l.p.z), Mathf.Min(Ground(l.p.x, l.p.z + e), Ground(l.p.x, l.p.z - e))))); y -= .12f; } l.p.y = y; }
            foreach (var k in new[] { "home", "tower", "wild" }) { var at = lots.Where(l => l.kind == k).Select(l => Matrix4x4.TRS(l.p, Quaternion.Euler(0, l.yaw, 0), Vector3.one * l.s)).ToArray(); if (at.Length == 0) continue; foreach (var p in ModelLib.Get(Race + "_" + k).parts) for (int s = 0; s < p.mats.Length; s++) many.Add(new Many { mesh = p.mesh, sub = s, mat = Look.Mat(p.mats[s], 0, Race), at = at.Select(q => q * Matrix4x4.Translate(p.pivot)).ToArray() }); }
            var hall = ModelLib.Spawn(Race + "_hall", 0, holder); hall.transform.localPosition = lots[0].p; hall.transform.localRotation = Quaternion.Euler(0, 180, 0);
            // the parade ground: a round floor of their own stone
            float py = floats ? 0 : wet ? seaY + .4f : -99; if (!floats) { for (int i = 0; i < 49; i++) py = Mathf.Max(py, Ground(parade.x + (i % 7 - 3) * 6, parade.z + (i / 7 - 3) * 6)); py += .5f; } parade.y = py; var vs = new List<Vector3>(); var tr = new List<int>(); const int N = 56; const float Q = 16.5f, E = 18; for (int i = 0; i <= N; i++) { float a = i * 6.2832f / N, x = Mathf.Cos(a), z = Mathf.Sin(a); vs.Add(new Vector3(x * Q, 0, z * Q)); vs.Add(new Vector3(x * Q, 0, z * Q)); vs.Add(new Vector3(x * E, -1.2f, z * E)); vs.Add(new Vector3(x * E, -1.2f, z * E)); vs.Add(new Vector3(x * E * (floats ? .3f : 1), floats ? -13 : -9, z * E * (floats ? .3f : 1))); } vs.Add(Vector3.zero); for (int i = 0; i < N; i++) { int a = i * 5, b = a + 5; tr.AddRange(new[] { vs.Count - 1, b, a, a + 1, b + 1, a + 2, b + 1, b + 2, a + 2, a + 3, b + 3, a + 4, b + 3, b + 4, a + 4 }); }
            var fm = new Mesh(); fm.SetVertices(vs); fm.SetTriangles(tr, 0); fm.RecalculateNormals(); fm.RecalculateBounds(); var stone = new Material(Look.Mat("trim", 0, Race)); { var q = stone.GetColor("_Color"); float gr = (q.r + q.g + q.b) / 3; stone.SetColor("_Color", Color.Lerp(q, new Color(gr, gr, gr), .55f) * Mathf.Min(1, .34f / Mathf.Max(.05f, gr))); stone.SetColor("_Emis", Color.black); stone.SetFloat("_Metal", stone.GetFloat("_Metal") * .4f); } var fl = ModelLib.Shape(fm, stone, holder, "parade"); fl.receiveShadows = true; fl.shadowCastingMode = ShadowCastingMode.On; fl.transform.localPosition = parade;
        }

        // ---------------------------------------------------------------- everybody who moves
        void People()
        {
            if (!floats) for (int i = 0; i < 500 && free.Count < 70; i++) { float a = rnd.Range(0, 6.283f), q = lots[0].r + 6 + (wide - lots[0].r) * Mathf.Sqrt(rnd.F()), x = Mathf.Cos(a) * q, z = Mathf.Sin(a) * q; if (Clear(x, z, 4.5f)) free.Add(new Vector3(x, 0, z)); }
            if (free.Count > 8) for (int i = 0; i < 13; i++) { bool big = i % 5 == 4; var v = ModelLib.Spawn(Race + (big ? "_heavy" : "_walker"), 0, holder); var p = free[rnd.Int(free.Count)]; walkers.Add(new Walker { v = v, p = p, to = p, speed = big ? rnd.Range(3f, 4f) : rnd.Range(4f, 6f), head = rnd.Range(0, 6.28f), rest = rnd.Range(0, 5f) }); }
            int fly = floats ? 13 : 7; for (int i = 0; i < fly; i++) flyers.Add(new Flyer { v = ModelLib.Spawn(Race + "_flyer", 0, holder), c = new Vector3(rnd.Range(-60, 60), 0, rnd.Range(-60, 60)), r = rnd.Range(55, wide), h = rnd.Range(floats ? 8 : 34, 84), a = rnd.Range(0, 6.28f), w = rnd.Range(15, 25) * (i % 2 == 0 ? 1 : -1), bob = rnd.Range(0, 6) });
            // ships over the city, if they have learned to build them
            int f = Side(), lv = Main.I.G != null && f > 0 ? Main.I.G.LevelOf(f) : cu.level; var up = lv < 2 ? new string[0] : lv == 2 ? new[] { "corvette", "corvette", "frigate" } : lv == 3 ? new[] { "corvette", "frigate", "frigate", "cruiser" } : new[] { "corvette", "frigate", "cruiser", "battleship" }; int n = 0; foreach (var k in up) { var s = Craft(k, holder); float len = s.length; flyers.Add(new Flyer { ship = s, v = s.view, c = new Vector3(0, 0, len > 90 ? 170 : 40), r = wide + 40 + len * 1.3f + n * 26, h = 84 + len * .62f + n * 13, a = 1.1f + n * 1.7f, w = Mathf.Lerp(20, 5, len / 200) * (n % 2 == 0 ? 1 : -1), bob = n }); n++; }
            for (int i = 0; i < 46; i++) motes.Add(new Vector3(rnd.Range(-wide, wide), rnd.Range(4, 46), rnd.Range(-wide, wide)));
        }
        int Side() { var g = Main.I.G; if (g == null) return 0; var d = g.Peoples.FirstOrDefault(q => q.id > 2 && g.CultureOf(q.id).id == Race); return d == null ? 0 : d.id; }
        ShipView Craft(string hull, Transform on) { var d = Main.I.Db.aliens[Race].designs.Find(q => q.hull == hull); return ModelLib.Ship(hull, d.parts, 0, on, 0, Race); }
        /// <summary>All five classes side by side, in their true sizes, above their own world.</summary>
        void Fleet()
        {
            items.Clear(); if (Ships.Count == 0) { float[] x = { -112, -92, -58, -4, 88 }, z = { -46, -36, -22, 0, 26 }; for (int i = 0; i < 5; i++) { var s = Craft(Hulls[i], sky); s.transform.localPosition = new Vector3(x[i], i == 4 ? 6 : i == 3 ? 2 : 0, z[i]); Ships.Add(s); } string p = Type == "" ? "desert" : Type; var pm = new Material(Look.Planet(p)); pm.SetVector("_SunPos", new Vector4(-.55f, .42f, -.72f, 0)); var ps = ModelLib.Shape(ModelLib.Sphere, pm, sky, "world").transform; ps.localPosition = new Vector3(500, -1980, 2500); ps.localScale = Vector3.one * 1500; ps.localRotation = Quaternion.Euler(18, 40 + seed * 37, 0); }
            for (int i = 0; i < 5; i++) { var d = Main.I.Db.aliens[Race].designs[i]; var s = Ships[i]; items.Add(new Item { name = d.name, line = $"{Main.I.Db.Hull(d.hull).name}, {s.length:0} m", p = s.transform.localPosition + s.view.model.bounds.center, tag = s.transform.localPosition + Vector3.down * (s.view.model.bounds.extents.y + 4 + s.length * .03f), size = s.length }); }
        }
        ModelView[] guard; void Parade()
        {
            if (guard == null || guard[0] == null) { guard = new ModelView[3]; for (int i = 0; i < 3; i++) guard[i] = ModelLib.Spawn(Race + "_" + Database.Troops[i], 0, holder); } items.Clear(); float[] px = { -10.5f, 0.5f, 11.5f }; for (int i = 0; i < 3; i++) { var v = guard[i]; var b = v.model.bounds; float h = i == 2 ? 5.5f : -Mathf.Min(0, b.min.y); var p = parade + new Vector3(px[i], h, i == 1 ? 1.5f : -1); v.transform.localPosition = p + (i == 2 ? Vector3.up * Mathf.Sin(Time.time * 1.4f) * .3f : Vector3.zero); v.transform.localRotation = Quaternion.Euler(0, 180 - px[i] * .8f, 0); var u = Main.I.Db.Unit(Race + "_" + Database.Troops[i]); items.Add(new Item { name = u.name, line = i == 0 ? "On foot" : i == 1 ? "Heavy" : "In the air", p = p + b.center, tag = p + Vector3.up * (b.max.y + 1.6f), size = Mathf.Max(b.extents.magnitude * 1.5f, 6) }); }
        }

        // ---------------------------------------------------------------- every frame
        public void Tick(float dt)
        {
            float ud = Time.unscaledDeltaTime; if (Mode == "ships") foreach (var s in Ships) s.Thrust(.10f, dt); else { Parade(); Draw(); Life(dt); } Steer(ud); Tags();
            if (Mode != "ships") { var sun = new Vector3(-.60f, .46f, -.42f).normalized * 2400; if (Type != "toxic" && !cloud) { fx.Spot("glow", sun, 800, starC * .45f); fx.Spot("star", sun, 560, starC * .5f); } }
        }
        void Draw() { var box = new Bounds(Vector3.zero, Vector3.one * 1400); foreach (var b in many) Graphics.RenderMeshInstanced(new RenderParams(b.mat) { worldBounds = box, shadowCastingMode = ShadowCastingMode.On, receiveShadows = true }, b.mesh, b.sub, b.at, b.at.Length, 0); }
        bool Way(Vector3 a, Vector3 b) { var d = b - a; float len = d.magnitude; for (float s = 0; s <= len; s += 3) { var p = a + d * (s / Mathf.Max(.01f, len)); if (!Clear(p.x, p.z, 2.4f)) return false; } return true; }
        void Life(float dt)
        {
            foreach (var w in walkers)
            {
                var d = w.to - w.p; d.y = 0; float moved = 0; if (w.rest > 0) w.rest -= dt; else if (d.magnitude < .6f) { w.rest = Random.value < .4f ? Random.Range(1f, 5f) : 0; for (int k = 0; k < 10; k++) { var q = free[Random.Range(0, free.Count)]; if ((q - w.p).magnitude < 70 && (q - w.p).magnitude > 8 && Way(w.p, q)) { w.to = q; break; } } } else { float want = Mathf.Atan2(d.x, d.z); w.head = Mathf.MoveTowardsAngle(w.head * Mathf.Rad2Deg, want * Mathf.Rad2Deg, 130 * dt) * Mathf.Deg2Rad; if (Mathf.Abs(Mathf.DeltaAngle(w.head * Mathf.Rad2Deg, want * Mathf.Rad2Deg)) < 25) { moved = Mathf.Min(d.magnitude, w.speed * dt); w.p += d.normalized * moved; } }
                w.v.Walk(moved, dt); float lift = w.v.Legged ? w.v.Bounce : .12f * Mathf.Sin(Time.time * 1.7f + w.speed * 9); w.v.transform.localPosition = new Vector3(w.p.x, Ground(w.p.x, w.p.z) + lift - Mathf.Min(0, w.v.model.bounds.min.y), w.p.z); w.v.transform.localRotation = Quaternion.Euler(0, w.head * Mathf.Rad2Deg, 0);
            }
            foreach (var f in flyers) { f.a += f.w / f.r * dt; float s = Mathf.Sign(f.w); var p = f.c + new Vector3(Mathf.Cos(f.a) * f.r, f.h + Mathf.Sin(Time.time * .5f + f.bob) * (f.ship != null ? 1 : 3), Mathf.Sin(f.a) * f.r); var fw = new Vector3(-Mathf.Sin(f.a), 0, Mathf.Cos(f.a)) * s; f.v.transform.localPosition = p; f.v.transform.localRotation = Quaternion.LookRotation(fw) * Quaternion.Euler(0, 0, s * (f.ship != null ? 3 : 14)); f.ship?.Thrust(.32f, dt); }
            if (dt <= 0) return; for (int i = 0; i < motes.Count; i++) { var m = motes[i]; m += new Vector3(Mathf.Sin(Time.time * .3f + i) * 1.4f, .55f, Mathf.Cos(Time.time * .24f + i * 2) * 1.4f) * dt; if (m.y > 50) m.y = floats ? -20 : 2; motes[i] = m; fx.Spot("glow", m, 1.1f + .5f * Mathf.Sin(Time.time * 1.3f + i * 3), glow * .42f); }
            puff -= dt; if (puff > 0) return; puff = .12f; bool smoke = Race == "brass" || Race == "rustkin" || Race == "drovane" || Race == "tikankar" || Race == "ghorl"; if (smoke) { var l = lots[Random.Range(0, lots.Count)]; if (l.kind == "tower" || l.kind == "hall") { float top = ModelLib.Get(Race + "_" + l.kind).bounds.max.y * l.s; float gr = Race == "brass" ? .75f : .16f; for (int k = 0; k < 3; k++) fx.Smoke(l.p + new Vector3(Random.Range(-2f, 2f), top * .96f + k, Random.Range(-2f, 2f)), 2.4f, new Color(gr, gr * .97f, gr * .93f, .42f), 6, new Vector3(1.8f, 4.2f, .7f), 4); } }
            if (cloud) { float a = Random.Range(0, 6.283f), q = Random.Range(20, wide + 220); var c = Race == "ilyxi" ? new Color(.42f, .36f, .54f, .17f) : new Color(.96f, .86f, .74f, .19f); fx.Smoke(new Vector3(Mathf.Cos(a) * q, (Race == "zefir" ? -40 : 1) + Random.Range(0, 9), Mathf.Sin(a) * q), 34, c, 9, new Vector3(3.5f, .3f, 1), 1.7f); if (Race == "ilyxi" && Random.value < .035f) { var l = lots.Where(x => x.kind == "tower").ElementAt(Random.Range(0, lots.Count(x => x.kind == "tower"))); var top = l.p + Vector3.up * ModelLib.Get(Race + "_tower").bounds.max.y * l.s; var hi = top + new Vector3(Random.Range(-30, 30), 110, Random.Range(-30, 30)); var prev = hi; for (int k = 1; k <= 7; k++) { var nx = Vector3.Lerp(hi, top, k / 7f) + (k < 7 ? Random.insideUnitSphere * 9 : Vector3.zero); fx.Beam(prev, nx, .9f, new Color(1.6f, 1.3f, 2.6f), .22f); prev = nx; } } }
        }
        void Steer(float ud)
        {
            rig.Orbit(!In.OverUi); if (In.Held(1) || In.Scroll != 0) idle = 0; Vector3 go = Vector3.zero; if (In.Hold(Key.W)) go.z++; if (In.Hold(Key.S)) go.z--; if (In.Hold(Key.A)) go.x--; if (In.Hold(Key.D)) go.x++; if (In.Hold(Key.Q)) { rig.wantYaw += 70 * ud; idle = 0; } if (In.Hold(Key.E)) { rig.wantYaw -= 70 * ud; idle = 0; } if (In.Key(Key.Space) && !In.Shift) Home(); if (In.Held(0) && !In.OverUi) { rig.wantYaw += In.Delta.x * .2f; rig.wantPitch = Mathf.Clamp(rig.wantPitch - In.Delta.y * .16f, rig.lowPitch, rig.highPitch); idle = 0; }
            if (go != Vector3.zero) { idle = 0; Sel = -1; var a = rig.wantAt + Quaternion.Euler(0, rig.yaw, 0) * go * rig.dist * ud * .8f; float lim = Mode == "ships" ? 200 : wide + 60; a.x = Mathf.Clamp(a.x, -lim, lim); a.z = Mathf.Clamp(a.z, -lim, lim); rig.wantAt = a; } idle += ud; if (idle > 3 && !In.Off) rig.wantYaw += ud * (Mode == "city" ? 1.6f : 2.6f); rig.Apply(ud); if (Mode == "ships") return; var cp = Look.Cam.transform.position; float gy = Ground(cp.x, cp.z) + 2; if (wet) gy = Mathf.Max(gy, seaY + 2); if (cp.y < gy) Look.Cam.transform.position = new Vector3(cp.x, gy, cp.z);
        }
        void Tags()
        {
            var h = Main.I.Hud; var c = h.KinColor(cu); if (Mode == "city") { if (Sel <= 0) h.Tag(lots[0].p + Vector3.up * (ModelLib.Get(Race + "_hall").bounds.max.y + 5), World + $"\n<size=13>City of the {h.KinCity(cu)}</size>", c, 20); return; }
            for (int i = 0; i < items.Count; i++) if (Sel < 0 || Sel == i) h.Tag(items[i].tag, items[i].name + $"\n<size=13>{items[i].line}</size>", c, 16);
        }
    }
}
