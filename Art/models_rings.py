"""The door on the Moon, the Great Ring, the people who go through, and what they bring home."""
import sys, os, math, random; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mlib import *
from signs import SIGNS
MODELS = {}
def model(f): MODELS[f.__name__] = f; return f
cs = lambda a, r=1: (math.cos(a) * r, math.sin(a) * r)
def sign(m, k, c, size, y, r=.05, mat='glow'):
    """a sign on an upright face, c = its middle"""
    for s in SIGNS[k]: m.pipe([(c[0] + (x - .5) * size, y, c[1] + (z - .5) * size) for x, z in s], r, mat, 6)
@model
def door():
    """Eleven curved stones around an opening of fourteen metres, a thin ring that turns, and steps worn down by feet nobody has seen."""
    m = Model('door'); r = random.Random(8); n = 11; R0, R1, Z = 7.0, 10.2, 8.6
    for k in range(n):
        a0 = TAU * k / n + TAU / 4 - TAU / 22 + .03; a1 = a0 + TAU / n - .06; out = r.uniform(-.12, .22); d = 3.0 + r.uniform(-.2, .25); q = [a0 + (a1 - a0) * i / 7 for i in range(8)]
        def P(a, R, y): return (math.cos(a) * (R + out), y, Z + math.sin(a) * (R + out))
        m.loft([[P(a, R0 + .35, -d / 2), P(a, R0, -d / 2 + .4), P(a, R0, d / 2 - .4), P(a, R0 + .35, d / 2), P(a, R1 - .5, d / 2 - .15), P(a, R1, d / 2 - .8), P(a, R1, -d / 2 + .8), P(a, R1 - .5, -d / 2 + .15)] for a in q], 'rock', True, .10)
        for s in (-1, 1):
            y = s * (d / 2 - .02); m.pipe([(math.cos(a) * (R0 + .75 + out), y, Z + math.sin(a) * (R0 + .75 + out)) for a in q[1:-1]], .06, 'glow', 6); m.pipe([(math.cos(a) * (R1 - .75 + out), y - s * .06, Z + math.sin(a) * (R1 - .75 + out)) for a in q[1:-1]], .045, 'black', 6)
            for j in range(5):
                a = a0 + (a1 - a0) * (.14 + .18 * j); c = R0 + 1.6 + out; m.box((math.cos(a) * c, y - s * .02, Z + math.sin(a) * c), (.16, .12, r.choice((.45, .8, .6))), 'brass' if (k + j) % 3 else 'glow', .02, rot=(0, 90 - math.degrees(a), 0))
                if r.random() < .5: m.box((math.cos(a + .03) * (c + .1), y - s * .02, Z + math.sin(a + .03) * (c + .1)), (.5, .1, .12), 'brass', .02, rot=(0, 90 - math.degrees(a), 0))
    # the steps and the floor around it
    for i in range(4): m.box((0, 0, -.3 + i * .32), (17 - i * 1.5, 11 - i * 1.5, .7), 'rock', .10)
    for s in (-1, 1):
        for k in range(3): a = r.uniform(-4, 4); m.box((s * (9.4 + r.uniform(0, 1.2)), -3.4 + k * 3.4, .35), (2.2, 2.6, 1.0 + r.uniform(0, .5)), 'rock', .16, (r.uniform(-5, 5), a, a * 3))
        m.pipe([(-7, s * 4.62, .98), (7, s * 4.62, .98)], .05, 'glow', 6)
    m.box((0, 0, 1.02), (4.6, 7.6, .06), 'brass', .02); [m.box((x, 0, 1.06), (.08, 7.4, .05), 'black', .01) for x in (-1.7, 0, 1.7)]
    m.part('spin', (0, 0, Z)); m.ring((0, 0, Z), 6.75, .17, 'brass', 'y', 90, 8, flat=1.6)
    for k in range(22): a = TAU * k / 22; m.box((math.cos(a) * 6.72, 0, Z + math.sin(a) * 6.72), (.30, .75, .26), 'brass' if k % 2 else 'dark', .04, rot=(0, 90 - math.degrees(a), 0))
    m.part('body'); m.socket('gate', (0, 0, Z)); return m
