using System;
using System.Collections.Generic;
using System.Linq;

namespace MLS.Sim
{
    /// <summary>What a fleet is busy with. Idle: it waits for orders. Guard: it is home and watches over it.</summary>
    public enum Job { Idle, Guard, Move, Work }

    /// <summary>
    /// Orders for whole fleets: go home, go back to the Home Fleet, and in a few words what everybody is doing.
    /// The Home Fleet stays the Home Fleet wherever it flies. Warships that are built while it is away wait at home as the Home Guard.
    /// </summary>
    public partial class Game
    {
        public const string HomeName = "Home Fleet", GuardName = "Home Guard";
        public Fleet HomeFleet { get { foreach (var f in S.fleets) if (f.faction == 0 && f.role == "home" && f.ships.Count > 0) return f; return null; } }
        /// <summary>The star where it is, or where it will be when it has flown its way.</summary>
        public static int Bound(Fleet f) => f.path.Count > 0 ? f.path[f.path.Count - 1] : f.sys;
        /// <summary>In orbit above our own world, with nothing left to do.</summary>
        public static bool AtHome(Fleet f) => f.sys == 0 && f.path.Count == 0 && f.leg == "" && f.site < 0 && f.colonize < 0;
        /// <summary>mine, war, colony or explore: what its ships are good for.</summary>
        public string KindOf(Fleet f) => IsBarge(f) ? "mine" : f.ships.Any(s => Stats(s.design).Warship) ? "war" : f.ships.Any(s => Stats(s.design).colony) ? "colony" : "explore";
        bool Taken(string name) => S.fleets.Any(f => f.faction == 0 && f.name == name);
        string FreeName(string name) { if (!Taken(name)) return name; int n = 2; while (Taken(name + " " + n)) n++; return name + " " + n; }
        string TaskName() { int n = 1; while (Taken("Task Force " + n)) n++; return "Task Force " + n; }

        // ---------------------------------------------------------------- flying
        string FlyProblem(Fleet f, int sys)
        {
            if (f == null || f.faction != 0) return "No fleet"; if (!FleetHasWarp(f)) return Has("warp") ? "Every ship in the fleet needs a Warp Drive" : "Research Warp Theory to leave the solar system"; int at = f.path.Count > 0 ? f.path[0] : f.sys;
            return f.sys != sys && at != sys && OurRoute(at, sys).Count == 0 ? !GreatRing ? "No lane leads there. It takes a Great Ring" : R.shut ? "The ring is shut" : "There is no way there that we know of" : "";
        }
        /// <summary>Why it can not fly there; "" when it can.</summary>
        public string MoveProblem(Fleet f, int sys) => FlyProblem(f, sys);
        void Fly(Fleet f, int sys)
        {
            f.colonize = -1; f.goal = f.site = f.dock = -1; f.leg = ""; f.trip = f.work = 0; if (f.path.Count > 0) { int next = f.path[0]; f.path.Clear(); f.path.Add(next); if (next != sys) f.path.AddRange(OurRoute(next, sys)); }
            else { if (f.sys == sys) return; f.path = OurRoute(f.sys, sys); f.progress = 0; } if (f.role == "guard") { f.role = "war"; f.name = TaskName(); } Emit("fleetOrder");
        }
        public string MoveFleet(int id, int sys) { var f = FleetById(id); string p = FlyProblem(f, sys); if (p != "") return p; f.errand = ""; Fly(f, sys); return ""; }

