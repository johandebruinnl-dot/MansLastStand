"""Lumen (veils of light), Drovane (dragons), Kithrik (mantids), Ishari (white and gold), Nommari (saucers), Tamarin (birds)."""
from peoples_kit import *
# ================================================================ Lumen: thin veils around a light
@of
def lumen_ship(k, b, r):
    k.limb([(0, .5, 0), (0, .30, .012), (0, .06, .02), (0, -.2, .012), (0, -.44, 0)], [.002, .024, .044, .028, .004], 'skin', 14); k.ball((0, .13, .048), .021, 'glow', (.8, 2.8, .6))
    for i in range(2 + b):
        t = i / (1 + b); y = .26 - .30 * t; w = .32 - .12 * t; h = .15 * (1 - 1.8 * t); q = .06 * t
        def side(s): A = [(s * .015, y, .012), (s * w * .45, y - .05, h * .5), (s * w * .95, y - .22, h), (s * w * .8, y - .48 + q, h * .55)]; k.blade(A, [(s * .012, y - .12, .01), (s * w * .28, y - .17, h * .4), (s * w * .52, y - .32, h * .8), (s * w * .72, y - .52 + q, h * .5)], .0035, ('skin2', 'skin')[i % 2]); k.limb(A, (.0035, .001), 'glow', 5)
        k.both(side)
    [k.ring((0, .17 - .15 * i, .015), .078 + .022 * i, .0032, 'trim', 'y', 44, 6) for i in range(1 + b // 2)]
    if b > 2: [k.gem((0, .08 - .10 * i, .055), (0, .02 - .10 * i, .15 - .02 * i), .008, 'trim') for i in range(b)]
    return lambda x, t: (x * .05, .20 - .40 * t, .042 - abs(x) * .012), lambda x: (x * .045, -.36, .008)
@of
def lumen_gun(k, r): k.ring((0, 0, .15), .7, .09, 'trim'); k.part('turret', (0, 0, .25)); k.ball((0, 0, .95), .42, 'glow'); k.both(lambda s: k.leaf((s * .3, -.6, .9), (s * .22, 2.3, .95), .5, 'skin', .05, (s, 0, 0))); k.leaf((0, -.6, 1.4), (0, 2.3, 1.05), .5, 'skin', .05)
@of
def lumen_drive(k, r): k.lathe([(.9, 0), (1.1, .5), (.8, 1.2), (.3, 1.4)], 'skin', (0, 0, 0), 20, (90, 0, 0)); k.ball((0, -1.2, 0), .75, 'glow'); [k.leaf((math.cos(a) * .8, -.2, math.sin(a) * .8), (math.cos(a) * 1.3, -2.6, math.sin(a) * 1.3), .6, 'trim', .04, (math.cos(a), 0, math.sin(a))) for a in [TAU * i / 5 for i in range(5)]]
@of
def lumen_walker(k, r):
    k.limb([(0, 0, 5.3), (0, .1, 4.4), (0, -.1, 3), (0, -.3, 1.4)], [.28, .55, .75, .25], 'skin'); [k.leaf((math.cos(a) * .35, math.sin(a) * .35, 4.4), (math.cos(a) * 1.9, math.sin(a) * 1.9 - .5, .6 + .5 * (i % 2)), 1.5, ('skin2', 'skin')[i % 2], .04, (math.cos(a), math.sin(a), .3), -.12) for i, a in enumerate([TAU * i / 8 for i in range(8)])]; k.ball((0, .1, 5.9), .42, 'skin', (.8, 1, 1.25)); k.ring((0, -.25, 6.1), .95, .05, 'trim', 'y', 40, 6)
    k.part('turret', (0, .2, 4.6)); k.both(lambda s: k.limb([(s * .5, .1, 4.7), (s * 1.0, .9, 4.6), (s * .35, 1.9, 4.7)], (.14, .06), 'skin', 8)); k.ball((0, 2.2, 4.7), .34, 'glow'); k.part()
@of
def lumen_heavy(k, r):
    k.both(lambda s: [k.limb([(s * .5, 0, .6), (s * 2.6, -.2, 2.4), (s * 2.9, 0, 5.2), (s * 1.2, .2, 8.2)], [.12, .45, .38, .05], 'skin'), k.leaf((s * 2.7, 0, 5), (s * 3.6, -2.6, 1.4), 1.6, 'skin2', .04, (s, 0, .4))]); [k.limb([(-2.4 + abs(i - 3) * .12 + i * .1, .05, 1.8 + i * .8), (2.4 - abs(i - 3) * .12 - i * .1, .05, 1.8 + i * .8)], (.035, .035), 'glow', 5) for i in range(7)]; k.ring((0, 0, 4.4), 3.4, .07, 'trim', 'y', 56, 6)
    k.part('turret', (0, .3, 4.4)); k.ball((0, .5, 4.4), .8, 'glow'); k.ring((0, .9, 4.4), 1.1, .08, 'trim', 'y'); k.part()
@of
def lumen_home(k, r):
    k.lathe([(4.6, 0), (4.6, .5), (4.2, .7)], 'skin2', seg=24); [k.arch((math.cos(a) * 3.9, math.sin(a) * 3.9, .5), (math.cos(a + .785) * 3.9, math.sin(a + .785) * 3.9, .5), 4.2, .28, 'skin', .2, 8) for a in [TAU * i / 8 for i in range(8)]]; k.lathe([(4.1, 4.4), (4.3, 4.8), (3.2, 6.2), (1, 7.6), (.05, 10.5)], 'skin'); k.ball((0, 0, 2.4), 1.0, 'glow'); k.ring((0, 0, 4.7), 4.35, .1, 'trim')
@of
def lumen_tower(k, r):
    k.lathe([(5, 0), (3.4, 1.4), (2.0, 7), (1.5, 18), (2.1, 25), (3.2, 28), (1.4, 31), (.05, 44)], 'skin', seg=24); [k.leaf((math.cos(a) * 1.4, math.sin(a) * 1.4, 17), (math.cos(a) * 5.6, math.sin(a) * 5.6, 34), 5, 'skin2', .1, (math.cos(a), math.sin(a), 0), -.18) for a in [TAU * i / 5 for i in range(5)]]; [k.ring((0, 0, 29 + i * 3.4), 4.4 - i * 1.1, .12, 'trim') for i in range(3)]; k.wins((0, 0, 0), 2.0, 6, 16, 5, 7, 'glow', .35, 1.1, R2=1.65); k.ball((0, 0, 28), 2.2, 'glow', (1.2, 1.2, .5))
@of
def lumen_hall(k, r):
    k.lathe([(27, 0), (27, 1), (24, 1.6), (23.6, 1.6)], 'skin2', seg=48)
    for i in range(12): a = TAU * i / 12; c, s = math.cos(a), math.sin(a); c2, s2 = math.cos(a + TAU / 12), math.sin(a + TAU / 12); k.arch((c * 21, s * 21, 1), (c2 * 21, s2 * 21, 1), 13, .8, 'skin', .5); k.limb([(c * 21, s * 21, 0), (c * 22, s * 22, 14), (c * 17, s * 17, 30), (c * 6, s * 6, 44)], [.9, .8, .6, .12], 'skin', 10); k.leaf((c * 21, s * 21, 12), (c * 30, s * 30, 5), 5, 'skin2', .12, (c, s, .6), -.1)
    k.ball((0, 0, 24), 6, 'glow', seg=30); [k.ring((0, 0, 24), 9.5 + i * 2.4, .28, 'trim', 'xyz'[i], 64, 8, (12 * i, 20 * i, 0)) for i in range(3)]; k.lathe([(6, 1.5), (4, 3), (1.2, 8), (.6, 15), (2.4, 18)], 'skin')
@of
def lumen_wild(k, r): k.arch((-2.4, 0, -.3), (2.2, .4, -.3), 6.5, .5, 'skin2', .36); k.limb([(3.4, .6, 0), (3.5, .7, 2.6)], (.5, .42), 'skin2'); k.ball((0, .2, 3.2), .35, 'glow')
# ================================================================ Drovane: dragons of fire and basalt
def dragonhead(k, x, y, z, q, far=0):
    P = lambda a, b, c: (x + a * q, y + b * q, z + c * q); k.limb([P(0, -.10 - far, -.03), P(0, 0, 0), P(0, .10, .015), P(0, .19, -.012), P(0, .23, -.026)], [q * a for a in (.042, .040, .046, .023, .009)], 'skin', 12, .8); k.limb([P(0, .02, -.03), P(0, .12, -.045), P(0, .19, -.046)], [q * a for a in (.026, .020, .006)], 'skin2', 9, .7)
    k.both(lambda s: [k.limb([P(s * .026, .07, .045), P(s * .052, -.02, .085), P(s * .050, -.13, .10)], [q * a for a in (.013, .009, .001)], 'trim', 7), k.limb([P(s * .034, .05, .02), P(s * .07, -.03, .03), P(s * .075, -.09, .04)], [q * a for a in (.009, .006, .001)], 'trim', 6), k.ball(P(s * .034, .115, .032), .0075 * q, 'glow', (.6, 1.5, .8), 8)] + [k.gem(P(s * .018, .15 + i * .03, -.03), P(s * .019, .155 + i * .03, -.055), .004 * q, 'trim', 4) for i in range(3)])
@of
def drovane_ship(k, b, r):
    k.limb([(0, .28, .02), (0, .15, .035), (0, -.02, .045), (0, -.22, .03), (0, -.42, .012)], [.034, .060, .082, .062, .036], 'skin', 16); dragonhead(k, 0, .27, .025, 1); [k.ring((0, .16 - .11 * i, .04), .073 + .010 * (2 - abs(i - 1.5)), .0042, 'glow', 'y', 24, 5) for i in range(4 + (b > 2))]; k.limb([(0, .2, -.02), (0, 0, -.045), (0, -.25, -.03)], [.03, .055, .03], 'skin2', 10, .5)
    def wing(s, y, q):
        S = (s * .055, y, .07); W = (s * (.055 + .20 * q), y + .07 * q, .07 + .07 * q); T = [(s * (.06 + .37 * q), y - .06 * q, .07 - .01 * q), (s * (.06 + .32 * q), y - .24 * q, .05), (s * (.06 + .20 * q), y - .34 * q, .045)]; k.limb([S, W], (.015 * q + .003, .010 * q), 'skin', 8); L = lambda a, c: [tuple(a[i] + (c[i] - a[i]) * t for i in range(3)) for t in (0, .5, 1)]
        for a in T: k.limb([W, a], (.008 * q, .0015), 'trim', 6)
        k.blade(L(W, T[0]), L(W, T[1]), .003, 'skin2'); k.blade(L(W, T[1]), L(W, T[2]), .003, 'skin2'); k.blade(L(W, T[2]), L(S, (s * .05, y - .27 * q, .05)), .003, 'skin2'); k.gem(W, (W[0] + s * .012, W[1] + .06 * q, W[2] + .02), .008 * q, 'trim', 5)
    k.both(lambda s: wing(s, .11, 1)); n = 6 + b * 2; [k.gem((0, .20 - .58 * i / n, .088 + .035 * math.sin(math.pi * (i + 1) / n)), (0, .14 - .58 * i / n, .135 + .06 * math.sin(math.pi * (i + 1) / n)), .010, 'trim', 5) for i in range(n)]
    if b > 1: k.both(lambda s: wing(s, -.16, .6))
    if b > 2: k.both(lambda s: [k.box((s * .085, -.03, .05), (.05, .22, .07), 'trim', .2, top=.6), k.lathe([(.022, 0), (.026, .05), (.014, .07)], 'skin2', (s * .06, -.12, .10), 12)])
    if b > 3: k.both(lambda s: [k.limb([(s * .06, .05, .04), (s * .15, .14, .03), (s * .15, .24, .02)], [.04, .034, .028], 'skin', 12), dragonhead(k, s * .15, .24, .02, .72)])
    return lambda x, t: (x * .062, .13 - .36 * t, .115 - abs(x) * .02), lambda x: (x * .075, -.33 - .06 * (1 - abs(x)), .015)
@of
def drovane_gun(k, r): gunbase(k, .8, 'trim'); k.limb([(0, -.8, .7), (0, .4, 1.0), (0, 1.6, .95)], [.35, .62, .40], 'skin', 12); k.ball((0, 1.75, .95), .30, 'glow'); k.both(lambda s: [k.limb([(s * .3, .9, 1.3), (s * .6, 0, 1.8), (s * .6, -.9, 1.9)], [.16, .1, .02], 'trim', 6), k.gem((s * .28, 1.5, 1.2), (s * .16, 2.5, 1.05), .10, 'trim', 4), k.gem((s * .28, 1.5, .65), (s * .16, 2.4, .85), .10, 'trim', 4)])
@of
def drovane_drive(k, r): k.lathe([(.8, 0), (1.15, .4), (1.0, 1.0), (1.2, 1.5), (.95, 1.5), (.7, .9)], 'skin', (0, 0, 0), 14, (90, 0, 0)); k.ball((0, -1.15, 0), .78, 'glow', (1, .5, 1)); [k.gem((math.cos(a) * 1.05, -1.0, math.sin(a) * 1.05), (math.cos(a) * 1.2, -2.3, math.sin(a) * 1.2), .2, 'trim', 5) for a in [TAU * i / 7 for i in range(7)]]
@of
def drovane_walker(k, r):
    k.limb([(0, 2.4, 3.6), (0, 1, 3.3), (0, -1.2, 3.1), (0, -3.2, 2.2), (0, -5.4, 1.2)], [.55, .95, .85, .4, .05], 'skin', 14); dragonhead(k, 0, 2.6, 4.0, 11); [k.gem((0, 1.9 - i * .75, 4.15 - .12 * i), (0, 1.4 - i * .75, 5.1 - .2 * i), .16, 'trim', 5) for i in range(7)]; [k.ring((0, .7 - i * .9, 3.25), .97, .05, 'glow', 'y', 22, 5) for i in range(3)]
    for i, (s, y) in enumerate(((-1, 1.4), (1, 1.4), (-1, -1.6), (1, -1.6))): k.leg(i, [(s * .7, y, 3.1), (s * 1.5, y - .2, 2.4), (s * 1.6, y + .35, 1.1), (s * 1.65, y, .1)], [.46, .36, .22, .20], 'skin', foot=lambda p: [k.gem(p, (p[0] + q * .3, p[1] + .7, .05), .12, 'trim', 4) for q in (-1, 0, 1)])
    k.part('turret', (0, -.3, 4.2)); k.box((0, -.3, 4.5), (1.3, 1.5, .7), 'trim', .2, top=.7); k.both(lambda s: [k.cyl((s * .35, .9, 4.7), .17, 2.6, 'skin2', axis='y'), k.ball((s * .35, 2.25, 4.7), .15, 'glow')]); k.part()
@of
def drovane_heavy(k, r):
    k.ball((0, -.2, 3.0), 2.6, 'skin', (1, 1.45, .75), 24); k.rock((0, -.4, 4.2), (2.5, 3.3, 1.6), 'trim', 4, 14); dragonhead(k, 0, 3.3, 3.2, 15); [k.gem((math.cos(a) * 2.2, math.sin(a) * 3.1 - .4, 4.0), (math.cos(a) * 3.3, math.sin(a) * 4.3 - .4, 5.2), .3, 'trim', 5) for a in [TAU * i / 9 + .5 for i in range(9)]]
    for i, (s, y) in enumerate(((-1, 2.1), (1, 2.1), (-1, -.2), (1, -.2), (-1, -2.5), (1, -2.5))): k.leg(i, [(s * 1.9, y, 2.6), (s * 3.0, y, 2.4), (s * 3.1, y + .1, .1)], [.7, .62, .55], 'skin', foot=lambda p: [k.gem(p, (p[0] + q * .5, p[1] + 1.0, .05), .2, 'trim', 4) for q in (-1, 0, 1)])
    k.part('turret', (0, -.6, 5.4)); k.lathe([(1.6, 5.2), (1.7, 5.9), (1.1, 6.6)], 'skin2', (0, -.6, 0), 14); k.limb([(0, -.8, 6.2), (0, 1.2, 6.9), (0, 3.0, 7.3)], [.7, .75, .9], 'skin', 14); k.ball((0, 3.0, 7.3), .72, 'glow', (1, .6, 1)); k.part()
@of
def drovane_home(k, r):
    k.rock((0, 0, 1.8), (4.6, 4.2, 3.6), 'skin', 7, 14); k.box((0, 0, 4.8), (5.0, 4.4, 1.6), 'trim', .12, top=.7); [k.gem((x, y, 4.6), (x * 1.5, y * 1.5, 8.6), .45, 'trim', 5) for x in (-2, 2) for y in (-1.7, 1.7)]; k.box((0, 4.0, 1.4), (1.5, .8, 2.6), 'glow', .1); k.box((0, 4.1, 1.4), (2.3, .6, 3.4), 'skin2', .1); k.box((0, 4.35, 1.3), (1.3, .3, 2.4), 'glow', .05); k.lathe([(.7, 5), (.5, 8), (.7, 8.4)], 'skin2', (0, -.6, 0), 10); k.ball((0, -.6, 8.4), .5, 'glow')
@of
def drovane_tower(k, r):
    k.lathe([(6, 0), (4.6, 3), (3.6, 12), (3.2, 22), (4.4, 25), (4.8, 28), (3.8, 28.4)], 'skin', seg=9); k.both(lambda s: k.limb([(s * 3.6, 0, 26), (s * 8, .6, 32), (s * 6.6, 1, 42)], [1.1, .8, .05], 'trim', 9)); [k.gem((math.cos(a) * 3.9, math.sin(a) * 3.9, 25), (math.cos(a) * 5.4, math.sin(a) * 5.4, 33), .6, 'trim', 5) for a in [TAU * i / 7 + .6 for i in range(7)]]; k.ball((0, 0, 28.5), 3.2, 'glow', (1, 1, .5)); k.wins((0, 0, 0), 4.1, 5, 20, 5, 6, 'glow', .45, 1.5, R2=3.35); [k.limb([(math.cos(a) * 5.5, math.sin(a) * 5.5, 0), (math.cos(a) * 4.2, math.sin(a) * 4.2, 9), (math.cos(a) * 3.4, math.sin(a) * 3.4, 23)], (.7, .3), 'skin2', 7) for a in [TAU * i / 5 for i in range(5)]]
@of
def drovane_hall(k, r):
    [k.rock((math.cos(a) * 17, math.sin(a) * 17, 5), (7, 7, 9 + 5 * (i % 2)), 'skin', 11 + i, 14, rot=(0, 0, i * 40)) for i, a in enumerate([TAU * i / 7 + .75 for i in range(7)])]; k.lathe([(20, 0), (17, 9), (12, 22), (10, 24), (8.5, 21)], 'skin', seg=11); k.ball((0, 0, 20.5), 8.6, 'glow', (1, 1, .25), 26)
    for i in range(8): a = TAU * i / 8 + .4; c, s = math.cos(a), math.sin(a); k.limb([(c * 15, s * 15, 10), (c * 19, s * 19, 24), (c * 13, s * 13, 37), (c * 5, s * 5, 44)], [2.2, 1.8, 1.1, .1], 'trim', 9); k.limb([(c * 10.4, s * 10.4, 22.5), (c * 14, s * 14, 12), (c * 21, s * 21, 1), (c * 29, s * 29, .2)], [.5, .8, 1.1, 1.3], 'glow', 6, .35)
    k.limb([(0, 12, 8), (0, 21, 11), (0, 25.5, 14.6)], [5, 4.0, 2.7], 'skin', 14); dragonhead(k, 0, 27, 15.5, 58); k.box((0, 20.5, 2.5), (6, 6, 6), 'skin2', .1); k.box((0, 23.7, 2.2), (4, .6, 4.6), 'glow', .05)
@of
def drovane_wild(k, r): [k.rock((r.uniform(-1.6, 1.6), r.uniform(-1.6, 1.6), .3), (r.uniform(.6, 1.6), r.uniform(.6, 1.6), r.uniform(1, 3.4)), 'skin', i + 3, 10, 2) for i in range(4)]; k.gem((0, 0, 0), (.6, .3, 5.4), .7, 'skin', 5); k.ball((.4, -.6, .3), .9, 'glow', (1, 1, .3), 10)
# ================================================================ Kithrik: mantids in green shell
def mantishead(k, x, y, z, q):
    P = lambda a, b, c: (x + a * q, y + b * q, z + c * q); k.limb([P(-.052, 0, .012), P(0, .012, .0), P(.052, 0, .012)], [q * a for a in (.012, .026, .012)], 'skin', 10); k.gem(P(0, 0, 0), P(0, .055, -.055), .022 * q, 'skin', 6); k.both(lambda s: [k.ball(P(s * .052, .006, .014), .021 * q, 'glow', (.8, 1, 1.25), 12), k.limb([P(s * .012, .015, .022), P(s * .045, .11, .085), P(s * .10, .19, .075)], (.0028 * q, .0008 * q), 'trim', 5)])
def raptor(k, s, x, y, z, q):
    P = lambda a, b, c: (x + s * a * q, y + b * q, z + c * q); k.limb([P(0, 0, 0), P(.075, -.02, -.035), P(.095, .10, .025)], [.013 * q, .014 * q, .012 * q], 'skin', 8); k.limb([P(.095, .10, .025), P(.085, .20, -.005), P(.055, .27, -.055)], [.013 * q, .014 * q, .001 * q], 'skin2', 8, .6); [k.gem(P(.087 - i * .006, .13 + i * .03, .005 - i * .012), P(.075 - i * .006, .135 + i * .03, -.03 - i * .012), .0045 * q, 'trim', 4) for i in range(4)]
@of
def kithrik_ship(k, b, r):
    k.limb([(0, 0, .0), (0, -.13, .025), (0, -.30, .015), (0, -.48, -.02)], [.030, .072, .055, .008], 'skin', 16, .85); [k.ring((0, -.07 - i * .062, .014), .062 - .0045 * i * i * .45, .0045, 'trim', 'y', 24, 5) for i in range(6)]; k.limb([(0, .02, 0), (0, .16, .035), (0, .30, .065)], [.032, .022, .024], 'skin', 12); mantishead(k, 0, .32, .075, 1.15); k.both(lambda s: raptor(k, s, s * .02, .20, .04, 1.1))
    def wing(s, y, q, h, m): k.blade([(s * .02, y, .06), (s * .13 * q, y - .06, .10 + h), (s * .21 * q, y - .24, .09 + h), (s * .15 * q, y - .46, .03 + h)], [(s * .014, y - .05, .055), (s * .05 * q, y - .16, .08 + h), (s * .07 * q, y - .32, .07 + h), (s * .11 * q, y - .47, .03 + h)], .003, m); k.limb([(s * .02, y, .062), (s * .09 * q, y - .11, .092 + h), (s * .13 * q, y - .28, .084 + h), (s * .13 * q, y - .46, .031 + h)], (.003, .001), 'trim', 5)
    k.both(lambda s: [wing(s, .03, 1.2, 0, 'skin2')] + ([wing(s, -.02, .95, .035, 'skin')] if b > 0 else []) + ([wing(s, .06, 1.75, -.03, 'skin2')] if b > 2 else []))
    for i in range(2 + (b > 1) + (b > 3)): y = .09 - i * .07; k.both(lambda s: k.limb([(s * .02, y, -.005), (s * .12, y + .03, .045), (s * .17, y - .04, -.05), (s * .16, y - .12, -.09)], [.010, .008, .006, .001], 'skin', 7))
    if b > 1: [k.ball((s * (.045 + .008 * (i % 2)), -.10 - i * .055, -.045), .020, 'glow', (1, 1.4, 1), 10) for i in range(1 + b) for s in (-1, 1)]
    if b > 3: k.both(lambda s: [k.limb([(s * .05, -.06, 0), (s * .15, -.04, .0), (s * .17, .10, .02)], [.02, .022, .018], 'skin', 9), mantishead(k, s * .17, .12, .03, .7), raptor(k, s, s * .18, .04, .01, .6)])
    return lambda x, t: (x * .030, .14 - .44 * t, .045 + .035 * min(1, t * 2) - abs(x) * .006), lambda x: (x * .055, -.36 + .06 * abs(x), .005)
@of
def kithrik_gun(k, r): gunbase(k, .6, 'skin'); k.ball((0, -.1, .8), .6, 'skin', (1, 1.4, .8), 14); k.limb([(0, .2, .9), (0, 1.3, 1.05), (0, 2.4, .9)], [.3, .22, .10], 'skin2', 9); k.ball((0, 2.4, .9), .16, 'glow'); k.both(lambda s: raptor(k, s, s * .3, 0, 1.0, 7))
@of
def kithrik_drive(k, r): k.limb([(0, .2, 0), (0, -.5, .05), (0, -1.4, 0)], [.8, 1.05, .55], 'skin', 14); [k.ring((0, -.2 - i * .4, .02), 1.02 - i * .1, .08, 'trim', 'y', 20, 5) for i in range(3)]; k.ball((0, -1.35, 0), .52, 'glow')
@of
def kithrik_walker(k, r):
    k.limb([(0, .4, 3.4), (0, -1.2, 3.9), (0, -3.2, 3.8), (0, -4.8, 3.0)], [.35, .85, .7, .08], 'skin', 14); [k.ring((0, -.9 - i * .75, 3.86), .80 - abs(i - .8) * .1, .05, 'trim', 'y', 20, 5) for i in range(4)]; k.limb([(0, .3, 3.4), (0, 1.1, 4.8), (0, 1.5, 6.2)], [.38, .30, .26], 'skin'); k.both(lambda s: [raptor(k, s, s * .3, 1.2, 5.2, 13), k.leaf((s * .3, -.2, 4.5), (s * .9, -5.0, 3.9), 1.5, 'skin2', .05, (s * .4, 0, 1))])
    for i, (s, y) in enumerate(((-1, .3), (1, .3), (-1, -.5), (1, -.5))): d = 1 if i < 2 else -1; k.leg(i, [(s * .3, y, 3.4), (s * 1.6, y + d * .7, 4.5), (s * 2.3, y + d * 1.2, 2.2), (s * 2.7, y + d * 1.5, .05)], [.18, .15, .12, .05], 'skin')
    k.part('turret', (0, 1.5, 6.3)); mantishead(k, 0, 1.7, 6.6, 13); k.limb([(0, 1.6, 6.1), (0, 2.6, 5.7)], (.18, .12), 'skin2'); k.ball((0, 2.7, 5.7), .17, 'glow'); k.part()
@of
def kithrik_heavy(k, r):
    k.ball((0, -.8, 3.0), 2.7, 'skin', (1, 1.3, .8), 26); k.both(lambda s: k.blade([(s * .1, 1.4, 4.6), (s * 1.6, .6, 5.0), (s * 2.6, -1.6, 4.2), (s * 1.2, -4.6, 2.9)], [(s * .08, 1.0, 4.9), (s * .1, -.8, 5.6), (s * .1, -2.6, 5.0), (s * .3, -4.7, 3.0)], .10, 'skin2')); k.ball((0, 2.5, 2.8), 1.5, 'skin', (1.1, 1, .75), 20); k.limb([(0, 3.4, 3.2), (0, 5.2, 4.2), (0, 6.0, 6.2)], [.5, .32, .05], 'trim', 9); k.both(lambda s: [k.ball((s * 1.0, 3.5, 3.1), .35, 'glow', seg=12), k.limb([(s * .5, 3.6, 2.2), (s * .9, 4.7, 2.0), (s * .2, 5.3, 2.1)], [.26, .2, .03], 'trim', 7)])
    for i, (s, y) in enumerate(((-1, 2), (1, 2), (-1, -.5), (1, -.5), (-1, -2.8), (1, -2.8))): k.leg(i, [(s * 1.7, y, 2.6), (s * 3.2, y + .3, 3.9), (s * 3.9, y + .4, 1.8), (s * 4.2, y + .6, .05)], [.38, .32, .26, .08], 'skin')
    k.part('turret', (0, -.4, 5.2)); k.lathe([(.9, 5), (1.0, 5.6), (.6, 6.1)], 'skin', (0, -.4, 0), 14); k.limb([(0, -.4, 5.8), (0, 1.4, 6.3), (0, 3.2, 6.3)], [.5, .42, .3], 'skin'); k.ball((0, 3.2, 6.3), .34, 'glow'); k.part()
@of
def kithrik_home(k, r): [(k.limb([(x, y, 0), (x * 1.08, y * 1.08, h * .5), (x, y, h)], [.5, .32, .45], 'trim', 9), k.lathe([(.2, h - .6), (2.3 * q, h + .6), (2.7 * q, h + 2.2), (2.0 * q, h + 4.2), (.6 * q, h + 5.6), (.05, h + 6.6)], 'skin', (x, y, 0), 8), k.wins((x, y, 0), 2.55 * q, h + 1.5, h + 3, 2, 8, 'glow', .55, .8, R2=2.3 * q)) for x, y, h, q in ((0, 0, 5, 1.1), (3.0, 1.2, 1.8, .7), (-2.4, 2.2, 2.8, .75), (-.6, -3.2, 1.2, .8))]
@of
def kithrik_tower(k, r):
    k.limb([(0, 0, 0), (.8, .3, 9), (-.5, -.2, 18), (0, 0, 30)], [2.6, 1.4, 1.2, .8], 'trim', 12); r = random.Random(4)
    for i in range(9): a = i * 2.4; z = 6 + i * 3; q = 3.3 - i * .16; c, s = math.cos(a), math.sin(a); k.lathe([(.3, z - 1.5), (q * .8, z), (q, z + 2), (q * .75, z + 4), (.1, z + 5.6)], ('skin', 'skin2')[i % 2], (c * 2.7, s * 2.7, 0), 8); k.wins((c * 2.7, s * 2.7, 0), q * .94, z + .9, z + 2.6, 2, 8, 'glow', .55, .9)
    k.lathe([(.5, 30), (3.4, 32), (3.8, 35), (2.4, 39), (.05, 44)], 'skin', seg=8); k.wins((0, 0, 0), 3.55, 33, 36, 2, 8, 'glow', .8, 1.2); [k.leaf((math.cos(a), math.sin(a), 31), (math.cos(a) * 8, math.sin(a) * 8, 34), 4, 'skin2', .1, curl=-.15) for a in [TAU * i / 6 for i in range(6)]]
@of
def kithrik_hall(k, r):
    k.lathe([(26, 0), (24, 5), (19, 14), (14, 26), (9, 37), (4, 46), (.1, 50)], 'skin', seg=12); r = random.Random(9)
    for j in range(7):
        z = 3 + j * 5.6; R = 25 - j * 3.1
        for i in range(12 - j): a = TAU * (i + .5 * (j % 2)) / (12 - j); c, s = math.cos(a), math.sin(a); k.lathe([(3.0, 0), (3.2, 1.2), (2.2, 2.2), (2.0, 1.4)], 'trim', (c * R * .97, s * R * .97, z), 6, (0, 60, math.degrees(a))) ; k.ball((c * R, s * R, z + .4), 1.9, 'glow', (.6, 1, 1), 8, (0, 0, math.degrees(a)))
    [k.limb([(math.cos(a) * 24, math.sin(a) * 24, 0), (math.cos(a) * 33, math.sin(a) * 33, 17), (math.cos(a) * 20, math.sin(a) * 20, 34), (math.cos(a) * 9, math.sin(a) * 9, 40)], [1.6, 1.2, .9, .3], 'skin2', 9) for a in [TAU * i / 6 + .26 for i in range(6)]]; k.both(lambda s: k.leaf((s * 2, 0, 42), (s * 24, -8, 56), 12, 'skin2', .15, curl=.1)); k.ball((0, 0, 50), 2.4, 'glow')
@of
def kithrik_wild(k, r): [k.limb([(math.cos(a) * .4, math.sin(a) * .4, 0), (math.cos(a) * 1.1, math.sin(a) * 1.1, 2.6 + i * .3), (math.cos(a) * 3.0, math.sin(a) * 3.0, 3.6 + i * .4), (math.cos(a) * 3.6, math.sin(a) * 3.6, 2.6 + i * .3)], [.2, .13, .08, .02], 'skin2', 6) for i, a in enumerate([TAU * i / 6 for i in range(6)])]; [k.leaf((math.cos(a) * .3, math.sin(a) * .3, .2), (math.cos(a) * 4, math.sin(a) * 4, 2.6 + (i % 3)), 1.4, 'skin2', .04, curl=.12) for i, a in enumerate([TAU * i / 7 + .4 for i in range(7)])]; k.ball((0, 0, 3), .45, 'glow', seg=10)
# ================================================================ Ishari: white halls, golden arcs
@of
def ishari_ship(k, b, r):
    k.limb([(0, .5, .0), (0, .30, .008), (0, .02, .018), (0, -.26, .01), (0, -.44, 0)], [.002, .026, .050, .038, .010], 'skin', 18, .75); k.limb([(0, .44, .012), (0, .2, .036), (0, -.1, .052), (0, -.32, .03)], [.002, .006, .008, .003], 'trim', 6)
    def wing(s, y, q, z): A = [(s * .035, y, z), (s * .17 * q, y - .05, z + .02), (s * .28 * q, y + .06, z + .05), (s * .27 * q, y + .30 * q, z + .06)]; k.blade(A, [(s * .035, y - .20 * q, z), (s * .20 * q, y - .21 * q, z + .012), (s * .345 * q, y - .02, z + .045), (s * .27 * q, y + .30 * q, z + .06)], .008, 'skin'); k.limb([(p[0], p[1] - .002, p[2] + .001) for p in A], (.006, .002), 'trim', 6); k.ball((s * .27 * q, y + .29 * q, z + .06), .008, 'glow', seg=8)
    k.both(lambda s: [wing(s, .06, 1, .01)] + ([wing(s, -.14, .62, .015)] if b > 1 else [])); R = .10 + .012 * b; k.ring((0, -.27, .035), R, .0065, 'trim', 'y', 56, 8); k.ball((0, -.27, .035 + R * .0), .03, 'glow', (1, .5, 1)); [k.gem((math.cos(a) * R, -.27, .035 + math.sin(a) * R), (math.cos(a) * R * 1.5, -.275, .035 + math.sin(a) * R * 1.5), .005, 'trim', 4) for a in [TAU * i / 16 for i in range(16)]]
    for i in range(max(0, b - 1) * 2 + 1 if b > 1 else 0): y = .16 - i * .058; h = .055 + .02 * math.sin(i * 2.1) + .008 * b; k.lathe([(.012, 0), (.010, h * .6), (.013, h * .66), (.010, h * .8), (.001, h * 1.25)], 'skin', (0, y, .05), 14); k.ring((0, y, .05 + h * .66), .0135, .0018, 'trim', seg=16, sub=5)
    if b > 2: k.both(lambda s: [k.arch((s * .04, -.02, .02), (s * .04, -.24, .02), .10, .005, 'trim', seg=7), k.lathe([(.022, 0), (.024, .015), (.016, .034), (.001, .045)], 'skin', (s * .075, -.10, .022), 16)])
    return lambda x, t: (x * (.036 + .05 * t * abs(x)), .17 - .30 * t, .042 - .012 * abs(x)), lambda x: (x * .07, -.36 + .05 * abs(x), .0)
@of
def ishari_gun(k, r): k.lathe([(.8, 0), (.85, .14), (.6, .3)], 'skin'); k.ring((0, 0, .2), .72, .06, 'trim'); k.part('turret', (0, 0, .25)); k.limb([(0, -.7, .75), (0, .3, .95), (0, 1.5, .95), (0, 2.4, .95)], [.2, .42, .18, .12], 'skin'); [k.ring((0, .9 + i * .5, .95), .42 - i * .08, .045, 'trim', 'y', 28, 6) for i in range(3)]; k.ball((0, 2.4, .95), .17, 'glow')
@of
def ishari_drive(k, r): k.lathe([(.7, 0), (1.0, .5), (1.1, 1.1), (.85, 1.35), (.8, .9)], 'skin', (0, 0, 0), 26, (90, 0, 0)); k.ring((0, -1.2, 0), 1.08, .1, 'trim', 'y'); k.ball((0, -1.05, 0), .8, 'glow', (1, .4, 1)); k.ring((0, -.6, 0), 1.7, .06, 'trim', 'y', 44, 6)
@of
def ishari_walker(k, r):
    k.lathe([(.05, .5), (1.5, .75), (1.7, .95), (1.2, 1.15)], 'trim', seg=30); k.lathe([(1.15, 1.1), (.85, 2.4), (.55, 4.0), (.8, 4.9), (.62, 5.3), (.2, 5.5)], 'skin', seg=20, wave=.06, waves=9); k.limb([(0, 0, 5.4), (0, .05, 6.1), (0, .1, 6.6)], [.16, .30, .16], 'skin'); k.gem((0, -.1, 6.4), (0, -.5, 7.4), .16, 'trim', 5); k.ring((0, -.6, 5.6), 1.35, .06, 'trim', 'y', 48, 6); [k.gem((math.cos(a) * 1.35, -.6, 5.6 + math.sin(a) * 1.35), (math.cos(a) * 1.85, -.6, 5.6 + math.sin(a) * 1.85), .07, 'trim', 4) for a in [TAU * i / 12 for i in range(12)]]; k.both(lambda s: k.blade([(s * .7, -.1, 5.1), (s * 1.3, -.5, 3.4), (s * 1.6, -.9, 1.3)], [(s * .3, -.5, 5.1), (s * .5, -1.1, 3.4), (s * .5, -1.6, 1.3)], .05, 'skin2')); k.ball((0, 0, .6), .7, 'glow', (1, 1, .3))
    k.part('turret', (0, .1, 4.7)); k.both(lambda s: k.limb([(s * .65, .1, 4.9), (s * .95, .9, 4.4), (s * .2, 1.7, 4.6)], (.18, .10), 'skin', 9)); k.limb([(0, .9, 4.6), (0, 2.6, 4.7)], (.07, .07), 'trim', 8); k.ball((0, 2.7, 4.7), .24, 'glow'); k.part()
@of
def ishari_heavy(k, r):
    k.both(lambda s: [k.ring((s * 2.1, -.2, 3.2), 3.0, .22, 'trim', 'x', 60, 10), k.ring((s * 2.1, -.2, 3.2), 2.5, .10, 'skin', 'x', 60, 8)] + [k.limb([(s * 2.1, -.2, 3.2), (s * 2.1, -.2 + math.cos(a) * 3, 3.2 + math.sin(a) * 3)], (.10, .06), 'trim', 6) for a in [TAU * i / 8 for i in range(8)]]); k.limb([(0, 4.2, 2.6), (0, 2, 3), (0, -.8, 3.3), (0, -3.4, 3.0)], [.2, 1.1, 1.5, .4], 'skin', 18, .8); k.limb([(-2.3, -.2, 3.2), (2.3, -.2, 3.2)], (.3, .3), 'trim'); k.blade([(-1.3, -1.6, 4), (-1.7, -3.4, 5), (-1.2, -4.6, 6.8)], [(1.3, -1.6, 4), (1.7, -3.4, 5), (1.2, -4.6, 6.8)], .08, 'skin')
    k.part('turret', (0, -.2, 4.6)); k.lathe([(1.0, 4.4), (1.05, 4.9), (.5, 5.5)], 'skin', (0, -.2, 0)); k.limb([(0, -.6, 5.2), (0, 1.2, 5.5), (0, 3.2, 5.6)], [.3, .42, .2], 'skin'); [k.ring((0, .8 + i * .8, 5.5), .8 - i * .15, .07, 'trim', 'y') for i in range(3)]; k.ball((0, 3.2, 5.6), .32, 'glow'); k.part()
@of
def ishari_home(k, r): k.lathe([(4.8, 0), (4.8, .5), (4.4, .7), (4.4, .8)], 'skin'); [k.cyl((math.cos(a) * 4.0, math.sin(a) * 4.0, 2.6), .28, 3.8, 'skin', .22) for a in [TAU * i / 12 for i in range(12)]]; k.lathe([(3.2, .7), (3.2, 4.6), (4.5, 4.6), (4.6, 5.0), (3.4, 5.4), (3.1, 6.6), (2.0, 8.0), (.5, 8.8), (.05, 10.4)], 'skin', seg=36); k.ring((0, 0, 5.0), 4.6, .12, 'trim'); k.ring((0, 0, 6.6), 3.12, .1, 'trim'); k.wins((0, 0, 0), 3.2, 2.6, 2.6, 1, 8, 'warm', .8, 2.2, skip=.2)
@of
def ishari_tower(k, r): k.lathe([(5.4, 0), (4.8, 1), (3.0, 3), (2.4, 14), (2.2, 26), (3.6, 28), (3.7, 29.4), (2.6, 30), (2.5, 33), (1.8, 35.5), (.4, 37.2), (.05, 43)], 'skin', seg=32); [k.ring((0, 0, z), R, .16, 'trim') for z, R in ((3, 3.05), (14, 2.45), (28.8, 3.75), (33, 2.52))]; k.wins((0, 0, 0), 2.7, 5, 25, 7, 6, 'warm', .4, 1.6, R2=2.2, skip=.3); k.ring((0, 0, 33), 7.2, .22, 'trim', 'x', 64, 8, (0, 0, 40)); [k.arch((math.cos(a) * 9, math.sin(a) * 9, 0), (math.cos(a) * 2.4, math.sin(a) * 2.4, 16), 5, .5, 'skin', .4, 9) for a in [TAU * i / 4 for i in range(4)]]
@of
def ishari_hall(k, r):
    [k.lathe([(30 - i * 2, i * .9), (30 - i * 2, i * .9 + .9), (28 - i * 2, i * .9 + .9)], 'skin', seg=60) for i in range(3)]; k.lathe([(17, 2.5), (17, 15), (19, 15.4), (19, 17), (16, 18), (15.4, 22), (13, 29), (8, 34), (3, 36), (2.6, 40), (1.4, 42), (.1, 52)], 'skin', seg=56); [k.cyl((math.cos(a) * 21, math.sin(a) * 21, 9), .8, 13, 'skin', .65) for a in [TAU * i / 24 for i in range(24)]]; k.lathe([(19.5, 15.5), (22.4, 15.5), (22.4, 16.8), (19.5, 17.4)], 'skin', seg=60); [k.ring((0, 0, z), R, .35, 'trim', seg=72) for z, R in ((16.6, 22.5), (22, 15.5), (36, 3.1))]; k.wins((0, 0, 0), 17, 6, 11, 2, 24, 'warm', 1.3, 3.0, skip=.1)
    k.ring((0, -3, 30), 27, .8, 'trim', 'y', 96, 10); k.ring((0, -3, 30), 24.6, .3, 'trim', 'y', 96, 8); [k.gem((math.cos(a) * 27, -3, 30 + math.sin(a) * 27), (math.cos(a) * 33, -3, 30 + math.sin(a) * 33), .8, 'trim', 4) for a in [TAU * i / 24 for i in range(24)] if math.sin(a) > -.8]; k.ball((0, 0, 40.5), 1.9, 'glow'); [(k.cyl((s * 27, y, 8), 1.0, 16, 'skin', .7), k.ball((s * 27, y, 17), 1.1, 'glow')) for s in (-1, 1) for y in (-8, 8)]
@of
def ishari_wild(k, r): k.limb([(0, 0, 0), (.3, .1, 1.6), (-.2, .3, 3.0)], [.32, .2, .14], 'dark', 8); [k.ball((x, y, z), q, 'blossom', (1, 1, .72), 12) for x, y, z, q in ((0, .2, 4.0, 1.7), (1.4, .4, 3.6, 1.1), (-1.4, -.2, 3.7, 1.2), (.2, 1.5, 3.4, 1.0), (.1, -1.2, 3.5, 1.1))]; k.lathe([(2.0, 0), (2.0, .4), (1.7, .5)], 'skin', seg=24)
# ================================================================ Nommari: saucers, black halls and rings of light
def saucer(k, c, R, h=1., dome=True, lights=18):
    k.lathe([(R * .30, -h * R * .17), (R * .62, -h * R * .12), (R * .92, -h * R * .035), (R, 0), (R * .92, h * R * .035), (R * .60, h * R * .12), (R * .32, h * R * .17)], 'skin', c, 56 if lights > 6 else 24); k.ring(c, R * .985, R * .013, 'glow', seg=60 if lights > 6 else 24, sub=6 if lights > 6 else 4); [k.ball((c[0] + math.cos(a) * R * .72, c[1] + math.sin(a) * R * .72, c[2] - h * R * .092), R * .026, 'glow', seg=6) for a in [TAU * i / lights for i in range(lights)]]
    if dome: k.ball((c[0], c[1], c[2] + h * R * .14), R * .32, 'trim', (1, 1, .62), 26 if lights > 6 else 12); k.ring((c[0], c[1], c[2] + h * R * .16), R * .33, R * .014, 'glow', seg=40 if lights > 6 else 16, sub=6 if lights > 6 else 4)
@of
def nommari_ship(k, b, r):
    saucer(k, (0, 0, 0), .47 if b < 3 else .40, 1.05, b < 2); k.lathe([(.14, 0), (.11, -.035), (.05, -.05)], 'skin2', (0, 0, -.065), 30); k.ball((0, 0, -.11), .05, 'glow', (1, 1, .45), 18); [k.box((math.cos(a) * .24, math.sin(a) * .24, .058), (.12, .012, .012), 'skin2', .1, (0, 13, math.degrees(a))) for a in [TAU * i / 12 for i in range(12)]]
    if b > 1: k.lathe([(.13, .05), (.09, .08), (.09, .12)], 'skin2', seg=30); saucer(k, (0, 0, .14), .22, 1.1, b < 4, 12)
    if b > 2: k.ring((0, 0, 0), .47, .014, 'skin2', seg=72, sub=8); [k.box((math.cos(a) * .435, math.sin(a) * .435, 0), (.09, .025, .014), 'skin2', .1, (0, 0, math.degrees(a))) for a in [TAU * i / 6 for i in range(6)]]; [saucer(k, (math.cos(a) * .47, math.sin(a) * .47, .0), .075, 1.4, True, 6) for a in [TAU * i / 6 + TAU / 12 for i in range(6)]]
    if b > 3: k.lathe([(.07, .15), (.05, .2)], 'skin2', seg=24); saucer(k, (0, 0, .22), .12, 1.2, True, 8); saucer(k, (0, 0, -.13), .16, 1.0, False, 10)
    R = .30 if b < 3 else .26; z = .075 if b < 3 else .068; return lambda x, t: ((x * R * math.sin(math.pi * (.22 + .6 * t))), R * math.cos(math.pi * (.22 + .6 * t)) if x else -R, z), lambda x: (x * .2, -math.sqrt(max(0, .40 ** 2 - (x * .2) ** 2)) + .02 + (.05 if b > 2 else 0), .0)
@of
def nommari_gun(k, r): k.lathe([(.8, 0), (.7, .2), (.5, .3)], 'skin2'); k.part('turret', (0, 0, .25)); k.ball((0, 0, .8), .72, 'skin', (1, 1, .7), 22); k.ring((0, 0, .8), .72, .05, 'glow'); k.limb([(0, .5, .85), (0, 2.3, .95)], (.12, .05), 'skin2', 8); k.ball((0, 2.35, .95), .14, 'glow')
@of
def nommari_drive(k, r): k.box((0, -.4, 0), (2.4, 1.4, .5), 'skin2', .3); k.box((0, -1.08, 0), (2.1, .16, .24), 'glow', .2); k.both(lambda s: k.ball((s * 1.2, -.5, 0), .35, 'skin', (1, 1.6, .8), 14))
@of
def nommari_walker(k, r):
    [k.leg(i, [(math.cos(a) * .9, math.sin(a) * .9, 6.2), (math.cos(a) * 2.6, math.sin(a) * 2.6, 6.9), (math.cos(a) * 3.0, math.sin(a) * 3.0, 3.4), (math.cos(a) * 3.3, math.sin(a) * 3.3, .05)], [.20, .17, .13, .09], 'skin2', foot=lambda p: k.lathe([(.4, 0), (.3, .2), (.1, .4)], 'skin2', (p[0], p[1], 0), 12)) for i, a in enumerate((math.pi / 2, math.pi * 7 / 6, -math.pi / 6))]; saucer(k, (0, 0, 6.6), 2.3, 1.5, True, 10); k.lathe([(.8, 6.4), (.6, 5.7), (.2, 5.4)], 'skin2')
    k.part('turret', (0, 0, 5.6)); k.ball((0, .3, 5.4), .46, 'skin', seg=14); k.limb([(0, .5, 5.4), (0, 2.4, 5.2)], (.14, .07), 'skin2', 8); k.ball((0, 2.5, 5.2), .2, 'glow'); k.part()
@of
def nommari_heavy(k, r):
    k.ball((0, 0, 4.4), 2.5, 'skin', seg=32); k.ring((0, 0, 4.4), 3.5, .20, 'skin2', seg=64, sub=8, rot=(14, 0, 0)); k.ring((0, 0, 4.4), 3.5, .08, 'glow', seg=64, sub=6, rot=(14, 0, 0), flat=2.8); k.ring((0, 0, 4.4), 2.52, .06, 'glow', seg=60, sub=6); [k.leg(i, [(math.cos(a) * 1.6, math.sin(a) * 1.6, 2.7), (math.cos(a) * 3.1, math.sin(a) * 3.1, 2.7), (math.cos(a) * 3.7, math.sin(a) * 3.7, .1)], [.4, .32, .22], 'skin2') for i, a in enumerate([TAU * i / 4 + TAU / 8 for i in range(4)])]
    k.part('turret', (0, 0, 6.6)); k.lathe([(1.1, 6.6), (1.0, 7.1), (.4, 7.4)], 'skin2'); k.box((0, 1.4, 7.0), (.7, 3.2, .3), 'skin2', .2); k.ball((0, 3.0, 7.0), .36, 'glow', (1, 1, .6)); k.part()
@of
def nommari_home(k, r): k.lathe([(1.6, 0), (1.1, 1.2), (.9, 3.2), (1.3, 3.8)], 'skin2'); saucer(k, (0, 0, 4.6), 4.8, 1.3, True, 14); k.wins((0, 0, 0), 3.9, 5.05, 5.05, 1, 16, 'glow', .6, .22, skip=.3)
@of
def nommari_tower(k, r): k.lathe([(4.2, 0), (2.4, 2), (1.5, 8), (1.2, 40), (.3, 44)], 'skin2', seg=24); [saucer(k, (0, 0, z), R, 1.0, z > 36, 16) for z, R in ((9, 5.8), (17, 7.6), (24, 5.0), (30, 6.6), (38, 3.6))]; k.wins((0, 0, 0), 1.55, 11, 34, 9, 5, 'glow', .25, 1.0, R2=1.25)
@of
def nommari_hall(k, r):
    [k.ring((0, 0, .6 + i * .5), 29 - i * 4, 1.0, ('skin2', 'skin')[i % 2], seg=84, sub=8) for i in range(3)]; [k.limb([(math.cos(a) * 25, math.sin(a) * 25, 0), (math.cos(a) * 21, math.sin(a) * 21, 14), (math.cos(a) * 14, math.sin(a) * 14, 23)], [1.4, .9, 1.2], 'skin2', 9) for a in [TAU * i / 9 for i in range(9)]]; saucer(k, (0, 0, 26), 27, .95, False, 40); saucer(k, (0, 0, 32.5), 15, 1.1, False, 24); saucer(k, (0, 0, 37.5), 8, 1.3, True, 16); k.lathe([(5, 0), (2.6, 4), (2.2, 22)], 'skin2'); k.ball((0, 0, 12), 3.6, 'glow', seg=26); [k.ring((0, 0, 12), 6 + i * 1.6, .16, 'glow', 'z', 60, 6, (18 * (i + 1), 0, i * 60)) for i in range(2)]; k.lathe([(.7, 40), (.3, 50), (.1, 58)], 'skin2')
@of
def nommari_wild(k, r): k.lathe([(1.0, 0), (.5, .4), (.2, 1.4), (.14, 5.4)], 'skin2', seg=12); k.ring((0, 0, 5.8), 1.2, .09, 'glow'); k.ball((0, 0, 5.8), .3, 'skin2', seg=10)
# ================================================================ Tamarin: birds between floating rocks
def feather(k, a, b, w, mat='skin', up=(0, 0, 1), curl=.0): k.leaf(a, b, w, mat, w * .07, up, curl, 6, .8)
def birdhead(k, x, y, z, q):
    P = lambda a, b, c: (x + a * q, y + b * q, z + c * q); k.limb([P(0, -.09, -.02), P(0, 0, .0), P(0, .05, .0)], [.030 * q, .034 * q, .020 * q], 'skin', 12); k.gem(P(0, .035, .0), P(0, .15, -.035), .019 * q, 'trim', 6, .2, .9); k.both(lambda s: k.ball(P(s * .024, .024, .012), .0075 * q, 'glow', seg=8)); [feather(k, P(0, -.0 - i * .012, .022), P((i - 2) * .025, -.13 - i * .02, .10 - .016 * i), .022 * q, 'skin2', (1, 0, 0)) for i in range(5)]
@of
def tamarin_ship(k, b, r):
    k.limb([(0, .30, .03), (0, .14, .028), (0, -.08, .02), (0, -.28, .008)], [.030, .058, .050, .016], 'skin', 16, .85); birdhead(k, 0, .35, .045, 1)
    def wing(s, y, q, z, up, n):
        B = spl([(s * .04, y, z), (s * .18 * q, y + .06 * q, z + .05 * up), (s * .40 * q, y - .03 * q, z + .075 * up)], 13); k.limb([B[0], B[6], B[12]], [.018 * q, .012 * q, .003], 'skin', 9)
        for i in range(n): t = i / (n - 1); p = B[int(1 + t * 11)]; feather(k, p, (p[0] + s * (.01 + .11 * t * t) * q, p[1] - (.15 + .11 * math.sin(math.pi * (.25 + .65 * t))) * q, p[2] - .012 - .02 * t), .042 * q, ('skin', 'skin2')[i % 2])
        for i in range(n): t = i / (n - 1); p = B[int(1 + t * 10)]; feather(k, (p[0], p[1] + .004, p[2] + .006), (p[0] + s * .03 * t, p[1] - .085 * q, p[2] + .004), .034 * q, 'skin2')
    k.both(lambda s: [wing(s, .13, 1, .04, 1, 8 + b)] + ([wing(s, -.03, .66, .025, -1.1, 6 + b)] if b > 1 else [])); n = 3 + 2 * (b > 0) + 2 * (b > 2); [feather(k, (0, -.24, .01), ((i - (n - 1) / 2) * .055, -.50 + abs(i - (n - 1) / 2) * .03, .0), .045, ('skin2', 'skin')[i % 2]) for i in range(n)]; [k.ring((0, .20 - i * .09, .027), .056 - .004 * abs(i - 1), .004, 'trim', 'y', 26, 6) for i in range(1 + b)]
    if b > 2: k.both(lambda s: [k.limb([(s * .07, .10, .02), (s * .085, -.04, .02), (s * .07, -.22, .012)], [.012, .024, .012], 'trim', 12)]); [k.lathe([(.013, 0), (.010, .05), (.018, .056), (.001, .075)], 'trim', (0, .05 - i * .07, .062), 12) for i in range(b - 1)]
    return lambda x, t: (x * .044, .17 - .34 * t, .066 - .014 * abs(x) - .012 * t), lambda x: (x * .06, -.24 + .05 * abs(x), .012)
@of
def tamarin_gun(k, r): gunbase(k, .7, 'trim'); k.limb([(0, -.7, .8), (0, .2, .95), (0, 1.0, .95)], [.2, .42, .26], 'skin'); k.gem((0, .9, .95), (0, 2.5, .95), .22, 'trim', 6, .2, .9); k.ball((0, .1, 1.35), .16, 'glow'); k.both(lambda s: [feather(k, (s * .3, .3, 1.0), (s * (.8 + .2 * i), -1.5, 1.3 - .3 * i), .4, ('skin2', 'skin')[i % 2]) for i in range(3)])
@of
def tamarin_drive(k, r): k.lathe([(.6, 0), (.95, .5), (.9, 1.1), (.7, 1.4), (.55, .9)], 'trim', (0, 0, 0), 18, (90, 0, 0)); k.ball((0, -1.15, 0), .58, 'glow', (1, .6, 1)); [feather(k, (math.cos(a) * .85, -.3, math.sin(a) * .85), (math.cos(a) * 1.25, -2.5, math.sin(a) * 1.25), .6, 'skin', (math.cos(a), 0, math.sin(a))) for a in [TAU * i / 6 for i in range(6)]]
@of
def tamarin_walker(k, r):
    k.limb([(0, 1.0, 4.9), (0, .2, 4.4), (0, -1.2, 4.2), (0, -2.2, 4.3)], [.45, .95, .85, .3], 'skin', 16); k.limb([(0, .8, 4.9), (0, 1.5, 5.8), (0, 1.6, 6.8)], [.4, .26, .24], 'skin'); [feather(k, (x * .25, -1.8, 4.4), (x * .8, -4.6 + abs(x) * .3, 4.0 + .2 * (i % 2)), .7, ('skin', 'skin2')[i % 2]) for i, x in enumerate((-2, -1, 0, 1, 2))]; k.both(lambda s: [feather(k, (s * .8, .7 - i * .25, 4.9 - .1 * i), (s * (1.5 - .1 * i), -2.4 - .25 * i, 3.9 - .35 * i), .7, ('skin2', 'skin')[i % 2], (s, 0, .5)) for i in range(5)])
    for i, s in enumerate((-1, 1)): k.leg(i, [(s * .55, -.2, 3.9), (s * .75, .5, 2.7), (s * .75, -.6, 1.6), (s * .75, .1, .1)], [.42, .24, .13, .12], 'trim', foot=lambda p: [k.gem((p[0], p[1], .14), (p[0] + q * .5, p[1] + 1.1, .05), .11, 'trim', 5) for q in (-1, 0, 1)])
    k.part('turret', (0, 1.6, 6.8)); birdhead(k, 0, 1.8, 7.0, 11); k.both(lambda s: k.limb([(s * .35, 1.5, 6.7), (s * .35, 2.9, 6.6)], (.10, .08), 'trim', 8)); k.both(lambda s: k.ball((s * .35, 2.95, 6.6), .12, 'glow', seg=8)); k.part()
@of
def tamarin_heavy(k, r):
    k.rock((0, 0, 3.4), (3.4, 3.8, 1.7), 'rock', 5, 18); k.gem((0, 0, 3.0), (.3, .2, .4), 1.9, 'rock', 7, .2, 1.1); k.lathe([(2.9, 4.4), (3.1, 4.9), (2.7, 5.3)], 'trim', seg=24); k.both(lambda s: [feather(k, (s * 2.6, 1.6 - i * .5, 4.4), (s * (5.2 - .25 * i), -.8 - i * .7, 4.9 - .35 * i), 1.0, ('skin', 'skin2')[i % 2]) for i in range(5)]); k.ball((0, 0, 1.6), .5, 'glow', seg=12)
    k.part('turret', (0, 0, 5.2)); k.lathe([(1.4, 5.1), (1.5, 5.6), (.9, 6.2)], 'skin'); k.limb([(0, -1.4, 6.2), (0, 1, 6.5), (0, 3.6, 6.6)], [.3, .45, .28], 'trim'); k.both(lambda s: k.limb([(s * .2, 2.0, 6.5), (s * 1.8, 1.4, 6.6), (s * 2.7, .2, 6.6)], [.24, .18, .06], 'skin', 8)); k.ball((0, 3.7, 6.6), .34, 'glow'); k.part()
@of
def tamarin_home(k, r): k.rock((0, 0, -1.4), (4.6, 4.6, 2.2), 'rock', 3, 14); k.lathe([(2.6, 0), (2.2, 3), (2.4, 6), (3.6, 7), (3.7, 7.6), (2.4, 8.6), (1.2, 11), (.05, 14.5)], 'skin2', seg=20); k.ring((0, 0, 7.4), 3.7, .14, 'trim'); k.wins((0, 0, 0), 2.35, 2, 5.4, 3, 7, 'warm', .5, 1.0); k.lathe([(1.4, 0), (1.2, 4), (1.6, 4.6), (.05, 8)], 'skin', (3.0, .8, 0), 14); [feather(k, (0, 0, 9.4), (math.cos(a) * 4, math.sin(a) * 4, 12), 1.3, 'skin') for a in [TAU * i / 5 for i in range(5)]]
@of
def tamarin_tower(k, r):
    k.gem((0, 0, 1), (.8, .5, -20), 6.6, 'rock', 9, .12, .9); k.rock((0, 0, -.6), (7.4, 7.0, 2.8), 'rock', 8, 16); k.lathe([(3.6, 1), (2.4, 8), (1.9, 20), (3.8, 23), (4.0, 24), (2.2, 25.4), (1.5, 31), (.05, 42)], 'skin2', seg=22); k.lathe([(1.7, 1), (1.3, 13), (2.3, 14.6), (.05, 22)], 'skin2', (3.7, 1.6, 0), 16); k.lathe([(1.5, 1), (1.1, 9), (2.0, 10.4), (.05, 16)], 'skin', (-3.2, 2.6, 0), 16); [k.ring((0, 0, z), R, .18, 'trim') for z, R in ((8, 2.45), (23.7, 4.05))]; k.wins((0, 0, 0), 2.5, 4, 19, 6, 6, 'warm', .4, 1.4, R2=1.9); [feather(k, (0, 0, 26), (math.cos(a) * 7.5, math.sin(a) * 7.5, 31), 2.6, 'skin') for a in [TAU * i / 6 for i in range(6)]]
@of
def tamarin_hall(k, r):
    k.rock((0, 0, -3), (29, 27, 7), 'rock', 21, 26); k.gem((0, 0, -2), (3, -2, -42), 22, 'rock', 11, .15, .95); [k.rock((x, y, z), (q, q, q * .5), 'rock', i + 40, 14) for i, (x, y, z, q) in enumerate(((36, 8, 9, 5), (-33, -14, 16, 6), (-26, 27, 5, 4)))]
    for x, y, R, h in ((0, 0, 6, 50), (11, 6, 3.6, 34), (-10, 8, 3.8, 38), (8, -11, 3.4, 30), (-9, -10, 3.2, 26), (0, 16, 3.0, 24)): k.lathe([(R * 1.3, 0), (R * .8, h * .2), (R * .62, h * .5), (R * 1.15, h * .57), (R * 1.2, h * .6), (R * .6, h * .66), (.05, h)], 'skin2', (x, y, 2), 24); k.ring((x, y, 2 + h * .59), R * 1.21, .24, 'trim'); k.wins((x, y, 2), R * .84, h * .14, h * .48, 5, 7, 'warm', .6, 1.8, R2=R * .64); [feather(k, (x, y, 2 + h * .64), (x + math.cos(a) * R * 2.3, y + math.sin(a) * R * 2.3, 2 + h * .82), R * .8, 'skin') for a in [TAU * i / 6 for i in range(6)]]
    [k.arch(a, b, 2.5, .5, 'trim') for a, b in (((0, 0, 24), (11, 6, 20)), ((0, 0, 28), (-10, 8, 22)), ((11, 6, 12), (34, 8, 11)), ((-9, -10, 10), (-31, -14, 18)))]; k.both(lambda s: [feather(k, (s * 4, -2, 34 + i * 1.5), (s * (26 - i * 2.5), -8 - i, 46 - i * 5), 6, ('skin', 'skin2')[i % 2]) for i in range(5)])
@of
def tamarin_wild(k, r): k.limb([(0, 0, 0), (.4, 0, 2), (0, .3, 4.2)], [.3, .16, .1], 'bark', 7); [feather(k, (0, .3, 4), (math.cos(a) * 2.6, math.sin(a) * 2.6 + .3, 4.6 + (i % 2)), 1.0, ('skin', 'skin2')[i % 2]) for i, a in enumerate([TAU * i / 7 for i in range(7)])]; k.ball((0, .3, 4.5), .3, 'glow', seg=8)
