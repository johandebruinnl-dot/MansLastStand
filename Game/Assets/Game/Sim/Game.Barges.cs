using System;
using System.Collections.Generic;
using System.Linq;

namespace MLS.Sim
{
    /// <summary>
    /// Flights inside one star system. A Mining Barge goes round by itself: out, look, dig, home, unload, and again.
    /// Any other ship can go and look at a world nobody has seen. A world is unknown until somebody has been there.
    /// </summary>
    public partial class Game
    {
        public bool IsBarge(Fleet f) => f.ships.Count > 0 && f.ships.All(s => Stats(s.design).drill > 0);
        public float Hold(Fleet f) => f.ships.Sum(s => Stats(s.design).cargo) * Mod("hold");
        public float DigRate(Fleet f) => f.ships.Sum(s => Stats(s.design).drill) * 1.6f * Mod("drill");
        public int KnownWorlds(int sys) { int n = 0; var d = SDef(sys); for (int i = 0; i < d.bodies.Count; i++) if (!d.bodies[i].home && S.systems[sys].bodies[i].known) n++; return n; }

        /// <summary>Can a barge unload here? At home, in a base with a Barge Port, and around other suns in every colony.</summary>
        public bool IsHarbour(int sys, int body) { if (SDef(sys).bodies[body].home && sys == 0) return true; var c = ColonyAt(sys, body); return c != null && (sys != 0 || c.modules.Any(m => m.done && Db.Module(m.type).port)); }
        /// <summary>The nearest world to unload, seen from another world; without one it is home, or else our largest colony there. -1: nowhere.</summary>
        public int Harbour(int sys, int near = -1)
        {
            var d = SDef(sys); int best = -1; float top = -1e9f; for (int i = 0; i < d.bodies.Count; i++) if (IsHarbour(sys, i)) { float v = near >= 0 ? -Math.Abs(d.bodies[i].orbit - d.bodies[near].orbit) : d.bodies[i].home ? 99 : S.systems[sys].bodies[i].colony.level; if (v > top) { top = v; best = i; } }
            return best;
        }
        /// <summary>Where this barge comes from or goes to with its load.</summary>
        public int HarbourOf(Fleet f) => f.leg == "home" ? Harbour(f.sys, f.site) : f.dock >= 0 && f.dock < SDef(f.sys).bodies.Count && IsHarbour(f.sys, f.dock) ? f.dock : Harbour(f.sys, f.goal);
        /// <summary>Seconds from one world to another. -1 is the harbour.</summary>
        public float TripTime(Fleet f, int a, int b)
        {
            var d = SDef(f.sys); if (a < 0) a = f.dock >= 0 && f.dock < d.bodies.Count && IsHarbour(f.sys, f.dock) ? f.dock : Harbour(f.sys, b); if (b < 0) b = Harbour(f.sys, a); float far = a < 0 || b < 0 ? 1 : a == b ? 0 : Math.Abs(d.bodies[a].orbit - d.bodies[b].orbit); float sp = f.ships.Count == 0 ? 30 : f.ships.Min(s => Stats(s.design).speed);
            return (5 + 6.5f * far) * 45 / M.Clamp(sp, 22, 95);
        }
        /// <summary>1 for untouched ground, less and less the longer somebody digs there, but never nothing.</summary>
        public float Richness(int sys, int body) => Math.Max(0.35f, 1 - S.systems[sys].bodies[body].dug / Math.Max(1, SDef(sys).bodies[body].stock) * 0.65f);

        public string SendProblem(Fleet f, int body)
        {
            if (f == null || f.faction != 0) return "No fleet"; if (f.path.Count > 0) return "The fleet is under way"; var d = SDef(f.sys).bodies[body]; var b = S.systems[f.sys].bodies[body];
            if (d.home && f.sys == 0) return "That is where we live"; int own = S.systems[f.sys].owner; if (own > 0) return "This system belongs to the " + FDef(own).name;
            if (!IsBarge(f)) return b.known ? "We have been there. Only barges and settlers have work there" : ""; if (b.known && d.dig.Count == 0) return "There is nothing to dig up on " + d.name;
            return Harbour(f.sys) < 0 ? "A barge has to bring its load to a colony of ours, and there is none here" : "";
        }
        /// <summary>Barges dig there until they are told otherwise. Other ships take a look and stay in orbit.</summary>
        public string SendTo(int fleet, int body)
        {
            var f = FleetById(fleet); string p = SendProblem(f, body); if (p != "") return p; if (f.goal == body && f.leg != "" && f.leg != "home") return "";
            f.errand = ""; f.colonize = -1; f.goal = body; f.work = 0; Emit("fleetOrder");
            if (f.leg == "out" && f.trip > 0.05f || f.leg == "home") { f.site = -1; } // turned round on the way: it starts from home again, a small loss
            f.leg = f.site == body ? S.systems[f.sys].bodies[body].known ? "dig" : "survey" : "out"; f.trip = 0; return "";
        }
        /// <summary>Stop what it is doing and come home with what is on board.</summary>
        public void CallHome(int fleet) { var f = FleetById(fleet); if (f == null || f.leg == "") return; if (f.leg == "home") { f.goal = -1; return; } f.trip = f.leg == "out" ? 1 - f.trip : 0; if (f.leg == "out") f.site = f.goal; f.leg = "home"; f.goal = -1; f.work = 0; }

