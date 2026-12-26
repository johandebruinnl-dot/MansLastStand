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

        void SetupGalaxy()
        {
            MakeSky(); MakeFar(); BuildSky();
            foreach (var f in Db.factions) if (f.kind == "alien") Draft(f.id);
            foreach (var f in Db.factions) if (f.kind == "alien") { var g = NewFleet(f.id, HomeOf(f.id), f.@short + " Home Guard", "garrison"); Grow(g, GuardStrength(f.id)); S.factions[f.id].raidTimer = 200; }
            SettleSky(); S.systems[0].explored = S.systems[0].visited = true;
        }
        Fleet NewFleet(int f, int sys, string name, string role) { var x = new Fleet { id = S.nextId++, faction = f, sys = sys, name = name, role = role }; S.fleets.Add(x); fById[x.id] = x; return x; }
        public float Strength(Fleet f) { float s = 0; foreach (var x in f.ships) s += Stats(x.design).strength * (float)Math.Sqrt(Math.Max(0.05f, x.hp)); return s; }
        public float PlayerStrengthAt(int sys) { float s = 0; foreach (var f in S.fleets) if (f.faction == 0 && f.sys == sys && f.path.Count == 0) s += Strength(f); if (sys == 0) s += S.yard.platforms * PlatformStats().strength; return s; }
        float GuardStrength(int f)
        {
            float t = (float)S.time; if (f >= FirstCiv) switch (LevelOf(f)) { case 1: return 0; case 2: return 420 + t * 0.16f; case 3: return 1300 + t * 0.42f; case 5: return 9000 + t; default: return 3600 + t * 0.7f; }
            switch (Db.factions[f].key) { case "ommi": return 500 + t * 0.15f; case "lumen": return 900 + t * 0.25f; case "drovane": return (350 + t * 0.16f) * Diff.raid; default: return (2200 + t * 0.95f) * Diff.armada; }
        }
        /// <summary>Adds ships until the fleet has the wanted strength. Bigger fleets get bigger ships.</summary>
        void Grow(Fleet g, float want, bool boss = false)
        {
            var def = Db.aliens[CultureOf(g.faction).id]; var ds = S.designs.Where(d => d.faction == g.faction).OrderBy(d => Db.Hull(d.hull).length).ToList();
            if (ds.Count == 0) return; if (boss) { var b = ds[ds.Count - 1]; g.ships.Add(new Ship { id = S.nextId++, design = b.id }); }
            for (int guard = 0; guard < 60; guard++)
            {
                float have = Strength(g), left = want - have; if (left < Stats(ds[0].id).strength * 0.6f) break; float sum = 0; var w = new float[ds.Count];
                for (int i = 0; i < ds.Count; i++) { float st = Stats(ds[i].id).strength; w[i] = st > left * 1.15f ? 0 : def.weights[Math.Max(0, def.designs.FindIndex(q => q.hull == ds[i].hull))] * (1 + st / 400f); sum += w[i]; }
                int pick = 0; if (sum > 0) { float r = S.rng.F() * sum; while (pick < ds.Count - 1 && r > w[pick]) r -= w[pick++]; } g.ships.Add(new Ship { id = S.nextId++, design = ds[pick].id });
            }
        }

        // ---------------------------------------------------------------- moving
        public bool FleetHasWarp(Fleet f) => f.ships.Count > 0 && f.ships.All(s => Stats(s.design).warp);
        public float LaneLength(int a, int b) { var p = SDef(a); var q = SDef(b); return (float)Math.Sqrt((p.x - q.x) * (p.x - q.x) + (p.y - q.y) * (p.y - q.y) + (p.z - q.z) * (p.z - q.z)); }
        public float LaneTime(int a, int b, int faction) => !Lane(a, b) ? 10 : LaneLength(a, b) / Db.balance.laneSpeed / (faction == 0 ? Mod("warpSpeed") : 1);
        /// <summary>Flying time without rings. Where no lane leads it is as good as forever.</summary>
        public float RouteTime(int a, int b, int faction = 0) { if (a != b && Gal(a) != Gal(b)) return 1e5f; float t = 0; int at = a; foreach (int n in Route(a, b)) { t += LaneTime(at, n, faction); at = n; } return t; }
        /// <summary>The time our own ships need, through the great ring where that is shorter. Below 0: no way there.</summary>
        public float OurTime(int a, int b) { if (a == b) return 0; var r = OurRoute(a, b); if (r.Count == 0) return -1; float t = 0; int at = a; foreach (int n in r) { t += LaneTime(at, n, 0); at = n; } return t; }
        public string MoveFleet(int id, int sys)
        {
            var f = FleetById(id); if (f == null || f.faction != 0) return "No fleet"; if (!FleetHasWarp(f)) return Has("warp") ? "Every ship in the fleet needs a Warp Drive" : "Research Warp Theory to leave the solar system"; if (f.sys != sys && OurRoute(f.path.Count > 0 ? f.path[0] : f.sys, sys).Count == 0 && (f.path.Count == 0 || f.path[0] != sys)) return !GreatRing ? "No lane leads there. It takes a Great Ring" : R.shut ? "The ring is shut" : "There is no way there that we know of";
            f.colonize = -1; f.goal = f.site = f.dock = -1; f.leg = ""; f.trip = f.work = 0; if (f.path.Count > 0) { int next = f.path[0]; f.path.Clear(); f.path.Add(next); if (next != sys) f.path.AddRange(OurRoute(next, sys)); }
            else { if (f.sys == sys) return ""; f.path = OurRoute(f.sys, sys); f.progress = 0; } if (f.role == "home") f.role = "war"; Emit("fleetOrder"); return "";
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
            float heal = Mod("heal") * (f.sys == 0 && S.yard.done ? 0.012f : S.systems[f.sys].bodies.Any(b => b.colony != null && b.colony.faction == 0) ? 0.005f : 0.0008f);
            foreach (var s in f.ships) if (s.hp < 1) s.hp = Math.Min(1, s.hp + heal * dt);
            var sys = S.systems[f.sys];
            if (!sys.explored)
            {
                bool scan = f.ships.Any(s => Stats(s.design).scan); sys.survey += dt / (scan ? 7 : 24);
                if (sys.survey >= 1)
                {
                    sys.explored = true; foreach (var w in sys.bodies) w.known = true; float gain = (110 + 14 * Math.Min(10, S.systems.Count(x => x.explored))) * (scan ? 2 : 1); Me.science += gain; Say($"{SDef(f.sys).name} is charted. (+{gain:0} science)", "discovery", "galaxy", f.sys); Emit("charted", default, default, f.sys); Mark("charted" + S.systems.Count(x => x.explored));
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

        // ---------------------------------------------------------------- arriving
        void Arrive(Fleet f)
        {
            var sys = S.systems[f.sys];
            if (f.faction == 0)
            {
                if (Gal(f.sys) > 0 && f.from >= 0 && Gal(f.from) != Gal(f.sys)) { Heed(Gal(f.sys), 6); Mark("galaxy" + Gal(f.sys)); } if (!sys.visited) { sys.visited = true; Emit("arrive", default, default, f.sys); }
                if (sys.owner > 2) Meet(sys.owner);
                var foes = S.fleets.Where(x => x.sys == f.sys && x.path.Count == 0 && x.faction > 0 && AtWar(x.faction) && x.ships.Count > 0).ToList(); if (foes.Count > 0) { StartBattle(f.sys, new List<Fleet> { f }, foes, true); f.path.Clear(); return; }
                if (f.path.Count == 0) Say(f.name + " arrives at " + SDef(f.sys).name + ".", "info", "galaxy", f.sys); return;
            }
            if (!AtWar(f.faction)) { if (f.role == "raid") SendHome(f); return; } bool armada = f.role == "armada";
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
                S.battlesWon++; float loot = Mod("salvage"), salvage = killed * 45 * loot; Me.metal += salvage; Gain(Goods.Exotics, killed * 1.5f * loot); if (foes.Any(x => x.role == "raid") || !b.playerAttacks) S.factions[enemy].warLost++; Me.science += killed * 12; Say($"Victory at {SDef(b.sys).name}. {killed} enemy ships destroyed, {lost} of ours lost. (+{salvage:0} metal, +{killed * 1.5f * loot:0} exotics)", "goal", "galaxy", b.sys); Mark("battleWon" + S.battlesWon);
                foreach (var f in foes.Where(x => x.ships.Count > 0).ToList()) if (f.role == "garrison") { } else SendHome(f);
                if (b.armada) S.wavesBeaten++; if (foes.Any(x => x.role == "strike")) StrikeLost(enemy);
                if (S.systems[b.sys].owner == enemy && !S.fleets.Any(x => x.faction == enemy && x.sys == b.sys && x.ships.Count > 0)) Liberate(b.sys, enemy);
            }
            else
            {
                Say($"We lost the battle at {SDef(b.sys).name}. {(lost == 1 ? "1 ship" : lost + " ships")} did not come home.", "alarm", "galaxy", b.sys);
                foreach (var f in mine.Where(x => x.ships.Count > 0).ToList()) { if (f.faction != 0) continue; if (b.sys != 0) { int back = f.from >= 0 && f.from != f.sys ? f.from : Route(f.sys, 0).FirstOrDefault(); f.path = new List<int> { back }; f.progress = 0; f.retreating = true; } }
                foreach (var f in foes.Where(x => x.ships.Count > 0).ToList()) if (f.path.Count == 0 && f.role != "garrison") { if (f.role == "armada" && b.sys == 0) Descend(f); else if (f.role == "strike") { StrikeWon(f.faction); DropFleet(f); } else if (f.role != "armada") Plunder(f); }
            }
            CheckVictory();
        }
        void SendHome(Fleet f) { f.path = Route(f.sys, HomeOf(f.faction)); f.progress = 0; f.role = "home"; if (f.path.Count == 0) DropFleet(f); }

        void Liberate(int sys, int f)
        {
            S.systems[sys].owner = 0; S.factions[f].alive = false; Mark("beat" + f); if (f != 6) Withdraw(f);
            if (f == 6 && S.chapter > 1) { Gain(Goods.Exotics, 400); Gain(Goods.Rare, 300); Me.science += 4000; foreach (var g in S.fleets.Where(x => x.faction == 6).ToList()) DropFleet(g); foreach (var d in Peoples) if (Civil(d.id) && S.factions[d.id].met) Feel(d.id, 20, "We switched on the light in the Maw"); Say("The Throne is silent. The Sarrakh will not come, not this year and not ever. (+400 exotics, +300 rare metals, +4000 science)", "goal", "galaxy", sys); Emit("goal"); return; }
            if (f == 6) { EndChapter( "The Throne is silent. The Sarrakh will not come, not this year and not ever. Humanity did not only stand. It walked up to the dark and switched on the light."); return; }
            Gain(Goods.Exotics, 80); Me.metal += 900; Me.science += 500; foreach (var g in S.fleets.Where(x => x.faction == f).ToList()) DropFleet(g); bool raiders = f == 5 || CultureOf(f).temper == "fierce"; foreach (var d in Peoples) if (Civil(d.id) && d.id != f && (S.factions[d.id].met || d.id < FirstCiv)) Feel(d.id, raiders ? 20 : -14, raiders ? "We ended the raids of the " + FDef(f).@short : "We broke the " + FDef(f).@short); if (S.secrets.All(x => x != f)) LearnSecret(f, "take");
            Say($"{SDef(sys).name} is ours. {(raiders ? "The raids are over, and the peaceful worlds noticed." : "The other peoples look at us differently now.")} (+80 exotics, +900 metal, +500 science)", "goal", "galaxy", sys); Emit("goal");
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
            Meet(f.faction); if (f.sys == 0) RaidEarth(f); SendHome(f);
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
            var d = SDef(i).bodies[j]; float l = ColonyScale(c.level) * (c.bloom >= 1 ? 1.5f : 1); for (int g = 0; g < Goods.Count; g++) if (d[g] != 0) flow[g] += d[g] * l * k * Focus(c.focus, Goods.Id[g]); science += d.science * l * k * Focus(c.focus, "science"); BaseIncome(i, j, c, k, flow, ref science);
        }
        public float ArmadaTime => Diff.armadaTime + S.threatShift; public float ArmadaIn => Math.Max(0, ArmadaTime - (float)S.time);
        void TickThreat(float dt)
        {
            if (S.tutorial) return;
            float t = (float)S.time; float left = ArmadaTime - t;
            if (!S.signal && (left < 1500 || Has("warp"))) { S.signal = true; Meet(6); Say("Deep space answers our signals. It is not a greeting. A Sarrakh armada is preparing to sail for Earth.", "alarm", "galaxy", 13); Emit("signal"); }
            if (!S.signal || !S.factions[6].alive || S.armadaWave >= 3) { if (S.armadaWave >= 3 && tick % 10 == 0) CheckVictory(); return; }
            float travel = RouteTime(13, 0, 6); float due = ArmadaTime + S.armadaWave * 110 - travel; if (t < due) return;
            var str = Db.balance.armadaWaves; var f = NewFleet(6, 13, $"Sarrakh Armada, wave {S.armadaWave + 1}", "armada"); Grow(f, str[S.armadaWave] * Diff.armada * (1 + Noise), S.armadaWave == 2 && S.difficulty != "Easy"); f.path = Route(13, 0); S.armadaWave++; S.armadaLaunched = true;
            Say(S.armadaWave == 1 ? "The Sarrakh armada has left the Maw. Bring every ship home." : $"Wave {S.armadaWave} of the armada is under way.", "alarm", "galaxy", 13); Emit("armada"); Mark("armada" + S.armadaWave);
            if (S.armadaWave == 1) foreach (int a in Peoples.Where(d => d.id > 2 && S.factions[d.id].ally && S.factions[d.id].alive).Select(d => d.id).ToList()) { var g = NewFleet(a, 0, FDef(a).name + " Relief Fleet", "ally"); Grow(g, (a == 3 ? 500 : a == 4 ? 800 : 250 * LevelOf(a)) * Mod("allies")); Say("The " + FDef(a).name + " keeps its word. Its ships are at Sol.", "goal", "system", 0); }
        }

        /// <summary>The defence in orbit failed: what is left of the wave lands on Earth.</summary>
        void Descend(Fleet f)
        {
            float str = Strength(f); int n = Math.Max(3, (int)Math.Round(str / Db.balance.landingDivisor)); var hq = S.buildings.FirstOrDefault(b => b.faction == 0 && b.type == "hq"); var home = hq?.pos ?? WorldMap.Bases[0]; float a0 = (new V2(0, 0) - home).Heading; var c = home + V2.FromHeading(a0 + S.rng.Range(-0.8f, 0.8f)) * 130;
            var kinds = new List<string>(); for (int left = n; left > 0;) { string k = kinds.Count % 3 == 2 ? "flyer" : kinds.Count % 6 == 4 && left > 2 ? "heavy" : "walker"; kinds.Add(k); left -= k == "heavy" ? 2 : 1; } n = kinds.Count; Soldiers(6, 6, c, kinds, home); foreach (int a in Peoples.Where(d => Civil(d.id) && S.factions[d.id].ally && S.factions[d.id].alive).Select(d => d.id).ToList()) { Soldiers(a, 0, home + V2.FromHeading(a0 + S.rng.Range(-0.6f, 0.6f)) * 34, LevelOf(a) > 2 ? new[] { "walker", "walker", "heavy" } : new[] { "walker", "walker" }, default); Say($"Soldiers of the {FDef(a).@short} land beside ours. They follow our orders.", "goal", "earth", -1, home); }
            S.landing = true; S.landed += n; DropFleet(f); Say($"The orbit is lost. {n} Sarrakh war machines are landing near our base!", "alarm", "earth", -1, c); Emit("alarm", c); Mark("landing" + S.landed);
        }
        void CheckVictory()
        {
            if (Over || S.chapter > 1 || S.armadaWave < 3 || S.battle != null) return; if (S.fleets.Any(f => f.role == "armada" && f.ships.Count > 0)) return;
            bool left = false; foreach (var u in S.units) if (u.faction == 6) { left = true; if (tick % 50 == 0 && u.order == Order.Idle && u.auto == 0) Send(u, Order.AttackMove, (S.buildings.FirstOrDefault(b => b.faction == 0)?.pos) ?? WorldMap.Bases[0], 0); }
            if (left) return;
            EndChapter(S.landing ? "They took the sky and could not take the ground. When the smoke cleared, the Command Center still had its lights on. Humanity stands." : "The last Sarrakh ship broke up over the Moon at dawn. People on every continent went outside to watch. Humanity stands.");
        }
    }
}
