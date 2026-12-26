using System;
using System.Collections.Generic;
using System.Linq;

namespace MLS.Sim
{
    public partial class Game
    {
        readonly Dictionary<int, Fleet> fById = new Dictionary<int, Fleet>();
        public Fleet FleetById(int id) => fById.TryGetValue(id, out var f) ? f : null;
        void RefreshFleets() { fById.Clear(); designById.Clear(); foreach (var f in S.fleets) fById[f.id] = f; }
        public SystemDef SDef(int id) => Db.galaxy[id];

        void SetupGalaxy()
        {
            foreach (var d in Db.galaxy) { var s = new SystemState { id = d.id, owner = d.owner, explored = d.id == 0, visited = d.id == 0, eventDone = string.IsNullOrEmpty(d.@event) }; foreach (var b in d.bodies) s.bodies.Add(new Body { known = b.home }); S.systems.Add(s); }
            foreach (var a in Db.aliens) { int f = Db.factions.First(x => x.key == a.Key).id; foreach (var d in a.Value.designs) S.designs.Add(new Design { id = S.nextId++, name = d.name, hull = d.hull, parts = d.parts.ToList(), faction = f }); }
            foreach (var f in Db.factions) if (f.kind == "alien") { var g = NewFleet(f.id, HomeOf(f.id), f.@short + " Home Guard", "garrison"); Grow(g, GuardStrength(f.id)); S.factions[f.id].raidTimer = 200; }
        }
        public int HomeOf(int f) { foreach (var s in Db.galaxy) if (s.owner == f) return s.id; return 0; }
        Fleet NewFleet(int f, int sys, string name, string role) { var x = new Fleet { id = S.nextId++, faction = f, sys = sys, name = name, role = role }; S.fleets.Add(x); fById[x.id] = x; return x; }
        public float Strength(Fleet f) { float s = 0; foreach (var x in f.ships) s += Stats(x.design).strength * (float)Math.Sqrt(Math.Max(0.05f, x.hp)); return s; }
        public float PlayerStrengthAt(int sys) { float s = 0; foreach (var f in S.fleets) if (f.faction == 0 && f.sys == sys && f.path.Count == 0) s += Strength(f); if (sys == 0) s += S.yard.platforms * PlatformStats().strength; return s; }
        float GuardStrength(int f)
        {
            float t = (float)S.time; switch (Db.factions[f].key) { case "ommi": return 500 + t * 0.15f; case "lumen": return 900 + t * 0.25f; case "drovane": return (350 + t * 0.16f) * Diff.raid; default: return (2200 + t * 0.95f) * Diff.armada; }
        }
        /// <summary>Adds ships until the fleet has the wanted strength. Bigger fleets get bigger ships.</summary>
        void Grow(Fleet g, float want, bool boss = false)
        {
            var def = Db.aliens[Db.factions[g.faction].key]; var ds = S.designs.Where(d => d.faction == g.faction).ToList();
            if (boss) { var b = ds[ds.Count - 1]; g.ships.Add(new Ship { id = S.nextId++, design = b.id }); }
            for (int guard = 0; guard < 60; guard++)
            {
                float have = Strength(g), left = want - have; if (left < Stats(ds[0].id).strength * 0.6f) break; float sum = 0; var w = new float[ds.Count];
                for (int i = 0; i < ds.Count; i++) { float st = Stats(ds[i].id).strength; w[i] = st > left * 1.15f ? 0 : def.weights[i] * (1 + st / 400f); sum += w[i]; }
                int pick = 0; if (sum > 0) { float r = S.rng.F() * sum; while (pick < ds.Count - 1 && r > w[pick]) r -= w[pick++]; } g.ships.Add(new Ship { id = S.nextId++, design = ds[pick].id });
            }
        }