def stone(k):
    m = Model(f'sign{k}'); r = random.Random(60 + k); h = 3.0 + r.uniform(-.25, .3); m.box((0, 0, h / 2 - .2), (1.9, .55, h), 'black', .10, (r.uniform(-2, 2), r.uniform(-2, 2), 0), top=.90); m.box((0, 0, .05), (2.6, 1.3, .5), 'rock', .10); [m.box((r.uniform(-1.4, 1.4), r.uniform(-.9, .9), .1), (r.uniform(.3, .7), r.uniform(.3, .7), r.uniform(.3, .5)), 'rock', .08, (0, 0, r.uniform(0, 90))) for _ in range(5)]
    m.part('lit', (0, 0, h * .62)); [sign(m, k, (0, h * .62), 1.25, y, .055) for y in (.27, -.27)]; m.part('body'); return m
for k in range(7): MODELS[f'sign{k}'] = lambda k=k: stone(k)
@model
def camp():
    """Ours: two cabins, lamps on masts, boxes, a dish, a car."""
    m = Model('camp'); r = random.Random(5)
    for x, y, a in ((-15, 9, 24), (-17.5, 2.5, 8)):
        M_ = math.radians(a); q = lambda dx, dy: (x + dx * math.cos(M_) - dy * math.sin(M_), y + dx * math.sin(M_) + dy * math.cos(M_))
        m.box((*q(0, 0), 1.75), (6.4, 2.9, 2.6), 'hull', .22, (0, 0, a)); m.box((*q(0, 0), 3.12), (6.0, 2.5, .18), 'dark', .05, (0, 0, a)); m.box((*q(0, 0), 1.1), (6.5, 3.0, .28), 'team', .04, (0, 0, a)); [m.box((*q(dx, 1.47), 2.0), (1.0, .08, .6), 'warm', .03, (0, 0, a)) for dx in (-1.9, -.5)]; m.box((*q(1.7, 1.48), 1.45), (1.1, .1, 1.9), 'dark', .05, (0, 0, a)); [m.cyl((*q(dx, dy), .3), .16, .9, 'metal', seg=10) for dx in (-2.8, 2.8) for dy in (-1.1, 1.1)]; m.cyl((*q(-2.0, -.4), 3.5), .35, .7, 'metal', seg=14); m.greeble(*sorted((q(-.5, 0)[0], q(2.0, 0)[0])), y - .6, y + .6, 3.2, 6, int(x) % 7 + 1)
    for x, y in ((-10.5, 9.5), (10.5, 9.5), (-10.5, -8.5), (10.5, -8.5)):
        m.lattice((x, y, 0), (x, y, 7.5), .55, .05, 'metal', 6, .3); m.box((x, y, 7.8), (1.7, .5, .8), 'dark', .06, (22 if y > 0 else -22, 0, 0)); [m.cyl((x + k * .5, y - math.copysign(.28, y), 7.75), .2, .12, 'warm', axis='y', seg=14) for k in (-1, 0, 1)]; [m.pipe([(x, y, .2), (x + a, y + b, 0)], .05, 'metal', 5) for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))]
    for _ in range(16): a = r.uniform(0, 90); x, y = r.choice((-1, 1)) * r.uniform(11.5, 16), r.uniform(-7, 5); w = r.uniform(.7, 1.5); m.box((x, y, w * .35), (w * 1.4, w, w * .7), r.choice(('hull', 'dark', 'warnpaint', 'sheet')), .06, (0, 0, a))
    [m.pipe([(s * 10.5, 9.3, .1), (s * 8.8, 6.8, .12), (s * 7.6, 3.4, .5), (s * 6.8, 1.6, 1.3)], .09, 'dark', 6) for s in (-1, 1)]
    m.cyl((16.5, 7.5, 1.0), .5, 2.0, 'dark', seg=16); prof = [(0, 0), (.9, .10), (1.7, .42), (2.3, .9)]; t = math.radians(40)
    def d(rad, h, a): x, y, w = math.cos(a) * rad, math.sin(a) * rad, h; return (16.5 + x, 7.5 + y * math.cos(t) + w * math.sin(t), 2.4 - y * math.sin(t) + w * math.cos(t))
    m.loft([[d(q or .02, h, TAU * k / 32) for k in range(32)] for q, h in prof], 'white', False); m.loft([[d(q or .02, h - .08, TAU * k / 32) for k in range(32)] for q, h in prof][::-1], 'metal', False); m.pipe([d(0, 0, 0), d(0, 1.9, 0)], .05, 'metal', 5); m.ball(d(0, 1.95, 0), .14, 'glow', seg=10)
    # the car: open, six wheels
    X, Y = 13.5, 12.5; m.box((X, Y, .95), (4.4, 2.0, .3), 'hull', .08); m.box((X - 1.5, Y, 1.4), (1.0, 1.9, .7), 'team', .08); [m.box((X + .3, Y + s * .5, 1.35), (.7, .7, .6), 'dark', .08) for s in (-1, 1)]; [m.cyl((X + a, Y + s * 1.15, .55), .55, .38, 'black', axis='y', seg=22) for a in (-1.6, 0, 1.6) for s in (-1, 1)]; m.pipe([(X + 1.9, Y - .8, 1.1), (X + 1.9, Y - .8, 2.6), (X + 1.9, Y + .8, 2.6), (X + 1.9, Y + .8, 1.1)], .06, 'metal', 6); [m.ball((X + 2.15, Y + s * .7, 1.15), .15, 'warm', seg=10) for s in (-1, 1)]; return m
