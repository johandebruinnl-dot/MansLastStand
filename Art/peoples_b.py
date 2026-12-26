"""Ulumi (reef and shells), Sehrin (crystal), Ghorl (stone and lava), Rootmind (mushrooms), Oolan (trees), Ommi (frogs and lilies), Sarrakh (spiders)."""
from peoples_kit import *
R3 = lambda n, o=0.: [TAU * i / n + o for i in range(n)]
C, S_ = math.cos, math.sin
# ================================================================ Ulumi: shells, tentacles, coral and glass
def coral(k, p, h, q, mat='skin2', r=None, n=3, w=.55):
    """a branch that splits"""
    r = r or random.Random(3); x, y, z = p
    def grow(a, d, L, t, depth):
        b = V(a) + V(d) * L; k.limb([a, tuple(V(a) + V(d) * L * .5 + V((r.uniform(-1, 1), r.uniform(-1, 1), 0)) * L * .12), tuple(b)], (t, t * .7), mat, 7)
        if depth: [grow(tuple(b), (V(d) + V((r.uniform(-1, 1), r.uniform(-1, 1), r.uniform(-.1, .5))) * w).normalized(), L * .72, t * .68, depth - 1) for _ in range(2)]
        else: k.ball(tuple(b), t * 1.1, 'glow', seg=6)
    grow((x, y, z), V((0, 0, 1)), h * .42, q, n)
def tentacle(k, a, d, L, q, ph=0., mat='skin', wob=.10, n=5): a, d = V(a), V(d).normalized(); u = d.cross(V((0, 0, 1)) if abs(d.z) < .9 else V((1, 0, 0))).normalized(); v = u.cross(d); k.limb([tuple(a + d * L * t + (u * S_(ph + t * 5) + v * C(ph * 1.7 + t * 4.2)) * wob * L * t) for t in [i / (n - 1) for i in range(n)]], (q, q * .12), mat, 8)
@of
def ulumi_ship(k, b, r):
    k.shell((0, .10, .05), .30, 'skin', 2.0, .19, 20, .47, .82, 'skin2', math.pi / 2); y, z = .10, -.136; k.lathe([(.13, 0), (.148, .015), (.12, .05), (.05, .085)], 'trim', (0, y - .01, z), 24, (90, 0, 0), (.82, 1, 1)); k.both(lambda s: (k.ball((s * .10, y - .05, z + .06), .030, 'dark', seg=14), k.ball((s * .113, y - .055, z + .063), .018, 'glow', seg=10)))
    for i, a in enumerate(R3(7 + b)): tentacle(k, (C(a) * .07, y - .05, z + S_(a) * .07), (C(a) * .22, -1, S_(a) * .16 + .10), .52 - .05 * (i % 3), .021, i * 1.9, ('skin', 'trim')[i % 2])
    k.both(lambda s: k.blade([(s * .11, .20, -.02), (s * .26, .10, -.02), (s * .30, -.10, -.01)], [(s * .10, .02, -.05), (s * .17, -.03, -.05), (s * .24, -.17, -.03)], .006, 'trim'))
    if b > 0: [k.ball((s * .118, .10 + C(a) * .11, .05 + S_(a) * .11), .012, 'glow', seg=8) for a in R3(3 + b) for s in (-1, 1)]
    if b > 1: k.both(lambda s: [coral(k, (s * .05, .13 - i * .055, .195 - .012 * i), .17, .012, 'trim', random.Random(i + 5), 2) for i in range(b - 1)])
    if b > 2: k.both(lambda s: (k.ball((s * .20, .02, .02), .062, 'glass', (1, 1.3, 1), 20), k.ball((s * .20, .02, .02), .030, 'glow', seg=12), k.ring((s * .20, .02, .02), .063, .006, 'skin2', 'z', 30, 6)))
    if b > 3: k.both(lambda s: k.shell((s * .24, -.12, .02), .13, 'skin2', 1.8, .2, 14, .47, .8, 'skin', math.pi / 2))
    return lambda x, t: (x * .115, .28 - .32 * t, .10 + .05 * S_(math.pi * t)), lambda x: (x * .10, -.10, .03 + .04 * abs(x))
@of
def ulumi_gun(k, r): gunbase(k, .7, 'trim'); k.shell((0, -.2, .9), .75, 'skin', 1.6, .2, 14, .48, .8, 'skin2', -math.pi / 2 + 3.14); k.limb([(0, .2, .75), (0, 1.3, .8), (0, 2.4, .95)], [.36, .24, .13], 'trim', 10); k.ball((0, 2.42, .95), .17, 'glow')
@of
def ulumi_drive(k, r): k.lathe([(.7, 0), (1.05, .5), (.75, 1.1), (1.0, 1.4)], 'skin2', (0, 0, 0), 20, (90, 0, 0), wave=.05, waves=8); k.ball((0, -1.1, 0), .72, 'glow', (1, .6, 1)); [tentacle(k, (C(a) * .9, -1.0, S_(a) * .9), (C(a) * .3, -1, S_(a) * .3), 2.2, .16, a * 3, 'skin') for a in R3(6)]
@of
def ulumi_walker(k, r):
    k.ball((0, 0, 3.0), 1.7, 'skin', (1.25, 1, .55), 24); [k.gem((C(a) * 1.7, S_(a) * 1.35, 3.3), (C(a) * 2.5, S_(a) * 2.0, 3.8), .2, 'skin2', 5) for a in R3(11)]; k.both(lambda s: (k.limb([(s * .5, 1.3, 3.5), (s * .6, 1.7, 4.3)], (.12, .10), 'trim', 8), k.ball((s * .6, 1.75, 4.45), .22, 'glow', seg=10), k.limb([(s * 1.5, 1.0, 3.0), (s * 2.6, 2.2, 3.3), (s * 1.8, 3.4, 3.2)], [.28, .34, .42], 'trim', 10), k.gem((s * 1.8, 3.3, 3.35), (s * .9, 4.7, 3.4), .3, 'skin2', 5), k.gem((s * 1.9, 3.3, 3.0), (s * 1.3, 4.6, 2.8), .24, 'skin2', 5)))
    for i, (s, y) in enumerate(((-1, .5), (1, .5), (-1, -.2), (1, -.2), (-1, -.9), (1, -.9))): k.leg(i, [(s * 1.6, y, 2.9), (s * 2.9, y * 1.4, 3.9), (s * 3.4, y * 1.9, 1.8), (s * 3.7, y * 2.2, .05)], [.26, .22, .16, .04], 'trim')
    k.part('turret', (0, -.3, 3.8)); coral(k, (0, -.8, 3.7), 2.6, .2, 'skin2', random.Random(2), 2); k.limb([(0, -.5, 3.9), (0, .8, 4.7), (0, 2.2, 4.8)], [.42, .30, .2], 'trim'); k.ball((0, 2.3, 4.8), .28, 'glow'); k.part()
@of
def ulumi_heavy(k, r):
    k.shell((0, -.6, 5.0), 4.2, 'skin', 2.0, .19, 22, .47, .85, 'skin2', math.pi / 2 + .5); k.lathe([(1.7, 0), (2.0, .25), (1.6, .8), (.6, 1.1)], 'trim', (0, .5, 2.75), 24, (-75, 0, 0)); k.both(lambda s: (k.ball((s * 1.35, 1.2, 3.4), .42, 'dark', seg=14), k.ball((s * 1.5, 1.45, 3.5), .26, 'glow', seg=10)))
    for i, a in enumerate(R3(7, .2)): c, q = C(a), S_(a); k.leg(i, [(c * 1.0, .6 + q * .8, 2.4), (c * 2.4, .6 + q * 1.9, 1.5), (c * 3.4, .6 + q * 3.0, .3), (c * 4.3, .6 + q * 3.9, .35)], [.55, .46, .3, .06], 'trim')
    k.part('turret', (0, 1.8, 3.0)); k.limb([(0, 1.6, 3.0), (0, 3.0, 3.4), (0, 4.4, 3.3)], [.6, .5, .62], 'trim'); k.ball((0, 4.45, 3.3), .5, 'glow', (1, .6, 1)); k.part()
@of
def ulumi_home(k, r): k.lathe([(4.2, 0), (3.0, .8), (2.0, 1.8), (2.6, 3), (3.6, 3.6)], 'skin2', seg=26, wave=.05, waves=9); k.ball((0, 0, 3.6), 3.6, 'glass', (1, 1, .95), 30, cut=-.05); k.ring((0, 0, 3.6), 3.62, .26, 'skin', seg=44); [k.limb([(C(a) * 3.6, S_(a) * 3.6, 3.6), (C(a) * 2.6, S_(a) * 2.6, 6.0), (0, 0, 7.15)], (.12, .08), 'skin', 6) for a in R3(6)]; k.lathe([(1.2, 3.6), (.8, 4.8), (1.3, 5.6), (.3, 6.3)], 'warm', seg=12); [coral(k, (C(a) * 3.8, S_(a) * 3.8, 0), 4.0, .24, ('trim', 'skin2')[i % 2], random.Random(i), 2) for i, a in enumerate(R3(3, .5))]
@of
def ulumi_tower(k, r):
    k.limb([(0, 0, 0), (1.2, 0, 8), (-1.0, .6, 18), (0, 0, 32)], [3.6, 2.0, 1.6, 1.3], 'skin2', 16); [(k.limb([(0, 0, z - 4), (C(a) * 3, S_(a) * 3, z - 1.4), (C(a) * 5.2, S_(a) * 5.2, z)], [1.1, .7, .9], 'skin2', 9), k.ball((C(a) * 5.4, S_(a) * 5.4, z + 1.4), q, 'glass', (1, 1, .9), 20), k.ring((C(a) * 5.4, S_(a) * 5.4, z + 1.0), q * .97, .16, 'skin', seg=28, sub=6), k.ball((C(a) * 5.4, S_(a) * 5.4, z + 1.2), q * .4, 'glow', seg=10)) for z, a, q in ((10, .4, 2.5), (15, 2.7, 2.9), (21, 4.9, 2.4), (26, 1.3, 2.0))]
    k.shell((0, 0, 37), 5.6, 'skin', 2.0, .19, 20, .47, .85, 'trim', math.pi / 2); k.ball((0, .4, 33.6), 1.6, 'glow'); [tentacle(k, (C(a) * 1.4, S_(a) * 1.4 - 1, 32.6), (C(a), S_(a), -.9), 9, .5, a * 2, 'trim') for a in R3(6)]
