using System;
using System.Collections.Generic;

namespace MLS.Sim
{
    public class Faction : Purse
    {
        public int id; public float science; public float attitude; public bool alive = true;
        public bool met, pact, trade, ally, war, embassy, guard, seen; /// <summary>What we know about them, 0 to 1. notes: why they think what they think, "number|reason", the newest first.</summary>
        public float insight; public List<string> notes = new List<string>(); public int taught, warLost; public float warSince, nextAsk, nextLook; public Request ask; public float peaceUntil; public int gifts; public float raceProgress; public bool launched;
        // computer players
        public float budget, buildTimer, waveTimer; public int waves; public float raidTimer; public float strength = 1;
    }

    public class Building
    {
        public int id; public string type; public int faction; public V2 pos; public float hp; public float progress; public bool done;
        public List<string> queue = new List<string>(); public float work; public V2 rally; public float cooldown, lastHit = -99; public int target;
        public float pop; public float heading; public int level = 1; /// <summary>Work on the next level, 0 to 1; below 0 when nobody works on it.</summary>
        public float upgrade = -1;
    }

    public enum Order { Idle, Move, AttackMove, Attack, Hold }

    public class Unit
    {
        public int id; public string type; public int faction; public V2 pos; public float heading, aim; public float hp;
        public Order order; public V2 goal; public int target; public float cooldown, lastHit = -99; public float speed; public V2 post;
        [NonSerialized] public List<V2> path; [NonSerialized] public int step; [NonSerialized] public float repath, stuck; [NonSerialized] public int auto;
    }

    public class Shot { public int target; public V2 from, to; public float eta, dmg, splash; public string kind; public int faction; public float antiAir = 1; public bool atBuilding; }

    public class Design { public int id; public string name, hull; public List<string> parts = new List<string>(); public int faction; public bool retired; public int skin; }
    public class Ship { public int id, design; public float hp = 1; }

    public class Fleet
    {
        public int id, faction; public string name; public List<Ship> ships = new List<Ship>();
        public int sys; public List<int> path = new List<int>(); public float progress; // 0..1 along the lane to path[0]
        public int colonize = -1; public float work; public string role = ""; public int from = -1; public bool retreating; /// <summary>An order that lasts longer than one flight. home: fly home, join: become part of the Home Fleet again.</summary>
        public string errand = "";
        /// <summary>Flights inside one star system. site: the world it is at, -1 is home. goal: where it works. leg: out, survey, dig or home.</summary>
        public int site = -1, goal = -1; public string leg = ""; public float trip; public Cost load = new Cost(); public int trips; /// <summary>The world where it unloaded last; -1 is wherever the nearest harbour is.</summary>
        public int dock = -1;
    }

    public class Colony { public int faction; public float level = 1, hp = 1; public string focus = "balanced"; public float founded, bloom = -1; public List<Module> modules = new List<Module>(); }
    /// <summary>A building in a base on another world. slot: its place on the ground there.</summary>
    public class Module { public string type = ""; public int slot; public float progress; public bool done; }

    /// <summary>A people of this game's own sky.</summary>
    public class Civ : FactionDef { public string culture = ""; public int level = 2, home = -1, rival = -1; }
    /// <summary>What somebody asks of us. kind: goods, science, or fleet: be there with ships.</summary>
    public class Request { public string kind = "goods", text = ""; public int good = -1; public float n, since, until; }
    /// <summary>One of our spies. at: the people where the agent works, -1 at home. mission: empty when there is nothing to do.</summary>
    public class Agent { public int id, skill = 1, at = -1, done; public string name = "", mission = ""; public float progress; public bool trained, caught; }

