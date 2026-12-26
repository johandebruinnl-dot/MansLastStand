using System;
using System.Collections.Generic;
using System.Linq;

namespace MLS.Sim
{
    /// <summary>
    /// A scripted player of average skill: one or two decisions every few seconds, a sensible but not clever order.
    /// Used to measure the difficulty, to test the game from start to end, and to play the demo in the menu.
    /// </summary>
    public class Bot
    {
        readonly Game g; float next; readonly float pace; readonly Rng rng; public bool resolveBattles = true, greedy; public int skill;
        static readonly string[] Learn = { "steam", "masonry", "schooling", "engines", "post", "service", "metallurgy", "ballistics", "assembly", "urban", "medicine", "computing", "rocketry", "envoys", "economics", "codes", "orbital", "fission", "spacecraft", "ecology", "composites", "ion", "spacepower", "missiles", "deflector", "alloys", "warp", "sleepers", "asteroid", "orbitalcity", "xeno", "lasers", "masks", "fusion", "frigates", "refining", "railguns", "torch", "cruisers", "shield2", "starsteel", "domes", "thinking", "plasma", "aviation", "planetshield", "warp2", "battleships", "lattice", "blackroom", "ghosts", "antimatter", "lance" }, Stones = { "oldstone", "address", "walkers", "glasswork" }, Late = { "greatring", "worldshape", "quiet", "mirror", "prism", "longlife", "lightworks", "lastdoor", "heartwood", "council", "watchers" };
        public Bot(Game game, float pace = 5, int seed = 1) { g = game; this.pace = pace; rng = new Rng((uint)(seed * 991 + 5)); }

        public void Update()
        {
            if (g.Over) return; if (g.S.interlude) g.NextChapter(); if (g.S.pendingEvent != "") g.ChooseEvent(greedy && g.S.pendingEvent.StartsWith("demand") ? 2 : rng.Int(3)); if (g.S.battle != null) { if (resolveBattles) g.AutoResolve(); return; }
            if (g.S.time < next) return; next = (float)g.S.time + pace * rng.Range(0.7f, 1.4f); Ages(); Research(); Economy(); Army(); Space(); Bases(); Talk(); Spies(); Rings();
        }

        void Ages() { if (g.AgeReady && rng.Chance(0.4f)) { var r = g.Age.roads; g.Graduate(r[rng.Int(r.Count)].id); } int a = g.OpenRoad; if (a > 0) { var r = g.Db.ages[a - 1].roads; g.ChooseRoad(a, r[rng.Int(r.Count)].id); } }
        /// <summary>Bases on other worlds, and the city in orbit with its visitors.</summary>
        void Bases()
        {
            if (g.CityProblem() == "" && g.Me.metal > 1900) g.OrderCity(); if (g.CityUpgradeProblem() == "" && g.Me.metal > g.NextCity.metal * 1.6f && g.Me.credits > g.NextCity.credits * 1.6f) g.UpgradeCity();
            foreach (var v in g.S.city.visitors) for (int i = 0; i < v.offers.Count; i++) { var o = v.offers[i]; if (g.DealProblem(v.id, i) != "" || g.Me[o.give] < o.giveN * 2.2f || !rng.Chance(0.4f)) continue; g.Deal(v.id, i); return; }
            for (int s = 0; s < g.S.systems.Count; s++) for (int b = 0; b < g.S.systems[s].bodies.Count; b++)
            {
                var c = g.ColonyAt(s, b); if (c == null || g.FreeSlot(c) < 0) continue; string want = new[] { "drill", "lab", "hall", "greenhouse", "plant", "tower", "lab" }[Math.Min(6, c.modules.Count)]; if (g.ModuleProblem(s, b, want) != "") continue; var d = g.Db.Module(want); if (g.Me.metal < d.metal * 2.2f || g.Me.credits < d.credits * 1.8f || g.Me.parts < d.parts * 1.6f) continue; g.BuildModule(s, b, want); return;
            }
        }

        void Research()
        {
            if (g.S.research != "") return; if (g.S.age >= 6) foreach (var t in Stones) if (g.CanResearch(t)) { g.SetResearch(t); return; } if (g.S.age > 6) foreach (var t in Late) if (g.CanResearch(t)) { g.SetResearch(t); return; } foreach (var t in Learn) if (g.CanResearch(t)) { g.SetResearch(t); return; } foreach (var t in g.Db.techs) if (g.CanResearch(t.id)) { g.SetResearch(t.id); return; }
        }
        int Count(string type) => g.S.buildings.Count(b => b.faction == 0 && b.type == type);

