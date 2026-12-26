using System.Collections.Generic;
using System.Linq;
using MLS.Sim;
using UnityEngine;

namespace MLS
{
    /// <summary>The place in front of a door: at home on the Moon, or on the other side with a team.</summary>
    public partial class BaseView
    {
        class Crew { public ModelView[] m; public Vector3[] last; public float[] walk; public bool[] shown; }
        public readonly bool Gate; ModelView door, camp; readonly List<ModelView> marks = new List<ModelView>(); readonly Dictionary<int, Crew> crews = new Dictionary<int, Crew>(); Material water; Transform waterT; float open_, splash = 9, turn; static Mesh disc; const float Mid = 8.6f; Rings R => g.R; bool AtHome => Sys == 0;
        public static Mesh Disc() { if (disc != null) return disc; disc = new Mesh { vertices = new[] { new Vector3(-1, -1, 0), new Vector3(1, -1, 0), new Vector3(1, 1, 0), new Vector3(-1, 1, 0) }, triangles = new[] { 0, 2, 1, 0, 3, 2 }, normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back } }; disc.RecalculateBounds(); return disc; }

        void LoadGate()
        {
            marks.Clear(); crews.Clear(); camp = null; door = ModelLib.Spawn("door", 0, holder); water = Look.Glow("white", 8, false, new Color(0.20f, 0.80f, 1.35f)); water.SetVector("_P", new Vector4(0, 9, 0, 0)); waterT = ModelLib.Shape(Disc(), water, door.transform, "water").transform; waterT.localPosition = new Vector3(0, Mid, 0); waterT.localScale = Vector3.one * 6.75f; open_ = g.DoorAwake && !R.shut ? 1 : 0; splash = 9;
            void Stone(int k, Vector3 p) { p.y = Height(p.x, p.z, out _) - 0.1f; var s = ModelLib.Spawn("sign" + k, 0, holder); s.transform.localPosition = p; s.transform.localRotation = Quaternion.LookRotation(new Vector3(-p.x, 0, -p.z)); s.transform.localScale = Vector3.one * 1.25f; marks.Add(s); }
            if (AtHome) { for (int k = 0; k < 7; k++) { float a = (158 - k * 22.7f) * Mathf.Deg2Rad; Stone(k, new Vector3(Mathf.Cos(a) * 25, 0, Mathf.Sin(a) * 25)); } camp = ModelLib.Spawn("camp", 0, holder); camp.transform.localRotation = Quaternion.Euler(0, 180, 0); }
            else { int k = R.signs.FindIndex(x => x.sys == Sys); if (k >= 0) Stone(k, new Vector3(-13.5f, 0, 3)); }
        }
        /// <summary>How high somebody stands who walks over the steps.</summary>
        float Floor(Vector3 p) { float s = Mathf.Min(Mathf.Clamp01((5.6f - Mathf.Abs(p.z)) / 2.3f), Mathf.Clamp01((8.6f - Mathf.Abs(p.x)) / 2.3f)); return Mathf.Max(Height(p.x, p.z, out _), s * 1.05f); }