    /// <summary>What a visitor of the Orbital City proposes. kind: goods, science, map or favour.</summary>
    public class Offer { public string kind = "goods"; public int give = -1, get = -1; public float giveN, getN; public string text = ""; public bool done; }
    /// <summary>A ship at the Orbital City. faction -1: a free trader. fly: 0 far away, 1 at the dock.</summary>
    public class Visitor { public int id, faction = -1, bay; public string name = "", hull = "pathfinder"; public float left, fly; public List<Offer> offers = new List<Offer>(); }
    public class City { public bool ordered, done; public float progress, upgrade = -1, next = 25, pop; public int level = 1, deals; public List<Visitor> visitors = new List<Visitor>(); }
    public class Body { public Colony colony; /// <summary>Has anybody been there? Until then nobody knows what is in the ground.</summary>
        public bool known; public float dug; }
    public class SystemState
    {
        public int id; public int owner = -1; public bool explored, visited, eventDone; public float survey; public List<Body> bodies = new List<Body>();
    }

    public class YardJob { public int design; public float progress; }
    public class Yard { public bool ordered, done; public float progress; public List<YardJob> queue = new List<YardJob>(); public int platforms; public float platformWork = -1; public int level = 1; }

    public class PendingBattle { public int sys; public List<int> attackers = new List<int>(), defenders = new List<int>(); public bool playerAttacks; public bool armada; public int enemy; public bool colonyRaid; public int wave; }
    public class Message { public double time; public string text, kind; public float x, z; public string view = ""; public int sys = -1; }

    public class GameState
    {
        public int version = 6; /// <summary>The world where this game began, and the stars nearest to it. Older games have Earth and no stars of their own.</summary>
        public Homeland home = new Homeland(); public List<SystemDef> stars = new List<SystemDef>(); public Rings rings = new Rings(); /// <summary>1 until the armada is beaten, 2 behind the rings, 3 after the last door. interlude: the page between two chapters is open.</summary>
        public int chapter = 1, pendingSign = -1; public bool interlude; /// <summary>The stars and peoples that only exist in this game.</summary>
        public List<SystemDef> extra = new List<SystemDef>(); public List<Civ> civs = new List<Civ>(); /// <summary>Peoples whose secret we know.</summary>
        public List<int> secrets = new List<int>(); public List<Agent> agents = new List<Agent>(); public float spyTimer = 420; public int pendingWho = -1; public string pendingAgent = ""; /// <summary>1 Pioneer to 6 Interstellar. roads: what the people chose at the end of every age, "" when they have not yet.</summary>
        public int age = 1; public List<string> roads = new List<string>(); public City city = new City(); public string difficulty = "Normal"; public int seed; public double time; public int nextId = 1; public Rng rng = new Rng(1);
        public List<Faction> factions = new List<Faction>();
        public List<Building> buildings = new List<Building>(); public List<Unit> units = new List<Unit>(); public List<Shot> shots = new List<Shot>();
        public List<string> techs = new List<string>(); public string research = ""; public float researchProgress; public List<string> researchQueue = new List<string>();
        public List<Design> designs = new List<Design>(); public List<Fleet> fleets = new List<Fleet>(); public List<SystemState> systems = new List<SystemState>(); public Yard yard = new Yard();
        public byte[] explored = new byte[100 * 100];
        public int objective; public List<Message> messages = new List<Message>();
        public PendingBattle battle; public string pendingEvent = ""; public int pendingEventSys = -1;
        public float threatShift; public bool signal, armadaLaunched, landing; public int armadaWave; public float armadaTimer; public int landed; public int wavesBeaten;
        public string result = ""; public string resultText = ""; public bool firstLaunch; public int barges, shipsBuilt, shipsLost, kills, battlesWon;
        public Dictionary<string, float> marks = new Dictionary<string, float>();
        public List<string> found = new List<string>(); public bool tutorial, tutEnd; public int tutPhase, tutStep; public V2 tutSpot; public List<int> tutIds = new List<int>();
    }

    /// <summary>Things that just happened, for sound and pictures. Never saved.</summary>
    public struct SimEvent { public string type; public V2 a, b; public int id, faction; public string text; public float f; }
}
