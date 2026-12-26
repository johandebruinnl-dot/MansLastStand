"""Buildings, vehicles and nature."""
import sys, os, math, random; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mlib import *
MODELS = {}
def model(f): MODELS[f.__name__] = f; return f
def pad(m, s, h=.5): w = s * 4 - .5; m.box((0, 0, h / 2 - .35), (w, w, h + .7), 'concrete', .12); m.box((0, 0, h + .02), (w - 1.4, w - 1.4, .08), 'plate', .02); return h + .06
def door(m, c, w, h, rot=0):
    M_ = math.radians(rot); d = lambda y: (c[0] - math.sin(M_) * y, c[1] + math.cos(M_) * y); m.box((*d(0), c[2] + h / 2), (w + .5, .35, h + .4), 'dark', .06, (0, 0, rot)); m.box((*d(.15), c[2] + h / 2), (w, .2, h), 'sheet', .02, (0, 0, rot)); m.box((*d(.28), c[2] + h + .32), (w, .16, .12), 'warm', .02, (0, 0, rot))
def stack(m, x, y, z, r, h, stripe='team'): m.cyl((x, y, z + h / 2), r, h, 'concrete', r * .72, seg=32, bev=.05); m.cyl((x, y, z + h * .90), r * .765, h * .07, stripe, r * .745, seg=32, bev=0); m.ring((x, y, z + h), r * .70, .12, 'dark'); m.cyl((x, y, z + h - .15), r * .6, .1, 'black', seg=20); [m.ring((x, y, z + h * t), r * (1 - .28 * t) + .03, .06, 'metal', sub=6) for t in (.25, .5, .75)]; m.lattice((x + r * .95, y, z), (x + r * .72, y, z + h), .3, .03, 'metal', 12)
def rail(m, pts, z, h=.55):
    for a, b in zip(pts, pts[1:]): m.pipe([(a[0], a[1], z + h), (b[0], b[1], z + h)], .04, 'metal', 5); n = max(1, int(math.dist(a, b) / 1.6)); [m.pipe([(a[0] + (b[0] - a[0]) * k / n, a[1] + (b[1] - a[1]) * k / n, z), (a[0] + (b[0] - a[0]) * k / n, a[1] + (b[1] - a[1]) * k / n, z + h)], .03, 'metal', 4) for k in range(n + 1)]
def lamp(m, x, y, z, h=3): m.pipe([(x, y, z), (x, y, z + h), (x * .9, y * .9, z + h + .1)], .05, 'dark', 6); m.box((x * .88, y * .88, z + h + .05), (.4, .25, .1), 'warm', .02)

@model
def hq():
    m = Model('hq'); z = pad(m, 5); m.box((0, -1, z + 2.2), (13, 11, 4.4), 'hull', .3, top=.88); m.box((0, -1, z + 4.6), (10.8, 9.2, .5), 'team', .1); m.box((0, -1.6, z + 6.4), (8.6, 7, 3.4), 'windows', .1, top=.94); m.box((0, -1.6, z + 8.3), (9.2, 7.6, .5), 'hull', .14); m.box((0, -2, z + 9.6), (5.6, 4.6, 2.2), 'hull', .22, top=.8); m.box((0, .1, z + 9.7), (4.4, .3, .9), 'glass', .05, (-14, 0, 0)); m.greeble(-3.8, 3.8, -4.6, 1.4, z + 8.5, 16, 3)
    for sx in (-1, 1):
        m.box((sx * 7.1, -1, z + 1.7), (2.2, 8.2, 3.4), 'dark', .18, top=.7); m.box((sx * 7.5, 2.2, z + 1.4), (1.6, .3, 1.8), 'glow', .05)
        for k in range(4): m.box((sx * 6.35, -4 + k * 2, z + 2.4), (.5, .8, 4.2), 'metal', .08, (0, -sx * 7, 0))
        m.cyl((sx * 7, 6.6, z + 1.6), 1.3, 3.2, 'hull', 1.15); m.cyl((sx * 7, 6.6, z + 3.4), 1.05, .5, 'team', .8); m.ball((sx * 7, 6.6, z + 3.6), .55, 'glow', cut=0); lamp(m, sx * 8.8, 8.6, z)
    m.box((0, 5.3, z + 1.6), (6.4, 1.8, 3.2), 'hull', .2, top=.9); door(m, (0, 6.2, z), 3.6, 2.4); m.box((0, 7.9, z + .05), (5, 3, .12), 'dark', .03); m.lattice((0, -2.6, z + 10.7), (0, -2.6, z + 18.5), 1.0, .07, 'metal', 8, .25); m.ball((0, -2.6, z + 18.7), .22, 'red'); m.cyl((3.1, -4.6, z + 9.2), .35, 1.6, 'metal')
    m.part('spin', (3.1, -4.6, z + 10)); m.ball((3.1, -4.2, z + 11), 1.7, 'hull', (1, .32, 1), 24, (18, 0, 0)); m.pipe([(3.1, -4.3, z + 11), (3.1, -2.9, z + 11.5)], .06, 'metal'); m.box((3.1, -4.7, z + 10.3), (.5, .6, 1.2), 'dark'); m.part('body'); return m
@model
def power_coal():
    m = Model('power_coal'); z = pad(m, 3); m.box((-1.1, -.4, z + 2.3), (6, 6.4, 4.6), 'sheet', .12); m.prism([(-3.3, 0), (3.3, 0), (0, 1.5)], 6.7, 'dark', (-1.1, -.4, z + 4.55), (90, 0, 0), .06); m.box((-1.1, 2.95, z + 1.3), (6.3, .3, .5), 'team', .04); door(m, (-1.1, 2.9, z), 1.8, 1.9); stack(m, 3.6, -3.2, z, 1.05, 14); stack(m, 3.6, .4, z, 1.05, 12.4); m.pipe([(1.7, -3.2, z + 3.4), (3.6, -3.2, z + 3.8)], .5, 'metal', 14); m.pipe([(1.7, .4, z + 3.4), (3.6, .4, z + 3.8)], .5, 'metal', 14)
    for k in range(3): m.cyl((-3.2 + k * 1.9, -4.5, z + 1.2), .75, 2.4, 'hull', seg=20); m.ball((-3.2 + k * 1.9, -4.5, z + 2.4), .75, 'hull', (1, 1, .4), 20, cut=0)
    m.box((3.5, 3.7, z + .6), (2.6, 2.6, 1.2), 'dark', .1); m.ball((3.5, 3.7, z + .9), 1.5, 'coal', (1, 1, .75), 14, cut=0); m.box((1.6, 3.9, z + 2.3), (.7, 5, .3), 'metal', .04, (32, 0, 90)); [m.box((-3.4 + k * 1.15, -.4, z + 5.5), (.5, 3, .5), 'metal', .05) for k in range(4) if k != 2]; m.box((-4.15, -.4, z + 2.8), (.1, 5, .8), 'warm', .02); return m
