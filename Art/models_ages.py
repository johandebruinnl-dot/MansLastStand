"""The small town of the first age, the bases on other worlds, and the city in orbit."""
import sys, os, math, random; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mlib import *
MODELS = {}
def model(f): MODELS[f.__name__] = f; return f
cs = lambda a, r=1: (math.cos(a) * r, math.sin(a) * r)
def yard(m, s, mat='soil'): w = s * 4 - .5; m.box((0, 0, -.05), (w, w, .5), mat, .15); return .2
class At:
    """Draws around a point, turned by an angle, so that a house can stand any way it likes."""
    def __init__(s, m, x, y, z, rot): s.m, s.x, s.y, s.z, s.r = m, x, y, z, rot; s.c, s.s = math.cos(math.radians(rot)), math.sin(math.radians(rot))
    def p(s, c): return (s.x + c[0] * s.c - c[1] * s.s, s.y + c[0] * s.s + c[1] * s.c, s.z + c[2])
    def box(s, c, d, mat, bev=.05, rot=(0, 0, 0), **k): s.m.box(s.p(c), d, mat, bev, (rot[0], rot[1], rot[2] + s.r), **k); return s
    def cyl(s, c, r, h, mat, **k): s.m.cyl(s.p(c), r, h, mat, **k); return s
    def gable(s, c, w, d, h, mat, over=.35):
        """a roof along y: w wide, d deep, h high, with its thickness"""
        q = .22; pts = [(-w / 2 - over, -over * h / (w / 2)), (0, h), (w / 2 + over, -over * h / (w / 2)), (w / 2 + over, -over * h / (w / 2) + q), (0, h + q * 1.3), (-w / 2 - over, -over * h / (w / 2) + q)]
        for a in ([pts[0], pts[1], pts[4], pts[5]], [pts[1], pts[2], pts[3], pts[4]]): s.m.prism(a, d + over * 1.6, mat, s.p(c), (90, 0, s.r), .03)
        return s
    def fill(s, c, w, d, h, mat): s.m.prism([(-w / 2, 0), (w / 2, 0), (0, h)], d, mat, s.p(c), (90, 0, s.r), 0); return s
def window(a, x, y, z, side, w=.7, h=.95, lit=True):
    """side: f, b (front, back), l, r"""
    if side in 'fb': q = 1 if side == 'f' else -1; a.box((x, y + q * .02, z), (w + .22, .1, h + .22), 'white', .02).box((x, y + q * .06, z), (w, .08, h), 'warm2' if lit else 'glass', .01).box((x, y + q * .1, z), (.06, .06, h), 'white', 0).box((x, y + q * .1, z), (w, .06, .06), 'white', 0).box((x, y + q * .12, z - h / 2 - .14), (w + .36, .26, .09), 'white', .01)
    else: q = 1 if side == 'r' else -1; a.box((x + q * .02, y, z), (.1, w + .22, h + .22), 'white', .02).box((x + q * .06, y, z), (.08, w, h), 'warm2' if lit else 'glass', .01).box((x + q * .1, y, z), (.06, .06, h), 'white', 0).box((x + q * .1, y, z), (.06, w, .06), 'white', 0)
def house(m, x, y, z, rot, w=3.0, d=3.8, h=2.3, rh=1.7, wall='plaster', roof='roof', lit=(1, 0, 1, 1), chim=1):
    a = At(m, x, y, z, rot); a.box((0, 0, .15), (w + .16, d + .16, .4), 'brick', .04).box((0, 0, h / 2 + .1), (w, d, h), wall, .04); a.fill((0, 0, h + .08), w, d - .02, rh, wall).gable((0, 0, h + .06), w, d, rh, roof)
    a.box((-.55, d / 2 + .04, 1.0), (.85, .12, 1.7), 'wood', .03).box((-.55, d / 2 + .3, .28), (1.1, .5, .2), 'concrete', .03); window(a, .75, d / 2, 1.45, 'f', lit=lit[0]); window(a, 0, d / 2, h + rh * .42, 'f', .5, .6, lit[1]); window(a, w / 2, .75, 1.45, 'r', lit=lit[2]); window(a, w / 2, -.85, 1.45, 'r', lit=lit[3]); window(a, -w / 2, 0, 1.45, 'l', lit=lit[0]); window(a, 0, -d / 2, 1.45, 'b', lit=lit[2])
    if chim: a.box((w * .24, -d * .22, h + rh * .85), (.5, .5, 1.5), 'brick', .03).box((w * .24, -d * .22, h + rh * .85 + .8), (.62, .62, .14), 'dark', .02)
def tree(m, x, y, z, s, r):
    m.pipe([(x, y, z), (x + r.uniform(-.1, .1), y, z + 1.3 * s)], .13 * s, 'bark', 7, .08 * s)
    for k in range(5): a = TAU * k / 5 + r.uniform(0, 1); q = cs(a, .55 * s * (k > 0)); m.ball((x + q[0], y + q[1], z + (1.75 + r.uniform(-.2, .35)) * s), r.uniform(.6, .8) * s, 'green', (1, 1, .85), 9)
def fence(m, pts, z, h=.6, mat='wood'):
    for a, b in zip(pts, pts[1:]):
        L = math.dist(a, b); n = max(1, int(L / .8)); [m.box((a[0] + (b[0] - a[0]) * k / n, a[1] + (b[1] - a[1]) * k / n, z + h / 2), (.1, .1, h), mat, .02) for k in range(n + 1)]; ang = math.degrees(math.atan2(b[1] - a[1], b[0] - a[0])); [m.box(((a[0] + b[0]) / 2, (a[1] + b[1]) / 2, z + h * q), (L, .05, .09), mat, .01, (0, 0, ang)) for q in (.45, .85)]