        void Economy()
        {
            var s = g.S; float t = (float)s.time; float made = g.PowerMade(), used = g.PowerUsed(); foreach (var b in s.buildings) if (b.faction == 0 && !b.done) { float p = g.Db.Building(b.type).power; if (p > 0) made += p; else used -= p; }
            var want = new List<string>(); if (g.S.age == 1) { Town(want, made, used); goto build; } if (made < used + 16) want.Add(g.Has("fusion") && g.CanPay(g.Db.Building("power_fusion").Price) ? "power_fusion" : g.Has("fission") && g.Me.metal > 300 ? "power_fission" : "power_coal");
            void Want(string b, int n) { if (Count(b) < n && g.Has(g.Db.Building(b).tech)) want.Add(b); }
            Want("mine", 2); Want("quarry", 1); Want("lab", 1); Want("works", 1); Want("habitat", 2); Want("mine", 3); Want("lab", 2); Want("turret", 2); Want("factory", 1); Want("habitat", 4); Want("mine", 4); Want("lab", 3); Want("exchange", 1); Want("agency", 1); Want("turret", 4); Want("spaceport", 1);
            if (t > 900) { Want("mine", 6); Want("quarry", 2); Want("lab", 5); Want("habitat", 6); Want("sam", 2); Want("factory", 2); } if (t > 1700) { Want("lab", 7); Want("habitat", 9); Want("mine", 8); Want("factory", 4); Want("laser", 3); Want("shield", 1); } if (g.Has("glasswork") && g.Me.glass > 60) Want("spire", 2);
            if (t > 1500 && g.Me.parts < 500 && g.MetalRate > 4) Want("factory", 6); if (g.CreditRate < 4 && t > 900) Want("habitat", 14); if (t > 1500 && g.Me.metal > 1200) { Want("mine", 12); Want("lab", 10); }
            if (rng.Chance(0.5f)) { var up = s.buildings.Where(b => b.faction == 0 && g.UpgradeProblem(b.id) == "").OrderBy(b => b.level).FirstOrDefault(b => { var n = g.NextLevel(b); return g.Me.metal > n.metal * 1.6f && g.Me.credits > n.credits * 1.5f && g.Me.rock > n.rock * 1.3f && made > used + 25; }); if (up != null) { g.Upgrade(up.id); return; } }
            build: foreach (var w in want) { var d = g.Db.Building(w); if (g.BuildProblem(w) != "") { if (w == want[0] && !g.CanPay(d.Price)) return; continue; } if (Place(w)) return; }
        }

        /// <summary>The first minutes: windmills, two mines, a quarry, houses, a school.</summary>
        void Town(List<string> want, float made, float used)
        {
            void Want(string b, int n) { if (Count(b) < n && g.Has(g.Db.Building(b).tech)) want.Add(b); } Want("windmill", 1); Want("mine", 1); Want("quarry", 1); Want("cottage", 2); Want("school", 1); if (made < used) want.Add(g.Has("steam") ? "power_coal" : "windmill"); Want("mine", 2); Want("lab", 1); Want("cottage", 3); Want("works", 1);
        }

        bool Place(string type)
        {
            var d = g.Db.Building(type); var hq = g.S.buildings.FirstOrDefault(b => b.faction == 0 && b.type == "hq"); if (hq == null) return false;
            if (g.Ground(d) != null) { foreach (var q in g.Ground(d).OrderBy(q => V2.Dist(q, hq.pos))) if (V2.Dist(q, hq.pos) < 240 && g.PlacementProblem(type, q) == "") return g.Build(type, q) == ""; return false; }
            float toC = (new V2(0, 0) - hq.pos).Heading; bool guard = d.weapon != null;
            for (int k = 0; k < 120; k++)
            {
                float a = guard ? toC + rng.Range(-1.2f, 1.2f) : rng.Range(0, 6.28f), r = guard ? rng.Range(38, 72) : rng.Range(20, 30 + k * 0.5f); var p = Game.Snap(hq.pos + V2.FromHeading(a) * r, d.size);
                if (g.PlacementProblem(type, p) != "") continue; bool room = true; foreach (var b in g.S.buildings) if (V2.Dist(b.pos, p) < (g.Db.Building(b.type).size + d.size) * 2 + 4) { room = false; break; } if (room) return g.Build(type, p) == "";
            }
            return false;
        }