        // ---------------------------------------------------------------- moving
        public bool FleetHasWarp(Fleet f) => f.ships.Count > 0 && f.ships.All(s => Stats(s.design).warp);
        public float LaneLength(int a, int b) { var p = SDef(a); var q = SDef(b); return (float)Math.Sqrt((p.x - q.x) * (p.x - q.x) + (p.y - q.y) * (p.y - q.y) + (p.z - q.z) * (p.z - q.z)); }
        public float LaneTime(int a, int b, int faction) => LaneLength(a, b) / Db.balance.laneSpeed / (faction == 0 ? Mod("warpSpeed") : 1);
        public List<int> Route(int a, int b)
        {
            var dist = new Dictionary<int, float> { [a] = 0 }; var prev = new Dictionary<int, int>(); var open = new List<int> { a };
            while (open.Count > 0)
            {
                int n = open.OrderBy(x => dist[x]).First(); open.Remove(n); if (n == b) break;
                foreach (int m in SDef(n).links) { float c = dist[n] + LaneLength(n, m); if (dist.TryGetValue(m, out var o) && o <= c) continue; dist[m] = c; prev[m] = n; if (!open.Contains(m)) open.Add(m); }
            }
            var path = new List<int>(); if (!prev.ContainsKey(b)) return path; for (int n = b; n != a; n = prev[n]) path.Insert(0, n); return path;
        }
        public float RouteTime(int a, int b, int faction = 0) { float t = 0; int at = a; foreach (int n in Route(a, b)) { t += LaneTime(at, n, faction); at = n; } return t; }
        public string MoveFleet(int id, int sys)
        {
            var f = FleetById(id); if (f == null || f.faction != 0) return "No fleet"; if (!FleetHasWarp(f)) return Has("warp") ? "Every ship in the fleet needs a Warp Drive" : "Research Warp Theory to leave the solar system";
            f.colonize = -1; f.goal = f.site = f.dock = -1; f.leg = ""; f.trip = f.work = 0; if (f.path.Count > 0) { int next = f.path[0]; f.path.Clear(); f.path.Add(next); if (next != sys) f.path.AddRange(Route(next, sys)); }
            else { if (f.sys == sys) return ""; f.path = Route(f.sys, sys); f.progress = 0; } if (f.role == "home") f.role = "war"; Emit("fleetOrder"); return "";
        }
        public string Settle(int id, int body)
        {
            var f = FleetById(id); if (f == null || f.path.Count > 0) return "The fleet is under way"; if (!f.ships.Any(s => Stats(s.design).colony)) return "This needs a ship with a Colony Module";
            var d = SDef(f.sys).bodies[body]; if (d.uninhabitable || d.home) return d.name + " can not be settled"; if (S.systems[f.sys].bodies[body].colony != null) return "There is a colony already"; if (!S.systems[f.sys].bodies[body].known) return "Nobody has been there yet. Send a barge or an explorer first"; int own = S.systems[f.sys].owner; if (own > 0) return "This system belongs to the " + FDef(own).name;
            f.colonize = body; f.goal = f.site = -1; f.leg = ""; f.work = 0; Emit("fleetOrder"); return "";
        }
        public void Merge(int into, int other)
        {
            var a = FleetById(into); var b = FleetById(other); if (a == null || b == null || a == b || a.sys != b.sys || a.path.Count > 0 || b.path.Count > 0 || a.faction != b.faction) return; if (IsBarge(a) != IsBarge(b)) return; a.load.Add(b.load); a.ships.AddRange(b.ships); DropFleet(b);
        }
        public Fleet Split(int id, List<int> ships)
        {
            var a = FleetById(id); if (a == null || a.path.Count > 0) return null; var take = a.ships.Where(s => ships.Contains(s.id)).ToList(); if (take.Count == 0 || take.Count == a.ships.Count) return null;
            var n = NewFleet(0, a.sys, "Task Force " + S.fleets.Count, "war"); n.ships = take; a.ships.RemoveAll(s => take.Contains(s)); return n;
        }
        void DropFleet(Fleet f) { S.fleets.Remove(f); fById.Remove(f.id); }

