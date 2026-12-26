using System;
using System.Collections.Generic;
using System.Linq;
using MLS.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MLS
{
    /// <summary>The guide of the tutorial: a panel with the step, a pointer to what it is about, and a banner for every phase. The words and conditions come from tutorial.json.</summary>
    public partial class Hud
    {
        RectTransform coachP, bannerP, frameP, arrowP; CanvasGroup bannerG; Text banA, banB, banC, arrowT, coachNote; string coachSig = ""; int bannerPhase = -1; float bannerAt = -99; class Ban { public string a, b, c; } readonly List<Ban> bans = new List<Ban>(); bool banOn; string watched = ""; Vector3 camAt; float camDist, camYaw; bool askLeave; float coachH = 150; V2 spotFor; string spotType = "";
        void BuildCoach()
        {
            coachP = Ui.Panel(top_, "coach", 0.96f); coachP.gameObject.SetActive(false); bannerP = Ui.Panel(top_, "banner", 0.92f); bannerP.Pin(0.5f, 1, 0, -66, 760, 158); bannerG = bannerP.gameObject.AddComponent<CanvasGroup>(); bannerG.blocksRaycasts = false; bannerG.interactable = false; banA = Ui.Txt(bannerP, "", 16, Ui.Warm, 30, 14, 700, 24, TextAnchor.UpperCenter, true); banB = Ui.Txt(bannerP, "", 42, Color.white, 30, 34, 700, 56, TextAnchor.MiddleCenter, true); banC = Ui.Txt(bannerP, "", 18, Ui.Text, 40, 94, 680, 54, TextAnchor.UpperCenter); bannerP.gameObject.SetActive(false);
            var fr = Ui.Img(top_, Ui.Edge, Ui.Warm); frameP = fr.R(); frameP.anchorMin = frameP.anchorMax = Vector2.zero; frameP.pivot = Vector2.zero; frameP.gameObject.SetActive(false); const int N = 64; var tx = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float u = Mathf.Abs(x - 31.5f), top = 60 - y, tipY = y - 3; float inside = Mathf.Min(tipY * 0.62f - u, Mathf.Min(top, 0.5f * (60 - y) + 8 - (30 - u) * 0.0f)); float cut = Mathf.Max(0, (y - 26) * 0.62f - u); tx.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(Mathf.Min(inside, 14 - cut) * 0.6f))); } tx.Apply();
            var ar = Ui.Img(top_, Sprite.Create(tx, new Rect(0, 0, N, N), Vector2.one * 0.5f), Ui.Warm); arrowP = ar.R(); arrowP.anchorMin = arrowP.anchorMax = Vector2.zero; arrowP.pivot = Vector2.one * 0.5f; arrowP.sizeDelta = new Vector2(44, 44); arrowP.gameObject.SetActive(false); arrowT = Ui.Txt(top_, "", 17, Ui.Warm, TextAnchor.MiddleCenter, true); arrowT.R().anchorMin = arrowT.R().anchorMax = Vector2.zero; arrowT.R().pivot = Vector2.one * 0.5f; arrowT.R().sizeDelta = new Vector2(260, 24); var sh = arrowT.gameObject.AddComponent<Shadow>(); sh.effectColor = Color.black; arrowT.gameObject.SetActive(false); foreach (var r in new[] { coachP, frameP, arrowP, arrowT.R(), bannerP }) r.SetSiblingIndex(0); bannerP.SetSiblingIndex(4);
        }
        void ResetCoach() { coachSig = ""; bannerPhase = -1; watched = ""; askLeave = false; spotType = ""; bans.Clear(); banOn = false; if (bannerP != null) bannerP.gameObject.SetActive(false); if (coachP != null) foreach (var r in new[] { coachP, frameP, arrowP, arrowT.R(), bannerP }) r.gameObject.SetActive(false); }

        // ---------------------------------------------------------------- what the player did
        /// <summary>Questions of the tutorial about the screen.</summary>
        public bool Sees(string q)
        {
            switch (q)
            {
                case "scout": return M.View == "earth" && M.Earth.Sel.Any(i => G.UnitById(i)?.type == "scout"); case "tanks": return M.View == "earth" && M.Earth.Sel.Count(i => G.UnitById(i)?.type == "tank") >= Mathf.Min(3, Mathf.Max(1, G.S.units.Count(u => u.faction == 0 && u.type == "tank"))); case "fast": return M.Speed > 1 && !M.UserPause;
                case "beyond": return M.View == "ring" && M.Gate.Sys != 0;
                case "allships": return M.Battle != null && M.Battle.Sel.Count > 0 && M.Battle.Sel.Count >= M.Battle.sim.Alive(0).Count(s => !s.st.hull.@fixed); case "attack": return M.Battle != null && M.Battle.sim.Ships.Any(s => s.side == 0 && s.order == Order.Attack && s.orderTarget != 0); default: return M.View == q || open == q;
            }
        }
        /// <summary>Before the rules look: note how the camera moved since the step began.</summary>
        public void Watch()
        {
            if (M.Earth == null || G.TutStep == null) return; if (G.Sees == null) G.Sees = Sees; var r = M.Earth.rig; string id = G.TutStep.id; if (watched != id || M.View != "earth") { watched = id; camAt = r.wantAt; camDist = r.wantDist; camYaw = r.wantYaw; return; }
            if ((new Vector2(r.wantAt.x, r.wantAt.z) - new Vector2(camAt.x, camAt.z)).magnitude > 22) G.TutMark("cam_move"); if (id == "move") return; if (Mathf.Abs(Mathf.Log(r.wantDist / camDist)) > 0.12f) G.TutMark("cam_zoom"); if (Mathf.Abs(r.wantYaw - camYaw) > 14) G.TutMark("cam_turn");
        }

        // ---------------------------------------------------------------- big news at the top
        void Announce(string a, string b, string c) { if (a.StartsWith("PHASE")) { bans.RemoveAll(x => x.a.StartsWith("PHASE")); if (banOn && banA.text.StartsWith("PHASE")) banOn = false; } bans.Add(new Ban { a = a, b = b, c = c }); }
        /// <summary>A new age began.</summary>
        public void NewAge() { if (M.AutoPlay) return; ClosePanel(); Announce("A NEW AGE", "The " + G.Age.name + " Age", G.Age.text); if (M.View == "earth" && G.S.age == 2) M.Earth.Focus(G.Map.Bases[0], 95); }
        void TickBanner()
        {
            bool can = !Blocking && open == "" && M.View != "design" && M.View != "battle" && M.View != "menu" && M.View != "intro" && !pauseP.gameObject.activeSelf; float q = Time.unscaledTime - bannerAt; if (banOn && q > 6.5f) banOn = false; if (!banOn && can && bans.Count > 0) { var x = bans[0]; bans.RemoveAt(0); banA.text = x.a; banB.text = x.b; banC.text = x.c; banOn = true; bannerAt = Time.unscaledTime; q = 0; } bool on = banOn && can; if (bannerP.gameObject.activeSelf != on) bannerP.gameObject.SetActive(on); if (on) { bannerG.alpha = Mathf.Clamp01(Mathf.Min(q / 0.35f, (6.5f - q) / 0.8f)); bannerP.localScale = Vector3.one * (0.97f + 0.03f * Mathf.Clamp01(q / 0.35f)); }
        }

        // ---------------------------------------------------------------- the panel
        void TickCoach(bool s)
        {
            bool on = G != null && G.S.tutorial && !G.S.tutEnd && M.View != "menu" && M.View != "intro" && !pauseP.gameObject.activeSelf && loadP.gameObject.activeSelf == false; if (!on) { if (coachP.gameObject.activeSelf || arrowP.gameObject.activeSelf || frameP.gameObject.activeSelf) foreach (var r in new[] { coachP, frameP, arrowP, arrowT.R() }) r.gameObject.SetActive(false); return; }
            var step = G.TutStep; var phase = G.TutPhase; if (step == null) return; if (bannerPhase != G.S.tutPhase) { bannerPhase = G.S.tutPhase; Announce($"PHASE {G.S.tutPhase + 1} OF {G.Db.tutorial.phases.Count}", phase.title, phase.text); }
            bool strip = open != "" || Blocking; string mode = strip ? "strip" : M.View == "design" ? "top" : M.View == "battle" ? "battle" : "left"; string k = G.S.tutPhase + "," + G.S.tutStep + mode; if (k != coachSig && !Btn.Busy) { coachSig = k; Panel(step, phase, mode); } if (!coachP.gameObject.activeSelf) coachP.gameObject.SetActive(true); if (s && coachNote != null) coachNote.text = Note(step); Pointer(step);
        }
        void Panel(TutStep st, TutPhase ph, string mode)
        {
            Clean(coachP); coachNote = null; int n = ph.steps.Count; float w = mode == "strip" ? 1240 : mode == "top" ? 640 : 404; if (mode == "strip") { coachP.Pin(0.5f, 0, 0, 10, w, 58); Ui.Ico(coachP, "goal", Ui.Warm, 14, 17, 24); var a = Ui.Txt(coachP, $"<b>{Ui.Col(st.title, Ui.Warm)}</b>   {st.text}", 16, Ui.Text, 50, 0, w - 66, 58, TextAnchor.MiddleLeft); return; }
            Ui.Txt(coachP, $"Phase {G.S.tutPhase + 1} of {G.Db.tutorial.phases.Count}: {ph.title}", 14, Ui.Warm, 16, 10, w - 32, 20, TextAnchor.UpperLeft, true); float bw = (w - 32 - (n - 1) * 5) / n; for (int i = 0; i < n; i++) { var b = Ui.Img(coachP, null, i < G.S.tutStep ? Ui.Good : i == G.S.tutStep ? Ui.Warm : new Color(0.25f, 0.33f, 0.42f)); b.R().Pos(16 + i * (bw + 5), 34, bw, 4); } Ui.Txt(coachP, st.title, 23, Color.white, 16, 45, w - 32, 32, TextAnchor.UpperLeft, true); var t = Ui.Txt(coachP, st.text, 18, Ui.Text, 16, 80, w - 32, 240); float y = 80 + t.preferredHeight + 10;
            if (st.keys != "") { float x = 16; foreach (var key in st.keys.Split(',')) { var c = Ui.Img(coachP, Ui.Fill, new Color(0.10f, 0.17f, 0.26f, 1)); var e = Ui.Img(c.transform, Ui.Edge, Ui.Acc); e.R().Stretch(); var kt = Ui.Txt(c.transform, key, 15, Color.white, TextAnchor.MiddleCenter, true); kt.R().Stretch(); float kw = kt.preferredWidth + 26; c.R().Pos(x, y, kw, 30); x += kw + 7; } y += 38; }
            coachNote = Ui.Txt(coachP, Note(st), 15, Ui.Acc, 16, y, w - 32, 20); if (st.check.Contains("building") || st.check.StartsWith("unit") || st.check.Contains("shipyard") || st.check.Contains("explored") || st.check == "colonyready" || st.check.Contains("charted") || st.check.StartsWith("bargesent") || st.check.StartsWith("seen") || st.check.StartsWith("loads") || st.check.StartsWith("age:") || st.check.StartsWith("modules") || st.check.StartsWith("techs:")) y += 24; else coachNote.gameObject.SetActive(false);
            if (st.check == "next") { var nx = Ui.Button(coachP, "Go on", () => G.TutNext(), 16, "check"); nx.At(16, y, w - 32, 40); nx.Tint = new Color(0.16f, 0.24f, 0.12f, 0.95f); nx.Paint(); y += 48; }
            float sw = (Mathf.Min(w, 460) - 32 - 12) / 3; Btn Small(string s, Action a, int i, string tip) { var b = Ui.Button(coachP, s, a, 13); b.At(16 + i * (sw + 6), y, sw, 28).T(tip); return b; } Small("Skip step", () => G.TutSkip(), 0, "The step is done for you"); Small("Skip phase", () => G.TutSkipPhase(), 1, "Go to the next phase. Everything in between is done for you."); Small("Leave", () => { askLeave = true; }, 2, "Stop the tutorial"); y += 38; coachH = y;
            if (mode == "top") coachP.Pin(0.5f, 1, -20, -62, w, y); else coachP.Pos(mode == "battle" ? 12 : 76, 64, w, y);
        }
        /// <summary>How far the work is.</summary>
        string Note(TutStep s)
        {
            foreach (var one in s.check.Split('|')) { var p = one.Split(':'); if (p[0] == "age") { if (G.AgeReady) return "All three are done"; int gi = Enumerable.Range(0, G.Age.goals.Count).FirstOrDefault(i => !G.GoalDone(i)); return G.Age.goals[gi].text + ": " + GoalNow(G.Age.goals[gi].check); } if (p[0] == "techs") { var tn = G.S.research; return $"{G.S.techs.Count} known" + (tn != "" ? $", {Db.Tech(tn).name} {G.S.researchProgress / Db.Tech(tn).cost * 100:0}%" : ""); } if (p[0] == "modules") { var mb = G.S.systems.SelectMany(q => q.bodies).Where(q => q.colony != null && q.colony.faction == 0).SelectMany(q => q.colony.modules).FirstOrDefault(q => !q.done); return mb == null ? "" : $"{Db.Module(mb.type).name}: {mb.progress * 100:0}%"; } if (p[0] == "building") { int need = int.Parse(p[2]), done = G.S.buildings.Count(b => b.faction == 0 && b.done && b.type == p[1]); var busy = G.S.buildings.FirstOrDefault(b => b.faction == 0 && !b.done && b.type == p[1]); return $"{done} of {need} ready" + (busy != null ? $", under construction: {busy.progress * 100:0}%" : ""); } if (p[0] == "unit") return $"{Mathf.Min(int.Parse(p[2]), G.S.units.Count(u => u.faction == 0 && u.type == p[1]))} of {p[2]} ready" + (G.S.buildings.Any(b => b.faction == 0 && b.queue.Count > 0) ? ", the next one is being built" : ""); if (p[0] == "shipyard") return $"Shipyard: {G.S.yard.progress * 100:0}%"; if (p[0] == "bargesent" || p[0] == "seen" || p[0] == "loads") { var f = G.S.fleets.FirstOrDefault(x => x.faction == 0 && G.IsBarge(x)); return f != null ? Cap(G.Doing(f)) : G.S.yard.queue.Count > 0 ? $"On the slipway: {G.S.yard.queue[0].progress * 100:0}%" : ""; } if (p[0] == "colonyready" && G.S.yard.queue.Count > 0) return $"On the slipway: {G.S.yard.queue[0].progress * 100:0}%"; if (p[0] == "explored") { var f = G.S.fleets.FirstOrDefault(x => x.faction == 0 && x.path.Count > 0); return f == null ? "" : $"On the way: {f.progress * 100:0}%"; } if (p[0] == "charted") { var y = G.S.systems.FirstOrDefault(x => x.visited && !x.explored); return y == null ? "" : $"Charting: {Mathf.Clamp01(y.survey) * 100:0}%"; } }
            return "";
        }

        // ---------------------------------------------------------------- the pointer
        Btn Find(Transform on, string text) { text = Label.Local(text); Btn best = null; foreach (var b in on.GetComponentsInChildren<Btn>()) { foreach (var t in b.GetComponentsInChildren<Text>()) if (t.text == text) return b; else if (best == null && t.text.StartsWith(text)) best = b; } return best; }
        /// <summary>Where the step wants the player to look: something on the screen, or a place in the world.</summary>
        public bool PointAt(out Rect ui, out Vector3 world, out bool inWorld)
        {
            ui = default; world = default; inWorld = false; var st = G?.TutStep; if (st == null || st.point == "") return false; int i = st.point.IndexOf(':'); string k = i < 0 ? st.point : st.point.Substring(0, i), a = i < 0 ? "" : st.point.Substring(i + 1); Component c = null; Vector3? w = null; if (Blocking) { if (k != "btn") return false; c = Find(dialog, a); }
            else if (open != "" && k != "research" && !(k == "age" && open == "ages") && !(k == "gift" && open == "diplomacy") && !((k == "agent" || k == "mission") && open == "spies")) c = Close();
            else switch (k)
                {
                    case "build": { int need = 1; foreach (var o in st.check.Split('|')) { var p = o.Split(':'); if (p[0] == "building" && p[1] == a) need = int.Parse(p[2]); } if (G.S.buildings.Count(b => b.faction == 0 && b.type == a) >= need) return false; if (M.View != "earth") { c = tabs["earth"]; break; } if (M.Earth.Placing == a) { var sp = Spot(a); w = M.Earth.ground.On(sp, 0.5f); if (!Clear(w.Value) && glideFor != sp.ToString()) { glideFor = sp.ToString(); M.Earth.rig.wantAt = new Vector3(sp.x, M.Earth.rig.wantAt.y, sp.y); } break; } foreach (var x in cards) if (x.d.id == a) c = x.b; if (c == null) c = cats[Db.Building(a).cat]; break; }
                    case "unit": w = Unit(a); break; case "send": w = M.View == "earth" && M.Earth.Sel.Any(x => G.UnitById(x)?.type == a) ? M.Earth.ground.On(G.S.tutSpot, 0.5f) : Unit(a); break; case "speed": c = speeds[2]; break;
                    case "stores": { var r0 = Box(res[0].transform.parent); var r1 = Box(res[res.Length - 1].transform.parent); ui = Rect.MinMaxRect(r0.xMin - 6, r0.yMin, r1.xMax, r0.yMax); return true; }
                    case "research": { var s = G.S; bool Free(string id) => !G.Has(id) && s.research != id && !s.researchQueue.Contains(id); bool enough = s.techs.Count + s.researchQueue.Count + (s.research != "" ? 1 : 0) >= (st.id == "choose" ? 1 : 3) && (st.id == "choose" || !Free(a)); if (open != "research") { if (enough) return false; c = tabs["research"]; break; } if (enough) { c = Close(); break; } string pick = Free(a) ? a : Db.techs.FirstOrDefault(t => t.era == 1 && Free(t.id))?.id; if (pick != null) c = Find(panel, Db.Tech(pick).name); break; }
                    case "age": if (open == "ages") { if (G.AgeReady) c = Find(panel, G.Age.roads[1].name); else c = Close(); } else if (G.AgeReady) c = ageB; else return false; break;
                    case "visit": case "module": { if (M.View == "base") { if (k == "visit" || M.Base.C == null || M.Base.C.modules.Count > 0) return false; c = Find(sideC, "Drill Hall"); break; } var (cs, cb) = FirstBase(); if (cs < 0) return false; if (M.View != "system" || M.System_.Sys != cs) { c = tabs["system"]; break; } c = M.System_.SelBody == cb && SelFleet == 0 && sideP.gameObject.activeSelf ? Find(sideC, "Visit the base") : null; if (c == null) w = M.System_.BodyPos(cb); break; }
                    case "train": { var b = G.S.buildings.FirstOrDefault(x => x.faction == 0 && x.done && x.type == "works"); if (b == null || G.S.units.Count(u => u.faction == 0 && u.type == a) + G.S.buildings.Sum(x => x.faction == 0 ? x.queue.Count(z => z == a) : 0) >= 3) return false; if (M.View != "earth") c = tabs["earth"]; else if (M.Earth.SelB == b.id) c = Find(selC, Db.Unit(a).name.Split(' ')[0]); else w = M.Earth.ground.On(b.pos, 4); break; }
                    case "raid": { var u = G.S.tutIds.Select(G.UnitById).FirstOrDefault(x => x != null); if (u != null) w = M.Earth.ground.On(u.pos, 2); if (M.View != "earth") { w = null; c = tabs["earth"]; } break; }
                    case "tab": if (M.View != a && open != a) c = tabs[a]; break;
                    case "close": return false;
                    case "gift": if (open != "diplomacy") c = tabs["diplomacy"]; else c = peopleSel != 2 ? Find(panel, G.FDef(2).name) : Find(panel, "Send a gift"); break;
                    case "agent": if (G.S.agents.Count > 0) { c = open == "spies" ? Close() : null; if (c == null) return false; } else c = open != "spies" ? tabs["spies"] : Find(panel, "Train an agent"); break;
                    case "mission": if (open != "spies") c = tabs["spies"]; else c = spyAt != 1 ? Find(panel, G.FDef(1).name) : Find(panel, "Watch"); break;
                    case "yard": if (M.View != "system" || M.System_.Sys != 0) c = tabs["system"]; else { c = Find(sideC, "Build the shipyard") ?? Find(sideC, "Shipyard"); if (c == null || !sideP.gameObject.activeSelf) { c = null; w = M.System_.BodyPos(Home); } } break;
                    case "barge": if (M.View != "system" || M.System_.Sys != 0) c = tabs["system"]; else { c = Find(sideC, "Mining Barge") ?? Find(sideC, "Shipyard"); if (c == null || !sideP.gameObject.activeSelf) { c = null; w = M.System_.BodyPos(Home); } } break;
                    case "dig": { var f = G.S.fleets.FirstOrDefault(x => x.faction == 0 && G.IsBarge(x)); if (f == null || f.leg != "") return false; if (M.View != "system" || M.System_.Sys != 0) c = tabs["system"]; else c = SelFleet == f.id ? Find(sideC, G.SDef(0).bodies[G.MoonBody].name) : Find(listC, f.name); break; }
                    case "design": if (M.View != "design") c = tabs["design"]; else { var st0 = ShipStats.Of(Db, M.Design.Hull, M.Design.Parts, false, M.Design.Skin); c = Find(dBottom, st0.colony && st0.problem == "" && Enumerable.Range(Goods.Ice, Goods.Count - Goods.Ice).All(g => st0.cost[g] <= G.Me[g] || g == Goods.Ice) ? "Save and build" : "Colony"); } break;
                    case "settle": { var f = G.S.fleets.FirstOrDefault(x => x.faction == 0 && x.ships.Any(z => G.Stats(z.design).colony)); if (f == null || f.colonize >= 0) return false; if (M.View != "system" || M.System_.Sys != 0) c = tabs["system"]; else c = SelFleet == f.id ? Find(sideC, G.SDef(0).bodies[G.MoonBody].name) : Find(listC, f.name); break; }
                    case "sail": { var f = G.S.fleets.FirstOrDefault(x => x.faction == 0 && x.path.Count == 0 && G.FleetHasWarp(x)); if (f == null) return false; if (M.View != "galaxy") c = tabs["galaxy"]; else if (SelFleet != f.id) c = Find(listC, f.name); else w = M.Galaxy.Pos(G.SDef(0).links[0]); break; }
                    case "enemy": if (M.Battle != null) { var f = M.Battle.sim.Alive(1).OrderBy(x => { var p = Look.Cam.WorldToViewportPoint(new Vector3(x.pos.x, x.y, x.pos.y)); return p.z < 0 ? 99 : (new Vector2(p.x, p.y) - Vector2.one * 0.5f).magnitude; }).FirstOrDefault(); if (f != null) w = new Vector3(f.pos.x, f.y, f.pos.y); } break;
                    case "btn": c = Find(root, a); break;
                }
            if (c != null) { ui = Box(c.transform); return true; } if (w.HasValue) { world = w.Value; inWorld = true; return true; } return false;
        }
        Btn Close() { foreach (var b in panel.GetComponentsInChildren<Btn>()) if (b.icon != null && b.icon.sprite == Ui.Icon("close")) return b; return null; }
        /// <summary>The first answer in the question on the screen, if there is one.</summary>
        public Btn Answer() => Blocking ? dialog.GetComponentInChildren<Btn>() : null;
        (int sys, int body) FirstBase() { foreach (var y in G.S.systems) for (int i = 0; i < y.bodies.Count; i++) if (y.bodies[i].colony != null && y.bodies[i].colony.faction == 0) return (y.id, i); return (-1, -1); }
        int Home => G.SDef(0).bodies.FindIndex(b => b.home); Vector3? Unit(string type) { if (M.View != "earth") return null; var u = G.S.units.Where(x => x.faction == 0 && x.type == type).ToList(); if (u.Count == 0) return null; return M.Earth.ground.On(new V2(u.Average(x => x.pos.x), u.Average(x => x.pos.y)), 2); }
        static readonly Vector3[] corners = new Vector3[4]; static Rect Box(Transform t) { ((RectTransform)t).GetWorldCorners(corners); return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y); }
        string glideFor = "";
        /// <summary>Can the player see this place, and click on it? Nothing of the screen lies over it.</summary>
        bool Clear(Vector3 w)
        {
            var p = Look.Cam.WorldToScreenPoint(w); if (p.z < 0) return false; float f = canvas.scaleFactor, x = p.x / f, y = p.y / f, W = Screen.width / f, H = Screen.height / f; return x > 470 && x < W - 60 && y < H - 90 && y > 90 && !(x > W - 560 && y < 300);
        }
        /// <summary>A good free place for a building, near the middle of the picture.</summary>
        V2 Spot(string type)
        {
            var d = Db.Building(type); if (spotType == type && G.PlacementProblem(type, spotFor) == "") return spotFor; spotType = type; var hq = G.Map.Bases[0]; V2 best = hq; float bd = 1e9f; var eye = new V2(M.Earth.rig.at.x, M.Earth.rig.at.z); if (G.Ground(d) != null) { foreach (var q in G.Ground(d)) if (G.PlacementProblem(type, q) == "") { float x = V2.Dist(q, hq) + (Clear(M.Earth.ground.On(q, 0.5f)) ? 0 : 60); if (x < bd) { bd = x; best = q; } } return spotFor = best; }
            for (int i = 0; i < 120; i++) { var p = Game.Snap(hq + V2.FromHeading(i * 0.7f) * (20 + i * 0.32f), d.size); if (G.PlacementProblem(type, p) != "") continue; float x = V2.Dist(p, eye) + V2.Dist(p, hq) * 0.5f; if (!Clear(M.Earth.ground.On(p, 0.5f))) x += 80; if (G.S.buildings.Any(b => V2.Dist(b.pos, p) < (Db.Building(b.type).size + d.size) * 2 + 4)) x += 60; if (x < bd) { bd = x; best = p; } } return spotFor = best;
        }
        void Pointer(TutStep st)
        {
            bool on = PointAt(out var ui, out var w, out bool inWorld); float f = canvas.scaleFactor, sw = Screen.width, sh = Screen.height, t = Time.unscaledTime, bob = (Mathf.Sin(t * 5) * 0.5f + 0.5f) * 9 * f; Vector2 at = default; float turn = 0; bool label = false; if (on && inWorld)
            {
                var p = Look.Cam.WorldToScreenPoint(w); if (p.z < 0) { p.x = sw - p.x; p.y = -50; } float mx = 60 * f, my = 90 * f; bool outside = p.x < mx || p.x > sw - mx || p.y < my || p.y > sh - my; if (outside) { var c = new Vector2(Mathf.Clamp(p.x, mx, sw - mx), Mathf.Clamp(p.y, my, sh - my)); var d = new Vector2(p.x, p.y) - c; at = c - d.normalized * bob; turn = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + 90; } else { at = new Vector2(p.x, p.y + 34 * f + bob); label = st.tag != ""; } if (M.View == "earth" && !Blocking) M.Fx.Flat("ring", M.Earth.ground.On(new V2(w.x, w.z), 0.7f), 13 + Mathf.Sin(t * 5) * 1.5f, new Color(1.7f, 1.0f, 0.25f, 0.95f));
            }
            else if (on) { float g = (5 + 3 * Mathf.Sin(t * 5)) * f; frameP.anchoredPosition = new Vector2(ui.xMin - g, ui.yMin - g) / f; frameP.sizeDelta = new Vector2(ui.width + 2 * g, ui.height + 2 * g) / f; bool high = ui.center.y > sh * 0.72f, left = ui.center.x < 90 * f; at = left ? new Vector2(ui.xMax + 30 * f + bob, ui.center.y) : high ? new Vector2(ui.center.x, ui.yMin - 32 * f - bob) : new Vector2(ui.center.x, ui.yMax + 32 * f + bob); turn = left ? -90 : high ? 180 : 0; }
            void Set(RectTransform r, bool v) { if (r.gameObject.activeSelf != v) r.gameObject.SetActive(v); } Set(frameP, on && !inWorld); Set(arrowP, on); Set(arrowT.R(), on && inWorld && label); if (!on) return; arrowP.anchoredPosition = at / f; arrowP.localRotation = Quaternion.Euler(0, 0, turn); if (label) { arrowT.text = st.tag; arrowT.R().anchoredPosition = at / f + new Vector2(0, 34); }
        }
    }
}
