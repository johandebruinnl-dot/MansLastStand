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
        public bool Halted => S.battle != null || S.pendingEvent != "" || Over;
        float acc; int tick;

        public Game(Database db) { Db = db; }

        public static Game New(Database db, string difficulty, int seed)
        {
            var g = new Game(db) { S = new GameState { difficulty = difficulty, seed = seed, rng = new Rng((uint)(seed * 2654435 + 77)) } };
            g.Map = new WorldMap(TerrainSeed);
            foreach (var f in db.factions) g.S.factions.Add(new Faction { id = f.id, attitude = f.attitude, met = f.kind == "rival" || f.id == 0 });
            var st = db.balance.start; var me = g.Me;
            me.metal = st["metal"]; me.credits = st["credits"]; me.parts = st["parts"]; me.exotics = st["exotics"];
            g.SetupEarth(); g.SetupGalaxy(); g.RebuildCaches(); g.UpdateFog();
            g.Say("The furnaces are lit. Build, learn, and look up.", "info");
            return g;
        }

        /// <summary>One hand-checked continent; the seed changes the course of the game, not the map.</summary>
        public const int TerrainSeed = 11;

        public static Game Load(Database db, string json)
        {
            var g = new Game(db) { S = Json.Read<GameState>(json), Map = new WorldMap(TerrainSeed) };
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
            if (tick % 10 == 0) { TickRivals(1f); TickAliens(1f); TickObjectives(); }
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
        public FactionDef FDef(int f) => Db.factions[f];
        void Mark(string k) { if (!S.marks.ContainsKey(k)) S.marks[k] = (float)S.time; }

        // ---------------------------------------------------------------- money
        public bool CanPay(Cost c) { var m = Me; return m.metal >= c.metal && m.credits >= c.credits && m.parts >= c.parts && m.exotics >= c.exotics; }
        public bool Pay(Cost c)
        {
            if (!CanPay(c)) return false; var m = Me;
            m.metal -= c.metal; m.credits -= c.credits; m.parts -= c.parts; m.exotics -= c.exotics; return true;
        }
        public string Missing(Cost c)
        {
            var m = Me; var l = new List<string>();
            if (m.metal < c.metal) l.Add($"{Math.Ceiling(c.metal - m.metal)} metal"); if (m.credits < c.credits) l.Add($"{Math.Ceiling(c.credits - m.credits)} credits");
            if (m.parts < c.parts) l.Add($"{Math.Ceiling(c.parts - m.parts)} parts"); if (m.exotics < c.exotics) l.Add($"{Math.Ceiling(c.exotics - m.exotics)} exotics");
            return l.Count == 0 ? "" : "Need " + string.Join(", ", l) + " more";
        }

        // ---------------------------------------------------------------- research
        public bool Has(string tech) => string.IsNullOrEmpty(tech) || techSet.Contains(tech);
        readonly HashSet<string> techSet = new HashSet<string>(); readonly Dictionary<string, float> mods = new Dictionary<string, float>();
        public float Mod(string key) => 1 + (mods.TryGetValue(key, out var v) ? v : 0);
        void RefreshTech()
        {
            techSet.Clear(); mods.Clear();
            foreach (var t in S.techs) { techSet.Add(t); foreach (var m in Db.Tech(t).mod) { mods.TryGetValue(m.Key, out var o); mods[m.Key] = o + m.Value; } }
        }
        /// <summary>An era opens when at least three technologies of the era before it are known.</summary>
        public bool EraOpen(int era) => era <= 1 || S.techs.Count(t => Db.Tech(t).era == era - 1) >= 3;
        public int Era { get { int e = 1; for (int i = 2; i <= 5; i++) if (EraOpen(i)) e = i; else break; return e; } }
        public static readonly string[] EraNames = { "", "Industrial", "Electronic", "Space", "Interplanetary", "Interstellar" };
        public bool CanResearch(string id) { var t = Db.Tech(id); return !Has(id) && EraOpen(t.era) && t.req.All(Has); }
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
            int era = Era; Learn(t.id); S.research = ""; S.researchProgress = 0;
            Say(t.name + " is understood. " + t.desc, "research", "research"); Emit("tech", default, default, 0, 0, t.id);
            if (Era > era) { Say("A new era begins: the " + EraNames[Era] + " Age.", "era", "research"); Emit("era", default, default, Era); Mark("era" + Era); }
            NextResearch();
            if (S.research == "") { Say("The labs are idle. Choose what to learn next.", "idle", "research"); }
        }
        void Learn(string id) { if (!S.techs.Contains(id)) S.techs.Add(id); RefreshTech(); Mark("tech:" + id); }

        // ---------------------------------------------------------------- objectives
        public ObjectiveDef Objective => S.objective < Db.objectives.Count ? Db.objectives[S.objective] : null;
        void TickObjectives()
        {
            if (S.tutorial) return; var o = Objective; if (o == null || !Check(o.check)) return;
            Reward(o.reward); S.objective++; Mark("goal:" + o.id);
            Say("Done: " + o.title + RewardText(o.reward), "goal"); Emit("goal");
        }
        static string RewardText(Dictionary<string, float> r) => r.Count == 0 ? "" : "  (+" + string.Join(", +", r.Select(x => $"{x.Value:0} {x.Key}")) + ")";
        void Reward(Dictionary<string, float> r)
        {
            foreach (var x in r) switch (x.Key) { case "metal": Me.metal += x.Value; break; case "credits": Me.credits += x.Value; break; case "parts": Me.parts += x.Value; break; case "exotics": Me.exotics += x.Value; break; case "science": Me.science += x.Value; break; }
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
                case "contact": return S.factions.Count(f => f.met && Db.factions[f.id].kind == "alien") >= n;
                case "treaty": return S.factions.Count(f => (f.trade || f.pact) && Db.factions[f.id].kind == "alien") >= n;
                case "strength": return PlayerStrengthAt(0) >= n;
                case "won": return S.result == "won";
            }
            return false;
        }

        // ---------------------------------------------------------------- market
        public bool HasExchange => S.buildings.Any(b => b.faction == 0 && b.done && b.type == "exchange");
        /// <summary>Buys (amount above 0) or sells goods. Returns the credits paid or received, 0 when refused.</summary>
        public float Trade(string good, float amount)
        {
            if (!HasExchange) return 0;
            float unit = good == "metal" ? 0.55f : good == "parts" ? 1.9f : good == "exotics" ? 14f : 0; if (unit == 0) return 0;
            if (good == "exotics" && !S.factions[3].trade) return 0;
            float total = Math.Abs(amount) * unit * (amount > 0 ? 1.25f : 0.85f); var m = Me;
            if (amount > 0) { if (m.credits < total) return 0; m.credits -= total; }
            else { float have = good == "metal" ? m.metal : good == "parts" ? m.parts : m.exotics; if (have < -amount) return 0; m.credits += total; }
            if (good == "metal") m.metal += amount; else if (good == "parts") m.parts += amount; else m.exotics += amount;
            Emit("trade"); return total;
        }

        void Finish(string result, string text) { if (Over) return; S.result = result; S.resultText = text; Mark("end"); Say(text, result == "won" ? "goal" : "alarm"); Emit(result); }
    }
}
