using System;
using System.Collections.Generic;
using System.Linq;

namespace MLS.Sim
{
    // ---------------------------------------------------------------- definitions, from rings.json
    public class SignDef { public string name = "", text = ""; }
    /// <summary>Another galaxy. good: what only grows or lies there. elder: the culture that watches over it.</summary>
    public class FarDef { public string name = "", about = "", good = "", elder = "", people = ""; public List<string> stars = new List<string>(), worlds = new List<string>(), events = new List<string>(); }
    public class RingsDef { public LevelDef door = new LevelDef(), great = new LevelDef(), last = new LevelDef(), bloom = new LevelDef(), team = new LevelDef(); public List<SignDef> signs = new List<SignDef>(); public List<FarDef> galaxies = new List<FarDef>(); public List<string> leaders = new List<string>(); public string chapter = "", end = ""; }

    // ---------------------------------------------------------------- state
    public class Sign { public int sys; public bool found; }
    /// <summary>People who walk through the door. at: the star where they are, -1 at home. leg: out, work, wait or home. dig: they go back for more until told otherwise.</summary>
    public class Team { public int id, at = -1, goal = -1, skill = 1, trips; public string name = "", leg = ""; public bool dig; public float progress, rest; public Cost load = new Cost(); }
    public class Rings
    {
        /// <summary>0: nobody knows of it. 1: we know where it lies. 2: people dig it out. 3: awake.</summary>
        public int stage; public float work; public bool shut, broken; /// <summary>Until then the door can not be opened again.</summary>
        public float jammed; /// <summary>The ring for ships, and the last door: below 0 not begun, 1 done.</summary>
        public float great = -1, last = -1; public int calls; public List<Sign> signs = new List<Sign>(); public List<Team> teams = new List<Team>();
        /// <summary>How much the old ones of every galaxy have noticed of us, 0 to 100, and how far they went about it. Place 0 is our own galaxy and stays empty.</summary>
        public List<float> notice = new List<float> { 0, 0, 0 }; public List<int> heed = new List<int> { 0, 0, 0 }; public int strikeBy = -1, strikes; public float strikeIn, strikeSize;
    }

    /// <summary>
    /// The second chapter. Somebody was here before us and left signs at seven places, a door on the Moon, and rings among the stars.
    /// Teams walk through the door, fleets fly through the great ring, and in the galaxies behind it somebody notices.
    /// </summary>
    public partial class Game
    {
        public const int FarStars = 9, FarCivs = 4; public Rings R => S.rings; public int Gal(int sys) => sky[sys].gal; public FarDef Far(int gal) => Db.rings.galaxies[gal - 1];
        public string GalaxyName(int gal) => gal == 0 ? "Our own galaxy" : Far(gal).name; public int GalOf(int f) => f < 0 ? 0 : sky[HomeOf(f)].gal;
        public int EntryOf(int gal) => gal == 0 ? 0 : sky.FindIndex(s => s.gal == gal); public int ElderOf(int gal) => S.civs.First(c => c.level == 5 && sky[c.home].gal == gal).id;
        public int Signs => R.signs.Count(x => x.found); public bool DoorAwake => R.stage == 3; public bool GreatRing => R.great >= 1; public int MaxTeams => Math.Max(1, (int)Math.Round(Mod("teams")));