def lamp(m, x, y, z): m.pipe([(x, y, z), (x, y, z + 2.2)], .05, 'dark', 6); m.ball((x, y, z + 2.35), .17, 'warm', seg=10); m.cyl((x, y, z + 2.55), .2, .08, 'dark', .04, seg=8)
def path(m, c, d, z, rot=0): m.box((c[0], c[1], z), (d[0], d[1], .08), 'cobble', .02, (0, 0, rot))
# ------------------------------------------------ the first town
@model
def hq_town():
    m = Model('hq_town'); z = yard(m, 5, 'cobble'); r = random.Random(8); m.box((0, -1.6, z + .3), (13.2, 8.4, .7), 'concrete', .08); [m.box((0, 2.9 + k * .42, z + .5 - k * .15), (5.2 + k * .5, .5, .25), 'concrete', .03) for k in range(4)]
    a = At(m, 0, -1.6, z + .6, 0); a.box((0, 0, 2.6), (8.2, 6.6, 5.2), 'plaster', .06).box((0, 0, 5.2), (8.7, 7.1, .35), 'white', .06).fill((0, 0, 5.3), 8.2, 6.5, 2.7, 'plaster').gable((0, 0, 5.35), 8.2, 6.6, 2.7, 'roof', .5)
    for s in (-1, 1): # wings
        a.box((s * 5.3, -.4, 1.7), (2.9, 5.4, 3.4), 'brick', .05).box((s * 5.3, -.4, 3.45), (3.2, 5.7, .25), 'white', .05); m.prism([(-1.55, 0), (1.55, 0), (1.1, 1.1), (-1.1, 1.1)], 5.6, 'roof', a.p((s * 5.3, -.4, 3.55)), (90, 0, 0), .04); [window(a, s * 5.3 + q, 2.3, 1.8, 'f', .7, 1.3) for q in (-.65, .65)]; [window(a, s * 6.75, y, 1.8, 'r' if s > 0 else 'l', .7, 1.3, r.random() > .3) for y in (-2, -.4, 1.2)]
        [window(a, s * 4.1, y, 4.0, 'r' if s > 0 else 'l', .6, .9, r.random() > .4) for y in (-1.6, .8)]
    [(m.cyl((x, 2.2, z + 2.6), .24, 4.0, 'white', .2, seg=16), m.box((x, 2.2, z + .75), (.62, .62, .25), 'white', .03), m.box((x, 2.2, z + 4.65), (.6, .6, .22), 'white', .03)) for x in (-2.7, -.95, .95, 2.7)]; m.box((0, 2.15, z + 4.95), (6.4, 1.0, .4), 'white', .05); At(m, 0, 2.1, z + 5.1, 0).fill((0, 0, 0), 6.2, .8, 1.25, 'white').gable((0, 0, .02), 6.2, .9, 1.25, 'roof', .2)
    a.box((0, 3.32, 1.2), (1.5, .12, 2.4), 'wood', .04); [window(a, x, 3.3, 1.7, 'f', .8, 1.6) for x in (-2.7, 2.7)]; [window(a, x, 3.3, 4.0, 'f', .7, 1.0, x != 0) for x in (-2.7, 0, 2.7)]; [window(a, x, -3.3, 1.8, 'b', .8, 1.4) for x in (-2.7, 0, 2.7)]
    m.box((0, -.4, z + 8.7), (2.3, 2.3, 3.6), 'plaster', .06); m.box((0, -.4, z + 10.5), (2.7, 2.7, .28), 'white', .05); [(m.cyl((x * 1.2, -.4 + y * 1.2, z + 9.4), .78, .12, 'white', axis='x' if x else 'y', seg=28), m.box((x * 1.28, -.4 + y * 1.28, z + 9.6), (.05 if x else .07, .05 if y else .07, .5), 'dark', 0), m.box((x * 1.28 + (0 if x else .16), -.4 + y * 1.28 + (0 if y else .16), z + 9.4), (.05 if x else .36, .05 if y else .36, .07), 'dark', 0)) for x, y in ((1, 0), (-1, 0), (0, 1), (0, -1))]
    [m.box((x * .85, -.4 + y * .85, z + 11.2), (.24, .24, 1.3), 'white', .03) for x in (-1, 1) for y in (-1, 1)]; m.ball((0, -.4, z + 11.25), .42, 'brass', (1, 1, 1.1), 16, cut=-.2); m.cyl((0, -.4, z + 12.8), 1.75, 2.1, 'roof', .06, seg=4, bev=.03, rot=(0, 0, 45)); m.pipe([(0, -.4, z + 13.7), (0, -.4, z + 15.4)], .04, 'metal', 6); m.ball((0, -.4, z + 14.2), .16, 'brass', seg=12)
    m.pipe([(-5.6, 5.6, z), (-5.6, 5.6, z + 7.5)], .07, 'white', 8); m.box((-4.55, 5.6, z + 6.8), (2.0, .05, 1.2), 'team', .01); m.cyl((0, 6.3, z + .25), 1.7, .5, 'concrete', seg=32); m.cyl((0, 6.3, z + .46), 1.45, .12, 'glass', seg=32); m.cyl((0, 6.3, z + .8), .22, 1.2, 'concrete', seg=16); m.cyl((0, 6.3, z + 1.4), .6, .14, 'concrete', .75, seg=24)
    [lamp(m, x, y, z) for x, y in ((-3.4, 4.6), (3.4, 4.6), (-3.4, 8.4), (3.4, 8.4))]; [tree(m, x, y, z, s, r) for x, y, s in ((-8, 7.4, 1.25), (8, 7.2, 1.35), (8.2, 2.4, 1.1), (-8.3, 1.8, 1.2), (-8, -7.8, 1.3), (7.8, -7.8, 1.15), (0, -8, 1.1))]
    m.box((5.4, 5.8, z + .45), (1.9, .95, .5), 'dark', .12); m.box((5.1, 5.8, z + .9), (1.0, .85, .5), 'glass', .1, top=.8); [m.cyl((5.4 + x, 5.8 + y, z + .3), .3, .14, 'black', axis='y', seg=18) for x in (-.62, .62) for y in (-.48, .48)]; return m # the old car
