using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MLS.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace MLS
{
    /// <summary>Ties the rules, the views, the interface and the sound together.</summary>
    public partial class Main : MonoBehaviour
    {
        public static Main I; public Database Db; public Game G; public Fx Fx; public Sfx Sfx; public Hud Hud; public EarthView Earth; public SystemView System_; public GalaxyView Galaxy; public DesignView Design; public BaseView Base, Gate; public TownView Town; public BattleView Battle; MenuView menu; public IntroView Film; /// <summary>The camera belongs to the film; nobody can give orders.</summary>
        public bool Cinema;
        public string View = "menu"; public bool UserPause, NoFog, CamLock, EdgeScroll = true, AutoPlay; public float CamPitch = 45; public int Speed = 1; public Bot Bot; float autosave; bool busy; public bool Busy => busy; public Transform World;
        public bool Paused => Cinema ? false : UserPause || G == null || G.Halted || Hud.Blocking || Hud.Open == "research" || Hud.Open == "ages" || Hud.Open == "diplomacy" || Hud.Open == "spies" || View == "design" || busy;
        static readonly float[] Speeds = { 0, 1, 2, 4 };

        IEnumerator Start()
        {
            I = this; Application.targetFrameRate = -1; QualitySettings.vSyncCount = 1; Db = Database.Load(n => Resources.Load<TextAsset>("Data/" + n).text); World = new GameObject("World").transform; World.SetParent(transform); Look.Init(transform); ModelLib.Primitives(); Fx = new Fx(transform); Sfx = new Sfx(transform); Hud = new Hud(this); Hud.Loading("Loading"); Hud.Scale(Mathf.Lerp(0.8f, 1.2f, PlayerPrefs.GetFloat("ui", 0.5f))); EdgeScroll = PlayerPrefs.GetInt("edge", 1) == 1; Quality(PlayerPrefs.GetInt("quality", 2)); if (!AutoTest.Running) { bool full = PlayerPrefs.GetInt("full", 1) == 1; if (full != Screen.fullScreen) Full(full); } yield return null; yield return null; Thumbs.Make(transform, Db); menu = new MenuView(Fx, World); menu.Enter(); Hud.MainMenu(); Hud.Show("menu"); Sfx.Music("menu"); Hud.Loading(""); AutoTest.Begin(this);
        }
        public void Quality(int q) { var a = UniversalRenderPipeline.asset; if (a == null) return; a.renderScale = q == 0 ? 0.72f : 1; a.msaaSampleCount = q == 0 ? 1 : q == 1 ? 2 : 4; a.shadowCascadeCount = q == 0 ? 2 : 4; } public void Full(bool on) { if (on) Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow); else Screen.SetResolution(1600, 900, FullScreenMode.Windowed); }

        // ---------------------------------------------------------------- games
        /// <summary>The world of the next new game: another one every time, sometimes Earth.</summary>
        public Cradle Next { get; private set; } public Homeland FilmOn { get; private set; }
        public void Roll(bool earth = false) { Next = new Cradle(Db, UnityEngine.Random.Range(1, 999999), earth); }
        public void NewGame(string difficulty)
        {
            if (busy) return; if (Next == null) Roll(); var on = Next; Next = null; bool learn = difficulty == "Tutorial"; void Begin() => StartCoroutine(Open(() => { on.Wait(); return learn ? Game.NewTutorial(Db, on.seed, on.earth) : Game.New(Db, difficulty, on.seed, on.earth); }, "Building the world")); on.Wait(); FilmOn = on.home; bool seen = AutoTest.Running || PlayerPrefs.GetInt("intro", 0) == 1; if (learn || !seen) PlayIntro(Begin); else Begin();
        }
        public void Test_Film(int seed) { FilmOn = Game.HomeOf(Db, seed, false); PlayIntro(() => ToMenu()); }
        Action afterFilm; public void PlayIntro(Action then) { if (busy || Film != null) return; afterFilm = then; StartCoroutine(OpenFilm()); }
        IEnumerator OpenFilm()
        {
            busy = true; Hud.Loading(" "); yield return null; yield return null; Drop(); menu.Leave(); if (afterFilm == null) FilmOn = null; View = "intro"; Cinema = true; NoFog = true; try { Film = new IntroView(Db, Fx, World, FilmOn); Label.Here = FilmOn; } catch (Exception e) { Debug.LogException(e); } Sfx.Ambient(""); if (Film == null) { busy = false; Hud.Loading(""); EndIntro(); yield break; } Hud.IntroOpen(); Film.Tick(0, 0.02f); yield return null; yield return null; Hud.Loading(""); Cursor.visible = false; Sfx.Music(Film.film.music); busy = false;
        }
        void EndIntro()
        {
            Film?.Destroy(); Film = null; Cinema = false; NoFog = false; Cursor.visible = true; Hud.IntroClose(); View = ""; if (!AutoTest.Running) { PlayerPrefs.SetInt("intro", 1); PlayerPrefs.Save(); } var a = afterFilm; afterFilm = null; Sfx.Music(""); if (a != null) a(); else ToMenu();
        }
        void TickFilm(float dt)
        {
            Film.Tick(Time.unscaledDeltaTime, dt); Fx.Draw(dt); Hud.IntroTick(Film); bool skip = Film.T > 0.8f && (In.Key(Key.Space) || In.Key(Key.Escape) || In.Key(Key.Enter) || In.Down(0)); if (Film.Done || skip) EndIntro();
        }
        public void LoadGame(string save) => StartCoroutine(Open(() => Game.Load(Db, File.ReadAllText(PathOf(save))), "Loading " + save));
        public IEnumerator Open(Func<Game> make, string text)
        {
            busy = true; Hud.Loading(text); yield return null; yield return null; Drop(); Game g = null; try { g = make(); } catch (Exception e) { Debug.LogException(e); } if (g == null) { Hud.Loading(""); busy = false; ToMenu(); Hud.Toast("This save can not be read"); yield break; }
            G = g; Label.Here = g.Home; if (menu != null) menu.Leave(); Earth = new EarthView(G, Fx, World); System_ = new SystemView(G, Fx, World); Galaxy = new GalaxyView(G, Fx, World); Design = new DesignView(G, Fx, World); Base = new BaseView(G, Fx, World); Gate = new BaseView(G, Fx, World, true); Hud.ResetPanels(); View = ""; Speed = 1; UserPause = false; autosave = 0; Go("earth"); yield return null; G.Events.Clear(); Hud.Loading(""); busy = false;
        }
        void Drop() { Battle?.Destroy(); Battle = null; Earth?.Destroy(); System_?.Destroy(); Galaxy?.Destroy(); Design?.Destroy(); Base?.Destroy(); Base = null; Gate?.Destroy(); Gate = null; Town?.Destroy(); Town = null; Earth = null; System_ = null; Galaxy = null; Design = null; G = null; Fx.Clear(); }
        public void ToMenu() { Drop(); Label.Here = null; Next = null; Hud.ResetPanels(); View = "menu"; menu.Enter(); Hud.MainMenu(); Hud.Show("menu"); Sfx.Music("menu"); Sfx.Ambient(""); }
        static string Dir { get { string d = Path.Combine(Application.persistentDataPath, AutoTest.Running ? "saves-test" + AutoTest.Arg("-saves", "") : "saves"); Directory.CreateDirectory(d); return d; } } static string PathOf(string n) => Path.Combine(Dir, n + ".json");
        public void Save(string name) { if (G == null || G.S.battle != null) return; string p = PathOf(name); File.WriteAllText(p + ".tmp", G.Save()); if (File.Exists(p)) File.Delete(p); File.Move(p + ".tmp", p); File.WriteAllText(Path.Combine(Dir, name + ".txt"), $"{(G.S.tutorial ? "Tutorial" : G.S.difficulty)}, {Ui.Clock(G.S.time)}, {G.Age.name} Age, on {G.Home.world}"); }
        public List<string> Saves() => new DirectoryInfo(Dir).GetFiles("*.json").OrderByDescending(f => f.LastWriteTime).Select(f => Path.GetFileNameWithoutExtension(f.Name)).ToList(); public string SaveInfo(string n) { string p = Path.Combine(Dir, n + ".txt"); return File.Exists(p) ? File.ReadAllText(p) : ""; } public void DeleteSave(string n) { File.Delete(PathOf(n)); File.Delete(Path.Combine(Dir, n + ".txt")); }

        // ---------------------------------------------------------------- places
        public void Go(string v)
        {
            if (G == null || Battle != null && v != "battle") return; if (v == "research" || v == "diplomacy" || v == "spies" || v == "market" || v == "ages" || v == "ships") { if (v == "market" && !G.HasExchange) { Hud.Say("Build a Trade Exchange first"); return; } Hud.OpenPanel(v); return; } if (v == "ring" && !Hud.RingKnown) { Hud.Say("Nobody has found anything like that yet"); return; } if (v == View) { Hud.ClosePanel(); if (v == "ring" && Gate.Sys != 0) GoGate(0); return; } switch (View) { case "earth": Earth.Leave(); break; case "system": System_.Leave(); break; case "galaxy": Galaxy.Leave(); break; case "design": Design.Leave(); break; case "base": Base.Leave(); break; case "ring": Gate.Leave(); break; case "town": Town.Leave(); break; } Fx.Clear();
            if (v == "base" && Base.C == null) v = "system"; if (v == "system" && System_.Sys < 0) System_.Enter(0); View = v; switch (v) { case "earth": Earth.Enter(); break; case "system": System_.Enter(System_.Sys); break; case "galaxy": Galaxy.Enter(); break; case "design": Design.Enter(); break; case "battle": Battle.Enter(); break; case "base": Base.Enter(Base.Sys, Base.Body); break; case "ring": Gate.Enter(0, G.DoorBody(0)); break; case "town": Town.Enter(G.CultureOf(TownOf).id); break; } Hud.Show(v); Sfx.Ambient(v == "earth" ? "earth" : "space"); Music();
        }
        public void GoSystem(int s) { if (Battle != null) return; System_.Enter(s); if (s != 0) Hud.HideYard(); if (View == "system") { Fx.Clear(); Hud.Show("system"); Music(); } else Go("system"); }
        /// <summary>To the ring for ships, with the list of where it leads and who can go.</summary>
        public void GoRing() { if (Battle != null || !G.GreatRing) return; GoSystem(0); Hud.ShowRing(); }
        /// <summary>The fleet we looked at has flown into a ring. We come out of the other one with it.</summary>
        void Along() { var f = G.FleetById(System_.Follow); System_.Follow = 0; if (f == null || f.path.Count == 0 || Hud.Open != "" || Hud.Blocking) return; GoSystem(f.path[0]); System_.FocusFleet(f.id); Hud.Flash(new Color(0.55f, 0.85f, 1, 0.9f)); }
        /// <summary>In front of the door on the Moon (0), or on the other side of it.</summary>
        public void GoGate(int sys) { if (Battle != null) return; if (View != "ring") Go("ring"); if (View != "ring" || Gate.Sys == sys) return; Fx.Clear(); Gate.Enter(sys, G.DoorBody(sys)); Hud.Show("ring"); Hud.Flash(new Color(0.55f, 0.85f, 1, 0.9f)); Sfx.Ui("step"); Music(); }
        /// <summary>Down to one of our bases on another world.</summary>
        public void GoBase(int sys, int body) { if (Battle != null || G.ColonyAt(sys, body) == null) return; Hud.ClosePanel(); Base.Enter(sys, body); if (View == "base") Hud.Show("base"); else Go("base"); }
        /// <summary>A walk through the city of another people.</summary>
        public void GoTown(int f)
        {
            if (Battle != null || G == null) return; string p = G.VisitProblem(f); if (p != "") { Hud.Say(p); return; } G.Visit(f); Hud.ClosePanel(); if (Town == null) Town = new TownView(Fx, World); TownOf = f; if (View != "town") { townBack = View; Go("town"); return; } Fx.Clear(); Town.Enter(G.CultureOf(f).id); Hud.Show("town");
        }
        public int TownOf { get; private set; } string townBack = "system"; public bool Gallery => View == "town" && G == null;
        /// <summary>The book of all peoples, from the main menu.</summary>
        public void OpenGallery(string race = null)
        {
            if (busy || G != null) return; if (Town == null) Town = new TownView(Fx, World); if (race == null) race = Town.Race != "" ? Town.Race : Hud.Book.First().id; bool here = View == "town"; if (!here) { menu.Leave(); View = "town"; } Fx.Clear(); Town.Enter(race, here ? Town.Mode : "city"); if (!here) { Hud.Show("town"); Sfx.Music("beyond"); }
        }
        public void LeaveTown() { if (Gallery) { Fx.Clear(); ToMenu(); } else if (View == "town") Go(townBack); }
        public void Music() { if (G == null) return; bool war = G.S.armadaLaunched && G.S.factions[6].alive && !G.Over && G.S.chapter < 2 || G.R.last >= 0 && G.R.last < 1 || G.R.strikeBy >= 0, far = View == "ring" && G.DoorAwake || View == "system" && G.Gal(System_.Sys) > 0 || View == "base" && G.Gal(Base.Sys) > 0 || View == "galaxy" && Galaxy.Gal > 0 || View == "town"; Sfx.Music(View == "battle" ? "battle" : war ? "laststand" : far ? "beyond" : View == "earth" ? "earth" : "space"); }
        public void SetSpeed(int s) { if (s == 0) UserPause = !UserPause; else { UserPause = false; Speed = s; } }
        public void StartBattle() { if (G.S.battle == null || Battle != null) return; Hud.ClosePanel(); Battle = new BattleView(G, Fx, World); Go("battle"); }
        /// <summary>finish: resolve what is left at once.</summary>
        public void EndBattle(bool finish) { if (Battle == null) return; int sys = Battle.sys; if (finish) { int guard = 0; while (!Battle.sim.Finished && guard++ < 9000) Battle.sim.Step(0.1f); } var sim = Battle.sim; G.CloseBattle(sim); Battle.Destroy(); Battle = null; Fx.Clear(); View = ""; if (sys == 0 && !G.S.landing) { Go("system"); GoSystem(0); } else Go(sys == 0 ? "earth" : "galaxy"); if (!AutoPlay) Hud.Result(sim); }

        void Update()
        {
            if (Hud == null || menu == null) return; float dt = Mathf.Min(Time.deltaTime, 0.1f); Sfx.Tick(); if (View == "menu") { menu.Tick(dt); Fx.Draw(dt); Hud.Tick(dt); return; } if (View == "intro" && Film != null && !busy) { Hud.Tick(dt); TickFilm(dt); return; } if (View == "town" && G == null && !busy) { if (In.Key(Key.Escape)) { LeaveTown(); return; } if (In.Key(Key.DownArrow)) Hud.Leaf(1); if (In.Key(Key.UpArrow)) Hud.Leaf(-1); Town.Tick(dt); Fx.Draw(dt); Hud.Tick(dt); return; } if (G == null || busy) { Hud.Tick(dt); return; }
            Keys(); if (G == null) return; bool run = !Paused; float gdt = run ? dt * Speeds[Speed] * TestRate : 0; if (run) { if (Bot != null) for (float left = gdt; left > 0; left -= 0.5f) { Bot.Update(); G.Advance(Mathf.Min(0.5f, left)); if (G.Halted) break; } else G.Advance(gdt); } if (G.S.tutorial) { Hud.Watch(); G.TickTutorial(dt); } foreach (var e in G.Events) Happen(e); G.Events.Clear(); if (G.S.battle != null && AutoPlay && Battle == null) { if (WatchBattles) StartBattle(); else G.AutoResolve(); } if (G.S.pendingEvent != "" && AutoPlay) G.ChooseEvent(0); if (G.S.interlude && AutoPlay) G.NextChapter();
            float vdt = run || View == "design" ? dt * Mathf.Min(Speeds[Speed], 2) : 0; if (Earth != null) Earth.Tick(View == "earth" ? vdt : 0, View == "earth"); switch (View) { case "system": System_.Tick(vdt); if (System_.Follow != 0) Along(); break; case "galaxy": Galaxy.Tick(vdt); break; case "design": Design.Tick(dt); break; case "base": Base.Tick(vdt); break; case "ring": Gate.Tick(vdt); break; case "town": Town.Tick(vdt); break; case "battle": Battle.Tick(Hud.Blocking ? 0 : dt); vdt = Battle.Paused || Hud.Blocking ? 0 : dt * Mathf.Min(2, Battle.Speed); if (Battle.after > 3.2f) { EndBattle(false); return; } break; }
            Fx.Draw(vdt); Hud.Tick(dt); if (run && !AutoPlay) { autosave += dt; if (autosave > 240) { autosave = 0; Save("Autosave"); } }
        }
        public float TestRate = 1; public bool WatchBattles;

        void Keys()
        {
            if (In.Key(Key.Escape)) { if (Hud.Paused_) Hud.PauseMenu(false); else if (Hud.ClosePanel()) { } else if (Earth != null && Earth.Placing != "") { } else if (View == "town" && !Hud.Blocking) LeaveTown(); else if (View == "base" && !Hud.Blocking) GoSystem(Base.Sys); else if (View == "ring" && Gate.Sys != 0 && !Hud.Blocking) GoGate(0); else if (!Hud.Blocking) Hud.PauseMenu(true); return; } if (Hud.Blocking) return; if (In.Key(Key.F1)) Go("earth"); if (In.Key(Key.F2)) Go("system"); if (In.Key(Key.F3)) Go("galaxy"); if (In.Key(Key.F4)) Go("design"); if (In.Key(Key.L)) Go("ships"); if (In.Key(Key.T)) Go("research"); if (In.Key(Key.G)) Go("diplomacy"); if (In.Key(Key.I)) Go("spies"); if (In.Key(Key.M)) Go("market"); if (In.Key(Key.N)) Go("ages"); if (In.Key(Key.R)) Go("ring"); if (In.Key(Key.P) || In.Shift && In.Key(Key.Space)) { if (Battle != null) Battle.Paused = !Battle.Paused; else SetSpeed(0); } if (In.Key(Key.NumpadPlus) || In.Key(Key.Equals)) SetSpeed(Mathf.Min(3, Speed + 1)); if (In.Key(Key.NumpadMinus) || In.Key(Key.Minus)) SetSpeed(Mathf.Max(1, Speed - 1));
        }
        void Happen(SimEvent e)
        {
            Earth?.On(e, View == "earth"); switch (e.type)
            {
                case "built": Sfx.Ui("built"); break; case "unitReady": Sfx.Ui("ready"); break; case "tech": Sfx.Ui("tech"); break; case "era": Sfx.Ui("era"); Hud.Flash(new Color(0.5f, 0.8f, 1, 0.35f)); Hud.NewAge(); break; case "ageGoal": Sfx.Ui("goal"); break; case "ageReady": Sfx.Ui("discovery"); break; case "road": Sfx.Ui("goal"); break; case "module": case "city": Sfx.Ui("built"); break; case "visitor": Sfx.Ui("contact"); break; case "trade": Sfx.Ui("coin"); break; case "ask": Sfx.Ui("contact"); break; case "agentReady": Sfx.Ui("ready"); break; case "missionDone": case "secret": Sfx.Ui("discovery"); break; case "missionFailed": Sfx.Ui("deny"); break; case "caught": Sfx.Ui("alarm"); break; case "war": Sfx.Ui("alarm"); Hud.Flash(new Color(0.9f, 0.15f, 0.05f, 0.4f)); break; case "goal": case "tutStep": Sfx.Ui("goal"); break; case "tutPhase": Sfx.Ui("era"); break; case "tutEnd": Sfx.Ui("victory"); break; case "leap": Hud.Flash(new Color(0.9f, 0.95f, 1, 0.85f)); break; case "yard": Sfx.Ui("era"); break; case "shipReady": Sfx.Ui("ready"); break; case "joined": Hud.Joined((int)e.f, e.id); Sfx.Ui("ready"); break; case "charted": case "find": Sfx.Ui("discovery"); break; case "colony": Sfx.Ui("goal"); break; case "contact": Sfx.Ui("contact"); break; case "alarm": case "warnAttack": Sfx.Ui("alarm"); break; case "battle": Sfx.Ui("alarm"); break; case "signal": Sfx.Ui("signal"); Hud.Flash(new Color(0.8f, 0.05f, 0.3f, 0.5f)); break; case "armada": Sfx.Ui("signal"); Hud.Flash(new Color(0.9f, 0.1f, 0.1f, 0.5f)); Music(); break; case "won": Sfx.Ui("victory"); Music(); break; case "chapter": Sfx.Ui("victory"); Hud.Flash(new Color(0.9f, 0.95f, 1, 0.6f)); Music(); break; case "sign": Sfx.Ui("sign"); Hud.Flash(new Color(0.2f, 0.6f, 0.9f, 0.45f)); break; case "door": Sfx.Ui("door"); Hud.Flash(new Color(0.5f, 0.85f, 1, 0.8f)); Music(); break; case "dooropen": case "doorshut": Sfx.Ui("door"); break; case "greatring": Sfx.Ui("door"); Hud.Flash(new Color(1, 0.85f, 0.5f, 0.45f)); break; case "lastdoor": Sfx.Ui("door"); Hud.Flash(new Color(1, 0.85f, 0.5f, 0.8f)); Music(); break; case "strike": Sfx.Ui("strike"); Hud.Flash(new Color(1, 0.45f, 0.1f, 0.5f)); Music(); break; case "teamout": case "teamhome": if (View == "ring" && Gate.Sys == 0) Sfx.Ui("step"); break; case "bloom": Sfx.Ui("bloom"); break; case "bloomed": Sfx.Ui("bloom"); Sfx.Ui("goal"); break; case "lost": Sfx.Ui("defeat"); break;
            }
        }
        void OnApplicationQuit() { if (G != null && !AutoPlay && !G.Over && G.S.battle == null) Save("Autosave"); }
    }
}
