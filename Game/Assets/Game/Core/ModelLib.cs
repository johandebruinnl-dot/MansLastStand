using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace MLS
{
    public class Part { public string name; public Vector3 pivot; public Mesh mesh; public string[] mats; }
    public class Socket { public Vector3 pos, up, fwd; public float scale; }
    public class Model { public string id; /// <summary>The people that made it, or nothing.</summary>
        public string race = ""; public List<Part> parts = new List<Part>(); public Dictionary<string, Socket> sockets = new Dictionary<string, Socket>(); public Bounds bounds; }

    /// <summary>One model in the world, with its movable parts.</summary>
    public class ModelView : MonoBehaviour
    {
        public Model model; public readonly Dictionary<string, Transform> parts = new Dictionary<string, Transform>(); public readonly List<MeshRenderer> rends = new List<MeshRenderer>(); public int faction; MaterialPropertyBlock mpb; float cut = 1000, burn;
        public Transform Part(string n) => parts.TryGetValue(n, out var t) ? t : null;
        /// <summary>cut: world height up to which the model is finished. burn: 0 undamaged, 1 wrecked.</summary>
        public void State(float cutY, float burnt)
        {
            if (Mathf.Abs(cutY - cut) < 0.004f && Mathf.Abs(burnt - burn) < 0.06f) return; cut = cutY; burn = burnt; bool plain = cut >= 900 && burn < 0.06f; if (mpb == null) mpb = new MaterialPropertyBlock(); mpb.SetFloat("_Cut", cut); mpb.SetFloat("_Burn", burn); foreach (var r in rends) if (r != null) r.SetPropertyBlock(plain ? null : mpb);
        }
        public void Override(Material m) { foreach (var r in rends) { var a = new Material[r.sharedMaterials.Length]; for (int i = 0; i < a.Length; i++) a[i] = m; r.sharedMaterials = a; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; } }
        // legs: every part that is called leg and a number
        class Leg { public Transform t; public float side, at; } List<Leg> legs; float stride, rate, gone;
        public bool Legged { get { if (legs == null) Legs(); return legs.Count > 0; } }
        void Legs()
        {
            legs = new List<Leg>(); float high = 0; foreach (var p in model.parts) if (p.name.StartsWith("leg") && parts.TryGetValue(p.name, out var t)) { high = Mathf.Max(high, p.pivot.y); var c = p.mesh.bounds.center; legs.Add(new Leg { t = t, side = Mathf.Clamp(c.x / Mathf.Max(0.5f, Mathf.Abs(c.x) + Mathf.Abs(c.y)), -1, 1) }); }
            for (int i = 0; i < legs.Count; i++) legs[i].at = Mathf.PI * (i % 2) + (legs.Count == 4 && i > 1 ? Mathf.PI : i / 2 * 1.9f); rate = 4.4f / Mathf.Clamp(high, 2.4f, 6);
        }
        /// <summary>The legs walk as far as the body moved, and come to rest when it stands still.</summary>
        public void Walk(float moved, float dt)
        {
            if (!Legged || dt <= 0) return; gone += moved * rate; stride = Mathf.Lerp(stride, moved / dt > 0.6f ? 1 : 0, 1 - Mathf.Exp(-7 * dt)); if (stride < 0.002f) return;
            foreach (var l in legs) { float s = Mathf.Sin(gone + l.at) * 19 * stride, up = Mathf.Max(0, Mathf.Cos(gone + l.at)) * 13 * stride, a = Mathf.Abs(l.side); l.t.localRotation = Quaternion.Euler(s * (1 - a), -s * l.side, up * l.side); }
        }
        public float Bounce => Legged ? Mathf.Abs(Mathf.Sin(gone)) * 0.22f * stride : 0;
        public void Show(bool on) { if (gameObject.activeSelf != on) gameObject.SetActive(on); }
    }

    /// <summary>Loads our own model files (see Art/mlib.py) and puts them in the world.</summary>
    public static class ModelLib
    {
        static readonly Dictionary<string, Model> models = new Dictionary<string, Model>(); public static Mesh Sphere, Cone, QuadMesh, Dome;
        public static bool Has(string id) => models.ContainsKey(id) || Resources.Load<TextAsset>("Models/" + id) != null;

        public static Model Get(string id)
        {
            if (models.TryGetValue(id, out var m)) return m; var t = Resources.Load<TextAsset>("Models/" + id); m = new Model { id = id, race = RaceOf(id) };
            if (t == null) { Debug.LogWarning("No model " + id); var g = GameObject.CreatePrimitive(PrimitiveType.Cube); m.parts.Add(new Part { name = "body", mesh = g.GetComponent<MeshFilter>().sharedMesh, mats = new[] { "hull" } }); m.bounds = new Bounds(Vector3.zero, Vector3.one); UnityEngine.Object.Destroy(g); return models[id] = m; }
            using (var r = new BinaryReader(new MemoryStream(t.bytes)))
            {
                string S() => Encoding.UTF8.GetString(r.ReadBytes(r.ReadUInt16())); Vector3 V() => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); r.ReadBytes(4); int n = r.ReadUInt16(); bool first = true;
                for (int p = 0; p < n; p++)
                {
                    var q = new Part { name = S(), pivot = V() }; int vc = r.ReadInt32(); var vs = new Vector3[vc]; var ns = new Vector3[vc]; var uv = new Vector2[vc]; for (int i = 0; i < vc; i++) { vs[i] = V(); ns[i] = V(); uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle()); }
                    int mc = r.ReadUInt16(); q.mats = new string[mc]; var mesh = new Mesh { name = id + "." + q.name, indexFormat = vc > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 }; mesh.vertices = vs; mesh.normals = ns; mesh.uv = uv; mesh.subMeshCount = mc;
                    for (int i = 0; i < mc; i++) { q.mats[i] = S(); int c = r.ReadInt32(); var ix = new int[c]; for (int k = 0; k < c; k++) ix[k] = r.ReadInt32(); mesh.SetTriangles(ix, i, false); }
                    mesh.RecalculateBounds(); mesh.UploadMeshData(false); q.mesh = mesh; var b = mesh.bounds; b.center += q.pivot; if (first) m.bounds = b; else m.bounds.Encapsulate(b); first = false; m.parts.Add(q);
                }
                int sc = r.ReadUInt16(); for (int i = 0; i < sc; i++) { string sn = S(); m.sockets[sn] = new Socket { pos = V(), up = V(), fwd = V(), scale = r.ReadSingle() }; }
            }
            Resources.UnloadAsset(t); return models[id] = m;
        }
        static readonly Dictionary<string, string> races = new Dictionary<string, string>();
        /// <summary>lumen_corvette was made by the Lumen; orbital_city was made by us.</summary>
        public static string RaceOf(string id) { int i = id.IndexOf('_'); if (i < 3) return ""; string r = id.Substring(0, i); if (!races.TryGetValue(r, out var a)) races[r] = a = Main.I.Db.peoples.cultures.Exists(c => c.id == r) ? r : ""; return a; }

        public static ModelView Spawn(string id, int faction, Transform parent, bool shadows = true)
        {
            var m = Get(id); var g = new GameObject(id); g.transform.SetParent(parent, false); var v = g.AddComponent<ModelView>(); v.model = m; v.faction = faction; Fill(v, m, g.transform, faction, shadows); return v;
        }
        /// <summary>The names of the paint on a hull of a better metal.</summary>
        static string Skin(string mat, int skin) => skin > 0 && (mat == "hull" || mat == "plate" || mat == "lights") ? mat + skin : mat;
        static void Fill(ModelView v, Model m, Transform t, int faction, bool shadows, string prefix = "")
        {
            foreach (var p in m.parts)
            {
                var g = new GameObject(p.name); g.transform.SetParent(t, false); g.transform.localPosition = p.pivot; g.AddComponent<MeshFilter>().sharedMesh = p.mesh; var r = g.AddComponent<MeshRenderer>(); var a = new Material[p.mats.Length]; for (int i = 0; i < a.Length; i++) a[i] = Look.Mat(p.mats[i], faction, m.race); r.sharedMaterials = a; r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off; v.rends.Add(r); v.parts[prefix + p.name] = g.transform;
            }
        }

        public static string HullModel(string hull, int faction) => HullModel(hull, Look.RaceOf(faction));
        public static string HullModel(string hull, string race) { string s = race + "_" + hull; return race != "" && Has(s) ? s : hull; }
        /// <summary>What stands on a socket. Every people has one kind of gun and one kind of engine; ours can be seen apart.</summary>
        static string Item(string comp, string race) { if (race == "") return "c_" + comp; string s = Main.I.Db.Component(comp).slot; return s == "weapon" ? race + "_gun" : s == "engine" ? race + "_drive" : "c_" + comp; }
        /// <summary>A hull with the chosen component on every socket. Everything that does not move is melted together per material, so a battleship costs a dozen draw calls, not hundreds.</summary>
        public static ShipView Ship(string hull, IList<string> comps, int faction, Transform parent, int skin = 0, string race = null)
        {
            string id = HullModel(hull, race ?? Look.RaceOf(faction)); var hm = Get(id); string key = id + "|" + string.Join(",", comps) + (skin > 0 ? "|" + skin : ""); if (!models.TryGetValue(key, out var m)) { models[key] = m = Melt(hm, comps, key); if (skin > 0) foreach (var p in m.parts) for (int i = 0; i < p.mats.Length; i++) p.mats[i] = Skin(p.mats[i], skin); } var v = Spawn(key, faction, parent); var s = v.gameObject.AddComponent<ShipView>(); s.view = v; s.length = hm.bounds.size.z; s.weapons = new Transform[comps.Count]; s.slots = new Transform[comps.Count];
            for (int i = 0; i < comps.Count; i++) if (hm.sockets.TryGetValue("slot" + i, out var k))
            {
                var g = new GameObject("slot" + i); g.transform.SetParent(v.transform, false); g.transform.localPosition = k.pos; g.transform.localRotation = Quaternion.LookRotation(k.fwd, k.up); g.transform.localScale = Vector3.one * k.scale; s.slots[i] = g.transform; string c = comps[i]; if (string.IsNullOrEmpty(c)) continue; var im = Get(Item(c, hm.race)); if (c == "chemical" || c == "iondrive" || c == "torch") s.AddFlame(g.transform, c, im);
                foreach (var p in im.parts) if (p.name != "body") { if (p.name == "turret" && hm.race != "") s.muzzle = new Vector3(0, p.mesh.bounds.center.y, p.mesh.bounds.max.z); Fill(v, new Model { parts = { p }, race = hm.race }, g.transform, faction, true, "slot" + i + "."); if (p.name == "turret") s.weapons[i] = v.Part("slot" + i + ".turret"); }
            }
            return s;
        }
        static Model Melt(Model hull, IList<string> comps, string key)
        {
            var by = new Dictionary<string, List<CombineInstance>>(); void Put(Part p, Matrix4x4 at) { at *= Matrix4x4.Translate(p.pivot); for (int i = 0; i < p.mats.Length; i++) { if (!by.TryGetValue(p.mats[i], out var l)) by[p.mats[i]] = l = new List<CombineInstance>(); l.Add(new CombineInstance { mesh = p.mesh, subMeshIndex = i, transform = at }); } }
            foreach (var p in hull.parts) Put(p, Matrix4x4.identity); for (int i = 0; i < comps.Count; i++) if (!string.IsNullOrEmpty(comps[i]) && hull.sockets.TryGetValue("slot" + i, out var k)) foreach (var p in Get(Item(comps[i], hull.race)).parts) if (p.name == "body") Put(p, Matrix4x4.TRS(k.pos, Quaternion.LookRotation(k.fwd, k.up), Vector3.one * k.scale));
            var subs = new List<CombineInstance>(); var names = new List<string>(); foreach (var x in by) { var t = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; t.CombineMeshes(x.Value.ToArray(), true, true); subs.Add(new CombineInstance { mesh = t, transform = Matrix4x4.identity }); names.Add(x.Key); }
            var mesh = new Mesh { name = key, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; mesh.CombineMeshes(subs.ToArray(), false, false); mesh.RecalculateBounds(); foreach (var x in subs) UnityEngine.Object.Destroy(x.mesh); var m = new Model { id = key, race = hull.race, bounds = hull.bounds, sockets = hull.sockets }; m.parts.Add(new Part { name = "body", mesh = mesh, mats = names.ToArray() }); return m;
        }

        public static void Primitives()
        {
            Sphere = Ball(48, 32); Dome = Ball(40, 24); QuadMesh = new Mesh { vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) }, uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) }, triangles = new[] { 0, 2, 1, 0, 3, 2 } }; QuadMesh.RecalculateNormals();
            var vs = new List<Vector3>(); var ns = new List<Vector3>(); var tr = new List<int>(); const int seg = 20, rows = 10; for (int j = 0; j <= rows; j++) { float t = j / (float)rows, r = 0.5f * (t < 0.12f ? Mathf.Lerp(0.72f, 1, t / 0.12f) : Mathf.Pow(Mathf.Max(0, 1 - (t - 0.12f) / 0.88f), 0.8f)); for (int i = 0; i <= seg; i++) { float a = i * Mathf.PI * 2 / seg; vs.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -t)); ns.Add(new Vector3(Mathf.Cos(a), Mathf.Sin(a), -0.15f).normalized); } }
            for (int j = 0; j < rows; j++) for (int i = 0; i < seg; i++) { int a = j * (seg + 1) + i, b = a + seg + 1; tr.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 }); } Cone = new Mesh(); Cone.SetVertices(vs); Cone.SetNormals(ns); Cone.SetTriangles(tr, 0); Cone.RecalculateBounds();
        }
        static Mesh Ball(int w, int h)
        {
            var vs = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>(); w *= 2; h *= 2; for (int j = 0; j <= h; j++) for (int i = 0; i <= w; i++) { float a = i * Mathf.PI * 2 / w, b = (j / (float)h - 0.5f) * Mathf.PI; vs.Add(new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Sin(a) * Mathf.Cos(b))); uv.Add(new Vector2(1 - i / (float)w, j / (float)h)); }
            for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) { int a = j * (w + 1) + i, b = a + w + 1; tr.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 }); } var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.SetVertices(vs); m.SetNormals(vs); m.SetUVs(0, uv); m.SetTriangles(tr, 0); m.RecalculateBounds(); return m;
        }
        public static MeshRenderer Shape(Mesh mesh, Material mat, Transform parent, string name = "shape") { var g = new GameObject(name); g.transform.SetParent(parent, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return r; }
    }

    /// <summary>A ship in the world: guns that turn, engines that burn.</summary>
    public class ShipView : MonoBehaviour
    {
        public ModelView view; public float length; public Vector3 muzzle = new Vector3(0, 0.7f, 2.4f); public Transform[] weapons, slots; readonly List<Transform> flames = new List<Transform>(); readonly List<float> size = new List<float>(); static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>(); float shown;
        public void AddFlame(Transform slot, string engine, Model drive)
        {
            string race = drive.race, key = race != "" ? race : engine; if (!mats.TryGetValue(key, out var m)) { var c = race != "" ? Look.GlowOf(race) * 1.25f : engine == "chemical" ? new Color(1.9f, 0.85f, 0.32f) : engine == "iondrive" ? new Color(0.35f, 0.95f, 2.1f) : new Color(1.0f, 0.75f, 2.2f); m = Look.Glow(null, 3, true, c); m.SetVector("_P", new Vector4(2.2f, 0, 0, 0)); mats[key] = m; }
            if (race != "") { var b = drive.bounds; var q = ModelLib.Shape(ModelLib.Cone, m, slot, "flame"); q.transform.localPosition = new Vector3(0, b.center.y, b.min.z * 0.94f); flames.Add(q.transform); size.Add(Mathf.Clamp(Mathf.Min(b.size.x, b.size.y) * 0.72f, 1.1f, 2.1f)); return; }
            var r = ModelLib.Shape(ModelLib.Cone, m, slot, "flame"); r.transform.localPosition = new Vector3(0, 0, engine == "iondrive" ? -1.4f : engine == "torch" ? -2.2f : -1.1f); flames.Add(r.transform); size.Add(engine == "iondrive" ? 1.9f : engine == "torch" ? 2.2f : 1.7f);
        }
        /// <summary>power 0..1</summary>
        public void Thrust(float power, float dt) { shown = Mathf.Lerp(shown, power, 1 - Mathf.Exp(-3 * dt)); for (int i = 0; i < flames.Count; i++) if (flames[i] != null) { float f = 0.92f + 0.08f * Mathf.Sin(Time.time * 47 + i * 2); flames[i].localScale = new Vector3(size[i] * (0.7f + 0.3f * shown), size[i] * (0.7f + 0.3f * shown), size[i] * (0.5f + 3.6f * shown) * f); } }
        public void Aim(int slot, Vector3 at, float dt)
        {
            var t = slot < weapons.Length ? weapons[slot] : null; if (t == null) return; var q = Quaternion.LookRotation(t.parent.InverseTransformPoint(at) - t.localPosition); t.localRotation = Quaternion.RotateTowards(t.localRotation, q, 140 * dt);
        }
        public Vector3 Muzzle(int slot) { var t = slot < weapons.Length ? weapons[slot] : null; return t != null ? t.TransformPoint(muzzle) : slot < slots.Length && slots[slot] != null ? slots[slot].position : transform.position; }
    }
}
