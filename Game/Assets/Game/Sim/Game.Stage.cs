using System.Collections.Generic;
using System.Linq;

namespace MLS.Sim
{
    /// <summary>Two small worlds that are only there to be filmed, for the opening film.</summary>
    public partial class Game
    {
        /// <summary>Everything on Earth is in sight, whoever it belongs to.</summary>
        public bool AllSeen;
        public static Game Stage(Database db)
        {
            var g = New(db, "Normal", 5, false, true); g.AllSeen = true; foreach (var t in db.techs) if (!g.S.techs.Contains(t.id)) g.S.techs.Add(t.id); g.JumpToAge(6); for (int i = 0; i < g.S.explored.Length; i++) g.S.explored[i] = 1;
            void City(int f, string list) { foreach (var t in list.Split(' ')) if (g.FindSpot(f, db.Building(t), out var at)) { var b = g.AddBuilding(t, f, at, true); if (t == "habitat") b.pop = 60; } }
            City(0, "spaceport mine mine power_coal power_coal factory habitat habitat lab works habitat factory habitat power_coal habitat exchange habitat lab"); City(1, "power_coal mine mine works factory works habitat turret habitat turret power_coal turret lab"); g.Me.launched = g.S.firstLaunch = true; g.S.messages.Clear(); g.UpdateFog(); return g;
        }
        /// <summary>A column of enemy tanks rolls out of its base.</summary>
        public void StageMarch()
        {
            var home = Map.Bases[1]; var dir = (new V2(0, 0) - home).Norm; var side = new V2(-dir.y, dir.x);
            for (int i = 0; i < 14; i++) { var u = AddUnit(i % 5 == 0 ? "heavy" : i % 7 == 3 ? "launcher" : "tank", 1, home + dir * (66 + i / 2 * 11) + side * (i % 2 == 0 ? 6 : -6)); Send(u, Order.Move, home + dir * (180 + i / 2 * 11) + side * (i % 2 == 0 ? 6 : -6), 0); }
        }
        /// <summary>The flattest open field between the powers, away from every base.</summary>
        public V2 StageField()
        {
            V2 best = default; float most = -1e9f; for (int y = -150; y <= 150; y += 10) for (int x = -150; x <= 150; x += 10)
                {
                    var p = new V2(x, y); int n = 0, ok = 0; for (int b = -48; b <= 48; b += 8) for (int a = -48; a <= 48; a += 8) { n++; if (Map.Buildable((int)((x + a + WorldMap.Half) / WorldMap.Cell), (int)((y + b + WorldMap.Half) / WorldMap.Cell))) ok++; }
                    float near = 999; foreach (var h in Map.Bases) near = System.Math.Min(near, V2.Dist(h, p)); float s = 100f * ok / n + System.Math.Min(near, 170) * 0.1f; if (s > most) { most = s; best = p; }
                }
            return best;
        }
        public void StageFight(V2 at) => Test_Skirmish(at, 9, 9);
        public void StageLaunch() { var b = S.buildings.FirstOrDefault(x => x.faction == 0 && x.type == "spaceport"); if (b != null) Emit("launch", b.pos); }
        public static Game StageBattle(Database db)
        {
            var g = New(db, "Normal", 5, false, true); foreach (var t in db.techs) if (!g.S.techs.Contains(t.id)) g.S.techs.Add(t.id); g.JumpToAge(6); g.Test_Battle(); return g;
        }
    }
}
