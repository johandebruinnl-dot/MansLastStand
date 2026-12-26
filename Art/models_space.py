"""Ships, ship components, stations. A ship is a hull with numbered sockets; the parts a player chooses are set on them."""
import sys, os, math, random; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mlib import *
MODELS = {}
def model(f): MODELS[f.__name__] = f; return f
def ringpts(y, w, h, z=0, n=4., k=32, flat=0., x=0):
    """super-ellipse cross section; n=2 round, larger is boxier; flat cuts the belly"""
    o = []
    for i in range(k):
        a = TAU * (i + .5) / k; c, s = math.cos(a), math.sin(a); px = math.copysign(abs(c) ** (2 / n), c) * w; pz = math.copysign(abs(s) ** (2 / n), s) * h; o.append((x + px, y, z + max(pz, -h * (1 - flat))))
    return o
def hull(m, st, mat='hull', n=4., k=32, flat=0.): m.loft([ringpts(y, w, h, z, n, k, flat) for y, w, h, z in st], mat)
def plates(m, x, y0, y1, z, count, th, wid, mat='plate', seed=1):
    r = random.Random(seed); y = y0
    for i in range(count):
        L = (y1 - y0) / count; g = L * r.uniform(.80, .94)
        for sx in (-1, 1): m.box((sx * x, y + L / 2, z), (th * r.uniform(.8, 1.3), g, wid * r.uniform(.8, 1.05)), r.choice((mat, mat, 'hull', 'dark')), min(.12, th * .3))
        y += L
def top_plates(m, w, y0, y1, z, count, seed=2, mats=('plate', 'plate', 'hull', 'dark')):
    r = random.Random(seed); L = (y1 - y0) / count
    for i in range(count):
        for sx in (-1, 1): q = w * r.uniform(.70, .96); m.box((sx * w * .5, y0 + L * (i + .5), z), (q, L * r.uniform(.8, .94), .25 + r.random() * .35), r.choice(mats), .07)
def bridge(m, c, s, stripe='team'):
    x, y, z = c; m.box((x, y, z + 1.0 * s), (4.4 * s, 6 * s, 2 * s), 'hull', .22 * s, top=.82); m.box((x, y - .4 * s, z + 2.8 * s), (3.2 * s, 3.8 * s, 1.8 * s), 'hull', .2 * s, top=.8); m.box((x, y + 1.42 * s, z + 2.95 * s), (2.7 * s, .5 * s, .55 * s), 'glass', .05 * s, (-10, 0, 0)); m.box((x, y - .4 * s, z + 3.85 * s), (2.4 * s, 2.6 * s, .3 * s), stripe, .06 * s); m.lattice((x - .8 * s, y - 1.4 * s, z + 3.9 * s), (x - .8 * s, y - 1.4 * s, z + 6.4 * s), .4 * s, .05 * s, 'metal', 4, .15 * s); m.box((x + .7 * s, y - 1 * s, z + 4.4 * s), (.3 * s, .8 * s, .9 * s), 'dark', .05 * s); m.ball((x - .8 * s, y - 1.4 * s, z + 6.5 * s), .12 * s, 'red')
def sock(m, i, pos, up=(0, 0, 1), k=1.): m.socket(f'slot{i}', pos, up, k)
def both(f): f(-1); f(1)

@model
def interceptor():
    m = Model('interceptor'); hull(m, [(7.2, .12, .10, -.1), (5.4, .55, .42, -.05), (2.6, .95, .72, .05), (-1, 1.15, .85, .1), (-4.4, 1.0, .72, .1), (-5.6, .8, .6, .1)], n=3.2); m.ball((0, 2.3, .62), .72, 'glass', (.78, 1.9, .72), 22); m.box((0, -1.6, .95), (.9, 3.6, .3), 'team', .1, top=.7)
    def side(s):
        m.prism([(0, 2.6), (4.6, -1.8), (5.2, -4.2), (3.4, -4.4), (0, -3.6)], .26, 'hull', (s * 1.0, 0, 0), (0, 0 if s > 0 else 180, 0), .08); m.prism([(2.4, .2), (4.6, -1.8), (5.0, -3.4), (2.8, -3)], .3, 'team', (s * 1.0, 0, .02), (0, 0 if s > 0 else 180, 0), .05); m.box((s * 1.75, -2.2, .1), (1.2, 4.2, 1.1), 'dark', .2, top=.8); m.box((s * 1.75, .05, .1), (.8, .4, .7), 'black', .05); m.box((s * 6.15, -3.2, .5), (.14, 2, 1.7), 'hull', .05, (-16, 0, 0)); m.box((s * 6.15, -3.7, 1.1), (.17, .7, .4), 'team', .03); m.box((s * .9, 4.2, .1), (.3, 1.5, .16), 'dark', .04)
    both(side); m.greeble(-.4, .4, -4.6, -3.2, .7, 5, 1, h=(.05, .2), w=(.15, .4)); sock(m, 0, (-2.9, .2, -.15), (0, 0, -1), .62); sock(m, 1, (2.9, .2, -.15), (0, 0, -1), .62); m.socket('slot2', (0, -5.5, .1), (0, 0, 1), .72); sock(m, 3, (0, -3.0, 1.0), k=.42); sock(m, 4, (0, -.5, -.72), (0, 0, -1), .45); return m
@model
def pathfinder():
    m = Model('pathfinder'); m.ball((0, 12, 0), 3.1, 'hull', (1, 1.25, .92), 32); m.box((0, 14.2, 1.0), (3.8, 1.9, .9), 'glass', .15, (-26, 0, 0)); m.cyl((0, 8, 0), 2.6, 5, 'hull', axis='y', seg=36); m.cyl((0, 6.6, 0), 2.7, .8, 'team', axis='y', seg=36); m.lattice((0, 5.4, 0), (0, -9, 0), 2.6, .16, 'metal', 9); m.cyl((0, -2, 0), .8, 15, 'dark', axis='y', seg=20); m.cyl((0, -11, 0), 2.6, 4.4, 'hull', 2.2, 'y', 32)
    both(lambda s: [m.cyl((s * 2.9, y, 0), 1.3, 4.2, 'metal', axis='y', seg=24, bev=.3) for y in (2.6, -2.6)] + [m.ring((s * 2.9, y, 0), 1.33, .08, 'team', 'y', sub=6) for y in (2.6, -2.6)] + [m.box((s * 5.6, -9.8, 0), (6.4, 2.2, .14), 'solar', .03), m.box((s * 2.6, -11.2, 0), (1.6, 3.4, 1.4), 'dark', .2)]); m.lattice((1.2, 9, 2.4), (1.2, 9, 5.2), .5, .05, 'metal', 4, .2); m.ball((1.2, 9.3, 5.6), 1.0, 'hull', (1, .3, 1), 20, (24, 0, 0)); m.greeble(-1.4, 1.4, 5.8, 9.8, 2.35, 9, 3, h=(.15, .5))
    m.socket('slot0', (-2.7, -13, 0), (0, 0, 1), 1.0); m.socket('slot1', (2.7, -13, 0), (0, 0, 1), 1.0); sock(m, 2, (0, -10.8, 2.3), k=.95); sock(m, 3, (0, 2.4, 1.3), k=1.5); sock(m, 4, (0, 2.4, -1.3), (0, 0, -1), 1.3); sock(m, 5, (0, -4, 1.3), k=1.2); return m
