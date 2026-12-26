"""Tools for shapes that were grown, carved or sung instead of welded. Used by peoples_*.py: every people builds in its own way."""
import sys, os, math, random; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mlib import *
RACE = {}
def of(f): n, k = f.__name__.rsplit('_', 1); RACE.setdefault(n, {})[k] = f; return f
def spl(p, n=0):
    """a smooth line through a few points"""
    p = [tuple(q) for q in p]
    if len(p) < 3: return p if n == 0 else [tuple(a + (b - a) * i / (n - 1) for a, b in zip(p[0], p[1])) for i in range(n)]
    n = n or (len(p) - 1) * 4 + 1; o = []
    for i in range(n):
        t = i / (n - 1) * (len(p) - 1); j = min(int(t), len(p) - 2); t -= j; a, b, c, d = p[max(j - 1, 0)], p[j], p[j + 1], p[min(j + 2, len(p) - 1)]
        o.append(tuple(.5 * (2 * B + (C - A) * t + (2 * A - 5 * B + 4 * C - D) * t * t + (3 * B - A - 3 * C + D) * t ** 3) for A, B, C, D in zip(a, b, c, d)))
    return o
class K:
    """draws in units of k metres: a ship is designed one unit long"""
    def __init__(s, m, k=1.): s.m, s.k = m, k
    def v(s, p): return tuple(q * s.k for q in p)
    def part(s, n='body', pivot=(0, 0, 0)): s.m.part(n, s.v(pivot)); return s
    def both(s, f): f(-1); f(1)
    def limb(s, pts, rad, mat='skin', seg=12, fl=1., n=0):
        """a tube with its own thickness at every point; fl flattens it"""
        c = [V(p) for p in spl(pts, n)]; q = [x[0] for x in spl([(r, 0) for r in rad], len(c))] if len(rad) > 2 and len(pts) > 2 or len(rad) == len(c) else [rad[0] + (rad[-1] - rad[0]) * i / (len(c) - 1) for i in range(len(c))]; a = None; rows = []
        for i, p in enumerate(c):
            d = c[min(i + 1, len(c) - 1)] - c[max(i - 1, 0)]; d = d.normalized() if d.length > 1e-9 else V((0, 1, 0))
            if a is None: a = d.cross(V((0, 0, 1)) if abs(d.z) < .95 else V((0, 1, 0))).normalized()
            a = (a - d * a.dot(d)).normalized(); b = a.cross(d); rr = max(q[i], 1e-4); rows.append([(p + a * math.cos(t) * rr + b * math.sin(t) * rr * fl) * s.k for t in [TAU * j / seg for j in range(seg)]])
        s.m.loft(rows, mat); return s
    def blade(s, lead, trail, th, mat='skin2', n=0):
        """a wing, leaf, sail or feather between two lines"""
        n = n or max(len(lead), len(trail)) * 3; A = [V(p) for p in spl(lead, n)]; B = [V(p) for p in spl(trail, n)]; rows = []; up = None
        for i in range(n):
            j, h = min(i + 1, n - 1), max(i - 1, 0); d = (A[j] + B[j]) - (A[h] + B[h]); w = A[i] - B[i]; u = d.cross(w)
            if u.length > 1e-10:
                u.normalize()
                if up is not None and u.dot(up) < 0: u = -u
                up = u
            u = up if up is not None else V((0, 0, 1)); mid = (A[i] + B[i]) * .5; t = th * (1 - .75 * i / (n - 1)); rows.append([A[i] * s.k, (mid + u * t) * s.k, B[i] * s.k, (mid - u * t) * s.k])
        s.m.loft(rows, mat); return s
    def leaf(s, a, b, w, mat='skin2', th=.0, up=(0, 0, 1), curl=0., n=7, sharp=1.):
        """a pointed leaf from a to b, w wide, bent by curl"""
        a, b = V(a), V(b); d = b - a; u = V(up); x = d.cross(u); x = x.normalized() if x.length > 1e-9 else V((1, 0, 0)); u = x.cross(d).normalized(); L = d.length; A, B = [], []
        for i in range(n): t = i / (n - 1); q = math.sin(math.pi * t ** (.75 * sharp)) * w * .5 + w * .02; c = a + d * t + u * curl * L * math.sin(math.pi * t * .5) ** 2; A.append(c + x * q); B.append(c - x * q)
        return s.blade(A, B, th or w * .06, mat, n * 2)
    def lathe(s, prof, mat='skin', c=(0, 0, 0), seg=28, rot=(0, 0, 0), sc=(1, 1, 1), wave=0, waves=8):
        """a profile of (radius, height) turned around; wave gives the edge folds"""
        M_ = Model.M(s.v(c), rot, sc); rows = [[M_ @ V((max(r, 1e-4) * (1 + wave * math.sin(waves * t)) * math.cos(t) * s.k, max(r, 1e-4) * (1 + wave * math.sin(waves * t)) * math.sin(t) * s.k, h * s.k)) for t in [TAU * j / seg for j in range(seg)]] for r, h in prof]; s.m.loft(rows, mat); return s
    def gem(s, a, b, w, mat='trim', n=6, mid=.3, base=.45, tw=.3):
        """a crystal, thorn or claw from a to its point b"""
        a, b = V(a), V(b); d = b - a; q = d.cross(V((0, 0, 1)) if abs(d.normalized().z) < .95 else V((0, 1, 0))).normalized(); u = q.cross(d.normalized()); rows = [[(a + d * t + (q * math.cos(TAU * i / n + tw) + u * math.sin(TAU * i / n + tw)) * max(w * r, 1e-4)) * s.k for i in range(n)] for t, r in ((0, base), (mid, 1), (mid + (1 - mid) * .55, .72), (1, .01))]; s.m.loft(rows, mat); return s
    def rock(s, c, sc, mat='skin', seed=1, cuts=16, sub=3, rot=(0, 0, 0), deep=.72):
        """a boulder with cut faces"""
        r = random.Random(seed); bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=1); P = []
        for _ in range(cuts): z = r.uniform(-1, 1); a = r.uniform(0, TAU); q = math.sqrt(1 - z * z); P.append((V((q * math.cos(a), q * math.sin(a), z)), r.uniform(deep, .97)))
        for v in bm.verts:
            for d, h in P:
                e = v.co.dot(d) - h
                if e > 0: v.co -= d * e
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-3); bm.normal_update(); bmesh.ops.split_edges(bm, edges=[x for x in bm.edges if len(x.link_faces) == 2 and x.calc_face_angle(0) > .30])
        s.m._add(bm, mat, Model.M(s.v(c), rot, [q * s.k for q in sc])); return s
    def ball(s, c, r, mat='skin', sc=(1, 1, 1), seg=20, rot=(0, 0, 0), cut=None): s.m.ball(s.v(c), r * s.k, mat, sc, seg, rot, cut); return s
    def box(s, c, d, mat='skin', bev=.05, rot=(0, 0, 0), top=1., topy=None): s.m.box(s.v(c), s.v(d), mat, bev * min(d) * s.k, rot, top, topy); return s
    def cyl(s, c, r, h, mat='skin', r2=None, axis='z', seg=20, rot=(0, 0, 0)): s.m.cyl(s.v(c), r * s.k, h * s.k, mat, None if r2 is None else r2 * s.k, axis, seg, min(r, h) * .08 * s.k, rot); return s
    def ring(s, c, R, r, mat='trim', axis='z', seg=36, sub=8, rot=(0, 0, 0), arc=1., flat=1.): s.m.ring(s.v(c), R * s.k, r * s.k, mat, axis, seg, sub, rot, arc, flat); return s
    def shell(s, c, R, mat='skin', turns=2.1, tight=.20, seg=18, fat=.46, wide=1., band=None, start=0.):
        """a sea shell that winds in the yz plane; its mouth looks back and down"""
        n = int(turns * 26); P, Q = [], []
        for i in range(n): a = TAU * turns * i / (n - 1); q = R * math.exp(-tight * a); P.append((c[0], c[1] - math.cos(a + start) * q * .62, c[2] - math.sin(a + start) * q * .62)); Q.append(q * fat)
        rows = []
        for i in range(n):
            d = V(P[min(i + 1, n - 1)]) - V(P[max(i - 1, 0)]); d.normalize(); a = V((1, 0, 0)); b = a.cross(d); rows.append([(V(P[i]) + a * math.cos(t) * Q[i] * wide + b * math.sin(t) * Q[i]) * s.k for t in [TAU * j / seg for j in range(seg)]])
        if band: [s.m.loft(rows[j:j + 4], (mat, band)[j // 3 % 2]) for j in range(0, n - 1, 3)]
        else: s.m.loft(rows, mat)
        return s
    def lamps(s, pts, r, mat='glow', seg=6): [s.ball(p, r, mat, seg=seg) for p in pts]; return s
    def wins(s, c, R, z0, z1, rows, n, mat='warm', w=.5, h=.8, off=0., skip=.25, seed=3, R2=None):
        """lit windows around something round"""
        r = random.Random(seed)
        for j in range(rows):
            t = j / max(1, rows - 1); z = z0 + (z1 - z0) * t; q = R + ((R if R2 is None else R2) - R) * t
            for i in range(n):
                if r.random() < skip: continue
                a = TAU * (i + .5 * (j % 2)) / n + off; s.box((c[0] + math.cos(a) * q, c[1] + math.sin(a) * q, c[2] + z), (.14 * w + .05, w, h), mat, .02, (0, 0, math.degrees(a)))
        return s
    def arch(s, a, b, h, r, mat='skin', r2=None, seg=10, n=13, fl=1.): a, b = V(a), V(b); return s.limb([tuple(a + (b - a) * (.5 - .5 * math.cos(math.pi * t)) + V((0, 0, h * math.sin(math.pi * t)))) for t in [i / (n - 1) for i in range(n)]], [r if r2 is None else r + (r2 - r) * math.sin(math.pi * i / (n - 1)) for i in range(n)], mat, seg, fl, n)
    def leg(s, i, pts, rad, mat='skin', seg=9, foot=None):
        """one leg that the game can swing"""
        s.part(f'leg{i}', pts[0]).limb(pts, rad, mat, seg)
        if foot: foot(pts[-1])
        return s.part()
SLOTS = {'interceptor': (14, 'WWERU'), 'corvette': (38, 'WWWEERDU'), 'frigate': (72, 'WWWWEERRDDUU'), 'cruiser': (120, 'WWWWWWEEERRDDDUU'), 'battleship': (200, 'WWWWWWWWWEEEERRRDDDDUU')}
SC = {0: .62, 1: 1., 2: 1.8, 3: 2.8, 4: 4.}
def ship(n, kind):
    L, sl = SLOTS[kind]; big = list(SLOTS).index(kind); m = Model(f'{n}_{kind}'); gun, eng = RACE[n]['ship'](K(m, L), big, random.Random(big * 31 + len(n))); W = [i for i, c in enumerate(sl) if c == 'W']; E = [i for i, c in enumerate(sl) if c == 'E']; rows = (len(W) + 1) // 2
    for j, i in enumerate(W): alone = j == len(W) - 1 and len(W) % 2; m.socket(f'slot{i}', [q * L for q in gun(0 if alone else (-1, 1)[j % 2], j // 2 / max(1, rows - 1))], (0, 0, 1), SC[big])
    for j, i in enumerate(E): m.socket(f'slot{i}', [q * L for q in eng(0 if len(E) == 1 else j / (len(E) - 1) * 2 - 1)], (0, 0, 1), SC[big] * 1.05)
    return m
def make(n, kind):
    if kind in SLOTS: return ship(n, kind)
    m = Model(f'{n}_{kind}')
    if kind == 'flyer': RACE[n].get('flyer', lambda k, r: RACE[n]['ship'](k, 0, r))(K(m, 8.5), random.Random(5))
    else: RACE[n][kind](K(m), random.Random(len(kind)))
    return m
KINDS = list(SLOTS) + ['gun', 'drive', 'walker', 'heavy', 'flyer', 'home', 'tower', 'hall', 'wild']
def gunbase(k, r=.75, mat='skin2'): k.lathe([(r, 0), (r, .16), (r * .8, .3)], mat, seg=18); return k.part('turret', (0, 0, .25))