        // ---------------------------------------------------------------- two more galaxies
        void MakeFar()
        {
            string[] suns = { "KGFKMAGKF", "GKMGFKGMG" }; for (int g = 1; g <= Db.rings.galaxies.Count; g++)
            {
                var def = Far(g); var r = new Rng((uint)(S.seed * 104729 + g * 97 + 5)); int first = Db.galaxy.Count + S.extra.Count; float turn = r.Range(0, 6.2832f); var spots = new List<(float x, float y, float z)> { ((float)Math.Cos(turn) * 74, 0, (float)Math.Sin(turn) * 74) };
                for (int guard = 0; guard < 8000 && spots.Count < FarStars; guard++) { float a = r.Range(0, 6.2832f), d = 88 * (float)Math.Sqrt(r.F()), x = (float)Math.Cos(a) * d, z = (float)Math.Sin(a) * d; if (spots.All(s => (s.x - x) * (s.x - x) + (s.z - z) * (s.z - z) > (guard < 4000 ? 900 : 480))) spots.Add((x, r.Range(-9, 9), z)); }
                float D((float x, float y, float z) p, (float x, float y, float z) q) => (float)Math.Sqrt((p.x - q.x) * (p.x - q.x) + (p.y - q.y) * (p.y - q.y) + (p.z - q.z) * (p.z - q.z)); var line = spots.OrderBy(p => D(p, spots[0])).ToList(); var names = def.stars.Skip(1).ToList(); var made = new List<SystemDef>();
                for (int i = 0; i < line.Count; i++)
                {
                    string n = def.stars[0]; if (i > 0) { int k = r.Int(names.Count); n = names[k]; names.RemoveAt(k); } var s = new SystemDef { id = first + i, gal = g, name = n, star = suns[g - 1][r.Int(9)].ToString(), x = (float)Math.Round(line[i].x, 1), y = (float)Math.Round(line[i].y, 1), z = (float)Math.Round(line[i].z, 1) };
                    if (i > 0) { var near = Enumerable.Range(0, i).OrderBy(k => D(line[k], line[i])).ToList(); s.links.Add(first + near[0]); if (near.Count > 1 && D(line[near[1]], line[i]) < 58 && r.Chance(0.5f)) s.links.Add(first + near[1]); } made.Add(s);
                }
                void Home(SystemDef s, string culture) { var c = Db.Culture(culture); int id = FirstCiv + S.civs.Count; s.owner = id; S.civs.Add(new Civ { id = id, key = c.id, culture = c.id, name = c.name, @short = c.@short, kind = "alien", color = c.color.ToArray(), attitude = c.start, greeting = c.greeting, level = c.level, home = s.id, rival = -1 }); }
                Home(made[2], def.people); Home(made[made.Count - 1], def.elder); var tales = def.events.ToList(); foreach (var s in made) { FarWorlds(s, r, def); if (s.owner < 0 && s != made[0] && tales.Count > 0) { int k = r.Int(tales.Count); s.@event = tales[k]; tales.RemoveAt(k); } } S.extra.AddRange(made);
            }
            // where the seven signs lie: at home, at three stars of our own, and at three out there
            int far = Db.galaxy.Count + S.extra.Count(s => s.gal == 0); var q = new Rng((uint)(S.seed * 31337 + 11)); R.signs.Clear(); void Put(int sys) => R.signs.Add(new Sign { sys = sys }); Put(0); Put(1 + q.Int(3)); var mid = S.extra.Where(s => s.gal == 0 && s.owner < 0 && s.x * s.x + s.z * s.z > 1600 && s.x * s.x + s.z * s.z < 9000).ToList(); if (mid.Count == 0) mid = S.extra.Where(s => s.gal == 0 && s.owner < 0).ToList(); Put(mid[q.Int(mid.Count)].id); Put(10); Put(far + 4 + q.Int(2)); Put(far + FarStars + 3 + q.Int(2)); Put(far + FarStars + 6 + q.Int(2));
        }
        void FarWorlds(SystemDef s, Rng r, FarDef def)
        {
            int n = 2 + r.Int(2); float orbit = r.Range(1.1f, 1.7f); string letters = "bcde"; bool elder = s.owner > 0; if (elder) { var c = CultureOf(s.owner); s.bodies.Add(new BodyDef { name = c.home, type = c.world, size = r.Range(0.9f, 1.15f), orbit = orbit, home = true, metal = 2, credits = 3, science = 2 }); orbit += r.Range(1.0f, 1.4f); }
            for (int i = 0; i < n; i++)
            {
                string t = i == 0 ? def.worlds[r.Int(def.worlds.Count)] : r.Chance(0.3f) ? "gas" : r.Chance(0.2f) ? "field" : def.worlds[r.Int(def.worlds.Count)]; bool gas = t == "gas", field = t == "field"; float k = r.Range(0.85f, 1.2f); var b = new BodyDef { name = s.name + (field ? " Field" : " " + letters[i]), type = field ? "barren" : t, field = field, uninhabitable = gas || field, orbit = orbit, size = gas ? r.Range(1.9f, 2.5f) : r.Range(0.6f, 1.1f), stock = 3000, metal = 2.2f * k, credits = 1.6f * k, science = (float)Math.Round(1.6f * k, 2) };
                b.dig[def.good] = gas ? 0.15f : 0.5f; if (gas) b.dig["helium"] = 0.85f; else { b.dig["rare"] = 0.2f; b.dig["exotics"] = 0.1f; b.dig["metal"] = 0.2f; } b[Goods.Index(def.good)] = (float)Math.Round(0.045f * k, 3); b.rare = 0.05f; s.bodies.Add(b); orbit += r.Range(1.0f, 1.5f) + (gas ? 0.6f : 0);
            }
        }
        /// <summary>The world where the door stands: our Moon, or the first solid ground there.</summary>
        public int DoorBody(int sys) { var l = sky[sys].bodies; int k = sys == 0 ? MoonBody : l.FindIndex(b => !b.field && b.type != "gas" && b.type != "ringed"); return k < 0 ? 0 : k; }
        public bool HasDoor(int sys) => sys == 0 || Gal(sys) > 0 || R.signs.Any(x => x.sys == sys && x.found);
        /// <summary>Can ships come out of a ring here?</summary>
        public bool RingAt(int sys) => sys == 0 ? GreatRing : sys == 10 ? R.signs.Count > 3 && R.signs[3].found && !R.broken : Gal(sys) > 0 && sys == EntryOf(Gal(sys)) && (S.systems[sys].visited || Known(sys));
        /// <summary>The other rings where a ship comes out that flies in here.</summary>
        public List<int> RingEnds(int from) => !GreatRing || R.shut || !RingAt(from) ? new List<int>() : Enumerable.Range(0, sky.Count).Where(s => s != from && RingAt(s)).ToList();
        public string EndName(int sys) => Gal(sys) > 0 ? GalaxyName(Gal(sys)) : SDef(sys).name;
        /// <summary>Is a ship of ours there, or on its way to it?</summary>
        bool Bound_(int sys) => S.fleets.Any(f => f.faction == 0 && f.ships.Count > 0 && Bound(f) == sys);
        public bool Lane(int a, int b) => sky[a].links.Contains(b); bool Hop(int a, int b) => a != b && GreatRing && !R.shut && RingAt(a) && RingAt(b);
        bool KnownFar(int s) => DoorAwake && (s == EntryOf(Gal(s)) ? Gal(s) == 1 || R.signs[4].found && GreatRing : sky[s].links.Any(l => S.systems[l].visited)) || S.systems[s].visited;
        /// <summary>Is there a star of this galaxy on our map?</summary>
        public bool GalaxyOpen(int gal) => gal == 0 || Known(EntryOf(gal));

