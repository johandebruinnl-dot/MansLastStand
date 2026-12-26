using System;
using System.Collections.Generic;
using System.Linq;

namespace MLS.Sim
{
    /// <summary>
    /// The ages of mankind. Every age has a few goals. When they are reached the player closes the age: a road is chosen that
    /// stays for the rest of the game, and the technologies of the next age open.
    /// </summary>
    public partial class Game
    {
        public int Era => S.age; public AgeDef Age => Db.ages[S.age - 1]; public bool EraOpen(int era) => era <= S.age;
        /// <summary>The road chosen at the end of an age, or null.</summary>
        public RoadDef Road(int age) => age >= 1 && age <= S.roads.Count && S.roads[age - 1] != "" ? Db.ages[age - 1].roads.FirstOrDefault(r => r.id == S.roads[age - 1]) : null;
        /// <summary>An age that is over, and where nobody chose a road yet. 0: none.</summary>
        public int OpenRoad { get { for (int a = 1; a < S.age; a++) if (Db.ages[a - 1].roads.Count > 0 && Road(a) == null) return a; return 0; } }
        /// <summary>What was reached once stays reached, whatever happens to it afterwards.</summary>
        public bool GoalDone(int i) => S.marks.ContainsKey($"age{S.age}:{i}");
        public bool AgeReady { get { if (S.age >= Db.ages.Count) return false; for (int i = 0; i < Age.goals.Count; i++) if (!GoalDone(i)) return false; return true; } }

        void TickAge()
        {
            if (S.age >= Db.ages.Count) return; bool was = AgeReady; for (int i = 0; i < Age.goals.Count; i++) if (!GoalDone(i) && Check(Age.goals[i].check)) { Mark($"age{S.age}:{i}"); Emit("ageGoal", default, default, i); }
            if (!was && AgeReady) { Say($"Everything the {Age.name} Age asked of us is done. Choose the road into the next one.", "era", "ages"); Emit("ageReady", default, default, S.age); }
        }
        /// <summary>Closes this age and opens the next. road: the id of the road the people take.</summary>
        public string Graduate(string road)
        {
            if (S.age >= Db.ages.Count) return "This is the last age we know of"; if (!AgeReady) return "The goals of this age are not reached yet"; if (Age.roads.All(r => r.id != road)) return "Choose a road";
            while (S.roads.Count < S.age - 1) S.roads.Add(""); S.roads.Add(road); S.age++; RefreshTech(); Mark("era" + S.age); Say($"The {Age.name} Age begins. {Age.text}", "era", "research"); Emit("era", default, default, S.age); if (S.research == "") NextResearch(); return "";
        }
        /// <summary>For an age that went by without a choice, like in games from before there were ages.</summary>
        public string ChooseRoad(int age, string road)
        {
            if (age < 1 || age >= S.age) return "Not yet"; if (Road(age) != null) return "That road is taken"; var d = Db.ages[age - 1].roads.FirstOrDefault(r => r.id == road); if (d == null) return "Choose a road"; while (S.roads.Count < age) S.roads.Add(""); S.roads[age - 1] = road; RefreshTech(); Say($"{d.name}: {d.desc}", "era", "ages"); Emit("road"); return "";
        }
        /// <summary>Goes to an age without asking, for the tutorial and for tests.</summary>
        public void JumpToAge(int age) { while (S.age < Math.Min(age, Db.ages.Count)) { while (S.roads.Count < S.age) S.roads.Add(""); S.age++; Mark("era" + S.age); } RefreshTech(); }

        /// <summary>The Great Ear hears the nearest friendly people we have not met.</summary>
        void Hear() { int f = Peoples.Where(d => Civil(d.id) && CultureOf(d.id).temper != "fierce").Select(d => d.id).Where(x => !S.factions[x].met && S.factions[x].alive && GalOf(x) == 0).OrderBy(x => RouteTime(0, HomeOf(x))).FirstOrDefault(); if (f == 0) return; S.systems[HomeOf(f)].visited = true; Meet(f); }
    }
}