@model
def corvette():
    m = Model('corvette'); hull(m, [(19, .5, .35, -.3), (16, 1.5, 1.0, -.2), (9, 2.5, 1.7, 0), (0, 3.0, 2.1, .1), (-9, 3.3, 2.3, .1), (-15.5, 2.9, 2.0, .1)], n=5); m.prism([(-1.7, 0), (1.7, 0), (1.1, 13), (-1.1, 13)], .8, 'team', (0, 4, 1.62), (-3.6, 0, 0), .15); bridge(m, (0, -4.6, 2.0), .72); plates(m, 3.1, -13, 7, .1, 7, .5, 2.0, seed=3); top_plates(m, 2.2, -14, -8.4, 2.25, 3)
    def side(s): m.box((s * 4.6, -9, -.2), (2.6, 9, 2.3), 'hull', .4, top=.8); m.box((s * 4.6, -4.3, -.2), (1.8, .6, 1.5), 'dark', .1); m.box((s * 4.6, -9, 1.02), (1.9, 6, .22), 'team', .05); m.prism([(0, 0), (3.6, -2.6), (3.6, -5), (0, -5)], .3, 'hull', (s * 5.7, -7, -.3), (0, 0 if s > 0 else 180, 0), .08); m.box((s * 1.4, 15, -.2), (.4, 3.4, .5), 'dark', .06)
    both(side); m.greeble(-1.6, 1.6, 4, 9, 2.0, 10, 5, h=(.1, .4), w=(.3, .9)); m.greeble(-2, 2, -13, 4, -2.35, 14, 6, h=(.05, .3)); sock(m, 0, (0, 8.6, 1.95), k=1.1); sock(m, 1, (-4.6, -7, 1.1), k=1.0); sock(m, 2, (4.6, -7, 1.1), k=1.0); m.socket('slot3', (-4.6, -13.4, -.2), (0, 0, 1), 1.0); m.socket('slot4', (4.6, -13.4, -.2), (0, 0, 1), 1.0); sock(m, 5, (0, -11.8, 2.3), k=1.0); sock(m, 6, (0, 2.5, -2.0), (0, 0, -1), 1.1); sock(m, 7, (0, -8, -2.2), (0, 0, -1), 1.1); return m
@model
def frigate():
    m = Model('frigate'); hull(m, [(36, 1.4, .9, -.4), (32, 3.2, 2.0, -.2), (22, 4.4, 3.0, 0), (12, 4.0, 3.2, 0)], n=6); hull(m, [(12, 3.2, 2.7, 0), (-10, 3.4, 2.9, 0)], 'dark', 6); hull(m, [(-8, 4.8, 3.5, 0), (-14, 6.0, 4.1, 0), (-28, 6.2, 4.2, 0), (-31.5, 5.4, 3.7, 0)], n=6); m.prism([(-3, 0), (3, 0), (1.9, 20), (-1.9, 20)], 1.1, 'team', (0, 14, 2.75), (-3, 0, 0), .2); bridge(m, (0, -15, 4.0), 1.35); plates(m, 4.3, 13, 31, 0, 6, .7, 3.0, seed=7); plates(m, 6.1, -30, -9, 0, 6, .8, 4.6, seed=8); top_plates(m, 5, -30, -21, 4.2, 3, 9)
    def side(s):
        m.box((s * 4.4, 1, 0), (2.6, 17, 3.2), 'lights', .3, top=.86); m.box((s * 5.4, 1, 0), (.7, 14, .8), 'team', .08); m.box((s * 8.6, -21, 0), (4.4, 15, 4), 'hull', .5, top=.8); m.box((s * 8.6, -13.2, 0), (3.2, .8, 2.6), 'dark', .12); m.box((s * 8.6, -21, 2.1), (3, 10, .3), 'team', .06); m.box((s * 2.4, 35, -.2), (.8, 6, 1.0), 'dark', .1)
        for k in range(5): m.box((s * 5.82, -4 + k * 2.6, 0), (.3, 1.1, 2), 'metal', .06)
    both(side); m.greeble(-2.6, 2.6, -8, 11, 2.8, 34, 11, h=(.2, 1.2), w=(.5, 2)); m.greeble(-3, 3, -26, 26, -4.1, 40, 12, h=(.1, .9), w=(.5, 2)); [m.pipe([(x, 11, 3.0), (x, -8, 3.2)], .22, 'metal') for x in (-1.2, 1.4)]
    for i, (x, y, z) in enumerate(((0, 25, 3.1), (0, 7.5, 3.3), (-8.6, -18, 2.3), (8.6, -18, 2.3))): sock(m, i, (x, y, z), k=1.9)
    m.socket('slot4', (-8.6, -28.4, 0), (0, 0, 1), 1.9); m.socket('slot5', (8.6, -28.4, 0), (0, 0, 1), 1.9); sock(m, 6, (0, -24.5, 4.3), k=1.8); sock(m, 7, (0, -1.6, 2.9), k=1.6); sock(m, 8, (0, 20, -3.0), (0, 0, -1), 2.0); sock(m, 9, (0, -20, -4.2), (0, 0, -1), 2.2); sock(m, 10, (0, 4, -2.9), (0, 0, -1), 2.0); sock(m, 11, (0, -8.5, 3.6), k=1.4); return m
@model
def cruiser():
    m = Model('cruiser'); hull(m, [(60, 1.6, 1.4, -1), (55, 4.6, 3.2, -.6), (38, 7.2, 5, 0), (14, 8, 5.6, 0), (10, 7, 5, 0)], n=6); hull(m, [(12, 6, 4.6, 0), (-12, 6.2, 4.8, 0)], 'dark', 6); hull(m, [(-10, 8, 5.8, 0), (-18, 10.4, 6.8, 0), (-46, 10.8, 7, 0), (-53, 9, 6, 0)], n=6)
    m.prism([(-5, 0), (5, 0), (2.8, 38), (-2.8, 38)], 1.6, 'team', (0, 18, 4.9), (-3, 0, 0), .3); m.box((0, -30, 7.6), (13, 26, 3), 'hull', .5, top=.84); m.box((0, -30, 9.2), (9, 22, .7), 'plate', .2); bridge(m, (0, -26, 9.4), 2.1); plates(m, 7.6, 12, 54, 0, 9, 1.1, 5.4, seed=17); plates(m, 10.7, -50, -12, 0, 8, 1.2, 7, seed=18); top_plates(m, 7, 14, 24, 5.6, 2, 19)
    def side(s):
        m.box((s * 8.4, 0, 0), (4.6, 28, 5.6), 'lights', .5, top=.85); m.box((s * 10.6, 0, 0), (.8, 24, 1.2), 'team', .1); m.box((s * 15.4, -32, -1), (8, 26, 7), 'hull', .9, top=.78); m.box((s * 15.4, -18.6, -1), (6, 1, 4.6), 'dark', .2); m.box((s * 15.4, -32, 2.6), (5.2, 18, .5), 'team', .1); m.box((s * 12, -32, -1), (3, 18, 3), 'dark', .3); m.box((s * 3.6, 59, -.8), (1.4, 9, 1.8), 'dark', .2)
        for k in range(8): m.box((s * 10.8, -10.5 + k * 3, 0), (.5, 1.3, 4), 'metal', .1)
        m.prism([(0, 0), (9, -6), (9, -13), (0, -13)], .7, 'hull', (s * 19, -28, -1), (0, 0 if s > 0 else 180, 0), .15); m.box((s * 28, -37.5, -1), (.6, 8, 3), 'team', .1)
    both(side); m.greeble(-5, 5, -11, 12, 4.8, 60, 21, h=(.3, 2.2), w=(.6, 3)); m.greeble(-5, 5, -46, 46, -6.9, 70, 22, h=(.2, 1.6), w=(.7, 3.4)); [m.pipe([(x, 13, 5), (x, -11, 5.4)], .36, 'metal') for x in (-2.6, -1.4, 2.8)]
    for i, (x, y, z) in enumerate(((0, 42, 5.2), (0, 25, 6.0), (0, 8, 5.4), (-15.4, -27, 2.9), (15.4, -27, 2.9), (0, -41, 9.6))): sock(m, i, (x, y, z), k=3.0)
    m.socket('slot6', (-15.4, -45, -1), (0, 0, 1), 3.0); m.socket('slot7', (0, -53, 0), (0, 0, 1), 3.2); m.socket('slot8', (15.4, -45, -1), (0, 0, 1), 3.0); sock(m, 9, (0, -8, 5), k=2.4); sock(m, 10, (0, 0, -4.8), (0, 0, -1), 2.6); sock(m, 11, (0, 34, -5), (0, 0, -1), 3); sock(m, 12, (0, 18, -5.5), (0, 0, -1), 3); sock(m, 13, (0, -36, -7), (0, 0, -1), 3.4); sock(m, 14, (0, -20, -6.9), (0, 0, -1), 2.8); sock(m, 15, (0, 1, 5), k=2.2); return m
