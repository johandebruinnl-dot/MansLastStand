using System;
using System.Collections.Generic;
using System.Linq;

namespace MLS.Sim
{
    /// <summary>The Intelligence Agency: agents who watch, whisper, steal and sabotage, and what happens when one is caught.</summary>
    public partial class Game
    {
        static readonly string[] AgentNames = { "Vera", "Milo", "Ines", "Osric", "Tamsin", "Jonas", "Leila", "Bram", "Noor", "Felix", "Sanna", "Ravi", "Greta", "Emil", "Yuki", "Pablo" };
        public bool HasAgency => S.buildings.Any(b => b.faction == 0 && b.done && b.type == "agency");
        public int MaxAgents => !HasAgency ? 0 : 1 + SpyLevel / 2; public float AgentCost => 180 + 90 * S.agents.Count; public Agent AgentById(int id) => S.agents.FirstOrDefault(a => a.id == id);
        public string AgentProblem() => !HasAgency ? "Build the Intelligence Agency first" : S.agents.Count >= MaxAgents ? "Every two steps in Espionage give room for one more" : Me.credits < AgentCost ? $"Need {AgentCost:0} credits" : "";
        public string TrainAgent()
        {
            string p = AgentProblem(); if (p != "") return p; Me.credits -= AgentCost; var free = AgentNames.Where(n => S.agents.All(a => a.name != n)).ToList(); S.agents.Add(new Agent { id = S.nextId++, name = free[S.rng.Int(free.Count)], mission = "train" }); Emit("agent"); return "";
        }
        void FreeAgent(string name) { var a = S.agents.FirstOrDefault(x => x.name == name); if (a == null) return; a.at = -1; a.mission = ""; a.progress = 0; a.caught = false; }

        public string MissionProblem(int agent, int f, string mission)
        {
            var a = AgentById(agent); var m = Db.Mission(mission); if (a == null || m == null) return "No agent"; if (a.mission == "train") return a.name + " is still in training"; if (a.caught) return a.name + " is in a cell"; if (!Has(m.tech)) return "Research " + Db.Tech(m.tech).name; if (mission == "counter") return a.mission == "counter" ? "Already on guard" : ""; if (a.mission != "" && a.mission != "counter") return a.name + " is on a mission";
            if (f <= 0) return "Choose a people"; var x = S.factions[f]; if (!x.met) return "Nobody knows where they live"; if (!x.alive) return "They are no more"; if (Alien(f) && !Has("masks")) return "Among other species an agent needs a mask. Research Other Faces"; if (mission == "whisper" && f == 6) return "They do not talk"; if (mission == "sabotage" && LevelOf(f) == 1) return "There is nothing to break"; if (mission == "sabotage" && f == 6 && S.marks.ContainsKey("delay3")) return "They have doubled the guards for good"; return "";
        }
        public float MissionTime(int f, string mission) => Db.Mission(mission).time + (Alien(f) ? 12 + Math.Min(50, RouteTime(0, HomeOf(f)) * 0.25f) : 5);
        /// <summary>The chance that it works, 0 to 1.</summary>
        public float MissionChance(Agent a, int f, string mission) => mission == "counter" ? 1 : M.Clamp((mission == "watch" ? 0.78f : 0.50f) + 0.07f * (a.skill - 1) + 0.22f * S.factions[f].insight + Mod("spy") - 1 - CultureOf(f).wary, 0.05f, 0.95f);
        /// <summary>The chance that they catch the agent when it goes wrong.</summary>
        public float CatchChance(Agent a, string mission) => M.Clamp(Db.Mission(mission).risk * (0.75f - 0.08f * a.skill), 0, 0.9f);
        public string SendAgent(int agent, int f, string mission) { string p = MissionProblem(agent, f, mission); if (p != "") return p; var a = AgentById(agent); a.mission = mission; a.at = mission == "counter" ? -1 : f; a.progress = 0; Mark("mission"); Mark("mission:" + mission); Emit("mission", default, default, a.id, Math.Max(0, f)); return ""; }
        public string RecallAgent(int agent) { var a = AgentById(agent); if (a == null || a.caught || a.mission == "train") return "Not now"; a.mission = ""; a.at = -1; a.progress = 0; Emit("mission"); return ""; }