        void TickFlight(Fleet f, float dt)
        {
            if (f.leg == "") { if (f.goal < 0) return; f.leg = "out"; f.trip = 0; } if (f.leg != "home" && f.goal < 0) { f.leg = ""; return; }
            var sys = S.systems[f.sys]; bool barge = IsBarge(f);
            switch (f.leg)
            {
                case "out":
                    f.trip += dt / TripTime(f, f.site, f.goal); if (f.trip < 1) return; f.trip = 0; f.site = f.goal; f.work = 0; f.leg = sys.bodies[f.goal].known ? "dig" : "survey"; return;
                case "survey":
                    f.work += dt / (f.ships.Any(s => Stats(s.design).scan) ? 4 : 8); if (f.work < 1) return; f.work = 0; Reveal(f.sys, f.goal, f);
                    f.leg = "dig"; if (!barge || SDef(f.sys).bodies[f.goal].dig.Count == 0) { if (barge) { Say($"There is nothing to dig up on {SDef(f.sys).bodies[f.goal].name}. {f.name} waits for orders.", "idle", "system", f.sys); f.leg = "home"; } else f.leg = ""; f.goal = -1; } return;
                case "dig":
                {
                    var d = SDef(f.sys).bodies[f.goal]; if (!barge || d.dig.Count == 0) { f.leg = ""; f.goal = -1; return; } float room = Hold(f) - f.load.Sum, much = Math.Min(room, DigRate(f) * Richness(f.sys, f.goal) * dt);
                    foreach (var x in d.dig) f.load[Goods.Index(x.Key)] += x.Value * much; sys.bodies[f.goal].dug += much; f.work = Hold(f) <= 0 ? 1 : f.load.Sum / Hold(f); if (room - much > 0.01f) return; f.leg = "home"; f.trip = 0; f.work = 0; return;
                }
                default:
                    f.trip += dt / TripTime(f, f.site, -1); if (f.trip < 1) return; f.trip = 0; f.dock = Harbour(f.sys, f.site); f.site = -1; Unload(f); f.leg = f.goal >= 0 ? "out" : ""; return;
            }
        }
        void Unload(Fleet f)
        {
            float sum = f.load.Sum; if (sum <= 0.01f) return; f.trips++; for (int g = 0; g < Goods.Count; g++) if (f.load[g] > 0) Gain(g, f.load[g] * Diff.playerIncome); if (f.trips == 1) Say($"{f.name} brings its first load home: {LoadText(f.load)}.", "goal", "system", f.sys); Emit("unload", default, default, f.id); Mark("load" + Math.Min(3, S.fleets.Sum(x => x.trips)));
            f.load = new Cost(); foreach (var s in f.ships) s.hp = 1;
        }
        /// <summary>What a barge or an explorer is doing, in a few words.</summary>
        public string Doing(Fleet f)
        {
            string the = f.goal >= 0 ? Place(f.sys, f.goal) : "";
            switch (f.leg) { case "out": return "flying to " + the; case "survey": return "looking around on " + the; case "dig": return $"digging on {the}, {f.load.Sum:0} of {Hold(f):0}"; case "home": return f.load.Sum >= 0.5f ? $"bringing {f.load.Sum:0} home" : IsBarge(f) ? "coming home, empty" : "flying back home"; }
            return f.site >= 0 ? "at " + Place(f.sys, f.site) : "waiting for orders";
        }
        public static string LoadText(Purse p) { var l = new List<string>(); for (int g = 0; g < Goods.Count; g++) if (p[g] >= 0.5f) l.Add($"{p[g]:0} {Goods.Name[g]}"); return l.Count == 0 ? "nothing" : string.Join(", ", l); }

        /// <summary>Somebody sees a world for the first time.</summary>
        void Reveal(int sys, int body, Fleet f)
        {
            var b = S.systems[sys].bodies[body]; if (b.known) return; b.known = true; var d = SDef(sys).bodies[body]; float gain = f != null && f.ships.Any(s => Stats(s.design).scan) ? 80 : 45; Me.science += gain;
            string what = d.dig.Count == 0 ? "" : " In the ground: " + string.Join(", ", d.dig.OrderByDescending(x => x.Value).Select(x => Goods.Name[Goods.Index(x.Key)])) + "."; Say($"{d.name}: {(d.find != "" ? d.find : "nobody had ever been this close.")}{what} (+{gain:0} science)", "discovery", "system", sys); Emit("reveal", default, default, body); Mark("known" + KnownWorlds(sys)); Mark("seen:" + d.name);
        }
    }
}