        void Army()
        {
            var works = g.S.buildings.FirstOrDefault(b => b.faction == 0 && b.done && b.type == "works"); if (works == null) return; var army = g.S.units.Where(u => u.faction == 0 && u.type != "scout").ToList(); float t = (float)g.S.time; int cap = (int)Math.Min(16, 3 + t / 150);
            if (army.Count + works.queue.Count < cap && works.queue.Count < 2) { string type = g.Has("composites") && rng.Chance(0.4f) ? "heavy" : g.Has("rocketry") && rng.Chance(0.3f) ? "launcher" : "tank"; if (g.Me.metal > g.Db.Unit(type).metal + 60) g.Train(works.id, type); }
            var scout = g.S.units.FirstOrDefault(u => u.faction == 0 && u.type == "scout"); if (scout != null && scout.order == Order.Idle && t < 1500) g.Command(new[] { scout.id }, Order.Move, new V2(rng.Range(-300, 300), rng.Range(-300, 300)));
            var foe = g.S.units.Where(u => u.faction != 0 && g.Hostile(u.faction, 0) && g.Visible(u.pos)).OrderBy(u => V2.Dist(u.pos, WorldMap.Bases[0])).FirstOrDefault();
            if (foe != null && V2.Dist(foe.pos, WorldMap.Bases[0]) < 170) { var idle = army.Where(u => u.order != Order.AttackMove).Select(u => u.id).ToList(); if (idle.Count > 0) g.Command(idle, Order.AttackMove, foe.pos); }
            else { var away = army.Where(u => u.order == Order.Idle && V2.Dist(u.pos, WorldMap.Bases[0]) > 95).Select(u => u.id).ToList(); if (away.Count > 0) g.Command(away, Order.Move, WorldMap.Bases[0] + (new V2(0, 0) - WorldMap.Bases[0]).Norm * 55); }
        }

