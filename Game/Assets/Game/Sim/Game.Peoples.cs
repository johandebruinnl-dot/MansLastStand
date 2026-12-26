using System;
using System.Collections.Generic;
using System.Linq;

namespace MLS.Sim
{
    /// <summary>Everybody else: what they think of us and why, treaties, embassies, requests, war and peace.</summary>
    public partial class Game
    {
        public FactionDef FDef(int f) => f < Db.factions.Count ? Db.factions[f] : S.civs[f - FirstCiv];
        public IEnumerable<FactionDef> Peoples => Db.factions.Concat(S.civs);
        public CultureDef CultureOf(int f) => Db.Culture(f < FirstCiv ? Db.factions[f].key : S.civs[f - FirstCiv].culture);
        /// <summary>1 behind us, 2 like us, 3 ahead of us, 4 far ahead.</summary>
        public int LevelOf(int f) => f >= FirstCiv ? S.civs[f - FirstCiv].level : f == 0 ? 2 : CultureOf(f).level;
        public static readonly string[] Ahead = { "", "Behind us", "Our equals", "Ahead of us", "Far ahead of us", "Beyond us" };
        public bool Alien(int f) => FDef(f).kind == "alien";
        /// <summary>Somebody one can be friends with: not the raiders and not the Sarrakh.</summary>
        public bool Civil(int f) => Alien(f) && f != 5 && f != 6;
        int LineLevel(string line) => S.techs.Count(t => Db.Tech(t).line == line);
        public int DiplomacyLevel => LineLevel("diplomacy"); public int SpyLevel => LineLevel("espionage");
        public int Embassies => S.factions.Count(x => x.embassy); public int MaxEmbassies => DiplomacyLevel; public int Allies => S.factions.Count(x => x.ally && x.alive); public int MaxAllies => 1 + DiplomacyLevel / 3;

        /// <summary>Every treaty and every secret is a voice in the dark, and the Sarrakh listen. 0.4 means that their armada is 40% larger.</summary>
        public float Noise => Math.Min(1.2f, Db.balance.noise * (S.factions.Count(x => x.alive && x.id > 2 && GalOf(x.id) == 0 && (x.trade || x.pact || x.ally)) + S.factions.Count(x => x.ally) + 1.5f * S.secrets.Count));

        /// <summary>Somebody thinks better, or worse, of us, and says why.</summary>
        public void Feel(int f, float d, string why = "")
        {
            var x = S.factions[f]; if (f <= 0 || !x.alive || d == 0) return; if (d < 0 && x.embassy) d *= 0.6f; x.attitude = M.Clamp(x.attitude + d, -100, 100);
            if (why != "") Note(f, d, why);
            if (d < 0) Anger(f);
        }
        /// <summary>One line in the list of reasons, newest first; the same reason again adds up.</summary>
        void Note(int f, float d, string why) { var x = S.factions[f]; string tail = "|" + why; float sum = d; int k = x.notes.FindIndex(n => n.EndsWith(tail)); if (k >= 0) { sum += float.Parse(x.notes[k].Split('|')[0], System.Globalization.CultureInfo.InvariantCulture); x.notes.RemoveAt(k); } x.notes.Insert(0, sum.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + tail); if (x.notes.Count > 6) x.notes.RemoveAt(6); }
        void Like(int f, float n, string why = "Trade at the Orbital City") => Feel(f, n, why);

