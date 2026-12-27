using System;
using System.Collections.Generic;

namespace MLS.Sim
{
    public static class GameInfo
    {
        public const string Title = "Man's Last Stand";
        public const string Version = "0.8.2";
    }

    public class WeaponDef { public string kind = "kinetic"; public float dmg, range, cooldown = 1, speed, splash, antiAir = 1; }

    /// <summary>Everything that can be stored and paid with. The first four come from Earth, the others from space.</summary>
    public static class Goods
    {
        public const int Metal = 0, Rock = 1, Credits = 2, Parts = 3, Ice = 4, Helium = 5, Rare = 6, Exotics = 7, Glass = 8, Amber = 9, Count = 10;
        public static readonly string[] Id = { "metal", "rock", "credits", "parts", "ice", "helium", "rare", "exotics", "glass", "amber" };
        public static readonly string[] Name = { "metal", "rock", "credits", "parts", "ice", "helium-3", "rare metals", "exotics", "star glass", "living amber" };
        public static bool FromSpace(int g) => g >= Ice;
        public static int Index(string id) => System.Array.IndexOf(Id, id);
        public static string Title(int g) => char.ToUpper(Name[g][0]) + Name[g].Substring(1);
    }
    /// <summary>An amount of every good: a store, a price, a load or an income.</summary>
    public class Purse
    {
        public float metal, rock, credits, parts, ice, helium, rare, exotics, glass, amber;
        public float this[int g]
        {
            get { switch (g) { case 0: return metal; case 1: return rock; case 2: return credits; case 3: return parts; case 4: return ice; case 5: return helium; case 6: return rare; case 7: return exotics; case 8: return glass; case 9: return amber; } return 0; }
            set { switch (g) { case 0: metal = value; break; case 1: rock = value; break; case 2: credits = value; break; case 3: parts = value; break; case 4: ice = value; break; case 5: helium = value; break; case 6: rare = value; break; case 7: exotics = value; break; case 8: glass = value; break; case 9: amber = value; break; } }
        }
        public void Add(Purse p, float k = 1) { for (int g = 0; g < Goods.Count; g++) this[g] += p[g] * k; }
    }
    public class Cost : Purse
    {
        public Cost() { }
        public Cost(Purse p, float k = 1) { Add(p, k); }
        public Cost(float m, float c, float p, float x) { metal = m; credits = c; parts = p; exotics = x; }
        public float Sum { get { float s = 0; for (int g = 0; g < Goods.Count; g++) s += this[g]; return s; } }
    }
    /// <summary>What a mine or a plant becomes when it is brought to the next level.</summary>
    public class LevelDef : Purse { public string name = "", desc = "", tech = ""; public float time = 20, mult = 1, power = 1; public Cost Price => new Cost(this); }
    /// <summary>What a hull is made of. The hull sets the price: rare and exotics are per 100 metal of the hull.</summary>
    public class HullMetal { public string id = "", name = "", desc = "", tech = ""; public float hp = 1, armour, mass = 1, rare, exotics, amber; }

    public class BuildingDef : Purse
    {
        public string id, name, desc, cat = "", tech = "";
        public int size = 3;
        public float hp, time, power, sight;
        public float metalRate, rockRate, creditsRate, scienceRate, partsRate, metalUse, pop;
        public bool unique, hidden, deposit, quarry; // deposit: stands on metal, quarry: stands on rock
        public List<LevelDef> levels = new List<LevelDef>();
        public WeaponDef weapon;
        public List<string> produces = new List<string>();
        public Cost Price => new Cost(this);
    }

    public class UnitDef : Purse
    {
        public string id, name, desc, armour = "light", tech = "";
        public float hp, speed, time, sight, radius = 2;
        public bool air, hidden;
        public WeaponDef weapon;
        public Cost Price => new Cost(this);
    }

    public class TechDef
    {
        public string id, name, desc;
        public int era; public float cost; /// <summary>The line it stands in: industry, society, war, space or diplomacy.</summary>
        public string line = "industry";
        public List<string> req = new List<string>(); /// <summary>Something that has to have happened first, like "found:exotics".</summary>
        public string needs = "";
        public Dictionary<string, float> mod = new Dictionary<string, float>();
    }

    public class HullDef : Purse
    {
        public string id, name, desc, tech = "";
        public bool hidden, @fixed;
        public float hp, mass, length, evasion, time, cargo;
        public List<string> slots = new List<string>();
    }

    public class ComponentDef : Purse
    {
        public string id, slot, name, desc, tech = "";
        public int tier = 1;
        public float power, mass;
        public float thrust, hp, armour, shield, regen, scan, colony, warp, repair, dmgMod, aim, pd, drill, cargo;
        public WeaponDef weapon;
    }

    public class FactionDef { public int id; public string key, name, @short, kind, greeting = ""; public float[] color; public float attitude; }