@model
def battleship():
    m = Model('battleship'); hull(m, [(100, 3, 2.4, -1), (94, 7.5, 5, -.8), (70, 11.5, 7.6, 0), (30, 13.5, 9, 0), (24, 12, 8, 0)], n=6.5, k=40); hull(m, [(26, 10, 7, 0), (-6, 10, 7.4, 0)], 'dark', 6.5, 40); hull(m, [(-4, 13, 9, 0), (-16, 17, 11, 0), (-78, 18, 11.6, 0), (-90, 14.5, 9.6, 0)], n=6.5, k=40)
    m.prism([(-8, 0), (8, 0), (4.4, 62), (-4.4, 62)], 2.6, 'team', (0, 34, 7.8), (-2.6, 0, 0), .5); m.box((0, -44, 13), (24, 56, 5), 'hull', .9, top=.84); m.box((0, -44, 16), (17, 44, 2.4), 'lights', .4, top=.92); bridge(m, (0, -40, 17), 3.4); plates(m, 12.6, 28, 92, 0, 12, 1.8, 8.6, seed=27); plates(m, 17.7, -86, -8, 0, 12, 2, 11, seed=28); top_plates(m, 12, 30, 48, 8.9, 3, 29); top_plates(m, 14, -86, -73, 11.6, 2, 30)
    def side(s):
        m.box((s * 14, 10, 0), (8, 40, 9), 'lights', .9, top=.85); m.box((s * 18, 10, 0), (1.2, 34, 1.8), 'team', .2); m.box((s * 25, -52, -1.4), (12, 44, 11), 'hull', 1.4, top=.78); m.box((s * 25, -29.4, -1.4), (9, 1.6, 7), 'dark', .3); m.box((s * 25, -52, 4.3), (8, 32, .8), 'team', .15); m.box((s * 19.4, -52, -1.4), (4, 32, 5), 'dark', .5); m.box((s * 6, 97, -.8), (2.4, 16, 3), 'dark', .3); m.box((s * 7.5, 60, 7.4), (3, 26, 1.6), 'plate', .3)
        for k in range(12): m.box((s * 18.4, -8 + k * 3.3, 0), (.8, 1.5, 6.4), 'metal', .15)
        m.prism([(0, 0), (12, -9), (12, -24), (0, -24)], 1.1, 'hull', (s * 31, -44, -1.4), (0, 0 if s > 0 else 180, 0), .25); m.box((s * 43, -61, -1.4), (1, 15, 5), 'team', .2)
    both(side); m.greeble(-8, 8, -5, 25, 7.2, 90, 31, h=(.5, 3.6), w=(.8, 4)); m.greeble(-9, 9, -80, 80, -11.2, 120, 32, h=(.3, 2.6), w=(1, 5)); m.greeble(-10, 10, -72, -56, 15.4, 24, 33, h=(.4, 2), w=(.8, 3)); [m.pipe([(x, 26, 7.4), (x, -5, 8)], .6, 'metal') for x in (-5, -3.4, 3, 5)]
    for i, (x, y, z) in enumerate(((0, 78, 7.2), (0, 58, 8.4), (0, 38, 9.4), (-14, 14, 4.8), (14, 14, 4.8), (-25, -42, 4.8), (25, -42, 4.8), (0, -66, 17.4), (0, 18, 7.8))): sock(m, i, (x, y, z), k=4.2)
    m.socket('slot9', (-25, -74, -1.4), (0, 0, 1), 4.4); m.socket('slot10', (-7.5, -90, 0), (0, 0, 1), 4); m.socket('slot11', (7.5, -90, 0), (0, 0, 1), 4); m.socket('slot12', (25, -74, -1.4), (0, 0, 1), 4.4); sock(m, 13, (-5, 2, 7.4), k=3.4); sock(m, 14, (5, 2, 7.4), k=3.4); sock(m, 15, (0, 6, -7.2), (0, 0, -1), 3.6)
    for i, y in ((16, 72), (17, 44), (18, -26), (19, -66)): sock(m, i, (0, y, -8.2 if y > 0 else -11.4), (0, 0, -1), 4.4)
    sock(m, 20, (0, -46, -11.6), (0, 0, -1), 4); sock(m, 21, (0, -14, 11), k=3.4); return m
@model
def platform():
    m = Model('platform'); m.cyl((0, 0, 0), 9, 6, 'hull', seg=8, bev=.6); m.cyl((0, 0, 3.4), 7, 1.2, 'team', 6, seg=8); m.cyl((0, 0, -3.6), 7, 2, 'dark', 5, seg=8); m.lattice((0, 0, -4), (0, 0, -20), 4, .3, 'metal', 6, 2); m.cyl((0, 0, -21), 3, 4, 'hull', 2.2, seg=8); m.greeble(-5, 5, -5, 5, 4, 26, 41, h=(.2, 1.2), w=(.5, 2))
    for k in range(4): a = TAU * k / 4 + TAU / 8; c, s = math.cos(a), math.sin(a); m.box((c * 15, s * 15, 0), (14, 4, 2.4), 'dark', .4, (0, 0, math.degrees(a))); m.box((c * 22, s * 22, 0), (6, 6, 5), 'hull', .6, (0, 0, math.degrees(a)), top=.85); m.box((c * 22, s * 22, 2.7), (4, 4, .4), 'team', .08, (0, 0, math.degrees(a))); sock(m, k if k < 4 else 0, (c * 22, s * 22, 2.9), k=2.6)
    m.sockets.pop(); both(lambda s: m.box((s * 10, 0, -16), (15, 5, .24), 'solar', .05)); sock(m, 3, (0, 0, 4), k=2.4); sock(m, 4, (0, 0, -5), (0, 0, -1), 2); sock(m, 5, (0, 6, 3.2), k=2.0); sock(m, 6, (0, -6, 3.2), k=2.0); return m