@model
def walker():
    """One of a team: a suit, a pack, a lamp on the helmet. 2.2 metres, the parts swing."""
    m = Model('walker'); m.box((0, 0, 1.38), (.62, .40, .78), 'white', .14, top=1.08); m.box((0, 0, 1.02), (.56, .38, .20), 'dark', .06); m.box((0, -.32, 1.45), (.56, .30, .84), 'white', .08); m.box((0, -.49, 1.5), (.40, .06, .5), 'team', .03); m.box((0, .21, 1.42), (.30, .08, .22), 'dark', .03); m.ball((0, .02, 1.98), .27, 'white', seg=22); m.ball((0, .09, 1.99), .235, 'glass', (1, 1, .82), 20); m.box((.16, .10, 2.23), (.10, .14, .08), 'warm', .02); m.pipe([(-.20, -.40, 1.8), (-.20, -.42, 2.55)], .014, 'metal', 5)
    for s, a, l in ((-1, 'arml', 'legl'), (1, 'armr', 'legr')):
        m.part(a, (s * .40, 0, 1.68)); m.ball((s * .40, 0, 1.66), .15, 'team', seg=14); m.pipe([(s * .41, 0, 1.64), (s * .45, .02, 1.34), (s * .44, .12, 1.08)], .105, 'white', 12, .085); m.ball((s * .44, .14, 1.02), .10, 'dark', seg=12)
        m.part(l, (s * .16, 0, 1.0)); m.pipe([(s * .16, 0, 1.0), (s * .17, .03, .55), (s * .17, 0, .14)], .135, 'white', 12, .115); m.box((s * .17, .05, .56), (.2, .1, .2), 'dark', .04); m.box((s * .17, .06, .08), (.23, .40, .17), 'dark', .06)
    m.part('body'); return m
