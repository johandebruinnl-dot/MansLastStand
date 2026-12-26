using System;
using System.Collections.Generic;
using System.Linq;

namespace MLS.Sim
{
    public partial class Game
    {
        public Pathfinder Paths; readonly Dictionary<int, Building> bById = new Dictionary<int, Building>(); readonly Dictionary<int, Unit> uById = new Dictionary<int, Unit>();
        public Building BuildingById(int id) => bById.TryGetValue(id, out var b) ? b : null;
        public Unit UnitById(int id) => uById.TryGetValue(id, out var u) ? u : null;

        void SetupEarth()
        {
            foreach (int f in new[] { 0, 1, 2 }) AddBuilding("hq", f, WorldMap.Bases[f], true);
            for (int f = 0; f <= 2; f++)
            {
                var c = WorldMap.Bases[f]; var dir = (new V2(0, 0) - c).Norm;
                AddUnit("scout", f, c + dir * 20); AddUnit("tank", f, c + dir * 20 + new V2(7, 0)); if (f > 0) AddUnit("tank", f, c + dir * 20 + new V2(-7, 0));
                S.factions[f].waveTimer = f == 0 ? 0 : Diff.rivalFirstWave + (f == 2 ? 150 : 0); S.factions[f].budget = f == 0 ? 0 : 260;
            }
        }

        void RebuildCaches()
        {
            Paths = new Pathfinder(Map); bById.Clear(); uById.Clear();
            foreach (var b in S.buildings) { bById[b.id] = b; Stamp(b, b.id); }
            foreach (var u in S.units) uById[u.id] = u;
            RefreshTech(); RefreshFleets();
        }
        void Stamp(Building b, int id)
        {
            var d = Db.Building(b.type); Footprint(b.pos, d.size, out int i0, out int j0);
            for (int j = j0; j < j0 + d.size; j++) for (int i = i0; i < i0 + d.size; i++) if (i >= 0 && j >= 0 && i < WorldMap.N && j < WorldMap.N) Paths.block[j * WorldMap.N + i] = id;
        }
        public static void Footprint(V2 p, int size, out int i0, out int j0)
        {
            i0 = (int)Math.Round((p.x + WorldMap.Half) / WorldMap.Cell - size * 0.5f); j0 = (int)Math.Round((p.y + WorldMap.Half) / WorldMap.Cell - size * 0.5f);
        }
        public static V2 Snap(V2 p, int size) { Footprint(p, size, out int i, out int j); return new V2(-WorldMap.Half + (i + size * 0.5f) * WorldMap.Cell, -WorldMap.Half + (j + size * 0.5f) * WorldMap.Cell); }

        // ---------------------------------------------------------------- building
        public string PlacementProblem(string type, V2 pos, int f = 0)
        {
            var d = Db.Building(type); pos = Snap(pos, d.size); Footprint(pos, d.size, out int i0, out int j0);
            if (Ground(d) != null && !Ground(d).Any(q => V2.Dist(q, pos) < 9)) return d.quarry ? "A quarry needs a rock deposit" : "Mines need a metal deposit";
            for (int j = j0; j < j0 + d.size; j++) for (int i = i0; i < i0 + d.size; i++)
            {
                if (!Map.Buildable(i, j)) return "The ground is too steep or too wet";
                if (Paths.block[j * WorldMap.N + i] != 0) return "Something stands here already";
            }
            if (Ground(d) == null) { foreach (var q in Map.deposits) if (Math.Abs(q.x - pos.x) < d.size * 2 + 5 && Math.Abs(q.y - pos.y) < d.size * 2 + 5) return "Keep the metal deposit free for a mine"; foreach (var q in Map.rocks) if (Math.Abs(q.x - pos.x) < d.size * 2 + 5 && Math.Abs(q.y - pos.y) < d.size * 2 + 5) return "Keep the rocks free for a quarry"; }
            if (f == 0 && !Explored(pos)) return "Explore this place first";
            float r = Db.balance.buildRadius * (Ground(d) != null ? 1.5f : 1);
            if (!S.buildings.Any(b => b.faction == f && b.done && V2.Dist(b.pos, pos) < r)) return "Too far from your base";
            if (S.buildings.Any(b => b.faction != f && Hostile(b.faction, f) && V2.Dist(b.pos, pos) < 60)) return "Too close to the enemy";
            return "";
        }
        /// <summary>The places this building has to stand on, or null when it can stand anywhere.</summary>
        public List<V2> Ground(BuildingDef d) => d.deposit ? Map.deposits : d.quarry ? Map.rocks : null;
        public string BuildProblem(string type)
        {
            var d = Db.Building(type); if (!Has(d.tech)) return "Research " + Db.Tech(d.tech).name + " first";
            if (d.unique && S.buildings.Any(b => b.faction == 0 && b.type == type)) return "You already have one";
            if (S.buildings.Count(b => b.faction == 0 && !b.done) >= Db.balance.buildSlots) return $"Your builders work on {Db.balance.buildSlots} sites already";
            return Missing(d.Price);
        }
        public string Build(string type, V2 pos)
        {
            var d = Db.Building(type);
            if (Ground(d) != null) { foreach (var q in Ground(d)) if (V2.Dist(q, pos) < 9) { pos = q; break; } }
            string p = BuildProblem(type); if (p == "") p = PlacementProblem(type, pos); if (p != "") return p;
            Pay(d.Price); var b = AddBuilding(type, 0, Snap(pos, d.size), false); Emit("place", b.pos, default, b.id, 0, type); return "";
        }
        Building AddBuilding(string type, int f, V2 pos, bool done)
        {
            var d = Db.Building(type); pos = Snap(pos, d.size);
            var b = new Building { id = S.nextId++, type = type, faction = f, pos = pos, done = done, progress = done ? 1 : 0, hp = done ? d.hp : d.hp * 0.15f };
            b.rally = pos + (new V2(0, 0) - pos).Norm * (d.size * 2 + 9); S.buildings.Add(b); bById[b.id] = b;
            if (Paths != null) { Stamp(b, b.id); foreach (var u in S.units) if (!Db.Unit(u.type).air && !Paths.Free(u.pos)) u.pos = Paths.Nearest(u.pos); }
            return b;
        }
        public void Sell(int id)
        {
            var b = BuildingById(id); if (b == null || b.faction != 0 || b.type == "hq") return; var d = Db.Building(b.type);
            Me.metal += d.metal * 0.5f; Me.credits += d.credits * 0.5f; Me.rock += d.rock * 0.5f; Emit("sell", b.pos); Remove(b);
        }