@model
def mine():
    m = Model('mine'); z = pad(m, 3, .3)
    for sx in (-1, 1):
        for sy in (-1, 1): m.pipe([(sx * 3.4, sy * 3.4, z), (sx * 1.1, sy * 1.1, z + 9.5)], .26, 'team', 8)
        m.box((sx * 2.7, 0, z + 2.6), (.3, 5.6, .3), 'dark'); m.box((sx * 1.9, 0, z + 5.8), (.25, 4, .25), 'dark')
    for sy in (-1, 1): m.box((0, sy * 2.7, z + 2.6), (5.6, .3, .3), 'dark'); m.box((0, sy * 1.9, z + 5.8), (4, .25, .25), 'dark')
    m.box((0, 0, z + 9.7), (3.2, 3.2, .5), 'hull', .1); m.box((0, 0, z + 10.6), (1.4, 2, 1.4), 'dark', .1); m.cyl((0, 0, z + .5), 1.9, 1, 'metal', 1.5); m.box((-3.9, 2.8, z + 1.1), (2.4, 3, 2.2), 'sheet', .08); m.box((-3.9, 2.8, z + 2.35), (2.7, 3.3, .25), 'dark', .05); m.box((-2.65, 2.8, z + 1.3), (.1, 1.6, .8), 'warm', .02); m.box((3.6, -2.6, z + 1.6), (1.1, 6.4, .3), 'metal', .05, (22, 0, 35)); m.ball((4.3, 3.6, z), 1.6, 'ore', (1, 1, .7), 12, cut=0); m.ball((3.0, 4.4, z), 1.0, 'ore', (1, 1, .7), 10, cut=0)
    m.part('spin', (0, 0, z)); m.cyl((0, 0, z + 5.4), .34, 8.6, 'metal'); [m.ring((0, 0, z + 1.4 + k * .55), .75 - k * .02, .09, 'dark', sub=6) for k in range(10)]; m.box((0, 0, z + 7.6), (1.7, 1.7, .8), 'team', .1); m.part('body'); return m
@model
def habitat():
    m = Model('habitat'); z = pad(m, 3); r = random.Random(4)
    for x, y, w, d, h in ((-2.6, -2.5, 3.9, 4.2, 15), (2.4, -2.7, 4.2, 3.8, 10.5), (-2.8, 2.7, 3.7, 3.8, 8), (2.7, 2.3, 3.4, 3.7, 19)):
        m.box((x, y, z + h / 2), (w, d, h), 'windows', .06); m.box((x, y, z + .5), (w + .4, d + .4, 1), 'concrete', .06); m.box((x, y, z + h + .15), (w + .25, d + .25, .4), 'hull', .08)
        for sx in (-1, 1): m.box((x + sx * w * .5, y, z + h / 2), (.22, .5, h), 'hull', .04)
        m.box((x, y + d * .5, z + h * .72), (w * .5, .2, .7), 'team', .03); m.greeble(x - w * .35, x + w * .35, y - d * .35, y + d * .35, z + h + .3, 6, int(h * 10), h=(.2, .9), w=(.3, .9))
    m.pipe([(2.7, 2.3, z + 19), (2.7, 2.3, z + 23)], .05, 'metal'); m.ball((2.7, 2.3, z + 23), .13, 'red'); m.box((0, 0, z + 6), (1.6, 1.0, .9), 'glass', .08, (0, 0, 35)); m.cyl((0, .2, z + .3), 1, .5, 'hull'); m.cyl((0, .2, z + .5), .8, .2, 'glass'); return m
@model
def lab():
    m = Model('lab'); z = pad(m, 3); m.cyl((-1, -.8, z + 1.5), 4, 3, 'hull', 3.8, seg=40, bev=.15); m.cyl((-1, -.8, z + 3.15), 3.86, .35, 'team', seg=40); m.ball((-1, -.8, z + 3.3), 3.3, 'glass', (1, 1, .82), 40, cut=0); m.ring((-1, -.8, z + 3.35), 3.35, .16, 'metal', seg=48)
    for k in range(4): m.ring((-1, -.8, z + 3.3), 3.33, .07, 'metal', 'x', 40, 6, (0, 0, k * 45), .5)
    m.cyl((-1, -.8, z + 4.3), .9, 2.2, 'dark'); m.ball((-1, -.8, z + 5.2), .55, 'glow'); [m.box((-1 + 4 * math.cos(a), -.8 + 4 * math.sin(a), z + 1.4), (.6, .35, 2.7), 'dark', .06, (0, 0, math.degrees(a) + 90)) for a in [k * TAU / 10 for k in range(10)]]; m.box((3.7, 2.6, z + 1.6), (3, 5, 3.2), 'hull', .15); m.box((3.7, 2.6, z + 2.2), (3.06, 4.2, .7), 'glass', .03); m.greeble(2.6, 4.8, .6, 4.6, z + 3.2, 7, 5, h=(.2, .7)); door(m, (3.7, 5.1, z), 1.3, 1.7); m.lattice((3.9, -4, z), (3.9, -4, z + 5.5), .7, .05, 'metal', 5)
    m.part('spin', (3.9, -4, z + 5.6)); m.ball((3.9, -3.65, z + 6.5), 1.5, 'hull', (1, .3, 1), 24, (22, 0, 0)); m.pipe([(3.9, -3.7, z + 6.5), (3.9, -2.4, z + 7.0)], .05, 'metal'); m.box((3.9, -4, z + 5.9), (.4, .5, .8), 'dark'); m.part('body'); return m
@model
def works():
    m = Model('works'); z = pad(m, 4); m.box((0, -1.2, z + 2.6), (13, 11, 5.2), 'sheet', .15); m.box((0, -1.2, z + .5), (13.3, 11.3, 1), 'concrete', .08)
    for k in range(4): m.prism([(0, 0), (3.2, 0), (3.2, 1.9)], 11, 'dark', (-6.4 + k * 3.2, -1.2, z + 5.2), (90, 0, 0), .04); m.box((-3.28 + k * 3.2, -1.2, z + 6.1), (.08, 10, 1.4), 'windows', .01)
    m.box((0, 4.35, z + 2.4), (8.4, .5, 4.6), 'hull', .1); door(m, (-2, 4.55, z), 3.2, 3.2); door(m, (2, 4.55, z), 3.2, 3.2); m.box((0, 4.7, z + 4.4), (8.6, .5, .6), 'team', .06); m.box((0, 6.3, z + .04), (8, 2.6, .1), 'dark', .02); [m.box((x, 6.3, z + .12), (.2, 2.4, .04), 'warm', .005) for x in (-3.9, 0, 3.9)]
    for sx in (-1, 1): m.box((sx * 6.8, 5.6, z + 3.4), (.5, .5, 6.8), 'team', .06); m.box((sx * 6.8, -1, z + 3), (.4, 8, .4), 'metal'); lamp(m, sx * 7.2, 7.2, z, 2.6)
    m.box((0, 5.6, z + 6.9), (14.4, .7, .6), 'team', .06); m.greeble(-5.5, 5.5, -6.2, 3, z + 5.4, 8, 9, h=(1.4, 2.4)); m.part('slide', (0, 5.6, z + 6.5)); m.box((0, 5.6, z + 6.3), (1.4, 1.3, .8), 'dark'); m.pipe([(0, 5.6, z + 6), (0, 5.6, z + 4.6)], .05, 'metal'); m.box((0, 5.6, z + 4.5), (.6, .3, .3), 'metal'); m.part('body'); return m