        void TickSpace(float dt)
        {
            TickYard(dt * Pace);
            for (int i = S.fleets.Count - 1; i >= 0; i--)
            {
                if (i >= S.fleets.Count) continue; var f = S.fleets[i]; if (f.ships.Count == 0) { DropFleet(f); continue; }
                if (f.path.Count > 0)
                {
                    f.progress += dt / LaneTime(f.sys, f.path[0], f.faction) * (f.faction == 0 ? Pace : 1); if (f.progress < 1) continue; f.from = f.sys; f.sys = f.path[0]; f.path.RemoveAt(0); f.progress = 0; f.retreating = false; Arrive(f); if (S.battle != null) return; continue;
                }
                if (f.faction == 0) Stationed(f, dt * Pace);
            }
            if (tick % 5 == 0) { TickColonies(0.5f); TickCity(0.5f * Pace); } TickThreat(dt);
        }

        void Stationed(Fleet f, float dt)
        {
            float heal = f.sys == 0 && S.yard.done ? 0.012f : S.systems[f.sys].bodies.Any(b => b.colony != null && b.colony.faction == 0) ? 0.005f : 0.0008f;
            foreach (var s in f.ships) if (s.hp < 1) s.hp = Math.Min(1, s.hp + heal * dt);
            var sys = S.systems[f.sys];
            if (!sys.explored)
            {
                bool scan = f.ships.Any(s => Stats(s.design).scan); sys.survey += dt / (scan ? 7 : 24);
                if (sys.survey >= 1)
                {
                    sys.explored = true; foreach (var w in sys.bodies) w.known = true; float gain = (110 + 14 * S.systems.Count(x => x.explored)) * (scan ? 2 : 1); Me.science += gain; Say($"{SDef(f.sys).name} is charted. (+{gain:0} science)", "discovery", "galaxy", f.sys); Emit("charted", default, default, f.sys); Mark("charted" + S.systems.Count(x => x.explored));
                    if (!sys.eventDone) { sys.eventDone = true; S.pendingEvent = SDef(f.sys).@event; S.pendingEventSys = f.sys; Emit("find"); }
                }
            }
            if (f.colonize < 0) TickFlight(f, dt * Pace);
            if (f.colonize >= 0)
            {
                f.work += dt / 12f; if (f.work < 1) return; var b = sys.bodies[f.colonize]; var ship = f.ships.FirstOrDefault(s => Stats(s.design).colony);
                if (b.colony == null && ship != null) { f.ships.Remove(ship); b.colony = new Colony { faction = 0, founded = (float)S.time }; if (sys.owner < 0) sys.owner = 0; Say("A colony lands on " + SDef(f.sys).bodies[f.colonize].name + ".", "discovery", "system", f.sys); Emit("colony", default, default, f.sys); Mark("colony" + ColonyCount(0)); }
                f.colonize = -1; f.work = 0;
            }
        }

        public void ChooseEvent(int index)
        {
            var e = Db.Event(S.pendingEvent); if (e == null) return; var c = e.choices[Math.Max(0, Math.Min(index, e.choices.Count - 1))]; Me.science += c.science; for (int g = 0; g < Goods.Count; g++) Gain(g, c[g]); S.threatShift -= c.threat;
            if (c.attitudeAll != 0) foreach (var f in Db.factions) if (f.key == "ommi" || f.key == "lumen") S.factions[f.id].attitude = M.Clamp(S.factions[f.id].attitude + c.attitudeAll, -100, 100);
            for (int i = 0; i < c.reveal; i++) { var s = S.systems.Where(x => !x.visited && x.id != 13).OrderBy(x => RouteTime(0, x.id)).FirstOrDefault(); if (s != null) s.visited = true; }
            S.pendingEvent = ""; S.pendingEventSys = -1; Say(c.result, "discovery", "galaxy");
        }

        // ---------------------------------------------------------------- arriving
        void Meet(int f) { var x = S.factions[f]; if (x.met) return; x.met = true; Say($"First contact: {FDef(f).name}. \"{FDef(f).greeting}\"", "contact", "diplomacy"); Emit("contact", default, default, f); Mark("met" + f); }
        public bool AtWar(int f) { if (f < 5) return false; return f == 6 || S.factions[f].peaceUntil < S.time; }

