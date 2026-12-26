using System;
using System.Collections.Generic;
using System.Linq;

namespace MLS.Sim
{
    /// <summary>What we own: paying, gaining, finding something for the first time, the market, and saved games from before a good existed.</summary>
    public partial class Game
    {
        public bool CanPay(Cost c) { for (int g = 0; g < Goods.Count; g++) if (Me[g] < c[g]) return false; return true; }
        public bool Pay(Cost c) { if (!CanPay(c)) return false; Me.Add(c, -1); return true; }
        public string Missing(Cost c)
        {
            var l = new List<string>(); for (int g = 0; g < Goods.Count; g++) if (Me[g] < c[g]) l.Add($"{Math.Ceiling(c[g] - Me[g])} {Goods.Name[g]}");
            return l.Count == 0 ? "" : "Need " + string.Join(", ", l) + " more";
        }

        // ---------------------------------------------------------------- things nobody had seen before
        public bool Found(int good) => good < Goods.Parts || S.found.Contains(Goods.Id[good]) || good == Goods.Parts && (Me.parts > 0 || Has("assembly"));
        /// <summary>Adds something to the stores. The first time a good from space comes in is news, and it can open research.</summary>
        public void Gain(int good, float v)
        {
            if (v == 0) return; Me[good] = Math.Max(0, Me[good] + v); if (v <= 0 || !Goods.FromSpace(good) || S.found.Contains(Goods.Id[good])) return;
            S.found.Add(Goods.Id[good]); Say($"The first {Goods.Name[good]} {(good == Goods.Rare || good == Goods.Exotics ? "are" : "is")} in our hands. {FirstText[good]}", "discovery", "research"); Emit("found", default, default, good, 0, Goods.Id[good]); Mark("found:" + Goods.Id[good]);
        }
        static readonly string[] FirstText = { "", "", "", "", "Water, air and fuel. Now people can live out there.", "It drives warp engines and fusion.", "For lasers, shields and large hulls.", "Matter that should not exist. Our labs want to know what else it can do: Exotic Metals." };
        /// <summary>Where a good comes from, in the worlds around our own sun.</summary>
        public string Where(int good)
        {
            if (good == Goods.Metal) return "Metal Mines dig it up, and colonies send it home."; if (good == Goods.Rock) return "Quarries break it out of the ground, on a rock deposit."; if (good == Goods.Credits) return "People pay taxes, and trade brings more."; if (good == Goods.Parts) return "Industrial Plants make them out of metal.";
            var l = new List<(string n, float v)>(); var sol = SDef(0); for (int i = 0; i < sol.bodies.Count; i++) if (S.systems[0].bodies[i].known && sol.bodies[i].dig.TryGetValue(Goods.Id[good], out var v) && v >= 0.05f) l.Add((sol.bodies[i].name, v));
            string known = l.Count == 0 ? "" : string.Join(", ", l.OrderByDescending(x => x.v).Take(3).Select(x => x.n)); return known != "" ? $"Mining Barges bring it from {known}." : "Out there somewhere. Send a Mining Barge to a world where nobody has been.";
        }

        // ---------------------------------------------------------------- market
        public bool HasExchange => S.buildings.Any(b => b.faction == 0 && b.done && b.type == "exchange");
        /// <summary>Credits for one piece, before the merchant takes his share.</summary>
        public static readonly float[] Worth = { 0.55f, 0.45f, 0, 1.9f, 3.0f, 4.5f, 5.5f, 14f };
        public string TradeProblem(int good) => !HasExchange ? "Build a Trade Exchange first" : Worth[good] <= 0 ? "Not for sale" : good == Goods.Exotics && !S.factions[3].trade ? "Only with an open trade route to the Ommi" : Goods.FromSpace(good) && !S.factions.Any(f => f.trade) ? "Only with an open trade route" : "";
        /// <summary>Buys (amount above 0) or sells goods. Returns the credits paid or received, 0 when refused.</summary>
        public float Trade(string good, float amount) => Trade(Goods.Index(good), amount);
        public float Trade(int g, float amount)
        {
            if (g < 0 || TradeProblem(g) != "") return 0; float total = Math.Abs(amount) * Worth[g] * (amount > 0 ? 1.25f : 0.85f);
            if (amount > 0) { if (Me.credits < total) return 0; Me.credits -= total; } else { if (Me[g] < -amount) return 0; Me.credits += total; }
            Gain(g, amount); Emit("trade"); return total;
        }

        // ---------------------------------------------------------------- saved games from before
        /// <summary>Brings a saved game of an older version up to date, so that nobody loses a world.</summary>
        void Migrate()
        {
            for (int i = 0; i < S.systems.Count; i++) while (S.systems[i].bodies.Count < SDef(i).bodies.Count) S.systems[i].bodies.Add(new Body()); // worlds that were added since
            if (S.version >= 2) return; S.version = 2;
            Me.rock += 600; if (Me.exotics > 0) { S.found.Add("exotics"); Me.helium += 40; Me.rare += 40; Me.ice += 40; S.found.AddRange(new[] { "ice", "helium", "rare" }); }
            foreach (var s in S.systems) for (int i = 0; i < s.bodies.Count; i++) s.bodies[i].known = SDef(s.id).bodies[i].home || s.bodies[i].colony != null || s.id != 0 && s.explored;
            if (S.tutorial && !S.tutEnd && S.tutPhase < Db.tutorial.phases.Count) { var old = OldSteps[Math.Min(S.tutPhase, OldSteps.Length - 1)]; string id = old[Math.Min(S.tutStep, old.Length - 1)]; if (id == "design" || id == "ready") id = "barge"; var p = Db.tutorial.phases[S.tutPhase]; int k = p.steps.FindIndex(x => x.id == id); if (S.tutPhase > 4) { Me.ice += 60; Me.helium += 60; } S.tutStep = Math.Max(0, k); }
        }
        static readonly string[][] OldSteps =
        {
            new[] { "move", "turn", "select", "send" }, new[] { "power", "mines", "stores", "city", "speed" }, new[] { "lab", "choose", "learn" }, new[] { "works", "tanks", "box", "raid" },
            new[] { "launch", "sol", "yard", "wait", "design", "ready", "settle" }, new[] { "map", "sail", "arrive", "chart", "alarm", "all", "attack", "win" }
        };
    }
}