@model
def factory():
    m = Model('factory'); z = pad(m, 4); m.box((-2.2, 0, z + 3), (8.6, 13.4, 6), 'hull', .2); m.box((-2.2, 0, z + 5.2), (8.7, 13.5, .7), 'team', .05); m.box((-2.2, 0, z + 2.6), (8.68, 11.6, 1.1), 'windows', .02); m.greeble(-5.6, 1.4, -6, 6, z + 6, 26, 21, h=(.4, 1.6), w=(.5, 1.8))
    for k in range(4): m.cyl((5, -5.4 + k * 3, z + 2.6), 1.25, 5.2, 'metal', seg=28); m.ball((5, -5.4 + k * 3, z + 5.2), 1.25, 'metal', (1, 1, .45), 28, cut=0); m.pipe([(5, -5.4 + k * 3, z + 5.7), (5, -5.4 + k * 3, z + 6.4), (1.8, -5.4 + k * 3, z + 6.4), (1.8, -5.4 + k * 3, z + 5.9)], .22, 'rust', 10); m.ring((5, -5.4 + k * 3, z + 3.6), 1.28, .07, 'dark', sub=6)
    m.pipe([(6.6, -6.5, z + 1), (6.6, 5.5, z + 1)], .28, 'rust', 10); m.pipe([(6.6, -6.5, z + 1.7), (6.6, 5.5, z + 1.7)], .2, 'metal', 10); stack(m, -4.6, -4.6, z + 6, .6, 7); stack(m, -4.6, -2.4, z + 6, .6, 6); door(m, (-2.2, 6.75, z), 4, 3.4); m.box((4.4, 6.2, z + 1.1), (4.4, 2.2, 2.2), 'dark', .1); m.box((4.4, 7.4, z + 1.4), (3, .1, .7), 'warm', .02); m.box((1.2, 7.3, z + .5), (1.4, 1, .9), 'team', .06); return m
def base_turret(m, z): m.cyl((0, 0, z + .5), 2.7, 1, 'concrete', 2.3, seg=8, bev=.1); m.cyl((0, 0, z + 1.3), 1.7, .9, 'dark', 1.4, seg=24); [m.box((2.9 * math.cos(a), 2.9 * math.sin(a), z + .5), (1, .5, 1.1), 'concrete', .1, (0, 0, math.degrees(a) + 90), top=.7) for a in [TAU * (k + .5) / 6 for k in range(6)]]
@model
def turret():
    m = Model('turret'); z = pad(m, 2, .3); base_turret(m, z); m.part('turret', (0, 0, z + 1.8)); m.box((0, -.2, z + 2.6), (2.6, 3, 1.5), 'team', .2, top=.72); m.box((0, 1.1, z + 2.5), (1.8, 1, 1), 'dark', .12)
    for sx in (-1, 1): m.cyl((sx * .5, 3, z + 2.6), .17, 3.6, 'metal', axis='y', seg=14); m.cyl((sx * .5, 4.6, z + 2.6), .26, .6, 'dark', axis='y', seg=14); m.box((sx * 1.4, -.3, z + 2.5), (.35, 1.8, .9), 'hull', .08)
    m.box((.5, -.9, z + 3.6), (.7, .6, .6), 'dark', .08); m.box((.5, -.58, z + 3.65), (.45, .06, .3), 'glow', .01); m.part('body'); return m
@model
def sam():
    m = Model('sam'); z = pad(m, 2, .3); base_turret(m, z); m.part('turret', (0, 0, z + 1.8)); m.box((0, 0, z + 2.3), (1.6, 1.8, 1), 'dark', .12)
    for sx in (-1, 1): m.box((sx * 1.5, .1, z + 3.2), (1.5, 3.4, 1.5), 'team', .1, (18, 0, 0)); [m.cyl((sx * 1.5 + ox * .36, 1.72 - oz * .11, z + 3.75 + oz * .36), .24, .4, 'black', axis='y', seg=12, rot=(18, 0, 0)) for ox in (-1, 1) for oz in (-1, 1)]; [m.cyl((sx * 1.5 + ox * .36, 1.85 - oz * .11, z + 3.79 + oz * .36), .13, .4, 'warm', .02, 'y', 10, rot=(18, 0, 0)) for ox in (-1, 1) for oz in (-1, 1)]
    m.ball((0, -.5, z + 3.5), .8, 'hull', (1, .4, 1), 18, (15, 0, 0)); m.part('body'); return m
@model
def laser():
    m = Model('laser'); z = pad(m, 2, .3); base_turret(m, z); m.cyl((0, 0, z + 3.3), 1.0, 3.6, 'hull', .7, seg=8, bev=.08); [m.ring((0, 0, z + 2.2 + k * .8), 1.15 - k * .1, .12, 'glow') for k in range(3)]; m.part('turret', (0, 0, z + 5.2)); m.box((0, -.2, z + 5.9), (1.5, 2, 1.2), 'team', .18, top=.75); m.cyl((0, 1.6, z + 5.9), .34, 2, 'dark', axis='y'); [m.ring((0, 1 + k * .5, z + 5.9), .46, .09, 'metal', 'y', sub=8) for k in range(4)]; m.ball((0, 2.7, z + 5.9), .27, 'glow'); m.part('body'); return m
@model
def exchange():
    m = Model('exchange'); z = pad(m, 3); m.cyl((0, 0, z + .8), 5, 1.6, 'concrete', 4.7, seg=36); r = [(2.9 * math.cos(a), 2.9 * math.sin(a)) for a in [TAU * k / 8 for k in range(8)]]; m.prism(r, 11, 'windows', (0, 0, z + 7), bev=.05, taper=.72); [m.box((x * 1.0, y * 1.0, z + 7), (.35, .35, 11.4), 'hull', .05, (-math.degrees(math.atan2(-y * .28, 11)) * -1, -math.degrees(math.atan2(x * .28, 11)), 0)) for x, y in r]; m.cyl((0, 0, z + 12.9), 2.6, .8, 'team', 2.2, seg=32); m.cyl((0, 0, z + 14.2), 1.4, 2, 'glass', 1.0, seg=24); m.pipe([(0, 0, z + 15), (0, 0, z + 19)], .1, 'metal'); m.ball((0, 0, z + 19), .2, 'red')
    for k in range(3): a = TAU * k / 3 + .5; m.box((4.1 * math.cos(a), 4.1 * math.sin(a), z + 2.3), (2.2, 1.7, 1.6), 'hull', .12, (0, 0, math.degrees(a))); m.box((5.15 * math.cos(a), 5.15 * math.sin(a), z + 2.4), (.1, 1.2, .8), 'warm', .02, (0, 0, math.degrees(a)))
    m.part('spin', (0, 0, z + 13.6)); m.ring((0, 0, z + 14.2), 2.7, .14, 'glow', seg=48); [m.box((2.7 * math.cos(a), 2.7 * math.sin(a), z + 14.2), (.5, .8, .5), 'hull', .08, (0, 0, math.degrees(a))) for a in (0, TAU / 3, TAU * 2 / 3)]; m.part('body'); return m