        void Arrive(Fleet f)
        {
            var sys = S.systems[f.sys];
            if (f.faction == 0)
            {
                if (!sys.visited) { sys.visited = true; Emit("arrive", default, default, f.sys); }
                if (sys.owner > 2) Meet(sys.owner);
                var foes = S.fleets.Where(x => x.sys == f.sys && x.path.Count == 0 && x.faction > 0 && AtWar(x.faction) && x.ships.Count > 0).ToList(); if (foes.Count > 0) { StartBattle(f.sys, new List<Fleet> { f }, foes, true); f.path.Clear(); return; }
                if (f.path.Count == 0) Say(f.name + " arrives at " + SDef(f.sys).name + ".", "info", "galaxy", f.sys); return;
            }
            if (!AtWar(f.faction)) return; bool armada = f.role == "armada";
            var mine = S.fleets.Where(x => x.sys == f.sys && x.path.Count == 0 && x.faction == 0 && x.ships.Any(s => Stats(s.design).Warship)).ToList();
            if (mine.Count > 0 || (f.sys == 0 && S.yard.platforms > 0)) { Meet(f.faction); StartBattle(f.sys, mine, new List<Fleet> { f }, false); return; }
            if (f.path.Count > 0) return; if (armada && f.sys == 0) { Descend(f); return; } Plunder(f);
        }

        void StartBattle(int sys, List<Fleet> mine, List<Fleet> foes, bool playerAttacks)
        {
            if (sys == 0 && !playerAttacks) foreach (var a in S.fleets) if (a.faction > 0 && !AtWar(a.faction) && a.sys == 0 && a.path.Count == 0) mine.Add(a);
            S.battle = new PendingBattle { sys = sys, playerAttacks = playerAttacks, enemy = foes[0].faction, armada = foes.Any(x => x.role == "armada"), wave = S.armadaWave };
            S.battle.attackers = (playerAttacks ? mine : foes).Select(x => x.id).ToList(); S.battle.defenders = (playerAttacks ? foes : mine).Select(x => x.id).ToList();
            Say($"Battle at {SDef(sys).name}: {FDef(S.battle.enemy).name}!", "alarm", "galaxy", sys); Emit("battle", default, default, sys);
        }
        public List<Fleet> BattleFleets(bool mine) { var b = S.battle; return (b.playerAttacks == mine ? b.attackers : b.defenders).Select(FleetById).Where(f => f != null).ToList(); }

        public BattleSim OpenBattle()
        {
            var b = S.battle; var sim = new BattleSim(Db, new Rng(S.rng.Next())) { };
            foreach (var f in BattleFleets(true)) foreach (var s in f.ships) sim.Add(0, f.faction, s.id, f.id, Stats(s.design), DesignById(s.design).name, s.hp);
            if (b.sys == 0 && !b.playerAttacks) for (int i = 0; i < S.yard.platforms; i++) sim.Add(0, 0, -1 - i, 0, PlatformStats(), "Orbital Platform", 1);
            foreach (var f in BattleFleets(false)) foreach (var s in f.ships) sim.Add(1, f.faction, s.id, f.id, Stats(s.design), DesignById(s.design).name, s.hp);
            sim.Begin(); return sim;
        }
        /// <summary>Fight it out with the same rules, without watching.</summary>
        public BattleSim AutoResolve() { var sim = OpenBattle(); while (!sim.Finished) sim.Step(0.1f); CloseBattle(sim); return sim; }