# ------------------------------------------------------------------ other civilizations: same slots, other shapes
SLOTS = {'interceptor': (14, 'WWERU'), 'corvette': (38, 'WWWEERDU'), 'frigate': (72, 'WWWWEERRDDUU'), 'cruiser': (120, 'WWWWWWEEERRDDDUU'), 'battleship': (200, 'WWWWWWWWWEEEERRRDDDDUU')}
def alien(style, kind):
    L, sl = SLOTS[kind]; m = Model(f'{style}_{kind}'); r = random.Random(hash((style, kind)) & 0xffff if False else len(kind) * 31 + ord(style[0])); W = L * .13; H = L * .085; k = L / 40; nE = sl.count('E'); eng = []; big = {'interceptor': 0, 'corvette': 1, 'frigate': 2, 'cruiser': 3, 'battleship': 4}[kind]
    if style == 'sarrakh':
        st = [(L * .50, W * .06, H * .06, -H * .5), (L * .40, W * .38, H * .34, -H * .3), (L * .22, W * .86, H * .78, 0), (0, W * 1.1, H * 1.1, H * .12), (-L * .22, W * .95, H * 1.0, H * .1), (-L * .40, W * .55, H * .6, 0), (-L * .47, W * .4, H * .42, 0)]; m.loft([ringpts(y, w, h, z, 2.2, 28) for y, w, h, z in st], 'bone')
        for i in range(5 + big * 3): t = i / (4 + big * 3); y = L * (.33 - .68 * t); q = math.sin(math.pi * (.15 + .75 * t)); m.ring((0, y, H * .06), W * 1.02 * q, L * .010, 'flesh', 'y', 26, 7, flat=1.0)
        def side(s):
            for i in range(2 + big): t = i / max(1, 1 + big); y = L * (.16 - .44 * t); sp = W * (3.1 - 1.1 * t) * (1 - .10 * big); m.pipe([(s * W * .7, y, 0), (s * sp * .62, y - L * .07, H * (.9 - t * 1.6)), (s * sp, y + L * .06, H * (.6 - t * 2.0)), (s * sp * .86, y + L * .27, H * (-.1 - t * 1.8))], L * .022, 'bone', 9, L * .002); m.pipe([(s * W * .75, y + L * .01, 0), (s * sp * .60, y - L * .055, H * (.92 - t * 1.6)), (s * sp * .93, y + L * .05, H * (.62 - t * 2.0))], L * .009, 'glow', 6, L * .003)
            m.pipe([(s * W * .3, L * .36, -H * .3), (s * W * .75, L * .50, -H * .5), (s * W * .30, L * .62, -H * .7)], L * .016, 'bone', 8, L * .001)
        both(side); [m.pipe([(0, L * (.12 - .14 * i), H * 1.0), (0, L * (.05 - .14 * i), H * (1.9 - .1 * i)), (0, L * (-.05 - .14 * i), H * (2.2 - .15 * i))], L * .014, 'flesh', 7, L * .001) for i in range(3 + big)]; m.ball((0, L * .33, H * .28), W * .34, 'glow', (1, 1.9, .5), 18); mount = lambda x, y, up: (x * W * .92, y * L, H * (1.02 if up else -.85))
    elif style == 'drovane':
        m.box((0, 0, 0), (W * 1.1, L * .74, H * 1.3), 'rust', k * .2); m.box((W * .15, L * .40, -H * .1), (W * .9, L * .18, H * 1.0), 'dark', k * .2, top=.8); m.box((-W * .5, L * .22, H * .3), (W * .9, L * .30, H * 1.1), 'plate', k * .2); m.prism([(-W * .7, 0), (W * .6, 0), (W * .3, L * .2), (-W * .1, L * .24)], H * .9, 'team', (0, L * .36, H * .1), bev=k * .1)
        for i in range(7 + big * 6): s = r.choice((-1, 1)); y = r.uniform(-.36, .34) * L; m.box((s * W * r.uniform(.6, 1.2), y, r.uniform(-.6, .7) * H), (W * r.uniform(.3, .7), L * r.uniform(.06, .16), H * r.uniform(.4, 1)), r.choice(('rust', 'plate', 'sheet', 'dark', 'team')), k * .08, (r.uniform(-4, 4), r.uniform(-4, 4), r.uniform(-5, 5)))
        for i in range(3 + big): a = r.uniform(-.3, .4) * L; s = r.choice((-1, 1)); m.pipe([(s * W * .5, a, H * .5), (s * W * 1.9, a + L * .06, H * .9), (s * W * 2.2, a + L * .20, H * .7)], L * .010, 'metal', 6, L * .002)
        m.greeble(-W * .5, W * .5, -L * .34, L * .3, H * .65, 16 + big * 12, 51, ('rust', 'metal', 'dark'), (k * .15, k * .9), (k * .3, k * 1.3)); m.lattice((-W * .9, -L * .1, H * .8), (-W * .9, -L * .1, H * 2.6), k * .8, k * .06, 'metal', 5, k * .3); [m.cyl((W * 1.15, L * (.02 - .15 * i), -H * .2), W * .3, L * .12, 'sheet', axis='y', seg=16) for i in range(3)]; m.box((-W * .3, L * .28, H * 1.0), (W * .5, L * .05, H * .3), 'warm', k * .05); mount = lambda x, y, up: (x * W * .8, y * L, H * (.86 if up else -.7))
    elif style == 'ommi':
        n = 3 + (big > 1) + (big > 3); z = [(0, L * (.30 - .62 * i / (n - 1)), W * (1.25 - .16 * i)) for i in range(n)]
        for i, (x, y, R) in enumerate(z): m.ball((0, y, 0), R, 'hull', (1.0, 1.12, .72), 36); m.ring((0, y, 0), R * 1.0, R * .12, 'team', 'z', 48, 10); m.ball((0, y, R * .45), R * .52, 'glass', (1, 1.1, .7), 28); m.ring((0, y, -R * .4), R * .7, R * .06, 'glow', seg=40)
        m.cyl((0, 0, 0), W * .42, L * .74, 'metal', axis='y', seg=24); both(lambda s: [m.pipe([(s * W * .5, L * .22, 0), (s * W * 1.9, L * .05, 0), (s * W * 1.9, -L * .2, 0), (s * W * .5, -L * .34, 0)], L * .017, 'hull', 12)] + [m.ball((s * W * 1.9, y * L, 0), W * .42, 'hull', (1, 1.5, .8), 22) for y in (.05, -.2)] + [m.ball((s * W * 1.9, .13 * L, 0), W * .22, 'warm', seg=14)]); mount = lambda x, y, up: (x * W * .9, y * L, H * (1.0 if up else -.95))
    else:  # lumen
        gem = lambda c, w, l0, l1, mat, tw=0, n=6: m.loft([[(c[0] + 1e-3 * math.cos(TAU * i / n), c[1] + l1, c[2] + 1e-3 * math.sin(TAU * i / n)) for i in range(n)], [(c[0] + w * math.cos(TAU * i / n + tw), c[1] + l1 * .25, c[2] + w * .8 * math.sin(TAU * i / n + tw)) for i in range(n)], [(c[0] + w * .8 * math.cos(TAU * i / n + tw), c[1] - l0 * .5, c[2] + w * .66 * math.sin(TAU * i / n + tw)) for i in range(n)], [(c[0] + .3 * w * math.cos(TAU * i / n + tw), c[1] - l0, c[2] + .3 * w * math.sin(TAU * i / n + tw)) for i in range(n)]], mat)
        gem((0, 0, 0), W * .95, L * .46, L * .50, 'pearl'); gem((0, L * .02, H * .55), W * .5, L * .3, L * .36, 'crystal'); both(lambda s: [gem((s * W * 1.5, -L * .10, 0), W * .36, L * .26, L * .34, 'pearl', .3), gem((s * W * 2.3, -L * .2, -H * .2), W * .20, L * .16, L * .26, 'crystal', .3)]); m.ring((0, -L * .06, 0), W * 1.9, L * .011, 'brass', 'y', 64, 8); m.ring((0, L * .16, 0), W * 1.45, L * .008, 'brass', 'y', 64, 8)
        for i in range(1 + big): gem((0, L * (.1 - .16 * i), -H * .7), W * .22, L * .12, L * .16, 'crystal')
        mount = lambda x, y, up: (x * W * .62, y * L, H * (.98 if up else -.92))
    sc = {0: .62, 1: 1.0, 2: 1.8, 3: 2.8, 4: 4.0}[big]; ws = sl.count('W'); wi = ei = oi = 0; others = [c for c in sl if c not in 'WE']
    for i, c in enumerate(sl):
        if c == 'W': row = wi // 2; x = (-1 if wi % 2 == 0 else 1) * (.55 if ws - wi > 1 or wi % 2 else 0); sock(m, i, mount(x, .26 - .52 * row / max(1, (ws - 1) // 2) if ws > 2 else .1, True), k=sc); wi += 1
        elif c == 'E': x = 0 if nE == 1 else (ei / (nE - 1) * 2 - 1); m.socket(f'slot{i}', (x * W * .95, -L * (.44 if style != 'drovane' else .37), 0), (0, 0, 1), sc * 1.05); ei += 1
        else: sock(m, i, mount(0, .26 - .6 * oi / max(1, len(others) - 1), False), (0, 0, -1), sc * .85); oi += 1
    return m