@model
def windmill():
    """A mill as they stand along a Dutch river."""
    m = Model('windmill'); z = yard(m, 3, 'soil'); r = random.Random(3); m.cyl((0, -.6, z + 1.2), 2.7, 2.4, 'brick', 2.45, seg=8, bev=.05, rot=(0, 0, 22.5)); m.cyl((0, -.6, z + 2.5), 3.9, .2, 'wood', seg=8, bev=.03, rot=(0, 0, 22.5))
    for k in range(8): a = TAU * k / 8 + TAU / 16; b = a + TAU / 8; p, q = cs(a, 3.75), cs(b, 3.75); m.box((p[0], p[1] - .6, z + 3.0), (.1, .1, .9), 'white', .02); m.pipe([(p[0], p[1] - .6, z + 3.4), (q[0], q[1] - .6, z + 3.4)], .05, 'white', 6); w = cs(a, 2.4); m.pipe([(w[0], w[1] - .6, z + 1.2), (p[0] * .95, p[1] * .95 - .6, z + 2.42)], .07, 'wood', 6)
    m.cyl((0, -.6, z + 5.3), 2.4, 5.6, 'thatch', 1.55, seg=8, bev=.06, rot=(0, 0, 22.5)); m.ball((0, -.75, z + 8.1), 1.75, 'thatch', (.95, 1.15, .95), 20, cut=0); m.cyl((0, -.6, z + 8.05), 1.72, .22, 'white', seg=20); m.box((0, 1.25, z + 8.8), (.7, .9, .7), 'wood', .06)
    a = At(m, 0, -.6, z, 0); a.box((0, 2.42, .95), (1.0, .2, 1.9), 'wood', .04); [m.box((sx * 1.95, 1.0, z + 5), (.12, .5, .7), 'warm2', .02, (0, 0, sx * -45)) for sx in (-1, 1)]; window(a, 0, 1.98, 5.2, 'f', .55, .7)
    m.pipe([(0, -2.2, z + 8.8), (0, -4.6, z + 2.7)], .09, 'wood', 6); m.pipe([(1.1, -1.8, z + 8.6), (.15, -4.4, z + 2.9)], .06, 'wood', 6); m.pipe([(-1.1, -1.8, z + 8.6), (-.15, -4.4, z + 2.9)], .06, 'wood', 6)
    house(m, 3.9, -3.9, z, 90, 2.0, 2.6, 1.5, 1.1, 'brick', chim=0); [m.ball((-4.0 + r.uniform(-.7, .7), 3.6 + r.uniform(-.6, .6), z + .3), .42, 'canvas', (1, .75, .8), 10) for _ in range(6)]; tree(m, -4.5, -4.4, z, 1.0, r); path(m, (0, 3.9), (1.2, 3.4), z + .02); fence(m, [(-5.4, 5.4), (-1.2, 5.4)], z); fence(m, [(1.2, 5.4), (5.4, 5.4), (5.4, 0)], z)
    m.part('spin', (0, 2.0, z + 8.8)); m.cyl((0, 1.9, z + 8.8), .3, .7, 'dark', axis='y', seg=14); L = 6.3
    for k in range(4):
        t = TAU * k / 4 + .5; d = V((math.cos(t), 0, math.sin(t))); n = V((-math.sin(t), 0, math.cos(t))); o = V((0, 2.1, z + 8.8)); m.pipe([tuple(o), tuple(o + d * L)], .11, 'white', 7, .06); ang = -math.degrees(t)
        for i in range(8): m.pipe([tuple(o + d * (1.2 + i * .72)), tuple(o + d * (1.2 + i * .72) + n * 1.15)], .035, 'wood', 5)
        for q in (.55, 1.15): m.pipe([tuple(o + d * 1.2 + n * q), tuple(o + d * (L - .1) + n * q)], .035, 'wood', 5)
        c = o + d * 3.75 + n * .6 + V((0, .05, 0)); m.box(tuple(c), (4.9, .03, .95), 'canvas', 0, (0, ang, 0))
    m.part('body'); return m
@model
def cottage():
    m = Model('cottage'); z = yard(m, 3, 'grassy'); r = random.Random(12); path(m, (0, 0), (1.3, 11.2), z + .02); path(m, (0, .3), (11.2, 1.2), z + .03)
    house(m, -3.5, 3.4, z, 180, wall='plaster', lit=(1, 1, 0, 1)); house(m, 3.4, 3.5, z, 180, 3.2, 3.4, 2.5, 1.9, 'brick', 'thatch', (1, 0, 1, 0)); house(m, -3.6, -3.1, z, 0, 3.1, 3.6, 2.2, 1.8, 'wood2', 'roof', (0, 1, 1, 1)); house(m, 3.6, -3.2, z, 8, 3.0, 3.7, 2.4, 1.7, 'plaster', 'thatch', (1, 1, 1, 0)); house(m, 0, -4.6, z, 0, 2.2, 1.8, 1.7, 1.2, 'brick', 'roof', (1, 0, 0, 1), 0)
    m.cyl((1.5, 1.5, z + .4), .5, .8, 'brick', seg=14); m.cyl((1.5, 1.5, z + .81), .38, .05, 'black', seg=14); [m.box((1.5 + s * .5, 1.5, z + 1.1), (.09, .09, 1.5), 'wood', .01) for s in (-1, 1)]; At(m, 1.5, 1.5, z + 1.8, 90).gable((0, 0, 0), .9, 1.1, .4, 'wood', .1)
    fence(m, [(-5.5, .95), (-5.5, 5.5), (-.9, 5.5)], z); fence(m, [(.9, 5.5), (5.5, 5.5), (5.5, .95)], z); fence(m, [(5.5, -.35), (5.5, -5.5), (2.3, -5.5)], z); [tree(m, x, y, z, s, r) for x, y, s in ((-1.4, 4.6, .9), (5.0, -.9, .75), (-5.0, -.7, .8))]; lamp(m, -.9, 1.2, z)
    [m.box((-5.0 + k * .55, -5.0, z + .18), (.35, .9, .22), 'green', .08) for k in range(4)]; return m
@model
def school():
    m = Model('school'); z = yard(m, 3, 'cobble'); r = random.Random(7); a = At(m, 0, -2.0, z, 0); a.box((0, 0, .25), (10.3, 5.1, .5), 'concrete', .04).box((0, 0, 1.9), (10, 4.8, 3.4), 'brick', .05).box((0, 0, 3.6), (10.4, 5.2, .25), 'white', .04)
    b = At(m, 0, -2.0, z, 90); b.fill((0, 0, 3.65), 4.8, 9.9, 2.1, 'brick').gable((0, 0, 3.68), 4.8, 10, 2.1, 'roof', .4); [window(a, x, 2.4, 1.95, 'f', .95, 1.7, r.random() > .15) for x in (-4.2, -2.9, 2.9, 4.2)]; [window(a, x, -2.4, 1.95, 'b', .95, 1.7) for x in (-3.6, -1.2, 1.2, 3.6)]; [window(a, s * 5, y, 1.95, 'r' if s > 0 else 'l', .9, 1.6) for s in (-1, 1) for y in (-1.1, 1.1)]
    a.box((0, 2.8, 2.2), (3.0, 1.2, 4.4), 'plaster', .05); At(m, 0, .8, z + 4.4, 0).fill((0, 0, 0), 3.0, 1.2, 1.3, 'plaster').gable((0, 0, .03), 3.0, 1.3, 1.3, 'roof', .25); a.box((0, 3.44, 1.15), (1.5, .14, 2.2), 'wood', .04); window(a, 0, 3.4, 3.4, 'f', .9, .9); [m.box((0, 1.75 + k * .35, z + .3 - k * .1), (2.4 + k * .3, .4, .2), 'concrete', .02) for k in range(3)]
    m.box((0, -2, z + 6.2), (1.5, 1.5, 1.2), 'white', .04); [m.box((x * .6, -2 + y * .6, z + 7.2), (.16, .16, 1.0), 'white', .02) for x in (-1, 1) for y in (-1, 1)]; m.ball((0, -2, z + 7.3), .36, 'brass', (1, 1, 1.1), 14, cut=-.2); m.cyl((0, -2, z + 8.3), 1.25, 1.3, 'roof', .05, seg=4, bev=.02, rot=(0, 0, 45))
    m.pipe([(4.2, 3.2, z), (4.2, 3.2, z + 5.4)], .06, 'white', 8); m.box((4.95, 3.2, z + 4.9), (1.4, .05, .85), 'team', .01); fence(m, [(-1.2, 5.4), (-5.5, 5.4), (-5.5, 1.2)], z, .7, 'dark'); fence(m, [(1.2, 5.4), (5.5, 5.4), (5.5, 1.2)], z, .7, 'dark'); tree(m, -4.4, 4.0, z, 1.1, r)
    m.pipe([(-2.6, 3.6, z), (-2.6, 3.6, z + 1.5), (-1.0, 3.6, z + 1.5), (-1.0, 3.6, z)], .05, 'metal', 6); [m.pipe([(x, 3.6, z + 1.5), (x, 3.6, z + .5)], .015, 'dark', 4) for x in (-2.2, -1.8)]; m.box((-2.0, 3.6, z + .48), (.5, .22, .05), 'wood', .01); return m