        public void CloseBattle(BattleSim sim)
        {
            var b = S.battle; if (b == null) return; bool won = sim.Winner == 0; int lost = 0, killed = 0;
            foreach (var s in sim.Ships)
            {
                if (s.shipId < 0) { if (s.dead) { S.yard.platforms = Math.Max(0, S.yard.platforms - 1); } continue; }
                var f = FleetById(s.fleetId); var ship = f?.ships.FirstOrDefault(x => x.id == s.shipId); if (ship == null) continue; if (s.dead) { f.ships.Remove(ship); if (s.side == 0) { if (s.faction == 0) lost++; } else killed++; } else ship.hp = M.Clamp(s.hp / s.st.hp, 0.05f, 1);
            }
            S.shipsLost += lost; S.kills += killed; S.battle = null; int enemy = b.enemy;
            var foes = (b.playerAttacks ? b.defenders : b.attackers).Select(FleetById).Where(x => x != null).ToList(); var mine = (b.playerAttacks ? b.attackers : b.defenders).Select(FleetById).Where(x => x != null).ToList();
            foreach (var f in foes.Concat(mine).ToList()) if (f.ships.Count == 0) DropFleet(f);
            if (won)
            {
                S.battlesWon++; float salvage = killed * 45; Me.metal += salvage; Gain(Goods.Exotics, killed * 1.5f); Me.science += killed * 12; Say($"Victory at {SDef(b.sys).name}. {killed} enemy ships destroyed, {lost} of ours lost. (+{salvage:0} metal, +{killed * 1.5f:0} exotics)", "goal", "galaxy", b.sys); Mark("battleWon" + S.battlesWon);
                foreach (var f in foes.Where(x => x.ships.Count > 0).ToList()) if (f.role == "garrison") { } else SendHome(f);
                if (b.armada) S.wavesBeaten++;
                if (S.systems[b.sys].owner == enemy && !S.fleets.Any(x => x.faction == enemy && x.sys == b.sys && x.ships.Count > 0)) Liberate(b.sys, enemy);
            }
            else
            {
                Say($"We lost the battle at {SDef(b.sys).name}. {(lost == 1 ? "1 ship" : lost + " ships")} did not come home.", "alarm", "galaxy", b.sys);
                foreach (var f in mine.Where(x => x.ships.Count > 0).ToList()) { if (f.faction != 0) continue; if (b.sys != 0) { int back = f.from >= 0 && f.from != f.sys ? f.from : Route(f.sys, 0).FirstOrDefault(); f.path = new List<int> { back }; f.progress = 0; f.retreating = true; } }
                foreach (var f in foes.Where(x => x.ships.Count > 0).ToList()) if (f.path.Count == 0 && f.role != "garrison") { if (f.role == "armada" && b.sys == 0) Descend(f); else if (f.role != "armada") Plunder(f); }
            }
            CheckVictory();
        }
        void SendHome(Fleet f) { f.path = Route(f.sys, HomeOf(f.faction)); f.progress = 0; f.role = "home"; if (f.path.Count == 0) DropFleet(f); }

        void Liberate(int sys, int f)
        {
            S.systems[sys].owner = 0; S.factions[f].alive = false; Mark("beat" + f);
            if (f == 6) { Finish("won", "The Throne is silent. The Sarrakh will not come, not this year and not ever. Humanity did not only stand. It walked up to the dark and switched on the light."); return; }
            Gain(Goods.Exotics, 80); Me.metal += 900; Me.science += 500; foreach (var g in S.fleets.Where(x => x.faction == f).ToList()) DropFleet(g); foreach (var d in Db.factions) if (d.key == "ommi" || d.key == "lumen") S.factions[d.id].attitude = Math.Min(100, S.factions[d.id].attitude + 20);
            Say($"{SDef(sys).name} is ours. The raids are over, and the peaceful worlds noticed. (+80 exotics, +900 metal, +500 science)", "goal", "galaxy", sys); Emit("goal");
        }

