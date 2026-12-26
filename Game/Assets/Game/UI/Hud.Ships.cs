using System;
using System.Collections.Generic;
using System.Linq;
using MLS.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace MLS
{
    /// <summary>All our ships in one list: who waits for orders, who works, who flies where. And the orders that bring them home.</summary>
    public partial class Hud
    {
        static readonly string[] ShipKind = { "", "wait", "war", "colony", "explore", "mine" }, ShipKindName = { "All", "No orders", "Warships", "Colony ships", "Explorers", "Barges" }, ShipKindIcon = { "fleet", "alert", "weapon", "colony", "galaxy", "dig" };
        string shipsOf = ""; float shipsAt; Text shipsDot;
        List<Fleet> OurFleets => G.S.fleets.Where(f => f.faction == 0 && f.ships.Count > 0).ToList();
        Color JobColor(Fleet f) { switch (G.JobOf(f)) { case Job.Idle: return Ui.Warm; case Job.Move: return Ui.Acc; case Job.Work: return Ui.Good; default: return Ui.Text; } }
        /// <summary>Barges and colony ships that do nothing are a waste. A fleet of warships may stand still on purpose.</summary>
        List<Fleet> Forgotten() => OurFleets.Where(f => G.JobOf(f) == Job.Idle && (G.KindOf(f) == "mine" || G.KindOf(f) == "colony")).ToList();
        string ShipsTip() { var l = Forgotten(); return "All ships  (L)" + (l.Count > 0 ? "\n" + Ui.Col("Waiting for orders: " + string.Join(", ", l.Take(6).Select(f => f.name)) + (l.Count > 6 ? $" and {l.Count - 6} more" : ""), Ui.Warm) : "\n" + Ui.Col("What every ship is doing", Ui.Dim)); }
        void ShipsMark() { int n = Forgotten().Count; var d = dots["ships"]; d.gameObject.SetActive(n > 0); if (n == 0) return; if (shipsDot == null) { d.R().Pin(1, 1, 4, 4, 20, 20); shipsDot = Ui.Txt(d.transform, "", 13, new Color(0.10f, 0.06f, 0.01f), TextAnchor.MiddleCenter, true); shipsDot.R().Stretch(); } shipsDot.text = n > 9 ? "9+" : n.ToString(); }

        // ---------------------------------------------------------------- orders
        void Ordered(string problem) { Say(problem); if (problem == "") M.Sfx.Ui("order"); sig = panelSig = ""; }
        string Watch_(Fleet f, int to) { int n = G.DangerTo(f, to); return n < 0 ? "" : "\n" + Ui.Col($"Careful: enemy ships are at {G.SDef(n).name}, on the way", Ui.Warm); }
        string Far(Fleet f, int to) { if (f.path.Count > 0) return ""; float t = G.OurTime(f.sys, to); return t <= 0 ? "" : $", {Ui.Clock(t / G.Pace)} from here"; }
        /// <summary>The button that sends a fleet home. Null when it is there already.</summary>
        Btn HomeButton(Transform on, Fleet f, int size)
        {
            if (Game.AtHome(f)) return null; bool going = f.errand != "join" && (f.path.Count > 0 ? Game.Bound(f) == 0 : f.sys == 0 && f.leg == "home" && f.goal < 0); string p = G.GoHomeProblem(f); var b = Ui.Button(on, going ? "Going home" : "Go home", () => { if (!going) Ordered(G.GoHome(f.id)); }, size, "earth"); b.On = going; b.Off = p != "" && !going;
            b.T(() => going ? "It is on its way" : p != "" ? "Go home\n" + p : G.IsBarge(f) ? "It stops digging, brings home what is on board, and waits there" : "Back to our own sun" + Far(f, 0) + Watch_(f, 0)); return b;
        }
        /// <summary>The button that makes it a part of the Home Fleet again. Null for the Home Fleet itself, and for barges and settlers.</summary>
        Btn JoinButton(Transform on, Fleet f, int size)
        {
            var h = G.HomeFleet; if (h == null || h == f || G.KindOf(f) == "mine" || G.KindOf(f) == "colony") return null; bool going = f.errand == "join"; string p = G.RejoinProblem(f); var b = Ui.Button(on, going ? "Rejoining" : "Rejoin Home Fleet", () => { if (!going) Ordered(G.Rejoin(f.id)); }, size, "fleet"); b.On = going; b.Off = p != "" && !going;
            b.T(() => { string at = h.path.Count > 0 ? "now flying to " + G.SDef(Game.Bound(h)).name : "now at " + G.SDef(h.sys).name; return going ? $"On its way to the Home Fleet, {at}" : p != "" ? "Rejoin Home Fleet\n" + p : (f.path.Count == 0 && h.path.Count == 0 && f.sys == h.sys ? "Becomes a part of the Home Fleet at once" : $"Flies to the Home Fleet, {at}{Far(f, Game.Bound(h))}, and becomes a part of it. When the Home Fleet moves on, it follows.") + Watch_(f, Game.Bound(h)); }); return b;
        }
        /// <summary>Both, next to each other, in the panel of the fleet.</summary>
        void Orders(Fleet f)
        {
            var a = G.IsBarge(f) && M.View == "system" && f.sys == 0 ? null : HomeButton(sideC, f, 15); var b = JoinButton(sideC, f, 15); if (a == null && b == null) return; if (a != null) a.At(14, cy, b != null ? 150 : 372, 42); if (b != null) b.At(a != null ? 170 : 14, cy, a != null ? 216 : 372, 42); foreach (var q in new[] { a, b }) if (q != null) { q.Tint = new Color(0.08f, 0.20f, 0.24f, 0.95f); q.Paint(); } cy += 50;
        }
        /// <summary>Two fleets became one: whoever looked at the first now looks at the second.</summary>
        public void Joined(int old, int into) { if (M.Galaxy.SelFleet == old) M.Galaxy.SelFleet = into; if (M.System_.SelFleet == old) M.System_.SelFleet = into; pick.Clear(); sig = ""; }
        /// <summary>Goes to where it is, in the picture where it can get its next order.</summary>
        void ShowFleet(int id)
        {
            var f = G.FleetById(id); if (f == null) return; ClosePanel(); yardOpen = false; string k = G.KindOf(f); if (f.path.Count == 0 && (f.sys == 0 || k == "mine" || k == "colony")) { M.GoSystem(f.sys); M.Galaxy.SelFleet = id; M.System_.FocusFleet(id); } else { if (M.View != "galaxy") M.Go("galaxy"); SelFleet = id; M.Galaxy.FocusSystem(f.path.Count > 0 ? f.path[0] : f.sys); } sig = "";
        }

        // ---------------------------------------------------------------- the list
        string ShipsSig() { var h = G.HomeFleet; return shipsOf + (h == null ? "" : h.id + "," + h.sys + "," + h.path.Count) + "|" + string.Join(";", OurFleets.Select(f => $"{f.id},{f.name},{f.ships.Count},{(int)G.JobOf(f)},{f.sys},{f.path.Count},{f.errand},{Game.AtHome(f)},{f.leg == "home" && f.goal < 0}")) + "|" + string.Join(",", G.S.yard.queue.Select(q => q.design)); }
        void ShipsPage()
        {
            const float W = 1240, IW = W - 40; var all = OurFleets; bool In_(Fleet f, string k) => k == "" || (k == "wait" ? G.JobOf(f) == Job.Idle : G.KindOf(f) == k); int idle = all.Count(f => In_(f, "wait")), move = all.Count(f => G.JobOf(f) == Job.Move), work = all.Count(f => G.JobOf(f) == Job.Work);
            var w = Window("All ships", W, 800, all.Count == 0 ? "" : $"{work} at work, {move} under way, {idle} waiting for orders"); float fw = (IW - 25) / ShipKind.Length; for (int i = 0; i < ShipKind.Length; i++) { string k = ShipKind[i]; int n = all.Count(f => In_(f, k)); var b = Ui.Button(w, $"{ShipKindName[i]}  {n}", () => { shipsOf = k; shipsAt = 0; panelSig = ""; }, 15, ShipKindIcon[i]); b.At(20 + i * (fw + 5), 66, fw, 38); b.On = shipsOf == k; if (k == "wait" && n > 0 && shipsOf != k) { b.Tint = new Color(0.27f, 0.18f, 0.05f, 0.95f); b.Paint(); } }
            Ui.Scroll(w, out var c).Stretch(20, 116, 20, 20); float y = 0; void Title(string s, Color col) { Ui.Txt(c, s, 16, col, 4, y + 4, 600, 24, TextAnchor.UpperLeft, true); y += 32; } var list = all.Where(f => In_(f, shipsOf)).OrderBy(f => f.role == "home" ? 0 : Array.IndexOf(ShipKind, G.KindOf(f))).ThenBy(f => f.id).ToList();
            var wait = list.Where(f => G.JobOf(f) == Job.Idle).ToList(); var busy = list.Where(f => G.JobOf(f) != Job.Idle).ToList(); if (wait.Count > 0) { Title("Waiting for orders", Ui.Warm); foreach (var f in wait) Row(f); y += 8; } if (busy.Count > 0) { Title("Busy", Ui.Good); foreach (var f in busy) Row(f); y += 8; }
            if (shipsOf == "" && G.S.yard.queue.Count > 0) { Title("On the slipway", Ui.Acc); foreach (var q0 in G.S.yard.queue.ToList()) { var q = q0; var d = G.DesignById(q.design); var r = Ui.Img(c, Ui.Fill, new Color(0.05f, 0.09f, 0.14f, 0.9f)); r.R().Pos(0, y, IW, 40); Ui.Txt(r.transform, d.name, 16, Ui.Text, 80, 0, 250, 40, TextAnchor.MiddleLeft); var t = Ui.Txt(r.transform, "", 15, Ui.Dim, 340, 0, 200, 40, TextAnchor.MiddleLeft); var m = Ui.Meter(r.transform, 470, 18, 290, 5, Ui.Acc); pl.Add(() => { t.text = q.progress > 0 ? $"being built, {q.progress * 100:0}%" : "next in line"; m.Set(q.progress); }); y += 44; } }
            if (list.Count == 0 && y == 0) Ui.Txt(c, all.Count > 0 ? shipsOf == "wait" ? "Every ship has something to do." : "None of these yet." : G.S.yard.done ? "No ships yet. Design one (F4) and have it built in the shipyard (F2)." : "No ships yet. A Launch Complex makes the Orbital Shipyard possible, and that builds them.", 17, Ui.Dim, 6, 8, 1000, 60);
            c.sizeDelta = new Vector2(0, y); c.anchoredPosition = new Vector2(0, Mathf.Clamp(shipsAt, 0, Mathf.Max(0, y - 664))); pl.Add(() => shipsAt = c.anchoredPosition.y);

            void Row(Fleet f)
            {
                int id = f.id; string k = G.KindOf(f); var b = Ui.Button(c, "", () => ShowFleet(id)); b.At(0, y, IW, 60); b.T("Click to go there"); var top = f.ships.Select(s => G.DesignById(s.design)).OrderByDescending(d => Db.Hull(d.hull).length).First(); Ui.Raw(b.transform, Thumbs.Get("hull:" + ModelLib.HullModel(top.hull, 0))).R().Pos(7, 6, 64, 48); Ui.Txt(b.transform, f.name, 17, Ui.Text, 80, 8, 250, 24, TextAnchor.UpperLeft, true);
                var sub = Ui.Txt(b.transform, "", 13, Ui.Dim, 80, 33, 250, 20); var tx = Ui.Txt(b.transform, "", 16, JobColor(f), 340, 9, 430, 24); var m = Ui.Meter(b.transform, 340, 41, 420, 5, JobColor(f)); pl.Add(() => { if (f.ships.Count == 0) return; sub.text = k == "mine" ? f.load.Sum >= 0.5f ? "On board: " + Game.LoadText(f.load) : $"Mining barge, room for {G.Hold(f):0}" : k == "colony" ? "Colony ship" : k == "explore" ? "Explorer" : $"{Ui.Ships(f.ships.Count)}, strength {G.Strength(f):0}"; if (sub.text.Length > 42) sub.text = "On board: " + $"{f.load.Sum:0} of {G.Hold(f):0}"; tx.text = Cap(G.Task(f)); float how = G.HowFar(f); if (m.root.gameObject.activeSelf != how >= 0) m.root.gameObject.SetActive(how >= 0); m.Set(how); });
                var s1 = Ui.Button(b.transform, "Show", () => ShowFleet(id), 14); s1.At(IW - 92, 10, 82, 40); var j = JoinButton(b.transform, f, 14); if (j != null) j.At(IW - 278, 10, 180, 40); var h = HomeButton(b.transform, f, 14); if (h != null) h.At(IW - 414, 10, 130, 40); y += 64;
            }
        }
    }
}