        void GateTick(float dt)
        {
            bool awake = g.DoorAwake; var st = R.stage; door.Show(!AtHome || st > 0); float up = !AtHome || st > 2 ? 0 : st == 2 ? Mathf.Lerp(-15.9f, 0, Mathf.SmoothStep(0, 1, R.work)) : -15.9f; door.transform.localPosition = new Vector3(0, up, 0); if (camp != null) camp.Show(st >= 2);
            for (int k = 0; k < marks.Count; k++) { bool lit = AtHome ? R.signs[k].found : R.signs.Any(x => x.sys == Sys && x.found); marks[k].Show(!AtHome || st > 0 || k == 0); marks[k].Part("lit").gameObject.SetActive(lit); if (lit) fx.Spot("glow", marks[k].transform.position + Vector3.up * 2.3f, 4.5f, new Color(0.10f, 0.34f, 0.62f) * (0.8f + 0.2f * Mathf.Sin(Time.time * 1.3f + k))); }
            if (st == 2 && AtHome && dt > 0) for (int i = 0; i < 2; i++) if (Random.value < dt * 26) { float a = Random.Range(0, 6.283f), q = Random.Range(5f, 10f); fx.Dust(new Vector3(Mathf.Cos(a) * q, 0.5f, Mathf.Sin(a) * q * 0.55f), 2.2f); if (Random.value < 0.2f) fx.Sparks(new Vector3(Mathf.Cos(a) * q, 0.8f, Mathf.Sin(a) * 4), 4, 4, new Color(0.8f, 1.3f, 2.0f), 0.06f, -2); }
            // the water that stands upright
            bool last = R.last >= 0 && R.last < 1, done = R.last >= 1, storm = R.strikeBy >= 0; float want = awake && !R.shut ? 1 : storm ? 0.75f : 0; open_ = Mathf.MoveTowards(open_, want, Mathf.Max(dt, 0.0f) * 0.55f); splash += dt * 0.9f; turn = Mathf.MoveTowards(turn, open_ < 0.02f ? 0 : last ? 120 : storm ? 160 : 9, dt * 60); door.Part("spin")?.Rotate(0, 0, turn * dt, Space.Self);
            var col = storm ? new Color(1.7f, 0.45f, 0.12f) : last ? Color.Lerp(new Color(0.20f, 0.80f, 1.35f), new Color(1.7f, 1.2f, 0.45f), R.last) : done ? new Color(1.6f, 1.15f, 0.55f) : new Color(0.20f, 0.80f, 1.35f); water.SetColor("_Color", col); water.SetVector("_P", new Vector4(open_, splash, splash < 1.6f ? 1 : 0, last || storm ? 1 : 0)); waterT.gameObject.SetActive(open_ > 0.01f);
            if (open_ > 0.02f) { var c = new Vector3(0, Mid + up, 0); float f = open_ * (0.92f + 0.08f * Mathf.Sin(Time.time * 2.1f)); fx.Spot("glow", c, 30, col * 0.20f * f); fx.Flat("glow", new Vector3(0, 1.25f, -5), 26, col * 0.30f * f); fx.Flat("glow", new Vector3(0, 0.6f, -13), 24, col * 0.13f * f); }
            if (last && AtHome) for (int k = 0; k < marks.Count; k++) { float t = Mathf.Clamp01(R.last * 9 - k); if (t <= 0) continue; var a = marks[k].transform.position + Vector3.up * 2.3f; fx.Line("line", a, Vector3.Lerp(a, new Vector3(0, Mid, 0), t), 0.45f + 0.12f * Mathf.Sin(Time.time * 9 + k), new Color(1.6f, 1.15f, 0.45f, 0.75f)); }
            foreach (var t in R.teams) Walkers(t, dt); foreach (int id in crews.Keys.Where(k => R.teams.All(t => t.id != k)).ToList()) { foreach (var m in crews[id].m) Object.Destroy(m.gameObject); crews.Remove(id); } GateTags(up);
        }

