using System;
using System.Collections.Generic;
using System.Linq;

namespace MLS.Sim
{
    /// <summary>
    /// The Orbital City: people live there, and strangers come to trade. A visitor flies in, stays a while with a few
    /// proposals, and leaves again. Whoever makes a deal likes us a little better afterwards.
    /// </summary>
    public partial class Game
    {
        public string CityProblem() { if (S.city.done) return "The city is there"; if (S.city.ordered) return "It is being built"; if (!S.yard.done) return "You need the Orbital Shipyard"; if (!Has("orbitalcity")) return "Research Orbital Habitats first"; return Missing(Db.balance.city.Price); }
        public string OrderCity() { string p = CityProblem(); if (p != "") return p; Pay(Db.balance.city.Price); S.city.ordered = true; Say("The first ring of the Orbital City is on its way up.", "build", "system", 0); return ""; }
        public LevelDef NextCity => S.city.level - 1 < Db.balance.cityLevels.Count ? Db.balance.cityLevels[S.city.level - 1] : null;
        public string CityUpgradeProblem() { var c = S.city; if (!c.done) return "First build the city"; if (NextCity == null) return "The city is complete"; if (c.upgrade >= 0) return "The builders are at work"; return Missing(NextCity.Price); }
        public string UpgradeCity() { string p = CityUpgradeProblem(); if (p != "") return p; Pay(NextCity.Price); S.city.upgrade = 0; return ""; }
        public float CityRoom => new[] { 0f, 60, 130, 240 }[S.city.level]; public int Docks => S.city.level;

        void TickCity(float dt)
        {
            var c = S.city; if (c.ordered && !c.done) { c.progress += dt / Db.balance.city.time; if (c.progress < 1) return; c.done = true; c.pop = 12; c.next = 20; Say("The Orbital City is open. The first families look down at the clouds, and strangers will find their way here.", "era", "system", 0); Emit("city"); Mark("city"); return; }
            if (!c.done) return; c.pop = Math.Min(CityRoom, c.pop + dt * 0.25f * Mod("growth")); if (c.upgrade >= 0) { c.upgrade += dt / NextCity.time; if (c.upgrade >= 1) { var n = NextCity; c.upgrade = -1; c.level++; Say($"The Orbital City has grown: {n.name}. {n.desc}", "build", "system", 0); Emit("city"); Mark("city" + c.level); } }
            for (int i = c.visitors.Count - 1; i >= 0; i--)
            {
                var v = c.visitors[i]; if (v.left > 0) { if (v.fly < 1) { v.fly = Math.Min(1, v.fly + dt / 9); if (v.fly >= 1) { Say($"{v.name} docks at the Orbital City. {Who(v.faction)} with something to propose.", "contact", "city", 0); Emit("visitor", default, default, v.id, Math.Max(0, v.faction)); } } else { v.left -= dt; if (v.offers.All(o => o.done)) v.left = Math.Min(v.left, 6); } }
                else { v.fly -= dt / 9; if (v.fly <= 0) c.visitors.RemoveAt(i); }
            }
            c.next -= dt * Mod("visitors"); if (c.next > 0 || c.visitors.Count >= Docks) return; c.next = S.rng.Range(65, 105) / (0.8f + 0.2f * c.level); Welcome();
        }
        string Who(int f) => f < 0 ? "A free trader" : "The " + FDef(f).@short; float Value(int g) => g == Goods.Credits ? 1 : Worth[g];