# ------------------------------------------------ bases on other worlds: the ground is z = 0, front is y
def floor(m, R=5.6, h=.5): m.cyl((0, 0, h / 2 - .25), R, h + .5, 'concrete', R * .97, seg=40, bev=.08); m.cyl((0, 0, h + .02), R - .5, .08, 'plate', seg=40); m.ring((0, 0, h - .02), R - .12, .09, 'team', seg=48, sub=6); [m.box((*cs(TAU * k / 8 + .39, R - .15), h + .12), (.3, .3, .28), 'warm', .04) for k in range(8)]; return h + .06
def hatch(m, z=0, y=-5.7): m.cyl((0, y, z + 1.3), 1.15, 1.5, 'hull', axis='y', seg=20); m.cyl((0, y - .7, z + 1.3), 1.25, .3, 'team', axis='y', seg=20)
def containers(m, r, spots, z): [m.box((x, y, z + .5 + k * 1.02), (2.0, .95, .98), r.choice(('team', 'hull', 'rust', 'warnpaint', 'dark')), .05, (0, 0, a + r.uniform(-4, 4))) for x, y, a, n in spots for k in range(n)]
@model
def base_core():
    m = Model('base_core'); z = floor(m, 7.4, .6); m.cyl((0, 0, z + 1.4), 6.0, 2.8, 'hull', 5.7, seg=48, bev=.12); m.cyl((0, 0, z + 1.5), 6.02, .9, 'windows', seg=48, bev=0); m.cyl((0, 0, z + 2.85), 5.9, .3, 'team', seg=48); m.ball((0, 0, z + 3.0), 5.2, 'glass', (1, 1, .72), 44, cut=0); [m.ring((0, 0, z + 3.0), 5.22, .09, 'metal', 'x', 40, 6, (0, 0, k * 45), .5, .72) for k in range(4)]; m.ring((0, 0, z + 5.0), 4.35, .08, 'metal', seg=44, sub=6)
    m.cyl((0, 0, z + 4.2), 1.3, 3.0, 'hull', 1.0, seg=24); [m.ball((*cs(TAU * k / 6, 2.6), z + 3.5), .75, 'green', (1, 1, 1.1), 10) for k in range(6)]; m.ball((0, 0, z + 6.0), .5, 'warm', seg=14); m.lattice((0, 0, z + 6.6), (0, 0, z + 12.5), .8, .06, 'metal', 8, .25); m.ball((0, 0, z + 12.7), .2, 'red', seg=10)
    [m.box((*cs(TAU * k / 7 + TAU / 4, 6.3), z + 1.3), (1.9, 2.4, 2.3), 'hull', .15, (0, 0, math.degrees(TAU * k / 7))) for k in range(7)]; m.pipe([(-5.8, -5.2, 0), (-5.8, -5.2, 7.2)], .07, 'white', 8); m.box((-4.7, -5.2, 6.5), (2.1, .05, 1.25), 'team', .01); m.ball((4.6, -4.4, z + 3.4), 1.3, 'hull', (1, .3, 1), 24, (30, 0, 40)); m.pipe([(4.6, -4.4, z + 2.2), (4.6, -4.4, z + 3.2)], .12, 'dark', 8); return m
@model
def base_hab():
    """One more place to live; a base gets more of them when it grows."""
    m = Model('base_hab'); m.cyl((0, 0, .35), 3.1, 1.1, 'concrete', seg=32); m.cyl((0, 0, 1.6), 2.8, 1.8, 'hull', 2.7, seg=32, bev=.1); m.cyl((0, 0, 1.7), 2.79, .7, 'windows', seg=32, bev=0); m.cyl((0, 0, 2.6), 2.8, .22, 'team', seg=32); m.ball((0, 0, 2.7), 2.5, 'hull', (1, 1, .45), 32, cut=0); m.cyl((0, 0, 3.8), .7, .3, 'glass', seg=20); m.box((0, 2.8, 1.2), (1.5, .9, 1.7), 'hull', .1); m.box((0, 3.24, 1.1), (.9, .1, 1.3), 'dark', .03); m.box((0, 3.3, 1.9), (.5, .08, .14), 'warm', .01); return m
@model
def base_tube(): m = Model('base_tube'); m.cyl((0, 0, 1.3), .85, 10, 'hull', axis='y', seg=20, bev=0); [m.cyl((0, y, 1.3), .98, .28, 'dark', axis='y', seg=20) for y in (-4.4, -2.2, 0, 2.2, 4.4)]; [m.box((0, y, 2.12), (.8, 1.3, .1), 'glass', .02) for y in (-3.3, -1.1, 1.1, 3.3)]; [m.box((sx * .5, y, .35), (.22, .3, 1.2), 'metal', .03) for sx in (-1, 1) for y in (-3.3, 0, 3.3)]; return m
@model
def m_site():
    """A place where something can be built."""
    m = Model('m_site'); m.cyl((0, 0, 0), 5.2, .3, 'concrete', seg=40, bev=.06); m.cyl((0, 0, .16), 4.6, .04, 'soil2', seg=40); [m.pipe([(*cs(TAU * k / 6, 5.0), .1), (*cs(TAU * k / 6, 5.0), 1.5)], .05, 'warnpaint', 6) for k in range(6)]; [m.ball((*cs(TAU * k / 6, 5.0), 1.6), .14, 'warm', seg=8) for k in range(6)]; m.box((1.6, -1.2, .6), (1.6, .9, .9), 'hull', .06, (0, 0, 20)); m.box((-1.7, .8, .4), (2.4, .3, .3), 'metal', .03, (0, 0, -30)); m.box((-1.5, 1.2, .4), (2.4, .3, .3), 'metal', .03, (0, 0, -24)); return m