        /// <summary>Four people. At home they come from the cabins, go through, and come back; on the other side they look around and dig.</summary>
        void Walkers(Team t, float dt)
        {
            if (!crews.TryGetValue(t.id, out var c)) { c = crews[t.id] = new Crew { m = new ModelView[4], last = new Vector3[4], walk = new float[4], shown = new bool[4] }; for (int j = 0; j < 4; j++) { c.m[j] = ModelLib.Spawn("walker", 0, holder); c.m[j].Show(false); } }
            int n = R.teams.IndexOf(t); float p = t.progress; for (int j = 0; j < 4; j++)
            {
                var gate = new Vector3((j % 2 * 2 - 1) * 1.1f, 0, 0); var steps = new Vector3((j % 2 * 2 - 1) * 1.3f, 0, -7.5f); var at = Vector3.zero; bool on = false; float face = 0; bool dig = false;
                if (AtHome)
                {
                    var rest = new Vector3(7.5f + n * 2.6f + j % 2 * 1.3f, 0, -12.5f - j / 2 * 1.5f - n * 0.9f); float u = Mathf.Clamp01((p - j * 0.075f) / 0.74f); on = g.DoorAwake && (t.leg == "" || t.leg == "out" && u < 1 || t.leg == "home" && u > 0); if (t.leg == "home") u = 1 - u; else if (t.leg == "") u = 0; at = u < 0.55f ? Vector3.Lerp(rest, steps, u / 0.55f) : Vector3.Lerp(steps, gate, (u - 0.55f) / 0.45f); face = t.leg == "" ? -35 + j * 40 + n * 15 : 0;
                }
                else if (t.at == Sys && (t.leg == "work" || t.leg == "wait"))
                {
                    float s = p * g.TeamTime("work"), left = (1 - p) * g.TeamTime("work"); float a = (-62 + j * 41 + n * 13) * Mathf.Deg2Rad, q = 15 + j * 37 % 5 + n * 2.4f; var spot = new Vector3(Mathf.Sin(a) * q, 0, -Mathf.Cos(a) * q) + new Vector3(Mathf.Sin(Time.time * 0.23f + j * 2), 0, Mathf.Cos(Time.time * 0.19f + j)) * 1.6f; float u = t.leg == "wait" ? 0.45f : Mathf.Clamp01(Mathf.Min((s - j * 0.4f) / 5.5f, (left - j * 0.4f) / 5.5f)); on = u > 0; at = u < 0.35f ? Vector3.Lerp(gate, steps, u / 0.35f) : Vector3.Lerp(steps, spot, (u - 0.35f) / 0.65f); dig = u >= 1; face = t.leg == "wait" ? 0 : a * Mathf.Rad2Deg + 180;
                }
                var m = c.m[j]; if (c.shown[j] != on) { if (Mathf.Abs((on ? at : c.last[j]).z) < 1.6f && t.leg != "") { splash = 0; fx.Spot("glow", new Vector3(at.x, 3, 0), 7, new Color(0.4f, 0.9f, 1.4f)); } c.shown[j] = on; c.last[j] = at; } m.Show(on); if (!on) continue;
                var mv = at - c.last[j]; mv.y = 0; float sp = dt > 0 ? mv.magnitude / dt : 0; c.last[j] = at; bool light = type == "moon" || type == "barren" || type == "ice"; float swing = 0; if (sp > 0.35f) { c.walk[j] += mv.magnitude * (light ? 1.5f : 2.0f); swing = Mathf.Sin(c.walk[j]) * 34; face = Mathf.Atan2(mv.x, mv.z) * Mathf.Rad2Deg; } at.y = Floor(at) + (sp > 0.35f && light ? Mathf.Abs(Mathf.Cos(c.walk[j])) * 0.22f : 0);
                m.transform.localPosition = at; m.transform.localRotation = Quaternion.Slerp(m.transform.localRotation, Quaternion.Euler(dig ? 9 + 7 * Mathf.Sin(Time.time * 3 + j) : 0, face, 0), 1 - Mathf.Exp(-7 * Mathf.Max(dt, 0.001f))); m.Part("legl").localRotation = Quaternion.Euler(swing, 0, 0); m.Part("legr").localRotation = Quaternion.Euler(-swing, 0, 0); m.Part("arml").localRotation = Quaternion.Euler(dig ? -52 + 24 * Mathf.Sin(Time.time * 3 + j) : -swing * 0.8f, 0, 0); m.Part("armr").localRotation = Quaternion.Euler(dig ? -46 + 24 * Mathf.Sin(Time.time * 3 + j) : swing * 0.8f, 0, 0);
                if (dig && dt > 0 && t.dig && Random.value < dt * 2.2f) { var o = at + m.transform.localRotation * Vector3.forward * 1.1f; fx.Sparks(o + Vector3.up * 0.3f, 3, 2.4f, g.Gal(Sys) == 2 ? new Color(1.7f, 0.75f, 0.15f) : new Color(1.4f, 1.2f, 0.7f), 0.05f, -4); fx.Dust(o, 0.8f); }
            }
        }
        void GateTags(float up)
        {
            var h = Main.I.Hud; if (AtHome) { if (R.stage == 1) h.Tag(new Vector3(0, 5.5f, 0), "The door\n<size=12>under four billion years of dust</size>", new Color(0.7f, 0.9f, 1), 16); else if (R.stage == 2) h.Tag(new Vector3(0, up + 20.5f, 0), $"The door\n<size=12>{R.work * 100:0}% dug out</size>", new Color(1, 0.8f, 0.45f), 16); else if (R.stage == 0) h.Tag(marks[0].transform.position + Vector3.up * 5, "A stone that is not a stone", new Color(0.7f, 0.9f, 1), 15); }
            else h.Tag(new Vector3(0, 21, 0), $"{D.name}\n<size=12>{g.GalaxyName(g.Gal(Sys))}</size>", new Color(0.7f, 0.9f, 1), 16);
            foreach (var t in R.teams) if ((t.leg != "" || t.id == h.TeamSel) && crews.TryGetValue(t.id, out var c)) for (int j = 0; j < 4; j++) if (c.shown[j]) { h.Tag(c.m[j].transform.position + Vector3.up * 3.3f, t.name + "'s team", new Color(0.6f, 1, 0.85f), 13); break; }
        }
    }
}
