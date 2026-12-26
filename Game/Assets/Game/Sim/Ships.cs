using System;
using System.Collections.Generic;
using System.Linq;

namespace MLS.Sim
{
    /// <summary>What a hull with its parts can do. The same list of parts also decides what the ship looks like.</summary>
    public class ShipStats
    {
        public HullDef hull; public List<ComponentDef> parts = new List<ComponentDef>();
        public float hp, armour, shield, regen, thrust, mass, speed, turn, evasion, powerMade, powerUsed, dps, strength, repair, dmgMod, aim, time, range, drill, cargo; public bool warp, scan, colony; public int weapons;
        public Cost cost = new Cost(); public string problem = "";
        public float PowerFactor => powerUsed <= 0 ? 1 : M.Clamp(powerMade / powerUsed, 0.25f, 1);
        public float ArmourCut => armour / (armour + 60f);
        public bool Warship => weapons > 0;

        public HullMetal metal; public static ShipStats Of(Database db, string hullId, IList<string> parts, bool alwaysPowered = false, int skin = 0)
        {
            var h = db.Hull(hullId); var hm = db.metals[Math.Min(Math.Max(0, skin), db.metals.Count - 1)]; var s = new ShipStats { hull = h, metal = hm, hp = h.hp * hm.hp, armour = hm.armour * (float)Math.Sqrt(h.length / 72f), mass = h.mass * hm.mass, evasion = h.evasion, time = h.time, cargo = h.cargo };
            s.cost = new Cost(h); s.cost.rare += (float)Math.Ceiling(h.metal * hm.rare * 0.01f); s.cost.exotics += (float)Math.Ceiling(h.metal * hm.exotics * 0.01f); s.cost.amber += (float)Math.Ceiling(h.metal * hm.amber * 0.01f); float rangeSum = 0;
            for (int i = 0; i < h.slots.Count; i++)
            {
                var c = i < parts.Count ? db.Component(parts[i]) : null; s.parts.Add(c); if (c == null) continue;
                if (c.power > 0) s.powerMade += c.power; else s.powerUsed -= c.power;
                s.mass += c.mass; s.hp += c.hp; s.armour += c.armour; s.shield += c.shield; s.regen += c.regen; s.thrust += c.thrust; s.repair += c.repair; s.dmgMod += c.dmgMod; s.aim += c.aim; s.drill += c.drill; s.cargo += c.cargo;
                if (c.warp > 0) s.warp = true; if (c.scan > 0) s.scan = true; if (c.colony > 0) s.colony = true;
                s.cost.Add(c); s.time += (c.metal + c.parts * 2) * 0.012f;
                if (c.weapon != null) { s.weapons++; s.dps += c.weapon.dmg / c.weapon.cooldown; if (c.pd <= 0) rangeSum += c.weapon.range; }
            }
            int guns = s.parts.Count(c => c?.weapon != null && c.pd <= 0); s.range = guns > 0 ? rangeSum / guns : 150;
            if (alwaysPowered) s.powerMade = Math.Max(s.powerMade, s.powerUsed);
            float pf = s.PowerFactor; s.dps *= (1 + s.dmgMod) * pf; s.shield *= pf; s.regen *= pf;
            s.speed = h.@fixed ? 0 : M.Clamp(s.thrust * pf / Math.Max(1, s.mass) * 20f, 6, 95); s.turn = M.Clamp(26f / (float)Math.Sqrt(h.length * (0.5f + s.mass / Math.Max(1, h.mass) * 0.5f)) * 0.35f, 0.18f, 2.6f);
            float ehp = (s.hp / (1 - s.ArmourCut) + s.shield * 1.25f) / (1 - s.evasion * 0.6f); s.strength = (float)Math.Sqrt(Math.Max(0, s.dps) * ehp);
            if (!h.@fixed && s.thrust <= 0) s.problem = "It needs an engine"; else if (s.powerMade <= 0) s.problem = "It needs a reactor"; else if (s.powerUsed > s.powerMade + 0.01f) s.problem = $"Short of {Math.Ceiling(s.powerUsed - s.powerMade)} power";
            return s;
        }
    }