        // ---------------------------------------------------------------- war and peace
        public bool AtWar(int f) { if (f <= 2) return false; if (f == 6) return true; return f == 5 ? S.factions[5].peaceUntil < S.time : S.factions[f].war; }
        public int Wars => S.civs.Count(c => S.factions[c.id].war) + (S.factions[3].war ? 1 : 0) + (S.factions[4].war ? 1 : 0);
        static float Limit(string temper) { switch (temper) { case "fierce": return -45; case "proud": return -55; case "greedy": return -60; case "shy": return -75; } return -80; }
        void Anger(int f)
        {
            var x = S.factions[f]; if (!Civil(f)) return;
            if (x.attitude < -15 && (x.trade || x.pact || x.ally || x.embassy)) { x.trade = x.pact = x.ally = x.embassy = false; Say($"The {FDef(f).@short} end every treaty with us and send our ambassador home.", "alarm", "diplomacy"); }
            if (x.war || !x.met || LevelOf(f) < 2 || x.attitude > Limit(CultureOf(f).temper) || Wars >= 2 || x.peaceUntil > S.time || S.tutorial) return; GoToWar(f, false);
        }
        void GoToWar(int f, bool ours)
        {
            var x = S.factions[f]; x.war = true; x.warSince = (float)S.time; x.warLost = 0; x.raidTimer = 150; x.trade = x.pact = x.ally = x.embassy = false; x.ask = null; float before = x.attitude; x.attitude = Math.Min(x.attitude, -60); if (before > -59) Note(f, -60 - before, ours ? "We declared war" : "They want our world");
            Say(ours ? $"We are at war with the {FDef(f).name}." : $"The {FDef(f).name} declare war on Earth!", "alarm", "diplomacy"); Emit("war", default, default, f); Mark("war" + f);
            int foe = f >= FirstCiv ? S.civs[f - FirstCiv].rival : -1; if (foe > 0 && S.factions[foe].met) Feel(foe, 10, "We fight the " + FDef(f).@short); if (ours) foreach (var d in Peoples) if (Civil(d.id) && d.id != f && d.id != foe && S.factions[d.id].met && CultureOf(d.id).temper != "fierce") Feel(d.id, -9, "We started a war");
        }
        void MakePeace(int f, float attitude) { var x = S.factions[f]; x.war = false; x.attitude = attitude; Withdraw(f); x.peaceUntil = (float)S.time + 480; foreach (var g in S.fleets.Where(g => g.faction == f && g.role == "raid").ToList()) SendHome(g); Say($"There is peace with the {FDef(f).name}.", "goal", "diplomacy"); Emit("treaty"); Mark("peace" + f); }
        public float PeaceCost(int f) => 250 * LevelOf(f) + (float)Math.Round(S.time * 0.05f / 10) * 10;

