using System;
using System.Collections.Generic;
using System.Linq;

namespace MLS.Sim
{
    /// <summary>The stars: fourteen that are the same in every game, and thirty that are not. Nobody sees a star before somebody has been next to it.</summary>
    public partial class Game
    {
        public const int Maw = 13, FirstCiv = 7, NewStars = 30, NewCivs = 9;
        List<SystemDef> sky = new List<SystemDef>(); readonly Dictionary<long, List<int>> routes = new Dictionary<long, List<int>>(); int[] homes = new int[0];
        public IReadOnlyList<SystemDef> Sky => sky;
        public SystemDef SDef(int id) => sky[id];
        public int HomeOf(int f) => f >= 0 && f < homes.Length ? homes[f] : 0;

        /// <summary>Puts the fixed stars and those of this game together. Lanes always go both ways.</summary>
        void BuildSky()
        {
            sky = Db.galaxy.Select(d => new SystemDef { id = d.id, name = d.name, star = d.star, x = d.x, y = d.y, z = d.z, owner = d.owner, @event = d.@event, links = new List<int>(d.links), bodies = d.bodies }).ToList(); sky.AddRange(S.extra);
            foreach (var e in S.extra) foreach (int l in e.links) if (!sky[l].links.Contains(e.id)) sky[l].links.Add(e.id);
            routes.Clear(); homes = new int[FirstCiv + S.civs.Count]; foreach (var s in sky) if (s.owner > 0) homes[s.owner] = s.id;
        }

        /// <summary>Is this star on our map? Every star next to one where we have been is.</summary>
        public bool Known(int s) => sky[s].gal > 0 ? KnownFar(s) : S.systems[s].visited || s == Maw && S.signal || sky[s].links.Any(l => S.systems[l].visited);

        public List<int> Route(int a, int b) => FindRoute(a, b, false);
        /// <summary>The way our own ships would take: only past stars we know of.</summary>
        public List<int> OurRoute(int a, int b) { var r = FindRoute(a, b, true); return r.Count > 0 || a == b ? r : FindRoute(a, b, false); }
        List<int> FindRoute(int a, int b, bool known)
        {
            if (a == b) return new List<int>(); long key = a * 1000L + b; if (!known && routes.TryGetValue(key, out var had)) return new List<int>(had);
            if (!known && Gal(a) != Gal(b)) return new List<int>(); var dist = new Dictionary<int, float> { [a] = 0 }; var prev = new Dictionary<int, int>(); var open = new List<int> { a };
            while (open.Count > 0)
            {
                int n = open[0]; foreach (int x in open) if (dist[x] < dist[n]) n = x; open.Remove(n); if (n == b) break;
                foreach (int m in sky[n].links) { if (known && !Known(m)) continue; float c = dist[n] + LaneLength(n, m); if (dist.TryGetValue(m, out var o) && o <= c) continue; dist[m] = c; prev[m] = n; if (!open.Contains(m)) open.Add(m); }
                if (known && GreatRing && !R.shut && RingAt(n)) for (int m = 0; m < sky.Count; m++) if (Hop(n, m)) { float c = dist[n] + 9; if (dist.TryGetValue(m, out var o) && o <= c) continue; dist[m] = c; prev[m] = n; if (!open.Contains(m)) open.Add(m); }
            }
            var path = new List<int>(); if (prev.ContainsKey(b)) for (int n = b; n != a; n = prev[n]) path.Insert(0, n); if (!known) routes[key] = new List<int>(path); return path;
        }

