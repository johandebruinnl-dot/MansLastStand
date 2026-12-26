using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using MLS.Sim;

// Plays many whole games with the scripted average player and reports how they went.
// usage: SimBench <data folder> [games] [difficulty] [-v] [-pace n]
static class Program
{
    static int Main(string[] a)
    {
        string dir = a[0]; int games = a.Length > 1 ? int.Parse(a[1]) : 10; string diff = a.Length > 2 ? a[2] : "Normal"; bool v = a.Contains("-v"); int pi = Array.IndexOf(a, "-pace"); float pace = pi > 0 ? float.Parse(a[pi + 1], System.Globalization.CultureInfo.InvariantCulture) : 5;
        var db = Database.Load(n => File.ReadAllText(Path.Combine(dir, n + ".json"))); int ai = Array.IndexOf(a, "-armada"); if (ai > 0) db.balance.difficulty[diff].armada = float.Parse(a[ai + 1], System.Globalization.CultureInfo.InvariantCulture); int no = Array.IndexOf(a, "-noise"); if (no > 0) db.balance.noise = float.Parse(a[no + 1], System.Globalization.CultureInfo.InvariantCulture); Rude = a.Contains("-rude"); Greedy = a.Contains("-greedy"); if (a.Contains("-long")) Limit = 9000; var res = new List<Game>(); var sw = System.Diagnostics.Stopwatch.StartNew();
        if (a.Contains("-test")) { int only = Array.IndexOf(a, "-part"); if (only >= 0) Tests.Only = a[only + 1]; return Tests.Run(db); }
        int li = Array.IndexOf(a, "-lands"); if (li > 0) { Lands(db, a[li + 1], int.Parse(a[li + 2]), int.Parse(a[li + 3])); return 0; }
        if (a.Contains("-ships")) { Ships(db); return 0; }
        int sv = Array.IndexOf(a, "-saves"); if (sv > 0) { Saves(db, a[sv + 1], a[sv + 2]); return 0; }
        if (v) { Run(db, diff, 1, pace, true); return 0; }
        Parallel.For(1, games + 1, i => { var g = Run(db, diff, i, pace, false); lock (res) res.Add(g); });
        int won = res.Count(g => g.S.chapter > 1); Console.WriteLine($"{diff}: {won}/{games} beat the armada ({100 * won / games}%), {res.Count(g => g.S.chapter > 2)} opened the last door, {res.Count(g => g.S.landing)} with a landing, {sw.Elapsed.TotalSeconds:0} s");
        foreach (var k in new[] { "era2", "built:lab", "wave1_1", "built:factory", "era3", "era4", "built:spaceport", "yard", "ship1", "known1", "load1", "load3", "found:exotics", "level2", "level3", "colony1", "module1", "module5", "city", "deal", "tech:alloys", "tech:starsteel", "tech:lattice", "era5", "tech:warp", "charted2", "trade3", "era6", "tech:cruisers", "armada1", "sign1", "tech:oldstone", "sign4", "tech:address", "door", "walk", "galaxy1", "found:glass", "chapter2", "era7", "great", "sign5", "galaxy2", "found:amber", "bloom1", "bloom4", "sign7", "strike1", "strike2", "strike4", "strikelost", "tech:lastdoor", "end" }) { var t = res.Where(g => g.S.marks.ContainsKey(k)).Select(g => g.S.marks[k]).OrderBy(x => x).ToList(); if (t.Count > 0) Console.WriteLine($"  {k,-16} {t.Count,3}x  median {t[t.Count / 2] / 60:0.0} min   ({t[0] / 60:0.0} - {t[^1] / 60:0.0})"); }
        Console.WriteLine($"  buildings lost (median) {Med(res, "bl")}, units lost {Med(res, "ul")}, ships lost {Med2(res, g => g.S.shipsLost)}, colonies {Med2(res, g => g.ColonyCount(0))}, battles won {Med2(res, g => g.S.battlesWon)}, waves beaten in space {Med2(res, g => g.S.wavesBeaten)}, deals {Med2(res, g => g.S.city.deals)}, techs {Med2(res, g => g.S.techs.Count)}, goods from space (median) {string.Join(", ", Enumerable.Range(4, 4).Select(k => Goods.Name[k] + " " + Med2(res, g => g.Me[k])))}, strength at Sol when the armada sails {Med(res, "solAtArmada")}");
        Console.WriteLine($"  chapter two: strikes {Med2(res, g => g.R.strikes)}, lost {Med2(res, g => g.S.marks.ContainsKey("strikelost") ? 1 : 0)}, elders friendly {Med2(res, g => g.S.chapter > 1 ? (g.ElderFriend(1) ? 1 : 0) + (g.ElderFriend(2) ? 1 : 0) : 0)}, green worlds {Med2(res, g => g.Blooms)}, glass and amber {Med2(res, g => g.Me.glass)} {Med2(res, g => g.Me.amber)}, science a second {Med2(res, g => g.ScienceRate)}\n  stars seen {Med2(res, g => g.S.systems.Count(s => s.visited))}, peoples met {Med2(res, g => g.S.factions.Count(f => f.met))}, treaties {Med2(res, g => g.S.factions.Count(f => f.trade || f.pact || f.ally))}, allies {Med2(res, g => g.S.factions.Count(f => f.ally))}, embassies {Med2(res, g => g.Embassies)}, secrets {Med2(res, g => g.S.secrets.Count)}, wars {Med2(res, g => g.S.marks.Keys.Count(k => k.StartsWith("war") && !k.StartsWith("wave")))}, peace {Med2(res, g => g.S.marks.Keys.Count(k => k.StartsWith("peace")))}, agents {Med2(res, g => g.S.agents.Count)}, armada delayed {Med2(res, g => g.S.marks.Keys.Count(k => k.StartsWith("delay")))} times");
        foreach (var g in res.Where(g => g.S.chapter < 2).OrderBy(g => g.S.seed)) Console.WriteLine($"  lost seed {g.S.seed} at {g.S.time / 60:0.0} min, waves beaten {g.S.wavesBeaten}, landed {g.S.landed}: {g.S.resultText}");
        foreach (var g in res.Where(g => g.S.chapter == 2 && Limit > 8000).OrderBy(g => g.S.seed)) Console.WriteLine($"  not finished seed {g.S.seed} at {g.S.time / 60:0.0} min: goal {g.Objective?.id}, great ring {g.R.great:0.00}, research {g.S.research}, metal {g.Me.metal:0} ({g.MetalRate:0.0}) credits {g.Me.credits:0} ({g.CreditRate:0.0}) rock {g.Me.rock:0} exotics {g.Me.exotics:0} glass {g.Me.glass:0}, buildings {g.S.buildings.Count(b => b.faction == 0)}, soldiers {g.S.units.Count(u => u.faction == 0)}, strangers on Earth {string.Join(" ", g.S.units.Where(u => u.faction > 2).GroupBy(u => u.type).Select(q => q.Count() + " " + q.Key))}; {string.Join(" | ", g.S.messages.Skip(Math.Max(0, g.S.messages.Count - 4)).Select(m => m.text))}");
        return 0;
    }
    /// <summary>-saves folder prefix: writes games of this version at several moments, to test with a later version that nobody loses a world.</summary>
    static void Saves(Database db, string to, string pre)
    {
        Parallel.ForEach(new[] { ("Easy", 11), ("Normal", 3), ("Hard", 5), ("Hard", 9) }, q =>
        {
            var g = Game.New(db, q.Item1, q.Item2); var b = new Bot(g, 5, q.Item2); var at = new List<float> { 90, 900, 1500, 2200, 2900, 3400, 4500 }; bool land = false; void Put(string n) => File.WriteAllText(Path.Combine(to, $"{pre}-{q.Item1.ToLower()}-{n}.json"), g.Save());
            while (!g.Over && g.S.time < 4600) { g.Advance(0.5f); b.Update(); g.Events.Clear(); if (g.S.battle != null) continue; if (at.Count > 0 && g.S.time >= at[0]) { Put(q.Item2 + $"{at[0]:0000}"); at.RemoveAt(0); } if (!land && g.S.units.Any(u => u.faction == 6)) { land = true; Put(q.Item2 + "land"); } }
        });
    }
    static double Limit = 3700; static bool Greedy, Rude; // starts a war with everybody it meets, two at a time
    static void Inc(Game g, string k) { g.S.marks.TryGetValue(k, out var o); g.S.marks[k] = o + 1; }
    static string Med(List<Game> r, string k) => Med2(r, g => g.S.marks.TryGetValue(k, out var v) ? v : 0);
    static string Med2(List<Game> r, Func<Game, float> f) { var l = r.Select(f).OrderBy(x => x).ToList(); return $"{l[l.Count / 2]:0} ({l[0]:0}-{l[^1]:0})"; }
    /// <summary>-lands folder first count: draws the lands of these seeds as small pictures, and says what they are.</summary>
    static void Lands(Database db, string to, int first, int count)
    {
        var said = new string[count]; Parallel.For(0, count, i =>
        {
            int seed = first + i; var sw = System.Diagnostics.Stopwatch.StartNew(); var h = Game.HomeOf(db, seed); var m = new WorldMap(h.land); double t = sw.Elapsed.TotalMilliseconds; const int n = 200; var px = new byte[n * n * 3]; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                var c = WorldMap.Center(x, n - 1 - y); float a = m.Height(c.x, c.y), lit = 0.75f + (m.Height(c.x - 3, c.y) - a) * 0.09f + (m.Height(c.x, c.y + 3) - a) * 0.09f; float r, g, b; if (a < 0.6f) { float d = Math.Clamp(1 + a / 9, 0, 1); r = 25 + 40 * d; g = 60 + 90 * d; b = 110 + 70 * d; } else { bool dr = m.Drivable(x, n - 1 - y), bu = m.Buildable(x, n - 1 - y); r = bu ? 120 : dr ? 150 : 120; g = bu ? 165 : dr ? 145 : 105; b = bu ? 85 : dr ? 95 : 95; if (a > 40) r = g = b = 215; if (dr && !m.Reachable(c)) { r = 205; g = 120; b = 190; } r *= lit; g *= lit; b *= lit; }
                foreach (var q in m.deposits) if (V2.Dist(q, c) < 5) { r = 255; g = 150; b = 30; } foreach (var q in m.rocks) if (V2.Dist(q, c) < 5) { r = 90; g = 70; b = 60; } for (int k = 0; k < 3; k++) if (V2.Dist(m.Bases[k], c) < 11) { r = k == 0 ? 20 : 230; g = k == 1 ? 30 : k == 0 ? 90 : 200; b = k == 0 ? 255 : 20; } int o = (y * n + x) * 3; px[o] = (byte)Math.Clamp(r, 0, 255); px[o + 1] = (byte)Math.Clamp(g, 0, 255); px[o + 2] = (byte)Math.Clamp(b, 0, 255);
            }
            using (var f = File.Create(Path.Combine(to, $"land{seed:0000}.ppm"))) { f.Write(System.Text.Encoding.ASCII.GetBytes($"P6\n{n} {n}\n255\n")); f.Write(px); } var p = new Pathfinder(m); float Len(int u, int v) { var l = p.Find(m.Bases[u], m.Bases[v]); float s = 0; for (int k = 1; k < l.Count; k++) s += V2.Dist(l[k - 1], l[k]); return s; } int land = 0; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) if (m.Drivable(x, y)) land++;
            said[i] = $"{seed,5} {h.world,-14} {h.climate,-8} {m.shape,-8} tries {m.Tries} {t,4:0} ms  roads {Len(0, 1),4:0} {Len(0, 2),4:0} {Len(1, 2),4:0}  room {m.Room(m.Bases[0]),4} {m.Room(m.Bases[1]),4} {m.Room(m.Bases[2]),4}  metal {m.deposits.Count} rock {m.rocks.Count}  land {land / 400}%";
        }); foreach (var s in said) Console.WriteLine(s);
    }
    static void Ships(Database db)
    {
        var g = Game.New(db, "Normal", 1);
        foreach (int era in new[] { 4, 5, 6 })
        {
            foreach (var t in db.techs) if (t.era <= era && !g.S.techs.Contains(t.id)) g.S.techs.Add(t.id); g = Game.Load(db, g.Save()); Console.WriteLine("--- everything up to era " + era);
            foreach (var h in g.Hulls) foreach (var role in h.id == "pathfinder" ? new[] { "colony", "explore" } : new[] { "war" }) { var p = g.AutoFit(h.id, role); var s = ShipStats.Of(db, h.id, p); Console.WriteLine($"{h.id,-12} {role,-7} strength {s.strength,5:0} dps {s.dps,4:0} hp {s.hp,5:0} sh {s.shield,5:0} spd {s.speed,3:0} pow {s.powerUsed}/{s.powerMade}  cost m{s.cost.metal} c{s.cost.credits} p{s.cost.parts} x{s.cost.exotics} t{s.time:0}  {s.problem} [{string.Join(",", p)}]"); }
            Console.WriteLine($"platform strength {g.PlatformStats().strength:0}");
        }
        foreach (var d in g.S.designs) Console.WriteLine($"{g.FDef(d.faction).@short,-10} {d.name,-26} {g.Stats(d.id).strength:0}");
    }
    static Game Run(Database db, string diff, int seed, float pace, bool v)
    {
        var g = Game.New(db, diff, seed); var bot = new Bot(g, pace, seed) { greedy = Greedy }; double next = 0;
        while (!g.Over && g.S.time < Limit)
        {
            g.Advance(0.5f); bot.Update(); if (Rude && g.Wars < 2) foreach (var c in g.S.civs) if (g.Wars < 2 && !g.S.factions[c.id].war) g.Diplomacy(c.id, "war"); foreach (var e in g.Events) { if (e.type == "buildingDead" && e.faction == 0) Inc(g, "bl"); if (e.type == "unitDead" && e.faction == 0) Inc(g, "ul"); if (e.type == "armada" && !g.S.marks.ContainsKey("solAtArmada")) g.S.marks["solAtArmada"] = g.PlayerStrengthAt(0); } g.Events.Clear(); if (!v || g.S.time < next) continue; next += 180; if (Environment.GetEnvironmentVariable("MLSDBG") != null) Console.WriteLine("   fleets: " + string.Join(" | ", g.S.fleets.Where(f => f.faction == 0).Select(f => $"{f.name} role {f.role} sys {f.sys} n{f.ships.Count} col {f.colonize}")) + "  queue: " + string.Join(",", g.S.yard.queue.Select(q => g.DesignById(q.design).name + $" {q.progress:0.00}")) + "  techs: " + string.Join(",", g.S.techs.Skip(8)));
            Console.WriteLine($"{g.S.time / 60,5:0.0} m  metal {g.Me.metal,6:0} ({g.MetalRate:+0.0;-0.0})  cr {g.Me.credits,6:0} ({g.CreditRate:0.0})  parts {g.Me.parts,5:0} ({g.PartsRate:0.0})  rock {g.Me.rock,5:0} ({g.Flow.rock:0.0})  ice {g.Me.ice:0} he {g.Me.helium:0} rare {g.Me.rare:0} ex {g.Me.exotics:0} barges {g.S.fleets.Count(f=>f.faction==0&&g.IsBarge(f))}  sci {g.ScienceRate:0.0}  power {g.PowerMade():0}/{g.PowerUsed():0}  techs {g.S.techs.Count}  notice {g.R.notice[1]:0}/{g.R.notice[2]:0} teams {g.R.teams.Count} glass {g.Me.glass:0}/{g.Me.amber:0}  army {g.S.units.Count(u => u.faction == 0)}  V {g.S.units.Count(u => u.faction == 1)} M {g.S.units.Count(u => u.faction == 2)}  col {g.ColonyCount(0)}  fleet {g.S.fleets.Where(f => f.faction == 0).Sum(g.Strength):0}  sol {g.PlayerStrengthAt(0):0}  att {g.S.factions[2].attitude:0}/{g.S.factions[3].attitude:0}/{g.S.factions[4].attitude:0}");
            foreach (var m in g.S.messages.Where(m => m.time > next - 360 && m.time <= next - 180 && (m.kind == "alarm" || m.kind == "goal" || m.kind == "era" || m.kind == "warn"))) Console.WriteLine($"          {m.time / 60:0.0} [{m.kind}] {m.text}");
        }
        if (v) foreach (var m in g.S.messages.Skip(Math.Max(0, g.S.messages.Count - 14))) Console.WriteLine($"  {m.time / 60:0.0} [{m.kind}] {m.text}");
        if (v) Console.WriteLine($"RESULT {g.S.result} {g.S.resultText}  save size {g.Save().Length / 1024} KB"); return g;
    }
}