        // ---------------------------------------------------------------- the signs and the door
        void TickSigns()
        {
            if (S.pendingEvent != "" || S.battle != null) return; for (int i = 0; i < R.signs.Count; i++)
            {
                var x = R.signs[i]; if (x.found || !(i == 0 ? S.systems[0].bodies[DoorBody(0)].dug > 90 : S.systems[x.sys].explored && (i > 3 || Has("oldstone")))) continue;
                x.found = true; Me.science += 250 + 150 * i; S.pendingEvent = "sign"; S.pendingEventSys = x.sys; S.pendingSign = i; Mark("sign" + Signs); Emit("sign", default, default, i); return;
            }
            if (R.stage == 0 && Has("address")) { R.stage = 1; Say("The signs are an address, and the first line of it is ours. The door lies under the dust of the Moon, not far from where the barge digs.", "discovery", "ring"); Emit("find"); }
        }
        public string DoorProblem() => R.stage == 0 ? "Nobody knows where it is" : R.stage > 1 ? "" : Missing(Db.rings.door.Price);
        public string DigDoor() { if (R.stage != 1) return R.stage == 0 ? "Nobody knows where it is" : "People are at work"; string p = DoorProblem(); if (p != "") return p; Pay(Db.rings.door.Price); R.stage = 2; R.work = 0; Emit("place"); return ""; }
        public string GreatProblem() => !Has("greatring") ? "Research The Great Ring first" : R.great >= 1 ? "It is there" : R.great >= 0 ? "The builders are at work" : Missing(Db.rings.great.Price);
        public string OrderGreat() { string p = GreatProblem(); if (p != "") return p; Pay(Db.rings.great.Price); R.great = 0; Emit("place"); return ""; }
        public string ShutProblem() => !DoorAwake ? "The door is asleep" : R.last >= 0 && R.last < 1 ? "Not now. The last door is opening" : R.shut && R.jammed > S.time ? $"It is jammed for {Math.Ceiling(R.jammed - S.time)} more seconds" : "";
        /// <summary>A door that is shut keeps people in and others out, and it is quiet behind it.</summary>
        public string ShutDoor(bool shut) { string p = ShutProblem(); if (p != "" || R.shut == shut) return p; R.shut = shut; Say(shut ? "The door is shut. Whoever is out there waits on the other side." : "The door is open again.", "info", "ring"); Emit(shut ? "doorshut" : "dooropen"); return ""; }
        public string LastProblem() => !Has("lastdoor") ? "Research The Last Address first" : R.last >= 1 ? "It is open" : R.last >= 0 ? "It is opening" : R.shut ? "The door is shut" : R.strikeBy >= 0 ? "Not while somebody is coming through" : Missing(Db.rings.last.Price);
        public string OpenLast()
        {
            string p = LastProblem(); if (p != "") return p; Pay(Db.rings.last.Price); R.last = 0; R.calls = 0; Say("Seven signs burn on the ring. Dust dances on the Moon. Everybody in three galaxies can hear this.", "alarm", "ring"); Emit("lastdoor"); return "";
        }
        /// <summary>Do the old ones of this galaxy let us pass?</summary>
        public bool ElderFriend(int gal) { var x = S.factions[ElderOf(gal)]; return !x.alive || x.ally || x.pact; }

