using System;
using System.Collections.Generic;

namespace MLS.Sim
{
    public static class GameInfo
    {
        public const string Title = "Man's Last Stand";
        public const string Version = "0.2.0";
    }

    public class WeaponDef { public string kind = "kinetic"; public float dmg, range, cooldown = 1, speed, splash, antiAir = 1; }

    public class Cost
    {
        public float metal, credits, parts, exotics;
        public Cost() { }
        public Cost(float m, float c, float p, float x) { metal = m; credits = c; parts = p; exotics = x; }
    }

    public class BuildingDef
    {
        public string id, name, desc, cat = "", tech = "";
        public int size = 3;
        public float hp, metal, credits, parts, exotics, time, power, sight;
        public float metalRate, creditsRate, scienceRate, partsRate, metalUse, pop;
        public bool unique, hidden, deposit;
        public WeaponDef weapon;
        public List<string> produces = new List<string>();
        public Cost Price => new Cost(metal, credits, parts, exotics);
    }

    public class UnitDef
    {
        public string id, name, desc, armour = "light", tech = "";
        public float hp, speed, metal, credits, parts, exotics, time, sight, radius = 2;
        public bool air, hidden;
        public WeaponDef weapon;
        public Cost Price => new Cost(metal, credits, parts, exotics);
    }

    public class TechDef
    {
        public string id, name, desc;
        public int era; public float cost;
        public List<string> req = new List<string>();
        public Dictionary<string, float> mod = new Dictionary<string, float>();
    }

    public class HullDef
    {
        public string id, name, desc, tech = "";
        public bool hidden, @fixed;
        public float hp, mass, length, evasion, metal, credits, parts, exotics, time;
        public List<string> slots = new List<string>();
    }

    public class ComponentDef
    {
        public string id, slot, name, desc, tech = "";
        public int tier = 1;
        public float power, mass, metal, credits, parts, exotics;
        public float thrust, hp, armour, shield, regen, scan, colony, warp, repair, dmgMod, aim, pd;
        public WeaponDef weapon;
    }

    public class FactionDef { public int id; public string key, name, @short, kind, greeting = ""; public float[] color; public float attitude; }

    public class BodyDef
    {
        public string name, type; public float size = 1, orbit = 1, metal, credits, exotics, science;
        public bool uninhabitable, home; public int moonOf = -1;
    }

    public class SystemDef
    {
        public int id; public string name, star; public float x, y, z; public int owner = -1; public string @event;
        public List<int> links = new List<int>(); public List<BodyDef> bodies = new List<BodyDef>();
    }

    public class EventChoice
    {
        public string text, result; public float science, metal, credits, exotics, threat, attitudeAll; public int reveal;
    }
    public class EventDef { public string id, title, text; public List<EventChoice> choices = new List<EventChoice>(); }

    public class ObjectiveDef { public string id, title, text, check, view = "earth"; public Dictionary<string, float> reward = new Dictionary<string, float>(); }

    public class AlienDesign { public string name, hull; public List<string> parts = new List<string>(); }
    public class AlienDef { public List<AlienDesign> designs = new List<AlienDesign>(); public List<float> weights = new List<float>(); }

    public class DifficultyDef { public float rivalIncome, rivalFirstWave, rivalWaveGap, armadaTime, armada, raid, playerIncome; }
    public class YardDef { public float metal, credits, parts, exotics, time; public int max; public Cost Price => new Cost(metal, credits, parts, exotics); }

    public class Balance
    {
        public Dictionary<string, float> start = new Dictionary<string, float>();
        public float creditsPerPop, sciencePerPop, popGrowth; public int buildSlots; public float buildRadius, laneSpeed, fleetUpkeep, unitUpkeep, landingDivisor = 120; public List<float> armadaWaves;
        public Dictionary<string, Dictionary<string, float>> vs, space;
        public YardDef yard, platform;
        public Dictionary<string, DifficultyDef> difficulty;
    }

    /// <summary>All definitions, loaded from the JSON data files.</summary>
    /// <summary>The tutorial: phases with steps. All words and conditions live in tutorial.json.</summary>
    public class TutorialDef { public float pace = 2.5f; public string end = ""; public List<TutPhase> phases = new List<TutPhase>(); }
    public class TutPhase { public string id = "", title = "", text = "", @do = ""; public List<TutStep> steps = new List<TutStep>(); }
    public class TutStep { public string id = "", title = "", text = "", keys = "", check = "", point = "", tag = "", @do = ""; public Dictionary<string, float> stock = new Dictionary<string, float>(); }

    public class Database
    {
        public List<BuildingDef> buildings; public List<UnitDef> units; public List<TechDef> techs; public List<HullDef> hulls;
        public List<ComponentDef> components; public List<FactionDef> factions; public List<SystemDef> galaxy; public List<EventDef> events;
        public List<ObjectiveDef> objectives; public Dictionary<string, AlienDef> aliens; public Balance balance; public TutorialDef tutorial;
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
                balance = Json.Read<Balance>(text("balance")), tutorial = Json.Read<TutorialDef>(text("tutorial"))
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
        public EventDef Event(string id) => !string.IsNullOrEmpty(id) && e.TryGetValue(id, out var x) ? x : null;
    }
}