@of
def ulumi_hall(k, r):
    k.lathe([(27, 0), (24, 2), (18, 4), (16, 7), (19, 9)], 'skin2', seg=48, wave=.04, waves=14); k.ball((0, 0, 9), 18.5, 'glass', (1, 1, .92), 46, cut=-.02); k.ring((0, 0, 9), 18.7, 1.0, 'skin', seg=72); [k.limb([(C(a) * 18.6, S_(a) * 18.6, 9), (C(a) * 14, S_(a) * 14, 20), (0, 0, 26.4)], (.5, .3), 'skin', 7) for a in R3(10)]
    k.shell((0, 0, 33), 13, 'skin', 2.1, .19, 26, .47, .85, 'skin2', math.pi / 2); [k.lathe([(2.2, 9), (1.3, 14), (2.6, 17), (.1, 23 - i)], ('trim', 'skin2')[i % 2], (C(a) * 8, S_(a) * 8, 0), 14) for i, a in enumerate(R3(5))]; [k.ball((C(a) * 8, S_(a) * 8, 13), 1.5, 'glow', seg=12) for a in R3(5, .6)]
    for i, a in enumerate(R3(8, .2)): coral(k, (C(a) * 25, S_(a) * 25, 0), 16 + 5 * (i % 3), 1.0, ('trim', 'skin2')[i % 2], random.Random(i + 9), 3); k.ball((C(a + .4) * 26, S_(a + .4) * 26, 3.2), 3.0, 'glass', seg=16); k.ball((C(a + .4) * 26, S_(a + .4) * 26, 2.6), 1.3, 'glow', seg=10)
@of
def ulumi_wild(k, r): coral(k, (0, 0, 0), 6.0, .42, 'trim', random.Random(1), 3); coral(k, (1.8, .8, 0), 3.6, .3, 'skin2', random.Random(7), 2); [tentacle(k, (-1.6 + i * .4, -1 + (i % 2) * .5, 0), (0, 0, 1), 4.5 - i * .5, .16, i * 2., 'green') for i in range(4)]
# ================================================================ Sehrin: crystals that think
def cluster(k, c, h, w, n, r, mats=('skin', 'skin2'), lean=.55, up=(0, 0, 1)):
    for i in range(n):
        a = TAU * i / n + r.uniform(-.3, .3); q = r.uniform(.45, .85); k.gem((c[0] + C(a) * w * .5, c[1] + S_(a) * w * .5, c[2] - h * .04), (c[0] + C(a) * (w * .5 + h * lean * q), c[1] + S_(a) * (w * .5 + h * lean * q), c[2] + h * q), w * r.uniform(.24, .40), mats[i % 2], r.choice((5, 6)))
    k.gem((c[0], c[1], c[2] - h * .05), (c[0], c[1], c[2] + h), w * .52, mats[0], 6)
@of
def sehrin_ship(k, b, r):
    k.gem((0, -.34, 0), (0, .5, 0), .074, 'skin', 6, .42, .5); k.gem((0, -.40, 0), (0, .16, .0), .10, 'skin2', 7, .35, .4, .1); n = 6 + 3 * b
    for i in range(n): a = TAU * i / n + .2; q = .8 + .4 * ((i * 7) % 5) / 4; o = .07 + .035 * (i % 3) * (b > 1); k.gem((C(a) * o, -.24 + .05 * (i % 2), S_(a) * o * .8), (C(a) * (.15 + .11 * q), .02 + .20 * q - .10 * (i % 3), S_(a) * (.10 + .07 * q)), .026 + .008 * (i % 2), ('skin2', 'skin', 'trim')[i % 3], 5 + i % 2)
    k.ball((0, -.24, 0), .075, 'glow', (1, 1.2, .8), 14); k.both(lambda s: k.gem((s * .10, -.20, 0), (s * (.34 + .02 * b), .12, .02), .040, 'skin', 5, .4))
    if b > 1: [k.gem((x, y, 0), (x * 1.35, y - .02, s * .19), .026, ('skin', 'trim')[i % 2], 6) for i, (x, y) in enumerate(((-.05, .02), (.05, -.05), (-.05, -.13), (.05, .08))) for s in (-1, 1)]
    if b > 2: [k.gem((C(a) * .33, -.02 + S_(a) * .33 - .06, .0), (C(a) * .33, .10 + S_(a) * .33, .012), .020, 'trim', 5) for a in R3(8, .2) if abs(C(a)) > .3]; k.ring((0, -.08, 0), .30, .004, 'glow', 'z', 60, 5)
    if b > 3: k.both(lambda s: (k.gem((s * .22, -.34, .03), (s * .24, .30, .03), .045, 'skin2', 6, .4), k.ball((s * .22, -.28, .03), .035, 'glow', seg=10)))
    return lambda x, t: (x * (.062 - .02 * (1 - t)), .20 - .38 * t, .058 + .02 * t), lambda x: (x * .045, -.35 + .05 * abs(x), 0)
@of
def sehrin_gun(k, r): cluster(k, (0, 0, 0), .7, .8, 5, random.Random(2), lean=.9); k.part('turret', (0, 0, .25)); k.gem((0, -.8, .95), (0, 2.4, .95), .34, 'skin', 6, .35); [k.gem((C(a) * .5, -.5, .95 + S_(a) * .5), (C(a) * .2, 1.7, .95 + S_(a) * .2), .13, 'trim', 5) for a in R3(4, .8)]; k.ball((0, 2.35, .95), .13, 'glow', seg=8)
@of
def sehrin_drive(k, r): [k.gem((C(a) * .3, 0, S_(a) * .3), (C(a) * 1.35, -1.9 + .3 * (i % 2), S_(a) * 1.35), .36, ('skin', 'skin2')[i % 2], 5) for i, a in enumerate(R3(6))]; k.ball((0, -.8, 0), .72, 'glow', seg=14)
@of
def sehrin_walker(k, r):
    cluster(k, (0, -.2, 3.0), 3.6, 1.7, 6, random.Random(5)); k.gem((0, 0, 3.6), (0, 0, 1.7), .8, 'skin2', 6); k.ball((0, .2, 3.6), .55, 'glow', seg=12)
    for i, a in enumerate(R3(4, TAU / 8)): c, q = C(a), S_(a); k.part(f'leg{i}', (c * .8, q * .8, 3.2)); k.gem((c * .7, q * .7, 3.0), (c * 2.6, q * 2.6, 4.4), .34, 'skin', 5); k.gem((c * 2.5, q * 2.5, 4.3), (c * 3.0, q * 3.0, .05), .30, 'skin2', 5, .25, .6); k.part()
    k.part('turret', (0, .3, 4.6)); k.gem((0, .3, 4.6), (0, 3.2, 4.7), .34, 'trim', 6); k.ball((0, 3.1, 4.7), .17, 'glow', seg=8); k.part()
@of
def sehrin_heavy(k, r):
    k.gem((0, 0, 1.0), (0, 0, 9.4), 1.7, 'skin', 6, .45, .5); k.gem((0, 0, 3.0), (0, 0, .2), 1.3, 'skin2', 6); [k.gem((C(a) * 2.4, S_(a) * 2.4, 2.0 + (i % 2)), (C(a) * 2.7, S_(a) * 2.7, 6.6 + (i % 3)), .55, ('skin2', 'trim')[i % 2], 5, .4) for i, a in enumerate(R3(7))]; k.ring((0, 0, 3.6), 2.5, .09, 'glow'); k.ring((0, 0, 5.4), 2.3, .06, 'glow')
    k.part('turret', (0, 0, 7.0)); k.gem((0, -1.4, 7.0), (0, 4.2, 7.0), .62, 'trim', 6, .4); k.ball((0, 4.0, 7.0), .34, 'glow', seg=10); k.both(lambda s: k.gem((s * .9, -.6, 7.0), (s * .4, 3.0, 7.0), .26, 'skin2', 5)); k.part()
@of
def sehrin_home(k, r): cluster(k, (0, 0, 0), 9.0, 5.4, 7, random.Random(3), lean=.30); k.ball((0, 0, .6), 3.4, 'glow', (1, 1, .16), 16); k.wins((0, 0, 0), 2.25, 2, 4.4, 2, 6, 'glow', .5, .9, skip=.4)
@of
def sehrin_tower(k, r): cluster(k, (0, 0, 0), 17, 7, 8, random.Random(8), lean=.34); k.gem((0, 0, 0), (.6, .4, 45), 3.6, 'skin', 6, .35, .8); k.gem((1.6, -1, 0), (4.0, -3, 32), 2.0, 'skin2', 6, .4, .8); k.gem((-1.6, 1.4, 0), (-4.6, 3, 27), 1.8, 'trim', 5, .4, .8); [k.ring((.2, .1, z), q, .12, 'glow') for z, q in ((18, 4.6), (24, 4.0), (30, 3.2))]
@of
def sehrin_hall(k, r):
    cluster(k, (0, 0, 0), 30, 30, 14, random.Random(6), lean=.36); k.gem((0, 0, 0), (0, 0, 64), 7.6, 'skin', 6, .4, .8); [k.gem((C(a) * 8, S_(a) * 8, 0), (C(a) * 13, S_(a) * 13, 42 - 5 * (i % 3)), 3.8, ('skin2', 'trim', 'skin')[i % 3], 6, .4, .8) for i, a in enumerate(R3(6, .3))]; k.ball((0, 0, 1), 24, 'glow', (1, 1, .06), 40)
    [k.gem((C(a) * 22, S_(a) * 22, 30 + 4 * (i % 2)), (C(a) * 22, S_(a) * 22, 41 + 4 * (i % 2)), 1.5, 'trim', 6, .5, .02) for i, a in enumerate(R3(9))]; k.ring((0, 0, 35), 22, .22, 'glow', seg=80, sub=6)