        // ---------------------------------------------------------------- teams
        public string NewTeamProblem() => !DoorAwake ? "The door is asleep" : R.teams.Count >= MaxTeams ? MaxTeams < 3 ? $"We can have {MaxTeams}. Knowledge of the Ancients allows more" : "That is as many as the door can take" : Missing(Db.rings.team.Price);
        public string NewTeam() { string p = NewTeamProblem(); if (p != "") return p; Pay(Db.rings.team.Price); AddTeam().rest = 20; Emit("place"); return ""; }
        Team AddTeam() { var free = Db.rings.leaders.Where(n => R.teams.All(t => t.name != n)).ToList(); var x = new Team { id = S.nextId++, name = free[S.rng.Int(free.Count)] }; R.teams.Add(x); return x; }
        public Team TeamById(int id) => R.teams.FirstOrDefault(t => t.id == id);
        /// <summary>The world where a team finds the most, and what one trip brings.</summary>
        int BestBody(int sys) { int best = -1; float top = 0; var l = sky[sys].bodies; for (int i = 0; i < l.Count; i++) { if (l[i].type == "gas" || l[i].dig.Count == 0) continue; float v = l[i].dig.Sum(x => x.Value * Value(Goods.Index(x.Key))) * Richness(sys, i); if (v > top) { top = v; best = i; } } return best; }
        public Cost TeamLoad(Team t, int sys) { var c = new Cost(); int b = BestBody(sys); if (b < 0) return c; float n = 26 * (1 + 0.12f * (t.skill - 1)) * Richness(sys, b); foreach (var x in sky[sys].bodies[b].dig) c[Goods.Index(x.Key)] += x.Value * n; return c; }
        public string TeamProblem(Team t, int sys, bool dig)
        {
            if (t == null) return "No team"; if (!DoorAwake) return "The door is asleep"; if (R.shut) return "The door is shut"; if (t.leg != "") return "They are out there"; if (t.rest > 0) return "They need to rest"; if (sys == 0 || !HasDoor(sys)) return "There is no door"; if (!Known(sys)) return "We do not have the address"; int own = S.systems[sys].owner; if (own > 0 && S.factions[own].met && AtWar(own)) return "They would not come back alive";
            if (Gal(sys) == 2 && !S.systems[EntryOf(2)].explored) return "The door there is overgrown. A ship has to go first, through the Great Ring"; return !dig ? S.systems[sys].explored ? "We have been there" : "" : !S.systems[sys].explored ? "Somebody has to look first" : own > 0 ? "It belongs to the " + FDef(own).@short : BestBody(sys) < 0 ? "There is nothing to carry" : "";
        }
        public string SendTeam(int team, int sys, bool dig) { var t = TeamById(team); string p = TeamProblem(t, sys, dig); if (p != "") return p; t.goal = sys; t.dig = dig; t.leg = "out"; t.progress = 0; Emit("teamout", default, default, t.id); return ""; }
        /// <summary>Come home, with whatever they have.</summary>
        public void CallTeam(int team) { var t = TeamById(team); if (t == null || t.leg == "") return; t.dig = false; if (t.leg == "work") { t.leg = "home"; t.progress = 0; } else if (t.leg == "out") { t.leg = ""; t.progress = 0; t.goal = -1; } }
        /// <summary>One trip only.</summary>
        public void CallAfter(int team) { var t = TeamById(team); if (t != null) t.dig = false; }
        public float TeamTime(string leg) => leg == "work" ? 50 / Mod("walk") / Pace : 6;
        void TickTeams(float dt)
        {
            foreach (var t in R.teams.ToList())
            {
                if (t.leg == "") { if (t.rest > 0) t.rest = Math.Max(0, t.rest - dt); continue; } if (t.leg == "wait") { if (R.shut) continue; t.leg = "home"; t.progress = 0; } t.progress += dt / TeamTime(t.leg); if (t.progress < 1) continue; t.progress = 0;
                if (t.leg == "out") { t.at = t.goal; t.leg = "work"; Emit("teamthere", default, default, t.id); continue; }
                if (t.leg == "work")
                {
                    if (S.pendingEvent != "") { t.progress = 0.99f; continue; } int s = t.at, g = Gal(s); if (!S.systems[s].explored) TeamLooks(t, s); else { t.load = TeamLoad(t, s); int b = BestBody(s); if (b >= 0) S.systems[s].bodies[b].dug += t.load.Sum; if (g > 0) Heed(g, 5.5f); } t.leg = R.shut ? "wait" : "home"; continue;
                }
                t.trips++; if (t.trips % 4 == 0 && t.skill < 5) t.skill++; string got = LoadText(t.load); for (int k = 0; k < Goods.Count; k++) if (t.load[k] > 0) Gain(k, t.load[k]); bool more = t.dig && !R.shut && t.goal >= 0; if (t.load.Sum > 0.5f && (t.trips <= 2 || !more)) Say($"{t.name}'s team is back from {sky[t.at].name}: {got}.", "goal", "ring"); t.load = new Cost(); t.at = -1; Mark("walk"); Emit("teamhome", default, default, t.id);
                if (more && !(S.systems[t.goal].owner > 0)) { t.leg = "out"; Emit("teamout", default, default, t.id); } else { t.leg = ""; t.goal = -1; t.dig = false; }
            }
        }
        void TeamLooks(Team t, int s)
        {
            var y = S.systems[s]; int g = Gal(s); y.explored = y.visited = true; foreach (var w in y.bodies) w.known = true; float gain = (g > 0 ? 900 : 350) * Mod("walk"); Me.science += gain; if (g > 0) { var c = TeamLoad(t, s); foreach (var k in new[] { Goods.Glass, Goods.Amber }) t.load[k] = c[k]; Heed(g, 8); Mark("galaxy" + g); }
            Say($"{t.name}'s team stood on {sky[s].bodies[DoorBody(s)].name}, under {(g > 0 ? "another sky" : "the light of " + sky[s].name)}. (+{gain:0} science)", "discovery", g > 0 ? "galaxy" : "ring", s); Emit("charted", default, default, s); Mark("charted" + S.systems.Count(x => x.explored));
            if (S.rng.Chance(0.16f / Mod("walk"))) { t.rest = 60; Say($"The ground gave way under them. Everybody lives, but {t.name} needs a few days in bed.", "warn", "ring"); }
            if (y.owner > 0) Meet(y.owner); if (!y.eventDone && S.pendingEvent == "") { y.eventDone = true; S.pendingEvent = sky[s].@event; S.pendingEventSys = s; Emit("find"); }
        }

