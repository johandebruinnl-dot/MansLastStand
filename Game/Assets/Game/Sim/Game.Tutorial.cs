using System;
using System.Collections.Generic;
using System.Linq;

namespace MLS.Sim
{
    /// <summary>
    /// The tutorial: a normal game in which the enemies wait, work goes faster, and a list of steps from tutorial.json is walked through.
    /// A step is done when its condition is true, however the player got there. Nothing here runs in a normal game.
    /// </summary>
    public partial class Game
    {
        /// <summary>In the tutorial everything goes faster.</summary>
        public float Pace => S.tutorial ? Db.tutorial.pace : 1;
        public TutPhase TutPhase => S.tutorial && S.tutPhase < Db.tutorial.phases.Count ? Db.tutorial.phases[S.tutPhase] : null;
        public TutStep TutStep { get { var p = TutPhase; return p != null && S.tutStep < p.steps.Count ? p.steps[S.tutStep] : null; } }
        /// <summary>Answers questions about the screen ("view:system", "open:research"). The interface fills it in; without pictures the answer is no.</summary>
        public Func<string, bool> Sees; bool tutNext;

        public static Game NewTutorial(Database db, int seed)
        {
            var g = New(db, "Easy", seed); g.S.tutorial = true; g.S.messages.Clear(); g.TutEnter(true); return g;
        }
        /// <summary>The interface saw the player do something, like turning the camera.</summary>
        public void TutMark(string k) { if (S.tutorial) Mark("tut:" + k); }
        public void TutNext() => tutNext = true;

        /// <summary>Called for every picture, also while the clock stands still: a step may be done in a panel or in a battle.</summary>
        public void TickTutorial(float dt)
        {
            var step = TutStep; if (step == null || S.tutEnd || Over) return;
            foreach (var x in step.stock) TopUp(x.Key, x.Value, dt); // nobody gets stuck for want of metal
            foreach (var b in S.buildings) if (b.faction == 0 && b.type == "hq") b.hp = Math.Max(b.hp, Db.Building("hq").hp * 0.4f);
            if (!TutCheck(step.check)) return;
            TutAdvance();
        }
        void TopUp(string good, float to, float dt)
        {
            float add = Math.Max(20, to * 0.12f) * dt; var m = Me; float Up(float v) => v >= to ? v : Math.Min(to, v + add);
            if (good == "science") { if (S.research != "") m.science = Up(m.science); return; } int g = Goods.Index(good); if (g >= 0) m[g] = Up(m[g]);
        }
        void TutAdvance()
        {
            tutNext = false; Emit("tutStep", default, default, 0, 0, TutStep.id); S.tutStep++; bool phase = false;
            if (S.tutStep >= TutPhase.steps.Count) { S.tutStep = 0; S.tutPhase++; phase = true; }
            if (S.tutPhase >= Db.tutorial.phases.Count) { S.tutPhase = Db.tutorial.phases.Count - 1; S.tutStep = TutPhase.steps.Count - 1; S.tutEnd = true; Emit("tutEnd"); return; }
            TutEnter(phase);
        }
        void TutEnter(bool phase)
        {
            if (phase) { Emit("tutPhase", default, default, S.tutPhase); TutDo(TutPhase.@do); }
            TutDo(TutStep.@do);
        }