        // ---------------------------------------------------------------- the next level
        /// <summary>What this building can become, or null when it is as good as it gets.</summary>
        public LevelDef NextLevel(Building b) { var l = Db.Building(b.type).levels; return b.level - 1 < l.Count ? l[b.level - 1] : null; }
        public float LevelMult(Building b) => b.level <= 1 ? 1 : Db.Building(b.type).levels[Math.Min(b.level, Db.Building(b.type).levels.Count + 1) - 2].mult;
        float LevelPower(Building b) => b.level <= 1 ? 1 : Db.Building(b.type).levels[Math.Min(b.level, Db.Building(b.type).levels.Count + 1) - 2].power;
        public string LevelName(Building b) => b.type == "hq" && b.faction == 0 && S.age == 1 ? "Town Hall" : b.level <= 1 ? Db.Building(b.type).name : Db.Building(b.type).levels[Math.Min(b.level, Db.Building(b.type).levels.Count + 1) - 2].name;
        public string UpgradeProblem(int id)
        {
            var b = BuildingById(id); if (b == null || b.faction != 0 || !b.done) return "Not now"; var n = NextLevel(b); if (n == null) return "This is the highest level"; if (b.upgrade >= 0) return "The work is under way"; if (!Has(n.tech)) return "Research " + Db.Tech(n.tech).name + " first"; return Missing(n.Price);
        }
        public string Upgrade(int id) { string p = UpgradeProblem(id); if (p != "") return p; var b = BuildingById(id); Pay(NextLevel(b).Price); b.upgrade = 0; Emit("place", b.pos, default, b.id, 0, b.type); return ""; }
        void TickUpgrade(Building b, float dt)
        {
            var n = NextLevel(b); if (n == null) { b.upgrade = -1; return; } b.upgrade += dt / n.time; if (b.upgrade < 1) return; b.upgrade = -1; b.level++; b.hp = Db.Building(b.type).hp; Say($"{n.name} is ready. {n.desc}", "build", "earth", -1, b.pos); Emit("built", b.pos, default, b.id, 0, b.type); Mark("level" + b.level);
        }
        void Remove(Building b) { Stamp(b, 0); S.buildings.Remove(b); bById.Remove(b.id); }

        public string Train(int buildingId, string unit)
        {
            var b = BuildingById(buildingId); if (b == null || !b.done || b.faction != 0) return "No works"; var d = Db.Unit(unit);
            if (!Has(d.tech)) return "Research " + Db.Tech(d.tech).name + " first"; if (b.queue.Count >= 8) return "The queue is full";
            string m = Missing(d.Price); if (m != "") return m; Pay(d.Price); b.queue.Add(unit); return "";
        }
        public void CancelTrain(int buildingId, int index)
        {
            var b = BuildingById(buildingId); if (b == null || index >= b.queue.Count) return; var d = Db.Unit(b.queue[index]);
            Me.Add(d.Price); b.queue.RemoveAt(index); if (index == 0) b.work = 0;
        }
        Unit AddUnit(string type, int f, V2 pos)
        {
            var d = Db.Unit(type); if (Paths != null && !d.air) pos = Paths.Nearest(pos);
            var u = new Unit { id = S.nextId++, type = type, faction = f, pos = pos, hp = d.hp, post = pos, heading = (new V2(0, 0) - pos).Heading }; u.aim = u.heading;
            S.units.Add(u); uById[u.id] = u; return u;
        }