for st in ('sarrakh', 'drovane', 'ommi', 'lumen'):
    for k in SLOTS: MODELS[f'{st}_{k}'] = lambda st=st, k=k: alien(st, k)
# ------------------------------------------------------------------ components: base at the origin, z up, forward y; engines look backwards from their front face
def comp(f): MODELS['c_' + f.__name__] = lambda: (lambda m: (f(m), m)[1])(Model('c_' + f.__name__)); return f
def mount(m, r=.9): m.cyl((0, 0, .12), r, .3, 'dark', r * .9, seg=24); m.part('turret', (0, 0, .25))
@comp
def autocannon(m): mount(m); m.box((0, -.1, .7), (1.3, 1.5, .8), 'hull', .12, top=.8); both(lambda s: [m.cyl((s * .3, 1.5, .72), .09, 2.2, 'metal', axis='y', seg=12), m.cyl((s * .3, 2.5, .72), .14, .35, 'dark', axis='y', seg=12), m.box((s * .75, -.1, .65), (.2, 1, .5), 'dark', .04)]); m.box((0, -.1, 1.13), (.7, .8, .08), 'team', .02)
@comp
def missile(m): mount(m); m.box((0, 0, .95), (1.9, 2, 1.2), 'hull', .1, (14, 0, 0)); [m.cyl((x * .56, 1.02 - z * .13, 1.2 + z * .5), .22, .25, 'black', axis='y', seg=14, rot=(14, 0, 0)) for x in (-1, 0, 1) for z in (-.5, .5)]; [m.cyl((x * .56, 1.06 - z * .13, 1.21 + z * .5), .12, .3, 'red', .02, 'y', 10, rot=(14, 0, 0)) for x in (-1, 0, 1) for z in (-.5, .5)]; m.box((0, -.2, 1.62), (1.92, .5, .06), 'team', .01, (14, 0, 0))
@comp
def pointdef(m): mount(m, .7); m.ball((0, 0, .5), .62, 'hull', cut=0); [m.cyl((.11 * math.cos(a), 1.0, .7 + .11 * math.sin(a)), .045, 1.5, 'metal', axis='y', seg=8) for a in [TAU * k / 6 for k in range(6)]]; m.cyl((0, .5, .7), .2, .4, 'dark', axis='y', seg=14); m.box((.0, -.2, 1.15), (.25, .3, .3), 'glow', .04)
@comp
def beam(m): mount(m); m.box((0, -.2, .75), (1.1, 1.5, .9), 'hull', .14, top=.8); m.cyl((0, 1.1, .78), .26, 1.6, 'dark', axis='y'); [m.ring((0, .7 + k * .42, .78), .36, .07, 'brass', 'y', 20, 8) for k in range(3)]; m.ball((0, 1.95, .78), .22, 'glow'); m.box((0, -.2, 1.22), (.6, .9, .08), 'team', .02)
@comp
def railgun(m): mount(m, 1); m.box((0, -.5, .8), (1.3, 1.8, 1), 'hull', .14, top=.8); both(lambda s: m.box((s * .17, 2.1, .85), (.12, 4, .36), 'metal', .03)); m.box((0, 2.1, .85), (.16, 3.8, .08), 'glow', .01); [m.box((0, .8 + k * .8, .85), (.68, .2, .56), 'dark', .04) for k in range(4)]; m.box((0, -.5, 1.33), (.7, 1, .08), 'team', .02)
@comp
def torpedo(m): mount(m, 1.1); both(lambda s: [m.cyl((s * .6, .4, .9), .52, 3.2, 'hull', axis='y', seg=20), m.cyl((s * .6, 2.02, .9), .38, .1, 'black', axis='y', seg=18), m.ball((s * .6, 1.95, .9), .27, 'red'), m.ring((s * .6, 1.1, .9), .54, .05, 'team', 'y', 24, 6)]); m.box((0, .2, .6), (.9, 1.8, .6), 'dark', .1)
@comp
def plasma(m): mount(m, 1); m.ball((0, -.3, .9), .85, 'hull', (1, 1.25, .8)); m.cyl((0, 1.2, .9), .42, 1.7, 'dark', .30, 'y', 22); [m.ring((0, .7 + k * .38, .9), .47 - k * .03, .08, 'glow', 'y', 22, 8) for k in range(4)]; m.cyl((0, 2.15, .9), .36, .3, 'metal', axis='y'); both(lambda s: m.cyl((s * .85, -.3, .7), .24, 1.2, 'metal', axis='y', seg=14))
@comp
def lance(m): mount(m, 1.2); m.box((0, -.7, 1), (1.7, 2.4, 1.3), 'hull', .2, top=.8); [m.box((.62 * math.cos(a), 2.6, 1 + .62 * math.sin(a)), (.18, 4.6, .18), 'metal', .03) for a in [TAU * k / 4 + TAU / 8 for k in range(4)]]; m.cyl((0, 2.4, 1), .14, 4.6, 'glow', axis='y', seg=12); [m.ring((0, 1 + k * 1.1, 1), .74, .09, 'dark', 'y', 24, 8) for k in range(4)]; m.box((0, -.7, 1.68), (.9, 1.4, .08), 'team', .02)
def bell(m, x, z, r, l, mat='metal', glow='glow'): q = lambda y, k: [(x + math.cos(a) * r * k, y, z + math.sin(a) * r * k) for a in [TAU * i / 26 for i in range(26)]]; m.loft([q(0, .45), q(-l * .15, .42), q(-l * .4, .7), q(-l * .75, .92), q(-l, 1.0)], mat, False); m.loft([q(-l, .95), q(-l * .7, .85), q(-l * .3, .5), q(-l * .25, .02)], glow, False)
@comp
def chemical(m): m.box((0, .1, 0), (2, .8, 2), 'dark', .15); [bell(m, x, z, .56, 1.5) for x, z in ((-.62, -.5), (.62, -.5), (0, .6))]; [m.pipe([(x, .2, z), (x * 1.5, -.3, z * 1.4), (x * 1.1, -.5, z)], .07, 'rust', 6) for x, z in ((-.62, -.5), (.62, -.5), (0, .6))]
@comp
def iondrive(m): m.box((0, -.4, 0), (2.4, 1.8, 2), 'hull', .2); m.box((0, -1.32, 0), (2.0, .2, 1.6), 'dark', .06); m.box((0, -1.42, 0), (1.7, .1, 1.3), 'glow', .03); [m.box((-.85 + k * .34, -1.5, 0), (.07, .1, 1.36), 'metal', .01) for k in range(6)]; [m.box((0, -1.5, -.4 + k * .4), (1.76, .08, .06), 'metal', .01) for k in range(3)]; m.box((0, -.4, 1.04), (1.4, 1, .1), 'team', .03)
@comp
def torch(m): m.cyl((0, .1, 0), 1.0, 1.2, 'dark', axis='y'); bell(m, 0, 0, 1.3, 2.6); [m.ring((0, -.5 - k * .55, 0), .82 + k * .16, .11, 'brass', 'y', 30, 8) for k in range(4)]; [m.pipe([(math.cos(a) * 1.0, .4, math.sin(a) * 1.0), (math.cos(a) * 1.35, -.9, math.sin(a) * 1.35), (math.cos(a) * 1.3, -2.3, math.sin(a) * 1.3)], .08, 'metal', 6) for a in [TAU * k / 6 for k in range(6)]]
@comp
def fuelcell(m): [m.cyl((x * .55, 0, .5), .42, 2.4, 'hull', axis='y', seg=20, bev=.14) for x in (-1, 1)]; m.box((0, 0, .3), (1.6, 1.6, .5), 'dark', .08); m.box((0, 0, 1.0), (.3, 1.2, .1), 'glow', .02)
@comp
def pile(m): m.cyl((0, 0, .9), .75, 2.2, 'metal', axis='y'); [m.box((0, -1 + k * .28, .95), (2.3, .07, 1.5), 'dark', .02) for k in range(8)]; m.box((0, 0, .3), (1.6, 2, .5), 'hull', .08); m.box((0, 1.15, .95), (.6, .1, .6), 'glow', .02)
@comp
def fusioncore(m): m.box((0, 0, .25), (2, 2, .5), 'dark', .1); m.ring((0, 0, .95), .85, .36, 'hull', seg=36, sub=14); m.ring((0, 0, .95), .85, .39, 'glow', seg=36, sub=14, flat=.16); [m.box((.95 * math.cos(a), .95 * math.sin(a), .9), (.75, .2, 1), 'dark', .05, (0, 0, math.degrees(a))) for a in [TAU * k / 6 for k in range(6)]]; m.cyl((0, 0, 1.0), .3, 1.3, 'brass')
@comp
def antimattercore(m): m.box((0, 0, .25), (2, 2.2, .5), 'dark', .1); m.ball((0, 0, 1.35), .62, 'glow'); [m.ring((0, 0, 1.35), 1.0, .08, 'brass', ax, 36, 8, (0, 0, 45 if ax != 'z' else 0)) for ax in 'xyz']; [m.box((x, y, .8), (.24, .24, 1.1), 'hull', .04) for x in (-.8, .8) for y in (-.8, .8)]
@comp
def plate(m): [m.box((x * .95, y * 1.1, .14), (.9, 1.05, .28), 'plate', .07, top=.9) for x in (-1, 0, 1) for y in (-1, 0, 1)]
@comp
def deflector(m): m.cyl((0, 0, .2), 1, .4, 'dark'); m.cyl((0, 0, .5), .8, .3, 'hull', .5); [m.ring((0, 0, .55 + k * .22), .85 - k * .2, .06, 'glow', seg=28, sub=6) for k in range(3)]; m.ball((0, 0, 1.15), .2, 'glow')
@comp
def reactive(m): [m.box((x * .66 + (.33 if y % 2 else 0) - .33, y * .56 - 1.1, .2), (.6, .5, .4), 'dark' if (x + y) % 3 else 'team', .08, top=.8) for x in (-1, 0, 1, 2) for y in range(5)]; m.box((0, 0, .05), (2.9, 3, .1), 'plate', .03)
@comp
def phase(m): m.cyl((0, 0, .25), 1.1, .5, 'dark', .9); [m.pipe([(1.0 * math.cos(a), 1.0 * math.sin(a), .4), (1.3 * math.cos(a), 1.3 * math.sin(a), 1), (.6 * math.cos(a), .6 * math.sin(a), 1.6)], .11, 'hull', 8, .05) for a in [TAU * k / 5 for k in range(5)]]; m.ball((0, 0, 1.1), .42, 'glow'); m.ring((0, 0, 1.1), .8, .05, 'glow', seg=30, sub=6)
@comp
def scanner(m): m.cyl((0, 0, .3), .4, .6, 'dark'); m.part('spin', (0, 0, .6)); m.ball((0, .32, 1.5), 1.1, 'hull', (1, .32, 1), 26, (26, 0, 0)); m.pipe([(0, .3, 1.5), (0, 1.3, 2)], .05, 'metal'); m.ball((0, 1.3, 2), .1, 'glow'); m.box((0, 0, .9), (.3, .4, .9), 'metal', .05)
@comp
def colony(m): m.cyl((0, 0, .6), 1.5, 1.2, 'hull', 1.4, seg=36); m.ball((0, 0, 1.2), 1.32, 'glass', (1, 1, .75), 32, cut=0); m.ring((0, 0, 1.2), 1.36, .09, 'team', seg=40); [m.box((.6 * math.cos(a), .6 * math.sin(a), 1.4), (.35, .35, .5 + .3 * (k % 2)), 'windows', .03) for k, a in enumerate([TAU * k / 5 for k in range(5)])]; [m.box((1.48 * math.cos(a), 1.48 * math.sin(a), .5), (.3, .5, 1), 'dark', .06, (0, 0, math.degrees(a))) for a in [TAU * k / 6 for k in range(6)]]
@comp
def warpdrive(m): m.box((0, 0, .3), (.8, 2.6, .5), 'dark', .1); [m.ring((0, -1 + k * 1.0, 1.1), .8, .13, 'brass' if k % 2 else 'hull', 'y', 34, 10) for k in range(3)]; m.cyl((0, 0, 1.1), .18, 3, 'glow', axis='y', seg=14)
@comp
def repair(m): m.box((0, 0, .4), (1.7, 1.7, .8), 'hull', .12); m.box((0, 0, .84), (1.2, 1.2, .1), 'black', .02); [m.pipe([(s * .7, .2, .8), (s * 1.3, .5, 1.5), (s * 1.1, 1.4, 1.3)], .09, 'warnpaint', 8) for s in (-1, 1)]; m.ball((0, 0, 1.2), .28, 'warnpaint'); m.box((0, .3, 1.2), (.3, .1, .1), 'glow', .02)
@comp
def targeting(m): m.cyl((0, 0, .25), .6, .5, 'dark'); m.lattice((0, 0, .5), (0, 0, 2.2), .5, .04, 'metal', 4, .25); m.box((0, .1, 2.4), (.7, .5, .5), 'hull', .08); m.cyl((0, .45, 2.4), .16, .3, 'glow', axis='y', seg=16); m.box((0, 0, 2.75), (1.4, .1, .1), 'metal', .02)
@model
def rocketmissile(): m = Model('rocketmissile'); m.cyl((0, 0, 0), .16, 1.5, 'hull', axis='y', seg=12); m.cyl((0, .95, 0), .16, .5, 'red', .02, 'y', 12); [m.box((.2 * math.cos(a), -.6, .2 * math.sin(a)), (.26 if abs(math.cos(a)) > .5 else .03, .35, .03 if abs(math.cos(a)) > .5 else .26), 'dark', .005) for a in [TAU * k / 4 for k in range(4)]]; return m
@model
def shipyard():
    m = Model('shipyard'); m.lattice((0, -50, 12), (0, 50, 12), 7, .5, 'metal', 14)
    for y in (-42, -14, 14, 42):
        m.lattice((0, y, 12), (-26, y, 12), 4, .3, 'metal', 6); m.lattice((0, y, 12), (26, y, 12), 4, .3, 'metal', 6)
        for s in (-1, 1): m.lattice((s * 26, y, 13), (s * 26, y, -14), 3.4, .3, 'metal', 6); m.box((s * 26, y, 14), (6, 6, 4), 'hull', .5); m.box((s * 26, y, 16.2), (4, 4, .5), 'team', .1); m.box((s * 25.6, y, -14), (4, 4, 3), 'dark', .4); m.box((s * 23.4, y, -14), (.3, 2.4, 1.2), 'warm', .05)
    both(lambda s: [m.box((s * 26, 0, 13), (3, 80, 2.4), 'hull', .3), m.box((s * 26, 0, -14), (2.4, 80, 2), 'dark', .3), m.box((s * 27.6, 0, 13), (.2, 70, .7), 'warm', .02), m.box((s * 48, -20, 13), (26, 14, .4), 'solar', .05), m.box((s * 48, 20, 13), (26, 14, .4), 'solar', .05), m.cyl((s * 34, 0, 13), .7, 14, 'metal', axis='x')])
    m.cyl((0, -62, 12), 11, 16, 'hull', axis='y', seg=40, bev=1); m.cyl((0, -62, 12), 11.3, 3, 'team', axis='y', seg=40); m.cyl((0, -62, 12), 11.15, 9, 'windows', axis='y', seg=40, bev=0); m.cyl((0, -72, 12), 7, 6, 'dark', 5, 'y', 32); m.greeble(-5, 5, -40, 40, 15.6, 40, 61, h=(.5, 2.4), w=(.8, 3)); m.part('spin', (0, -84, 12)); m.ring((0, -84, 12), 24, 2.6, 'lights', 'y', 64, 14); m.ring((0, -84, 12), 24, 2.7, 'team', 'y', 64, 14, flat=.25); [m.pipe([(0, -84, 12), (math.cos(a) * 24, -84, 12 + math.sin(a) * 24)], .9, 'metal', 10) for a in [TAU * k / 6 for k in range(6)]]; m.cyl((0, -84, 12), 4, 14, 'hull', axis='y', seg=32); m.part('body'); return m