        static readonly string[][] ShipNames =
        {
            new[] { "The Copper Kettle", "The Long Way Round", "The Second Harvest", "The Ninth Wave", "The Lucky Widow", "The Paper Moon", "The Old Promise", "The Tin Whistle" },
            new[] { "The Open Hand", "The Silver Coast", "The Fair Share", "The Meridian Star" }, new[] { "The Smiling Ledger", "The Price of Salt", "The Seventh Discount", "The Honest Scale", "The Warm Handshake" }, new[] { "The Second Verse", "The Quiet Chord", "The Slow Dawn", "The Listening Glass" }
        };
        /// <summary>Somebody comes to look at the city: friendly peoples we know, and free traders who go everywhere.</summary>
        void Welcome()
        {
            var who = new List<int> { -1 }; foreach (int f in Peoples.Where(d => (d.id == 2 || Civil(d.id)) && LevelOf(d.id) > 1 && (d.id < FirstCiv || CultureOf(d.id).ships.Count > 0) && !S.factions[d.id].war).Select(d => d.id).ToList()) if (S.factions[f].alive && S.factions[f].met && S.factions[f].attitude > -10) { who.Add(f); if (S.factions[f].trade || S.factions[f].ally) who.Add(f); }
            int who1 = who[S.rng.Int(who.Count)]; var names = (who1 >= FirstCiv ? CultureOf(who1).ships.ToArray() : ShipNames[who1 < 0 ? 0 : who1 - 1]).Where(n => S.city.visitors.All(x => x.name != n)).ToArray(); if (names.Length == 0) return; int bay = 0; while (S.city.visitors.Any(x => x.bay == bay)) bay++;
            var v = new Visitor { id = S.nextId++, faction = who1, bay = bay, left = S.rng.Range(95, 130), name = names[S.rng.Int(names.Length)], hull = who1 < 0 ? "barge" : who1 == 2 ? "pathfinder" : S.designs.First(d => d.faction == who1).hull }; int n2 = Math.Min(3, 1 + S.city.level); for (int i = 0; i < 12 && v.offers.Count < n2; i++) { var o = Propose(who1, i); if (o != null && v.offers.All(x => x.kind != o.kind || x.kind == "goods" && (x.get != o.get) && x.give != o.get)) v.offers.Add(o); } S.city.visitors.Add(v);
        }
        static readonly int[][] Brings = { new[] { 4, 5, 6, 3, 2, 0, 1 }, new[] { 3, 2, 0, 4 }, new[] { 7, 6, 2, 5 }, new[] { 7, 4, 5 } };
        Offer Propose(int f, int nr)
        {
            float worth = S.rng.Range(150, 300) * (0.75f + 0.25f * S.city.level) * (1 + (float)S.time / 2400), fair = (1.0f + 0.1f * S.city.level + (f < 0 ? 0 : S.factions[f].attitude * 0.003f)) * (0.5f + 0.5f * Mod("trade")); var r = S.rng;
            int Pays() { var l = Enumerable.Range(0, Goods.Count).Where(g => g != Goods.Exotics && Found(g) && Me[g] * Value(g) > worth * 0.6f).ToList(); return l.Count == 0 ? Goods.Credits : l[r.Int(l.Count)]; }
            float Round(float v) => v >= 100 ? (float)Math.Round(v / 10) * 10 : (float)Math.Max(1, Math.Round(v)); int give = Pays(); float n = Round(worth / Value(give));
            if (nr == 0 && (f == 4 || f >= FirstCiv && CultureOf(f).gives.Contains("science"))) return new Offer { kind = "science", give = give, giveN = n, getN = Round(worth * fair * 1.1f), text = "They want to explain something they think we are ready for." };
            if (nr == 1 && f != 2 && r.Chance(0.35f) && S.systems.Any(x => !x.visited && x.id != Maw && Gal(x.id) == 0)) return new Offer { kind = "map", give = give, giveN = Round(n * 0.6f), getN = 1, text = "A chart of a sun where we have never been." };
            if (nr == 1 && f >= 2 && r.Chance(0.5f)) { int a = r.Chance(0.5f) ? Goods.Ice : Goods.Parts; return new Offer { kind = "favour", give = a, giveN = Round(worth * 0.45f / Value(a)), getN = 12, text = f == 3 ? "A cousin's ship is in trouble. They will not forget it." : f == 4 ? "A choir ship lost its water. They ask, and ask nothing twice." : f == 2 ? "A flood in the south. They ask for help." : "Something went wrong on the way here. They ask for help." }; }
            var can = (f >= FirstCiv ? CultureOf(f).gives.Where(x => x != "science").Select(Goods.Index).ToArray() : Brings[f < 0 ? 0 : f - 1]).Where(g => g != give && (Found(g) || f > 2 || Goods.FromSpace(g))).ToArray(); if (can.Length == 0) return null; int get = can[r.Int(can.Length)]; return new Offer { give = give, giveN = n, get = get, getN = Round(worth * fair / Value(get)) };
        }
        public Visitor VisitorById(int id) => S.city.visitors.FirstOrDefault(v => v.id == id);
        public string DealProblem(int visitor, int offer) { var v = VisitorById(visitor); if (v == null || v.left <= 0) return "They have left"; if (v.fly < 1) return "They are still coming in"; var o = v.offers[offer]; if (o.done) return "Done"; var c = new Cost(); c[o.give] = o.giveN; return Missing(c); }
        public string Deal(int visitor, int offer)
        {
            string p = DealProblem(visitor, offer); if (p != "") return p; var v = VisitorById(visitor); var o = v.offers[offer]; o.done = true; Me[o.give] -= o.giveN; S.city.deals++; Mark("deal"); string got = "";
            switch (o.kind)
            {
                case "goods": Gain(o.get, o.getN); got = $"+{o.getN:0} {Goods.Name[o.get]}"; break; case "science": Me.science += o.getN; got = $"+{o.getN:0} science"; break;
                case "map": { var s = S.systems.Where(x => !x.visited && x.id != 13 && Gal(x.id) == 0).OrderBy(x => RouteTime(0, x.id)).FirstOrDefault(); if (s == null) { Me.science += 150; got = "+150 science"; } else { s.visited = true; got = SDef(s.id).name + " is on our map"; } break; }
                case "favour": got = $"The {FDef(v.faction).@short} will remember this"; break;
            }
            if (v.faction >= 2) Like(v.faction, o.kind == "favour" ? o.getN * Mod("gift") : 2.5f); Say($"A deal with {(v.faction < 0 ? v.name : "the " + FDef(v.faction).@short)}: {got}.", "contact", "city", 0); Emit("trade"); return "";
        }
    }
}