        // ---------------------------------------------------------------- the old ones notice
        /// <summary>Something we did out there was seen. Friends of ours look away more often.</summary>
        void Heed(int gal, float v) { if (gal <= 0) return; if (v > 0) v *= Math.Max(0.2f, 2 - Mod("quiet")) * (ElderFriend(gal) ? 0.8f : 1); R.notice[gal] = M.Clamp(R.notice[gal] + v, 0, 100); }
        public string NoticeWord(int gal) { float v = R.notice[gal]; return v < 1 ? "Nobody has noticed us" : v < 30 ? "Something stirs" : v < 60 ? "They are watching" : v < 85 ? "They are losing patience" : "They are coming"; }
        void TickHeed(float dt)
        {
            if (R.strikeBy >= 0) { if (S.battle != null) return; R.strikeIn -= dt; if (R.strikeIn <= 0) Strike(); return; } if (R.last >= 0 && R.last < 1) return;
            for (int g = 1; g < R.notice.Count; g++)
            {
                int homes = 0; for (int s = 0; s < S.systems.Count; s++) if (sky[s].gal == g) foreach (var b in S.systems[s].bodies) if (b.colony != null && b.colony.faction == 0) homes++; if (homes > 0 && !R.shut) Heed(g, 0.014f * homes * dt); R.notice[g] = Math.Max(0, R.notice[g] - (R.shut ? 0.3f : 0.035f) * dt);
                float v = R.notice[g]; int f = ElderOf(g), h = R.heed[g]; if (!S.factions[f].alive || S.pendingEvent != "") continue; if (v < 15 && h > 0) R.heed[g] = Math.Min(h, 1);
                if (v >= 30 && h < 1) { R.heed[g] = 1; if (!S.factions[f].met) { S.factions[f].met = true; S.factions[f].nextAsk = (float)S.time + 300; S.systems[HomeOf(f)].visited = true; Mark("met" + f); Emit("contact", default, default, f); } Ask("watched", f); }
                else if (v >= 60 && h < 2) { R.heed[g] = 2; Ask(g == 1 ? "demand1" : "demand2", f); }
                else if (v >= 99) { if (S.chapter < 2) { R.notice[g] = 90; continue; } R.heed[g] = 1; Call(f, StrikeStrength); }
            }
        }
        public float StrikeStrength => (3000 + 0.5f * (float)S.time + 1500 * R.strikes + 0.3f * PlayerStrengthAt(0)) * Diff.raid;
        /// <summary>Somebody is on the way through the ring.</summary>
        void Call(int f, float size) { if (R.strikeBy >= 0) return; R.strikeBy = f; R.strikeIn = 60; R.strikeSize = size; Say($"The ring turns by itself. The {FDef(f).name} are coming through, and they are at Sol in one minute.", "alarm", "ring"); Emit("strike", default, default, f); }
        void Strike()
        {
            int f = R.strikeBy; R.strikeBy = -1; var x = NewFleet(f, 0, FDef(f).@short + " Wardens", "strike"); Grow(x, R.strikeSize * (R.shut ? 0.6f : 1), R.strikeSize > 6000); R.strikes++; Mark("strike" + R.strikes); if (x.ships.Count == 0) { DropFleet(x); return; }
            var mine = S.fleets.Where(q => q.sys == 0 && q.path.Count == 0 && q.faction == 0 && q.ships.Any(s => Stats(s.design).Warship)).ToList(); if (mine.Count > 0 || S.yard.platforms > 0) StartBattle(0, mine, new List<Fleet> { x }, false); else { StrikeWon(f); DropFleet(x); }
        }
        /// <summary>They held the sky over Earth for an hour. They are not here to rule us, only to take back what is theirs.</summary>
        void StrikeWon(int f)
        {
            float g = Me.glass * 0.5f, a = Me.amber * 0.5f; Me.glass -= g; Me.amber -= a; int gal = GalOf(f); if (gal > 0) { R.notice[gal] = 20; R.heed[gal] = 1; } R.shut = true; R.jammed = (float)S.time + 150; if (R.last >= 0 && R.last < 1) { R.last = -1; R.calls = 0; }
            Say($"The {FDef(f).name} stood over Earth for an hour. They took back {g:0} star glass and {a:0} living amber, and jammed the door behind them. On the ground nobody was hurt. That was the message.", "alarm", "ring"); Emit("alarm"); Mark("strikelost");
        }
        void StrikeLost(int f) { int gal = GalOf(f); if (gal > 0) { R.notice[gal] = Math.Min(R.notice[gal], 40); R.heed[gal] = 1; } if (Civil(f) && S.factions[f].alive && !S.factions[f].war) Feel(f, 6, "We stood our ground"); Mark("strikewon"); }