        void Plunder(Fleet f)
        {
            var sys = S.systems[f.sys]; var c = sys.bodies.Where(b => b.colony != null && b.colony.faction == 0).OrderByDescending(b => b.colony.level).FirstOrDefault();
            if (c != null)
            {
                string n = SDef(f.sys).bodies[sys.bodies.IndexOf(c)].name; float guard = M.Clamp01(ModuleSum(c.colony, d => d.guard)); if (guard > 0 && S.rng.Chance(0.5f)) { Say($"The shield of {n} held. The raiders shot at it for an hour and went home.", "goal", "system", f.sys); Meet(f.faction); SendHome(f); return; }
                float loot = Math.Min(Me.credits * 0.15f, 250) * (1 - guard); Me.credits -= loot; c.colony.level -= 1 - guard; if (guard > 0 && c.colony.level < 1) c.colony.level = 1;
                if (c.colony.level < 1) { if (c.colony.level < 0.2f) { c.colony = null; if (!sys.bodies.Any(b => b.colony != null) && sys.id != 0) sys.owner = -1; Say(n + " has been burned to the ground.", "alarm", "system", f.sys); } else { c.colony.level = 1; Say($"{n} was raided. ({loot:0} credits stolen)", "alarm", "system", f.sys); } }
                else Say($"{n} was raided and lost people. ({loot:0} credits stolen)", "alarm", "system", f.sys); Emit("alarm");
            }
            Meet(f.faction); SendHome(f);
        }

        // ---------------------------------------------------------------- colonies and treaties
        public int ColonyCount(int f) { int n = 0; foreach (var s in S.systems) foreach (var b in s.bodies) if (b.colony != null && b.colony.faction == f) n++; return n; }
        void TickColonies(float dt) { for (int i = 0; i < S.systems.Count; i++) for (int j = 0; j < S.systems[i].bodies.Count; j++) if (S.systems[i].bodies[j].colony != null) TickBase(i, j, S.systems[i].bodies[j].colony, dt); }
        public static float Focus(string focus, string good) { switch (focus) { case "mining": return good != "credits" && good != "science" ? 1.6f : 0.5f; case "research": return good == "science" ? 2.2f : 0.6f; case "trade": return good == "credits" ? 1.9f : 0.6f; } return 1; }
        public static float ColonyScale(float level) => 0.25f + 0.21f * level;
        void ColonyIncome(Cost flow, ref float science)
        {
            float k = Mod("colony"); for (int i = 0; i < S.systems.Count; i++) for (int j = 0; j < S.systems[i].bodies.Count; j++)
            {
                var c = S.systems[i].bodies[j].colony; if (c != null && c.faction == 0) OneColony(i, j, c, k, flow, ref science);
            }
        }
        void OneColony(int i, int j, Colony c, float k, Cost flow, ref float science)
        {
            var d = SDef(i).bodies[j]; float l = ColonyScale(c.level); for (int g = 0; g < Goods.Count; g++) if (d[g] != 0) flow[g] += d[g] * l * k * Focus(c.focus, Goods.Id[g]); science += d.science * l * k * Focus(c.focus, "science"); BaseIncome(i, j, c, k, flow, ref science);
        }
        void TreatyIncome(Cost flow, ref float science)
        {
            int n = ColonyCount(0); float k = Mod("trade"); if (S.factions[3].trade) { flow.credits += (2 + 0.5f * n) * k; flow.exotics += (0.12f + 0.02f * n) * k; } if (S.factions[4].trade) flow.credits += (1 + 0.3f * n) * k; if (S.factions[2].trade) flow.credits += 1.5f * k;
            if (S.factions[4].pact) science *= 1.20f; if (S.factions[2].pact) science *= 1.08f;
        }