def cooling(m, x, y, z, R, h): 
    rings = [[(x + math.cos(a) * R * q, y + math.sin(a) * R * q, z + h * t) for a in [TAU * k / 44 for k in range(44)]] for t, q in ((0, 1), (.1, .94), (.25, .82), (.45, .70), (.65, .64), (.82, .66), (1, .72))]; m.loft(rings, 'concrete', False); m.loft([[(x + (p[0] - x) * .96, y + (p[1] - y) * .96, p[2]) for p in q] for q in rings][::-1], 'concrete', False); m.ring((x, y, z + h), R * .705, .12, 'concrete', seg=44); m.ring((x, y, z + h * .93), R * .69, .16, 'team', seg=44, flat=2.4); m.cyl((x, y, z + h * .5), R * .6, .1, 'dark', seg=32); m.cyl((x, y, z + .3), R * 1.06, .6, 'concrete', seg=44)
@model
def power_fission():
    m = Model('power_fission'); z = pad(m, 4); cooling(m, -3.6, -3.4, z, 3.6, 12); cooling(m, 4, -3.6, z, 3.3, 11); m.cyl((-2.6, 4, z + 2), 2.9, 4, 'hull', seg=40); m.ball((-2.6, 4, z + 4), 2.9, 'hull', (1, 1, .8), 40, cut=0); m.ring((-2.6, 4, z + 4), 2.95, .13, 'team', seg=44); m.box((3.6, 3.8, z + 1.8), (5.4, 5, 3.6), 'sheet', .12); m.box((3.6, 3.8, z + 3.8), (5.7, 5.3, .4), 'dark', .06); m.box((3.6, 6.35, z + 2), (4, .1, .9), 'windows', .01); m.pipe([(-.2, 4, z + 2.8), (1, 4, z + 2.8)], .4, 'metal', 14); m.pipe([(.2, 5, z + 1.4), (1, 5, z + 1.4)], .28, 'rust', 12); m.greeble(1.6, 5.6, 1.8, 5.8, z + 4, 9, 31, h=(.3, 1)); m.box((-2.6, 6.9, z + 1), (1.4, .5, 2), 'dark'); m.box((-2.6, 7.18, z + 1.4), (.9, .05, .3), 'glow', .01); return m
@model
def power_fusion():
    m = Model('power_fusion'); z = pad(m, 4); m.cyl((0, 0, z + .7), 6.6, 1.4, 'dark', 6.2, seg=48); m.ring((0, 0, z + 3), 4.4, 1.55, 'hull', seg=56, sub=18); m.ring((0, 0, z + 3), 4.4, 1.60, 'glow', seg=56, sub=18, flat=.10); [m.box((4.4 * math.cos(a), 4.4 * math.sin(a), z + 2.9), (4.0, .7, 4.0), 'dark', .2, (0, 0, math.degrees(a))) for a in [TAU * k / 12 for k in range(12)]]; [m.box((4.4 * math.cos(a), 4.4 * math.sin(a), z + 5.0), (2.4, .74, .3), 'team', .06, (0, 0, math.degrees(a))) for a in [TAU * k / 12 for k in range(12)]]
    m.cyl((0, 0, z + 4.4), 1.4, 7.4, 'hull', 1.0, seg=32); m.ball((0, 0, z + 9), 1.3, 'glow'); [m.pipe([(1.1 * math.cos(a), 1.1 * math.sin(a), z + 7.6), (2 * math.cos(a), 2 * math.sin(a), z + 9), (1.1 * math.cos(a), 1.1 * math.sin(a), z + 10.6), (0, 0, z + 11)], .15, 'metal') for a in [TAU * k / 4 for k in range(4)]]; [m.cyl((sx * 6.6, sy * 6.6, z + 1.6), .8, 3.2, 'metal', seg=18) for sx in (-1, 1) for sy in (-1, 1)]; [m.pipe([(sx * 6.6, sy * 6.6, z + 3.2), (sx * 6.6, sy * 6.6, z + 4), (sx * 4.2, sy * 4.2, z + 4)], .2, 'rust') for sx in (-1, 1) for sy in (-1, 1)]; return m
@model
def shield():
    m = Model('shield'); z = pad(m, 4); m.cyl((0, 0, z + 1), 6, 2, 'hull', 5, seg=8, bev=.2); m.cyl((0, 0, z + 2.2), 4.6, .5, 'team', 4.4, seg=8); m.cyl((0, 0, z + 4), 1.6, 4, 'dark', 1.1)
    for k in range(4): a = TAU * k / 4 + TAU / 8; c, s = math.cos(a), math.sin(a); m.pipe([(5.6 * c, 5.6 * s, z + .5), (6.4 * c, 6.4 * s, z + 4), (4.9 * c, 4.9 * s, z + 8), (2.7 * c, 2.7 * s, z + 10.4)], .55, 'hull', 10, .22); m.ball((2.6 * c, 2.6 * s, z + 10.5), .35, 'glow')
    m.part('spin', (0, 0, z + 9)); m.ball((0, 0, z + 9), 1.7, 'glow', seg=28); m.ring((0, 0, z + 9), 2.5, .16, 'metal', 'x'); m.ring((0, 0, z + 9), 2.8, .12, 'metal', 'y', rot=(20, 0, 0)); m.part('body'); return m
@model
def spaceport():
    m = Model('spaceport'); z = pad(m, 6); m.cyl((2, 1, z + .7), 6.4, 1.4, 'concrete', 6, seg=40); m.ring((2, 1, z + 1.45), 5.2, .1, 'warm', seg=48); m.cyl((2, 1, z + 1.45), 2, .2, 'dark'); m.lattice((-4.6, 1, z), (-4.6, 1, z + 25), 2.4, .13, 'team', 13, 1.7); [m.box((-2.2, 1, z + h), (3.8, 1, .7), 'hull', .08) for h in (10.5, 17, 22)]; m.box((-4.6, 1, z + 25.4), (2.6, 2.6, .6), 'dark'); m.pipe([(-4.6, 1, z + 25.5), (-4.6, 1, z + 30)], .08, 'metal'); m.ball((-4.6, 1, z + 30), .2, 'red'); m.box((-7.6, -7.4, z + 2.2), (7, 6, 4.4), 'hull', .2); m.box((-7.6, -7.4, z + 3), (7.06, 5, .9), 'windows', .02); m.box((-7.6, -7.4, z + 4.6), (7.2, 6.2, .5), 'team', .08); m.greeble(-10, -5, -9.4, -5.2, z + 4.8, 10, 40)
    for k in range(3): m.ball((8.6 - k * .2, -8.6 + k * 3.6, z + 2), 1.55, 'hull', seg=26); [m.pipe([(8.6 - k * .2 + sx, -8.6 + k * 3.6, z), (8.6 - k * .2 + sx, -8.6 + k * 3.6, z + 2)], .1, 'metal') for sx in (-1.5, 1.5)]
    m.pipe([(7, -5, z + .6), (4, -3, z + .6), (2.6, -1, z + 1.4)], .22, 'metal'); [lamp(m, sx * 10.6, sy * 10.6, z, 4) for sx in (-1, 1) for sy in (-1, 1)]
    m.part('rocket', (2, 1, z + 1.6)); q = lambda r, h: [(2 + math.cos(a) * r, 1 + math.sin(a) * r, z + h) for a in [TAU * k / 36 for k in range(36)]]; m.loft([q(1.5, 3), q(1.5, 17)], 'hull'); m.loft([q(1.52, 9.2), q(1.52, 10.2)], 'team'); m.loft([q(1.52, 16.2), q(1.52, 16.6)], 'dark'); m.loft([q(1.5, 17), q(1.72, 18), q(1.72, 21), q(1.5, 22.6), q(1.0, 24), q(.45, 25), q(.05, 25.5)], 'hull'); m.box((2, 2.72, z + 20), (.9, .1, 1.2), 'glass', .04)
    for k in range(4): a = TAU * k / 4 + .78; c, s = math.cos(a), math.sin(a); m.loft([[(2 + c * (1.95 + math.cos(t) * .62) , 1 + s * (1.95) + math.sin(t) * .62, z + h) for t in [TAU * i / 16 for i in range(16)]] for h in (2.6, 11)], 'hull'); m.cyl((2 + c * 1.95 + .0, 1 + s * 1.95, z + 11.7), .62, 1.6, 'dark', .1, seg=16)
    m.cyl((2, 1, z + 2.4), .8, 1.4, 'metal', .5); m.part('body'); return m