@model
def m_drill():
    m = Model('m_drill'); r = random.Random(3); z = floor(m); hatch(m, z); t = z + 11; [m.pipe([(sx * 2.7, sy * 2.7, z), (sx * .8, sy * .8, t)], .2, 'warnpaint', 8, .12) for sx in (-1, 1) for sy in (-1, 1)]
    for k in range(6): q = 2.7 - 1.9 * (k + 1) / 7; h = z + 11 * (k + 1) / 7; [m.pipe([a, b], .07, 'metal', 6) for a, b in (((-q, -q, h), (q, -q, h)), ((q, -q, h), (q, q, h)), ((q, q, h), (-q, q, h)), ((-q, q, h), (-q, -q, h)))]
    m.box((0, 0, t + .3), (2.2, 2.2, .7), 'dark', .1); m.box((0, 0, z + 2.6), (2.8, 2.8, 1.1), 'team', .12); m.cyl((0, 0, z + .3), 1.5, .7, 'dark', 1.2, seg=24); [m.ball((*cs(a, 2.1), z + .1), r.uniform(.3, .55), 'rock', (1, 1, .7), 7) for a in [r.uniform(0, TAU) for _ in range(9)]]
    [m.box((3.9 + k * .02, -2.6 + k * 1.5, z + .9 + k * .75), (.7, 1.6, .22), 'metal', .03, (26, 0, 0)) for k in range(6)]; [m.ring((3.95, -1.4 + k * 1.9, z + 1.9 + k * .92), .75, .12, 'glow', 'y', 24, 6, (26, 0, 0)) for k in range(4)]; [m.pipe([(3.95 + s * .5, y, z), (3.95 + s * .3, y, h)], .08, 'metal', 6) for s in (-1, 1) for y, h in ((-.8, z + 1.6), (2.2, z + 3.1), (4.4, z + 4.2))]
    m.box((-3.9, 1.2, z + 1.1), (1.9, 3.4, 2.2), 'hull', .12); m.box((-4.88, 1.2, z + 1.5), (.08, 2.2, .5), 'warm', .02); m.part('spin', (0, 0, z + 5)); m.cyl((0, 0, z + 5.6), .34, 9.6, 'metal', seg=14); [m.box((*cs(TAU * k / 5 * 2, .42), z + 3.4 + k * .75), (.7, .22, .14), 'metal', .03, (20, 0, math.degrees(TAU * k / 5 * 2))) for k in range(10)]; m.part('body'); return m
@model
def m_greenhouse():
    m = Model('m_greenhouse'); r = random.Random(4); z = floor(m); hatch(m, z)
    for x, L in ((-3.1, 7.2), (0, 9.0), (3.1, 7.2)):
        n = 20; pts = [(x + 1.35 * math.cos(math.pi * k / n), 1.55 * math.sin(math.pi * k / n)) for k in range(n + 1)]; m.loft([[(p[0], y, z + .5 + p[1]) for p in pts] for y in (-L / 2 + .3, L / 2 + .3)], 'pane', False); [m.ring((x, y, z + .5), 1.38, .08, 'metal', 'y', 28, 6, (0, 0, 0), .5, 1) for y in ()]
        for i in range(7): y = -L / 2 + .3 + L * i / 6; m.pipe([(p[0], y, z + .5 + p[1] * 1.01) for p in pts[::2]], .06, 'metal', 6)
        m.box((x, .3, z + .28), (2.9, L + .1, .55), 'hull', .06); [m.box((x, y, z + 1.0), (2.72, .12, .5), 'hull', .02) for y in (-L / 2 + .3, L / 2 + .3)]
        for k in range(int(L * 1.7)): y = -L / 2 + .7 + k / 1.7; [m.ball((x + sx * .62, y, z + .75 + r.uniform(0, .15)), r.uniform(.28, .45), 'green', (1, 1, r.uniform(.8, 1.4)), 7) for sx in (-1, 1)]
        m.box((x, .3, z + 1.92), (.14, L - .4, .06), 'grow', .01)
    m.cyl((-3.9, -3.4, z + 1.1), .8, 2.2, 'glass', seg=20); m.cyl((-3.9, -3.4, z + 2.3), .85, .2, 'team', seg=20); return m
@model
def m_lab():
    m = Model('m_lab'); z = floor(m); hatch(m, z); m.cyl((0, .4, z + 1.7), 3.6, 3.4, 'hull', 3.5, seg=40, bev=.1); m.cyl((0, .4, z + 1.6), 3.6, .9, 'windows', seg=40, bev=0); m.cyl((0, .4, z + 3.45), 3.65, .3, 'team', seg=40); m.ball((0, .4, z + 3.6), 3.3, 'white', (1, 1, .95), 40, cut=0); m.box((0, 2.2, z + 5.3), (1.5, 3.2, 3.4), 'black', .1, (-28, 0, 0)); [m.box((sx * .85, 2.15, z + 5.4), (.2, 3.4, 3.6), 'metal', .05, (-28, 0, 0)) for sx in (-1, 1)]
    m.cyl((0, 2.5, z + 6.0), .62, 4.2, 'metal', axis='y', seg=24, rot=(38, 0, 0)); m.cyl((0, 4.1, z + 7.3), .66, .2, 'glow', axis='y', seg=24, rot=(38, 0, 0)); [(m.pipe([(x, y, z), (x, y, z + h)], .12, 'dark', 8), m.ball((x, y, z + h + .6), 1.0, 'hull', (1, .28, 1), 20, (30, 0, a))) for x, y, h, a in ((4.1, -2.6, 2.0, 200), (-4.2, -2.4, 2.6, 160))]; m.box((-4.0, 2.6, z + .8), (1.4, 1.4, 1.6), 'dark', .1); m.ball((-4.0, 2.6, z + 1.7), .4, 'glow', seg=14); return m
