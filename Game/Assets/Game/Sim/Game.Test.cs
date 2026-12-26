using System.Collections.Generic;
using System.Linq;

namespace MLS.Sim
{
    /// <summary>Situations on demand, for tests and pictures.</summary>
    public partial class Game
    {
        public void Test_Skirmish(V2 at, int mine, int foes) { for (int i = 0; i < mine; i++) { var u = AddUnit(i % 4 == 3 ? "launcher" : i % 3 == 2 ? "heavy" : i % 5 == 4 ? "gunship" : "tank", 0, at + new V2(-18 + (i % 3) * 8, -30 + i * 6)); Send(u, Order.AttackMove, at + new V2(20, 0), 0); } for (int i = 0; i < foes; i++) { var u = AddUnit(i % 4 == 3 ? "launcher" : i % 3 == 2 ? "heavy" : "tank", 1, at + new V2(34 + (i % 3) * 8, -28 + i * 6)); Send(u, Order.AttackMove, at + new V2(-20, 0), 0); } UpdateFog(); }
        public void Test_Building(string type) => Grow(type);
        public int Test_Fleet(int sys, int design) { var d = DesignById(design); var f = NewFleet(0, sys, Stats(design).drill > 0 ? "Barge " + ++S.barges : d.name, Stats(design).drill > 0 ? "mine" : "home"); f.ships.Add(new Ship { id = S.nextId++, design = design, hp = 1 }); return f.id; }
        public void Test_Battle() => Test_Battle(6, 0);
        /// <summary>Our whole fleet at Sol against one people. size 0: the usual armada.</summary>
        public void Test_Battle(int foe, float size)
        {
            foreach (var f in S.fleets.Where(x => x.sys == 0).ToList()) DropFleet(f); var a = NewFleet(0, 0, "Home Fleet", "war"); foreach (var h in new[] { "battleship", "cruiser", "cruiser", "frigate", "frigate", "frigate", "corvette", "corvette", "interceptor", "interceptor", "interceptor", "interceptor" }) { var d = S.designs.FirstOrDefault(x => x.faction == 0 && x.name == "T " + h) ?? SaveDesign("T " + h, h, AutoFit(h, "war")); a.ships.Add(new Ship { id = S.nextId++, design = d.id }); } bool arm = foe == 6 && size <= 0; var e = NewFleet(foe, 0, arm ? "Sarrakh Armada, wave 1" : FDef(foe).@short + " Raiders", arm ? "armada" : "raid"); Grow(e, size > 0 ? size : Strength(a) * 0.9f, true); S.yard.done = S.yard.ordered = true; S.yard.platforms = 2; if (arm) { S.armadaWave = 1; S.signal = true; } StartBattle(0, new List<Fleet> { a }, new List<Fleet> { e }, false);
        }
        public void Test_Raid(int f, float size) { var e = NewFleet(f, 0, "Raiders", "raid"); Grow(e, size); Plunder(e); }
        /// <summary>Raiders who wait at a star.</summary>
        public int Test_Foe(int sys, float size) { S.factions[5].peaceUntil = 0; var e = NewFleet(5, sys, "Drovane Raiders", "garrison"); Grow(e, size); return e.id; }
        public void Test_Landing() { var e = NewFleet(6, 0, "Sarrakh Armada, wave 2", "armada"); Grow(e, 1500); Descend(e); }
    }
}