@model
def greatring():
    """A door for ships: old stone set in new steel. As large as the ring at 61 Cygni."""
    m = Model('greatring'); n = 12; R0, R1 = 47., 58.; r = random.Random(12)
    for k in range(n):
        a0 = TAU * k / n + .03; a1 = TAU * (k + 1) / n - .03; q = [a0 + (a1 - a0) * i / 6 for i in range(7)]; P = lambda a, R, y: (math.cos(a) * R, y, math.sin(a) * R); st = k % 3 == 0; d = 14 if st else 11
        m.loft([[P(a, R0 + 1.4, -d / 2), P(a, R0, -d / 2 + 1.8), P(a, R0, d / 2 - 1.8), P(a, R0 + 1.4, d / 2), P(a, R1 - 2, d / 2), P(a, R1, d / 2 - 2), P(a, R1, -d / 2 + 2), P(a, R1 - 2, -d / 2)] for a in q], 'rock' if st else 'hull', True, .4)
        for s in (-1, 1):
            y = s * (d / 2 + .05); m.pipe([P(a, R0 + 3.2, y) for a in q[1:-1]], .35, 'glow', 6)
            if st: [m.box(P(a0 + (a1 - a0) * (.2 + .2 * j), R0 + 7, y), (.9, .4, r.choice((2.6, 3.8, 1.8))), 'brass' if j % 2 else 'glow', .08, rot=(0, 90 - math.degrees(a0 + (a1 - a0) * (.2 + .2 * j)), 0)) for j in range(4)]
            else: m.loft([[P(a, R0 + 5, y - s * .3), P(a, R0 + 5, y + s * .25), P(a, R0 + 8.2, y + s * .25), P(a, R0 + 8.2, y - s * .3)] for a in q[1:-1]], 'windows', True)
        a = (a0 + a1) / 2; g = math.degrees(a)
        if not st: m.box(P(a, R1 + 1.4, 0), (4.6, 7.5, 9), 'dark', .4, (0, 90 - g, 0)); m.box(P(a, R1 + 4.2, 0), (2.2, 4.5, 5), 'hull', .3, (0, 90 - g, 0)); m.box(P(a, R1 + 5.5, 0), (.5, 4.6, 1), 'team', .1, (0, 90 - g, 0))
        e = TAU * k / n; m.box(P(e, (R0 + R1) / 2, 0), (R1 - R0 + 2.5, 15.5, 2.6), 'dark', .4, (0, -math.degrees(e), 0)); [m.box(P(e, R0 - .4, s * 5), (1.6, 1.2, 1.6), 'team', .15, (0, -math.degrees(e), 0)) for s in (-1, 1)]; [m.ball(P(e, R1 + 1.6, s * 7), .7, 'red' if s < 0 else 'warm', seg=10) for s in (-1, 1)]
    for a in (TAU * .125, TAU * .375, TAU * .625, TAU * .875): # wings that drink sunlight
        c, s = math.cos(a), math.sin(a); m.lattice((c * 60, 0, s * 60), (c * 74, 0, s * 74), 2.6, .3, 'metal', 5); m.box((c * 84, 0, s * 84), (20, 13, .4), 'solar', .05, (0, -math.degrees(a), 0)); m.box((c * 84, 0, s * 84), (20.4, .5, .8), 'metal', .05, (0, -math.degrees(a), 0))
    m.part('spin'); m.ring((0, 0, 0), 43.6, .8, 'brass', 'y', 110, 8, flat=1.6); m.ring((0, 0, 0), 42.3, .32, 'glow', 'y', 110, 6)
    for k in range(24): a = TAU * k / 24; m.box((math.cos(a) * 43.6, 0, math.sin(a) * 43.6), (1.5, 3.2, 1.0), 'brass' if k % 2 else 'dark', .12, rot=(0, 90 - math.degrees(a), 0))
    m.part('body'); return m