    public class BodyDef : Purse
    {
        public string name, type, find = ""; public float size = 1, orbit = 1, science;
        /// <summary>What a barge brings home from here: shares of one load. Stock: how much there is before it gets poor.</summary>
        public Dictionary<string, float> dig = new Dictionary<string, float>(); public float stock = 1600;
        public bool uninhabitable, home, field; public int moonOf = -1;
    }

    public class SystemDef
    {
        public int id; public string name, star; public float x, y, z; public int owner = -1, gal; public string @event;
        public List<int> links = new List<int>(); public List<BodyDef> bodies = new List<BodyDef>();
    }

    public class EventChoice : Purse
    {
        public string text, result, act = ""; public float science, threat, attitudeAll, attitude, notice; public int reveal;
    }
    public class EventDef { public string id, title, text, kind = ""; public List<EventChoice> choices = new List<EventChoice>(); }

    public class ObjectiveDef { public string id, title, text, check, view = "earth"; /// <summary>Which galaxy "Show me" opens, and what the text becomes when a first part is done.</summary>
        public int gal; public List<ObjectiveDef> then = new List<ObjectiveDef>(); public Dictionary<string, float> reward = new Dictionary<string, float>(); }

    public class AlienDesign { public string name, hull; public List<string> parts = new List<string>(); }
    public class AlienDef { public List<AlienDesign> designs = new List<AlienDesign>(); public List<float> weights = new List<float>(); }

    public class DifficultyDef { public float rivalIncome, rivalFirstWave, rivalWaveGap, armadaTime, armada, raid, playerIncome; }
    public class YardDef : Purse { public float time; public int max; public Cost Price => new Cost(this); }

    public class Balance
    {
        public Dictionary<string, float> start = new Dictionary<string, float>();
        public float noise = 0.04f; public float creditsPerPop, sciencePerPop, popGrowth; public int buildSlots; public float buildRadius, laneSpeed, fleetUpkeep, unitUpkeep, landingDivisor = 120; public List<float> armadaWaves;
        public Dictionary<string, Dictionary<string, float>> vs, space;
        public YardDef yard, platform, city; public List<LevelDef> cityLevels = new List<LevelDef>();
        public Dictionary<string, DifficultyDef> difficulty;
    }

    // ---------------------------------------------------------------- ages, bases on other worlds, the city in orbit
    /// <summary>One step in the history of mankind. The goals open the next age; on the way there the people choose one of three roads.</summary>
    public class AgeDef { public string id = "", name = "", text = "", opens = ""; public List<AgeGoal> goals = new List<AgeGoal>(); public List<RoadDef> roads = new List<RoadDef>(); }
    public class AgeGoal { public string text = "", check = ""; }
    public class RoadDef { public string id = "", name = "", desc = "", icon = ""; public Dictionary<string, float> mod = new Dictionary<string, float>(); }
    /// <summary>A building of a base on another world.</summary>
    public class ModuleDef : Purse
    {
        public string id = "", name = "", desc = "", tech = ""; public float time = 25, dig, growth, pop, guard; public bool port; public Dictionary<string, float> gives = new Dictionary<string, float>();
        public Cost Price => new Cost(this); /// <summary>One in a base is enough.</summary>
        public bool Single => port || guard > 0;
    }

    // ---------------------------------------------------------------- other peoples
    /// <summary>A kind of people. level: 1 behind us, 2 our equals, 3 ahead, 4 far ahead. temper: open, shy, proud, greedy or fierce.</summary>
    public class CultureDef { public string id = "", name = "", @short = "", home = "", world = "", temper = "open", style = "", face = "", greeting = "", about = ""; public int level = 2, gal; public float[] color; public float start, wary; public List<string> needs = new List<string>(), gives = new List<string>(), ships = new List<string>(); public SecretDef secret = new SecretDef(); public LookDef look = new LookDef(); public TownDef town = new TownDef(); }
    /// <summary>One surface of what a people builds. c colour, t texture, m metal, s shine, k size of the texture, b relief, f light at the edge, e light of its own.</summary>
    public class SurfDef { public float[] c = { 0.5f, 0.5f, 0.5f }; public string t = "panel"; public float m, s = 0.6f, k = 0.12f, b = 0.8f, f, e; }
    public class LookDef { public SurfDef skin = new SurfDef(), skin2 = new SurfDef(), trim = new SurfDef(); public float[] glow = { 0.3f, 1.4f, 1.1f }; }
    /// <summary>How a city lies there. plan: ring, grid, spiral, star or cluster.</summary>
    public class TownDef { public string plan = "ring", hall = "The great hall", tower = "Towers", wild = "What grows here"; public int homes = 60, towers = 10; public float space = 1; }
    public class SecretDef { public string name = "", desc = "", icon = "science"; public Dictionary<string, float> mod = new Dictionary<string, float>(); }
    public class HelloDef { public float n; public string text = ""; }
    public class RequestDef { public string kind = "", text = ""; }
    public class PeoplesDef { public List<CultureDef> cultures = new List<CultureDef>(); public Dictionary<string, Dictionary<string, HelloDef>> tempers = new Dictionary<string, Dictionary<string, HelloDef>>(); public List<RequestDef> requests = new List<RequestDef>(); public List<string> stars = new List<string>(); }
    public class MissionDef { public string id = "", name = "", desc = "", icon = "", tech = ""; public float time, risk; }

