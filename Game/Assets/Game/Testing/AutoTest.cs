using System;
using System.Collections;
using System.IO;
using System.Linq;
using MLS.Sim;
using UnityEngine;

namespace MLS
{
    /// <summary>Started with -shots or -autotest: the game plays itself, takes pictures and counts errors.</summary>
    public static class AutoTest
    {
        static int errors; public static bool Keep; public static bool Running { get { foreach (var a in Environment.GetCommandLineArgs()) if (a == "-shots" || a == "-autotest" || a == "-uitest") return true; return false; } } static string dir; static Main M; static StreamWriter log; static int n;
        public static string Arg(string k, string def = null) { var a = Environment.GetCommandLineArgs(); for (int i = 0; i < a.Length; i++) if (a[i] == k) return i + 1 < a.Length && !a[i + 1].StartsWith("-") ? a[i + 1] : ""; return def; }
        public static void Begin(Main m)
        {
            string shots = Arg("-shots"), auto = Arg("-autotest"), ui = Arg("-uitest"); if (shots == null && auto == null && ui == null) return; M = m; dir = Path.GetFullPath(shots ?? auto ?? ui); Directory.CreateDirectory(dir); log = new StreamWriter(Path.Combine(dir, "log.txt")) { AutoFlush = true }; Application.logMessageReceived += (c, s, t) => { if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { errors++; if (errors < 40) log.WriteLine($"ERROR {c}\n{s}"); } else if (t == LogType.Warning) log.WriteLine("warning " + c); }; In.Off = true; QualitySettings.vSyncCount = 0; Application.runInBackground = true; m.EdgeScroll = false; AudioListener.volume = 0; m.StartCoroutine(Guard(shots != null ? Shots() : auto != null ? Play() : (Arg("-tutorial") != null ? (Func<Main, Action<string>, Func<string, IEnumerator>, IEnumerator>)UiTest.Tutorial : UiTest.Run)(m, s => log.WriteLine(s), s => Shot(s, 0.15f))));
        }
        static IEnumerator Guard(IEnumerator e) { while (true) { object c; try { if (!e.MoveNext()) break; c = e.Current; } catch (Exception x) { Debug.LogException(x); break; } yield return c; } log.WriteLine($"END errors {errors}"); log.Flush(); yield return null; Application.Quit(errors == 0 && UiTest.Failed == 0 ? 0 : 1); }
        static IEnumerator Wait(float s) { float t = Time.unscaledTime; while (Time.unscaledTime - t < s) yield return null; }
        static IEnumerator Shot(string name, float settle = 0.6f) { if (M.G != null && !Keep) while (M.G.S.pendingEvent != "") M.G.ChooseEvent(0); yield return Wait(settle); string p = Path.Combine(dir, $"{++n:00}-{name}.png"); ScreenCapture.CaptureScreenshot(p); yield return null; yield return null; log.WriteLine($"shot {name}  {1 / Mathf.Max(0.0001f, Time.smoothDeltaTime):0} fps"); }
        static void Forward(Game g, Bot b, float until, bool battles = true) { int k = 0; b.resolveBattles = battles; while (g.S.time < until && !g.Over && k++ < 90000) { b.Update(); if (g.S.battle != null && !battles) return; g.Advance(0.1f); } g.Events.Clear(); }