@model
def m_hall():
    m = Model('m_hall'); r = random.Random(8); z = floor(m); hatch(m, z); m.cyl((0, .2, z + 1.3), 3.9, 2.6, 'hull', 3.9, seg=8, bev=.1); m.cyl((0, .2, z + 1.4), 3.92, 1.5, 'windows', seg=8, bev=0); m.cyl((0, .2, z + 2.8), 4.4, .3, 'team', seg=8); m.cyl((0, .2, z + 4.0), 3.6, 2.2, 'glass', .8, seg=8, bev=.05); [m.pipe([(*[cs(TAU * k / 8, 3.6)[0], cs(TAU * k / 8, 3.6)[1] + .2], z + 2.95), (*[cs(TAU * k / 8, .8)[0], cs(TAU * k / 8, .8)[1] + .2], z + 5.1)], .09, 'metal', 6) for k in range(8)]; m.cyl((0, .2, z + 5.2), .95, .4, 'metal', seg=16)
    m.box((0, 4.35, z + 3.5), (3.4, .25, .9), 'dark', .05); [m.box((x, 4.52, z + 3.5), (.5, .08, .5), 'glow' if k % 2 else 'warm', .02) for k, x in enumerate((-1.2, -.4, .4, 1.2))]; m.pipe([(0, .2, z + 5.4), (0, .2, z + 8.6)], .06, 'metal', 6); m.ball((0, .2, z + 8.7), .22, 'warm', seg=12); [(m.pipe([(x, 4.6, z), (x, 4.6, z + 3)], .05, 'metal', 6), m.box((x, 4.62, z + 2.2), (.7, .04, 1.4), 'team', .01)) for x in (-2.8, 2.8)]; containers(m, r, ((-4.0, -2.6, 60, 2), (4.0, -2.4, 120, 1), (4.3, .4, 90, 2)), z); return m
@model
def m_port():
    m = Model('m_port'); r = random.Random(5); z = floor(m, 6.2, .7); hatch(m, z, -6.2); m.cyl((0, .6, z + .5), 4.4, .9, 'dark', 4.2, seg=40, bev=.06); m.cyl((0, .6, z + .97), 4.0, .06, 'plate', seg=40); m.ring((0, .6, z + 1.0), 3.2, .1, 'warnpaint', seg=44, sub=5, flat=.3); m.box((0, .6, z + 1.01), (.4, 2.6, .05), 'warnpaint', 0); m.box((0, .6, z + 1.02), (2.0, .4, .05), 'warnpaint', 0); [m.box((cs(TAU * k / 12, 3.95)[0], cs(TAU * k / 12, 3.95)[1] + .6, z + 1.05), (.22, .22, .16), 'glow', .03) for k in range(12)]
    m.lattice((-4.9, -2.6, z), (-4.9, -2.6, z + 7.4), 1.0, .08, 'warnpaint', 8); m.lattice((-5.6, -3.2, z + 7.2), (1.2, 2.2, z + 7.6), .7, .06, 'warnpaint', 9, .4); m.pipe([(.4, 1.5, z + 7.4), (.4, 1.5, z + 3.0)], .03, 'dark', 5); m.box((.4, 1.5, z + 2.6), (1.7, .85, .85), 'team', .05, (0, 0, 20)); m.box((-4.9, -2.6, z + 6.6), (1.2, 1.2, 1.1), 'glass', .08)
    containers(m, r, ((4.9, -2.7, 45, 2), (5.2, -1.0, 80, 1), (3.6, -4.2, 20, 3)), z); m.box((4.7, 3.6, z + 1.2), (1.8, 1.8, 2.4), 'hull', .1, (0, 0, 40)); m.box((4.7, 3.6, z + 2.7), (2.1, 2.1, .7), 'glass', .08, (0, 0, 40)); return m
@model
def m_tower():
    m = Model('m_tower'); z = floor(m); hatch(m, z); m.cyl((0, 0, z + .9), 3.0, 1.8, 'hull', 2.4, seg=6, bev=.12); m.cyl((0, 0, z + 5.2), 1.5, 7.2, 'hull', .8, seg=12, bev=.06); [m.ring((0, 0, z + 2.6 + k * 1.7), 1.7 - k * .16, .13, 'glow', seg=32, sub=7) for k in range(4)]
    for k in range(3): a = TAU * k / 3 + .5; m.pipe([(*cs(a, 4.4), z), (*cs(a, 3.6), z + 4.5), (*cs(a, 1.6), z + 9.4)], .22, 'dark', 9, .14); m.box((*cs(a, 4.4), z + .5), (1.0, 1.0, 1.0), 'team', .1, (0, 0, math.degrees(a)))
    m.ring((0, 0, z + 9.6), 2.1, .26, 'metal', seg=40, sub=9); m.ring((0, 0, z + 9.6), 2.1, .3, 'team', seg=40, sub=9, flat=.35); m.part('spin', (0, 0, z + 10)); m.ball((0, 0, z + 10.1), .95, 'glow', seg=24); [m.pipe([(*cs(TAU * k / 3, 1.0), z + 9.7), (*cs(TAU * k / 3, 1.9), z + 9.7)], .1, 'metal', 6) for k in range(3)]; m.part('body'); return m
@model
def m_plant():
    m = Model('m_plant'); r = random.Random(6); z = floor(m); hatch(m, z); m.cyl((0, .2, z + .8), 4.5, 1.6, 'hull', seg=44, bev=.1); m.cyl((0, .2, z + 1.65), 4.45, .22, 'team', seg=44); m.ball((0, .2, z + 1.7), 4.3, 'pane', (1, 1, .85), 40, cut=0); [m.ring((0, .2, z + 1.7), 4.33, .09, 'metal', 'x', 36, 6, (0, 0, k * 36), .5, .85) for k in range(5)]
    m.box((0, .2, z + 1.8), (5.4, 1.1, .35), 'dark', .04); [m.box((x, .2, z + 2.25), (.9, .7, .55), c, .05) for x, c in ((-1.9, 'metal'), (-.5, 'hull'), (.9, 'team'), (2.2, 'warnpaint'))]; [m.pipe([(x, 1.8 * s + .2, z + 1.8), (x, 1.5 * s + .2, z + 3.4), (x + .3, .6 * s + .2, z + 3.0)], .13, 'warnpaint', 8) for x, s in ((-1.4, 1), (.2, -1), (1.6, 1))]; m.box((0, .2, z + 4.7), (2.2, .3, .12), 'warm', .02)
    [m.cyl((*cs(a, 5.0), z + 1.4), .5, 2.8, 'metal', seg=18) for a in (.4, .75, 2.4, 2.75)]; m.pipe([(*cs(.4, 5.0), z + 2.9), (*cs(.58, 4.6), z + 3.4), (*cs(.75, 5.0), z + 2.9)], .12, 'rust', 8); return m