@of
def sehrin_wild(k, r): cluster(k, (0, 0, 0), 5.2, 2.2, 6, random.Random(12), ('skin2', 'trim'), .42)
# ================================================================ Ghorl: walking stone with a warm middle
def slab(k, c, d, mat='skin', rot=(0, 0, 0), top=.86, topy=None): k.box(c, d, mat, .10, rot, top, topy)
def stoneface(k, x, y, z, q, d=1):
    """a face cut into a cliff; looks to +y"""
    P = lambda a, b, c: (x + a * q, y + b * q, z + c * q); slab(k, P(0, 0, 0), (2.4 * q, 1.2 * q, 3.0 * q), top=.8); slab(k, P(0, .62, .62), (2.2 * q, .5 * q, .42 * q), 'skin2', top=.9); slab(k, P(0, .72, .02), (.46 * q, .55 * q, 1.0 * q), top=.55); k.both(lambda s: k.box(P(s * .55, .56, .26), (.55 * q, .2 * q, .22 * q), 'glow', .2)); slab(k, P(0, .62, -.78), (1.3 * q, .4 * q, .34 * q), 'skin2'); slab(k, P(0, .60, -1.25), (1.5 * q, .5 * q, .5 * q), top=.8)
@of
def ghorl_ship(k, b, r):
    n = 3 + (b > 1) + (b > 3); ys = [.36 - .72 * i / (n - 1) for i in range(n)]; w = [.115, .165, .15, .16, .12] if n == 5 else [.12, .17, .165, .12] if n == 4 else [.125, .175, .135]; k.limb([(0, .40, 0), (0, 0, .0), (0, -.42, 0)], [.045, .066, .05], 'glow', 10)
    for i, (y, q) in enumerate(zip(ys, w)): k.rock((0, y, 0), (q, .72 / n * .56 + .02, q * .78), 'skin', 31 + i + b * 7, 20, 3, deep=.66); k.box((0, y, q * .60), (q * 1.05, .28 / n * 1.3, q * .30), 'skin2', .12, top=.8); k.both(lambda s: k.box((s * q * .86, y, -.01), (q * .3, .30 / n * 1.3, q * .7), 'skin2', .12, top=.8))
    k.both(lambda s: (k.rock((s * .235, .0, -.01), (.05, .17, .05), 'skin', 77 + b, 14, 2), k.limb([(s * .10, .03, 0), (s * .235, .02, -.01), (s * .10, -.10, 0)], (.022, .022), 'glow', 7)))
    [k.box((x, y, h * .5 + .08), (.026, .026, h), 'skin2', .1, top=.75) for x, y, h in [(s * .05, .20 - i * .13, .10 + .03 * (i % 2)) for i in range(b) for s in (-1, 1)]]
    if b > 2: stoneface(k, 0, .42, .02, .072)
    if b > 3: k.both(lambda s: (k.rock((s * .30, -.10, 0), (.075, .20, .075), 'skin', 91, 16), k.box((s * .30, -.08, .06), (.07, .14, .05), 'skin2', .1, top=.7)))
    def gun(x, t): y, q = min(zip(ys, w), key=lambda p: abs(p[0] - (.30 - .62 * t))); return (x * q * .42, y + (.03 if n < 4 else 0), q * .74)
    return gun, lambda x: (x * .075, -.40, 0)
@of
def ghorl_gun(k, r): k.rock((0, 0, .1), (.9, .9, .35), 'skin', 3, 12, 2); k.part('turret', (0, 0, .25)); k.box((0, -.1, .85), (1.3, 1.6, 1.0), 'skin', .12, top=.8); k.box((0, 1.4, .92), (.72, 2.0, .66), 'skin2', .1); k.box((0, 2.42, .92), (.42, .1, .38), 'glow', .1); k.box((0, .5, 1.0), (1.34, .12, .74), 'glow', .05)
@of
def ghorl_drive(k, r): k.rock((0, -.5, 0), (1.15, .95, 1.1), 'skin', 6, 16, 2); k.box((0, -1.3, 0), (1.3, .3, 1.2), 'skin2', .1); k.box((0, -1.42, 0), (1.0, .14, .9), 'glow', .1)
@of
def ghorl_walker(k, r):
    k.rock((0, 0, 4.7), (1.9, 1.25, 1.55), 'skin', 12, 18); k.rock((0, .35, 6.5), (.62, .62, .6), 'skin', 5, 14, 2); k.both(lambda s: k.box((s * .22, .93, 6.55), (.22, .1, .12), 'glow', .2)); k.ball((0, .7, 4.7), .75, 'glow', (1, .75, 1), 12); [k.box((x, 1.15, z), (.12, .14, 1.0), 'glow', .1, (0, a, 0)) for x, z, a in ((-.8, 4.8, 28), (.9, 4.4, -22), (.1, 3.7, 80))]; k.rock((0, 0, 3.2), (1.1, .9, .7), 'skin2', 9, 12, 2)
    for i, s in enumerate((-1, 1)): k.part(f'leg{i}', (s * .75, 0, 3.0)); k.rock((s * .85, .05, 2.1), (.62, .66, 1.0), 'skin', 20 + i, 14, 2); k.rock((s * .9, .15, .6), (.75, .95, .65), 'skin2', 24 + i, 14, 2); k.part()
    k.part('turret', (0, 0, 5.4)); k.both(lambda s: (k.rock((s * 2.2, .2, 5.1), (.72, .75, .8), 'skin2', 30, 14, 2), k.rock((s * 2.5, .9, 3.8), (.5, .55, 1.0), 'skin', 33, 14, 2, (-25, 0, 0)), k.rock((s * 2.4, 1.7, 3.0), (.75, .85, .75), 'skin', 36, 14, 2))); k.rock((0, 1.8, 5.5), (.4, 1.1, .4), 'skin2', 3, 10, 2); k.ball((0, 2.8, 5.5), .3, 'glow', seg=8); k.part()
@of
def ghorl_heavy(k, r):
    k.box((0, 0, 3.4), (5.2, 6.4, 1.8), 'skin', .12, top=.82); k.box((0, 0, 4.7), (4.0, 5.0, .9), 'skin2', .12, top=.85); k.box((0, 0, 3.4), (5.3, 6.5, .16), 'glow', .05); stoneface(k, 0, 3.2, 3.9, .95)
    for i, (x, y) in enumerate(((-2.1, 2.2), (2.1, 2.2), (-2.1, -2.2), (2.1, -2.2))): k.part(f'leg{i}', (x, y, 2.8)); k.box((x * 1.15, y, 1.4), (1.5, 1.6, 2.8), 'skin', .14, top=.8); k.box((x * 1.15, y, .3), (1.9, 2.0, .6), 'skin2', .14); k.part()
    k.part('turret', (0, -.6, 5.2)); k.box((0, -.6, 5.6), (2.4, 2.6, 1.0), 'skin2', .14, top=.8); k.box((0, .6, 6.9), (1.2, 5.4, 1.1), 'skin', .12, (16, 0, 0), .8); k.box((0, 3.25, 7.7), (.7, .3, .6), 'glow', .1, (16, 0, 0)); k.part()
@of
def ghorl_home(k, r): k.rock((0, 0, 1.4), (5.2, 4.8, 4.0), 'skin', 17, 18); k.box((0, 3.6, 1.9), (3.4, 2.4, 3.8), 'skin2', .1, top=.85); k.box((0, 4.85, 1.5), (1.4, .16, 2.6), 'glow', .05); [k.box((s * 2.4, 3.9, 2.6), (.9, .9, 5.2), 'skin', .12, top=.8) for s in (-1, 1)]; k.box((0, 3.9, 5.4), (6.2, 1.2, .8), 'skin', .12); k.box((.6, -.4, 5.6), (1.6, 1.6, 2.4), 'skin2', .12, top=.75); k.box((.6, -.4, 6.85), (.8, .8, .2), 'glow', .1)
@of
def ghorl_tower(k, r):
    z = 0
    for i, (w, h) in enumerate(((9, 8), (7.4, 8), (6.2, 8), (5.0, 7), (3.8, 6))): k.box((0, 0, z + h / 2), (w, w, h), ('skin', 'skin2')[i % 2], .06, (0, 0, i * 11), .88); k.box((0, 0, z + h + .1), (w * .8, w * .8, .5), 'glow', .05, (0, 0, i * 11)); k.wins((0, 0, z), w * .47, h * .35, h * .35, 1, 4, 'glow', .7, 2.4, off=math.radians(i * 11), skip=0); z += h + .3
    k.box((0, 0, z + 2.6), (2.0, 2.0, 5.2), 'skin', .1, (0, 0, 60), .5); [k.rock((C(a) * 5.4, S_(a) * 5.4, 1), (2, 2, 3.4), 'skin', 60 + i, 14, 2) for i, a in enumerate(R3(6, .4))]
