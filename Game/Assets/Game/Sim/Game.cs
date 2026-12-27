using System;
using System.Collections.Generic;
using System.Linq;

namespace MLS.Sim
{
    /// <summary>
    /// The whole game without any pictures. Views and the interface read <see cref="S"/>, call the command methods
    /// and play what appears in <see cref="Events"/>.
    /// </summary>
    public partial class Game
    {
        public const float Dt = 0.1f;
        public readonly Database Db; public GameState S; public WorldMap Map;
        public readonly List<SimEvent> Events = new List<SimEvent>();
        public DifficultyDef Diff => Db.balance.difficulty[S.difficulty];
        public Faction Me => S.factions[0];
        public bool Over => S.result != "";
        /// <summary>The strategic clock stands still during a battle or while a find waits for an answer.</summary>
        public bool Halted => S.battle != null || S.pendingEvent != "" || S.interlude || Over;
        float acc; int tick;

        public Game(Database db) { Db = db; }

        /// <summary>earth: begin on Earth, whatever the seed says. film: the old land and sky, for the opening film.</summary>
        public static Game New(Database db, string difficulty, int seed, bool earth = false, bool film = false)
        {
            var g = new Game(db) { S = new GameState { difficulty = difficulty, seed = seed, rng = new Rng((uint)(seed * 2654435 + 77)) } };
            if (!film) g.MakeHome(earth); g.Map = WorldMap.Of(g.S.home.land);
            foreach (var f in db.factions) g.S.factions.Add(new Faction { id = f.id, attitude = f.attitude, met = f.kind == "rival" || f.id == 0 });
            var st = db.balance.start; var me = g.Me;
            foreach (var x in st) me[Goods.Index(x.Key)] = x.Value;
            g.SetupEarth(); g.SetupGalaxy(); g.RebuildCaches(); g.UpdateFog();
            g.Say("The furnaces are lit. Build, learn, and look up.", "info");
            return g;
        }

        public static Game Load(Database db, string json)
        {
            var g = new Game(db) { S = Json.Read<GameState>(json) }; g.Map = WorldMap.Of(g.S.home.land);
            g.BuildSky(); g.Migrate();
            g.RebuildCaches(); g.UpdateFog();
            return g;
        }
        public string Save() => Json.Write(S);

        public void Advance(float seconds)
        {
            acc += seconds; int guard = 0;
            while (acc >= Dt && guard++ < 200) { acc -= Dt; if (Halted) { acc = 0; break; } Tick(); }
        }
        public float Alpha => M.Clamp01(acc / Dt);

        void Tick()
        {
            S.time += Dt; tick++;
            TickEarth();
            if (tick % 5 == 0) { TickEconomy(0.5f); TickResearch(0.5f * Pace); UpdateFog(); }
            TickSpace(Dt);
            if (tick % 10 == 0) { TickRivals(1f); TickAliens(1f); TickSpies(1f); TickRings(1f); TickObjectives(); TickAge(); Advise(); }
        }

        // ---------------------------------------------------------------- messages
        public void Say(string text, string kind = "info", string view = "", int sys = -1, V2 at = default)
        {
            S.messages.Add(new Message { time = S.time, text = text, kind = kind, view = view, sys = sys, x = at.x, z = at.y });
            if (S.messages.Count > 60) S.messages.RemoveAt(0);
            Emit("message", at, default, 0, 0, kind);
        }
        internal void Emit(string type, V2 a = default, V2 b = default, int id = 0, int faction = 0, string text = null, float f = 0)
        {
            if (Events.Count < 4000) Events.Add(new SimEvent { type = type, a = a, b = b, id = id, faction = faction, text = text, f = f });
        }
        public void Mark(string k) { if (!S.marks.ContainsKey(k)) S.marks[k] = (float)S.time; }