        // ---------------------------------------------------------------- economy
        public float PowerMade(int f = 0) { float s = 0; foreach (var b in S.buildings) if (b.faction == f && b.done) { float p = b.type == "hq" && f == 0 && S.age == 1 ? TownPower : Db.Building(b.type).power; if (p > 0) s += p; } return s; }
        /// <summary>What a town hall has on its roof, before there is a real Command Center.</summary>
        public const float TownPower = 14;
        public float PowerUsed(int f = 0) { float s = 0; foreach (var b in S.buildings) if (b.faction == f && b.done) { float p = Db.Building(b.type).power; if (p < 0) s -= p * LevelPower(b); } return s; }
        public float PowerFactor { get { float u = PowerUsed(); return u <= 0 ? 1 : M.Clamp(PowerMade() / u, 0.2f, 1); } }
        public float Population { get { float s = 0; foreach (var b in S.buildings) if (b.faction == 0) s += b.pop; foreach (var y in S.systems) foreach (var o in y.bodies) if (o.colony != null && o.colony.faction == 0) s += o.colony.level * (o.colony.bloom >= 1 ? 70 : 40) + ModuleSum(o.colony, d => d.pop); if (S.city.done) s += S.city.pop; return s; } }
        public float Upkeep;
        float UpkeepNow() { float s = 0; foreach (var f in S.fleets) if (f.faction == 0) s += Strength(f) * Db.balance.fleetUpkeep; s += S.yard.platforms * 1.5f; foreach (var u in S.units) if (u.faction == 0) s += Db.balance.unitUpkeep; return s; }
        public float ScienceRate; /// <summary>What comes in each second, without the loads of the barges.</summary>
        public Cost Flow = new Cost(); public float MetalRate => Flow.metal; public float CreditRate => Flow.credits; public float PartsRate => Flow.parts;

        void TickEconomy(float dt)
        {
            float pf = PowerFactor, science = 0, want = 0, use = 0; var bal = Db.balance; float inc = Diff.playerIncome; var flow = new Cost();
            foreach (var b in S.buildings)
            {
                if (b.faction != 0 || !b.done) continue; var d = Db.Building(b.type);
                if (d.pop > 0) { float cap = d.pop * Mod("pop"); b.pop = Math.Min(cap, b.pop + bal.popGrowth * Mod("growth") * dt * (0.3f + b.pop / cap)); flow.credits += b.pop * bal.creditsPerPop; science += b.pop * bal.sciencePerPop; }
                float p = d.power < 0 ? pf : 1;
                float lv = LevelMult(b); p *= lv; flow.metal += d.metalRate * p * (d.deposit ? Mod("mine") : 1); flow.rock += d.rockRate * p * Mod("mine") * Mod("quarry"); flow.credits += d.creditsRate * p; science += d.scienceRate * p;
                if (d.partsRate > 0) { want += d.partsRate * p; use += d.metalUse * p; }
            }
            want *= Mod("parts"); if (S.city.done) { flow.credits += S.city.pop * 0.045f; science += S.city.pop * 0.011f; }
            ColonyIncome(flow, ref science); TreatyIncome(flow, ref science);
            flow.metal *= inc; flow.rock *= inc; flow.credits *= Mod("credits") * inc; science *= Mod("science"); var m = Me; Upkeep = UpkeepNow(); flow.credits -= Upkeep;
            float canRun = use <= 0 ? 0 : M.Clamp01((m.metal + flow.metal * dt - 60) / (use * dt)); // plants leave a small reserve of metal
            ScienceRate = science; flow.parts = want * canRun; flow.metal -= use * canRun; Flow = flow; for (int g = 0; g < Goods.Count; g++) if (flow[g] != 0) Gain(g, flow[g] * dt);
        }

        // ---------------------------------------------------------------- the ground war
        public bool Hostile(int a, int b)
        {
            if (a == b) return false; if (a == 0 || b == 0) { int o = a == 0 ? b : a; if (o >= 3) return true; return !S.factions[o].pact; }
            if (a >= 3 || b >= 3) return true; return true;
        }
        float dmgIn(int f) => f == 0 ? 2 - Mod("groundArmour") : 1; float dmgOut(int f) => f == 0 ? Mod("groundDmg") : 1;