        public string DiplomacyProblem(int f, string act)
        {
            var x = S.factions[f]; var kind = FDef(f).kind; if (!x.met) return "Unknown"; if (!x.alive) return "No longer exists"; if (kind == "alien" && !Has("xeno")) return "Research Xenolinguistics to talk with them";
            switch (act)
            {
                case "gift": return f == 6 ? "They do not want gifts. They want silence." : Me.credits < GiftCost(f) ? "Need more credits" : x.attitude >= 100 ? "They already adore you" : "";
                case "trade": return f == 5 || f == 6 || f == 1 ? "They do not trade" : x.trade ? "The route is open" : x.attitude < 20 ? "They need to like you more (20)" : "";
                case "pact": return f == 5 || f == 6 ? "Impossible" : x.pact ? "Signed" : f == 3 ? "They only trade" : x.attitude < (kind == "alien" ? 35 : 25) ? $"They need to like you more ({(kind == "alien" ? 35 : 25)})" : "";
                case "ally": return kind != "alien" || f >= 5 ? "Impossible" : x.ally ? "Allied" : x.attitude < 65 ? "They need to like you more (65)" : "";
                case "bribe": return f != 5 ? "Impossible" : x.peaceUntil > S.time ? "They keep the peace for now" : Me.credits < BribeCost ? $"Need {BribeCost:0} credits" : "";
            }
            return "";
        }
        public float GiftCost(int f) => 150 + 50 * S.factions[f].gifts; public float BribeCost => 400 + 150 * S.factions[5].gifts;
        public string Diplomacy(int f, string act)
        {
            string p = DiplomacyProblem(f, act); if (p != "") return p; var x = S.factions[f]; string n = FDef(f).name;
            switch (act)
            {
                case "gift": Me.credits -= GiftCost(f); x.gifts++; x.attitude = Math.Min(100, x.attitude + 13 * Mod("gift")); Say(n + " accepts the gift.", "contact", "diplomacy"); break;
                case "trade": x.trade = true; x.attitude += 4; Mark("trade" + f); Say("A trade route with the " + n + " is open.", "contact", "diplomacy"); break;
                case "pact": x.pact = true; x.attitude += 6; Mark("pact" + f); Say(FDef(f).kind == "rival" ? "Peace with the " + n + "." : "Our scholars now work with the " + n + ".", "contact", "diplomacy"); break;
                case "ally": x.ally = true; Mark("ally" + f); Say("The " + n + " will stand with Earth when the armada comes.", "contact", "diplomacy"); break;
                case "bribe": Me.credits -= BribeCost; x.gifts++; x.peaceUntil = (float)S.time + 720; Say("The " + n + " count the coins twice and smile. Peace, for a while.", "contact", "diplomacy"); break;
            }
            Emit("treaty"); return "";
        }

        // ---------------------------------------------------------------- the others
        void TickAliens(float dt)
        {
            if (S.tutorial) return;
            float t = (float)S.time, charm = Mod("charm") - 1; if (charm > 0) foreach (int f in new[] { 2, 3, 4 }) if (S.factions[f].met && S.factions[f].alive && S.factions[f].attitude < 60) S.factions[f].attitude += 0.012f * charm * dt;
            foreach (var d in Db.factions)
            {
                if (d.kind != "alien") continue; var x = S.factions[d.id]; if (!x.alive) continue; if (x.trade) x.attitude = Math.Min(100, x.attitude + 0.02f * dt); if (x.pact) x.attitude = Math.Min(100, x.attitude + 0.015f * dt);
                if (tick % 600 == 0) { var g = S.fleets.FirstOrDefault(f => f.faction == d.id && f.role == "garrison"); if (g != null) { foreach (var s in g.ships) s.hp = Math.Min(1, s.hp + 0.4f); Grow(g, GuardStrength(d.id)); } }
                if (d.id != 5 && d.id != 6) continue; bool active = d.id == 5 ? Has("warp") || t > 1900 : S.signal && t > 2300; if (!active || !AtWar(d.id)) continue; x.raidTimer -= dt; if (x.raidTimer > 0) continue;
                x.raidTimer = (d.id == 5 ? 260 : 330) * S.rng.Range(0.85f, 1.25f); if (ColonyCount(0) == 0) continue;
                var targets = S.systems.Where(s => s.bodies.Any(b => b.colony != null && b.colony.faction == 0)).OrderBy(s => RouteTime(HomeOf(d.id), s.id, d.id) + S.rng.Range(0, 50)).ToList(); if (targets.Count == 0) continue;
                x.waves++; float str = (d.id == 5 ? 110 + 55 * x.waves : 220 + 110 * x.waves) * Diff.raid; var raid = NewFleet(d.id, HomeOf(d.id), d.@short + " Raiders", "raid"); Grow(raid, str); raid.path = Route(raid.sys, targets[0].id);
                Say($"{d.name} raiders are on their way to {SDef(targets[0].id).name}.", "warn", "galaxy", targets[0].id); Emit("warnAttack");
            }
        }