@model
def colonybase():
    m = Model('colonybase'); [(m.cyl((x, y, .4), R * 1.08, .8, 'concrete', seg=40), m.ball((x, y, .7), R, 'glass', (1, 1, .7), 36, cut=0), m.ring((x, y, .8), R * 1.02, .14, 'team', seg=44)) for x, y, R in ((0, 0, 5), (8.5, 2.5, 3.2), (-6.5, 6, 3.6), (1.5, -8.5, 2.8))]; [m.pipe([(0, 0, .8), (x, y, .8)], .8, 'hull', 12) for x, y in ((8.5, 2.5), (-6.5, 6), (1.5, -8.5))]; r = random.Random(3); [m.box((r.gauss(0, 1.8), r.gauss(0, 1.8), 1.2), (.9, .9, r.uniform(1.6, 4.6)), 'windows', .05) for _ in range(9)]; m.lattice((-7, -4, 0), (-7, -4, 9), 1, .08, 'metal', 6, .4); [m.box((6 + k * 2.6, -6, .9), (2.2, 3.6, .12), 'solar', .02, (24, 0, 0)) for k in range(4)]; return m
@model
def hivestation():
    m = Model('hivestation'); m.ball((0, 0, 0), 14, 'bone', (1, 1, 1.4), 36); r = random.Random(6)
    for k in range(18): a = TAU * k / 18 * 3.1; z = -16 + k * 1.9; R = 12; c, s = math.cos(a), math.sin(a); m.pipe([(c * R * .7, s * R * .7, z), (c * R * 1.8, s * R * 1.8, z + 5), (c * R * 2.5, s * R * 2.5, z + 16)], 1.7, 'bone', 9, .08); m.pipe([(c * R * .8, s * R * .8, z + 1), (c * R * 1.75, s * R * 1.75, z + 6)], .5, 'glow', 6, .2)
    m.ball((0, 0, 0), 14.2, 'flesh', (1, 1, .5), 30); m.ball((0, 0, 21), 3, 'glow'); return m