        void TickEarth()
        {
            const float dt = Dt; float now = (float)S.time; float pf = PowerFactor; bool shield = S.buildings.Any(b => b.faction == 0 && b.done && b.type == "shield");
            for (int i = S.buildings.Count - 1; i >= 0; i--)
            {
                var b = S.buildings[i]; var d = Db.Building(b.type);
                if (!b.done)
                {
                    float step = dt / Math.Max(1, d.time) * (b.faction == 0 ? (0.4f + 0.6f * pf) * Pace * Mod("buildSpeed") : 1); b.progress += step; b.hp = Math.Min(d.hp, b.hp + d.hp * 0.85f * step);
                    if (b.progress >= 1) { b.progress = 1; b.done = true; OnBuilt(b, d); }
                    continue;
                }
                if (b.upgrade >= 0) TickUpgrade(b, dt * (0.4f + 0.6f * pf) * Pace * Mod("buildSpeed"));
                if (b.hp < d.hp && now - b.lastHit > 12) b.hp = Math.Min(d.hp, b.hp + d.hp * 0.006f * dt * 2);
                if (b.queue.Count > 0)
                {
                    var ud = Db.Unit(b.queue[0]); b.work += dt / ud.time * (b.faction == 0 ? pf * Mod("unitSpeed") * Pace : 1);
                    if (b.work >= 1) { b.work = 0; b.queue.RemoveAt(0); var u = AddUnit(ud.id, b.faction, b.pos + (b.rally - b.pos).Norm * (d.size * 2 + 3)); Send(u, Order.Move, b.rally, 0); if (b.faction == 0) Emit("unitReady", u.pos, default, u.id, 0, ud.id); }
                }
                if (d.weapon != null)
                {
                    b.cooldown -= dt * (b.faction == 0 && d.power < 0 ? pf : 1);
                    if ((tick + b.id) % 4 == 0 || b.target == 0) b.target = Acquire(b.pos, b.faction, d.weapon.range, d.weapon, false);
                    var t = UnitById(b.target);
                    if (t != null) { b.heading = M.Turn(b.heading, (t.pos - b.pos).Heading, 4 * dt); if (b.cooldown <= 0 && V2.Dist(t.pos, b.pos) <= d.weapon.range + 3 && M.AngleDiff(b.heading, (t.pos - b.pos).Heading) < 0.25f) { b.cooldown = d.weapon.cooldown; Fire(b.pos, t.id, t.pos, false, d.weapon, b.faction, b.id, 1); } }
                }
            }
            for (int i = S.units.Count - 1; i >= 0; i--) if (i < S.units.Count) TickUnit(S.units[i], dt, now);
            Separate();
            for (int i = S.shots.Count - 1; i >= 0; i--)
            {
                var s = S.shots[i]; s.eta -= dt; if (s.eta > 0) continue; S.shots.RemoveAt(i); Land(s, shield);
            }
        }

        void OnBuilt(Building b, BuildingDef d)
        {
            if (b.faction != 0) return; Say(d.name + " is ready.", "build", "earth", -1, b.pos); Emit("built", b.pos, default, b.id, 0, b.type); Mark("built:" + b.type);
            if (b.type == "habitat") b.pop = 25; if (b.type == "cottage") b.pop = 14;
            if (b.type != "spaceport") return;
            Me.launched = true;
            if (!S.firstLaunch) { S.firstLaunch = true; Me.credits += 500; Me.science += 250; Say("First in space! The whole Earth watched. (+500 credits, +250 science)", "era", "earth", -1, b.pos); Emit("launch", b.pos); }
            else { Say("Our first rocket is away.", "era", "earth", -1, b.pos); Emit("launch", b.pos); }
        }

        int Acquire(V2 p, int f, float range, WeaponDef w, bool buildings)
        {
            float best = range * range; int id = 0;
            foreach (var u in S.units)
            {
                if (!Hostile(u.faction, f)) continue; float d = (u.pos - p).Sq; if (d > best) continue;
                if (f == 0 && !Visible(u.pos)) continue; best = d; id = u.id;
            }
            if (id != 0 || !buildings) return id;
            foreach (var b in S.buildings)
            {
                if (!Hostile(b.faction, f)) continue; float r = Db.Building(b.type).size * 2; float d = V2.Dist(b.pos, p) - r; if (d < 0) d = 0; if (d * d > best) continue; best = d * d; id = b.id;
            }
            return id;
        }

        public void Command(IEnumerable<int> ids, Order order, V2 goal, int target = 0)
        {
            var list = ids.Select(UnitById).Where(u => u != null && u.faction == 0).ToList(); if (list.Count == 0) return;
            CommandUnits(list, order, goal, target); Emit("order", goal, default, target, 0, order.ToString());
        }
        void CommandUnits(List<Unit> list, Order order, V2 goal, int target)
        {
            int n = list.Count, w = (int)Math.Ceiling(Math.Sqrt(n)); var c = new V2(0, 0); foreach (var u in list) c += u.pos; c = c * (1f / Math.Max(1, n));
            var f = (goal - c).Norm; var r = new V2(f.y, -f.x); int k = 0;
            foreach (var u in list.OrderBy(u => Db.Unit(u.type).weapon.range))
            {
                int row = k / w, col = k % w; k++; var g = order == Order.Attack ? goal : goal + r * ((col - (w - 1) * 0.5f) * 7.5f) - f * (row * 7.5f);
                Send(u, order, g, target);
            }
        }
        void Send(Unit u, Order o, V2 g, int target)
        {
            u.order = o; u.target = target; u.auto = 0; u.stuck = 0; u.repath = 0; bool air = Db.Unit(u.type).air;
            if (!air && Paths != null && o != Order.Hold) g = Paths.Nearest(g); u.goal = g; u.post = g; u.path = null;
            if (o == Order.Hold || o == Order.Idle) u.post = u.pos;
        }

