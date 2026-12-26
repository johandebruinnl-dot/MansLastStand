using System;
using System.Collections.Generic;
using System.Linq;

namespace MLS.Sim
{
    /// <summary>A colony is a real base: the bigger it gets, the more places there are for a drill hall, greenhouses, a laboratory, and so on.</summary>
    public partial class Game
    {
        public const int MaxSlots = 7; public Colony ColonyAt(int sys, int body) { var c = S.systems[sys].bodies[body].colony; return c != null && c.faction == 0 ? c : null; }
        public int Slots(Colony c) => Math.Min(MaxSlots, 1 + (int)c.level + (Has("domes") ? 1 : 0));
        public int FreeSlot(Colony c) { for (int i = 0; i < Slots(c); i++) if (!c.modules.Any(m => m.slot == i)) return i; return -1; }
        public string ModuleProblem(int sys, int body, string type)
        {
            var c = ColonyAt(sys, body); var d = Db.Module(type); if (c == null) return "We have no base there"; if (!Has(d.tech)) return "Research " + Db.Tech(d.tech).name + " first"; if (d.Single && c.modules.Any(m => m.type == type)) return "One is enough"; if (d.dig > 0 && DigsUp(sys, body) == "") return "There is nothing to dig up here";
            if (c.modules.Any(m => !m.done)) return "The builders are at work"; if (FreeSlot(c) < 0) return c.level < 5 ? "No free place. The base has to grow first" : Has("domes") ? "The base is full" : "The base is full. Dome Cities give one more place"; return Missing(d.Price);
        }
        /// <param name="slot">The place on the ground, or -1 for the first free one.</param>
        public string BuildModule(int sys, int body, string type, int slot = -1)
        {
            string p = ModuleProblem(sys, body, type); if (p != "") return p; var c = ColonyAt(sys, body); if (slot < 0 || slot >= Slots(c) || c.modules.Any(m => m.slot == slot)) slot = FreeSlot(c); Pay(Db.Module(type).Price); c.modules.Add(new Module { type = type, slot = slot }); Emit("modulePlace", default, default, body, 0, type); return "";
        }
        public void RemoveModule(int sys, int body, int slot) { var c = ColonyAt(sys, body); var m = c?.modules.FirstOrDefault(x => x.slot == slot); if (m == null) return; var d = Db.Module(m.type); c.modules.Remove(m); Me.Add(d.Price, m.done ? 0.5f : 1); Emit("sell"); }
        /// <summary>What a Drill Hall finds here, in words. Empty: nothing.</summary>
        public string DigsUp(int sys, int body) { var d = SDef(sys).bodies[body]; if (d.dig.Count > 0) return string.Join(", ", d.dig.OrderByDescending(x => x.Value).Take(3).Select(x => Goods.Name[Goods.Index(x.Key)])); var l = new List<string>(); for (int g = 0; g < Goods.Count; g++) if (g != Goods.Credits && d[g] > 0) l.Add(Goods.Name[g]); return string.Join(", ", l); }
        public float ModuleSum(Colony c, Func<ModuleDef, float> f) { float s = 0; foreach (var m in c.modules) if (m.done) s += f(Db.Module(m.type)); return s; }

        void TickBase(int sys, int body, Colony c, float dt)
        {
            c.level = Math.Min(5, c.level + dt / (150 + 60 * c.level) * (c.faction == 0 ? 1 + ModuleSum(c, d => d.growth) + (c.bloom >= 1 ? 0.5f : 0) : 1));
            foreach (var m in c.modules) if (!m.done) { var d = Db.Module(m.type); m.progress += dt * Pace / d.time * Mod("buildSpeed"); if (m.progress < 1) continue; m.progress = 1; m.done = true; Say($"{SDef(sys).bodies[body].name}: the {d.name} {(d.name.EndsWith("s") ? "are" : "is")} ready.", "build", "system", sys); Emit("module", default, default, body, 0, m.type); Mark("module" + S.systems.Sum(s => s.bodies.Sum(b => b.colony?.modules.Count(x => x.done) ?? 0))); }
        }
        /// <summary>What the buildings of a base bring in each second.</summary>
        void BaseIncome(int sys, int body, Colony c, float k, Cost flow, ref float science)
        {
            var d = SDef(sys).bodies[body]; foreach (var m in c.modules)
            {
                if (!m.done) continue; var q = Db.Module(m.type); foreach (var x in q.gives) if (x.Key == "science") science += x.Value * k; else flow[Goods.Index(x.Key)] += x.Value * k;
                if (q.dig <= 0) continue; if (d.dig.Count > 0) foreach (var x in d.dig) flow[Goods.Index(x.Key)] += x.Value * q.dig * k; else for (int g = 0; g < Goods.Count; g++) if (g != Goods.Credits) flow[g] += d[g] * q.dig * 1.2f * k;
            }
        }
        public Cost BaseFlow(int sys, int body, out float science) { var f = new Cost(); science = 0; var c = ColonyAt(sys, body); if (c != null) OneColony(sys, body, c, Mod("colony"), f, ref science); return f; }
    }
}