# ------------------------------------------------------------------ vehicles
def tracks(m, w, L, h, tw):
    for sx in (-1, 1):
        x = sx * w; p = [(-L / 2 + h * .35, 0), (L / 2 - h * .35, 0), (L / 2, h * .5), (L / 2 - h * .2, h), (-L / 2 + h * .2, h), (-L / 2, h * .5)]; m.prism(p, tw, 'track', (x, 0, .05), (90, 0, 90), .09); n = max(4, int(L / (h * .72)))
        for k in range(n): m.cyl((x + sx * tw * .42, -L / 2 + h * .55 + (L - h * 1.1) * k / (n - 1), h * .42), h * .33, .3, 'dark', axis='x', seg=18); m.cyl((x + sx * tw * .54, -L / 2 + h * .55 + (L - h * 1.1) * k / (n - 1), h * .42), h * .15, .14, 'metal', axis='x', seg=12)
        for k in range(int(L / .34)): m.box((x, -L / 2 + .25 + k * .34, h + .06), (tw * 1.02, .14, .08), 'dark', .01); m.box((x, -L / 2 + .5 + k * .34, .04), (tw * 1.02, .14, .08), 'dark', .01) if k * .34 < L - .9 else None
        m.box((x, 0, h + .26), (tw * 1.15, L * .92, .14), 'team', .04); m.box((x + sx * tw * .56, -.1, h * .86), (.1, L * .8, h * .42), 'hull', .03)
@model
def tank():
    m = Model('tank'); tracks(m, 1.35, 5.2, 1.05, .75); m.box((0, 0, 1.15), (2.2, 4.8, .8), 'hull', .1); m.box((0, 2.2, 1.12), (2.4, 1, .7), 'hull', .08, (-28, 0, 0)); m.greeble(-.8, .8, -2.2, -1.2, 1.5, 7, 3, h=(.1, .3), w=(.2, .6)); [m.box((sx * .9, 2.62, 1.2), (.3, .1, .2), 'warm', .02) for sx in (-1, 1)]; [m.cyl((sx * .8, -2.55, 1.2), .13, .5, 'dark', axis='y', seg=10) for sx in (-1, 1)]
    m.part('turret', (0, -.1, 1.6)); m.box((0, -.2, 1.98), (2.1, 2.5, .8), 'team', .14, top=.76); m.box((0, 1, 1.95), (1.1, .5, .6), 'dark', .08); m.cyl((0, 2.6, 1.98), .13, 3, 'metal', axis='y', seg=14); m.cyl((0, 2.3, 1.98), .19, .7, 'dark', axis='y', seg=14); m.cyl((0, 4.05, 1.98), .2, .4, 'dark', axis='y', seg=14); m.cyl((-.5, -.4, 2.45), .36, .2, 'dark', seg=16); m.box((.5, -.1, 2.52), (.3, .4, .3), 'dark'); m.box((.5, .12, 2.54), (.2, .04, .14), 'glow', .005); m.pipe([(.8, -1.1, 2.3), (.86, -1.2, 4)], .018, 'dark', 5); m.box((0, -1.5, 1.95), (1.7, .5, .5), 'dark', .06); m.part('body'); return m
@model
def heavy():
    m = Model('heavy'); tracks(m, 2.1, 7.4, 1.5, 1.1); m.box((0, 0, 1.6), (3.4, 7, 1.2), 'hull', .14); m.box((0, 3.2, 1.55), (3.6, 1.4, 1), 'hull', .1, (-28, 0, 0)); m.greeble(-1.3, 1.3, -3.2, -1.8, 2.2, 12, 6, h=(.15, .5)); [m.box((sx * 1.5, 3.85, 1.7), (.45, .1, .22), 'warm', .02) for sx in (-1, 1)]; [m.box((sx * 2.75, .4, 1.7), (.25, 4.6, .8), 'plate', .06, (0, -sx * 8, 0)) for sx in (-1, 1)]
    m.part('turret', (0, -.4, 2.3)); m.box((0, -.6, 2.95), (3.3, 3.8, 1.3), 'team', .22, top=.74); [m.box((sx * 1.75, -.5, 2.9), (.4, 2.6, .9), 'plate', .08) for sx in (-1, 1)]; m.box((0, 1.4, 2.95), (1.7, .8, 1), 'dark', .12)
    for sx in (-1, 1): m.box((sx * .24, 3.7, 2.98), (.16, 4.4, .46), 'metal', .04)
    [m.box((0, 2.2 + k * .75, 2.98), (.9, .22, .72), 'dark', .05) for k in range(5)]; m.box((0, 3.7, 2.98), (.18, 4, .1), 'glow', .01); m.cyl((-.8, -1, 3.75), .5, .3, 'dark'); m.box((.9, -.6, 3.8), (.5, .6, .45), 'dark'); m.box((.9, -.28, 3.84), (.34, .05, .2), 'glow', .005); m.box((0, -2.7, 2.9), (2.4, .7, .8), 'dark', .08); m.part('body'); return m
@model
def launcher():
    m = Model('launcher'); m.box((0, 0, 1.0), (2.1, 5.6, .5), 'dark', .08); m.box((0, 2, 1.7), (2.3, 1.6, 1.3), 'team', .18, top=.84); m.box((0, 2.72, 1.95), (1.9, .2, .6), 'glass', .03, (-16, 0, 0)); [m.box((sx * .85, 2.86, 1.25), (.35, .1, .22), 'warm', .02) for sx in (-1, 1)]
    for sx in (-1, 1):
        for y in (2, .1, -1.1, -2.2): m.cyl((sx * 1.15, y, .6), .6, .5, 'track', axis='x', seg=22, bev=.1); m.cyl((sx * 1.38, y, .6), .3, .12, 'metal', axis='x', seg=14)
        m.box((sx * 1.15, -1.1, 1.34), (.6, 3.4, .1), 'hull', .03)
    m.part('turret', (0, -1.1, 1.4)); m.cyl((0, -1.1, 1.5), .8, .35, 'dark'); m.box((0, -1.1, 2.4), (2.2, 3.2, 1.2), 'hull', .08, (16, 0, 0))
    for i in range(4):
        for j in range(2): c = (-.78 + i * .52, .5 - j * .08 + .0, 2.62 + j * .52); m.cyl(c, .21, .3, 'black', axis='y', seg=12, rot=(16, 0, 0)); m.cyl((c[0], c[1] + .1, c[2] + .02), .11, .3, 'red', .02, 'y', 10, rot=(16, 0, 0))
    m.box((0, -1.1, 3.05), (2.24, 1.2, .1), 'team', .02, (16, 0, 0)); m.part('body'); return m