        void TickUnit(Unit u, float dt, float now)
        {
            var d = Db.Unit(u.type); var w = d.weapon; u.cooldown -= dt; V2? go = null; int tid = 0;
            if (u.order == Order.Attack && u.target != 0) { if (BuildingById(u.target) != null || UnitById(u.target) != null) tid = u.target; else { u.order = Order.Idle; u.target = 0; u.post = u.pos; } }
            if (tid == 0 && u.order != Order.Move)
            {
                if ((tick + u.id) % 5 == 0) u.auto = Acquire(u.pos, u.faction, Math.Max(w.range, u.order == Order.Hold ? 0 : w.range * 1.25f), w, true);
                tid = u.auto;
            }
            else if (tid == 0 && (tick + u.id) % 5 == 0) u.auto = Acquire(u.pos, u.faction, w.range, w, false); // fires on the move
            int shootAt = tid != 0 ? tid : u.auto;
            if (Where(shootAt, out var tp, out float tr, out bool tb))
            {
                float dist = V2.Dist(tp, u.pos) - tr; float want = (tp - u.pos).Heading; u.aim = M.Turn(u.aim, want, 3.2f * dt);
                if (dist <= w.range) { if (u.cooldown <= 0 && M.AngleDiff(u.aim, want) < 0.2f) { u.cooldown = w.cooldown * S.rng.Range(0.92f, 1.08f); Fire(u.pos, shootAt, tp, tb, w, u.faction, u.id, dmgOut(u.faction)); } }
                if (tid != 0 && dist > w.range * 0.94f && u.order != Order.Hold) { bool leash = u.order == Order.Idle && V2.Dist(tp, u.post) > w.range + 45; if (!leash) go = tp; }
            }
            else { u.auto = 0; u.aim = M.Turn(u.aim, u.heading, 1.5f * dt); }
            if (go == null && tid == 0 && (u.order == Order.Move || u.order == Order.AttackMove)) go = u.goal;
            if (go == null && u.order == Order.Idle && tid == 0 && V2.Dist(u.pos, u.post) > 9) go = u.post;
            if (go == null && u.order == Order.Move) go = u.goal;

            if (go == null) { u.speed = Math.Max(0, u.speed - d.speed * 2.5f * dt); u.path = null; }
            else Drive(u, d, go.Value, dt, tid != 0);
            if (u.hp < d.hp && now - u.lastHit > 4) foreach (var b in S.buildings) if (b.faction == u.faction && b.done && b.type == "works" && V2.Dist(b.pos, u.pos) < 30) { u.hp = Math.Min(d.hp, u.hp + d.hp * 0.035f * dt); break; }
        }

        void Drive(Unit u, UnitDef d, V2 goal, float dt, bool chase)
        {
            V2 next = goal; u.repath -= dt;
            if (!d.air)
            {
                bool lost = u.path == null || u.step >= u.path.Count; bool moved = !lost && chase && V2.Dist(u.path[u.path.Count - 1], goal) > 14;
                if ((lost || moved) && u.repath <= 0) { u.path = Paths.Find(u.pos, goal); u.step = 0; u.repath = 0.8f + (u.id % 7) * 0.08f; }
                if (u.path != null && u.step < u.path.Count) { next = u.path[u.step]; float near = u.step == u.path.Count - 1 ? 2.2f : 4.5f; if (V2.Dist(u.pos, next) < near) { u.step++; if (u.step < u.path.Count) next = u.path[u.step]; } }
            }
            float left = V2.Dist(u.pos, goal);
            if (!chase && (left < 3 || (!d.air && u.path != null && u.step >= u.path.Count && left < 12) || u.stuck > 3.5f)) { if (u.order == Order.Move || u.order == Order.AttackMove) { u.order = Order.Idle; u.post = u.pos; } u.stuck = 0; u.path = null; u.speed *= 0.5f; return; }
            var dir = next - u.pos; float want = dir.Heading, turn = (d.air ? 2.6f : 2.2f) * dt; u.heading = M.Turn(u.heading, want, turn);
            float off = M.AngleDiff(u.heading, want); float target = d.speed * (off > 1.2f ? 0.12f : off > 0.5f ? 0.5f : 1) * (left < 9 && !chase ? 0.55f : 1);
            u.speed += M.Clamp(target - u.speed, -d.speed * 3 * dt, d.speed * 1.4f * dt);
            var move = V2.FromHeading(u.heading) * (u.speed * dt); var np = u.pos + move;
            if (d.air) { np.x = M.Clamp(np.x, -392, 392); np.y = M.Clamp(np.y, -392, 392); u.pos = np; }
            else if (Paths.Free(np)) { u.pos = np; if (u.speed < d.speed * 0.15f) u.stuck += dt; else u.stuck = Math.Max(0, u.stuck - dt); }
            else
            {
                var sx = new V2(np.x, u.pos.y); var sy = new V2(u.pos.x, np.y);
                if (Paths.Free(sx)) u.pos = sx; else if (Paths.Free(sy)) u.pos = sy; else if (!Paths.Free(u.pos)) u.pos = Paths.Nearest(u.pos);
                u.stuck += dt; if (u.stuck > 1 && u.repath <= 0) u.path = null;
            }
        }