    public partial class Game
    {
        readonly Dictionary<int, ShipStats> stats = new Dictionary<int, ShipStats>(); readonly Dictionary<int, Design> designById = new Dictionary<int, Design>();
        public Design DesignById(int id) { if (designById.TryGetValue(id, out var d)) return d; d = S.designs.FirstOrDefault(x => x.id == id); if (d != null) designById[id] = d; return d; }
        public ShipStats Stats(int design) { if (stats.TryGetValue(design, out var s)) return s; var d = DesignById(design); return stats[design] = d.faction == 0 ? Rate(d.hull, d.parts, d.skin) : ShipStats.Of(Db, d.hull, d.parts, true, d.skin); }
        /// <summary>One of our own ships, with everything our people do better than others.</summary>
        public ShipStats Rate(string hull, IList<string> parts, int skin = 0) { var s = ShipStats.Of(Db, hull, parts, false, skin); float a = Mod("shipDmg"), h = Mod("shipHull"), f = Mod("shipShield"), r = Mod("heal") - 1; s.dmgMod += a - 1; s.dps *= a; s.hp *= h; float wall = s.shield / Math.Max(1, s.shield + s.hp); s.shield *= f; s.regen *= f; s.repair += r * s.hp * 0.0012f; s.strength *= (float)Math.Sqrt(a * h * (1 + (f - 1) * wall) * (1 + r * 0.02f)); return s; }
        public IEnumerable<HullDef> Hulls => Db.hulls.Where(h => !h.hidden && Has(h.tech));
        public IEnumerable<ComponentDef> Components(string slot) => Db.components.Where(c => c.slot == slot && Has(c.tech)).OrderBy(c => c.tier);

        /// <summary>The hull to open the designer with: a barge until the first worlds are known, then a Pathfinder until there is a colony, then the largest warship we have the goods for.</summary>
        public string FirstHull()
        {
            string Try(string h) => Has(Db.Hull(h).tech) ? h : null; if (!S.fleets.Any(f => f.faction == 0 && IsBarge(f)) && ColonyCount(0) == 0 && Try("barge") != null) return "barge"; if (ColonyCount(0) == 0 && Try("pathfinder") != null) return "pathfinder";
            return (Hulls.LastOrDefault(h => War(h) && Afford(h)) ?? Hulls.LastOrDefault())?.id ?? "";
        }
        static bool War(HullDef h) => h.slots.Contains("weapon"); bool Afford(Purse p) { for (int g = Goods.Ice; g < Goods.Count; g++) if (p[g] > Me[g]) return false; return true; }
        /// <summary>What the buttons of the designer do: a hull, parts and a hull metal for this job that never ask for more goods from space than there are.
        /// Only what the job cannot do without may be missing: ice for a colony, helium to leave the solar system. Barges bring both and need nothing from space themselves, so nobody can get locked in.</summary>
        public (string hull, List<string> parts, int skin) Fit(string hullId, string role)
        {
            if (role == "mine") return ("barge", AutoFit("barge", role, new Cost()), 0); var h = Db.Hull(hullId); if (role == "war" ? !War(h) || !Afford(h) : !Afford(h) || h.id == "barge" || h.id == "interceptor") h = role != "war" ? Db.Hull("pathfinder") : Hulls.LastOrDefault(x => War(x) && Afford(x)) ?? Db.Hull("pathfinder");
            var left = new Cost(Me); left.Add(h, -1); if (role != "war") for (int g = Goods.Ice; g < Goods.Count; g++) if (left[g] < 60) left[g] = 0; // the first settlers do not eat the stores empty
            int skin = 0; if (role == "war") for (int i = Db.metals.Count - 1; i > 0; i--) { var m = Db.metals[i]; if (!Has(m.tech) || h.metal * m.rare * 0.01f > left.rare * 0.5f || h.metal * m.exotics * 0.01f > left.exotics * 0.5f || h.metal * m.amber * 0.01f > left.amber * 0.4f) continue; skin = i; left.rare -= (float)Math.Ceiling(h.metal * m.rare * 0.01f); left.exotics -= (float)Math.Ceiling(h.metal * m.exotics * 0.01f); left.amber -= (float)Math.Ceiling(h.metal * m.amber * 0.01f); break; }
            return (h.id, AutoFit(h.id, role, left), skin);
        }