@model
def scout():
    m = Model('scout'); m.box((0, 0, .95), (1.5, 3.4, .5), 'hull', .1); m.box((0, .2, 1.4), (1.3, 1.7, .6), 'glass', .12, top=.75); m.box((0, -1.1, 1.35), (1.3, 1, .4), 'team', .08); m.box((0, 1.5, 1.05), (1.3, .7, .3), 'team', .08, (-14, 0, 0)); [m.box((sx * .5, 1.82, .98), (.26, .08, .14), 'warm', .01) for sx in (-1, 1)]
    for sx in (-1, 1):
        for y in (1.2, -1.2): m.cyl((sx * .95, y, .5), .5, .38, 'track', axis='x', seg=22, bev=.1); m.cyl((sx * 1.13, y, .5), .25, .1, 'metal', axis='x', seg=12); m.pipe([(sx * .5, y, .9), (sx * .9, y, .55)], .06, 'metal')
    m.pipe([(-.5, -1.3, 1.5), (-.52, -1.4, 3)], .015, 'dark', 5); m.part('turret', (0, -.9, 1.6)); m.cyl((0, -.9, 1.7), .28, .3, 'dark'); m.box((0, -.8, 1.95), (.3, .6, .28), 'dark'); m.cyl((0, -.1, 1.96), .05, 1.1, 'metal', axis='y', seg=8); m.part('body'); return m
@model
def gunship():
    m = Model('gunship'); el = lambda y, w, h, z: [(w * math.copysign(abs(math.cos(a)) ** .7, math.cos(a)), y, z + h * math.copysign(abs(math.sin(a)) ** .7, math.sin(a))) for a in [TAU * k / 20 for k in range(20)]]; m.loft([el(3.4, .1, .1, -.15), el(2.9, .5, .4, -.1), el(1.8, .8, .75, .1), el(.2, .95, .95, .2), el(-1.4, .8, .8, .25), el(-2.6, .35, .4, .4), el(-4.9, .16, .22, .6)], 'team'); m.ball((0, 1.75, .45), .72, 'glass', (.95, 1.55, .85), 20); m.box((0, -4.9, 1.2), (.14, .9, 1.5), 'hull', .04, (-20, 0, 0)); m.box((0, -4.5, .7), (2, .5, .1), 'hull', .03)
    for sx in (-1, 1): m.box((sx * 2, -.2, .35), (2.6, 1.0, .16), 'hull', .05, (0, sx * -4, 0)); m.box((sx * 1.7, .1, -.05), (.55, 1.5, .5), 'dark', .06); [m.cyl((sx * 1.7 + o, .9, -.05), .09, .2, 'red', .03, 'y', 8) for o in (-.14, .14)]; m.cyl((sx * 3.2, -.2, .5), .42, 1.2, 'dark', .34); m.ring((sx * 3.2, -.2, 1.02), 1.36, .09, 'hull', seg=36)
    m.box((0, 2.5, -.55), (.3, .5, .3), 'dark'); m.cyl((0, 3.1, -.6), .06, 1.1, 'metal', axis='y', seg=8)
    for n, x in (('rotor1', 3.2), ('rotor2', -3.2)):
        m.part(n, (x, -.2, 1.15)); m.cyl((x, -.2, 1.15), .14, .2, 'metal', seg=12); [m.box((x, -.2, 1.17), (2.5, .2, .03), 'dark', .005, (0, 0, k * 60)) for k in range(3)]
    m.part('body'); return m
@model
def strider():
    m = Model('strider'); m.ball((0, 0, 5.2), 1.5, 'bone', (1.0, 1.5, .62), 26); m.ball((0, .5, 5.6), 1.1, 'flesh', (.8, 1.4, .6), 20); [m.pipe([(sx * .4, 1.6, 5.4), (sx * 1.1, 2.8, 5.8), (sx * .7, 4, 5.3)], .28, 'bone', 8, .03) for sx in (-1, 1)]; [m.pipe([(0, -1 - k * .4, 5.8 - k * .1), (0, -1.6 - k * .5, 6.9 - k * .3)], .16, 'bone', 7, .02) for k in range(3)]
    for k, a in enumerate((.55, math.pi - .55, -math.pi / 2)):
        m.part(f'leg{k}', (math.cos(a) * .9, math.sin(a) * .9, 5)); c, s = math.cos(a), math.sin(a); p = lambda r, z: (c * r, s * r, z); m.pipe([p(.9, 5), p(2.1, 6.4), p(3.0, 6.6)], .36, 'flesh', 9, .26); m.ball(p(3.0, 6.6), .42, 'bone'); m.pipe([p(3.0, 6.6), p(3.7, 3.4), p(3.5, .1)], .30, 'bone', 9, .06)
    m.part('turret', (0, .3, 4.7)); m.ball((0, .5, 4.5), .55, 'dark'); m.pipe([(0, .6, 4.45), (0, 2.6, 4.3)], .24, 'bone', 10, .12); m.ball((0, 2.7, 4.3), .2, 'glow'); m.part('body'); return m
@model
def skimmer():
    m = Model('skimmer'); m.ball((0, 0, 0), 1.0, 'bone', (.85, 2.1, .5), 24); m.ball((0, .4, .3), .6, 'glow', (.7, 1.5, .5), 16)
    for sx in (-1, 1): m.pipe([(sx * .6, .6, 0), (sx * 2.2, .1, .45), (sx * 2.9, 1.6, .1), (sx * 2.5, 3.2, -.2)], .32, 'bone', 9, .03); m.pipe([(sx * .5, -1, 0), (sx * 1.5, -2.1, .5), (sx * 1.4, -3.3, .2)], .24, 'flesh', 8, .04); m.ball((sx * 1.1, -.9, -.25), .32, 'glow', (1, 1.4, .6), 12)
    return m
# ------------------------------------------------------------------ nature
def cards(m, items, mat):
    """leaf cards with uv; items: (centre, right vector, up vector)"""
    bm = m.cur[0]; i = m.m(mat); uv = bm.loops.layers.uv.active or bm.loops.layers.uv.new()
    for c, r, u in items:
        f = bm.faces.new([bm.verts.new(c - r - u), bm.verts.new(c + r - u), bm.verts.new(c + r + u), bm.verts.new(c - r + u)]); f.material_index = i
        for l, t in zip(f.loops, ((0, 0), (1, 0), (1, 1), (0, 1))): l[uv].uv = t