        /// <summary>"a|b" is true when one of them is, "a+b" when both are.</summary>
        public bool TutCheck(string c)
        {
            if (string.IsNullOrEmpty(c)) return false; foreach (var or in c.Split('|')) { bool all = true; foreach (var one in or.Split('+')) if (!TutOne(one)) { all = false; break; } if (all) return true; } return false;
        }
        bool TutOne(string c)
        {
            int i = c.IndexOf(':'); string k = i < 0 ? c : c.Substring(0, i), v = i < 0 ? "" : c.Substring(i + 1);
            switch (k)
            {
                case "next": return tutNext;
                case "mark": return S.marks.ContainsKey("tut:" + v);
                case "see": return Sees != null && Sees(v);
                case "reach": return S.units.Any(u => u.faction == 0 && V2.Dist(u.pos, S.tutSpot) < 16);
                case "knows": return Has(v);
                case "started": return S.buildings.Count(b => b.faction == 0 && b.type == v) > 0;
                case "learning": return S.research != "" || S.techs.Count > 0;
                case "raidover": return S.tutIds.Count > 0 && !S.tutIds.Any(x => UnitById(x) != null);
                case "ordered": return S.yard.ordered;
                case "bargeordered": return Barge() != null || S.yard.queue.Any(q => Stats(q.design).drill > 0);
                case "bargesent": return KnownWorlds(0) > 0 || S.fleets.Any(f => f.faction == 0 && IsBarge(f) && f.leg != "");
                case "seen": return S.systems[0].bodies[SDef(0).bodies.FindIndex(b => b.name == v)].known;
                case "loads": return S.fleets.Where(f => f.faction == 0).Sum(f => f.trips) >= int.Parse(v);
                case "field": return S.fleets.Any(f => f.faction == 0 && f.goal >= 0 && SDef(f.sys).bodies[f.goal].field);
                case "mission": return S.marks.ContainsKey("mission"); case "missiondone": return S.marks.ContainsKey("missiondone");
                case "colonyship": return ColonyCount(0) > 0 || S.yard.queue.Any(q => Stats(q.design).colony) || ColonyShip() != null;
                case "colonyready": return ColonyCount(0) > 0 || ColonyShip() != null;
                case "sailing": return S.fleets.Any(f => f.faction == 0 && f.path.Count > 0) || S.systems.Any(s => s.id != 0 && s.visited);
                case "charted": return S.systems.Count(s => s.explored) >= int.Parse(v) && S.pendingEvent == "";
                case "door": return R.stage >= int.Parse(v); case "teamout": return R.teams.Any(t => t.leg != "") || S.systems[EntryOf(1)].explored; case "teamback": return S.systems[EntryOf(1)].explored && S.pendingEvent == "";
                case "fought": return S.marks.ContainsKey("tut:pirates") && S.battle == null;
            }
            return Check(c);
        }
        Fleet Barge() => S.fleets.FirstOrDefault(f => f.faction == 0 && IsBarge(f));
        Fleet ColonyShip() => S.fleets.FirstOrDefault(f => f.faction == 0 && f.ships.Any(s => Stats(s.design).colony));

        // ---------------------------------------------------------------- things the tutorial arranges
        /// <summary>Orders separated by a semicolon: learn, grow, spot, raid, years, explorer, pirates.</summary>
        void TutDo(string all)
        {
            foreach (var one in (all ?? "").Split(';'))
            {
                var c = one.Trim(); if (c == "") continue; int i = c.IndexOf(':'); string k = i < 0 ? c : c.Substring(0, i), v = i < 0 ? "" : c.Substring(i + 1);
                switch (k)
                {
                    case "learn": foreach (var t in v.Split(',')) if (!Has(t)) { Learn(t); S.researchQueue.Remove(t); if (S.research == t) { S.research = ""; S.researchProgress = 0; } } break;
                    case "grow": foreach (var t in v.Split(',')) Grow(t); break;
                    case "age": JumpToAge(int.Parse(v)); break;
                    case "years": Say(v, "era"); Emit("leap"); break;
                    case "say": Say(v, "info"); break;
                    case "spot": S.tutSpot = TutSpot(); break;
                    case "raid": TutRaid(); break;
                    case "rally": { var w = S.buildings.FirstOrDefault(b => b.faction == 0 && b.type == "works"); if (w == null) break; for (int nr = 0; nr < 60; nr++) { var q = w.pos + new V2(0, -1) * (18 + nr % 6 * 3) + new V2(1, 0) * ((nr / 6 % 2 == 0 ? 1 : -1) * (nr / 6 * 6)); if (PlacementProblem("turret", q) != "" || S.buildings.Any(b => V2.Dist(b.pos, q) < Db.Building(b.type).size * 2 + 9)) continue; w.rally = q; foreach (var u in S.units) if (u.faction == 0 && u.type == "tank") Send(u, Order.Move, q + new V2(5, -5), 0); break; } break; }
                    case "explorer": { var f = NewFleet(0, 0, v, "explore"); f.ships.Add(TutShip("Pathfinder", "pathfinder", "explore")); break; }
                    case "give": foreach (var t in v.Split(',')) { var q = t.Split('='); Gain(Goods.Index(q[0]), float.Parse(q[1], System.Globalization.CultureInfo.InvariantCulture)); } break;
                    case "pirates": TutPirates(); break;
                    case "signs": for (int sg = 0; sg < int.Parse(v); sg++) R.signs[sg].found = true; if (S.pendingEvent == "sign") { S.pendingEvent = ""; S.pendingSign = -1; } break;
                }
            }
        }
        void Grow(string type) { var d = Db.Building(type); if (d.unique && S.buildings.Any(b => b.faction == 0 && b.type == type)) return; if (!FindSpot(0, d, out var at)) return; var b2 = AddBuilding(type, 0, at, true); if (type == "habitat") b2.pop = 60; Emit("built", at, default, b2.id, 0, type); }
        /// <summary>A place just outside what we know, with iron in the ground if there is some.</summary>
        V2 TutSpot()
        {
            var home = WorldMap.Bases[0]; foreach (var q in Map.deposits.OrderBy(q => V2.Dist(q, home))) { float d = V2.Dist(q, home); if (d > 62 && d < 150 && !Explored(q)) return q; }
            var dir = (new V2(0, 0) - home).Heading; for (int k = 0; k < 40; k++) { var p = home + V2.FromHeading(dir + (k % 2 == 0 ? 1 : -1) * k * 0.08f) * 85; if (Map.Buildable((int)((p.x + WorldMap.Half) / WorldMap.Cell), (int)((p.y + WorldMap.Half) / WorldMap.Cell))) return p; }
            return home + V2.FromHeading(dir) * 60;
        }
        void TutRaid()
        {
            if (S.tutIds.Count > 0) return; var home = WorldMap.Bases[0]; float a = (new V2(0, 0) - home).Heading; var at = home + V2.FromHeading(a) * 95;
            for (int i = 0; i < 2; i++) { var u = AddUnit("tank", 1, at + new V2(i * 8 - 4, 4 - i * 8)); u.hp *= 0.5f; S.tutIds.Add(u.id); Send(u, Order.AttackMove, home + V2.FromHeading(a) * 58, 0); }
            S.tutSpot = home + V2.FromHeading(a) * 62; Say(TutRaidText, "warn", "earth", -1, at); Emit("warnAttack");
        }
        Ship TutShip(string name, string hull, string role) => new Ship { id = S.nextId++, design = SaveDesign(name, hull, AutoFit(hull, role)).id };
        void TutPirates()
        {
            if (S.marks.ContainsKey("tut:pirates") || S.battle != null) return; S.marks["tut:pirates"] = (float)S.time;
            var a = NewFleet(0, 0, "Home Fleet", "home"); for (int i = 0; i < 5; i++) a.ships.Add(TutShip("Guardian", "corvette", "war")); for (int i = 0; i < 3; i++) a.ships.Add(TutShip("Dart", "interceptor", "war"));
            var e = NewFleet(5, 0, "Drovane Raiders", "raid"); Grow(e, Strength(a) * 0.5f); if (e.ships.Count == 0) e.ships.Add(new Ship { id = S.nextId++, design = S.designs.First(d => d.faction == 5).id }); Meet(5);
            StartBattle(0, new List<Fleet> { a }, new List<Fleet> { e }, false);
        }