        /// <summary>Fixed scenes, to look at the pictures.</summary>
        static IEnumerator Shots()
        {
            string only = Arg("-only", ""); bool On(string k) => only == "" || only.Split(',').Contains(k); float t1 = float.Parse(Arg("-t", "1500")); Shader.WarmupAllShaders(); if (On("menu")) yield return Shot("menu", 1.5f); var g = Game.New(M.Db, "Normal", 5); var b = new Bot(g, 5, 5);
            if (only == "film") { M.PlayIntro(null); while (M.Film == null || M.Busy) yield return null; var film = M.Film; float a = float.Parse(Arg("-a", "0")), z = float.Parse(Arg("-z", "200")); film.Seek(a); foreach (var s in film.film.shots) foreach (float k in new[] { 0.18f, 0.55f, 0.9f }) { float at = s.at + s.len * k; if (at < a || at > z) continue; while (M.Film != null && film.T < at) yield return null; yield return Shot($"{at:000}-{s.id}", 0); } while (z > film.film.length && M.View == "intro") yield return null; if (z > film.film.length && M.View != "menu") Debug.LogError("The film did not end in the menu"); yield break; }
            if (On("start")) { yield return M.Open(() => g, "test"); yield return Shot("start", 1.5f); } Forward(g, b, 420); if (On("early")) { yield return M.Open(() => g, "test"); M.Earth.rig.wantDist = 95; yield return Shot("early", 2); }
            if (only.Contains("intro")) { M.PlayIntro(null); while (M.Film == null || M.Busy) yield return null; var film = M.Film; foreach (var s in film.film.shots) if (only == "intro" || only.Contains("intro-" + s.id)) foreach (float at in new[] { 0.30f, 0.80f }) { film.Seek(s.at + s.len * at - 0.7f); yield return Shot("intro-" + s.id, 0.7f); } film.Seek(film.film.length - 0.2f); yield return Wait(1.2f); if (M.View != "menu") Debug.LogError("The film did not end in the menu"); yield break; }
            Forward(g, b, t1); yield return M.Open(() => g, "test"); var hq = g.S.buildings.First(x => x.type == "hq" && x.faction == 0);
            if (On("base")) { M.Earth.rig.wantDist = 135; yield return Shot("base", 2.5f); M.CamLock = true; M.CamPitch = 24; M.Earth.Test_Look(hq.pos + new V2(6, 10), 200, 24, 62); yield return Shot("base-low", 1.5f); M.Earth.Test_Look(hq.pos, 20, 30, 40); yield return Shot("hq-close"); M.CamLock = false; M.NoFog = true; M.Earth.Test_Look(new V2(-40, 0), 40, 55, 260); yield return Shot("land", 2.5f); M.CamLock = true; M.CamPitch = 16; M.Earth.Test_Look(new V2(-190, 150), 330, 16, 90); yield return Shot("lake", 1); M.CamLock = false; M.NoFog = false; }
            if (On("panels")) { M.Earth.Focus(hq.pos, 100); var w = g.S.buildings.FirstOrDefault(x => x.type == "works" && x.faction == 0); if (w != null) M.Earth.SelB = w.id; yield return Shot("works-selected", 1.2f); M.Go("research"); yield return Shot("research"); M.Hud.ClosePanel(); foreach (var f in g.S.factions) f.met = true; M.Go("diplomacy"); yield return Shot("diplomacy"); M.Hud.ClosePanel(); if (g.HasExchange) { M.Go("market"); yield return Shot("market"); M.Hud.ClosePanel(); } M.Hud.PauseMenu(true); yield return Shot("pause"); M.Hud.PauseMenu(false); }
            if (On("war")) { var foe = WorldMap.Bases[0] + new V2(52, 40); g.Test_Skirmish(foe, 9, 9); M.CamLock = true; M.CamPitch = 30; M.Earth.Test_Look(foe, 30, 30, 70); yield return Wait(2.2f); for (int i = 0; i < 3; i++) yield return Shot("war" + i, 1.1f); M.CamLock = false; }
            if (On("system")) { M.GoSystem(0); yield return Shot("earth-orbit", 2); M.System_.rig.wantDist = 34; M.System_.rig.wantYaw += 40; yield return Shot("orbit-close", 1.5f); M.Hud.ShowYard(); yield return Shot("yard", 0.6f); foreach (int i in new[] { 4, 5, 7 }) { M.System_.FocusBody(i); yield return Shot("planet" + i, 1.6f); } M.System_.rig.wantDist = 620; M.System_.rig.wantPitch = 38; yield return Shot("system", 1.6f); }
            if (On("galaxy")) { foreach (var s in g.S.systems) if (s.id < 9) { s.visited = true; } M.Go("galaxy"); yield return Shot("galaxy", 1.6f); foreach (int i in new[] { 5, 6, 13 }) { g.S.systems[i].visited = true; M.GoSystem(i); yield return Shot("alien-system" + i, 1.5f); } }
            if (On("design")) { foreach (var t in M.Db.techs) if (!g.S.techs.Contains(t.id)) g.S.techs.Add(t.id); var g2 = Game.Load(M.Db, g.Save()); yield return M.Open(() => g2, "test"); g = g2; M.Go("design"); foreach (var h in new[] { "corvette", "cruiser", "battleship" }) { M.Design.SetHull(h); M.Design.Parts = g.AutoFit(h, "war"); yield return Shot("design-" + h, 1.0f); } }
            if (On("battle")) { g.Test_Battle(); M.StartBattle(); M.Battle.Speed = 1; yield return Shot("battle0", 1.0f); yield return Wait(7); M.Battle.rig.wantDist = 380; for (int i = 1; i < 6; i++) yield return Shot("battle" + i, 2.6f); M.Battle.rig.wantDist = 170; yield return Shot("battle-close", 2.5f); M.EndBattle(true); yield return Shot("after-battle", 1); }
            if (On("last")) { g.Test_Landing(); M.Go("earth"); var c = g.S.units.First(u => u.faction == 6).pos; M.CamLock = true; M.CamPitch = 26; M.Earth.Test_Look(c, 40, 26, 70); yield return Shot("landing", 1.5f); yield return Shot("landing2", 2f); M.CamLock = false; }
        }