@of
def ghorl_hall(k, r):
    for i in range(6): w = 54 - i * 8.2; k.box((0, 0, 2.6 + i * 5.2), (w, w, 5.2), ('skin', 'skin2')[i % 2], .04, top=.95); k.box((0, 0, 5.25 + i * 5.2), (w * .93, w * .93, .35), 'glow', .05) if i % 2 else None
    k.box((0, 24, 10), (9, 16, 1.0), 'skin2', .1, (-37, 0, 0)); stoneface(k, 0, 6, 37, 5.2); k.box((0, 0, 41), (10, 9, 10), 'skin', .1, top=.75); [k.box((C(a) * 31, S_(a) * 31, 9), (4.4, 4.4, 18), 'skin', .1, (0, 0, math.degrees(a)), .7) for a in R3(8, TAU / 16)]; [k.box((C(a) * 31, S_(a) * 31, 18.6), (2.4, 2.4, 1.2), 'glow', .1, (0, 0, math.degrees(a))) for a in R3(8, TAU / 16)]; k.both(lambda s: k.limb([(s * 9, 8, 34), (s * 14, 21, 20), (s * 17, 29, 6), (s * 20, 40, .2)], (1.0, 1.6), 'glow', 6, .4))
@of
def ghorl_wild(k, r): [k.rock((x, y, h * .4), (.8, .8, h * .62), 'skin', int(h * 9), 14, 2) for x, y, h in ((0, 0, 6), (1.8, .6, 3.4), (-1.3, 1.2, 2.4))]; k.ball((.4, .5, .1), 1.6, 'glow', (1, 1, .12), 12)
# ================================================================ Rootmind: one mushroom with two hundred worlds
def mush(k, c, R, h, rot=(0, 0, 0), mat='skin', spots=5, seg=30, gills=True, r=None):
    """a cap: its rim lies at c"""
    r = r or random.Random(int(R * 100) + 1); k.lathe([(R * .22, h * .04), (R * .8, h * .02), (R, 0), (R * 1.01, h * .12), (R * .90, h * .42), (R * .66, h * .72), (R * .34, h * .93), (.001, h)], mat, c, seg, rot, wave=.02, waves=5)
    if gills: k.lathe([(R * .14, -h * .22), (R * .5, -h * .10), (R * .93, h * .01), (R * .5, h * .1)], 'skin2', c, seg * 2, rot, wave=.035, waves=seg // 2)
    M_ = Model.M(c, rot)
    for i in range(spots): a = r.uniform(0, TAU); t = r.uniform(.3, .85); p = M_ @ V((C(a) * R * t, S_(a) * R * t, h * (1 - t ** 2.4) * .98)); k.ball(tuple(p), R * r.uniform(.045, .085), 'glow', seg=8)
@of
def rootmind_ship(k, b, r):
    F = (-90, 0, 0); mush(k, (0, .20, .02), .235, .26, F, spots=8 + b * 2); k.limb([(0, .22, .02), (0, .02, .03), (0, -.18, .015), (0, -.34, 0)], [.060, .046, .058, .03], 'skin2', 16); k.lathe([(.05, 0), (.105, -.03), (.10, -.045), (.05, -.02)], 'trim', (0, .07, .025), 26, F, wave=.10, waves=7)
    for i, a in enumerate(R3(8 + b * 2)): L = .34 + .10 * ((i * 5) % 4) / 3; k.limb([(C(a) * .03, -.26, S_(a) * .03), (C(a) * .09, -.32 - L * .1, S_(a) * .08), (C(a + .5) * .10, -.30 - L * .35, S_(a + .5) * .085), (C(a + .2) * .15, -.26 - L * .62, S_(a + .2) * .12)], [.014, .010, .006, .001], ('skin2', 'trim')[i % 2], 7)
    M = [(.13, -.02, .07, .10), (-.13, -.06, .06, .085), (.09, -.18, -.06, .065), (-.10, .04, -.07, .07), (.02, -.12, .13, .085), (-.17, -.20, .0, .075), (.19, -.16, .01, .08), (-.05, -.20, .12, .055)]
    for x, y, z, q in M[:2 + b * (b + 1) // 2 if b < 3 else 8]: k.limb([(0, y - .10, .01), (x * .7, y - .07, z * .7), (x, y, z)], (.018, .014), 'skin2', 8); mush(k, (x, y, z), q, q * 1.0, F, ('trim', 'skin')[x > 0], 4, 20)
    if b > 3: k.both(lambda s: (k.limb([(s * .03, -.10, 0), (s * .22, -.06, -.02), (s * .27, .06, -.02)], (.026, .022), 'skin2', 10), mush(k, (s * .27, .06, -.02), .13, .14, F, spots=6, seg=24)))
    return lambda x, t: (x * .060, .10 - .34 * t, .070 + .01 * abs(x)), lambda x: (x * .07, -.27, .0)
@of
def rootmind_gun(k, r): k.lathe([(.7, 0), (.5, .3), (.4, .5)], 'skin2', wave=.08, waves=6); k.part('turret', (0, 0, .25)); k.limb([(0, -.4, .7), (0, .6, .95), (0, 1.7, .95)], [.42, .34, .30], 'skin2'); mush(k, (0, 1.55, .95), .62, .8, (-90, 0, 0), spots=4, seg=18); k.ball((0, 2.36, .95), .16, 'glow')
@of
def rootmind_drive(k, r): k.lathe([(.5, 0), (.8, .5), (1.2, 1.2), (.7, 1.0)], 'skin', (0, 0, 0), 22, (90, 0, 0), wave=.06, waves=6); k.ball((0, -1.0, 0), .68, 'glow', (1, .6, 1)); [k.limb([(C(a) * .7, -.7, S_(a) * .7), (C(a) * 1.1, -1.8, S_(a) * 1.1), (C(a + .4) * .8, -3.0, S_(a + .4) * .8)], (.10, .01), 'skin2', 6) for a in R3(7)]
@of
def rootmind_walker(k, r):
    k.limb([(0, 0, 2.2), (.1, 0, 3.4), (0, 0, 4.9)], [.85, .60, .52], 'skin2', 16); mush(k, (0, 0, 4.8), 2.5, 1.9, spots=9); k.lathe([(.5, 4.2), (1.1, 3.7), (1.0, 3.6), (.5, 3.9)], 'trim', seg=24, wave=.1, waves=7); k.both(lambda s: k.ball((s * .28, .58, 3.4), .13, 'glow', seg=8))
    for i, a in enumerate(R3(5, .3)): c, q = C(a), S_(a); k.leg(i, [(c * .5, q * .5, 2.4), (c * 1.4, q * 1.4, 2.0), (c * 1.9, q * 1.9, .8), (c * 2.7, q * 2.7, .06)], [.42, .30, .2, .04], 'skin2')
    k.part('turret', (0, .3, 3.0)); k.limb([(0, .4, 2.9), (0, 1.4, 3.1), (0, 2.4, 3.4)], [.34, .26, .2], 'skin2'); mush(k, (0, 2.3, 3.4), .48, .45, (-80, 0, 0), 'trim', 2, 14); k.ball((0, 2.8, 3.45), .17, 'glow', seg=8); k.part()
@of
def rootmind_heavy(k, r):
    k.ball((0, -.3, 3.6), 2.9, 'skin', (1, 1.05, .86), 30); [k.ball((C(a) * q, S_(a) * q - .3, 3.6 + math.sqrt(max(0, 1 - (q / 2.9) ** 2)) * 2.45), .28, 'trim', seg=8) for a, q in [(i * 2.4, .6 + (i % 5) * .5) for i in range(16)]]; k.lathe([(1.4, .2), (2.4, .9), (2.9, 2.2), (2.6, 2.6)], 'skin2', (0, -.3, 0), 30, wave=.05, waves=10); [mush(k, (C(a) * 3.0, S_(a) * 3.0 - .3, 1.6 + (i % 2) * .7), .9, .8, spots=3, seg=16, mat='trim') for i, a in enumerate(R3(6, .5))]
    for i, a in enumerate(R3(6)): c, q = C(a), S_(a); k.leg(i, [(c * 1.7, q * 1.7 - .3, 1.4), (c * 3.2, q * 3.2 - .3, 1.3), (c * 4.4, q * 4.4 - .3, .08)], [.6, .4, .06], 'skin2')
    k.part('turret', (0, -.3, 6.0)); k.lathe([(1.0, 5.8), (.8, 6.6), (1.2, 7.6), (.8, 7.3)], 'skin2', (0, -.3, 0), 22, wave=.05, waves=6); k.limb([(0, -.3, 6.4), (0, 1.0, 7.0), (0, 2.6, 7.2)], [.7, .6, .8], 'skin2'); k.ball((0, 2.6, 7.2), .62, 'glow', (1, .6, 1)); k.part()
@of
def rootmind_home(k, r): k.limb([(0, 0, 0), (.3, 0, 2.4), (0, 0, 5.4)], [2.5, 1.7, 1.5], 'skin2', 18); mush(k, (0, 0, 5.2), 4.8, 3.8, spots=10); k.wins((.2, 0, 0), 1.85, 1.6, 3.6, 2, 6, 'glow', .55, .8); k.box((0, 2.1, 1.0), (1.1, .5, 1.9), 'glow', .2); [(k.limb([(x, y, 0), (x, y, h)], (.5, .36), 'skin2', 10), mush(k, (x, y, h), q, q * .85, spots=3, seg=18, mat='trim')) for x, y, h, q in ((3.6, 1.8, 1.8, 1.6), (-3.2, 2.4, 2.6, 1.4), (-2.4, -3.2, 1.4, 1.5))]
@of
def rootmind_tower(k, r):
    k.limb([(0, 0, 0), (1.4, .5, 10), (-.8, -.4, 22), (0, 0, 35)], [3.8, 2.2, 1.7, 1.4], 'skin2', 18); mush(k, (0, 0, 34.5), 8.6, 7.4, spots=14, seg=40); [(k.limb([(0, 0, z - 5), (C(a) * 3.4, S_(a) * 3.4, z - 2.4), (C(a) * 5.2, S_(a) * 5.2, z)], (1.0, .7), 'skin2', 10), mush(k, (C(a) * 5.2, S_(a) * 5.2, z), q, q * .8, spots=5, seg=24, mat=('trim', 'skin')[i % 2])) for i, (z, a, q) in enumerate(((9, .3, 3.4), (15, 2.6, 3.9), (21, 4.6, 3.2), (26, 1.2, 2.8)))]; k.wins((.2, 0, 0), 2.7, 4, 30, 8, 5, 'glow', .4, 1.0, R2=1.6); [k.limb([(C(a) * 3.0, S_(a) * 3.0, 2.4), (C(a) * 5.4, S_(a) * 5.4, .8), (C(a) * 8, S_(a) * 8, .1)], (.9, .1), 'skin2', 8) for a in R3(7)]
@of
def rootmind_hall(k, r):
    k.limb([(0, 0, 0), (0, 0, 12), (0, 0, 34)], [15, 8.5, 7], 'skin2', 34); mush(k, (0, 0, 33), 31, 22, spots=40, seg=72); k.lathe([(7.5, 24), (13, 21), (12.6, 20.4), (7.6, 22)], 'trim', seg=48, wave=.08, waves=11); k.wins((0, 0, 0), 9.4, 6, 18, 4, 12, 'glow', 1.0, 2.2, R2=7.8); [k.limb([(C(a) * 11, S_(a) * 11, 6), (C(a) * 20, S_(a) * 20, 4), (C(a + .2) * 29, S_(a + .2) * 29, 1.4), (C(a + .1) * 38, S_(a + .1) * 38, .1)], [3.0, 2.2, 1.3, .2], 'skin2', 10) for a in R3(9)]
    for i, a in enumerate(R3(11, .3)): R = 22 + 6 * (i % 2); h = 6 + 4 * (i % 3); k.limb([(C(a) * R, S_(a) * R, 0), (C(a) * R * 1.03, S_(a) * R * 1.03, h * .5), (C(a) * R, S_(a) * R, h)], (1.2, .8), 'skin2', 10); mush(k, (C(a) * R, S_(a) * R, h), 3.6 + (i % 3), 3.2 + (i % 3) * .7, spots=6, seg=24, mat=('trim', 'skin')[i % 2])
    [k.limb([(C(a) * q, S_(a) * q, 33.5), (C(a) * q * 1.02, S_(a) * q * 1.02, 27 - (i % 4) * 2)], (.12, .04), 'glow', 5) for i, (a, q) in enumerate([(j * 2.4, 14 + (j % 5) * 3) for j in range(24)])]
@of
def rootmind_wild(k, r): [(k.limb([(x, y, 0), (x + .2, y, h * .5), (x, y, h)], (q * .24, q * .16), 'skin2', 8), mush(k, (x, y, h), q, q * .8, spots=3, seg=16, mat=('skin', 'trim')[i % 2], gills=q > 1)) for i, (x, y, h, q) in enumerate(((0, 0, 4.6, 1.9), (1.8, .8, 2.4, 1.1), (-1.5, 1.0, 1.6, .9), (.4, -1.8, 1.2, .8)))]
# ================================================================ Oolan: trees that dream
def crown(k, c, R, n, r, mats=('skin2', 'green'), up=(0, 0, 1), flat=.6):
    U = V(up).normalized(); X = U.cross(V((0, 1, 0)) if abs(U.y) < .9 else V((1, 0, 0))).normalized(); Y = U.cross(X)
    for i in range(n): a = i * 2.4; e = r.uniform(-.1, 1.0) * flat; d = (X * C(a) + Y * S_(a)) * (1 - .3 * e) + U * e; p = V(c) + d * R * .10; k.leaf(tuple(p), tuple(V(c) + d * R * r.uniform(.75, 1.05)), R * .46, mats[i % 2], R * .02, tuple(U), .10, 5)
@of
def oolan_ship(k, b, r):
    k.limb([(0, .46, .01), (0, .30, .02), (.012, .08, .015), (-.012, -.14, .012), (0, -.32, 0)], [.006, .046, .075, .062, .034], 'skin', 14, .9); [k.limb([(C(a) * .055, .28, .02 + S_(a) * .05), (C(a + .7) * .080, .06, .015 + S_(a + .7) * .072), (C(a + 1.5) * .062, -.18, .01 + S_(a + 1.5) * .056), (C(a + 2.0) * .06, -.34, S_(a + 2.0) * .05), (C(a + 2.3) * .13, -.50, S_(a + 2.3) * .10)], [.004, .013, .013, .012, .001], 'trim', 7) for a in R3(6)]
    def side(s, y, q, z=.04, up=.05): k.limb([(s * .05, y, z), (s * .13 * q, y + .01, z + up), (s * .19 * q, y - .02, z + up * 1.4)], (.012, .006), 'trim', 7); [k.leaf((s * (.09 + .05 * i) * q, y + .005 - .01 * i, z + up * (.6 + .4 * i)), (s * (.20 + .10 * i) * q, y + (.13 - .16 * i) * q, z + up * (1 + .5 * i)), .115 * q, ('skin2', 'green')[i % 2], .004, curl=.12) for i in range(3)]; k.leaf((s * .08 * q, y - .02, z + up * .6), (s * .17 * q, y - .25 * q, z + up), .10 * q, 'skin2', .004, curl=.1)
    k.both(lambda s: [side(s, .16, 1.15)] + ([side(s, -.06, 1.0, .03, .02)] if b > 0 else []) + ([side(s, -.18, .85, .02, .09)] if b > 1 else [])); k.gem((0, .40, .01), (0, .5, .01), .014, 'glow', 6); k.lamps([(s * .062, .20 - .10 * i, .055) for i in range(3 + b) for s in (-1, 1)], .009)
    if b > 1: [(k.limb([(0, y, .06), (.01, y, .12), (0, y - .01, .15 + .01 * b)], (.014, .008), 'skin', 8), crown(k, (0, y - .01, .15 + .01 * b), .10, 9, random.Random(int(y * 100) + 40))) for y in [.12 - .13 * i for i in range(b - 1)]]
    if b > 3: k.both(lambda s: (k.limb([(s * .05, -.04, 0), (s * .20, -.02, -.03), (s * .22, .14, -.03)], [.022, .030, .004], 'skin', 10), crown(k, (s * .21, .0, -.01), .10, 8, random.Random(3))))
    return lambda x, t: (x * .052, .24 - .44 * t, .075 + .010 * S_(math.pi * t) - .008 * abs(x)), lambda x: (x * .07, -.30, .0)
@of
def oolan_gun(k, r): [k.limb([(C(a) * .9, S_(a) * .9, 0), (C(a) * .4, S_(a) * .4, .3), (0, 0, .5)], (.14, .2), 'trim', 6) for a in R3(5)]; k.part('turret', (0, 0, .25)); k.limb([(0, -.6, .8), (0, .5, .95), (0, 2.2, .95)], [.3, .42, .16], 'skin'); [k.leaf((C(a) * .3, .5, .95 + S_(a) * .3), (C(a) * .85, 1.7, .95 + S_(a) * .85), .5, 'skin2', .03, (C(a), 0, S_(a)), -.1) for a in R3(5, .3)]; k.ball((0, 2.3, .95), .2, 'glow', seg=8)
@of
def oolan_drive(k, r): k.lathe([(.6, 0), (.95, .5), (.8, 1.1)], 'skin', (0, 0, 0), 14, (90, 0, 0), wave=.05, waves=5); k.ball((0, -1.0, 0), .66, 'glow'); [k.leaf((C(a) * .7, -.6, S_(a) * .7), (C(a) * 1.3, -2.6, S_(a) * 1.3), .8, ('skin2', 'green')[i % 2], .04, (C(a), 0, S_(a)), .1) for i, a in enumerate(R3(6))]
@of
def oolan_walker(k, r):
    k.limb([(0, 0, 2.4), (.1, .1, 3.8), (0, 0, 5.4), (0, -.2, 6.6)], [.62, .55, .50, .22], 'skin', 13); crown(k, (0, -.2, 6.6), 2.6, 15, random.Random(4), flat=.8); k.both(lambda s: (k.ball((s * .24, .46, 4.9), .11, 'glow', (1.2, 1, .7), 8), k.limb([(s * .4, 0, 4.7), (s * 1.6, .4, 4.9), (s * 2.1, 1.3, 4.0), (s * 1.9, 2.2, 3.6)], [.28, .20, .15, .05], 'trim', 8), crown(k, (s * 1.6, .4, 5.0), .9, 6, random.Random(2))))
    for i, a in enumerate(R3(3, math.pi / 2)): c, q = C(a), S_(a); k.leg(i, [(c * .3, q * .3, 2.8), (c * 1.1, q * 1.1, 2.0), (c * 1.4, q * 1.4, .8), (c * 2.3, q * 2.3, .06)], [.45, .36, .26, .05], 'skin');
    k.part('turret', (0, .3, 5.0)); k.limb([(0, .3, 5.2), (0, 1.4, 5.5), (0, 2.6, 5.4)], [.24, .2, .12], 'trim'); k.gem((0, 2.3, 5.4), (0, 3.1, 5.4), .24, 'glow', 6); k.part()
@of
def oolan_heavy(k, r):
    k.limb([(0, 4.6, 2.6), (0, 2.6, 3.0), (.2, 0, 3.1), (0, -2.8, 2.9), (0, -4.4, 3.2)], [.9, 1.25, 1.45, 1.2, .7], 'skin', 15); k.ball((0, 4.6, 2.6), .7, 'glow', (1, .5, 1), 12); [k.limb([(C(a) * 1.2, 3 - i, 3 + S_(a) * 1.2), (C(a + 1) * 1.5, .5 - i * .5, 3 + S_(a + 1) * 1.45), (C(a + 2) * 1.2, -2.6, 3 + S_(a + 2) * 1.2)], (.2, .12), 'trim', 6) for i, a in enumerate(R3(5))]; [crown(k, (s * .8, y, 4.1), 1.9, 9, random.Random(int(y) + 9)) for s, y in ((-1, 2.4), (1, -2.4), (-1, -1.6), (1, 2.0))]
    for i, (s, y) in enumerate(((-1, 2.6), (1, 2.6), (-1, 0), (1, 0), (-1, -2.6), (1, -2.6))): k.leg(i, [(s * .9, y, 2.7), (s * 2.6, y + .4, 3.2), (s * 3.3, y + .5, 1.3), (s * 4.2, y + .9, .05)], [.5, .4, .28, .05], 'skin')
    k.part('turret', (0, -.2, 4.5)); k.limb([(0, -.2, 4.4), (0, -.4, 5.6)], (.6, .45), 'skin'); k.limb([(0, -2.2, 5.4), (0, .4, 6.2), (0, 3.2, 6.5)], [.3, .5, .26], 'trim'); k.both(lambda s: k.limb([(0, .8, 6.2), (s * 1.6, .4, 6.3), (s * 2.5, -.8, 6.3)], [.26, .2, .05], 'skin', 8)); k.gem((0, 2.8, 6.45), (0, 4.6, 6.6), .34, 'glow', 6); k.part()
def bigtree(k, h, q, r, branches=5, crowns=2.0, platforms=(), roots=7):
    k.limb([(0, 0, 0), (q * .3, q * .1, h * .33), (-q * .2, q * .1, h * .66), (0, 0, h)], [q * 1.25, q * .8, q * .62, q * .4], 'skin', 16); [k.limb([(C(a) * q * .8, S_(a) * q * .8, q * 1.0), (C(a) * q * 1.6, S_(a) * q * 1.6, q * .4), (C(a + .2) * q * 2.6, S_(a + .2) * q * 2.6, .05)], (q * .42, q * .05), 'skin', 8) for a in R3(roots)]
    for i in range(branches): a = i * 2.4 + .5; z = h * (.55 + .42 * i / branches); L = q * (3.0 - .9 * i / branches); p = (C(a) * L, S_(a) * L, z + L * .55); k.limb([(0, 0, z), (C(a) * L * .5, S_(a) * L * .5, z + L * .2), p], (q * .34, q * .12), 'skin', 8); crown(k, p, q * crowns, 11, r)
    crown(k, (0, 0, h), q * crowns * 1.3, 15, r)
    for z, R in platforms: k.lathe([(q * .7, z - .9), (R, z), (R, z + .35), (q * .7, z + .35)], 'trim', seg=20); [k.ball((C(a) * R * .96, S_(a) * R * .96, z + .8), .24, 'glow', seg=6) for a in R3(8)]
@of
def oolan_home(k, r): bigtree(k, 8.5, 1.5, random.Random(2), 4, 1.7, ((4.2, 3.6),), 6); [k.lathe([(1.5, z), (1.7, z + 1.4), (.1, z + 3.0)], 'skin2', (C(a) * 2.6, S_(a) * 2.6, 0), 9) for z, a in ((4.5, .6), (4.5, 2.9), (4.5, 4.9))]; k.wins((0, 0, 0), 1.35, 1.2, 3.0, 2, 4, 'glow', .4, .8)
@of
def oolan_tower(k, r): bigtree(k, 36, 3.0, random.Random(5), 8, 1.9, ((9, 7.0), (16, 6.2), (23, 5.4), (29, 4.6)), 8); [k.lathe([(1.8, z), (2.1, z + 1.8), (.1, z + 4)], 'skin2', (C(a) * 4.6, S_(a) * 4.6, 0), 10) for z, a in ((9.3, .6), (9.3, 2.7), (16.3, 4.6), (16.3, 1.6), (23.3, 3.4))]; k.wins((0, 0, 0), 2.7, 4, 28, 9, 5, 'glow', .45, 1.0, R2=1.8)
@of
def oolan_hall(k, r):
    q = random.Random(7); bigtree(k, 42, 6.8, q, 9, 1.9, ((12, 15), (21, 12.5), (30, 10)), 11)
    for i, a in enumerate(R3(6, .3)): x, y = C(a) * 25, S_(a) * 25; k.limb([(x, y, 0), (x * .95, y * .95, 12), (x * .6, y * .6, 24), (x * .2, y * .2, 30)], [2.6, 1.8, 1.3, .9], 'skin', 12); crown(k, (x * .95, y * .95, 14), 8, 14, q); [k.limb([(x, y, 2), (x + C(a + j) * 5, y + S_(a + j) * 5, .05)], (1.1, .1), 'skin', 7) for j in (-.9, 0, .9)]; k.ball((x * .55, y * .55, 19), 1.0, 'glow', seg=10)
    k.box((0, 7.6, 3.6), (4.2, 1.4, 6.4), 'glow', .3, top=.5); k.wins((0, 0, 0), 7.0, 5, 34, 9, 8, 'glow', .8, 1.8, R2=4.0)
@of
def oolan_wild(k, r): bigtree(k, 5.6, .55, random.Random(9), 3, 3.0, (), 5); [k.limb([(C(a) * 1.5, S_(a) * 1.5, 0), (C(a) * 1.9, S_(a) * 1.9, 1.6)], (.06, .03), 'skin2', 5) for a in R3(5)]; k.lamps([(C(a) * 1.9, S_(a) * 1.9, 1.75) for a in R3(5)], .2)
# ================================================================ Ommi: bubbles, lily pads and wet green skin
def pad(k, c, R, mat='skin2', rot=(0, 0, 0), notch=.45, rim=True):
    n = 26; k.m.prism([(0, 0)] + [(C(notch / 2 + (TAU - notch) * i / n) * R * k.k, S_(notch / 2 + (TAU - notch) * i / n) * R * k.k) for i in range(n + 1)], R * .06 * k.k, mat, k.v(c), rot, R * .02 * k.k); [k.box((c[0] + C(a) * R * .5, c[1] + S_(a) * R * .5, c[2] + R * .035), (R * .9, R * .03, R * .03), 'skin', .1, (0, 0, math.degrees(a))) for a in R3(7, notch)] if R > .9 else None
@of
def ommi_ship(k, b, r):
    k.ball((0, .04, 0), .22, 'skin', (.92, 1.5, .52), 32); k.ball((0, .06, -.035), .20, 'skin2', (.86, 1.45, .50), 26); k.both(lambda s: (k.ball((s * .115, .24, .085), .062, 'skin', seg=20), k.ball((s * .120, .262, .096), .050, 'glass', seg=18), k.ball((s * .124, .285, .102), .024, 'glow', seg=10))); k.ball((0, .20, -.075), .10, 'trim', (1.25, 1, .7), 20); k.limb([(-.13, .27, -.01), (0, .355, -.022), (.13, .27, -.01)], (.006, .006), 'dark', 6)
    k.both(lambda s: [k.limb([(s * .15, -.08, 0), (s * .27, -.02, .02), (s * .25, -.24, -.02), (s * .30, -.40, 0)], [.050, .042, .026, .014], 'skin', 12)] + [k.blade([(s * .29, -.38, 0), (s * (.20 + .06 * i), -.50, .0)], [(s * .30, -.38, 0), (s * (.255 + .06 * i), -.50, .0)], .004, 'trim') for i in range(3)])
    n = 2 + b; k.both(lambda s: [(k.limb([(s * .12, y, .03), (s * .24, y, .05 + .03 * (i % 2))], (.010, .008), 'skin2', 7), pad(k, (s * (.29 + .02 * (i % 2)), y, .055 + .03 * (i % 2)), .062 + .008 * b * .5, 'skin2'), k.ball((s * (.29 + .02 * (i % 2)), y, .068 + .03 * (i % 2)), .030, 'glass', (1, 1, .9), 14), k.ball((s * (.29 + .02 * (i % 2)), y, .066 + .03 * (i % 2)), .014, 'glow', seg=8)) for i, y in enumerate([.16 - .34 * j / max(1, n - 1) for j in range(n)])] if b > 0 else None)
    k.lamps([(s * (.185 + .012 * S_(i * 2)), .16 - i * .07, .032) for i in range(5) for s in (-1, 1)], .010)
    if b > 1: [(k.ball((0, .06 - i * .13, .105 - .012 * i), .066 - .008 * i, 'glass', (1, 1, .85), 22), k.ring((0, .06 - i * .13, .105 - .012 * i), .068 - .008 * i, .009, 'skin2', seg=30, sub=6), k.ball((0, .06 - i * .13, .10 - .012 * i), .026, 'warm', seg=10)) for i in range(min(3, b))]
    if b > 2: k.ring((0, -.06, .0), .40 if b > 3 else .34, .012, 'skin', 'z', 64, 9); [pad(k, (C(a) * (.40 if b > 3 else .34), -.06 + S_(a) * (.40 if b > 3 else .34), .015), .050) for a in R3(8, .4)]
    return lambda x, t: (x * .115, .18 - .36 * t, .088 + .018 * S_(math.pi * t)), lambda x: (x * .10, -.27, .0)
@of
def ommi_gun(k, r): pad(k, (0, 0, .1), .95); k.part('turret', (0, 0, .25)); k.ball((0, -.1, .85), .72, 'skin', (1, 1.1, .85), 20); k.both(lambda s: k.ball((s * .4, .15, 1.45), .22, 'glow', seg=10)); k.limb([(0, .3, .85), (0, 1.5, .9), (0, 2.3, .95)], [.36, .28, .40], 'trim', 12); k.ball((0, 2.32, .95), .27, 'glow', (1, .5, 1), 10)
@of
def ommi_drive(k, r): k.ball((0, -.4, 0), 1.05, 'skin', (1, 1, .9), 20); k.lathe([(.6, .9), (1.05, 1.5), (.7, 1.2)], 'trim', (0, 0, 0), 20, (90, 0, 0)); k.ball((0, -1.25, 0), .66, 'glow', (1, .5, 1))
def frog(k, q, z, legs=True):
    P = lambda x, y, h: (x * q, y * q, z + h * q); k.limb([P(0, 1.5, .35), P(0, .8, .5), P(0, -.3, .3), P(0, -1.4, -.25)], [.55 * q, 1.0 * q, 1.05 * q, .45 * q], 'skin', 20, .82); k.ball(P(0, 1.2, .0), .72 * q, 'trim', (1.1, 1, .7), 18); k.both(lambda s: (k.ball(P(s * .58, 1.15, 1.15), .36 * q, 'skin', seg=14), k.ball(P(s * .62, 1.3, 1.22), .29 * q, 'glass', seg=14), k.ball(P(s * .64, 1.45, 1.26), .15 * q, 'glow', seg=8))); k.lamps([P(s * .72, .5 - i * .5, .72) for i in range(3) for s in (-1, 1)], .09 * q)
    if not legs: return
    k.both(lambda s: (k.ball(P(s * .85, -.65, .12), .55 * q, 'skin', seg=12), k.ball(P(s * .72, .85, .0), .36 * q, 'skin', seg=10)))
    for i, s in enumerate((-1, 1)):
        k.leg(i, [P(s * .8, -.7, .1), P(s * 1.7, .1, .8), P(s * 1.5, -1.2, -.5), (s * 1.8 * q, -.3 * q, .08)], [.46 * q, .36 * q, .20 * q, .12 * q], 'skin', foot=lambda p: [k.blade([p, (p[0] + (t - .1) * q, p[1] + .9 * q, .04)], [(p[0], p[1], .06), (p[0] + (t + .1) * q, p[1] + .9 * q, .04)], .03 * q, 'trim') for t in (-.35, 0, .35)])
        k.leg(i + 2, [P(s * .75, .9, .0), P(s * 1.25, .9, -.6), (s * 1.2 * q, 1.2 * q, .08)], [.28 * q, .2 * q, .12 * q], 'skin')
@of
def ommi_walker(k, r): frog(k, 1.45, 2.9); k.part('turret', (0, -.6, 4.4)); pad(k, (0, -.7, 4.4), 1.1); k.ball((0, -.7, 4.7), .7, 'glass', (1, 1, .9), 16); k.limb([(0, -.2, 4.8), (0, 1.2, 5.0), (0, 2.4, 5.0)], [.24, .2, .3], 'trim'); k.ball((0, 2.4, 5.0), .24, 'glow', seg=10); k.part()
@of
def ommi_heavy(k, r): frog(k, 2.3, 3.4); k.both(lambda s: [k.ball((s * (1.2 + .3 * (i % 2)), -1.2 - i * .8, 4.9 - .3 * i), .42, 'trim', seg=10) for i in range(3)]); k.part('turret', (0, -.9, 5.6)); k.lathe([(1.8, 5.3), (1.5, 6.2), (1.1, 6.9)], 'skin2', (0, -.9, 0), 22); k.limb([(0, -.9, 6.3), (0, .8, 7.0), (0, 2.6, 7.4)], [.8, .75, 1.0], 'trim', 14); k.ball((0, 2.6, 7.4), .78, 'glow', (1, .5, 1)); k.part()
@of
def ommi_home(k, r): [k.limb([(C(a) * 3.0, S_(a) * 3.0, -2), (C(a) * 2.6, S_(a) * 2.6, 2.2)], (.34, .26), 'skin2', 8) for a in R3(5)]; pad(k, (0, 0, 2.3), 5.0); k.ball((0, 0, 2.5), 3.3, 'skin', (1, 1, .85), 26, cut=0); k.ball((0, 0, 4.4), 1.9, 'glass', (1, 1, .8), 20); k.wins((0, 0, 2.4), 3.05, 1.0, 1.0, 1, 9, 'warm', .8, .9, skip=.2); k.box((0, 3.2, 3.4), (1.2, .5, 1.8), 'glow', .3); [(k.limb([(x, y, -2), (x, y, h)], (.2, .14), 'skin2', 7), pad(k, (x, y, h), 1.6), k.ball((x, y, h + .3), .8, 'glass', seg=12), k.ball((x, y, h + .3), .35, 'glow', seg=8)) for x, y, h in ((5, 2, 1.4), (-4.6, -2.4, 3.4))]
@of
def ommi_tower(k, r):
    k.limb([(0, 0, -2), (.8, .3, 12), (-.4, 0, 24), (0, 0, 38)], [2.0, 1.4, 1.1, .7], 'skin2', 14); [(pad(k, (C(a) * q * .55, S_(a) * q * .55, z), q), k.ball((C(a) * q * .7, S_(a) * q * .7, z + .3), q * .48, 'glass', (1, 1, .85), 20), k.ball((C(a) * q * .7, S_(a) * q * .7, z + .5), q * .2, 'warm', seg=10), k.limb([(0, 0, z - 4), (C(a) * q * .5, S_(a) * q * .5, z - .2)], (.7, .4), 'skin2', 8)) for z, a, q in ((8, .3, 6.4), (14, 2.4, 5.8), (20, 4.5, 5.4), (26, 1.0, 4.8), (31, 3.2, 4.0))]
    k.ball((0, 0, 39), 3.4, 'skin', (1, 1, .8), 24); k.ball((0, 0, 41), 2.2, 'glass', seg=18); k.ball((0, 0, 41), .9, 'glow', seg=10)
@of
def ommi_hall(k, r):
    pad(k, (0, 0, 2), 30); k.ball((0, 0, 2.5), 17, 'skin', (1, 1, .78), 44, cut=0); k.ball((0, 0, 13), 9.5, 'glass', (1, 1, .85), 34); k.ring((0, 0, 14), 9.6, .9, 'skin2', seg=60); k.ball((0, 0, 14), 4, 'warm', seg=18); k.wins((0, 0, 2.5), 16.4, 2.5, 7.5, 3, 18, 'warm', 1.4, 1.8, R2=14.4); k.both(lambda s: (k.ball((s * 9.5, 10, 13), 4.6, 'skin', seg=24), k.ball((s * 9.8, 11.6, 14), 3.9, 'glass', seg=22), k.ball((s * 10, 13.4, 14.4), 1.8, 'glow', seg=14))); k.limb([(-10, 13.2, 7.5), (0, 17.4, 6.4), (10, 13.2, 7.5)], (.5, .5), 'glow', 7)
    for i, a in enumerate(R3(9, .5)): R = 24 + 7 * (i % 2); h = 4 + 5 * (i % 3); x, y = C(a) * R, S_(a) * R; k.limb([(x, y, -2), (x * 1.02, y * 1.02, h * .5), (x, y, h)], (.9, .6), 'skin2', 9); pad(k, (x, y, h), 5.4); k.ball((x, y, h + .3), 3.0, 'glass', (1, 1, .85), 20); k.ball((x, y, h + .8), 1.2, ('warm', 'glow')[i % 2], seg=10)
@of
def ommi_wild(k, r): [(k.limb([(x, y, -1), (x * 1.1, y * 1.1, h)], (.12, .08), 'skin2', 6), pad(k, (x * 1.1, y * 1.1, h), q)) for x, y, h, q in ((0, 0, .5, 2.2), (2.6, 1.0, .9, 1.5), (-2.2, 1.6, .4, 1.7))]; [k.limb([(-1 + i * .5, -1.8, -1), (-1 + i * .55, -1.8, 2.6 + (i % 2)), (-1 + i * .7, -1.6, 4 + (i % 2))], (.09, .02), 'green', 5) for i in range(5)]; k.leaf((0, 0, .6), (.1, .2, 2.0), 1.0, 'trim'); k.ball((0, 0, 1.0), .35, 'glow', seg=8)
# ================================================================ Sarrakh: spiders in the dark
def spider(k, q, z, y0, legs, r, web=False):
    P = lambda x, y, h: (x * q, y0 + y * q, z + h * q); k.limb([P(0, -.10, .02), P(0, -.20, .06), P(0, -.34, .07), P(0, -.46, .02)], [.055 * q, .135 * q, .130 * q, .03 * q], 'skin', 22, .92); k.ball(P(0, .04, .0), .085 * q, 'skin', (1, 1.35, .62), 22); k.ball(P(0, .16, .005), .055 * q, 'skin', (1, 1.2, .8), 16); k.both(lambda s: ([k.ball(P(s * (.018 + .016 * j), .222 - .012 * j, .022 + .012 * (j % 2)), .0085 * q, 'glow', seg=8) for j in range(3)], k.limb([P(s * .025, .20, -.02), P(s * .045, .27, -.035), P(s * .012, .32, -.05)], [.014 * q, .011 * q, .001 * q], 'trim', 7))); [k.limb([P(-.10 + .02 * abs(i - 2), -.16 - i * .055, .125 + .035 * S_(math.pi * (i + 1) / 6)), P(0, -.15 - i * .055, .165 + .045 * S_(math.pi * (i + 1) / 6)), P(.10 - .02 * abs(i - 2), -.16 - i * .055, .125 + .035 * S_(math.pi * (i + 1) / 6))], (.004 * q, .004 * q), 'glow', 5) for i in range(5)]
    return P
@of
def sarrakh_ship(k, b, r):
    P = spider(k, 1.0, 0, .08, 8, r); L = [(.20, .30, .13, .44), (.24, .13, .15, .30), (.24, -.05, .15, .04), (.20, -.22, .13, -.26)] + ([(.15, .36, .07, .46)] if b > 2 else [])
    for x, y, h, e in L:
        def side(s): k.limb([P(s * .05, y * .28, .0), P(s * x * .75, y * .62, h), P(s * x * 1.12, y * .95, h * .45), P(s * x * 1.05, e, -.10)], [.018, .015, .011, .001], 'skin', 9); k.limb([P(s * .055, y * .28 - .004, .012), P(s * x * .75, y * .62, h + .010)], (.004, .004), 'glow', 5)
        k.both(side)
    [k.gem(P(0, -.18 - .07 * i, .19 - .012 * i * i), P(0, -.27 - .07 * i, .28 + .015 * b - .02 * i), .014, 'trim', 5) for i in range(2 + b)]; k.both(lambda s: [k.gem(P(s * .10, -.20 - .07 * i, .12), P(s * (.17 + .01 * b), -.30 - .07 * i, .19), .011, 'trim', 5) for i in range(1 + b)])
    if b > 1: k.both(lambda s: [k.ball(P(s * (.05 + .03 * (i % 2)), -.20 - .05 * i, -.055), .026, 'skin2', (1, 1.3, 1), 10) for i in range(2 + b)])
    if b > 2: k.both(lambda s: (k.box(P(s * .06, .03, .05), (.05, .14, .025), 'trim', .2, (0, s * 18, 0), .7), k.limb([P(s * .05, .10, .04), P(s * .10, .22, .08), P(s * .05, .36, .05)], [.016, .012, .001], 'trim', 7)))
    if b > 3: k.both(lambda s: (k.limb([P(s * .06, -.16, .03), P(s * .22, -.30, .03), P(s * .26, -.40, .02)], [.05, .075, .02], 'skin', 14), k.ball(P(s * .235, -.33, .06), .03, 'glow', (1, 1.6, .5), 10)))
    return lambda x, t: P(x * (.045 + .05 * t), .09 - .44 * t, .055 + .13 * min(1, max(0, t - .2) * 2.2) - .025 * abs(x) * t), lambda x: P(x * .08, -.40, .03)
@of
def sarrakh_gun(k, r): gunbase(k, .7, 'skin'); k.ball((0, -.2, .8), .62, 'skin', (1, 1.35, .8), 16); k.both(lambda s: k.limb([(s * .35, .3, .9), (s * .55, 1.3, 1.2), (s * .12, 2.5, .95)], [.17, .13, .02], 'trim', 7)); k.limb([(0, .4, .8), (0, 1.8, .95)], (.2, .12), 'skin2', 8); k.ball((0, 1.95, .95), .22, 'glow', seg=10)
@of
def sarrakh_drive(k, r): k.limb([(0, 0, 0), (0, -.7, 0), (0, -1.3, 0)], [.8, 1.05, .6], 'skin', 14); k.ball((0, -1.25, 0), .56, 'glow'); [k.limb([(C(a) * .8, -.7, S_(a) * .8), (C(a) * 1.3, -1.6, S_(a) * 1.3), (C(a) * .6, -2.6, S_(a) * .6)], [.16, .12, .01], 'trim', 7) for a in R3(4, TAU / 8)]
@of
def sarrakh_walker(k, r):
    P = spider(k, 9.5, 4.2, 1.0, 8, r)
    for i, (s, x, y, e) in enumerate([(s, x, y, e) for x, y, e in ((.24, .24, .52), (.30, .08, .22), (.30, -.10, -.12), (.25, -.24, -.46)) for s in (-1, 1)]): k.leg(i, [P(s * .05, y * .3, 0), P(s * x * .7, y * .8, .22), P(s * x * 1.3, (y + e) * .55, .04), (s * x * 13.5, 1.0 + e * 9.5, .05)], [.24, .20, .15, .03], 'skin')
    k.part('turret', (0, .3, 5.0)); k.lathe([(.55, 4.7), (.6, 5.1), (.35, 5.5)], 'trim', (0, .3, 0), 12); k.limb([(0, .3, 5.3), (0, 1.6, 5.4), (0, 2.9, 5.0)], [.26, .2, .14], 'skin2'); k.ball((0, 3.0, 4.95), .26, 'glow', seg=10); k.part()
@of
def sarrakh_heavy(k, r):
    P = spider(k, 15, 5.2, .6, 8, r); [k.gem(P(0, -.18 - .06 * i, .19), P(0, -.26 - .06 * i, .32), .3, 'trim', 5) for i in range(4)]; k.both(lambda s: [k.ball(P(s * .09, -.22 - .07 * i, -.05), .5, 'glow', (1, 1.3, 1), 10) for i in range(3)])
    for i, (s, x, y, e) in enumerate([(s, x, y, e) for x, y, e in ((.22, .22, .42), (.27, .06, .16), (.27, -.10, -.14), (.24, -.24, -.42)) for s in (-1, 1)]): k.leg(i, [P(s * .06, y * .3, 0), P(s * x * .8, y * .8, .16), P(s * x * 1.2, (y + e) * .55, .0), (s * x * 19, .6 + e * 15, .05)], [.5, .44, .34, .06], 'skin')
    k.part('turret', (0, 1.0, 6.4)); k.limb([(0, .6, 6.4), (0, 2.6, 6.9), (0, 4.8, 6.4)], [.62, .5, .36], 'skin2'); k.both(lambda s: k.limb([(s * .4, 2.6, 6.8), (s * .9, 4.0, 7.0), (s * .2, 5.6, 6.4)], [.24, .2, .03], 'trim', 7)); k.ball((0, 4.9, 6.4), .5, 'glow'); k.part()
def strands(k, c, R, z0, z1, n, q=.1): [k.limb([(c[0] + C(a) * R, c[1] + S_(a) * R, z0), (c[0] + C(a) * R * .45, c[1] + S_(a) * R * .45, z0 + (z1 - z0) * .4), (c[0], c[1], z1)], (q, q), 'trim', 4) for a in R3(n)]; [k.ring((c[0], c[1], z0 + (z1 - z0) * t), R * (1 - t) ** 1.5, q * .7, 'trim', seg=n, sub=4) for t in (.12, .26, .42, .6)]
@of
def sarrakh_home(k, r): k.limb([(0, 0, 0), (0, 0, 3), (0, 0, 6.5), (.3, .2, 10.5)], [3.2, 3.6, 2.2, .1], 'skin', 9); [k.limb([(C(a) * 2.8, S_(a) * 2.8, 4.5), (C(a) * 5.4, S_(a) * 5.4, 6.0), (C(a) * 5.8, S_(a) * 5.8, 0)], [.45, .34, .08], 'skin', 7) for a in R3(6)]; [k.ball((C(a) * 3.1, S_(a) * 3.1, 2.4 + (i % 2) * 1.6), .55, 'glow', (.5, .8, 1.2), 8, (0, 0, math.degrees(a))) for i, a in enumerate(R3(6, .5))]; strands(k, (0, 0), 5.6, .2, 7, 9, .05)
@of
def sarrakh_tower(k, r): k.limb([(0, 0, 0), (.8, 0, 12), (-.6, .4, 26), (0, 0, 46)], [4.2, 2.4, 2.0, .1], 'skin', 9); [k.limb([(0, 0, z), (C(a) * 5, S_(a) * 5, z + 5), (C(a) * 7.6, S_(a) * 7.6, z - 2), (C(a) * 7.0, S_(a) * 7.0, z - 9)], [1.1, .8, .5, .05], 'skin', 8) for z, a in [(12 + i * 3.4, i * 2.2) for i in range(8)]]; [k.ball((C(a) * 2.2, S_(a) * 2.2, z), .8, 'glow', (.5, .9, 1.7), 8, (0, 0, math.degrees(a))) for z, a in [(6 + i * 3.0, i * 2.4) for i in range(10)]]; strands(k, (0, 0), 9.5, .2, 27, 11, .09)
@of
def sarrakh_hall(k, r):
    k.lathe([(17, 0), (19, 5), (15, 14), (8, 24), (6, 34), (9, 40), (5, 48), (.1, 62)], 'skin', seg=13); k.ball((0, 0, 26), 8.4, 'glow', (1, 1, .5), 20)
    for i, a in enumerate(R3(8, .2)): c, q = C(a), S_(a); k.limb([(c * 9, q * 9, 22), (c * 24, q * 24, 42), (c * 36, q * 36, 22), (c * 39, q * 39, 0)], [3.0, 2.3, 1.6, .3], 'skin', 10); k.limb([(c * 9.2, q * 9.2, 24.4), (c * 24, q * 24, 44.4)], (.35, .35), 'glow', 5); [k.ball((c * R, q * R, z), 1.7, 'skin2', (1, 1, 1.5), 10) for R, z in ((25, 34), (22, 33))]; k.ball((c * 18.4, q * 18.4, 7), 2.0, 'glow', (.5, 1, 1.4), 10, (0, 0, math.degrees(a)))
    strands(k, (0, 0), 38, 1, 40, 16, .18); [k.gem((C(a) * 7, S_(a) * 7, 38), (C(a) * 13, S_(a) * 13, 56), 1.1, 'trim', 5) for a in R3(7)]
@of
def sarrakh_wild(k, r): [k.gem((x, y, -.3), (x * 1.6, y * 1.6, h), .6, 'skin', 5) for x, y, h in ((0, .2, 6.5), (1.2, .4, 4), (-1.1, .9, 3.2), (-.3, -1.3, 2.6))]; strands(k, (0, 0), 3.0, .1, 5, 7, .035); [k.ball((C(a) * 1.8, S_(a) * 1.8, .4), .5, 'glow', (1, 1, 1.3), 8) for a in R3(3)]
