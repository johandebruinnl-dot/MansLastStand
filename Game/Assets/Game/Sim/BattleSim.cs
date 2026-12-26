using System;
using System.Collections.Generic;
using System.Linq;

namespace MLS.Sim
{
    public class BattleShip
    {
        public int id, side, faction, shipId, fleetId; public string name; public ShipStats st; public V2 pos; public float y, heading, speed, roll; public float hp, shield; public float[] cd; public int target; public bool dead, fled; public float lastHit = -99, lastShield = -99, deadAt;
        public Order order = Order.Idle; public V2 goal; public int orderTarget; public float run; public int orbit = 1;
    }
    public class BattleShot { public int id, from, target, side; public string kind, comp; public float x, y, z, speed, dmg, life; public bool hit, missile, dead; }
    public struct BattleEvent { public string type; public int a, b, slot; public float x, y, z, f; public string kind, comp; public bool hit; }

    /// <summary>A space battle. Ships move in a plane with a little height. Used for watching and for resolving automatically.</summary>
    public class BattleSim
    {
        public readonly List<BattleShip> Ships = new List<BattleShip>(); public readonly List<BattleShot> Shots = new List<BattleShot>(); public readonly List<BattleEvent> Events = new List<BattleEvent>();
        readonly Dictionary<int, BattleShip> byId = new Dictionary<int, BattleShip>(); readonly Database db; readonly Rng rng; int next = 1; public float Time; public bool Finished; public int Winner = -1; public bool Retreat;
        public const float Radius = 1100;
        public BattleSim(Database db, Rng rng) { this.db = db; this.rng = rng; }
        public BattleShip Get(int id) => byId.TryGetValue(id, out var s) ? s : null;
        public void Add(int side, int faction, int shipId, int fleetId, ShipStats st, string name, float hp)
        {
            var s = new BattleShip { id = next++, side = side, faction = faction, shipId = shipId, fleetId = fleetId, st = st, name = name, hp = st.hp * hp, shield = st.shield, cd = new float[st.parts.Count] };
            for (int i = 0; i < s.cd.Length; i++) s.cd[i] = rng.Range(0, 1.2f); s.orbit = rng.Chance(0.5f) ? 1 : -1; Ships.Add(s); byId[s.id] = s;
        }
        public void Begin()
        {
            for (int side = 0; side < 2; side++)
            {
                var l = Ships.Where(s => s.side == side).OrderByDescending(s => s.st.hull.length).ToList(); float x = 0, row = 0; int dir = side == 0 ? 1 : -1; int k = 0; float wide = 0;
                foreach (var s in l)
                {
                    float w = s.st.hull.length * 0.75f + 26; if (s.st.hull.@fixed) { s.pos = new V2((k % 2 == 0 ? 1 : -1) * (130 + 70 * (k / 2)), -dir * 330 + 60 * (k % 3)); s.y = -30 + 25 * (k % 3); s.heading = side == 0 ? 0 : M.PI; k++; continue; }
                    if (wide + w > 620) { row += 90; wide = 0; x = 0; k = 0; } wide += w; float at = (k % 2 == 0 ? 1 : -1) * (x + w * 0.5f); if (k % 2 == 0) x += w * 0.5f; else x += w * 0.5f; k++;
                    s.pos = new V2(at, -dir * (430 + row)); s.y = rng.Range(-34, 34) * (s.st.hull.length < 50 ? 1.4f : 0.7f); s.heading = side == 0 ? 0 : M.PI;
                }
            }
            Check();
        }
        public IEnumerable<BattleShip> Alive(int side) => Ships.Where(s => s.side == side && !s.dead && !s.fled);
        public void Command(IEnumerable<int> ids, Order o, V2 goal, int target)
        {
            var l = ids.Select(Get).Where(s => s != null && !s.dead && s.side == 0 && !s.st.hull.@fixed).OrderByDescending(s => s.st.hull.length).ToList(); if (l.Count == 0) return; var c = new V2(0, 0); foreach (var s in l) c += s.pos; c = c * (1f / l.Count); var f = (goal - c).Norm; var r = new V2(f.y, -f.x); float off = 0; int k = 0;
            foreach (var s in l) { float w = s.st.hull.length * 0.6f + 22; float at = k == 0 ? 0 : (k % 2 == 1 ? off : -off); if (k % 2 == 0) off += w; k++; s.order = o; s.goal = goal + r * at; s.orderTarget = target; if (target != 0) s.target = target; }
        }