        /// <summary>One whole game by the scripted player, at high speed, looking around all the time.</summary>
        static IEnumerator Play()
        {
            float rate = float.Parse(Arg("-rate", "24")), max = float.Parse(Arg("-minutes", "80")) * 60; string diff = Arg("-difficulty", "Normal"); int seed = int.Parse(Arg("-seed", "7")); Game g = Game.New(M.Db, diff, seed); yield return M.Open(() => g, "test"); M.AutoPlay = true; M.WatchBattles = true; M.TestRate = rate / 4; M.SetSpeed(3); M.Bot = new Bot(g, 5, seed) { resolveBattles = false }; string[] v = { "earth", "system", "earth", "galaxy", "design" }; int k = 0; float next = 0, saved = 0; int battles = 0; float worst = 0; float t0 = Time.unscaledTime;
            while (!g.Over && g.S.time < max && Time.unscaledTime - t0 < 1500) { worst = Mathf.Max(worst, Time.unscaledDeltaTime); if (M.Battle != null) { M.Battle.Speed = 4; if (M.Battle.sim.Time > 40) { if (battles++ % 3 == 0) yield return Shot("battle", 0.1f); M.EndBattle(true); } yield return null; continue; } if (Time.unscaledTime > next) { next = Time.unscaledTime + 5; M.Go(v[k++ % v.Length]); if (k % 6 == 0) yield return Shot($"t{(int)g.S.time}", 0.7f); if (M.View == "design") { yield return Wait(0.5f); M.Go("earth"); } } if (g.S.time - saved > 900) { saved = (float)g.S.time; string a = g.Save(); var h = Game.Load(M.Db, a); if (h.Save() != a) { Debug.LogError("A save does not come back the same"); } } yield return null; }
            log.WriteLine($"RESULT {g.S.result} at {Ui.Clock(g.S.time)}; tech {g.S.techs.Count}; ships {g.S.shipsBuilt}; lost {g.S.shipsLost}; battles won {g.S.battlesWon}; colonies {g.ColonyCount(0)}; landing {g.S.landing}; objective {g.S.objective}; longest frame {worst * 1000:0} ms; real time {Time.unscaledTime - t0:0} s"); M.AutoPlay = false; yield return Shot("end", 1.2f);
        }
    }
}
