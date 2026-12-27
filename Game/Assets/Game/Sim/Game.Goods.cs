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
        static readonly string[] FirstText = { "", "", "", "", "Water, air and fuel. Now people can live out there.", "It drives warp engines and fusion.", "For lasers, shields and large hulls.", "Matter that should not exist. Our labs want to know what else it can do: Exotic Metals.", "It keeps the light that falls into it, and gives it back when somebody asks. Our labs can not stop looking.", "It is warm, and it grows towards whoever is sad. Our biologists asked for a bigger room." };
        /// <summary>What our telescopes see on a world of our own sun where nobody has been: the largest one or two things in the ground. Never exotics, those have to be found.</summary>
        public List<int> Glimpse(int sys, int body)
        {
            if (sys != 0 || S.systems[0].bodies[body].known) return new List<int>(); return SDef(0).bodies[body].dig.Where(x => x.Value >= 0.3f && x.Key != "exotics").OrderByDescending(x => x.Value).Take(2).Select(x => Goods.Index(x.Key)).ToList();
        }
        /// <summary>Worlds of our own sun where nobody has been and our telescopes see this good, the nearest first.</summary>
        public List<string> SeenFromAfar(int good) { var b = SDef(0).bodies; return Enumerable.Range(0, b.Count).Where(i => Glimpse(0, i).Contains(good)).OrderBy(i => i == MoonBody ? 0 : b[i].field ? 1 : 2 + b[i].orbit).Select(i => Place(0, i)).ToList(); }
        static string Or(List<string> l) => l.Count < 2 ? l.FirstOrDefault() ?? "" : string.Join(", ", l.Take(l.Count - 1)) + " or " + l[l.Count - 1];
        /// <summary>Said out loud when something we know how to build needs a good that nobody digs up: which one, and where to send a barge. Again after a few minutes, until the first load is home.</summary>
        void Advise()
        {
            if (S.tutorial || !S.yard.done || S.time < (S.marks.TryGetValue("advice", out var at) ? at : 0)) return;
            foreach (int e in RingEnds(0)) if (!S.systems[e].visited && !Bound_(e))
            {
                S.marks["advice"] = (float)S.time + 300; Say($"The Great Ring leads to {EndName(e)}, and no ship of ours has been there. Click the ring, or a ship with a Warp Drive, to send one.", "idle", "greatring", 0); return;
            }
            for (int g = Goods.Ice; g <= Goods.Rare; g++)
            {
                if (Found(g)) continue; var c = Db.components.FirstOrDefault(x => x[g] > 0 && (x.tech == "" || Has(x.tech))); var to = SeenFromAfar(g); if (c == null || to.Count == 0 || S.fleets.Any(f => IsBarge(f) && f.faction == 0 && f.goal >= 0 && SDef(f.sys).bodies[f.goal].dig.ContainsKey(Goods.Id[g]))) continue;
                S.marks["advice"] = (float)S.time + 240; Say($"The {c.name} needs {Goods.Name[g]}, and no barge of ours digs {(g == Goods.Rare ? "them" : "it")} up. Our telescopes see {(g == Goods.Rare ? "them" : "it")} on {Or(to.Take(2).ToList())}. {(S.fleets.Any(f => IsBarge(f) && f.faction == 0) ? "Choose a barge and send it there." : "Build a Mining Barge and send it there.")}", "idle", "system", 0); return;
            }
        }
        /// <summary>Where a good comes from, in the worlds around our own sun.</summary>
        public string Where(int good)
        {
            if (good == Goods.Metal) return "Metal Mines dig it up, and colonies send it home."; if (good == Goods.Rock) return "Quarries break it out of the ground, on a rock deposit."; if (good == Goods.Credits) return "People pay taxes, and trade brings more."; if (good == Goods.Parts) return "Industrial Plants make them out of metal.";
            if (good >= Goods.Glass) { int g = good - Goods.Glass + 1; return !DoorAwake ? "Nobody has ever seen it." : S.systems.Any(x => x.explored && Gal(x.id) == g) ? $"Teams carry it home from {Far(g).name}. Colonies there send it too." : "Not from this galaxy. Somebody has to walk through the door."; } var l = new List<(string n, float v)>(); var sol = SDef(0); for (int i = 0; i < sol.bodies.Count; i++) if (S.systems[0].bodies[i].known && sol.bodies[i].dig.TryGetValue(Goods.Id[good], out var v) && v >= 0.05f) l.Add((Place(0, i), v));
            string known = l.Count == 0 ? "" : string.Join(", ", l.OrderByDescending(x => x.v).Take(3).Select(x => x.n)); return known != "" ? $"Mining Barges bring it from {known}." : SeenFromAfar(good).Count > 0 ? $"Our telescopes see {(good == Goods.Rare ? "them" : "it")} on {Or(SeenFromAfar(good).Take(2).ToList())}. Send a Mining Barge there." : "Out there somewhere. Send a Mining Barge to a world where nobody has been.";
        }

        // ---------------------------------------------------------------- market
        public bool HasExchange => S.buildings.Any(b => b.faction == 0 && b.done && b.type == "exchange");
        /// <summary>Credits for one piece, before the merchant takes his share.</summary>
        public static readonly float[] Worth = { 0.55f, 0.45f, 0, 1.9f, 3.0f, 4.5f, 5.5f, 14f, 24f, 26f };
        public string TradeProblem(int good) => !HasExchange ? "Build a Trade Exchange first" : Worth[good] <= 0 || good >= Goods.Glass ? "Not for sale" : good == Goods.Exotics && !S.factions[3].trade ? "Only with an open trade route to the Ommi" : Goods.FromSpace(good) && !S.factions.Any(f => f.trade) ? "Only with an open trade route" : "";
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
            OneHomeFleet(); if (S.version >= 6) return; if (S.version == 5) { Migrate6(); S.version = 6; return; } string step = null; if (S.tutorial && !S.tutEnd) { var ph = S.version < 2 ? Steps1 : S.version < 3 ? Steps2 : Steps3; if (S.version == 4) ph = null; var l = ph == null ? new[] { TutStep.id } : ph[Math.Min(S.tutPhase, ph.Length - 1)]; step = l[Math.Min(ph == null ? 0 : S.tutStep, l.Length - 1)]; if (S.version < 2 && (step == "design" || step == "ready")) step = "barge"; }
            if (S.version < 2) Migrate2(); if (S.version < 3) Migrate3(); if (S.version < 4) Migrate4(); Migrate5(); Migrate6(); S.version = 6;
            if (step == null) return; step = step == "power" ? "wind" : step == "city" ? "homes" : step == "lab" ? "school" : step; for (int p = 0; p < Db.tutorial.phases.Count; p++) { int k = Db.tutorial.phases[p].steps.FindIndex(x => x.id == step); if (k >= 0) { S.tutPhase = p; S.tutStep = k; } }
        }
        /// <summary>0.5.0 brought thirty new stars, nine peoples and spies.</summary>
        void Migrate4()
        {
            MakeSky(); BuildSky(); SettleSky(); foreach (var f in S.factions) { f.warSince = 0; f.nextAsk = (float)S.time + 60 + 20 * f.id; } S.pendingWho = -1; S.spyTimer = 420; RefreshFleets();
            if (S.version == 3) { if (S.objective >= Goals3.Length) S.objective = Db.objectives.Count; else S.objective = Math.Max(0, Db.objectives.FindIndex(o => o.id == Goals3[S.objective])); }
        }
        static readonly string[] Goals3 = { "wind", "mine", "quarry", "homes", "school", "tech1", "age2", "power", "lab", "army", "city", "parts", "level", "age3", "age4", "launch", "yard", "barge", "ship", "age5", "colony", "module", "field", "warp", "contact", "orbital", "friend", "fleet", "stand" };
        /// <summary>0.4.0 brought the Pioneer Age before all others, and ages that are closed by the player.</summary>
        void Migrate3()
        {
            int age = 2; for (int i = 3; i <= 6 && S.techs.Count(t => Array.IndexOf(New4, t) < 0 && Db.Tech(t).era == i - 1) >= 3; i++) age = i; foreach (var t in New4) if (!S.techs.Contains(t)) S.techs.Add(t); S.age = age; S.roads.Clear(); for (int i = 1; i < age; i++) S.roads.Add(""); if (S.armadaLaunched) S.threatShift -= 200;
            if (S.objective >= Goals2.Length) S.objective = Db.objectives.Count; else { string id = Goals2[S.objective]; S.objective = Math.Max(0, Db.objectives.FindIndex(o => o.id == id)); }
        }
        static readonly string[] New4 = { "steam", "masonry", "schooling", "engines", "post" }, Goals2 = { "power", "mine", "quarry", "lab", "tech1", "army", "city", "parts", "level", "launch", "yard", "barge", "ship", "colony", "field", "warp", "contact", "friend", "fleet", "stand" };
        void Migrate2()
        {
            Me.rock += 600; if (Me.exotics > 0) { S.found.Add("exotics"); Me.helium += 40; Me.rare += 40; Me.ice += 40; S.found.AddRange(new[] { "ice", "helium", "rare" }); }
            foreach (var s in S.systems) for (int i = 0; i < s.bodies.Count; i++) s.bodies[i].known = SDef(s.id).bodies[i].home || s.bodies[i].colony != null || s.id != 0 && s.explored;
            if (S.tutorial && !S.tutEnd && S.tutPhase > 4) { Me.ice += 60; Me.helium += 60; }
        }
        static readonly string[][] Steps1 =
        {
            new[] { "move", "turn", "select", "send" }, new[] { "power", "mines", "stores", "city", "speed" }, new[] { "lab", "choose", "learn" }, new[] { "works", "tanks", "box", "raid" },
            new[] { "launch", "sol", "yard", "wait", "design", "ready", "settle" }, new[] { "map", "sail", "arrive", "chart", "alarm", "all", "attack", "win" }
        };
        static readonly string[][] Steps3 =
        {
            new[] { "move", "turn", "select", "send" }, new[] { "wind", "mines", "quarry", "stores", "homes", "speed" }, new[] { "school", "choose", "learn", "graduate" }, new[] { "works", "tanks", "box", "raid" },
            new[] { "launch", "sol", "yard", "wait", "barge", "digmoon", "survey", "load", "design", "ready", "settle", "base", "module" }, new[] { "map", "sail", "arrive", "chart", "alarm", "all", "attack", "win" }
        };
        static readonly string[][] Steps2 =
        {
            new[] { "move", "turn", "select", "send" }, new[] { "power", "mines", "quarry", "stores", "city", "speed" }, new[] { "lab", "choose", "learn" }, new[] { "works", "tanks", "box", "raid" },
            new[] { "launch", "sol", "yard", "wait", "barge", "digmoon", "survey", "load", "design", "ready", "settle" }, new[] { "map", "sail", "arrive", "chart", "alarm", "all", "attack", "win" }
        };
    }
}