        public void Step(float dt)
        {
            if (Finished) return; Time += dt;
            foreach (var s in Ships) if (!s.dead && !s.fled) Think(s, dt);
            for (int i = Shots.Count - 1; i >= 0; i--) Fly(Shots[i], dt, i);
            Check();
        }
        void Check()
        {
            if (Finished) return; bool a = Alive(0).Any(), b = Alive(1).Any(); if (a && b && Time < 420) return; Finished = true; Winner = a && !b ? 0 : !a ? 1 : Strength(0) >= Strength(1) ? 0 : 1; if (Retreat && !a) Winner = 1;
        }
        public float Strength(int side) { float s = 0; foreach (var x in Alive(side)) s += x.st.strength * (float)Math.Sqrt(M.Clamp01((x.hp + x.shield) / (x.st.hp + x.st.shield + 1))); return s; }

        void Think(BattleShip s, float dt)
        {
            if (s.shield < s.st.shield && Time - s.lastHit > 3) s.shield = Math.Min(s.st.shield, s.shield + s.st.regen * dt * (Time - s.lastHit > 8 ? 2.5f : 1)); if (s.st.repair > 0 && s.hp < s.st.hp) s.hp = Math.Min(s.st.hp, s.hp + s.st.hp * s.st.repair * dt);
            if (Retreat && s.side == 0 && !s.st.hull.@fixed) { Steer(s, s.pos + new V2(s.pos.x * 0.3f, -400), dt, 1.35f); if (s.pos.Len > Radius) { s.fled = true; Events.Add(new BattleEvent { type = "fled", a = s.id }); } return; }
            var t = Get(s.target); if (t == null || t.dead || t.fled || (s.orderTarget == 0 && (int)(Time * 10) % 23 == s.id % 23)) { if (s.orderTarget != 0 && (t == null || t.dead || t.fled)) { s.orderTarget = 0; s.order = Order.Idle; } if (s.orderTarget == 0) t = Pick(s); s.target = t?.id ?? 0; }
            Guns(s, t, dt); if (s.st.hull.@fixed) return;
            if (s.order == Order.Move) { if (V2.Dist(s.pos, s.goal) < 18 + s.st.hull.length * 0.2f) s.order = Order.Hold; else Steer(s, s.goal, dt, 1); return; }
            if (s.order == Order.Hold) { s.speed = Math.Max(0, s.speed - s.st.speed * 0.6f * dt); if (t != null) s.heading = M.Turn(s.heading, (t.pos - s.pos).Heading, s.st.turn * 0.6f * dt); return; }
            if (t == null) { s.speed *= 1 - 0.4f * dt; return; }
            float d = V2.Dist(t.pos, s.pos);
            if (s.st.hull.length < 20)
            {   // small ships make attack runs
                s.run -= dt; if (s.run > 0) { Steer(s, s.goal, dt, 1); return; } if (d < 55) { var past = (t.pos - s.pos).Norm; s.goal = t.pos + past * rng.Range(150, 240) + new V2(-past.y, past.x) * rng.Range(-160, 160); s.run = rng.Range(2.2f, 4.2f); } Steer(s, t.pos + V2.FromHeading(t.heading) * (t.speed * 0.6f), dt, 1); return;
            }
            float want = M.Clamp(s.st.range * 0.72f, 110, 430); var to = (t.pos - s.pos).Norm; var side = new V2(-to.y, to.x) * s.orbit;
            if (d > want * 1.12f) Steer(s, t.pos, dt, 1); else if (d < want * 0.6f) Steer(s, s.pos - to * 90 + side * 90, dt, 0.8f); else Steer(s, s.pos + side * 120 + to * ((d - want) * 0.6f), dt, 0.5f);
        }

        BattleShip Pick(BattleShip s)
        {
            BattleShip best = null; float bs = 1e9f; bool small = s.st.hull.length < 50;
            foreach (var e in Ships) { if (e.side == s.side || e.dead || e.fled) continue; float d = V2.Dist(e.pos, s.pos); float size = e.st.hull.length; float score = d + (small ? size * 0.9f : size < 20 ? 160 : 0) - (1 - (e.hp + e.shield) / (e.st.hp + e.st.shield)) * 130; if (score < bs) { bs = score; best = e; } }
            return best;
        }

        void Steer(BattleShip s, V2 goal, float dt, float throttle)
        {
            var push = new V2(0, 0); foreach (var o in Ships) { if (o == s || o.dead || o.fled) continue; var v = s.pos - o.pos; float need = (s.st.hull.length + o.st.hull.length) * 0.5f + 8, d = v.Len; if (d < need && d > 0.01f) push += v.Norm * ((need - d) / need * (o.st.hull.length >= s.st.hull.length ? 1 : 0.3f)); }
            var dir = (goal - s.pos).Norm + push * 1.6f; if (s.pos.Len > Radius * 0.92f) dir += s.pos.Norm * -1.2f; float want = dir.Heading, before = s.heading; s.heading = M.Turn(s.heading, want, s.st.turn * dt); float turned = (s.heading - before) / Math.Max(0.001f, dt); s.roll += (M.Clamp(-turned * 0.5f, -0.7f, 0.7f) - s.roll) * Math.Min(1, 2.5f * dt);
            float off = M.AngleDiff(s.heading, want); float v2 = s.st.speed * throttle * (off > 1.5f ? 0.45f : 1); s.speed += M.Clamp(v2 - s.speed, -s.st.speed * 0.5f * dt, s.st.speed * 0.45f * dt); s.pos += V2.FromHeading(s.heading) * (s.speed * dt) + push * (12 * dt);
        }

