using System;
using System.Collections.Generic;
using System.Linq;
using MLS.Sim;

/// <summary>Tests of the rules. Run with: bench.sh 0 x -test</summary>
static class Tests
{
    static int ok, bad;
    static void Is(bool c, string what) { if (c) System.Threading.Interlocked.Increment(ref ok); else { System.Threading.Interlocked.Increment(ref bad); Console.WriteLine("  FAILED: " + what); } }
    static void Learn(Game g, params string[] t) { foreach (var x in t) { g.QueueResearch(x); } for (int i = 0; i < 4000 && t.Any(x => !g.Has(x)); i++) { g.Me.science += 500; g.Advance(0.5f); if (g.S.pendingEvent != "") g.ChooseEvent(0); if (g.S.battle != null) g.AutoResolve(); if (g.S.research == "") foreach (var q in g.Db.techs) if (g.CanResearch(q.id)) { g.SetResearch(q.id); break; } } }
    static void Rich(Game g) { for (int k = 0; k < Goods.Count; k++) g.Me[k] = k < Goods.Ice ? 1e6f : 1e5f; }
    static V2 Spot(Game g, string b) { for (int r = 16; r < 70; r += 2) for (int k = 0; k < 40; k++) { var p = WorldMap.Bases[0] + V2.FromHeading(k * 0.157f) * r; if (g.PlacementProblem(b, p) == "") return p; } return default; }
    static void Run(Game g, float s) { for (float t = 0; t < s; t += 0.5f) { g.Advance(0.5f); if (g.S.battle != null) g.AutoResolve(); if (g.S.pendingEvent != "") g.ChooseEvent(0); } }

