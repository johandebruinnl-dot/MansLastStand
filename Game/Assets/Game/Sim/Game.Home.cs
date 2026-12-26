using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace MLS.Sim
{
    /// <summary>Everything a world to begin on can be made of: names, climates, small gifts and what a barge finds.</summary>
    public class HomeBook
    {
        public float earth = 0.15f; public List<string> worlds = new List<string>(), moons = new List<string>(), suns = new List<string>(), stars = new List<string>(), planets = new List<string>(); public List<ClimateDef> climates = new List<ClimateDef>(); public Dictionary<string, string> shapes = new Dictionary<string, string>(); public List<TraitDef> traits = new List<TraitDef>(); public Dictionary<string, List<string>> finds = new Dictionary<string, List<string>>();
    }
    public class ClimateDef { public string id = "", text = ""; public bool earth; }
    public class TraitDef { public string id = "", name = "", text = ""; public Dictionary<string, float> mod = new Dictionary<string, float>(); }

    /// <summary>The world where a game begins. What stands here is the Earth of every game before 0.8.0.</summary>
    public class Homeland
    {
        public string world = "Earth", moon = "the Moon", sun = "Sol", climate = "green", trait = ""; public int land = WorldMap.Old, order = 3; public bool Earth => world == "Earth";
    }

    /// <summary>
    /// A new home for every game: the world with its land, climate and one small gift, the moon, the other planets, and the stars next door.
    /// The numbers come from the worlds that were made by hand, so a strange home is as good a home as Earth.
    /// </summary>
    public partial class Game
    {
        /// <summary>Games since 0.8.0 have stars of their own; older ones the fourteen from galaxy.json.</summary>
        List<SystemDef> Near => S.stars.Count > 0 ? S.stars : Db.galaxy;
        public Homeland Home => S.home;
        /// <summary>The moon of our own world: where the barge goes first, and where the door lies.</summary>
        public int MoonBody { get { var l = sky[0].bodies; int h = l.FindIndex(b => b.home); return l.FindIndex(b => b.moonOf == h); } }
        /// <summary>The name of a world in the middle of a sentence: "the Moon", "the Ceres Field", "Mars".</summary>
        public string Place(int sys, int body) { var b = SDef(sys).bodies[body]; return sys == 0 && body == MoonBody ? S.home.moon : b.field ? "the " + b.name : b.name; }

        static readonly Regex HereWords = new Regex(@"\b(Earth|Sol|(?:[Tt]he|[Oo]ur own|[Oo]ur) Moon)\b", RegexOptions.CultureInvariant);
        /// <summary>All texts speak of Earth, the Moon and Sol. This puts the names of this game in their place.</summary>
        public string Local(string t) => Local(t, S.home);
        public static string Local(string t, Homeland h) => string.IsNullOrEmpty(t) || h == null || h.Earth ? t : HereWords.Replace(t, m => m.Value == "Earth" ? h.world : m.Value == "Sol" ? h.sun : h.moon);
        /// <summary>The finds at the stars were written for fourteen fixed names; in a new sky they happen somewhere else.</summary>
        string Elsewhere(string t)
        {
            int at = S.pendingEventSys; if (S.stars.Count == 0 || at < 1 || at >= S.stars.Count) return t; var a = Db.galaxy.FirstOrDefault(d => !string.IsNullOrEmpty(d.@event) && d.@event == S.pendingEvent); if (a == null) return t; var b = S.stars[at];
            for (int i = 0; i < a.bodies.Count && i < b.bodies.Count; i++) t = t.Replace(a.bodies[i].name, b.bodies[i].name); t = t.Replace(a.name, b.name); int k = a.name.IndexOf("'s Star", StringComparison.Ordinal); if (k > 0) t = t.Replace(a.name.Substring(0, k), b.name); if (a.name.StartsWith("Sirius")) t = t.Replace("Sirius", b.name); return t;
        }

        // ---------------------------------------------------------------- one home, from one number
        /// <summary>The home that belongs to this number. The menu shows it before the game begins.</summary>
        public static Homeland HomeOf(Database db, int seed, bool earth = false) => Cradle(db, seed, earth, out _, out _);
        static Homeland Cradle(Database db, int seed, bool earth, out SystemDef sun, out Rng r)
        {
            r = new Rng((uint)(seed * 15485863 + 101)); var k = db.home; earth |= r.F() < k.earth; string One(List<string> l, Rng q) => l[q.Int(l.Count)]; var h = new Homeland { land = 1000 + seed }; var fit = k.climates.Where(c => c.earth || !earth).ToList(); h.climate = fit[r.Int(fit.Count)].id; h.trait = k.traits[r.Int(k.traits.Count)].id;
            if (earth) { sun = Copy(db.galaxy[0], 1); return h; }
            h.world = One(k.worlds, r); h.moon = One(k.moons, r); h.sun = One(k.suns, r); sun = Suns(db, h, r); int home = sun.bodies.FindIndex(b => b.home); float mine = sun.bodies[home].orbit; h.order = 1 + sun.bodies.Count(b => b.moonOf < 0 && !b.field && b.orbit < mine); return h;
        }
        static BodyDef Copy(BodyDef t, float k)
        {
            var b = new BodyDef { name = t.name, type = t.type, find = t.find, size = t.size, orbit = t.orbit, science = (float)Math.Round(t.science * k, 2), dig = new Dictionary<string, float>(t.dig), stock = t.stock, uninhabitable = t.uninhabitable, home = t.home, field = t.field, moonOf = t.moonOf }; for (int g = 0; g < Goods.Count; g++) b[g] = (float)Math.Round(t[g] * k, 3); return b;
        }
        static SystemDef Copy(SystemDef d, float k) => new SystemDef { id = d.id, name = d.name, star = d.star, x = d.x, y = d.y, z = d.z, owner = d.owner, gal = d.gal, @event = d.@event, links = new List<int>(d.links), bodies = d.bodies.Select(b => Copy(b, k)).ToList() };

        /// <summary>The planets around our sun. Every home has what Sol has: metal near the fire, ice and helium-3 on the moon, two giants with a moon of their own, and three belts of stones.</summary>
        static SystemDef Suns(Database db, Homeland h, Rng r)
        {
            var sol = db.galaxy[0].bodies; var names = db.home.planets.ToList(); string Name() { int k = r.Int(names.Count); string n = names[k]; names.RemoveAt(k); return n; } string Find(string kind) { var l = db.home.finds[kind]; return l[r.Int(l.Count)]; } string Any(params string[] l) => l[r.Int(l.Length)];
            BodyDef New(string like, string find, string type, float small, float large)
            {
                var b = Copy(sol.Find(x => x.name == like), r.Range(0.88f, 1.14f)); b.name = Name() + (b.field ? " Field" : ""); b.type = type; b.find = Find(find); b.size = (float)Math.Round(r.Range(small, large), 2); b.moonOf = -1; b.stock = (float)Math.Round(b.stock * r.Range(0.9f, 1.15f) / 100) * 100;
                float sum = 0; foreach (var g in b.dig.Keys.ToList()) sum += b.dig[g] *= r.Range(0.85f, 1.18f); foreach (var g in b.dig.Keys.ToList()) { bool main = sol.Find(x => x.name == like).dig[g] >= 0.3f; b.dig[g] = (float)Math.Round(Math.Max(main ? 0.31f : 0.03f, b.dig[g] / sum), 2); } return b;
            }
            var d = new SystemDef { id = 0, name = h.sun, star = "GGKKFG"[r.Int(6)].ToString(), owner = 0, links = new List<int>(db.galaxy[0].links) };
            var home = new BodyDef { name = h.world, type = "earth", size = (float)Math.Round(r.Range(0.86f, 1.12f), 2), uninhabitable = true, home = true };
            // the stony worlds, from the sun outwards
            var row = new List<BodyDef> { New("Mercury", "hot", Any("barren", "lava", "barren"), 0.42f, 0.66f) }; for (int n = r.Int(3); n > 0; n--) row.Add(New("Venus", "dead", "toxic", 0.7f, 1.05f)); row.Add(home); row.Add(New("Mars", "red", Any("desert", "desert", "barren", "ocean"), 0.5f, 0.8f)); if (r.Chance(0.45f)) { var c = New("Mars", "cold", Any("ice", "ice", "barren"), 0.35f, 0.6f); c.stock = 1800; row.Add(c); }
            if (r.Chance(0.5f)) { int k = r.Int(row.Count - 1); (row[k], row[k + 1]) = (row[k + 1], row[k]); }
            float at = r.Range(0.9f, 1.2f); foreach (var b in row) { b.orbit = at; at += r.Range(0.52f, 0.78f); }
            // the giants, with the belts before, between or behind them
            var big = new List<BodyDef> { New("Jupiter", "gas", "gas", 2.0f, 2.8f), New("Saturn", "ringed", "ringed", 1.8f, 2.5f) }; if (r.Chance(0.35f)) big.Add(New("Jupiter", "gas", Any("gas", "ringed"), 1.5f, 2.1f)); for (int k = big.Count - 1; k > 0; k--) { int q = r.Int(k + 1); (big[k], big[q]) = (big[q], big[k]); }
            var stones = new List<BodyDef> { New("Vesta Field", "metalfield", "field", 0.75f, 0.9f), New("Ceres Field", "icefield", "field", 0.75f, 0.9f), New("Hilda Field", "oddfield", "field", 0.7f, 0.85f) }; int outer = r.Chance(0.4f) ? 1 + r.Int(2) : -1; float belt = at - 0.1f; for (int k = 0; k < 3; k++) if (k != outer) { stones[k].orbit = belt; belt += 0.3f; } at = belt + 0.35f;
            foreach (var b in big) { b.orbit = at; at += r.Range(1.15f, 1.5f); } if (outer >= 0) stones[outer].orbit = at - 0.45f;
            float last = Math.Max(big[big.Count - 1].orbit, outer >= 0 ? stones[outer].orbit : 0), shrink = last > 6.7f ? 6.7f / last : 1; foreach (var b in row.Concat(big).Concat(stones)) b.orbit = (float)Math.Round(b.orbit * shrink, 2);
            // who goes around whom
            void Put(BodyDef b, int of) { b.moonOf = of; b.orbit = d.bodies[of].orbit; d.bodies.Add(b); }
            d.bodies.AddRange(row); int me = d.bodies.IndexOf(home); var moon = New("Moon", "moon", Any("moon", "moon", "barren", "ice", "desert"), 0.34f, 0.5f); moon.name = h.moon; Put(moon, me);
            if (r.Chance(0.3f)) { string two = h.moon; while (two == h.moon) two = db.home.moons[r.Int(db.home.moons.Count)]; Put(new BodyDef { name = two, type = Any("barren", "moon"), size = 0.2f, uninhabitable = true, find = Find("small"), dig = new Dictionary<string, float> { ["metal"] = 0.45f, ["rock"] = 0.4f, ["rare"] = 0.15f }, stock = 900 }, me); }
            int first = d.bodies.Count; d.bodies.AddRange(big); int g1 = first + r.Int(big.Count), g2 = first + r.Int(big.Count); Put(New("Europa", "ice", Any("ice", "ice", "ocean"), 0.32f, 0.48f), g1); Put(New("Titan", "fog", Any("toxic", "toxic", "desert"), 0.36f, 0.52f), g2); d.bodies.AddRange(stones); return d;
        }

        /// <summary>Our own world for this game, and the thirteen stars that lie nearest: turned, mirrored, renamed, and with other finds.</summary>
        void MakeHome(bool earth)
        {
            S.home = Cradle(Db, S.seed, earth, out var sun, out var r); var h = S.home; var l = Db.galaxy.Select(d => Copy(d, 1)).ToList(); sun.id = 0; l[0] = sun; S.stars = l;
            float a = r.Range(0, 6.2832f), c = (float)Math.Cos(a), s = (float)Math.Sin(a), flip = r.Chance(0.5f) ? 1 : -1; foreach (var d in l.Skip(1)) { float x = d.x * flip + r.Range(-3.5f, 3.5f), z = d.z + r.Range(-3.5f, 3.5f); d.x = (float)Math.Round(x * c - z * s, 1); d.z = (float)Math.Round(x * s + z * c, 1); d.y = (float)Math.Round(d.y + r.Range(-3, 3), 1); }
            // what lies at the free stars: near ones trade with near ones, far ones with far ones
            void Mix(params int[] ids) { for (int k = ids.Length - 1; k > 0; k--) { var p = l[ids[k]]; var q = l[ids[r.Int(k + 1)]]; (p.bodies, q.bodies) = (q.bodies, p.bodies); (p.@event, q.@event) = (q.@event, p.@event); } } Mix(1, 2, 3); Mix(4, 7, 8, 11, 12);
            var names = h.Earth ? new List<string>() : Db.home.stars.ToList(); var worlds = Db.home.planets.Where(n => sun.bodies.All(b => b.name != n && b.name != n + " Field")).ToList(); foreach (var d in l.Skip(1))
            {
                if (!h.Earth && d.id != Maw) { int k = r.Int(names.Count); d.name = names[k]; names.RemoveAt(k); } if (d.owner >= 0) continue; if (!h.Earth) d.star = "MMMKKGFA"[r.Int(8)].ToString();
                for (int i = 0; i < d.bodies.Count; i++) { var b = Copy(d.bodies[i], r.Range(0.88f, 1.14f)); b.size *= r.Range(0.88f, 1.14f); if (r.Chance(0.4f)) { int k = r.Int(worlds.Count); b.name = worlds[k]; worlds.RemoveAt(k); } else b.name = d.name + " " + "bcdefg"[i]; b.orbit = (float)Math.Round(b.orbit * r.Range(0.92f, 1.08f), 2); d.bodies[i] = b; }
            }
        }
        /// <summary>One line about a home, for the menu: what it is called, how it looks, and its gift.</summary>
        public static string Describe(Database db, Homeland h, string shape) { var c = db.home.climates.Find(x => x.id == h.climate); return $"{c?.text} {(db.home.shapes.TryGetValue(shape, out var t) ? t : "")}".Trim(); }
        public TraitDef Trait => Db.home.traits.Find(x => x.id == S.home.trait);
    }
}