        // ---------------------------------------------------------------- what we can do
        int Below(int f, int want) => want + (LevelOf(f) > 4 ? 15 : 0) - (S.factions[f].embassy ? 10 : 0);
        string Liked(int f, int want) => S.factions[f].attitude < Below(f, want) ? $"They need to like us more ({Below(f, want)})" : "";
        public float GiftCost(int f) => 150 + 50 * S.factions[f].gifts; public float BribeCost => 400 + 150 * S.factions[5].gifts; public float EmbassyCost(int f) => Alien(f) ? 300 : 180; public float TeachCost(int f) => 250 * (S.factions[f].taught + 1); public float LearnCost(int f) => (float)Math.Round(250 * LevelOf(f) * (1 + 0.3f * S.secrets.Count) / 10) * 10;
        public string DiplomacyProblem(int f, string act)
        {
            var x = S.factions[f]; bool alien = Alien(f); if (!x.met) return "Unknown"; if (!x.alive) return "They are no more"; if (alien && !Has("xeno") && act != "war") return "Research Xenolinguistics to talk with them"; int level = LevelOf(f);
            if (x.war && act != "peace") return "We are at war";
            switch (act)
            {
                case "gift": return f == 6 ? "They do not want gifts. They want silence." : Me.credits < GiftCost(f) ? $"Need {GiftCost(f):0} credits" : x.attitude >= 100 ? "They already adore you" : "";
                case "embassy": return f == 5 || f == 6 ? "Nobody would come back alive" : x.embassy ? "Our people live there" : !Has("envoys") ? "Research Envoys first" : x.attitude < -30 ? "They do not let us in (-30)" : Embassies >= MaxEmbassies ? $"We have ambassadors for {MaxEmbassies}. Every step in Diplomacy gives one more" : Me.credits < EmbassyCost(f) ? $"Need {EmbassyCost(f):0} credits" : "";
                case "trade": return f == 5 || f == 6 || f == 1 ? "They do not trade" : x.trade ? "The route is open" : Liked(f, level == 1 ? 10 : 20);
                case "pact": return f == 5 || f == 6 ? "Impossible" : x.pact ? "Signed" : f == 3 ? "They only trade" : Liked(f, alien ? 35 : 25);
                case "ally": return !Civil(f) || level < 2 ? "Impossible" : x.ally ? "Allied" : Liked(f, 70) != "" ? Liked(f, 70) : Allies >= MaxAllies ? $"We can keep {MaxAllies} alliance{(MaxAllies == 1 ? "" : "s")}. More steps in Diplomacy allow more" : "";
                case "bribe": return f != 5 ? "Impossible" : x.peaceUntil > S.time ? "They keep the peace for now" : Me.credits < BribeCost ? $"Need {BribeCost:0} credits" : "";
                case "learn": return S.secrets.Contains(f) ? "We know it" : f == 5 || f == 6 || f == 1 ? "They would never tell. An agent might find out" : !x.pact && !(level == 1 && x.trade) && !(f == 3 && x.trade) ? "First we need a treaty with them" : Liked(f, 60) != "" ? Liked(f, 60) : Me.credits < LearnCost(f) ? $"Need {LearnCost(f):0} credits" : "";
                case "teach": return level != 1 ? "They do not need lessons" : x.attitude < 0 ? "They are afraid of us (0)" : Me.science < TeachCost(f) && S.researchProgress + Me.science < TeachCost(f) ? $"Need {TeachCost(f):0} science" : "";
                case "take": return level != 1 ? "They can defend themselves" : !S.fleets.Any(q => q.faction == 0 && q.path.Count == 0 && q.sys == HomeOf(f) && Strength(q) > 150) ? "This needs warships at " + SDef(HomeOf(f)).name : "";
                case "war": return f == 6 ? "We are at war already" : !Civil(f) || level < 2 ? "Impossible" : "";
                case "peace": return !x.war ? "There is peace" : S.time - x.warSince < 120 ? "It is too early to talk" : Me.credits < PeaceCost(f) ? $"Need {PeaceCost(f):0} credits" : "";
            }
            return "";
        }
        /// <summary>The friend of my enemy.</summary>
        void Jealous(int f, float d) { foreach (var c in S.civs) if (c.rival == f && S.factions[c.id].met && !S.factions[c.id].war) Feel(c.id, d, $"We are friends with the {FDef(f).@short}"); }
        public string Diplomacy(int f, string act)
        {
            string p = DiplomacyProblem(f, act); if (p != "") return p; var x = S.factions[f]; string n = FDef(f).name;
            switch (act)
            {
                case "gift": Me.credits -= GiftCost(f); x.gifts++; Feel(f, 13 * Mod("gift"), "Our gifts"); Mark("gift"); Say(n + " accepts the gift.", "contact", "diplomacy"); break;
                case "embassy": Me.credits -= EmbassyCost(f); x.embassy = true; Feel(f, 5, "Our embassy"); Mark("embassy" + f); Say("Our flag hangs over a door in the capital of the " + n + ".", "contact", "diplomacy"); break;
                case "trade": x.trade = true; Feel(f, 4, "Trade"); Mark("trade" + f); Say("A trade route with the " + n + " is open.", "contact", "diplomacy"); break;
                case "pact": x.pact = true; Feel(f, 6, "Our treaty"); Jealous(f, -6); Mark("pact" + f); Say(!Alien(f) ? "Peace with the " + n + "." : "Our scholars now work with the " + n + ".", "contact", "diplomacy"); break;
                case "ally": x.ally = true; Jealous(f, -12); Mark("ally" + f); Say("The " + n + " will stand with Earth when the armada comes.", "contact", "diplomacy"); Guard(f); break;
                case "bribe": Me.credits -= BribeCost; x.gifts++; x.peaceUntil = (float)S.time + 720; Say("The " + n + " count the coins twice and smile. Peace, for a while.", "contact", "diplomacy"); break;
                case "learn": Me.credits -= LearnCost(f); LearnSecret(f, "teach us"); break;
                case "teach": { float c = TeachCost(f); float own = Math.Min(Me.science, c); Me.science -= own; S.researchProgress = Math.Max(0, S.researchProgress - (c - own)); x.taught++; Feel(f, 16, "Our lessons"); if (x.taught < 3) Say($"The {n} learn fast. {3 - x.taught} more lesson{(x.taught == 2 ? "" : "s")} and they reach for the sky.", "contact", "diplomacy"); else { var c2 = S.civs[f - FirstCiv]; c2.level = 2; Feel(f, 25, "We gave them the stars"); x.ally = true; Arm(c2); foreach (var d in Peoples) if (Civil(d.id) && d.id != f && S.factions[d.id].met) Feel(d.id, 6, "We taught the " + FDef(f).@short); Say($"The first ship of the {n} leaves its world, with our flag painted next to theirs.", "goal", "diplomacy"); Mark("uplift"); Guard(f); } break; }
                case "take": { int h = HomeOf(f); S.systems[h].owner = 0; S.systems[h].explored = S.systems[h].visited = true; foreach (var b in S.systems[h].bodies) b.known = true; S.systems[h].bodies[0].colony = new Colony { faction = 0, level = 3, founded = (float)S.time }; x.alive = false; x.trade = x.pact = false; foreach (var d in Peoples) if (Civil(d.id) && d.id != f && S.factions[d.id].met && CultureOf(d.id).temper != "fierce") Feel(d.id, -22, "We took a world from the " + FDef(f).@short); Say($"Our soldiers stand in the streets of {SDef(h).bodies[0].name}. Nobody waves.", "alarm", "system", h); Emit("colony", default, default, h); break; }
                case "war": GoToWar(f, true); break;
                case "peace": Me.credits -= PeaceCost(f); MakePeace(f, -25); return "";
            }
            if (act != "war" && act != "take") Emit("treaty"); return "";
        }
        /// <summary>The one thing only they know becomes ours.</summary>
        void LearnSecret(int f, string how) { if (S.secrets.Contains(f)) return; S.secrets.Add(f); RefreshTech(); var s = CultureOf(f).secret; Say(how == "teach us" ? $"The {FDef(f).@short} teach us: {s.name}. {s.desc}" : $"We have it: {s.name}. {s.desc}", "discovery", "diplomacy"); Emit("secret", default, default, f); Mark("secret"); }