# ------------------------------------------------ the city in orbit; up is z, the docks point down and forward
def ringcity(m, z, R, w, h, n, seed, glass='pane', deck='green'):
    """A ring one can live on: a floor with houses and gardens, under a roof of glass."""
    r = random.Random(seed); S = 72
    def L(rr, zz): return [(math.cos(TAU * i / S) * rr, math.sin(TAU * i / S) * rr, zz) for i in range(S)]
    m.loft([L(R - w, z), L(R - w * .8, z - h * .55), L(R + w * .8, z - h * .55), L(R + w, z), L(R + w, z + .5), L(R - w, z + .5), L(R - w, z)], 'hull', False); m.ring((0, 0, z - h * .1), R + w + .05, .35, 'team', seg=S, sub=6); m.ring((0, 0, z - h * .56), R, .3, 'warm', seg=S, sub=5, flat=.4); m.loft([L(R - w + .2, z + .52), L(R + w - .2, z + .52)], deck, False)
    for i in range(n):
        a = TAU * (i + r.uniform(-.2, .2)) / n; q = R + r.uniform(-w * .45, w * .45); H = r.choice((1.2, 1.6, 2.2, 3.0)) * h / 6; m.box((*cs(a, q), z + .5 + H / 2), (r.uniform(1.1, 1.9), r.uniform(1.1, 1.9), H), r.choice(('windows', 'windows', 'white')), .06, (0, 0, math.degrees(a)))
        if i % 2 == 0: m.ball((*cs(a + .03, R - w * .6), z + .9), r.uniform(.5, .8), 'green', seg=8)
    k = 9; m.loft([L(R + math.cos(math.pi * i / k) * (w - .1), z + .5 + math.sin(math.pi * i / k) * h * .75) for i in range(k + 1)], glass, False); [m.pipe([(*cs(TAU * j / 18, R + math.cos(math.pi * i / k) * (w - .05)), z + .5 + math.sin(math.pi * i / k) * h * .76) for i in range(k + 1)], .13, 'metal', 5) for j in range(18)]
@model
def orbital_city():
    m = Model('orbital_city'); m.cyl((0, 0, 0), 4.2, 34, 'hull', seg=40, bev=.4); m.cyl((0, 0, 6), 4.25, 7, 'windows', seg=40, bev=0); m.cyl((0, 0, -7), 4.25, 4, 'windows', seg=40, bev=0); [m.cyl((0, 0, z), 4.7, 1.0, 'team', seg=40) for z in (11, 1, -11)]; m.cyl((0, 0, 19), 5.6, 4.5, 'hull', 4.4, seg=40, bev=.3); m.ball((0, 0, 21.2), 5.3, 'pane', (1, 1, .8), 40, cut=0); m.cyl((0, 0, 21.3), 5.2, .2, 'green', seg=40); r = random.Random(4); [m.ball((*cs(r.uniform(0, TAU), r.uniform(.5, 4)), 22), r.uniform(.6, 1.1), 'green', seg=9) for _ in range(12)]; [m.ring((0, 0, 21.2), 5.35, .13, 'metal', 'x', 36, 6, (0, 0, k * 36), .5, .8) for k in range(5)]
    for k in range(3): # docks
        a = TAU * k / 3 - TAU / 4; c, s = cs(a); P = lambda q, z: (c * q, s * q, z); m.lattice(P(4, -13), P(25, -13), 2.6, .22, 'metal', 9); m.box(P(26, -13), (4.2, 5.4, 4.2), 'hull', .4, (0, 0, math.degrees(a))); m.box(P(28.2, -13), (.5, 4.2, 3.0), 'glow', .1, (0, 0, math.degrees(a))); m.box(P(26, -10.7), (3.4, 4.6, .4), 'team', .1, (0, 0, math.degrees(a))); [m.ball(P(28.3, -13 + q), .35, 'red' if q < 0 else 'warm', seg=8) for q in (-2.2, 2.2)]; m.socket(f'dock{k}', P(33, -13), (0, 0, 1), 1, (-c, -s, 0))
        b = a + TAU / 6; c2, s2 = cs(b); m.pipe([(c2 * 4, s2 * 4, -15), (c2 * 15, s2 * 15, -15)], .5, 'metal', 8); m.box((c2 * 21, s2 * 21, -15), (13, 7.5, .3), 'solar', .05, (0, 0, math.degrees(b))); m.box((c2 * 21, s2 * 21, -15), (13.3, .35, .5), 'metal', .05, (0, 0, math.degrees(b)))
    m.cyl((0, 0, -18.4), 3.0, 3.4, 'dark', 1.8, seg=32, bev=.2); m.pipe([(0, 0, -20), (0, 0, -29)], .25, 'metal', 8, .08); m.ball((0, 0, -29), .5, 'red', seg=10); m.greeble(-2.8, 2.8, -2.8, 2.8, 24.8, 0, 1); m.part('spin', (0, 0, 1)); ringcity(m, 0, 19, 3.6, 6, 40, 3); [m.pipe([(*cs(TAU * k / 6, 4), 0), (*cs(TAU * k / 6, 15.6), 0)], .75, 'hull', 12) for k in range(6)]; m.ring((0, 0, 0), 5.2, .9, 'dark', seg=40); m.part('body'); return m
@model
def orbital_city_l2():
    m = Model('orbital_city_l2'); m.part('spin', (0, 0, 12)); ringcity(m, 12.5, 27.5, 4.2, 7, 58, 11); [m.pipe([(*cs(TAU * k / 6 + .5, 4), 11.5), (*cs(TAU * k / 6 + .5, 23.6), 11.5)], .8, 'hull', 12) for k in range(6)]; m.ring((0, 0, 11.5), 5.3, 1.0, 'dark', seg=40); [m.ball((*cs(TAU * k / 12, 32.0), 12.6), .45, 'glow', seg=8) for k in range(12)]; m.part('body'); return m