@model
def spire():
    """The Glass Spire: a stem of light in a coat of star glass, turning a little on its way up."""
    m = Model('spire'); m.box((0, 0, -.05), (15.5, 15.5, .5), 'cobble', .15); z = .2; H = 46.
    m.cyl((0, 0, z + .4), 6.6, .9, 'white', seg=48, bev=.12); m.cyl((0, 0, z + 1.0), 5.7, .6, 'white', seg=48, bev=.1); m.cyl((0, 0, z + H * .46), 1.1, H * .9, 'warm2', .5, seg=20, bev=0)
    def prof(t): return 4.6 * (1 - t) ** .55 * (1 - .22 * math.sin(t * math.pi)) + .32
    sides = 5
    def level(t, k=1.): return [(math.cos(TAU * i / sides + t * 1.9) * prof(t) * k, math.sin(TAU * i / sides + t * 1.9) * prof(t) * k, z + 1.2 + t * H) for i in range(sides)]
    N = 26; m.loft([level(i / N) for i in range(N + 1)], 'pane'); m.loft([level(i / N, .82) for i in range(N + 1)], 'starglass')
    for i in range(sides): m.pipe([level(k / N, 1.02)[i] for k in range(N + 1)], .16, 'brass', 7, .05)
    for f in range(1, 14): t = f / 15; q = level(t, 1.0); [m.pipe([q[i], q[(i + 1) % sides]], .055, 'brass', 5) for i in range(sides)]
    for f in (3, 6, 9): # gardens in the air
        t = f / 15; R = prof(t) + 1.0; zz = z + 1.2 + t * H; m.cyl((0, 0, zz), R, .28, 'white', seg=40, bev=.06); m.cyl((0, 0, zz + .18), R - .15, .1, 'grassy', seg=40, bev=0); [m.ball((*cs(TAU * k / 9 + f, R - .55), zz + .5), .42, 'green', (1, 1, .9), 10) for k in range(9)]; m.ring((0, 0, zz + .62), R - .04, .03, 'brass', seg=40, sub=5)
    m.ball((0, 0, z + 1.6 + H), .55, 'warm', seg=18); m.pipe([(0, 0, z + H + 1.6), (0, 0, z + H + 5)], .06, 'brass', 6, .02)
    for k in range(5):
        a = TAU * k / 5 + .3; x, y = cs(a, 6.9); m.box((x, y, z + .55), (1.7, .6, .4), 'white', .06, (0, 0, math.degrees(a) + 90)); b = a + TAU / 10; x, y = cs(b, 7.3); m.pipe([(x, y, z), (x, y, z + 2.4)], .06, 'dark', 6); m.ball((x, y, z + 2.6), .24, 'warm', seg=12); m.ball((*cs(b + .22, 7.4), z + .7), .8, 'green', (1, 1, .85), 14)
    m.cyl((*cs(0, 5.4), z + 1.7), .9, 1.6, 'glass', seg=20); m.box((*cs(0, 6.0), z + 2.6), (2.0, 2.6, .16), 'white', .04); return m
# ------------------------------------------------ parts for ships
def comp(f): MODELS['c_' + f.__name__] = lambda: (lambda m: (f(m), m)[1])(Model('c_' + f.__name__)); return f
def mount(m, r=.9): m.cyl((0, 0, .12), r, .3, 'dark', r * .9, seg=24); m.part('turret', (0, 0, .25))
@comp
def prism(m):
    mount(m, 1.2); m.box((0, -.9, .95), (1.6, 1.9, 1.2), 'hull', .2, top=.8); m.box((0, -.9, 1.58), (.9, 1.1, .08), 'team', .02); [m.prism([(0, .62), (-.56, -.36), (.56, -.36)], .9 - k * .16, 'starglass', (0, .75 + k * 1.15, 1.05), (90, 0, 0), .04) for k in range(3)]
    for s in (-1, 1): m.pipe([(s * .72, -.2, .75), (s * .80, 1.4, .72), (s * .42, 3.6, .92)], .10, 'brass', 8, .06)
    m.pipe([(0, -.2, 1.85), (0, 1.4, 1.95), (0, 3.6, 1.32)], .10, 'brass', 8, .06); m.ring((0, 3.6, 1.05), .42, .10, 'brass', 'y', 26, 8); m.ball((0, 3.6, 1.05), .30, 'glow', seg=16)
@comp
def mirror(m):
    m.cyl((0, 0, .15), .9, .35, 'dark', seg=24); m.cyl((0, 0, .6), .22, .8, 'brass', seg=14); n = 6
    for k in range(7): # seven hexagons that look outwards
        a = TAU * k / 6; R = .84 if k < 6 else 0; m.prism([(math.cos(TAU * i / n) * .46, math.sin(TAU * i / n) * .46) for i in range(n)], .10, 'mirror', (math.cos(a) * R, math.sin(a) * R, 1.25 - (.26 if k < 6 else 0)), (0, 0, 0) if k == 6 else (-math.sin(a) * -28, math.cos(a) * 28, 0), .03)
    m.ring((0, 0, .92), 1.28, .06, 'glow', seg=40, sub=6); m.ring((0, 0, .80), 1.30, .09, 'brass', seg=40, sub=8)
if __name__ == '__main__':
    names = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    for n, f in MODELS.items():
        if not names or n in names: f().write()