        void Space()
        {
            if (!g.S.yard.ordered) { if (g.YardProblem() == "") g.OrderYard(); return; } if (!g.S.yard.done) return; if (g.ArmadaIn < 1400 && g.S.yard.platforms < 4 && g.PlatformProblem() == "") g.OrderPlatform(); if (g.S.yard.level < 3 && g.Me.metal > 1500 && g.Me.parts > 400) g.UpgradeYard();
            if (g.S.yard.queue.Count < 2 && !Saving())
            {
                bool Civil(string role) => g.S.fleets.Any(f => f.faction == 0 && f.role == role) || g.S.yard.queue.Any(q => g.DesignById(q.design).name.StartsWith(role == "colony" ? "Settler" : "Explorer")); int free = FreeWorlds().Count(); int barges = g.S.fleets.Count(f => f.faction == 0 && g.IsBarge(f)) + g.S.yard.queue.Count(q => g.Stats(q.design).drill > 0); int wantBarges = g.S.time < 1500 ? 1 : g.S.time < 2200 ? 2 : 3;
                string role2 = barges < wantBarges ? "mine" : g.Has("ecology") && g.Me.ice >= g.Db.Component("colony").ice && !Civil("colony") && free > 0 && g.ColonyCount(0) < 7 ? "colony" : g.Has("warp") && g.Me.helium >= g.Db.Component("warpdrive").helium && !Civil("explore") && (g.S.systems.Count(x => x.explored) < 22 || Unseen()) ? "explore" : "war";
                string hull = role2 == "mine" ? "barge" : role2 != "war" ? "pathfinder" : g.Hulls.Last(h => h.slots.Contains("weapon")).id;
                if (role2 == "war" && hull == "battleship" && g.ArmadaIn < 300) hull = "cruiser"; var fit = g.Fit(hull, role2); var d = g.SaveDesign((role2 == "colony" ? "Settler " : role2 == "explore" ? "Explorer " : role2 == "mine" ? "Digger " : g.Db.Hull(fit.hull).name + " ") + g.S.techs.Count, fit.hull, fit.parts, fit.skin); g.OrderShip(d.id);
            }
            foreach (var f in g.S.fleets.Where(x => x.faction == 0 && x.path.Count == 0).ToList())
            {
                if (g.IsBarge(f)) { if (f.leg == "" || f.leg == "home" && f.goal >= 0 && rng.Chance(0.3f)) { int to = BestDig(f); if (to >= 0 && to != f.goal) g.SendTo(f.id, to); } continue; }
                if (f.role == "colony" && f.colonize < 0) { var w = FreeWorlds().Where(x => x.sys == f.sys || g.OurTime(f.sys, x.sys) >= 0).OrderBy(x => x.sys == f.sys ? 0 : g.OurTime(f.sys, x.sys)).FirstOrDefault(x => x.sys == f.sys || g.FleetHasWarp(f)); if (w.name == null) continue; if (w.sys == f.sys) g.Settle(f.id, w.body); else g.MoveFleet(f.id, w.sys); }
                if (f.role == "explore" && g.S.systems[f.sys].explored) { var n = g.S.systems.Where(x => !x.explored && x.id != 13 && g.Known(x.id) && g.OurTime(f.sys, x.id) >= 0 && !(x.owner > 0 && g.AtWar(x.owner))).OrderBy(x => g.OurTime(f.sys, x.id) - (g.Has("oldstone") && g.R.signs.Any(q => q.sys == x.id && !q.found) ? 400 : 0)).FirstOrDefault(); if (n != null) g.MoveFleet(f.id, n.id); }
            }
        }
        /// <summary>The best place to dig for what we are short of. Somewhere nobody has been counts as a good guess.</summary>
        int BestDig(Fleet f)
        {
            int best = -1; float top = 0; var d = g.SDef(f.sys); float[] enough = { 9e9f, 9e9f, 0, 0, 400, 300, 300, 300, 200, 200 }, worth = { 0.1f, 0.1f, 0, 0, 1.0f, 1.1f, 1.3f, 2.2f, 3, 3 };
            for (int i = 0; i < d.bodies.Count; i++)
            {
                if (g.SendProblem(f, i) != "" || g.S.fleets.Any(x => x != f && x.faction == 0 && x.sys == f.sys && x.goal == i)) continue; float v = 0; if (!g.S.systems[f.sys].bodies[i].known) v = d.bodies[i].name == "Moon" ? 3 : d.bodies[i].field ? 1.2f : 0.3f;
                else { foreach (var x in d.bodies[i].dig) { int k = Goods.Index(x.Key); v += x.Value * worth[k] * (k < Goods.Ice ? 0.3f : M.Clamp(1.4f - g.Me[k] / enough[k], 0.1f, 1.4f)); } v *= g.Richness(f.sys, i); }
                v /= 30 + 2 * g.TripTime(f, -1, i); if (v > top) { top = v; best = i; }
            }
            return best;
        }
        /// <summary>Is there a star with a sign, or the way into another galaxy, where nobody has been?</summary>
        bool Unseen() => g.Has("oldstone") && g.R.signs.Take(4).Any(s => !s.found && !g.S.systems[s.sys].explored) || g.GreatRing && g.R.signs[4].found && !g.S.systems[g.EntryOf(2)].explored;
        bool Saving() { bool civil = (g.Has("ecology") && g.Me.ice >= 25 && !g.S.fleets.Any(f => f.faction == 0 && f.role == "colony") && g.ColonyCount(0) < 7 && FreeWorlds().Any()) || (g.Has("warp") && g.Me.helium >= 5 && !g.S.fleets.Any(f => f.faction == 0 && f.role == "explore")); return !civil && g.ArmadaIn > 1800 && g.S.fleets.Where(f => f.faction == 0).Sum(g.Strength) > 500; }
        IEnumerable<(int sys, int body, string name)> FreeWorlds()
        {
            foreach (var s in g.S.systems) { if (!s.explored || s.owner > 0) continue; var d = g.SDef(s.id); for (int i = 0; i < d.bodies.Count; i++) if (!d.bodies[i].uninhabitable && !d.bodies[i].home && s.bodies[i].known && s.bodies[i].colony == null) yield return (s.id, i, d.bodies[i].name); }
        }