        // ---------------------------------------------------------------- everything that is built
        void TickRings(float dt)
        {
            if (R.signs.Count == 0 || S.tutorial && TutPhase?.id != "door") return; TickSigns();
            if (R.stage == 2) { R.work += dt * Pace / Db.rings.door.time; if (R.work >= 1 && S.pendingEvent == "") { R.stage = 3; R.work = 1; AddTeam(); Say("The door on the Moon is awake.", "goal", "ring"); Emit("door"); Mark("door"); S.pendingEvent = "door"; S.pendingEventSys = 0; } }
            if (R.great >= 0 && R.great < 1) { R.great += dt * Pace / Db.rings.great.time * Mod("yardSpeed"); if (R.great >= 1) { R.great = 1; routes.Clear(); Say("The Great Ring is open. Click it and choose a ship: it flies in, and comes out under another sun.", "goal", "greatring", 0); Emit("greatring"); Mark("great"); } }
            TickTeams(dt); if (!S.tutorial) TickHeed(dt); TickBloom(dt); if (R.last < 0 || R.last >= 1 || R.strikeBy >= 0 || S.battle != null) return;
            R.last += dt / Db.rings.last.time; if (R.calls < 2 && R.last > 0.25f + 0.4f * R.calls) { int g = ++R.calls, f = ElderOf(g); if (ElderFriend(g)) Say($"The {FDef(f).name} came to the edge of the light. They do not come closer. They watch, like people at a station.", "contact", "ring"); else Call(f, StrikeStrength * 1.3f); }
            if (R.last >= 1) { R.last = 1; S.chapter = 3; Finish("won", Db.rings.end); }
        }