        /// <summary>Fills a hull with the best parts known today that fit its power. Role: war, explore, colony or mine.</summary>
        /// <param name="left">Most goods from space the parts may cost together. Nothing: no limit.</param>
        public List<string> AutoFit(string hullId, string role, Purse left = null)
        {
            var h = Db.Hull(hullId); var list = h.slots.Select(x => "").ToList();
            string Best(string slot) => Components(slot).LastOrDefault()?.id ?? "";
            var guns = Components("weapon").Where(c => c.pd <= 0).OrderByDescending(c => c.weapon.dmg / c.weapon.cooldown * (c.weapon.range > 300 ? 1.25f : 1)).ToList(); bool pd = Has("missiles");
            int nw = 0, nu = 0, nd = 0; int total = h.slots.Count(x => x == "weapon"); string drill = Components("utility").LastOrDefault(c => c.drill > 0)?.id ?? "";
            var util = new List<string>(); if (role == "mine") util.AddRange(new[] { drill, "hold", "hold" }); else { if (role == "colony") util.Add("colony"); if (Has("warp") && (role != "colony" || left == null || left.helium > 0 || Me.helium >= Db.Component("warpdrive").helium)) util.Add("warpdrive"); if (role != "war") util.Add("scanner"); else { if (Has("lasers")) util.Add("targeting"); if (Has("missiles")) util.Add("repair"); } }
            string shield = Has("lattice") ? "lattice" : Has("shield2") ? "phase" : "deflector", armour = Has("starsteel") ? "starplate" : Has("alloys") ? "reactive" : Has("spacecraft") ? "plate" : "";
            for (int i = 0; i < h.slots.Count; i++) switch (h.slots[i])
            {
                case "engine": case "reactor": list[i] = Best(h.slots[i]); break;
                case "weapon": { bool last = nw == total - 1 && total >= 3 && pd; list[i] = last ? "pointdef" : guns.Count == 0 ? "" : guns[Math.Min(guns.Count - 1, nw % 3 == 2 ? 1 : 0)].id; nw++; break; }
                case "defence": list[i] = nd % 2 == 0 && Has("deflector") ? shield : armour; nd++; break;
                case "utility": list[i] = nu < util.Count ? util[nu] : ""; nu++; break;
            }
            bool Must(ComponentDef c) => c.colony > 0 || c.warp > 0 && role == "explore" || c.drill > 0;
            if (left != null) for (int g = Goods.Ice; g < Goods.Count; g++) for (int guard = 0; guard < 60; guard++)
            {
                float sum = 0, dear = 0; int at = -1; for (int i = 0; i < list.Count; i++) { var c = Db.Component(list[i]); if (c == null || Must(c)) continue; sum += c[g]; if (c[g] > dear) { dear = c[g]; at = i; } }
                if (sum <= left[g] || at < 0) break; var was = Db.Component(list[at]); bool Cheap(ComponentDef c) { for (int q = Goods.Ice; q <= g; q++) if (c[q] > (q == g ? dear - 0.01f : was[q])) return false; return true; }
                list[at] = was.warp > 0 ? "" : Components(was.slot).Where(c => Cheap(c) && c.pd <= 0 && (c.warp + c.colony + c.drill + c.cargo) <= 0 && (c.slot != "utility" || role == "war" && !list.Contains(c.id))).OrderByDescending(c => c.tier).FirstOrDefault()?.id ?? "";
            }
            for (int guard = 0; guard < 60; guard++)
            {
                var s = ShipStats.Of(Db, hullId, list); if (s.powerUsed <= s.powerMade) break;
                int worst = -1; float p = 0; for (int i = 0; i < list.Count; i++) { var c = Db.Component(list[i]); if (c != null && c.slot != "reactor" && c.id != "warpdrive" && c.colony <= 0 && c.drill <= 0 && -c.power > p) { p = -c.power; worst = i; } }
                if (worst < 0) break; var cur = Db.Component(list[worst]); bool Same(ComponentDef c) { if (left != null) for (int q = Goods.Ice; q < Goods.Count; q++) if (c[q] > cur[q]) return false; return true; }
                list[worst] = Components(cur.slot).Where(c => -c.power < p && Same(c) && c.pd <= 0 && (c.warp + c.colony + c.drill + c.cargo) <= 0).OrderByDescending(c => c.tier).FirstOrDefault()?.id ?? "";
            }
            return list;
        }