        // ---------------------------------------------------------------- a new sky for every game
        void MakeSky()
        {
            var r = new Rng((uint)(S.seed * 7919 + 77)); S.extra.Clear(); S.civs.Clear(); var all = Db.galaxy.ToList(); var names = Db.peoples.stars.Where(n => all.All(s => s.name != n)).ToList(); int first = all.Count;
            float Far(SystemDef a, float x, float y, float z) => (float)Math.Sqrt((a.x - x) * (a.x - x) + (a.y - y) * (a.y - y) + (a.z - z) * (a.z - z));
            var spots = new List<(float x, float y, float z)>(); for (int guard = 0; guard < 6000 && spots.Count < NewStars; guard++)
            {
                float a = r.Range(0, 6.2832f), d = 34 + 146 * (float)Math.Sqrt(r.F()), x = (float)Math.Cos(a) * d, z = (float)Math.Sin(a) * d, y = r.Range(-10, 10); float room = guard < 3000 ? 19 : 14; if (all.Any(s => Far(s, x, y, z) < room) || spots.Any(s => Math.Abs(s.x - x) + Math.Abs(s.z - z) < room * 1.2f) || Far(all[Maw], x, y, z) < 30) continue; spots.Add((x, y, z));
            }
            foreach (var p in spots.OrderBy(p => p.x * p.x + p.z * p.z))
            {
                int k = r.Int(names.Count); var s = new SystemDef { id = all.Count, name = names[k], x = (float)Math.Round(p.x, 1), y = (float)Math.Round(p.y, 1), z = (float)Math.Round(p.z, 1), star = "MMMKKKGGFA"[r.Int(10)].ToString() }; names.RemoveAt(k);
                var near = all.Where(o => o.id != 0 && o.id != Maw).OrderBy(o => Far(o, s.x, s.y, s.z)).ToList(); s.links.Add(near[0].id); if (Far(near[1], s.x, s.y, s.z) < 46 && r.Chance(0.55f)) s.links.Add(near[1].id); all.Add(s); S.extra.Add(s);
            }
            // who lives where: somebody like us close by, the old ones far away
            var pool = Db.peoples.cultures.Where(c => c.home != "" && c.gal == 0).ToList(); var line = S.extra.OrderBy(e => e.x * e.x + e.z * e.z).ToList(); int[] levels = { 2, 1, 2, 3, 2, 1, 3, 2, 4 }; var at = new List<SystemDef>();
            for (int i = 0; i < NewCivs; i++)
            {
                int lv = levels[i]; var fit = pool.Where(c => c.level == lv && (i > 0 || c.temper == "open")).ToList(); if (fit.Count == 0) fit = pool; var seen = fit.Where(c => c.art && c.level == lv).ToList(); if (seen.Count > 0 && seen.Count >= levels.Skip(i).Count(l => l == lv)) fit = seen; /* whoever has a picture of their own lives in every game */ var c = fit[r.Int(fit.Count)]; pool.Remove(c); int from = i * line.Count / NewCivs; var home = line.Skip(from).FirstOrDefault(s => at.All(o => o != s && !o.links.Contains(s.id) && !s.links.Contains(o.id))) ?? line.First(s => !at.Contains(s)); at.Add(home); int id = FirstCiv + i; home.owner = id;
                S.civs.Add(new Civ { id = id, key = c.id, culture = c.id, name = c.name, @short = c.@short, kind = "alien", color = c.color.ToArray(), attitude = c.start + r.Int(11) - 5, greeting = c.greeting, level = c.level, home = home.id });
            }
            for (int i = 0; i < S.civs.Count; i++) { int o = r.Int(S.civs.Count + 2); S.civs[i].rival = o >= S.civs.Count ? 3 + o - S.civs.Count : o == i ? 5 : FirstCiv + o; }
            var wild = Db.events.Where(e => e.id.StartsWith("g_")).Select(e => e.id).ToList(); foreach (var s in S.extra) { Worlds(s, r); if (s.owner < 0 && wild.Count > 0 && r.Chance(0.5f)) { int k = r.Int(wild.Count); s.@event = wild[k]; wild.RemoveAt(k); } }
        }
        /// <summary>Gives a star its worlds. The numbers come from the worlds that were made by hand, so nothing falls out of balance.</summary>
        void Worlds(SystemDef s, Rng r)
        {
            var hand = Db.galaxy.Skip(1).Where(g => g.id != Maw).SelectMany(g => g.bodies).Where(b => !b.home && b.type != "earth").ToList(); string letters = "bcdefg"; int n = s.owner > 0 ? 1 + r.Int(2) : 1 + r.Int(3) + (r.Chance(0.3f) ? 1 : 0); float orbit = r.Range(1.0f, 1.6f);
            if (s.owner > 0) { var c = CultureOf(s.owner); var home = new BodyDef { name = c.home, type = c.world, size = c.world == "gas" ? 2.1f : r.Range(0.85f, 1.15f), orbit = orbit, home = true, metal = 2, credits = 2.4f, science = 0.8f, rare = 0.03f }; s.bodies.Add(home); orbit += r.Range(1.0f, 1.5f); }
            for (int i = 0; i < n; i++)
            {
                var t = hand[r.Int(hand.Count)]; float k = r.Range(0.8f, 1.25f); bool field = t.field; var b = new BodyDef { name = s.name + (field ? " Field" : " " + letters[i]), type = t.type, size = t.size * r.Range(0.85f, 1.15f), orbit = orbit, field = field, uninhabitable = t.uninhabitable || s.owner > 0 && r.Chance(0.5f), science = (float)Math.Round(t.science * k, 2), dig = new Dictionary<string, float>(t.dig), stock = t.stock, find = field ? t.find : "" };
                for (int g = 0; g < Goods.Count; g++) b[g] = (float)Math.Round(t[g] * k, 3); s.bodies.Add(b); orbit += r.Range(0.9f, 1.5f) + (t.size > 1.5f ? 0.6f : 0);
            }
        }
        /// <summary>The state that belongs to the new stars and peoples: worlds, factions, fleets at home.</summary>
        void SettleSky()
        {
            for (int i = S.systems.Count; i < sky.Count; i++) { var d = sky[i]; var s = new SystemState { id = i, owner = d.owner, eventDone = string.IsNullOrEmpty(d.@event) }; foreach (var b in d.bodies) s.bodies.Add(new Body { known = b.home }); S.systems.Add(s); }
            for (int i = S.factions.Count; i < FirstCiv + S.civs.Count; i++) { var c = S.civs[i - FirstCiv]; S.factions.Add(new Faction { id = i, attitude = c.attitude, raidTimer = 240, nextAsk = 60 }); if (c.level > 1) Arm(c); }
        }
        /// <summary>Ships in the style of their kind, and a guard at home.</summary>
        void Arm(Civ c)
        {
            var style = Db.aliens[CultureOf(c.id).style == "" ? "ommi" : CultureOf(c.id).style]; foreach (var d in style.designs) if (c.level > 2 || Db.Hull(d.hull).length <= Db.Hull("frigate").length) S.designs.Add(new Design { id = S.nextId++, name = c.@short + " " + Db.Hull(d.hull).name, hull = d.hull, parts = d.parts.ToList(), faction = c.id });
            var g = NewFleet(c.id, HomeOf(c.id), c.@short + " Home Guard", "garrison"); Grow(g, GuardStrength(c.id));
        }
    }
}