@model
def orbital_city_l3():
    m = Model('orbital_city_l3'); r = random.Random(2); m.cyl((0, 0, 30), 2.4, 17, 'windows', 1.6, seg=24, bev=.1); m.cyl((0, 0, 39), 2.6, .8, 'team', seg=24); m.cyl((0, 0, 44), 1.4, 10, 'pane', .3, seg=16); m.ball((0, 0, 50), .8, 'glow', seg=16)
    for k in range(8): a = TAU * k / 8; H = 9 + 5 * (k % 2) + r.uniform(0, 2); m.cyl((*cs(a, 6.4), 21 + H / 2), 1.25, H, 'windows', .95, seg=16, bev=.08); m.cyl((*cs(a, 6.4), 21 + H + .2), 1.15, .5, 'team', seg=16); m.cyl((*cs(a, 6.4), 21 + H + 2), .7, 3.4, 'pane', .12, seg=12); m.pipe([(*cs(a, 6.4), 27), (0, 0, 29.5)], .28, 'metal', 7)
    m.ring((0, 0, 22), 8.2, .5, 'metal', seg=48, sub=8); m.ring((0, 0, 33), 11, .35, 'glow', seg=56, sub=7); [m.pipe([(*cs(TAU * k / 4 + .4, 2), 33), (*cs(TAU * k / 4 + .4, 11), 33)], .2, 'metal', 6) for k in range(4)]; return m
# ------------------------------------------------ a house without a sign
@model
def agency():
    """Grey, heavy, and nearly without windows. Only the roof says that somebody listens."""
    m = Model('agency'); z = yard(m, 3, 'concrete'); r = random.Random(6)
    m.box((0, -.7, z + .45), (9.0, 7.8, .9), 'concrete', .08); m.box((0, -.9, z + 3.3), (7.4, 6.4, 4.9), 'concrete', .10, top=.93); m.box((0, -.9, z + 5.95), (7.7, 6.7, .5), 'dark', .06); m.box((0, -1.2, z + 7.2), (4.6, 4.2, 2.2), 'concrete', .08, top=.92); m.box((0, -1.2, z + 8.4), (4.8, 4.4, .3), 'dark', .05)
    for s in (-1, 1): # deep slits instead of windows, a light in one of them
        for k in range(5): m.box((s * 3.62, -3.1 + k * 1.1, z + 3.4), (.35, .30, 3.4), 'black', .02, (0, s * -1.5, 0)); m.box((-2.6 + k * 1.3, -4.16, z + 3.4), (.30, .3, 3.4), 'black', .02)
        m.box((s * 2.55, 2.22, z + 3.4), (.32, .35, 3.4), 'black', .02); m.box((s * 1.75, 2.22, z + 3.4), (.32, .35, 3.4), 'warm' if s > 0 else 'black', .02); [m.box((s * 3.2, 1.9 - k * .02, z + 1.2 + k * .9), (.6, .75, .28), 'dark', .04) for k in range(5)]
        m.box((s * 4.9, .2, z + .85), (.30, 9.6, 1.7), 'concrete', .06); m.box((s * 4.9, .2, z + 1.76), (.42, 9.7, .14), 'dark', .03); [m.box((s * 4.9, -4.2 + k * 1.75, z + 2.0), (.06, .06, .45), 'metal', .01) for k in range(6)]; m.pipe([(s * 4.9, -4.3, z + 2.15), (s * 4.9, 4.7, z + 2.15)], .03, 'metal', 5)
        m.box((s * 3.35, 4.9, z + .85), (3.0, .3, 1.7), 'concrete', .06); m.box((s * 1.7, 4.9, z + 1.1), (.5, .55, 2.2), 'dark', .06); m.box((s * 1.7, 4.9, z + 2.3), (.3, .3, .2), 'red' if s < 0 else 'warm', .04)
    m.box((0, 2.35, z + 1.9), (2.5, .5, 2.4), 'dark', .08); m.box((0, 2.62, z + 1.75), (1.5, .12, 2.0), 'black', .03); m.box((.42, 2.70, z + 1.7), (.08, .06, .35), 'brass', .01); [m.box((0, 2.9 + k * .42, z + .62 - k * .18), (2.6 + k * .5, .5, .28), 'concrete', .03) for k in range(3)]; m.box((0, 2.75, z + 3.2), (2.9, .9, .16), 'team', .04)
    # the black car at the door
    m.box((-2.6, 3.95, z + .42), (2.3, 1.0, .42), 'black', .14); m.box((-2.7, 3.95, z + .78), (1.25, .86, .42), 'glass', .12, top=.78); [m.cyl((-2.6 + x, 3.95 + y, z + .28), .27, .16, 'dark', axis='y', seg=18) for x in (-.72, .72) for y in (-.48, .48)]; m.box((-1.42, 3.95, z + .45), (.05, .7, .1), 'warm', .01)
    # the roof listens
    m.lattice((1.5, -2.4, z + 8.5), (1.5, -2.4, z + 14.2), .62, .05, 'metal', 8, .22); [m.box((1.5, -2.4, z + 10.4 + k * .8), (1.5 - k * .22, .05, .05), 'metal', .01, (0, 0, 35 * k)) for k in range(5)]; m.ball((1.5, -2.4, z + 14.4), .16, 'red', seg=12); m.pipe([(-1.7, -2.7, z + 8.5), (-1.7, -2.7, z + 11.6)], .05, 'metal', 6); m.pipe([(-1.2, -2.9, z + 8.5), (-1.2, -2.9, z + 10.8)], .04, 'metal', 6)
    m.cyl((3.0, -3.3, z + 6.5), .42, .6, 'dark', seg=16); m.greeble(-3.2, -2.5, -3.6, 1.4, z + 6.2, 9, 4, ('dark', 'metal', 'sheet'), (.2, .7), (.3, .7)); m.greeble(2.6, 3.3, -2.4, 1.6, z + 6.2, 7, 5, ('dark', 'metal'), (.2, .6), (.3, .7))
    m.part('spin', (-.6, -.7, z + 8.6)); m.cyl((-.6, -.7, z + 8.9), .30, .8, 'dark', seg=16)
    n = 40; prof = [(0, 0), (.45, .06), (.9, .22), (1.3, .48), (1.6, .80)]; tilt = math.radians(48); c0 = V((-.6, -.7, z + 9.7))
    def q(rad, d, a): x, y, w = math.cos(a) * rad, math.sin(a) * rad, d; return tuple(c0 + V((x, y * math.cos(tilt) + w * math.sin(tilt), -y * math.sin(tilt) + w * math.cos(tilt))))
    m.loft([[q(rr if rr else .02, d, TAU * k / n) for k in range(n)] for rr, d in prof], 'white', False); m.loft([[q(rr if rr else .02, d - .07, TAU * k / n) for k in range(n)] for rr, d in prof][::-1], 'metal', False)
    [m.pipe([q(1.3, .48, a), q(.05, 1.35, a)], .035, 'metal', 5) for a in (0, TAU / 3, TAU * 2 / 3)]; m.ball(q(0, 1.38, 0), .13, 'glow', seg=12); m.part('body'); return m
if __name__ == '__main__':
    names = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    for n, f in MODELS.items():
        if not names or n in names: f().write()