        public Design SaveDesign(string name, string hull, List<string> parts, int skin = 0)
        {
            name = string.IsNullOrWhiteSpace(name) ? Db.Hull(hull).name : name.Trim(); var old = S.designs.FirstOrDefault(d => d.faction == 0 && !d.retired && d.name == name);
            if (old != null) { if (old.hull == hull && old.skin == skin && old.parts.SequenceEqual(parts)) return old; old.retired = true; } // ships already built keep their design
            var n = new Design { id = S.nextId++, name = name, hull = hull, parts = parts.ToList(), skin = skin }; S.designs.Add(n); return n;
        }
        public string ShipProblem(int design)
        {
            if (!S.yard.done) return "You need the Orbital Shipyard"; var s = Stats(design); if (s.problem != "") return s.problem;
            if (!Has(s.metal.tech)) return "Research " + Db.Tech(s.metal.tech).name + " first"; foreach (var c in s.parts) if (c != null && !Has(c.tech)) return "Research " + Db.Tech(c.tech).name + " first"; if (S.yard.queue.Count >= 8) return "The slipways are full"; return Missing(s.cost);
        }
        public string OrderShip(int design) { string p = ShipProblem(design); if (p != "") return p; Pay(Stats(design).cost); S.yard.queue.Add(new YardJob { design = design }); return ""; }
        public void CancelShip(int i) { if (i >= S.yard.queue.Count) return; Me.Add(Stats(S.yard.queue[i].design).cost); S.yard.queue.RemoveAt(i); }
        public Cost YardUpgradeCost => new Cost(600 * S.yard.level, 450 * S.yard.level, 140 * S.yard.level, 0);
        public string YardProblem()
        {
            if (S.yard.ordered) return "Already ordered"; if (!Has("spacecraft")) return "Research Spacecraft Engineering first"; if (!S.buildings.Any(b => b.faction == 0 && b.done && b.type == "spaceport")) return "You need a Launch Complex on Earth"; return Missing(Db.balance.yard.Price);
        }
        public string OrderYard() { string p = YardProblem(); if (p != "") return p; Pay(Db.balance.yard.Price); S.yard.ordered = true; Say("The first beams of the shipyard are on their way up.", "build", "system", 0); return ""; }
        public string UpgradeYard() { if (!S.yard.done) return "No shipyard"; if (S.yard.level >= 3) return "Fully extended"; string p = Missing(YardUpgradeCost); if (p != "") return p; Pay(YardUpgradeCost); S.yard.level++; Say("The shipyard has a new slipway and builds faster.", "build", "system", 0); return ""; }
        public string PlatformProblem() { var d = Db.balance.platform; if (!S.yard.done) return "You need the Orbital Shipyard"; if (S.yard.platforms + (S.yard.platformWork >= 0 ? 1 : 0) >= d.max) return "Earth orbit is full"; if (S.yard.platformWork >= 0) return "One is being built"; return Missing(d.Price); }
        public string OrderPlatform() { string p = PlatformProblem(); if (p != "") return p; Pay(Db.balance.platform.Price); S.yard.platformWork = 0; return ""; }
        public ShipStats PlatformStats()
        {
            string w = Has("plasma") ? "plasma" : Has("railguns") ? "railgun" : Has("lasers") ? "beam" : Has("missiles") ? "missile" : "autocannon"; string r = Has("antimatter") ? "antimattercore" : Has("fusion") ? "fusioncore" : Has("spacepower") ? "pile" : "fuelcell"; string d = Has("shield2") ? "phase" : Has("deflector") ? "deflector" : "plate";
            var s = ShipStats.Of(Db, "platform", new[] { w, w, Has("missiles") ? "pointdef" : w, r, r, d, "plate" }, true); float k = Mod("orbital"); s.dmgMod += k - 1; s.hp *= k; s.dps *= k; s.strength *= k; return s;
        }

        void TickYard(float dt)
        {
            var y = S.yard; if (y.ordered && !y.done) { y.progress += dt / Db.balance.yard.time; if (y.progress >= 1) { y.done = true; Say("The Orbital Shipyard is open. Design a ship (F4) and build it here.", "build", "system", 0); Emit("yard"); Mark("yard"); } return; }
            if (!y.done) return; float rate = (0.7f + 0.55f * y.level) * PowerFactor * Mod("yardSpeed");
            if (y.platformWork >= 0) { y.platformWork += dt / Db.balance.platform.time; if (y.platformWork >= 1) { y.platformWork = -1; y.platforms++; Say("An orbital gun platform is in position.", "build", "system", 0); Emit("yard"); } }
            if (y.queue.Count == 0) return; var j = y.queue[0]; var st = Stats(j.design); j.progress += dt * rate / st.time; if (j.progress < 1) return;
            y.queue.RemoveAt(0); S.shipsBuilt++; Mark("ship" + Math.Min(9, S.shipsBuilt)); var d = DesignById(j.design); var ship = new Ship { id = S.nextId++, design = j.design };
            bool barge = st.drill > 0; bool war = st.Warship && !st.colony; var home = HomeFleet; string post = home == null || home.sys == 0 && home.path.Count == 0 ? "home" : "guard"; var f = !war ? null : S.fleets.FirstOrDefault(x => x.faction == 0 && x.sys == 0 && x.path.Count == 0 && x.role == post);
            if (f == null) { f = NewFleet(0, 0, barge ? "Barge " + ++S.barges : !war ? FreeName(d.name) : post == "home" ? HomeName : GuardName, barge ? "mine" : st.colony ? "colony" : !war ? "explore" : post); }
            f.ships.Add(ship); Say(d.name + " leaves the slipway.", "build", "system", 0); Emit("shipReady", default, default, f.id, 0, d.hull);
        }
    }
}