        // ---------------------------------------------------------------- home, and back to the others
        public string GoHomeProblem(Fleet f) => f == null || f.faction != 0 ? "No fleet" : AtHome(f) ? "It is home already" : f.sys == 0 && f.path.Count == 0 ? "" : FlyProblem(f, 0);
        /// <summary>From another star, or from another world of our own sun. A fight on the way does not make it forget the order.</summary>
        public string GoHome(int id)
        {
            var f = FleetById(id); string p = GoHomeProblem(f); if (p != "") return p; if (f.sys != 0 || f.path.Count > 0) { Fly(f, 0); f.errand = "home"; return ""; }
            f.errand = ""; f.colonize = -1; f.work = 0; if (f.leg != "") CallHome(id); else { f.leg = "home"; f.trip = 0; f.goal = -1; } Emit("fleetOrder"); return "";
        }
        public string RejoinProblem(Fleet f)
        {
            if (f == null || f.faction != 0) return "No fleet"; var h = HomeFleet; if (h == null) return "There is no Home Fleet now. The next warship from the shipyard starts a new one"; if (h == f) return "This is the Home Fleet"; if (IsBarge(f)) return "Barges fly on their own";
            return f.path.Count == 0 && f.sys == Bound(h) ? "" : FlyProblem(f, Bound(h));
        }
        /// <summary>Back into the Home Fleet, wherever that is. When it flies on in the meantime, this one follows.</summary>
        public string Rejoin(int id) { var f = FleetById(id); string p = RejoinProblem(f); if (p != "") return p; f.errand = "join"; Errand(f); return ""; }
        /// <summary>Goes on with an order that takes longer than one flight.</summary>
        void Errand(Fleet f)
        {
            void Stop(string why) { f.errand = ""; Say($"{why}. {f.name} {(f.path.Count > 0 ? "flies on to " + SDef(Bound(f)).name : "waits for orders at " + SDef(f.sys).name)}.", "idle", "galaxy", f.sys); }
            if (f.errand == "home") { if (f.path.Count > 0) return; if (f.sys == 0) { f.errand = ""; return; } string q = FlyProblem(f, 0); if (q != "") Stop(q); else Fly(f, 0); return; }
            var h = HomeFleet; if (h == null || h == f) { Stop("There is no Home Fleet any more"); return; }
            if (f.path.Count == 0 && h.path.Count == 0 && f.sys == h.sys) { string n = f.name; f.errand = ""; Merge(h.id, f.id); if (FleetById(f.id) != null) return; Say(n + " joins the Home Fleet.", "info", "galaxy", h.sys); Emit("joined", default, default, h.id, 0, null, f.id); return; }
            int to = Bound(h); if (Bound(f) == to) return; string p = FlyProblem(f, to); if (p != "") Stop(p); else Fly(f, to);
        }
        /// <summary>The fleets at this star that can become one with it.</summary>
        public List<Fleet> OthersHere(Fleet f) => S.fleets.Where(x => x != f && x.faction == 0 && x.sys == f.sys && x.path.Count == 0 && f.path.Count == 0 && x.ships.Count > 0 && IsBarge(x) == IsBarge(f)).ToList();
        /// <summary>Puts them together. The Home Fleet keeps its name when it is one of them. Gives back which fleet is left.</summary>
        public int JoinAll(int id) { var f = FleetById(id); if (f == null) return 0; var l = OthersHere(f); l.Insert(0, f); var into = l.FirstOrDefault(x => x.role == "home") ?? f; foreach (var o in l) if (o != into) Merge(into.id, o.id); return into.id; }
        /// <summary>The first star on the way where ships of an enemy wait, as far as we know; -1 when the way is quiet.</summary>
        public int DangerTo(Fleet f, int to)
        {
            int at = f.path.Count > 0 ? f.path[0] : f.sys; var way = OurRoute(at, to); if (f.path.Count > 0) way.Insert(0, at);
            foreach (int n in way) { int own = S.systems[n].owner; if (own > 0 && S.factions[own].alive && AtWar(own)) return n; if (S.systems[n].visited && S.fleets.Any(x => x.faction > 0 && x.sys == n && x.path.Count == 0 && x.ships.Count > 0 && AtWar(x.faction))) return n; } return -1;
        }

        // ---------------------------------------------------------------- what everybody is doing
        public float TimeToGo(Fleet f) { if (f.path.Count == 0) return 0; float t = LaneTime(f.sys, f.path[0], f.faction) * (1 - f.progress); for (int i = 1; i < f.path.Count; i++) t += LaneTime(f.path[i - 1], f.path[i], f.faction); return t / (f.faction == 0 ? Pace : 1); }
        /// <summary>How far the flight as a whole is, 0..1, or the work.</summary>
        public float HowFar(Fleet f) => f.path.Count > 0 ? f.progress : f.leg == "out" || f.leg == "home" ? f.trip : f.leg != "" || f.colonize >= 0 ? f.work : !S.systems[f.sys].explored ? S.systems[f.sys].survey : -1;
        public Job JobOf(Fleet f)
        {
            if (f.path.Count > 0 || f.errand == "join") return Job.Move; if (f.colonize >= 0) return Job.Work; if (f.leg != "") return f.leg == "survey" || IsBarge(f) && f.goal >= 0 ? Job.Work : Job.Move; if (!S.systems[f.sys].explored) return Job.Work;
            return AtHome(f) && (f.role == "home" || f.role == "guard") ? Job.Guard : Job.Idle;
        }
        /// <summary>One line about a fleet of ours: where it is and what it does.</summary>
        public string Task(Fleet f)
        {
            if (f.path.Count > 0) { float t = TimeToGo(f); string left = $", {(int)t / 60}:{(int)t % 60:00} to go"; return (f.retreating ? "falling back to " + SDef(Bound(f)).name : f.errand == "join" ? "on the way to the Home Fleet" : Bound(f) == 0 ? "on the way home" : "flying to " + SDef(Bound(f)).name) + left; }
            if (f.colonize >= 0) return $"settling on {Place(f.sys, f.colonize)}, {f.work * 100:0}%"; if (f.leg != "") return Doing(f); if (f.errand == "join") return "waiting for the Home Fleet at " + SDef(f.sys).name; var s = S.systems[f.sys]; if (!s.explored) return $"charting {SDef(f.sys).name}, {Math.Min(99, s.survey * 100):0}%";
            bool dock = f.sys == 0 && S.yard.done || s.bodies.Any(b => b.colony != null && b.colony.faction == 0), hurt = dock && f.ships.Any(x => x.hp < 0.97f); if (JobOf(f) == Job.Guard) return hurt ? "being repaired at home" : "guarding home";
            return (hurt ? "no orders, being repaired at " : "waiting for orders at ") + (f.site >= 0 ? Place(f.sys, f.site) : f.sys == 0 ? "home" : SDef(f.sys).name);
        }

        /// <summary>Games from before 0.8.1 forgot which fleet was the Home Fleet as soon as it flew away, and could have two with that name.</summary>
        void OneHomeFleet()
        {
            var l = S.fleets.Where(f => f.faction == 0 && f.name == HomeName && f.ships.Count > 0).OrderByDescending(f => f.ships.Count).ThenBy(f => f.id).ToList(); if (l.Count == 0) return; foreach (var f in l.Skip(1)) { bool stay = AtHome(f) && !Taken(GuardName); f.role = stay ? "guard" : "war"; f.name = stay ? GuardName : TaskName(); } if (HomeFleet == null) l[0].role = "home";
        }
    }
}