        void TreatyIncome(Cost flow, ref float science)
        {
            int n = ColonyCount(0); float k = Mod("trade"), more = 0; if (S.factions[3].trade) { flow.credits += (2 + 0.5f * n) * k; flow.exotics += (0.12f + 0.02f * n) * k; } if (S.factions[4].trade) flow.credits += (1 + 0.3f * n) * k; if (S.factions[2].trade) flow.credits += 1.5f * k;
            foreach (var c in S.civs) { var x = S.factions[c.id]; if (x.trade) { flow.credits += (0.5f + 0.5f * c.level + 0.1f * n) * k; foreach (var g in CultureOf(c.id).gives) if (g != "science" && g != "credits") { int i = Goods.Index(g); if (Found(i) || i < Goods.Ice) flow[i] += 14f / Value(i) * 0.01f * (1 + c.level) * k; } } if (x.pact) more += 0.02f + 0.015f * c.level; }
            if (S.factions[4].pact) more += 0.20f; if (S.factions[2].pact) more += 0.08f; science *= 1 + more;
        }

        // ---------------------------------------------------------------- first words
        public void Meet(int f)
        {
            var x = S.factions[f]; if (x.met) return; x.met = true; x.nextAsk = (float)S.time + S.rng.Range(90, 200); Say($"First contact: {FDef(f).name}. \"{FDef(f).greeting}\"", "contact", "diplomacy"); Emit("contact", default, default, f); Mark("met" + f); if (f >= 3) S.systems[HomeOf(f)].visited |= f != 6;
            if (Alien(f) && S.pendingEvent == "" && !S.tutorial) Ask(Civil(f) ? "hello" : "hello" + f, f);
        }
        void Ask(string talk, int f, string agent = "") { S.pendingEvent = talk; S.pendingWho = f; S.pendingAgent = agent; S.pendingEventSys = -1; Emit("find", default, default, f); }
        /// <summary>The words of an event with the names filled in.</summary>
        public string Words(string t)
        {
            t = Elsewhere(t.Replace("{agent}", S.pendingAgent)); if (S.pendingSign >= 0 && S.pendingSign < Db.rings.signs.Count) t = t.Replace("{sign}", Db.rings.signs[S.pendingSign].text).Replace("{signname}", Db.rings.signs[S.pendingSign].name).Replace("{count}", Signs.ToString()); if (S.pendingWho <= 0) return t; string who = FDef(S.pendingWho).@short; int i; while ((i = t.IndexOf("{who}", StringComparison.Ordinal)) >= 0) { string q = t.Substring(0, i).TrimEnd(); t = t.Substring(0, i) + (q == "" || q.EndsWith(".") || q.EndsWith("!") || q.EndsWith("?") ? "The " : "the ") + who + t.Substring(i + 5); }
            return t.Replace("{greeting}", FDef(S.pendingWho).greeting);
        }
        public string ChoiceProblem(EventChoice c) { float need = c.act == "gift" ? 120 : c.act == "pay" ? 300 : 0; for (int g = 0; g < Goods.Count; g++) if (c[g] < 0 && Me[g] < -c[g]) return $"Need {-c[g]:0} {Goods.Name[g]}"; return Me.credits < need ? $"Need {need:0} credits" : ""; }
        public void ChooseEvent(int index)
        {
            var e = Db.Event(S.pendingEvent); if (e == null) return; var c = e.choices[Math.Max(0, Math.Min(index, e.choices.Count - 1))]; if (ChoiceProblem(c) != "") c = e.choices.Last(q => ChoiceProblem(q) == ""); int who = S.pendingWho; string result = Words(c.result), agent = S.pendingAgent; Me.science += c.science; for (int g = 0; g < Goods.Count; g++) if (c[g] != 0) { if (c[g] > 0) Gain(g, c[g]); else Me[g] += c[g]; } S.threatShift -= c.threat; int gal = who > 0 ? GalOf(who) : S.pendingEventSys >= 0 ? Gal(S.pendingEventSys) : 0; if (c.notice != 0 && gal > 0) R.notice[gal] = M.Clamp(R.notice[gal] + c.notice, 0, 100); if (c.attitude != 0 && who > 0) Feel(who, c.attitude, "What we said at the door"); if (c.act == "break") R.broken = true; if (c.act == "rest") { R.shut = true; R.jammed = (float)S.time + 120; }
            if (c.attitudeAll != 0) foreach (var d in Peoples) if (Civil(d.id) && (S.factions[d.id].met || d.id < FirstCiv)) Feel(d.id, c.attitudeAll, c.attitudeAll > 0 ? "What they heard about us" : "What we did out there");
            for (int i = 0; i < c.reveal; i++) { var s = S.systems.Where(x => !x.visited && x.id != Maw && Gal(x.id) == 0).OrderBy(x => RouteTime(0, x.id)).FirstOrDefault(); if (s != null) s.visited = true; }
            S.pendingEvent = ""; S.pendingEventSys = -1; S.pendingWho = -1; S.pendingAgent = ""; S.pendingSign = -1; if (c.act != "" && who > 0) result = Act(c.act, who, agent, result); if (result != "") Say(result, "discovery", who > 0 ? "diplomacy" : "galaxy"); Emit("chosen");
        }
        string Act(string act, int f, string agent, string text)
        {
            string s = FDef(f).@short; var x = S.factions[f]; switch (act)
            {
                case "polite": case "strong": case "gift": { if (act == "gift") Me.credits -= 120; var h = Db.peoples.tempers[CultureOf(f).temper][act]; Feel(f, h.n, act == "polite" ? "Our first words" : act == "strong" ? "We showed our guns" : "A gift on the first day"); return h.text; }
                case "pay": Me.credits -= 300; Feel(f, -8, "We sent a spy"); FreeAgent(agent); return text;
                case "deny": Feel(f, -30, "We sent a spy"); S.agents.RemoveAll(a => a.name == agent); Mark("agentlost"); return text;
                case "swap": Feel(f, -14, "We sent a spy"); FreeAgent(agent); { var o = Peoples.Where(d => d.id != f && d.id > 0 && S.factions[d.id].met && d.id != 6).OrderByDescending(d => S.factions[d.id].insight).FirstOrDefault(); if (o != null) Feel(o.id, -10, "We sold what we knew about them"); } return text;
                case "home": Feel(f, 9, "We sent their spy home"); return text;
                case "ask": Me.science += 120 + ScienceRate * 40; x.insight = Math.Min(1, x.insight + 0.4f); Feel(f, -5, "We questioned their spy"); return text;
                case "show": Feel(f, -20, "We showed their spy on television"); foreach (var d in Peoples) if (Civil(d.id) && d.id != f && S.factions[d.id].met) Feel(d.id, 5, "The story about the spy"); return text;
                case "hands": MakePeace(f, -10); return text;
                case "bill": Me.credits += 350 * LevelOf(f); Me.metal += 500 * LevelOf(f); MakePeace(f, -35); return text;
                case "fight": x.warLost = 0; x.warSince = (float)S.time; return text;
            }
            return text;
        }