        // ---------------------------------------------------------------- skip and end
        /// <summary>Does what the step asks and goes on, so that a later step never misses something.</summary>
        public void TutSkip()
        {
            var step = TutStep; if (step == null || S.tutEnd) return; string c = step.check.Split('|')[0].Split('+')[0]; var p = c.Split(':'); int n = p.Length > 2 ? int.Parse(p[2]) : 1;
            switch (p[0])
            {
                case "building": for (int g = 0; g < 8 && S.buildings.Count(b => b.faction == 0 && b.done && b.type == p[1]) < n; g++) { var half = S.buildings.FirstOrDefault(b => b.faction == 0 && !b.done && b.type == p[1]); if (half != null) { half.progress = 1; half.done = true; half.hp = Db.Building(half.type).hp; OnBuilt(half, Db.Building(half.type)); continue; } if (!Has(Db.Building(p[1]).tech)) Learn(Db.Building(p[1]).tech); Grow(p[1]); if (p[1] == "spaceport") Me.launched = S.firstLaunch = true; } break;
                case "unit": while (S.units.Count(u => u.faction == 0 && u.type == p[1]) < n) AddUnit(p[1], 0, WorldMap.Bases[0] + V2.FromHeading(S.units.Count) * 26); break;
                case "techs": Learn("steam"); Learn("engines"); foreach (var t in Db.techs.Where(t => !Has(t.id) && t.era == 1)) if (S.techs.Count < int.Parse(p[1])) Learn(t.id); S.research = ""; S.researchProgress = 0; break;
                case "age": while (S.roads.Count < S.age) S.roads.Add(Db.ages[S.roads.Count].roads[0].id); JumpToAge(int.Parse(p[1])); break;
                case "modules": { var col = S.systems[0].bodies[SDef(0).bodies.FindIndex(x => x.name == "Moon")].colony; if (col != null && !col.modules.Any(m => m.done)) { col.modules.RemoveAll(m => m.slot == 0); col.modules.Add(new Module { type = "drill", slot = 0, progress = 1, done = true }); } break; }
                case "gifts": S.factions[2].gifts++; Feel(2, 13, "Our gifts"); break;
                case "agents": { var a = S.agents.FirstOrDefault(); if (a == null) S.agents.Add(a = new Agent { id = S.nextId++, name = AgentNames[S.rng.Int(AgentNames.Length)] }); a.mission = ""; a.progress = 0; a.trained = true; break; }
                case "mission": Mark("mission"); break; case "missiondone": Mark("mission"); Mark("missiondone"); S.factions[1].insight = 0.5f; foreach (var a in S.agents) if (a.trained) { a.mission = ""; a.at = -1; a.progress = 0; } break;
                case "raidover": foreach (int id in S.tutIds) { var u = UnitById(id); if (u != null) { S.units.Remove(u); uById.Remove(id); } } break;
                case "ordered": S.yard.ordered = true; break;
                case "shipyard": S.yard.ordered = S.yard.done = true; S.yard.progress = 1; break;
                case "bargeordered": case "bargesent": case "seen": case "loads": case "field":
                {
                    var f = Barge(); if (f == null) { foreach (var q in S.yard.queue.Where(q => Stats(q.design).drill > 0).ToList()) S.yard.queue.Remove(q); f = NewFleet(0, 0, "Barge " + ++S.barges, "mine"); f.ships.Add(TutShip("Mining Barge", "barge", "mine")); }
                    if (p[0] == "bargeordered") break; int moon = SDef(0).bodies.FindIndex(x => x.name == "Moon"); if (p[0] == "field") { SendTo(f.id, SDef(0).bodies.FindIndex(x => x.field)); break; } if (f.leg == "") SendTo(f.id, moon); if (p[0] == "bargesent") break; Reveal(0, moon, f); if (p[0] == "seen") break; foreach (var x in SDef(0).bodies[moon].dig) Gain(Goods.Index(x.Key), 40 * x.Value); f.trips = Math.Max(f.trips, int.Parse(p[1])); break;
                }
                case "colonyready": if (ColonyShip() == null && ColonyCount(0) == 0) { var f = NewFleet(0, 0, "Colony Ship", "colony"); f.ships.Add(TutShip("Colony Ship", "pathfinder", "colony")); } break;
                case "colonies": { var b = S.systems[0].bodies[SDef(0).bodies.FindIndex(x => x.name == "Moon")]; if (b.colony == null) b.colony = new Colony { faction = 0, founded = (float)S.time }; b.known = true; var f = ColonyShip(); if (f != null) DropFleet(f); break; }
                case "explored": { var s = S.systems[SDef(0).links[0]]; s.visited = true; break; }
                case "charted": foreach (var s in S.systems) if (s.visited) { s.explored = true; s.eventDone = true; foreach (var w in s.bodies) w.known |= s.id != 0; } S.pendingEvent = ""; S.pendingEventSys = -1; break;
                case "fought": if (S.battle != null) AutoResolve(); break;
                case "door": case "teamout": case "teamback": if (R.stage < 2) R.stage = 2; if (R.stage < 3 && c != "door:2") { R.stage = 3; R.work = 1; if (R.teams.Count == 0) AddTeam(); Mark("door"); } if (S.pendingEvent == "door") S.pendingEvent = ""; if (p[0] == "teamback") { var s = S.systems[EntryOf(1)]; s.visited = s.explored = true; foreach (var w in s.bodies) w.known = true; Mark("galaxy1"); } break;
            }
            TutAdvance();
        }
        public void TutSkipPhase() { SkipPhase(); Events.RemoveAll(e => e.type == "warnAttack"); S.messages.RemoveAll(m => m.text == TutRaidText); }
        const string TutRaidText = "Volkar tanks are coming to our base.";
        void SkipPhase() { int p = S.tutPhase; for (int g = 0; g < 40 && S.tutPhase == p && !S.tutEnd; g++) TutSkip(); }

        /// <summary>The world stays; from now on it is a normal game in which everybody moves, and the great clock starts here.</summary>
        public void EndTutorial()
        {
            if (!S.tutorial) return; S.tutorial = false; S.tutEnd = false; S.threatShift += (float)S.time;
            for (int f = 1; f <= 2; f++) { S.factions[f].waveTimer = Diff.rivalFirstWave + (f == 2 ? 150 : 0); S.factions[f].budget += (float)S.time * 1.5f; }
            for (int i = 5; i <= 6; i++) S.factions[i].raidTimer = 260;
            while (Objective != null && Check(Objective.check)) S.objective++;
            Say("From here on the others move too. Good luck.", "goal");
        }
    }
}