        // ---------------------------------------------------------------- research
        public bool Has(string tech) => string.IsNullOrEmpty(tech) || techSet.Contains(tech);
        readonly HashSet<string> techSet = new HashSet<string>(); readonly Dictionary<string, float> mods = new Dictionary<string, float>();
        public float Mod(string key) => 1 + (mods.TryGetValue(key, out var v) ? v : 0);
        public void RefreshTech()
        {
            techSet.Clear(); mods.Clear();
            void Take(Dictionary<string, float> l) { foreach (var m in l) { mods.TryGetValue(m.Key, out var o); mods[m.Key] = o + m.Value; } }
            foreach (var t in S.techs) { techSet.Add(t); Take(Db.Tech(t).mod); } for (int i = 0; i < S.roads.Count; i++) { var r = Road(i + 1); if (r != null) Take(r.mod); } foreach (int f in S.secrets) Take(CultureOf(f).secret.mod); if (Trait != null) Take(Trait.mod); stats.Clear();
        }
        public bool CanResearch(string id) { var t = Db.Tech(id); return !Has(id) && EraOpen(t.era) && t.req.All(Has) && NeedsMet(t); }
        /// <summary>Some knowledge starts with something you hold in your hand.</summary>
        public bool NeedsMet(TechDef t) => t.needs == "" || Check(t.needs);
        public string NeedText(TechDef t) => t.needs.StartsWith("found:") ? "Find " + Goods.Name[Goods.Index(t.needs.Substring(6))] + " first" : t.needs.StartsWith("signs:") ? t.needs == "signs:1" ? "Needs a stone nobody has found yet" : $"Needs {t.needs.Substring(6)} signs, we have {Signs}" : "";
        public bool SetResearch(string id)
        {
            if (Has(id)) return false;
            if (!CanResearch(id)) return QueueResearch(id);
            if (S.research == id) return true;
            if (S.research != "") { Me.science += S.researchProgress; S.researchQueue.Insert(0, S.research); } // nothing learned is lost, and what was being studied comes next
            S.research = id; S.researchProgress = 0; S.researchQueue.Remove(id); return true;
        }
        /// <summary>A click on a technology: study it, or put it in line when the labs are busy. A second click on one in the line does it first.</summary>
        public bool ClickResearch(string id) => S.research == "" || S.researchQueue.Contains(id) ? SetResearch(id) : QueueResearch(id);
        /// <summary>Queue a technology together with everything it still needs.</summary>
        public bool QueueResearch(string id)
        {
            if (Has(id) || S.researchQueue.Contains(id) || S.research == id) return false;
            foreach (var r in Db.Tech(id).req) if (!Has(r)) QueueResearch(r);
            S.researchQueue.Add(id);
            if (S.research == "") NextResearch();
            return true;
        }
        void NextResearch()
        {
            for (int i = 0; i < S.researchQueue.Count; i++) if (CanResearch(S.researchQueue[i])) { var id = S.researchQueue[i]; S.researchQueue.RemoveAt(i); S.research = id; S.researchProgress = 0; return; }
        }
        void TickResearch(float dt)
        {
            float rate = ScienceRate; Me.science += rate * dt;
            if (S.research == "") { NextResearch(); if (S.research == "") { Me.science = Math.Min(Me.science, 60 + rate * 90); return; } }
            var t = Db.Tech(S.research); float use = Math.Min(Me.science, t.cost - S.researchProgress);
            use = Math.Min(use, Math.Max(rate * dt * 4, t.cost * 0.04f)); // saved-up science flows in quickly, not at once
            S.researchProgress += use; Me.science -= use;
            if (S.researchProgress < t.cost - 0.01f) return;
            Learn(t.id); S.research = ""; S.researchProgress = 0;
            Say(t.name + " is understood. " + t.desc, "research", "research"); Emit("tech", default, default, 0, 0, t.id);
            if (t.id == "greatear") Hear();
            NextResearch();
            if (S.research == "") { Say("The labs are idle. Choose what to learn next.", "idle", "research"); }
        }
        void Learn(string id) { if (!S.techs.Contains(id)) S.techs.Add(id); RefreshTech(); Mark("tech:" + id); }