        /// <summary>Warlike peoples look at one thing only: how strong are we?</summary>
        void Look(int f)
        {
            var x = S.factions[f]; x.nextLook = (float)S.time + 75; float ours = S.fleets.Where(g => g.faction == 0).Sum(Strength), want = GuardStrength(f) * 0.8f; if (ours >= want) { if (x.attitude < 45) Feel(f, 5, "They respect our fleet"); } else if (x.attitude > -70) Feel(f, x.pact ? -1.5f : -4, "They think that we are weak");
        }

        // ---------------------------------------------------------------- requests
        void TickAsk(int f)
        {
            var x = S.factions[f]; float t = (float)S.time; if (x.ask != null)
            {
                if (x.ask.kind == "fleet" && PlayerStrengthAt(HomeOf(f)) >= x.ask.n) { Answer(f); return; } if (t < x.ask.until) return; string w = CultureOf(f).temper; x.ask = null; x.nextAsk = t + S.rng.Range(260, 420); Feel(f, w == "proud" || w == "fierce" ? -9 : -4, "We did not help"); Say($"The {FDef(f).@short} waited for our help. It did not come.", "warn", "diplomacy"); return;
            }
            if (x.nextAsk > t || x.attitude < -30 || x.war || t < 500 || Alien(f) && !Has("xeno") || S.factions.Count(q => q.ask != null) >= 2) return; if (!x.embassy && S.rng.Chance(0.4f)) { x.nextAsk = t + 90; return; }
            var c = CultureOf(f); string kind = f >= FirstCiv && LevelOf(f) == 2 && GalOf(f) == 0 && HasWarFleet() && S.rng.Chance(0.25f) ? "fleet" : "goods"; var a = new Request { kind = kind, since = t, until = t + 240 }; float worth = (120 + t * 0.11f) * S.rng.Range(0.8f, 1.3f);
            if (kind == "goods") { var need = c.needs.Where(g => g == "science" || Found(Goods.Index(g)) || Goods.Index(g) < Goods.Ice).ToList(); if (need.Count == 0) { x.nextAsk = t + 200; return; } string g1 = need[S.rng.Int(need.Count)]; if (g1 == "science") { a.kind = "science"; a.n = Tens(60 + ScienceRate * 25); } else { a.good = Goods.Index(g1); a.n = Tens(worth / Value(a.good)); } }
            else { a.n = Tens(200 + t * 0.12f); a.until = t + 420; }
            var words = Db.peoples.requests.Where(r => r.kind == a.kind).ToList(); a.text = words[S.rng.Int(words.Count)].text.Replace("{n}", a.n.ToString("0")).Replace("{good}", a.good >= 0 ? Goods.Name[a.good] : "").Replace("{place}", Alien(f) ? SDef(HomeOf(f)).name : ""); x.ask = a; Say($"The {FDef(f).@short}: {a.text}", "contact", "diplomacy"); Emit("ask", default, default, f);
        }
        static float Tens(float v) => v >= 50 ? (float)Math.Round(v / 10) * 10 : (float)Math.Max(5, Math.Round(v)); bool HasWarFleet() => S.fleets.Any(f => f.faction == 0 && FleetHasWarp(f) && Strength(f) > 150);
        public string AnswerProblem(int f) { var a = S.factions[f].ask; if (a == null) return "They ask for nothing"; if (a.kind == "fleet") return $"A fleet with a strength of {a.n:0} has to be at {SDef(HomeOf(f)).name}"; if (a.kind == "science") return Me.science + S.researchProgress < a.n ? $"Need {a.n:0} science" : ""; return Me[a.good] < a.n ? $"Need {a.n - Me[a.good]:0} {Goods.Name[a.good]} more" : ""; }
        public string Answer(int f)
        {
            var x = S.factions[f]; var a = x.ask; if (a == null) return AnswerProblem(f); if (a.kind != "fleet") { string p = AnswerProblem(f); if (p != "") return p; } if (a.kind == "goods") Me[a.good] -= a.n; else if (a.kind == "science") { float own = Math.Min(Me.science, a.n); Me.science -= own; S.researchProgress = Math.Max(0, S.researchProgress - (a.n - own)); }
            x.ask = null; x.nextAsk = (float)S.time + S.rng.Range(280, 460); Feel(f, (a.kind == "fleet" ? 26 : 15) * Mod("gift"), "We helped them"); Mark("helped"); string thanks = ""; var gives = CultureOf(f).gives.Where(g => g != "science").ToList(); if (gives.Count > 0 && (S.rng.Chance(0.5f) || a.kind == "fleet")) { int g = Goods.Index(gives[S.rng.Int(gives.Count)]); if (Found(g) || Alien(f)) { float n = Tens((60 + (float)S.time * 0.05f) * (a.kind == "fleet" ? 3 : 1) / Value(g)); Gain(g, n); thanks = $" (+{n:0} {Goods.Name[g]})"; } }
            Say($"The {FDef(f).@short} will not forget this.{thanks}", "goal", "diplomacy"); Emit("treaty"); return "";
        }