        bool Where(int id, out V2 p, out float r, out bool building)
        {
            building = false; r = 0; p = default; if (id == 0) return false; var u = UnitById(id); if (u != null) { p = u.pos; return true; }
            var b = BuildingById(id); if (b == null) return false; p = b.pos; r = Db.Building(b.type).size * 1.7f; building = true; return true;
        }

        readonly Dictionary<int, List<Unit>> grid = new Dictionary<int, List<Unit>>();
        void Separate()
        {
            foreach (var l in grid.Values) l.Clear();
            foreach (var u in S.units) { int k = ((int)(u.pos.x + 400) / 9) * 1000 + (int)(u.pos.y + 400) / 9; if (!grid.TryGetValue(k, out var l)) grid[k] = l = new List<Unit>(); l.Add(u); }
            foreach (var a in S.units)
            {
                var da = Db.Unit(a.type); int gx = (int)(a.pos.x + 400) / 9, gy = (int)(a.pos.y + 400) / 9; var push = new V2(0, 0);
                for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++)
                {
                    if (!grid.TryGetValue((gx + i) * 1000 + gy + j, out var l)) continue;
                    foreach (var b in l)
                    {
                        if (b == a) continue; var db = Db.Unit(b.type); if (db.air != da.air) continue; var v = a.pos - b.pos; float need = da.radius + db.radius + 0.8f, d = v.Len; if (d >= need) continue;
                        if (d < 0.05f) v = V2.FromHeading(a.id * 1.7f); push += v.Norm * ((need - d) * 0.35f * (b.speed < 0.5f && a.speed > 1 ? 1.2f : 1));
                    }
                }
                if (push.Sq < 1e-6f) continue; var np = a.pos + push; if (da.air || Paths.Free(np)) a.pos = np;
            }
        }

        void Fire(V2 from, int target, V2 to, bool building, WeaponDef w, int f, int shooter, float mul)
        {
            float eta = w.speed <= 0 ? 0.05f : V2.Dist(from, to) / w.speed;
            S.shots.Add(new Shot { target = target, from = from, to = to, eta = eta, dmg = w.dmg * mul, splash = w.splash, kind = w.kind, faction = f, antiAir = w.antiAir, atBuilding = building });
            Emit("fire", from, to, shooter, f, w.kind, eta);
        }

        void Land(Shot s, bool shield)
        {
            var at = s.to; var tu = UnitById(s.target); var tb = BuildingById(s.target); if (tu != null) at = tu.pos;
            Emit("hit", at, s.from, s.target, s.faction, s.kind, s.splash);
            if (tu != null) Hurt(tu, s, 1); else if (tb != null) Hurt(tb, s, shield);
            if (s.splash <= 0) return;
            for (int i = S.units.Count - 1; i >= 0; i--) { var u = S.units[i]; if (u.id == s.target || !Hostile(u.faction, s.faction)) continue; float d = V2.Dist(u.pos, at); if (d < s.splash) Hurt(u, s, 0.55f * (1 - d / s.splash * 0.6f)); }
        }
        void Hurt(Unit u, Shot s, float part)
        {
            var d = Db.Unit(u.type); float dmg = s.dmg * part * Db.balance.vs[s.kind][d.armour] * dmgIn(u.faction) * (d.air ? s.antiAir : 1);
            u.hp -= dmg; u.lastHit = (float)S.time; if (u.faction == 0) Alarm(u.pos, false);
            if (u.faction > 0 && u.faction < 3 && s.faction == 0) Provoke(u.faction, 0.4f);
            if (u.hp > 0) return; S.units.Remove(u); uById.Remove(u.id); Emit("unitDead", u.pos, default, u.id, u.faction, u.type); if (s.faction == 0) S.kills++;
        }
        void Hurt(Building b, Shot s, bool shield)
        {
            var d = Db.Building(b.type); float dmg = s.dmg * Db.balance.vs[s.kind]["building"] * (shield && b.faction == 0 ? 0.5f : 1) * (b.faction == 0 ? Math.Max(0.2f, 2 - Mod("walls")) : 1); b.hp -= dmg; b.lastHit = (float)S.time; if (b.faction == 0) Alarm(b.pos, true);
            if (b.faction > 0 && b.faction < 3 && s.faction == 0) Provoke(b.faction, 0.6f);
            if (b.hp > 0) return; Remove(b); Emit("buildingDead", b.pos, default, b.id, b.faction, b.type, d.size);
            if (b.faction == 0) { Say(d.name + " was destroyed!", "alarm", "earth", -1, b.pos); if (b.type == "hq") Finish("lost", "Our capital has fallen. There is no one left to give the next order."); return; }
            if (b.type == "hq") Conquer(b.faction, s.faction);
        }
        void Provoke(int f, float n) { var x = S.factions[f]; x.attitude = Math.Max(-100, x.attitude - n); if (x.pact && x.attitude < 20) { x.pact = false; Say(FDef(f).name + " tears up our pact.", "alarm", "diplomacy"); } }
        float lastAlarm = -99; void Alarm(V2 at, bool building)
        {
            if (S.time - lastAlarm < 14) return; lastAlarm = (float)S.time; Say(building ? "Our base is under attack!" : "Our units are under attack!", "alarm", "earth", -1, at); Emit("alarm", at);
        }
        void Conquer(int f, int by)
        {
            var x = S.factions[f]; x.alive = false;
            for (int i = S.units.Count - 1; i >= 0; i--) if (S.units[i].faction == f) { Emit("unitDead", S.units[i].pos, default, S.units[i].id, f, S.units[i].type); uById.Remove(S.units[i].id); S.units.RemoveAt(i); }
            if (by == 0)
            {
                foreach (var b in S.buildings) if (b.faction == f) { b.faction = 0; b.hp = Math.Max(b.hp, Db.Building(b.type).hp * 0.4f); b.queue.Clear(); if (!b.done) { b.done = true; b.progress = 1; } }
                Me.metal += 900; Me.credits += 700; Me.science += 250; Mark("conquered" + f); Say(FDef(f).name + " surrenders. Its cities and mines are ours. (+900 metal, +700 credits, +250 science)", "goal", "earth"); Emit("goal");
            }
            else { foreach (var b in S.buildings.Where(b => b.faction == f).ToList()) { Remove(b); Emit("buildingDead", b.pos, default, b.id, f, b.type, 3); } Say(FDef(f).name + " was overrun by " + FDef(by).name + ".", "warn", "earth"); }
        }