@model
def tradestation():
    m = Model('tradestation'); m.cyl((0, 0, 0), 5, 26, 'hull', seg=32); [(m.ring((0, 0, z), R, 2.2, 'lights', seg=56, sub=14), m.ring((0, 0, z), R, 2.3, 'team', seg=56, sub=14, flat=.2), [m.pipe([(0, 0, z), (math.cos(a) * R, math.sin(a) * R, z)], .7, 'metal', 8) for a in [TAU * k / 5 for k in range(5)]]) for z, R in ((6, 17), (-5, 13))]; m.ball((0, 0, 14), 5, 'glass', cut=0); m.cyl((0, 0, -16), 2, 8, 'dark'); m.ball((0, 0, -20), 2.2, 'glow'); return m
@model
def ancientring():
    """What somebody left behind: eleven curved stones in a circle, one of them broken, around a thin ring that still turns."""
    m = Model('ancientring'); r = random.Random(41); n = 11; R0, R1 = 47., 60.
    for k in range(n):
        a0 = TAU * k / n + .035; a1 = TAU * (k + 1) / n - .035; broken = k == 7
        if broken: a1 = a0 + (a1 - a0) * .42
        out = r.uniform(-1.2, 1.8); d = 13 + r.uniform(-1.2, 1.2); q = [a0 + (a1 - a0) * i / 7 for i in range(8)]
        def P(a, R, y): return (math.cos(a) * (R + out), y, math.sin(a) * (R + out))
        jag = lambda i: (r.uniform(-2.2, 2.2) if broken and i == 7 else 0)
        rings = [[P(a, R0 + 1.6, -d / 2), P(a, R0, -d / 2 + 2), P(a, R0, d / 2 - 2), P(a, R0 + 1.6, d / 2), P(a, R1 - 2.4 + jag(i), d / 2 - .8), P(a, R1 + jag(i), d / 2 - 4), P(a, R1 + jag(i), -d / 2 + 4), P(a, R1 - 2.4 + jag(i), -d / 2 + .8)] for i, a in enumerate(q)]
        m.loft(rings, 'rock', True, .5)
        for s in (-1, 1): # grooves with a last bit of light, and signs nobody can read
            y = s * (d / 2 - .15); m.pipe([(math.cos(a) * (R0 + 4 + out), y, math.sin(a) * (R0 + 4 + out)) for a in q[1:-1 if not broken else -3]], .32, 'glow' if k in (0, 1, 2, 5, 9) else 'black', 6, 1.)
            for j in range(1 if broken else 4):
                a = a0 + (a1 - a0) * (.2 + .2 * j); c = R0 + 8 + out; m.box((math.cos(a) * c, y, math.sin(a) * c), (1.0, .5, r.choice((2.6, 3.6, 1.6))), 'brass' if (k + j) % 3 else 'glow', .08, rot=(0, 90 - math.degrees(a), 0)); m.box((math.cos(a + .02) * (c + r.uniform(-1.5, 1.5)), y, math.sin(a + .02) * (c + r.uniform(-1.5, 1.5))), (1.6, .5, .5), 'brass', .05, rot=(0, 90 - math.degrees(a), 0))
    for k in range(26): # what broke off drifts along
        a = TAU * 7.5 / n + r.uniform(.02, .26); R = r.uniform(46, 66); z = r.uniform(.5, 2.4); m.box((math.cos(a) * R, r.uniform(-9, 9), math.sin(a) * R), (z, z * r.uniform(.6, 1.3), z * r.uniform(.6, 1.4)), 'rock', .2, rot=(r.uniform(0, 90), r.uniform(0, 90), r.uniform(0, 90)))
    m.part('spin'); m.ring((0, 0, 0), 43, .9, 'brass', 'y', 110, 8, flat=1.6); m.ring((0, 0, 0), 41.6, .35, 'glow', 'y', 110, 6)
    for k in range(22): a = TAU * k / 22; m.box((math.cos(a) * 43, 0, math.sin(a) * 43), (1.6, 3.4, 1.1), 'brass' if k % 2 else 'dark', .12, rot=(0, 90 - math.degrees(a), 0))
    return m