        // ---------------------------------------------------------------- the others live their lives
        float RaidStrength(int f, int waves) => (f == 6 ? 220 + 110 * waves : LevelOf(f) <= 2 ? 110 + 55 * waves : LevelOf(f) == 3 ? 200 + 90 * waves : 340 + 150 * waves) * Diff.raid;
        void Raid(int f)
        {
            if (GalOf(f) > 0) { if (!DoorAwake) return; S.factions[f].waves++; Call(f, RaidStrength(f, S.factions[f].waves) * 2); return; } var d = FDef(f); var x = S.factions[f]; var targets = S.systems.Where(s => s.bodies.Any(b => b.colony != null && b.colony.faction == 0)).OrderBy(s => RouteTime(HomeOf(f), s.id, f) + S.rng.Range(0, 50)).ToList(); if (targets.Count == 0) return; x.waves++;
            var raid = NewFleet(f, HomeOf(f), d.@short + " Raiders", "raid"); Grow(raid, RaidStrength(f, x.waves)); raid.path = Route(raid.sys, targets[0].id); if (raid.path.Count == 0) { DropFleet(raid); return; } Say($"{d.name} raiders are on their way to {SDef(targets[0].id).name}.", "warn", "galaxy", targets[0].id); Emit("warnAttack");
        }
        void TickAliens(float dt)
        {
            if (S.tutorial) return; float t = (float)S.time, charm = Mod("charm") - 1; TickAsk(2);
            if (tick % 50 == 0) foreach (var u in S.units.ToList()) if (u.faction > 2 && u.order == Order.Idle && u.auto == 0) Send(u, Order.AttackMove, S.buildings.FirstOrDefault(b => b.faction == 0)?.pos ?? Map.Bases[0], 0);
            foreach (var d in Peoples.ToList())
            {
                if (d.kind != "alien") { var r = S.factions[d.id]; if (r.embassy && r.attitude < 80) r.attitude += 0.02f * dt; continue; } var x = S.factions[d.id]; if (!x.alive) continue; bool war = AtWar(d.id);
                if (!war && Civil(d.id)) { if (x.met && charm > 0 && x.attitude < 60) x.attitude += 0.012f * charm * dt; float up = (x.trade ? 0.02f : 0) + (x.pact ? 0.015f : 0) + (x.embassy ? 0.015f : 0); if (up > 0 && x.attitude < 90) x.attitude += up * dt; else if (d.id >= FirstCiv) x.attitude += Math.Sign(CultureOf(d.id).start - x.attitude) * 0.004f * dt; if (x.met) TickAsk(d.id); if (x.met && t >= x.nextLook && LevelOf(d.id) > 1 && CultureOf(d.id).temper == "fierce") Look(d.id); }
                if (tick % 600 == 0 && LevelOf(d.id) > 1) { var g = S.fleets.FirstOrDefault(f => f.faction == d.id && f.role == "garrison"); if (g != null) { foreach (var s in g.ships) s.hp = Math.Min(1, s.hp + 0.4f); Grow(g, GuardStrength(d.id)); } }
                x.insight = Math.Max(0, x.insight - 0.0006f * dt); if (!war) continue; bool active = d.id == 5 ? Has("warp") || t > 1900 : d.id == 6 ? S.signal && t > 2300 : true; if (!active) continue; x.raidTimer -= dt; if (d.id >= FirstCiv || d.id == 3 || d.id == 4) if (x.warLost >= 2 && S.pendingEvent == "" && S.battle == null) { x.warLost = 0; Ask("peace", d.id); continue; } if (x.raidTimer > 0) continue;
                x.raidTimer = (d.id == 5 ? 260 : 330) * S.rng.Range(0.85f, 1.25f); if (ColonyCount(0) > 0 || d.id > 6) Raid(d.id);
            }
        }
    }
}