        public float ArmadaTime => Diff.armadaTime + S.threatShift; public float ArmadaIn => Math.Max(0, ArmadaTime - (float)S.time);
        void TickThreat(float dt)
        {
            if (S.tutorial) return;
            float t = (float)S.time; float left = ArmadaTime - t;
            if (!S.signal && (left < 1500 || Has("warp"))) { S.signal = true; Meet(6); Say("Deep space answers our signals. It is not a greeting. A Sarrakh armada is preparing to sail for Earth.", "alarm", "galaxy", 13); Emit("signal"); }
            if (!S.signal || !S.factions[6].alive || S.armadaWave >= 3) { if (S.armadaWave >= 3 && tick % 10 == 0) CheckVictory(); return; }
            float travel = RouteTime(13, 0, 6); float due = ArmadaTime + S.armadaWave * 110 - travel; if (t < due) return;
            var str = Db.balance.armadaWaves; var f = NewFleet(6, 13, $"Sarrakh Armada, wave {S.armadaWave + 1}", "armada"); Grow(f, str[S.armadaWave] * Diff.armada, S.armadaWave == 2 && S.difficulty != "Easy"); f.path = Route(13, 0); S.armadaWave++; S.armadaLaunched = true;
            Say(S.armadaWave == 1 ? "The Sarrakh armada has left the Maw. Bring every ship home." : $"Wave {S.armadaWave} of the armada is under way.", "alarm", "galaxy", 13); Emit("armada"); Mark("armada" + S.armadaWave);
            if (S.armadaWave == 1) foreach (int a in new[] { 3, 4 }) if (S.factions[a].ally) { var g = NewFleet(a, 0, FDef(a).name + " Relief Fleet", "ally"); Grow(g, (a == 3 ? 500 : 800) * Mod("allies")); Say("The " + FDef(a).name + " keeps its word. Its ships are at Sol.", "goal", "system", 0); }
        }

        /// <summary>The defence in orbit failed: what is left of the wave lands on Earth.</summary>
        void Descend(Fleet f)
        {
            float str = Strength(f); int n = Math.Max(3, (int)Math.Round(str / Db.balance.landingDivisor)); var hq = S.buildings.FirstOrDefault(b => b.faction == 0 && b.type == "hq"); var home = hq?.pos ?? WorldMap.Bases[0]; float a0 = (new V2(0, 0) - home).Heading; var c = home + V2.FromHeading(a0 + S.rng.Range(-0.8f, 0.8f)) * 130;
            for (int i = 0; i < n; i++) { var u = AddUnit(i % 3 == 2 ? "skimmer" : "strider", 6, c + V2.FromHeading(i * 2.4f) * (5 + 3.2f * (float)Math.Sqrt(i) * 2)); Emit("landing", u.pos, default, u.id, 6); Send(u, Order.AttackMove, home, 0); }
            S.landing = true; S.landed += n; DropFleet(f); Say($"The orbit is lost. {n} Sarrakh war machines are landing near our base!", "alarm", "earth", -1, c); Emit("alarm", c); Mark("landing" + S.landed);
        }
        void CheckVictory()
        {
            if (Over || S.armadaWave < 3 || S.battle != null) return; if (S.fleets.Any(f => f.role == "armada" && f.ships.Count > 0)) return;
            bool left = false; foreach (var u in S.units) if (u.faction == 6) { left = true; if (tick % 50 == 0 && u.order == Order.Idle && u.auto == 0) Send(u, Order.AttackMove, (S.buildings.FirstOrDefault(b => b.faction == 0)?.pos) ?? WorldMap.Bases[0], 0); }
            if (left) return;
            Finish("won", S.landing ? "They took the sky and could not take the ground. When the smoke cleared, the Command Center still had its lights on. Humanity stands." : "The last Sarrakh ship broke up over the Moon at dawn. People on every continent went outside to watch. Humanity stands.");
        }
    }
}