        void Guns(BattleShip s, BattleShip t, float dt)
        {
            float pf = s.st.PowerFactor;
            for (int i = 0; i < s.st.parts.Count; i++)
            {
                var c = s.st.parts[i]; if (c?.weapon == null) continue; s.cd[i] -= dt * (0.4f + 0.6f * pf); if (s.cd[i] > 0) continue; var w = c.weapon;
                if (c.pd > 0)
                {
                    BattleShot m = null; float bd = w.range * w.range; foreach (var q in Shots) { if (!q.missile || q.side == s.side || q.dead) continue; float dx = q.x - s.pos.x, dz = q.z - s.pos.y; float d2 = dx * dx + dz * dz; if (d2 < bd) { bd = d2; m = q; } }
                    if (m != null) { s.cd[i] = w.cooldown; bool k = rng.Chance(c.pd); if (k) m.dead = true; Events.Add(new BattleEvent { type = "pd", a = s.id, slot = i, x = m.x, y = m.y, z = m.z, hit = k }); continue; }
                }
                var e = t; if (e == null || V2.Dist(e.pos, s.pos) > w.range) { e = null; float bd = w.range; foreach (var o in Ships) { if (o.side == s.side || o.dead || o.fled) continue; float d = V2.Dist(o.pos, s.pos); if (d < bd) { bd = d; e = o; } } if (e == null) { s.cd[i] = 0.15f; continue; } }
                if (s.st.hull.length < 20 && M.AngleDiff(s.heading, (e.pos - s.pos).Heading) > 0.6f) { s.cd[i] = 0.1f; continue; }
                s.cd[i] = w.cooldown * rng.Range(0.9f, 1.12f); float dodge = e.st.evasion * (w.kind == "kinetic" ? 1 : w.kind == "energy" ? 0.7f : 0.5f) * M.Clamp01(0.35f + e.speed / Math.Max(1, e.st.speed)) - s.st.aim; bool hit = !rng.Chance(M.Clamp(dodge, 0, 0.85f)); float dmg = w.dmg * (1 + s.st.dmgMod);
                Events.Add(new BattleEvent { type = "fire", a = s.id, b = e.id, slot = i, kind = w.kind, comp = c.id, hit = hit, f = w.speed }); if (w.speed <= 0) { if (hit) Damage(e, dmg, w.kind, s); continue; }
                Shots.Add(new BattleShot { id = next++, from = s.id, target = e.id, side = s.side, kind = w.kind, comp = c.id, x = s.pos.x, y = s.y, z = s.pos.y, speed = w.speed, dmg = dmg, hit = hit, missile = w.kind == "explosive", life = w.range / w.speed * 1.8f });
            }
        }

        void Fly(BattleShot q, float dt, int i)
        {
            var t = Get(q.target); q.life -= dt; if (q.dead || q.life <= 0 || t == null || t.dead || t.fled) { if (q.missile) Events.Add(new BattleEvent { type = "fizzle", a = q.id, x = q.x, y = q.y, z = q.z }); Shots.RemoveAt(i); return; }
            float dx = t.pos.x - q.x, dy = t.y - q.y, dz = t.pos.y - q.z, d = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz), go = q.speed * dt; float reach = 4 + t.st.hull.length * 0.12f;
            if (d <= go + reach) { if (q.hit) { Events.Add(new BattleEvent { type = "hit", a = t.id, b = q.from, x = q.x, y = q.y, z = q.z, kind = q.kind, comp = q.comp }); Damage(t, q.dmg, q.kind, Get(q.from)); } Shots.RemoveAt(i); return; }
            q.x += dx / d * go; q.y += dy / d * go; q.z += dz / d * go;
        }

        void Damage(BattleShip t, float dmg, string kind, BattleShip by)
        {
            if (t.dead) return; var k = db.balance.space[kind]; t.lastHit = Time;
            if (t.shield > 0) { float ds = dmg * k["shield"]; t.lastShield = Time; Events.Add(new BattleEvent { type = "shield", a = t.id, b = by?.id ?? 0 }); if (ds <= t.shield) { t.shield -= ds; return; } dmg *= 1 - t.shield / ds; t.shield = 0; }
            t.hp -= dmg * k["hull"] * (1 - t.st.ArmourCut); if (t.hp > 0) return; t.hp = 0; t.dead = true; t.deadAt = Time; Events.Add(new BattleEvent { type = "dead", a = t.id, x = t.pos.x, y = t.y, z = t.pos.y, f = t.st.hull.length });
        }
    }
}