        // ---------------------------------------------------------------- worlds that bloom
        public int Blooms => S.systems.Sum(s => s.bodies.Count(b => b.colony != null && b.colony.faction == 0 && b.colony.bloom >= 0)); public bool InBloom(int sys, int body) { var c = S.systems[sys].bodies[body].colony; return c != null && c.bloom >= 1; }
        /// <summary>What a world looks like now.</summary>
        public string WorldType(int sys, int body) => InBloom(sys, body) ? "bloom" : sky[sys].bodies[body].type;
        public Cost BloomCost => new Cost(Db.rings.bloom, 1 + 0.25f * Blooms);
        public string BloomProblem(int sys, int body) { var c = ColonyAt(sys, body); if (c == null) return "We have no base there"; string t = sky[sys].bodies[body].type; return !Has("worldshape") ? "Research Worldshaping first" : c.bloom >= 1 ? "It blooms" : c.bloom >= 0 ? "The first rain is falling" : t == "earth" || t == "ocean" ? "It is alive already" : t == "gas" ? "There is no ground" : Missing(BloomCost); }
        public string Bloom(int sys, int body) { string p = BloomProblem(sys, body); if (p != "") return p; Pay(BloomCost); ColonyAt(sys, body).bloom = 0; Say($"The first rain in a billion years falls on {sky[sys].bodies[body].name}.", "discovery", "system", sys); Emit("bloom", default, default, body); return ""; }
        void TickBloom(float dt) { for (int i = 0; i < S.systems.Count; i++) for (int j = 0; j < S.systems[i].bodies.Count; j++) { var c = S.systems[i].bodies[j].colony; if (c == null || c.faction != 0 || c.bloom < 0 || c.bloom >= 1) continue; c.bloom += dt * Pace / Db.rings.bloom.time; if (c.bloom < 1) continue; c.bloom = 1; Say($"{sky[i].bodies[j].name} is green. Children run outside without a suit, and nobody calls them back.", "goal", "system", i); Emit("bloomed", default, default, j); Mark("bloom" + S.systems.Sum(s => s.bodies.Count(b => b.colony != null && b.colony.bloom >= 1))); } }