    /// <summary>The tutorial: phases with steps. All words and conditions live in tutorial.json.</summary>
    public class TutorialDef { public float pace = 2.5f; public string end = ""; public List<TutPhase> phases = new List<TutPhase>(); }
    public class TutPhase { public string id = "", title = "", text = "", @do = ""; public List<TutStep> steps = new List<TutStep>(); }
    public class TutStep { public string id = "", title = "", text = "", keys = "", check = "", point = "", tag = "", @do = ""; public Dictionary<string, float> stock = new Dictionary<string, float>(); }

    /// <summary>All definitions, loaded from the JSON data files.</summary>
    public class Database
    {
        public List<BuildingDef> buildings; public List<UnitDef> units; public List<TechDef> techs; public List<HullDef> hulls;
        public List<ComponentDef> components; public List<FactionDef> factions; public List<SystemDef> galaxy; public List<EventDef> events;
        public List<ObjectiveDef> objectives; public Dictionary<string, AlienDef> aliens; public Balance balance; public TutorialDef tutorial; public List<HullMetal> metals; public List<AgeDef> ages; public List<ModuleDef> modules; public PeoplesDef peoples; public List<MissionDef> missions; public RingsDef rings; public HomeBook home;
        readonly Dictionary<string, BuildingDef> b = new Dictionary<string, BuildingDef>();
        readonly Dictionary<string, UnitDef> u = new Dictionary<string, UnitDef>();
        readonly Dictionary<string, TechDef> t = new Dictionary<string, TechDef>();
        readonly Dictionary<string, HullDef> h = new Dictionary<string, HullDef>();
        readonly Dictionary<string, ComponentDef> c = new Dictionary<string, ComponentDef>();
        readonly Dictionary<string, EventDef> e = new Dictionary<string, EventDef>();

        public static Database Load(Func<string, string> text)
        {
            var d = new Database
            {
                buildings = Json.Read<List<BuildingDef>>(text("buildings")), units = Json.Read<List<UnitDef>>(text("units")),
                techs = Json.Read<List<TechDef>>(text("techs")), hulls = Json.Read<List<HullDef>>(text("hulls")),
                components = Json.Read<List<ComponentDef>>(text("components")), factions = Json.Read<List<FactionDef>>(text("factions")),
                galaxy = Json.Read<List<SystemDef>>(text("galaxy")), events = Json.Read<List<EventDef>>(text("events")),
                objectives = Json.Read<List<ObjectiveDef>>(text("objectives")), aliens = Json.Read<Dictionary<string, AlienDef>>(text("aliens")),
                balance = Json.Read<Balance>(text("balance")), tutorial = Json.Read<TutorialDef>(text("tutorial")), metals = Json.Read<List<HullMetal>>(text("metals")), ages = Json.Read<List<AgeDef>>(text("ages")), modules = Json.Read<List<ModuleDef>>(text("modules")), peoples = Json.Read<PeoplesDef>(text("peoples")), missions = Json.Read<List<MissionDef>>(text("missions")), rings = Json.Read<RingsDef>(text("rings")), home = Json.Read<HomeBook>(text("home"))
            };
            foreach (var x in d.buildings) d.b[x.id] = x;
            foreach (var x in d.units) d.u[x.id] = x;
            foreach (var x in d.techs) d.t[x.id] = x;
            foreach (var x in d.hulls) d.h[x.id] = x;
            foreach (var x in d.components) d.c[x.id] = x;
            foreach (var x in d.events) d.e[x.id] = x;
            return d;
        }
        public BuildingDef Building(string id) => b[id];
        public UnitDef Unit(string id) => u[id];
        public TechDef Tech(string id) => t[id];
        public HullDef Hull(string id) => h[id];
        public ComponentDef Component(string id) => !string.IsNullOrEmpty(id) && c.TryGetValue(id, out var x) ? x : null;
        /// <summary>The three kinds of soldiers that every people has.</summary>
        public static readonly string[] Troops = { "walker", "heavy", "flyer" };
        public CultureDef Culture(string id) => peoples.cultures.Find(x => x.id == id); public MissionDef Mission(string id) => missions.Find(x => x.id == id);
        public ModuleDef Module(string id) => modules.Find(x => x.id == id);
        public EventDef Event(string id) => !string.IsNullOrEmpty(id) && e.TryGetValue(id, out var x) ? x : null;
    }
}