    /// <summary>The tutorial by hand, without pictures: every step must be possible with the commands a player has, and skipping must never leave a hole.</summary>
    /// <summary>Somebody finishes the tutorial and goes on in the same world: that has to be a whole game with an end.</summary>
    static void AfterTutorial(Database db)
    {
        int won = 0; var said = new List<string>(); object l = new object(); System.Threading.Tasks.Parallel.For(0, 4, i =>
        {
            var g = Game.NewTutorial(db, 11 + i); for (int k = 0; k < 60 && !g.S.tutEnd; k++) { g.TutSkip(); g.Events.Clear(); } g.EndTutorial(); double t0 = g.S.time; var b = new Bot(g, 5, 11 + i); int n = 0; while (!g.Over && g.S.time - t0 < 90 * 60 && n++ < 90000) { g.Advance(0.5f); b.Update(); g.Events.Clear(); } lock (l) { if (g.S.result == "won") won++; said.Add($"{(g.Over ? g.S.result == "won" ? "won" : "lost" : "no end")} after {(g.S.time - t0) / 60:0} min"); Is(g.Over, "the game after the tutorial comes to an end"); }
        });
        Is(won >= 2, "the game after the tutorial can be won"); Console.WriteLine("  after the tutorial, scripted player: " + string.Join(", ", said));
    }
    /// <summary>The owner got locked in on 26 December: everything learned, no exotics, no colony, and every ship the designer proposed asked for exotics.
    /// Now for every good from space and every state of knowledge: the designer proposes ships we have the goods for, and a barge never asks for anything from space.</summary>
    static void NoGoods(Database db)
    {
        var all = db.techs.Select(t => t.id).ToList(); var short_ = new List<float[]> { new[] { 0f, 0, 0, 0 }, new[] { 500f, 500, 500, 0 }, new[] { 500f, 500, 0, 500 }, new[] { 500f, 0, 500, 500 }, new[] { 0f, 500, 500, 500 }, new[] { 30f, 7, 20, 9 }, new[] { 60f, 60, 60, 60 }, new[] { 2000f, 2000, 2000, 2000 } };
        for (int n = 0; n <= all.Count; n++)
        {
            var g = Game.New(db, "Normal", 9); foreach (var t in db.techs.OrderBy(t => t.era).Take(n)) g.S.techs.Add(t.id); g = Game.Load(db, g.Save()); if (!g.Hulls.Any()) continue;
            foreach (var s in short_)
            {
                for (int k = 0; k < 4; k++) g.Me[Goods.Ice + k] = s[k]; string have = $"with {n} technologies and {string.Join("/", s)} from space";
                foreach (var role in new[] { "mine", "war", "explore", "colony" }) if (role != "colony" || g.Has("ecology")) foreach (var h in g.Hulls.Select(x => x.id).Append(g.FirstHull()).Distinct().ToList())
                {
                    var f = g.Fit(h, role); var st = ShipStats.Of(db, f.hull, f.parts, false, f.skin); string what = $"{have}: {role} from {h} becomes {f.hull} ({string.Join(" ", f.parts)}, metal {f.skin})";
                    bool enough = true; for (int k = Goods.Ice; k < Goods.Count; k++) if (st.cost[k] > g.Me[k] && !(role == "colony" && k == Goods.Ice && st.cost.ice == db.Component("colony").ice) && !(role == "explore" && k == Goods.Helium && st.cost.helium == db.Component("warpdrive").helium)) enough = false;
                    Is(st.problem == "" && st.powerUsed <= st.powerMade && g.Has(st.metal.tech) && st.parts.All(c => c == null || g.Has(c.tech)), "can fly " + what); Is(enough, "asks for more than there is " + what);
                    Is(role == "colony" ? st.colony : role == "explore" ? !g.Has("warp") || st.warp : role == "mine" ? st.drill > 0 && st.cargo > 30 && Enumerable.Range(4, 4).All(k => st.cost[k] == 0) : st.Warship, "can do its work " + what);
                }
            }
        }
        // a player with nothing at all still gets to space goods
        var z = Game.New(db, "Normal", 5); foreach (var t in db.techs) z.S.techs.Add(t.id); z = Game.Load(db, z.Save()); z.S.factions[1].waveTimer = z.S.factions[2].waveTimer = 1e6f; z.S.yard.ordered = z.S.yard.done = true; z.S.yard.level = 1; for (int k = 0; k < Goods.Count; k++) z.Me[k] = 0;
        Place(z, "quarry"); Is(!z.S.buildings.Any(b => b.type == "quarry"), "a quarry has a price"); Run(z, 90); Place(z, "quarry"); Is(z.S.buildings.Any(b => b.type == "quarry"), "a quarry needs no rock, only what the Command Center brings in"); foreach (var b in db.buildings) if (b.id == "quarry" || b.id == "mine") Is(Enumerable.Range(4, 4).All(k => b[k] == 0), b.name + " asks for nothing from space");
    }
    /// <summary>Copies of the owner's own games from before the barges: they have to open, and go on.</summary>
    static void OldSaves(Database db)
    {
        string file = System.IO.Path.Combine("D:/ClaudeCode/MansLastStand/tools/SimBench/saves", "stuck-no-exotics.json"); var o = Game.Load(db, System.IO.File.ReadAllText(file)); Is(o.S.tutorial && o.TutStep.id == "barge" && o.Me.exotics == 0 && o.Me.rock > 300, "the saved game now stands at the first barge: " + o.TutStep?.id); Is(o.S.systems[0].bodies.Count == db.galaxy[0].bodies.Count, "the asteroid fields are there"); string twice = o.Save(); Is(Game.Load(db, twice).Save() == twice, "an old game is brought up to date once");
        void Go(Func<bool> until, int s, string what) { bool ok_ = until(); for (int i = 0; i < s * 2 && !ok_; i++) { o.Advance(0.5f); o.TickTutorial(0.5f); ok_ = until(); } Is(ok_, what); } int moon = o.SDef(0).bodies.FindIndex(b => b.name == "Moon"); Is(o.SDef(0).bodies[moon].dig["ice"] > 0.2f, "there is ice on the Moon");
        var b0 = o.Fit("cruiser", "mine"); Go(() => o.OrderShip(o.SaveDesign("Mining Barge", b0.hull, b0.parts).id) == "", 200, "a barge is ordered in the stuck game"); Go(() => o.S.fleets.Any(f => f.faction == 0 && o.IsBarge(f)), 200, "it leaves the slipway"); Is(o.SendTo(o.S.fleets.First(f => o.IsBarge(f)).id, moon) == "", "it may fly to the Moon"); Go(() => o.TutStep.id == "design" && o.Me.ice >= 25, 300, "the first load brings the tutorial to the designer"); Is(o.Me.exotics > 1, "with exotics on board");
        var c0 = o.Fit("cruiser", "colony"); Go(() => o.OrderShip(o.SaveDesign("Hope", c0.hull, c0.parts, c0.skin).id) == "", 200, "the colony ship is ordered"); Go(() => o.S.fleets.Any(f => f.faction == 0 && f.role == "colony"), 200, "and built"); Is(o.Settle(o.S.fleets.First(f => f.role == "colony").id, moon) == "", "it may land on the Moon"); Go(() => o.ColonyCount(0) == 1 && o.S.tutPhase == 5, 300, "a colony on the Moon, and the tutorial goes on"); Console.WriteLine($"  the stuck game, a colony later: ice {o.Me.ice:0} helium {o.Me.helium:0} rare {o.Me.rare:0} exotics {o.Me.exotics:0}");
    }
    static void Barges(Database db)
    {
        var g = Game.New(db, "Normal", 5); foreach (var t in db.techs.Where(t => t.era <= 3 && t.id != "alloys")) g.S.techs.Add(t.id); g = Game.Load(db, g.Save()); g.S.factions[1].waveTimer = g.S.factions[2].waveTimer = 1e6f; g.S.yard.ordered = g.S.yard.done = true; g.S.yard.level = 3; Rich(g); for (int k = Goods.Ice; k < Goods.Count; k++) g.Me[k] = 0;
        int B(string n) => g.SDef(0).bodies.FindIndex(b => b.name == n); var d = g.Fit("barge", "mine"); var ds = g.SaveDesign("Mining Barge", d.hull, d.parts); for (int i = 0; i < 2; i++) Is(g.OrderShip(ds.id) == "", "order barge " + i); Run(g, 40); var barges = g.S.fleets.Where(f => f.faction == 0 && g.IsBarge(f)).ToList(); Is(barges.Count == 2 && barges.All(f => f.role == "mine"), "every barge flies alone"); var a = barges[0]; var b2 = barges[1];
        Is(!g.CanResearch("alloys") && g.NeedText(db.Tech("alloys")) != "", "exotic metals wait for the first exotics"); Is(!g.Found(Goods.Ice), "nobody has seen ice"); Is(g.SendTo(a.id, B("Earth")) != "", "digging in our own garden"); Is(g.SendTo(a.id, B("Moon")) == "" && a.leg == "out", "to the Moon"); Is(!g.S.systems[0].bodies[B("Moon")].known, "the Moon is a question mark"); Is(g.SendTo(b2.id, B("Venus")) == "", "a barge may look at Venus");
        for (int i = 0; i < 400 && a.trips < 1; i++) { g.Advance(0.5f); if (a.leg != "" && a.leg != "home") Is(a.load.Sum <= g.Hold(a) + 0.1f, "never more than the hold"); } Is(a.trips == 1 && g.S.systems[0].bodies[B("Moon")].known, "first load is home"); Is(Math.Abs(g.Me.ice + g.Me.helium + g.Me.rare + g.Me.exotics - 60 * 0.88f) < 2, $"a full load of 60 came in ({g.Me.ice + g.Me.helium + g.Me.rare + g.Me.exotics:0} from space)"); Is(g.Found(Goods.Exotics) && g.CanResearch("alloys"), "exotics in hand: exotic metals can be studied");
        Is(g.S.systems[0].bodies[B("Venus")].known && b2.goal < 0, "nothing on Venus, the barge asks for orders"); Is(g.SendTo(b2.id, B("Venus")) != "", "and does not go again"); Is(g.SendTo(b2.id, B("Hilda Field")) == "", "to the asteroids"); float x0 = g.Me.exotics; Run(g, 160); Is(a.trips >= 3, "the Moon barge goes round by itself: " + a.trips); Is(b2.trips >= 1 && g.Me.exotics > x0 + 25, $"asteroids give exotics ({g.Me.exotics - x0:0})");
        g.S.systems[0].bodies[B("Moon")].dug = 1e6f; Is(Math.Abs(g.Richness(0, B("Moon")) - 0.35f) < 0.001f, "the Moon never runs dry"); Is(g.SendTo(a.id, B("Mars")) == "", "new orders under way"); Run(g, 60); Is(a.goal == B("Mars") && g.S.systems[0].bodies[B("Mars")].known, "the barge went to Mars"); g.CallHome(a.id); Run(g, 40); Is(a.leg == "" && a.site == -1 && a.load.Sum == 0, "called home and unloaded"); string js = g.Save(); Is(Game.Load(db, js).Save() == js, "barges come back from a saved game");
        Is(g.Me.exotics > 0 && ShipStats.Of(db, "corvette", new List<string>(), false, 1).hp > ShipStats.Of(db, "corvette", new List<string>()).hp * 1.2f, "exotic alloy makes a stronger hull"); var sk = g.SaveDesign("Skin", "corvette", g.AutoFit("corvette", "war"), 1); Is(g.ShipProblem(sk.id).Contains("Exotic Metals"), "which has to be invented first");
    }
    static void Levels(Database db)
    {
        var g = Game.New(db, "Normal", 5); g.S.factions[1].waveTimer = g.S.factions[2].waveTimer = 1e6f; Rich(g); for (int i = 0; i < 3; i++) { Place(g, "power_coal"); Run(g, 20); } Place(g, "mine"); Place(g, "quarry"); Run(g, 30); var m = g.S.buildings.First(b => b.faction == 0 && b.type == "mine"); var q = g.S.buildings.First(b => b.faction == 0 && b.type == "quarry"); float rock = g.Flow.rock, metal = g.Flow.metal; Is(rock > 1.8f, $"the quarry gives rock ({rock:0.0})"); Is(g.UpgradeProblem(m.id).StartsWith("Research"), "level 2 asks for knowledge"); foreach (var t in db.techs) if (!g.Has(t.id)) g.S.techs.Add(t.id); g = Game.Load(db, g.Save()); m = g.BuildingById(m.id); q = g.BuildingById(q.id);
        for (int l = 2; l <= 3; l++) { Rich(g); Is(g.Upgrade(m.id) == "" && g.Upgrade(q.id) == "", "go to level " + l); Is(g.Upgrade(m.id) != "", "not twice at the same time"); Run(g, 60); Is(m.level == l && q.level == l, "level " + l + " is ready"); } Is(g.Upgrade(m.id) != "", "there is no level 4"); g.Advance(1); Is(g.Flow.metal > metal * 1.5f && g.Flow.rock > rock * 2.2f, $"level 3 gives more: metal {metal:0.0} to {g.Flow.metal:0.0}, rock {rock:0.0} to {g.Flow.rock:0.0}"); Is(g.LevelName(m) == "Robot Mine", "it has a name");
        foreach (var b in db.buildings) foreach (var l in b.levels) Is(db.techs.Any(t => t.id == l.tech) && l.mult > 1 && l.name != "", "level of " + b.id);
    }
    static void ResearchLine(Database db)
    {
        var g = Game.New(db, "Normal", 3); g.ClickResearch("metallurgy"); Is(g.S.research == "metallurgy", "first click starts the study"); g.ClickResearch("ballistics"); Is(g.S.research == "metallurgy" && g.S.researchQueue.SequenceEqual(new[] { "ballistics" }), "second technology goes in line"); g.S.researchProgress = 20; float sc = g.Me.science; g.ClickResearch("ballistics"); Is(g.S.research == "ballistics" && g.S.researchQueue.SequenceEqual(new[] { "metallurgy" }), "a click on one in line does it first, the other comes next"); Is(System.Math.Abs(g.Me.science - sc - 20) < 0.01f, "nothing learned is lost"); g.ClickResearch("ballistics"); Is(g.S.research == "ballistics" && g.S.researchQueue.Count == 1, "a click on the current study changes nothing");
        var s = Game.NewTutorial(db, 4); for (int i = 0; i < 4; i++) s.TutSkipPhase(); Is(s.S.tutPhase == 4 && !s.S.messages.Any(m => m.text.Contains("coming to our base")) && !s.Events.Any(e => e.type == "warnAttack"), "a skipped raid gives no alarm");
        Learn(g, "metallurgy", "ballistics"); Is(g.Has("metallurgy") && g.Has("ballistics"), "both are learned");
    }
    static void Tutorial(Database db)
    {
        var known = new HashSet<string> { "next", "mark", "see", "reach", "started", "learning", "raidover", "ordered", "bargeordered", "bargesent", "seen", "loads", "field", "colonyship", "colonyready", "sailing", "charted", "fought", "building", "unit", "techs", "shipyard", "colonies", "explored" };
        foreach (var p in db.tutorial.phases) { Is(p.title != "" && p.text != "" && p.steps.Count > 0, "phase has words: " + p.id); foreach (var s in p.steps) { Is(s.title != "" && s.text != "" && s.check.Split('|', '+').All(c => known.Contains(c.Split(':')[0])), "step is complete: " + s.id); foreach (var c in s.check.Split('|', '+')) if (c.StartsWith("building:")) Is(db.buildings.Any(b => b.id == c.Split(':')[1]), "building exists: " + c); } }
        // everything skipped, saved and loaded between all steps
        var g = Game.NewTutorial(db, 3); int n = 0, all = db.tutorial.phases.Sum(p => p.steps.Count); while (!g.S.tutEnd && n < 100) { int a = g.S.tutPhase * 100 + g.S.tutStep; if (g.S.battle == null) { string s = g.Save(); g = Game.Load(db, s); Is(g.Save() == s, "tutorial save comes back the same at " + g.TutStep.id); } g.TutSkip(); n++; Is(g.S.tutEnd || g.S.tutPhase * 100 + g.S.tutStep > a, "skip goes on"); for (int k = 0; k < 20; k++) g.Advance(0.1f); }
        Is(n == all, $"every step skipped once: {n} of {all}"); Is(g.S.yard.done && g.ColonyCount(0) == 1 && g.Has("warp") && g.S.buildings.Count(b => b.faction == 0) > 12, "after skipping there is a city, a yard and a colony"); Is(!g.S.signal && !g.S.armadaLaunched, "no armada during the tutorial"); Is(!g.Over, "the tutorial can not be lost");
        double t0 = g.S.time; g.EndTutorial(); Is(!g.S.tutorial && g.TutStep == null && Math.Abs(g.ArmadaIn - g.Diff.armadaTime) < 1, "the great clock starts after the tutorial"); Is(g.Objective != null && !g.Check(g.Objective.check), "the next goal is one that is not done yet: " + g.Objective?.id); for (int k = 0; k < 6000 && !g.Over; k++) { g.Advance(0.1f); if (g.S.battle != null) g.AutoResolve(); if (g.S.pendingEvent != "") g.ChooseEvent(0); } Is(g.S.signal, "the Sarrakh answer after the tutorial"); Is(!g.Over, "ten minutes later the world still stands");
        // played with the commands of a player
        g = Game.NewTutorial(db, 9); var screen = new HashSet<string>(); g.Sees = screen.Contains; string last = ""; double at = 0, real = 0; var slow = new List<string>();
        for (; real < 1800 && !g.S.tutEnd; real += 0.1)
        {
            var s = g.TutStep; if (s.id != last) { if (last != "") slow.Add($"{last} {real - at:0}"); last = s.id; at = real; }
            if (real - at > 1.5 && (int)(real * 10) % 10 == 0) switch (s.id)
            {
                case "move": g.TutMark("cam_move"); break; case "turn": g.TutMark("cam_zoom"); g.TutMark("cam_turn"); break; case "select": screen.Add("scout"); break; case "stores": g.TutNext(); break; case "speed": screen.Add("fast"); break;
                case "send": g.Command(g.S.units.Where(u => u.faction == 0 && u.type == "scout").Select(u => u.id).ToList(), Order.Move, g.S.tutSpot); break;
                case "power": case "mines": case "quarry": case "city": case "lab": case "works": case "launch": { string b = s.check.Split(':')[1]; int want = int.Parse(s.check.Split(':')[2]); if (g.S.buildings.Count(x => x.faction == 0 && x.type == b) < want && g.BuildProblem(b) == "") Place(g, b); break; }
                case "choose": g.SetResearch("metallurgy"); break; case "learn": g.QueueResearch("ballistics"); break;
                case "tanks": { var w = g.S.buildings.First(b => b.faction == 0 && b.type == "works"); if (g.S.units.Count(u => u.faction == 0 && u.type == "tank") + w.queue.Count < 3) g.Train(w.id, "tank"); break; }
                case "box": screen.Add("tanks"); break; case "raid": g.Command(g.S.units.Where(u => u.faction == 0 && u.type == "tank").Select(u => u.id).ToList(), Order.AttackMove, g.S.tutSpot); break;
                case "sol": screen.Add("system"); break; case "yard": g.OrderYard(); break; case "barge": { var b = g.Fit("barge", "mine"); if (g.S.yard.queue.Count == 0) g.OrderShip(g.SaveDesign("Mining Barge", b.hull, b.parts, b.skin).id); break; }
                case "digmoon": { var f = g.S.fleets.FirstOrDefault(x => x.faction == 0 && g.IsBarge(x)); if (f != null) Is(g.SendTo(f.id, db.galaxy[0].bodies.FindIndex(b => b.name == "Moon")) == "", "the barge flies to the Moon"); break; }
                case "design": { var b = g.Fit("pathfinder", "colony"); g.OrderShip(g.SaveDesign("Settler", b.hull, b.parts, b.skin).id); break; }
                case "settle": { var f = g.S.fleets.First(x => x.faction == 0 && x.ships.Any(q => g.Stats(q.design).colony)); if (f.colonize < 0) Is(g.Settle(f.id, db.galaxy[0].bodies.FindIndex(b => b.name == "Moon")) == "", "the Moon can be settled"); break; }
                case "map": screen.Add("galaxy"); break; case "sail": { var f = g.S.fleets.First(x => x.name == "Far Horizon"); Is(g.MoveFleet(f.id, db.galaxy[0].links[0]) == "", "the Far Horizon can leave"); break; } case "chart": if (g.S.pendingEvent != "") g.ChooseEvent(0); break;
                case "alarm": screen.Add("battle"); break; case "all": screen.Add("allships"); break; case "attack": screen.Add("attack"); break; case "win": if (g.S.battle != null) { var sim = g.AutoResolve(); Is(sim.Winner == 0, "the raiders are beaten"); } break;
            }
            g.TickTutorial(0.1f); g.Advance(0.1f);
        }
        Is(g.S.tutEnd, "the tutorial can be played to the end, stopped at " + last); Console.WriteLine($"  tutorial played in {real / 60:0.0} min of its own time; slowest steps: {string.Join(", ", slow.OrderByDescending(x => double.Parse(x.Split(' ')[1])).Take(7))}");
        var h = Game.New(db, "Normal", 3); Is(!h.S.tutorial && h.TutStep == null, "a normal game has no tutorial"); h.TickTutorial(1); Is(h.S.marks.Keys.All(k => !k.StartsWith("tut:")), "and is not touched by it");
        var st = Game.Stage(db); Is(st.S.buildings.Count(b => b.faction == 0) > 14 && st.S.buildings.Any(b => b.type == "spaceport"), $"the film set has a city ({st.S.buildings.Count(b => b.faction == 0)} buildings)"); st.StageMarch(); Is(Game.StageBattle(db).S.battle != null, "the film set has a battle");
    }
    static void Place(Game g, string type)
    {
        var home = WorldMap.Bases[0]; if (g.Ground(g.Db.Building(type)) != null) { foreach (var q in g.Ground(g.Db.Building(type)).OrderBy(q => V2.Dist(q, home))) if (g.Build(type, q) == "") return; return; }
        for (int i = 0; i < 160; i++) if (g.Build(type, home + V2.FromHeading(i * 0.7f) * (20 + i * 0.35f)) == "") return;
    }
    /// <summary>All parts at the same time; each has its own game.</summary>
    public static int Run(Database db)
    {
        System.Threading.Tasks.Parallel.Invoke(() => Part("rules", () => Rules(db)), () => Part("research", () => ResearchLine(db)), () => Part("goods", () => NoGoods(db)), () => Part("old saves", () => OldSaves(db)), () => Part("barges", () => Barges(db)), () => Part("levels", () => Levels(db)), () => Part("after the tutorial", () => AfterTutorial(db)), () => Part("tutorial", () => Tutorial(db)));
        Console.WriteLine($"{ok} checks passed, {bad} failed"); return bad == 0 ? 0 : 1;
    }
    static void Part(string name, Action a) { try { a(); } catch (Exception e) { Is(false, name + " broke off: " + e.Message + " " + e.StackTrace.Split('\n')[0].Trim() + " " + e.StackTrace.Split('\n').FirstOrDefault(x => x.Contains("Tests."))?.Trim()); } }
    static void Rules(Database db)
    {
        var g = Game.New(db, "Normal", 3);
        g.S.factions[1].waveTimer = g.S.factions[2].waveTimer = 1e6f; // no visitors during the test
        // data
        foreach (var t in db.techs) Is(t.req.All(r => db.Tech(r).era <= t.era), "tech " + t.id + " needs something from a later era");
        foreach (var b in db.buildings) Is(b.tech == "" || db.techs.Any(t => t.id == b.tech), "building " + b.id);
        foreach (var o in db.objectives) { bool fine = true; try { g.Check(o.check); } catch { fine = false; } Is(fine, "objective " + o.id); }
        // map
        for (int a = 0; a < 3; a++) for (int b = a + 1; b < 3; b++) { var p = g.Paths.Find(WorldMap.Bases[a] + new V2(16, 16), WorldMap.Bases[b] + new V2(16, 16)); Is(V2.Dist(p[p.Count - 1], WorldMap.Bases[b] + new V2(16, 16)) < 12, $"no road from base {a} to base {b}"); }
        foreach (int f in new[] { 0, 1, 2 }) Is(g.Map.deposits.Count(d => V2.Dist(d, WorldMap.Bases[f]) < 112) >= 4, "base " + f + " has too few deposits"); Is(g.Map.deposits.Count >= 20, "deposits " + g.Map.deposits.Count); foreach (int f in new[] { 0, 1, 2 }) Is(g.Map.rocks.Count(d => V2.Dist(d, WorldMap.Bases[f]) < 75) >= 2, "base " + f + " has too few rocks"); Is(g.Map.rocks.Count >= 16, "rocks " + g.Map.rocks.Count); foreach (var q in g.Map.rocks) Is(g.Map.deposits.All(d => V2.Dist(d, q) >= 22), "rock on top of metal");
        // building rules
        Is(g.Build("factory", Spot(g, "habitat")) != "", "a plant without research"); Is(g.Build("mine", Spot(g, "habitat")) != "", "a mine without a deposit"); float m0 = g.Me.metal; var at = Spot(g, "power_coal"); Is(g.Build("power_coal", at) == "", "coal power"); Is(Math.Abs(m0 - g.Me.metal - db.Building("power_coal").metal) < 0.1f, "price paid"); Is(g.PlacementProblem("lab", at) != "", "two buildings on one spot");
        Run(g, 14); Is(g.Check("building:power_coal:1"), "coal power finished"); Is(g.S.objective == 1, "first objective"); var pb = g.S.buildings.Last(b => b.faction == 0); float before = g.Me.metal; g.Sell(pb.id); Is(g.Me.metal > before && g.BuildingById(pb.id) == null, "sell");
        // research, eras
        Is(!g.EraOpen(3) && !g.CanResearch("orbital"), "space age closed at the start"); Learn(g, "orbital"); Is(g.Has("rocketry") && g.Has("computing"), "queue learns what is needed first");
        // ships
        Rich(g); Learn(g, "spacecraft", "ecology", "ion", "missiles", "warp", "xeno"); Is(g.OrderYard() != "", "a yard without a launch complex"); Rich(g); Is(g.Build("spaceport", Spot(g, "spaceport")) == "", "launch complex"); for (int i = 0; i < 3; i++) { Rich(g); g.Build("power_coal", Spot(g, "power_coal")); Run(g, 30); } Run(g, 60); Is(g.Me.launched, "launched"); Rich(g); Is(g.OrderYard() == "", "order the yard"); Run(g, 60); Is(g.S.yard.done, "yard done");
        foreach (var h in g.Hulls.Where(x => x.id != "barge").ToList()) foreach (var role in new[] { "war", "colony", "explore" }) Is(ShipStats.Of(db, h.id, g.AutoFit(h.id, role)).problem == "", $"auto design {h.id} {role}: {ShipStats.Of(db, h.id, g.AutoFit(h.id, role)).problem}");
        var bare = ShipStats.Of(db, "corvette", new List<string> { "railgun", "railgun", "railgun", "", "", "fuelcell" }); Is(bare.problem != "", "a ship without engine"); var weak = ShipStats.Of(db, "corvette", new List<string> { "railgun", "railgun", "railgun", "chemical", "chemical", "fuelcell" }); Is(weak.problem.StartsWith("Short"), "too little power");
        Rich(g); var col = g.SaveDesign("Ark", "pathfinder", g.AutoFit("pathfinder", "colony")); Is(g.OrderShip(col.id) == "", "order ark"); Run(g, 60); var ark = g.S.fleets.FirstOrDefault(f => f.faction == 0 && f.role == "colony"); Is(ark != null, "ark built"); Is(g.Settle(ark.id, 1) != "", "settling Venus"); Is(g.Settle(ark.id, 4) != "", "settling a world nobody has seen"); g.S.systems[0].bodies[4].known = true; Is(g.Settle(ark.id, 4) == "", "settling Mars"); Run(g, 16); Is(g.ColonyCount(0) == 1 && g.S.systems[0].bodies[4].colony != null, "Mars colony");
        var war = g.SaveDesign("Guard", "corvette", g.AutoFit("corvette", "war")); for (int i = 0; i < 6; i++) { Rich(g); g.OrderShip(war.id); } Run(g, 220); var home = g.S.fleets.First(f => f.role == "home"); Is(home.ships.Count >= 6, "home fleet"); var part = g.Split(home.id, home.ships.Take(2).Select(s => s.id).ToList()); Is(part != null && part.ships.Count == 2, "split"); g.Merge(home.id, part.id); Is(home.ships.Count >= 6 && g.FleetById(part.id) == null, "merge");
        var again = g.SaveDesign("Guard", "corvette", new List<string> { "autocannon", "autocannon", "autocannon", "chemical", "chemical", "fuelcell", "plate", "" }); Is(again.id != war.id && g.S.designs.Any(d => d.id == war.id && d.retired), "a new version keeps the old one for ships in service");
        // travel, contact, save
        foreach (var s in db.galaxy) if (s.id != 0) Is(g.Route(0, s.id).Count > 0, "no route to " + s.name); Is(g.MoveFleet(home.id, 1) == "", "send fleet"); Run(g, g.RouteTime(0, 1) + 2); if (home.sys != 1) Console.WriteLine($"   home at {home.sys} progress {home.progress} path {home.path.Count} ships {home.ships.Count} time {g.S.time} over {g.S.result} last: {g.S.messages.Last().text}"); Is(home.sys == 1 && g.S.systems[1].visited, "arrived at Alpha Centauri");
        string json = g.Save(); var h2 = Game.Load(db, json); Is(h2.Save() == json, "save and load give the same state"); g.Advance(20); h2.Advance(20); Is(Math.Abs(g.Me.metal - h2.Me.metal) < 1 && g.S.units.Count == h2.S.units.Count, "a loaded game goes on the same way");
        // battles
        var sim = new BattleSim(db, new Rng(5)); var big = ShipStats.Of(db, "cruiser", g.S.designs.First(d => d.name == "Tyrant").parts, true); var small = ShipStats.Of(db, "corvette", war.parts, true); sim.Add(0, 0, 1, 1, big, "Big", 1); sim.Add(1, 5, 2, 2, small, "Small", 1); sim.Begin(); while (!sim.Finished) sim.Step(0.1f); Is(sim.Winner == 0, "a cruiser loses to a corvette"); Is(sim.Time < 200, "that battle took " + sim.Time);
        int first = 0; for (int i = 0; i < 40; i++) { var even = new BattleSim(db, new Rng((uint)(i + 1) * 97)); for (int k = 0; k < 4; k++) { even.Add(0, 0, k, 1, small, "A", 1); even.Add(1, 5, k, 2, small, "B", 1); } even.Begin(); while (!even.Finished) even.Step(0.1f); if (even.Winner == 0) first++; } Is(first > 8 && first < 32, "equal fleets, side one won " + first + " of 40");
        // peace
        g.S.factions[2].attitude = 40; Is(g.Diplomacy(2, "pact") == "" && !g.Hostile(0, 2), "peace with Meridian"); Is(g.Diplomacy(1, "pact") != "", "Volkar signs too easily");
        
    }
}