def tree(name, seed, kind):
    m = Model(name); r = random.Random(seed); items = []
    if kind == 'fir':
        h = r.uniform(10, 13); m.pipe([(0, 0, -.6), (.06, 0, h * .5), (0, .05, h)], .30, 'bark', 9, .03); n = 13
        for k in range(n):
            t = k / (n - 1); z = h * (.14 + .82 * t); L = (1 - t) ** .8 * h * .30 + .4; q = 7 if t < .7 else 5
            for j in range(q): a = TAU * j / q + k * .9 + r.uniform(-.2, .2); d = V((math.cos(a), math.sin(a), -.34 + .22 * t)).normalized(); side = V((-math.sin(a), math.cos(a), r.uniform(-.12, .12))); items.append((V((0, 0, z)) + d * L * .5, side * L * .42, d * L * .55))
        cards(m, items, 'needle')
    else:
        h = r.uniform(6, 8); lean = V((r.uniform(-.5, .5), r.uniform(-.5, .5), 0)); m.pipe([(0, 0, -.6), lean * .4 + V((0, 0, h * .3)), lean + V((0, 0, h * .62))], .34, 'bark', 9, .18); blobs = []
        for k in range(7): a = TAU * k / 7 + r.uniform(-.3, .3); R = r.uniform(1.2, 2.3) if k else 0; c = lean + V((math.cos(a) * R, math.sin(a) * R, h * r.uniform(.62, .95))); m.pipe([lean * .8 + V((0, 0, h * .5)), c], .13, 'bark', 6, .04); blobs.append((c, r.uniform(1.3, 1.9)))
        for c, R in blobs:
            for _ in range(17): d = V((r.gauss(0, 1), r.gauss(0, 1), r.gauss(.25, .8))).normalized(); p = c + d * R * r.uniform(.45, 1); u = V((r.gauss(0, 1), r.gauss(0, 1), r.gauss(0, 1))); a = d.cross(u).normalized(); b = d.cross(a); s = r.uniform(.75, 1.15); items.append((p, a * s, b * s))
        cards(m, items, 'leaf')
    return m
for i in range(2): MODELS[f'fir{i}'] = lambda i=i: tree(f'fir{i}', 10 + i, 'fir'); MODELS[f'oak{i}'] = lambda i=i: tree(f'oak{i}', 20 + i, 'oak')
def rock(name, seed, mat, sc):
    m = Model(name); from mathutils import noise as N; bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=4, radius=1)
    for v in bm.verts:
        p = v.co.normalized(); d = 1 + .55 * N.noise(p * 1.1 + V((seed * 7.1, 0, 0))) + .24 * N.noise(p * 2.7 + V((0, seed * 3.3, 0))) + .08 * N.noise(p * 7); c = N.cell_vector(p * 1.7 + V((seed, seed, 0))); d -= .16 * abs(p.dot(c - V((.5, .5, .5)))); v.co = V((p.x * d * sc[0], p.y * d * sc[1], p.z * d * sc[2]))
    m._add(bm, mat); return m
for i, s in enumerate(((1.6, 1.3, 1.0), (1.1, 1.5, 1.5), (2.4, 1.9, 1.2))): MODELS[f'rock{i}'] = lambda i=i, s=s: rock(f'rock{i}', i + 2, 'rock', s)
@model
def deposit():
    m = Model('deposit'); r = random.Random(8)
    for k in range(13): a = r.uniform(0, TAU); R = r.uniform(0, 5.2); s = r.uniform(.5, 1.4); m.ball((math.cos(a) * R, math.sin(a) * R, .1), s, 'ore', (r.uniform(.8, 1.3), r.uniform(.8, 1.3), r.uniform(.6, 1.2)), 7, (r.uniform(0, 90), r.uniform(0, 90), 0))
    return m
def boulder(m, r, c, s, mat='rock', flat=.8): m.ball(c, s, mat, (r.uniform(.8, 1.3), r.uniform(.8, 1.3), r.uniform(.6, 1.) * flat), 8, (r.uniform(0, 90), r.uniform(0, 90), r.uniform(0, 90)))
@model
def rocks():
    """A place where a quarry can stand: grey slabs that come out of the grass."""
    m = Model('rocks'); r = random.Random(17)
    for k in range(9): a = TAU * k / 9 + r.uniform(-.2, .2); R = r.uniform(1.2, 4.6); h = r.uniform(1.2, 3.4); m.box((math.cos(a) * R, math.sin(a) * R, h * .32), (r.uniform(1.2, 2.6), r.uniform(1.0, 2.0), h), 'rock', .22, (r.uniform(-22, 22), r.uniform(-22, 22), r.uniform(0, 180)), top=r.uniform(.5, .8))
    for k in range(16): a = r.uniform(0, TAU); R = r.uniform(1, 6); boulder(m, r, (math.cos(a) * R, math.sin(a) * R, .1), r.uniform(.3, .9))
    return m
@model
def quarry():
    """A rock face cut in steps, a digger, a crusher and a belt to the heap."""
    m = Model('quarry'); r = random.Random(5); z = .25; m.box((0, 0, -.1), (11.6, 11.6, .7), 'concrete', .12)
    for k, (d, h) in enumerate(((4.6, 1.5), (3.4, 3.0), (2.2, 4.4), (1.1, 5.6))): # steps, along the back and the left
        for i in range(6): x = -5.6 + i * 1.9 + .9; m.box((x, -5.7 + d / 2, z + h / 2), (1.94, d + r.uniform(-.35, .35), h + r.uniform(-.2, .2)), 'rock', .12, (0, 0, r.uniform(-3, 3)), top=.97)
        for i in range(3): y = -1.6 + i * 1.9; q = d * (.85 - .18 * i); m.box((-5.7 + q / 2, y, z + h * (.92 - .22 * i) / 2), (q, 1.94, h * (.92 - .22 * i)), 'rock', .12, (0, 0, r.uniform(-3, 3)), top=.97)
    for k in range(14): boulder(m, r, (r.uniform(-2.6, 3.8), r.uniform(-1.0, .4), z + .1), r.uniform(.2, .5))
    m.box((3.9, 1.0, z + 1.5), (2.6, 3.0, 3.0), 'sheet', .1, top=.92); m.box((3.9, 1.0, z + 3.1), (2.9, 3.3, .3), 'team', .05); m.box((3.9, -.5, z + 3.6), (1.9, 1.5, 1.4), 'dark', .1, top=1.5); m.box((5.22, 1.2, z + 1.8), (.08, 1.8, .7), 'warm', .02); stack(m, 5.1, 2.9, z, .22, 4.4)
    m.box((1.5, 3.1, z + 1.75), (5.6, .8, .22), 'black', .03, (0, 22, 0)); [m.box((1.5, 3.1 + s * .46, z + 1.8), (5.7, .1, .36), 'team', .03, (0, 22, 0)) for s in (-1, 1)]; [m.pipe([(x, 3.1 + s * .4, z), (x, 3.1 + s * .4, z + h)], .07, 'metal', 6) for x, h in ((3.4, .9), (1.2, 1.8), (-.6, 2.5)) for s in (-1, 1)]
    m.ball((-2.2, 3.4, z), 1.9, 'rock', (1.15, 1.1, .95), 12, cut=0); [boulder(m, r, (-2.2 + r.gauss(0, 1.1), 3.4 + r.gauss(0, 1.1), z + .2), r.uniform(.2, .45)) for _ in range(10)]
    # the digger
    m.box((.4, -.9, z + .3), (2.4, .5, .55), 'track', .12); m.box((.4, .7, z + .3), (2.4, .5, .55), 'track', .12); m.box((.2, -.1, z + 1.05), (1.9, 1.5, .9), 'warnpaint', .1); m.box((.5, .25, z + 1.8), (1.0, .8, .8), 'glass', .08, top=.85); m.pipe([(.7, -.6, z + 1.3), (.2, -1.6, z + 3.2), (-.3, -2.7, z + 2.2)], .16, 'warnpaint', 8); m.box((-.35, -2.9, z + 1.9), (.8, .5, .7), 'dark', .06, (25, 0, 10)); lamp(m, 5.2, -4.9 + 7.0, z, 2.6); return m