        // ---------------------------------------------------------------- chapters
        /// <summary>The armada is beaten: the first story is told, and the second begins when the player closes the page.</summary>
        void EndChapter(string text) { if (Over || S.chapter > 1) return; S.chapter = 2; S.interlude = true; S.resultText = text; Mark("chapter2"); Say(text, "goal"); Emit("chapter"); }
        public void NextChapter() { S.interlude = false; }
        /// <summary>After the last page the game goes on for as long as somebody wants to play.</summary>
        public void PlayOn() { if (S.result != "won") return; S.result = ""; S.chapter = 3; }
        static readonly string[] Goals4 = { "wind", "mine", "quarry", "homes", "school", "tech1", "age2", "power", "lab", "army", "city", "parts", "level", "age3", "age4", "launch", "yard", "barge", "ship", "age5", "colony", "module", "field", "warp", "contact", "embassy", "orbital", "friend", "fleet", "stand" };
        /// <summary>0.6.0 brought the rings, two galaxies and a second chapter. A game that was won goes on there.</summary>
        void Migrate5()
        {
            MakeFar(); BuildSky(); SettleSky(); RefreshFleets(); if (S.version == 4) S.objective = S.objective >= Goals4.Length ? Db.objectives.FindIndex(o => o.id == "stand") + 1 : Math.Max(0, Db.objectives.FindIndex(o => o.id == Goals4[S.objective])); else if (S.objective >= Db.objectives.Count) S.objective = Db.objectives.FindIndex(o => o.id == "stand") + 1; if (S.result != "won") return; S.result = ""; S.chapter = 2; S.interlude = true;
        }
    }
}
