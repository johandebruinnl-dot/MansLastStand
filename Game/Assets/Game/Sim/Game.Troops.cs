using System;
using System.Collections.Generic;
using System.Linq;

namespace MLS.Sim
{
    /// <summary>What every people has of its own: ships, soldiers, and a city that one can visit.</summary>
    public partial class Game
    {
        // ---------------------------------------------------------------- ships
        /// <summary>Every people draws its own ships. Called again for an older saved game, it gives the ships that exist their own names and adds what is missing. A people that has just learned to fly builds nothing larger than a frigate.</summary>
        void Draft(int f)
        {
            float most = Db.Hull(LevelOf(f) > 2 || f < FirstCiv ? "battleship" : "frigate").length; foreach (var d in Db.aliens[CultureOf(f).id].designs)
            {
                if (Db.Hull(d.hull).length > most) continue; var o = S.designs.Find(q => q.faction == f && q.hull == d.hull); if (o == null) S.designs.Add(o = new Design { id = S.nextId++, hull = d.hull, faction = f }); o.name = d.name; o.parts = d.parts.ToList();
            }
        }
        /// <summary>The ship they send when they come to trade: not the smallest one.</summary>
        public Design GuestShip(int f) => S.designs.FirstOrDefault(d => d.faction == f && d.hull == "corvette") ?? S.designs.First(d => d.faction == f);

        // ---------------------------------------------------------------- soldiers on Earth
        /// <summary>Soldiers of a people come down around a place. The owner gives the orders: they themselves, or we.</summary>
        void Soldiers(int f, int owner, V2 at, IEnumerable<string> kinds, V2 goal)
        {
            string id = CultureOf(f).id; int i = 0; foreach (var k in kinds) { var u = AddUnit(id + "_" + k, owner, at + V2.FromHeading(i * 2.4f) * (5 + 6.4f * (float)Math.Sqrt(i))); i++; Emit("landing", u.pos, default, u.id, f); if (owner != 0) Send(u, Order.AttackMove, goal, 0); } if (owner == 0) UpdateFog();
        }
        /// <summary>A new ally sends a guard of honour, once.</summary>
        void Guard(int f)
        {
            var x = S.factions[f]; var hq = S.buildings.FirstOrDefault(b => b.faction == 0 && b.type == "hq"); if (x.guard || hq == null) return; x.guard = true; Soldiers(f, 0, hq.pos + V2.FromHeading(((new V2(0, 0)) - hq.pos).Heading + 0.7f) * 30, Database.Troops, default); string id = CultureOf(f).id;
            Say($"A guard of honour of the {FDef(f).@short} lands beside our Command Center: {string.Join(", ", Database.Troops.Select(k => Db.Unit(id + "_" + k).name))}. They follow our orders.", "goal", "earth", -1, hq.pos);
        }
        /// <summary>Nobody stopped the raiders above Earth. They come down for a look at our stores.</summary>
        void RaidEarth(Fleet f)
        {
            var hq = S.buildings.FirstOrDefault(b => b.faction == 0 && b.type == "hq"); if (hq == null || S.units.Count(u => u.faction == f.faction) > 4) return; int n = Math.Max(2, Math.Min(6, (int)Math.Round(Strength(f) / 170))); var c = hq.pos + V2.FromHeading(((new V2(0, 0)) - hq.pos).Heading + S.rng.Range(-0.8f, 0.8f)) * 120;
            Soldiers(f.faction, f.faction, c, Enumerable.Range(0, n).Select(i => i % 3 == 2 ? "flyer" : "walker"), hq.pos); Say($"Nobody stopped them in orbit. {n} {(n == 1 ? "raider" : "raiders")} of the {FDef(f.faction).@short} land near our base!", "alarm", "earth", -1, c); Emit("alarm", c); Mark("raid" + f.faction);
        }
        /// <summary>The fight is over: their soldiers go home.</summary>
        void Withdraw(int f) { foreach (var u in S.units.Where(u => u.faction == f).ToList()) { S.units.Remove(u); uById.Remove(u.id); } }

        // ---------------------------------------------------------------- a visit
        /// <summary>Whether we can walk through their city. Friends show us around; at the home of an enemy we look through the eyes of an agent, or from our own ships above it.</summary>
        public string VisitProblem(int f)
        {
            if (!Alien(f)) return "They live next door, on Earth"; var x = S.factions[f]; if (!x.met) return "Nobody knows where they live"; if (!x.alive || x.trade || x.pact || x.ally || x.embassy || x.insight >= 0.15f) return ""; int home = HomeOf(f); if (S.fleets.Any(q => q.faction == 0 && q.path.Count == 0 && q.sys == home)) return "";
            return AtWar(f) || x.attitude < -30 ? "They do not let us in. An agent could look around for us, or a fleet of ours above their world" : "";
        }
        /// <summary>We walk through their streets. The first time they remember it.</summary>
        public void Visit(int f) { var x = S.factions[f]; if (x.seen || VisitProblem(f) != "") return; x.seen = true; Mark("visit"); Mark("visit" + f); if (x.alive && Civil(f) && !x.war) Feel(f, 3, "We came to see their city"); }

        // ---------------------------------------------------------------- saved games from before
        void Migrate6()
        {
            foreach (var d in Peoples.ToList()) if (d.kind == "alien" && LevelOf(d.id) > 1) Draft(d.id); foreach (var x in S.factions) if (x.ally) x.guard = true; foreach (var c in S.civs) if (c.name.StartsWith("The ")) c.name = c.name.Substring(4);
            foreach (var u in S.units) if (u.type == "strider" || u.type == "skimmer") u.type = u.type == "strider" ? "sarrakh_walker" : "sarrakh_flyer";
        }
    }
}