@model
def barge():
    """A working ship: a cabin, a long frame with room for holds on both sides, and a big nose for the drill."""
    m = Model('barge'); m.lattice((0, 11, 0), (0, -11, 0), 2.4, .2, 'metal', 11); m.box((0, 0, 0), (1.1, 21, 1.1), 'dark', .1); m.box((0, 13.0, .4), (5.6, 5.0, 4.6), 'hull', .5, top=.84, topy=.8); m.box((0, 13.4, 2.9), (3.6, 3.0, 1.6), 'hull', .25, top=.8); m.box((0, 14.75, 3.05), (3.0, .5, .8), 'glass', .06, (-14, 0, 0)); m.box((0, 13.0, 3.85), (2.6, 2.2, .24), 'team', .05); m.box((0, 11.2, .4), (5.9, .8, 4.9), 'warnpaint', .1); m.box((0, 15.9, -.7), (3.2, 1.6, 2.2), 'dark', .2)
    m.cyl((0, 17.2, -.7), 1.2, 1.6, 'metal', axis='y', seg=28); m.box((0, -12.6, 0), (6.6, 4.6, 5.0), 'hull', .5, top=.86); m.box((0, -10.1, 0), (6.9, .7, 5.3), 'team', .1); m.box((0, -15.2, 0), (4.2, 1.2, 3.4), 'dark', .2)
    both(lambda s: [m.cyl((s * 4.2, -13, -.6), 1.25, 5.2, 'metal', axis='y', seg=24, bev=.3), m.ring((s * 4.2, -12, -.6), 1.28, .09, 'warnpaint', 'y', sub=6), m.box((s * 3.0, 6.4, 0), (4.6, .5, .5), 'metal', .06), m.box((s * 3.0, -5.6, 0), (4.6, .5, .5), 'metal', .06), m.box((s * 5.1, .4, -.05), (.4, 13.6, .4), 'metal', .05), m.pipe([(s * 2.4, 11.6, -1.8), (s * 4.4, 13.5, -2.8), (s * 4.0, 16.4, -3.2)], .16, 'warnpaint', 8), m.box((s * 2.9, 13.4, 1.0), (.12, 1.8, .6), 'warm', .02), m.box((s * 3.4, -12.6, 1.2), (.14, 3, .7), 'windows', .02)])
    m.greeble(-2.4, 2.4, -14.2, -11, 2.5, 12, 13, h=(.2, .9), w=(.3, 1.1)); m.greeble(-1.6, 1.6, 10.4, 11.8, 2.8, 5, 14, h=(.2, .6)); m.lattice((1.6, 12.2, 3.9), (1.6, 12.2, 6.6), .4, .05, 'metal', 4, .15); m.ball((1.6, 12.2, 6.8), .14, 'red')
    m.socket('slot0', (0, -15.8, 0), (0, 0, 1), 1.5); sock(m, 1, (0, -8.4, 1.0), k=1.05); m.socket('slot2', (0, 18.0, -1.83), (0, 0, 1), 1.5); m.socket('slot3', (-2.95, .4, -1.85), (0, 0, 1), 4.1); m.socket('slot4', (2.95, .4, -1.85), (0, 0, 1), 4.1); return m
@model
def asteroids():
    """A piece of an asteroid field: a few mountains and a lot of gravel."""
    from mathutils import noise as N; m = Model('asteroids'); r = random.Random(23)
    def stone(c, s, mat, sub=3):
        bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=1); q = V((r.uniform(0, 50), r.uniform(0, 50), r.uniform(0, 50))); sc = (r.uniform(.8, 1.35), r.uniform(.7, 1.1), r.uniform(.6, 1.0))
        for v in bm.verts:
            p = v.co.normalized(); d = 1 + .55 * N.noise(p * 1.1 + q) + .22 * N.noise(p * 2.9 + q); k = N.cell_vector(p * 1.6 + q); d -= .18 * abs(p.dot(k - V((.5, .5, .5)))); v.co = V((c[0] + p.x * d * s * sc[0], c[1] + p.y * d * s * sc[1], c[2] + p.z * d * s * sc[2]))
        m._add(bm, mat)
    big = [((0, 0, 0), .42, 'rock'), ((.95, .35, .12), .24, 'ore'), ((-.8, .55, -.1), .27, 'rock'), ((-.35, -.95, .15), .2, 'rock'), ((.65, -.8, -.12), .17, 'ore'), ((1.45, -.3, 0), .13, 'rock'), ((-1.4, -.35, .08), .16, 'ore')]
    for c, s, mat in big: stone(c, s, mat, 4)
    for k in range(70): a = r.uniform(0, TAU); R = r.uniform(.45, 2.0); stone((math.cos(a) * R, math.sin(a) * R, r.gauss(0, .16)), r.choice((.03, .04, .05, .07, .09)), r.choice(('rock', 'rock', 'ore')), 2)
    for c, s in (((.18, -.3, .3), .06), ((-.7, .4, .13), .05), ((.92, .2, .3), .045)): stone(c, s, 'crystal', 2)
    return m
@comp
def drill(m):
    z = .75; m.box((0, .1, .35), (.9, .7, .7), 'dark', .1); m.cyl((0, .1, z), .95, .6, 'dark', axis='y', seg=28); m.cyl((0, .6, z), .72, .6, 'metal', axis='y', seg=28); m.part('spin', (0, .9, z)); m.cyl((0, 1.5, z), .74, 1.5, 'metal', .34, 'y', 28); m.cyl((0, 2.6, z), .34, .9, 'metal', .03, 'y', 20)
    for k in range(3): m.pipe([(math.cos(TAU * (k / 3 + i / 9)) * (.80 - .068 * i), .85 + i * .23, z + math.sin(TAU * (k / 3 + i / 9)) * (.80 - .068 * i)) for i in range(10)], .11, 'warnpaint' if k == 0 else 'dark', 7, .05)
@comp
def hold(m):
    for k, mat in enumerate(('hull', 'team', 'hull')): m.box((0, -1.02 + k * 1.02, .45), (.9, .97, .9), mat, .06); [m.box((0, -1.02 + k * 1.02 + q, .45), (.93, .055, .93), 'dark', .01) for q in (-.29, 0, .29)]
    m.box((0, 0, .915), (.25, 3.0, .04), 'plate', .01); m.box((0, 0, -.015), (.25, 3.0, .04), 'plate', .01)
@comp
def starplate(m): [m.prism([(-.62, -.5), (.62, -.5), (.44, .5), (0, .72), (-.44, .5)], .3, 'pearl' if (x + y) % 2 else 'plate', (x * 1.0, y * 1.02 - 1.0, .22 + .06 * ((x + y) % 2)), bev=.05) for x in (-1, 0, 1) for y in range(3)]; m.box((0, 0, .05), (3.1, 3.2, .1), 'dark', .03); [m.box((x, 0, .3), (.06, 2.9, .1), 'glow', .01) for x in (-.5, .5)]
@comp
def lattice(m):
    m.cyl((0, 0, .25), 1.15, .5, 'dark', .95); m.ball((0, 0, 1.25), .34, 'crystal', (1, 1, 1.3), 6); [m.ring((0, 0, 1.25), .95 + .0 * k, .05, 'brass', 'z', 40, 6, (k * 60 + 30, 0, k * 60)) for k in range(3)]; [m.pipe([(math.cos(a) * .9, math.sin(a) * .9, .45), (math.cos(a) * 1.15, math.sin(a) * 1.15, 1.25), (math.cos(a) * .5, math.sin(a) * .5, 2.0)], .06, 'glow', 6) for a in [TAU * k / 6 for k in range(6)]]
if __name__ == '__main__':
    names = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    for n, f in MODELS.items():
        if not names or n in names or any(q.endswith('*') and n.startswith(q[:-1]) for q in names): f().write()