        // ---------------------------------------------------------------- objectives
        public ObjectiveDef Objective => S.objective < Db.objectives.Count ? Db.objectives[S.objective] : null;
        /// <summary>What to do now for the goal: its text changes when a first part is done.</summary>
        public ObjectiveDef Step { get { var o = Objective; return o?.then.LastOrDefault(q => Check(q.check)) ?? o; } }
        void TickObjectives()
        {
            if (S.tutorial) return; var o = Objective; if (o == null || !Check(o.check)) return;
            Reward(o.reward); S.objective++; Mark("goal:" + o.id);
            Say("Done: " + o.title + RewardText(o.reward), "goal"); Emit("goal");
        }
        static string RewardText(Dictionary<string, float> r) => r.Count == 0 ? "" : "  (+" + string.Join(", +", r.Select(x => $"{x.Value:0} {(Goods.Index(x.Key) < 0 ? x.Key : Goods.Name[Goods.Index(x.Key)])}")) + ")";
        void Reward(Dictionary<string, float> r)
        {
            foreach (var x in r) if (x.Key == "science") Me.science += x.Value; else Gain(Goods.Index(x.Key), x.Value);
        }
        public bool Check(string c)
        {
            var p = c.Split(':'); int n = p.Length > 1 && int.TryParse(p[p.Length - 1], out var v) ? v : 1;
            switch (p[0])
            {
                case "building": return S.buildings.Count(b => b.faction == 0 && b.done && b.type == p[1]) >= n;
                case "unit": return S.units.Count(b => b.faction == 0 && b.type == p[1]) >= n;
                case "techs": return S.techs.Count >= n;
                case "shipyard": return S.yard.done;
                case "ships": return S.shipsBuilt >= n;
                case "colonies": return ColonyCount(0) >= n;
                case "explored": return S.systems.Count(x => x.visited) >= n;
                case "contact": return S.factions.Count(f => f.met && Alien(f.id)) >= n;
                case "embassies": return Embassies >= n || S.marks.Keys.Any(k => k.StartsWith("embassy"));
                case "agents": return S.agents.Count(a => a.trained) >= n || S.marks.ContainsKey("agent"); case "gifts": return S.factions.Sum(f => f.gifts) >= n; case "missions": return S.marks.ContainsKey("mission");
                case "secrets": return S.secrets.Count >= n; case "allies": return S.factions.Count(f => f.ally) >= n;
                case "treaty": return S.factions.Count(f => (f.trade || f.pact) && Alien(f.id)) >= n;
                case "strength": return PlayerStrengthAt(0) >= n;
                case "won": return S.chapter > 1; case "chapter": return S.chapter >= n; case "signs": return Signs >= n; case "door": return DoorAwake; case "walk": return S.marks.ContainsKey("walk"); case "galaxy": return S.systems.Any(x => x.visited && Gal(x.id) == n); case "great": return GreatRing; case "bloom": return S.marks.ContainsKey("bloom" + n); case "tech": return Has(p[1]); case "last": return S.chapter >= 3;
                case "found": return S.found.Contains(p[1]);
                case "known": return KnownWorlds(0) >= n;
                case "barges": return S.fleets.Count(f => f.faction == 0 && IsBarge(f)) >= n;
                case "people": return Population >= n;
                case "learned": { int era = int.Parse(p[1]); return S.techs.Count(t => Db.Tech(t).era == era) >= n; }
                case "load": return S.marks.ContainsKey("load1") || S.fleets.Any(f => f.faction == 0 && f.trips >= 1);
                case "age": return S.age >= n;
                case "modules": return S.systems.Sum(s => s.bodies.Sum(b => b.colony != null && b.colony.faction == 0 ? b.colony.modules.Count(m => m.done) : 0)) >= n;
                case "city": return S.city.done && S.city.level >= n;
                case "level": return S.buildings.Any(b => b.faction == 0 && b.level >= n);
            }
            return false;
        }

        void Finish(string result, string text) { if (Over) return; S.result = result; S.resultText = text; Mark("end"); Say(text, result == "won" ? "goal" : "alarm"); Emit(result); }
    }
}