        void TickSpies(float dt)
        {
            foreach (var a in S.agents.ToList())
            {
                if (a.mission == "" || a.mission == "counter" || a.caught) continue; if (a.mission == "train") { a.progress += dt * Pace / 22; if (a.progress >= 1) { a.mission = ""; a.progress = 0; a.trained = true; Say($"{a.name} is ready to go anywhere.", "info", "spies"); Emit("agentReady"); Mark("agent"); } continue; }
                a.progress += dt * Pace / MissionTime(a.at, a.mission); if (a.progress >= 1) Finished(a);
            }
            if (S.tutorial) return; S.spyTimer -= dt; if (S.spyTimer <= 0) { S.spyTimer = S.rng.Range(330, 520); Visited(); }
        }
        void Finished(Agent a)
        {
            int f = a.at; string m = a.mission; var x = S.factions[f]; string who = "the " + FDef(f).@short; a.progress = 0; a.mission = ""; a.at = -1; bool ok = S.tutorial || S.rng.Chance(MissionChance(a, f, m)); if (!x.alive) return;
            if (ok)
            {
                Mark("missiondone"); a.done++; if (a.done % 2 == 0 && a.skill < 5) a.skill++; string got; switch (m)
                {
                    case "watch": x.insight = Math.Min(1, x.insight + 0.5f); got = $"{a.name} knows the streets, the guards and the cook of {who} now."; if (AtWar(f) && f > 2) got += $" Their next attack comes in about {Math.Max(0, x.raidTimer) / 60 + 0.5f:0} minutes."; break;
                    case "steal": if (!S.secrets.Contains(f)) { Say($"{a.name} walks out of the archive of {who} with a heavy bag.", "discovery", "spies"); LearnSecret(f, "steal"); got = ""; } else { float n = 150 + ScienceRate * (30 + 10 * LevelOf(f)); Me.science += n; got = $"{a.name} copied a whole library of {who}. (+{n:0} science)"; } break;
                    case "whisper": if (x.war && S.rng.Chance(0.6f)) { got = $"{a.name} found the right ear. {Cap(who)} are tired of this war."; MakePeace(f, -25); } else { Feel(f, 14, "What their own people say about us"); got = $"{a.name} told a good story at a good table. {Cap(who)} think better of us."; } break;
                    default: got = Sabotage(f, a.name, who); break;
                }
                if ((m == "steal" || m == "sabotage") && Civil(f) && !S.tutorial && S.rng.Chance(0.3f - 0.04f * a.skill)) { Feel(f, -9, "They suspect our spies"); got += (got == "" ? "" : " ") + "They found an open window, and wonder who it was."; } if (got != "") Say(got, "discovery", "spies"); Emit("missionDone", default, default, a.id, f); return;
            }
            if (!S.rng.Chance(CatchChance(a, m))) { Say($"{a.name} had to turn back. {Cap(who)} saw nothing.", "warn", "spies"); Emit("missionFailed", default, default, a.id, f); return; }
            Emit("caught", default, default, a.id, f); if (f == 6 || f == 5) { S.agents.Remove(a); Mark("agentlost"); Say($"{a.name} does not answer any more. {Cap(who)} do not take prisoners.", "alarm", "spies"); return; }
            if (S.pendingEvent == "") { a.caught = true; Ask("caught", f, a.name); } else { S.agents.Remove(a); Feel(f, -25, "We sent a spy"); Mark("agentlost"); Say($"{Cap(who)} caught {a.name}, and they are furious.", "alarm", "spies"); }
        }
        static string Cap(string s) => s.Substring(0, 1).ToUpperInvariant() + s.Substring(1);
        string Sabotage(int f, string name, string who)
        {
            var x = S.factions[f]; if (f <= 2) { x.waveTimer += 170; var b = S.buildings.Where(q => q.faction == f && q.done && q.type != "hq").OrderBy(q => S.rng.F()).FirstOrDefault(); if (b != null) { b.hp *= 0.35f; Emit("boom", b.pos); } return $"{name} left something under a table in the {(b != null ? Db.Building(b.type).name : "barracks")} of {who}. They will not attack for a while."; }
            if (f == 6) { int n = 1; while (S.marks.ContainsKey("delay" + n)) n++; if (n > 3) return $"{name} came back with empty hands. They have doubled the guards for good."; Mark("delay" + n); S.threatShift += 60; return $"{name} did the impossible. The armada will sail a minute later."; }
            x.raidTimer += 240; foreach (var g in S.fleets.Where(q => q.faction == f)) foreach (var s in g.ships) s.hp = Math.Max(0.2f, s.hp * 0.6f); return $"Half the fleet of {who} has the wrong fuel in its tanks. {name} sends greetings.";
        }

        /// <summary>Others have spies too. An agent who stays home may catch them.</summary>
        void Visited()
        {
            if (S.time < 700) return; var from = Peoples.Where(d => d.id > 0 && d.id != 6 && S.factions[d.id].met && S.factions[d.id].alive && LevelOf(d.id) > 1 && !S.factions[d.id].ally && S.factions[d.id].attitude < 5).ToList(); if (from.Count == 0) return; int f = from[S.rng.Int(from.Count)].id; float home = S.agents.Where(a => a.mission == "counter").Sum(a => 0.12f + 0.04f * a.skill);
            if (S.rng.Chance(M.Clamp((0.12f + home) * Mod("guard"), 0, 0.92f))) { foreach (var a in S.agents) if (a.mission == "counter" && a.skill < 5 && ++a.done % 2 == 0) a.skill++; if (S.pendingEvent == "") Ask("spycaught", f); else { Say($"A spy of the {FDef(f).@short} was caught and sent home.", "goal", "spies"); } return; }
            int what = S.rng.Int(3); var b = S.buildings.Where(q => q.faction == 0 && q.done && q.type != "hq").OrderBy(q => S.rng.F()).FirstOrDefault(); if (what == 2 && b == null) what = 0; if (what == 0) { float n = Math.Min(Me.credits * 0.10f, 300); Me.credits -= n; Say($"Somebody opened our safes at night. ({n:0} credits stolen)", "alarm", "spies"); } else if (what == 1) { float n = Math.Min(S.researchProgress * 0.3f, 400); S.researchProgress -= n; Say($"Pages are missing from the notebooks in our labs. (-{n:0} science)", "alarm", "spies"); } else { b.hp *= 0.5f; Emit("boom", b.pos); Say($"An explosion in the {Db.Building(b.type).name}. That was no accident.", "alarm", "earth", -1, b.pos); }
            Emit("alarm"); Mark("robbed");
        }
    }
}