def silo(m, x, y, z, r, h): m.cyl((x, y, z + h / 2), r, h, 'hull', seg=26); m.ball((x, y, z + h), r, 'hull', (1, 1, .5), 26, cut=0); m.ring((x, y, z + h * .72), r + .02, .07, 'team', seg=26, sub=6); [m.ring((x, y, z + h * q), r + .01, .04, 'dark', seg=26, sub=5) for q in (.2, .45)]
# what is added when a mine, a quarry or a plant goes up a level; it stands in the free corners of the building
@model
def mine_l2(): m = Model('mine_l2'); z = .36; silo(m, 4.3, .4, z, 1.0, 4.6); silo(m, 4.3, -4.4, z, 1.0, 3.8); m.pipe([(4.3, .4, z + 5.1), (4.3, .4, z + 5.8), (1.2, 0, z + 6.6)], .2, 'metal', 10); m.box((-3.9, -3.6, z + 1.0), (2.6, 2.6, 2.0), 'hull', .1); m.box((-3.9, -3.6, z + 2.1), (2.7, 2.7, .25), 'team', .05); m.greeble(-4.8, -3, -4.6, -2.6, z + 2.2, 7, 3, h=(.3, 1.1), w=(.3, .8)); m.pipe([(-2.7, -3.6, z + .9), (-1.4, -1.6, z + .9)], .24, 'rust', 10); return m
@model
def mine_l3():
    m = Model('mine_l3'); z = .36; m.lattice((-3.9, -3.6, z + 2.2), (-3.9, -3.6, z + 9.0), 1.5, .1, 'team', 7, .8); m.cyl((-3.9, -3.6, z + 9.2), .8, .5, 'dark'); m.ball((-3.9, -3.6, z + 9.7), .3, 'glow'); m.ring((0, 0, z + 1.25), 2.1, .16, 'glow', seg=36); m.ring((0, 0, z + 9.7), 2.0, .14, 'glow', seg=36); m.box((0, 0, z + 11.7), (2.2, 2.2, .7), 'hull', .12); m.box((0, 1.15, z + 11.7), (1.6, .08, .34), 'glow', .02)
    [m.pipe([(sx * 1.1, sy * 1.1, z + 10), (sx * 3.6, sy * 3.6, z + .4)], .09, 'glow', 6) for sx, sy in ((1, 1), (-1, 1))]; return m
@model
def quarry_l2():
    m = Model('quarry_l2'); z = .25; m.lattice((-4.6, -4.4, z + 5.5), (-4.6, -4.4, z + 11.5), .9, .08, 'warnpaint', 7); m.lattice((-6.0, -4.9, z + 11.3), (2.6, -1.7, z + 11.3), .7, .06, 'warnpaint', 10); m.box((-5.6, -4.75, z + 10.8), (1.1, .9, .8), 'dark', .06, (0, 0, 20)); m.box((-4.1, -4.2, z + 10.6), (.8, .8, .8), 'glass', .06, (0, 0, 20)); m.pipe([(1.4, -2.15, z + 11.1), (1.4, -2.15, z + 4.4)], .035, 'metal', 5); m.box((1.4, -2.15, z + 3.9), (1.2, .9, .8), 'rock', .06, (0, 0, 12)); silo(m, 4.6, 4.6, z, .85, 3.4); return m
@model
def quarry_l3():
    m = Model('quarry_l3'); z = .25; r = random.Random(9)
    for i in range(3):
        for j in range(3 - i): m.box((-4.9 + (j + i * .5) * 1.25, 4.9, z + .42 + i * .82), (1.15, 1.3, .76), 'rock', .05, (0, 0, r.uniform(-2, 2)))
    m.box((1.6, 5.0, z + .5), (2.4, 1.1, 1.0), 'hull', .08); m.box((1.6, 5.0, z + 1.1), (2.5, 1.2, .2), 'team', .04); m.part('spin', (1.6, 5.0, z + 1.6)); m.cyl((1.6, 5.0, z + 1.6), 1.0, .12, 'metal', seg=36); m.ring((1.6, 5.0, z + 1.6), 1.0, .06, 'glow', seg=36, sub=6); [m.box((1.6 + math.cos(a) * 1.05, 5.0 + math.sin(a) * 1.05, z + 1.6), (.16, .16, .14), 'dark', .01, (0, 0, math.degrees(a))) for a in [TAU * k / 14 for k in range(14)]]; m.part('body'); m.box((4.0, 1.0, z + 3.5), (2.0, 2.0, .5), 'hull', .1); m.box((4.0, 2.02, z + 3.5), (1.6, .08, .26), 'glow', .01); return m
@model
def factory_l2():
    m = Model('factory_l2'); z = .56; m.box((-1.2, .6, z + 7.0), (4.2, 8.2, 1.9), 'hull', .15); m.box((-1.2, .6, z + 7.95), (4.3, 8.3, .3), 'team', .05); m.box((-1.2, .6, z + 7.0), (4.26, 7.2, .7), 'windows', .02); [m.cyl((-1.2, -2.4 + k * 2.0, z + 8.4), .62, .7, 'metal', seg=24) for k in range(4)]; [m.cyl((-1.2, -2.4 + k * 2.0, z + 8.78), .5, .1, 'black', seg=20) for k in range(4)]; m.pipe([(5, 6.3, z + 1.8), (5, 6.3, z + 7.2), (1.0, 4.4, z + 7.2)], .3, 'rust', 12); return m
@model
def factory_l3():
    m = Model('factory_l3'); z = .56; m.box((-1.2, 3.4, z + 10.2), (3.2, 2.6, 4.4), 'hull', .18, top=.86); m.box((-1.2, 4.6, z + 10.8), (2.2, .2, .9), 'glass', .04); m.box((-1.2, 3.4, z + 12.5), (3.0, 2.4, .3), 'team', .06); m.lattice((-1.2, 3.4, z + 12.6), (-1.2, 3.4, z + 16.4), .7, .06, 'metal', 6, .2); m.ball((-1.2, 3.4, z + 16.6), .22, 'glow')
    [m.ring((5, -5.4 + k * 3, z + 2.2), 1.33, .1, 'glow', seg=30, sub=6) for k in range(4)]; [m.box((-6.45, -4.6 + k * 2.3, z + 2.4), (.35, .3, 4.8), 'glow', .03) for k in range(5)]; m.box((6.3, 0, z + 5.0), (1.0, 12.6, .5), 'metal', .06); [m.pipe([(6.3, y, z + 5.2), (6.0, y + .4, z + 6.8), (5.0, y + .9, z + 6.0)], .16, 'warnpaint', 8) for y in (-4.4, -1.2, 2.2)]; return m
if __name__ == '__main__':
    names = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    for n, f in MODELS.items():
        if not names or n in names: f().write()