        void Talk()
        {
            if (g.HasExchange && g.Me.credits < 700 && g.S.time > 1200) { if (g.Me.metal > 1800) g.Trade("metal", -600); if (g.Me.parts > 1500) g.Trade("parts", -300); if (g.Me.rock > 2500) g.Trade("rock", -800); }
            foreach (int f in g.Peoples.Where(d => g.Civil(d.id) && g.S.factions[d.id].met && !(greedy && g.GalOf(d.id) > 0)).Select(d => d.id).ToList()) { if (g.S.factions[f].war) { if (g.Me.credits > g.PeaceCost(f) * 1.5f && g.DiplomacyProblem(f, "peace") == "") g.Diplomacy(f, "peace"); continue; } if (g.S.factions[f].ask != null && g.AnswerProblem(f) == "" && (g.S.factions[f].ask.kind != "goods" || g.Me[g.S.factions[f].ask.good] > g.S.factions[f].ask.n * 2)) g.Answer(f); if (g.Me.credits > 1100) foreach (var a in new[] { "embassy", "learn" }) if (g.DiplomacyProblem(f, a) == "") g.Diplomacy(f, a); if (g.Me.science > 900 && g.DiplomacyProblem(f, "teach") == "") g.Diplomacy(f, "teach"); foreach (var a in new[] { "ally", "pact", "trade" }) if (g.DiplomacyProblem(f, a) == "") g.Diplomacy(f, a); if (g.Me.credits > 900 && g.DiplomacyProblem(f, "gift") == "" && g.S.factions[f].attitude < 66) g.Diplomacy(f, "gift"); }
            if (g.Has("xeno") && g.Me.credits > 1200 && g.DiplomacyProblem(5, "bribe") == "") g.Diplomacy(5, "bribe"); if (g.S.time > 600 && g.Me.credits > 700 && g.S.factions[2].attitude < 26 && g.DiplomacyProblem(2, "gift") == "") g.Diplomacy(2, "gift"); foreach (var a in new[] { "pact", "trade" }) if (g.DiplomacyProblem(2, a) == "") g.Diplomacy(2, a);
        }
        /// <summary>Behind the door: look first, carry later, and keep an eye on who is watching.</summary>
        void Rings()
        {
            var r = g.R; if (r.stage == 1) g.DigDoor(); if (!g.DoorAwake) return; float seen = Math.Max(r.notice[1], r.notice[2]); if (!greedy && !r.shut && seen > 88 && r.strikeBy < 0) g.ShutDoor(true); else if (r.shut && seen < 45 && r.strikeBy < 0) g.ShutDoor(false);
            if (g.NewTeamProblem() == "" && g.Me.credits > 700) g.NewTeam(); if (g.GreatProblem() == "" && g.Me.metal > 3600) g.OrderGreat(); if (g.LastProblem() == "" && g.PlayerStrengthAt(0) > g.StrikeStrength * 1.3f) g.OpenLast();
            foreach (var t in r.teams) if (t.leg == "" && t.rest <= 0) { var look = g.S.systems.Where(s => g.TeamProblem(t, s.id, false) == "" && r.teams.All(q => q.goal != s.id)).OrderBy(s => g.Gal(s.id) == 0 ? 9 : 0).Select(s => s.id).DefaultIfEmpty(-1).First(); if (look >= 0) { g.SendTeam(t.id, look, false); continue; } int want = g.Me.amber < g.Me.glass && g.S.systems.Any(s => s.explored && g.Gal(s.id) == 2) ? 2 : 1; if (g.Me.glass + g.Me.amber > 500 && !greedy) continue; int dig = g.S.systems.Where(s => g.Gal(s.id) == want && g.TeamProblem(t, s.id, true) == "").Select(s => s.id).DefaultIfEmpty(-1).First(); if (dig >= 0 && (greedy || r.notice[want] < 70)) { g.SendTeam(t.id, dig, true); g.CallAfter(t.id); } }
            if (g.Has("worldshape") && g.Me.amber > 45 && rng.Chance(0.3f)) for (int s = 0; s < g.S.systems.Count; s++) for (int b = 0; b < g.S.systems[s].bodies.Count; b++) if (g.BloomProblem(s, b) == "") { g.Bloom(s, b); return; }
        }
        /// <summary>One agent stays home, the others go where there is something to learn, or something to break.</summary>
        void Spies()
        {
            if (g.AgentProblem() == "" && g.Me.credits > g.AgentCost * 2.5f) g.TrainAgent(); foreach (var a in g.S.agents.ToList())
            {
                if (a.mission != "" || a.caught || !a.trained) continue; if (g.S.agents.Count > 1 && g.S.agents.All(x => x.mission != "counter")) { g.SendAgent(a.id, -1, "counter"); continue; }
                foreach (int f in new[] { 6, 5, 1 }.Concat(g.S.civs.Where(c => g.S.factions[c.id].war).Select(c => c.id))) { string m = g.S.factions[f].insight < 0.35f ? "watch" : f == 6 ? "sabotage" : !g.S.secrets.Contains(f) ? "steal" : "sabotage"; if (g.MissionProblem(a.id, f, m) == "") { g.SendAgent(a.id, f, m); break; } }
            }
        }
    }
}