        // ---------------------------------------------------------------- what you can see
        public const int FogN = 100; public readonly byte[] visible = new byte[FogN * FogN];
        static int F(float v) => Math.Max(0, Math.Min(FogN - 1, (int)((v + 400) / 8)));
        public bool Visible(V2 p) => visible[F(p.y) * FogN + F(p.x)] != 0;
        public bool Explored(V2 p) => S.explored[F(p.y) * FogN + F(p.x)] != 0;
        void UpdateFog()
        {
            Array.Clear(visible, 0, visible.Length); if (AllSeen) { for (int i = 0; i < visible.Length; i++) visible[i] = 1; return; }
            foreach (var b in S.buildings) if (b.faction == 0 || (b.faction < 3 && S.factions[b.faction].pact)) See(b.pos, Db.Building(b.type).sight * (b.done ? 1 : 0.5f));
            foreach (var u in S.units) if (u.faction == 0) See(u.pos, Db.Unit(u.type).sight);
        }
        void See(V2 p, float r)
        {
            int i0 = F(p.x - r), i1 = F(p.x + r), j0 = F(p.y - r), j1 = F(p.y + r); float r2 = r * r;
            for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++) { float dx = -396 + i * 8 - p.x, dy = -396 + j * 8 - p.y; if (dx * dx + dy * dy <= r2) { visible[j * FogN + i] = 1; S.explored[j * FogN + i] = 1; } }
        }

        // ---------------------------------------------------------------- the two rival powers
        static readonly string[] VolkarPlan = { "power_coal", "mine", "works", "mine", "turret", "habitat", "power_coal", "mine", "factory", "turret", "works", "habitat", "sam", "power_fission", "lab", "turret", "sam" };
        static readonly string[] MeridianPlan = { "power_coal", "mine", "habitat", "lab", "mine", "works", "turret", "power_coal", "habitat", "exchange", "mine", "lab", "sam", "factory", "turret", "power_fission", "habitat", "sam" };

        void TickRivals(float dt)
        {
            if (S.tutorial) return;
            for (int f = 1; f <= 2; f++)
            {
                var x = S.factions[f]; if (!x.alive) continue; float t = (float)S.time;
                int mines = 0; bool works = false; foreach (var b in S.buildings) if (b.faction == f && b.done) { if (b.type == "mine") mines++; if (b.type == "works") works = true; }
                x.budget += (1.6f + mines * 1.5f) * (1 + Math.Min(1.6f, t / 1800f)) * Diff.rivalIncome * dt;
                x.buildTimer -= dt;
                if (x.buildTimer <= 0 && S.buildings.Count(b => b.faction == f && !b.done) == 0)
                {
                    var plan = f == 1 ? VolkarPlan : MeridianPlan; var have = new Dictionary<string, int>(); foreach (var b in S.buildings) if (b.faction == f) { have.TryGetValue(b.type, out int c); have[b.type] = c + 1; }
                    foreach (var p in plan)
                    {
                        if (have.TryGetValue(p, out int c) && c > 0) { have[p] = c - 1; continue; }
                        var d = Db.Building(p); float price = d.metal + d.credits * 0.5f; if (x.budget < price) break; if (!FindSpot(f, d, out var at)) { x.buildTimer = 20; break; }
                        x.budget -= price; AddBuilding(p, f, at, false); x.buildTimer = 14; break;
                    }
                }
                // an army
                var army = S.units.Where(u => u.faction == f && u.type != "scout").ToList(); int cap = (int)Math.Min(20, 4 + t / 170f) + (f == 1 ? 2 : 0);
                if (works && army.Count < cap)
                {
                    string type = t < 700 ? "tank" : new[] { "tank", "launcher", "tank", f == 2 ? "gunship" : "heavy", t > 1300 ? "heavy" : "tank" }[S.rng.Int(5)]; var d = Db.Unit(type); float price = d.metal + d.credits * 0.5f;
                    var wb = S.buildings.FirstOrDefault(b => b.faction == f && b.done && b.type == "works" && b.queue.Count == 0); if (wb != null && x.budget > price) { x.budget -= price; wb.queue.Add(type); }
                }
                // attacks come in waves, with a pause in between
                x.waveTimer -= dt; bool calm = x.pact || x.attitude > 15;
                if (x.waveTimer <= 0)
                {
                    x.waveTimer = Diff.rivalWaveGap * S.rng.Range(0.85f, 1.2f) * (f == 2 ? 1.5f : 1); int size = Math.Min(army.Count - 1, 2 + x.waves + (f == 1 ? 1 : 0)); size = Math.Min(size, 12);
                    int enemy = calm || S.rng.Chance(0.25f) ? 3 - f : 0; if (enemy != 0 && (!S.factions[enemy].alive || S.factions[enemy].pact && x.pact)) enemy = calm ? -1 : 0;
                    if (size >= 2 && enemy >= 0)
                    {
                        var home = WorldMap.Bases[f]; var goal = S.buildings.Where(b => b.faction == enemy).OrderBy(b => V2.Dist(b.pos, home) + S.rng.Range(0, 60)).FirstOrDefault();
                        if (goal != null) { CommandUnits(army.OrderBy(u => V2.Dist(u.pos, home)).Take(size).ToList(), Order.AttackMove, goal.pos, 0); x.waves++; if (enemy == 0) { Say(FDef(f).name + " sends an attack force.", "warn", "earth", -1, goal.pos); Emit("warnAttack"); Mark("wave" + f + "_" + x.waves); } }
                    }
                }
                // units that finished an attack come home
                if (tick % 200 == 0) foreach (var u in army) if (u.order == Order.Idle && u.auto == 0 && V2.Dist(u.pos, WorldMap.Bases[f]) > 110) { var foe = S.buildings.Where(b => Hostile(b.faction, f)).OrderBy(b => V2.Dist(b.pos, u.pos)).FirstOrDefault(); if (foe != null && V2.Dist(foe.pos, u.pos) < 90 && !calm) Send(u, Order.AttackMove, foe.pos, 0); else Send(u, Order.Move, WorldMap.Bases[f] + V2.FromHeading(u.id) * 30, 0); }
                // the space race
                if (!x.launched) { x.raceProgress += dt / (f == 2 ? 1500f : 1800f) * (0.7f + 0.3f * Diff.rivalIncome) * (works ? 1 : 0.6f); if (x.raceProgress >= 1) { x.launched = true; if (!S.firstLaunch) { S.firstLaunch = true; Say(FDef(f).name + " is the first in space. The prize is theirs, the stars are not.", "warn", "earth"); } else Say(FDef(f).name + " reaches orbit.", "info"); } }
                if (x.attitude < FDef(f).attitude) x.attitude += 0.012f * dt;
            }
        }

        bool FindSpot(int f, BuildingDef d, out V2 at)
        {
            var home = WorldMap.Bases[f]; at = home;
            if (Ground(d) != null) { foreach (var q in Ground(d).OrderBy(q => V2.Dist(q, home))) if (V2.Dist(q, home) < 190 && PlacementProblem(d.id, q, f) == "") { at = q; return true; } return false; }
            bool guard = d.weapon != null; float toC = (new V2(0, 0) - home).Heading;
            for (int k = 0; k < 90; k++)
            {
                float a = guard ? toC + S.rng.Range(-1.1f, 1.1f) : S.rng.Range(0, 6.28f), r = guard ? S.rng.Range(42, 70) : S.rng.Range(24, 66) ; var p = Snap(home + V2.FromHeading(a) * r, d.size + 0);
                if (PlacementProblem(d.id, p, f) != "") continue; bool room = true; foreach (var b in S.buildings) if (V2.Dist(b.pos, p) < (Db.Building(b.type).size + d.size) * 2 + 5) { room = false; break; }
                if (room) { at = p; return true; }
            }
            return false;
        }
    }
}
