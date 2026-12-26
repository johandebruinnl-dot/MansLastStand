"""All textures of the game, computed from noise. No photos, no downloads.  python make_textures.py [group ...]"""
import numpy as np, sys, os, math
from PIL import Image, ImageDraw, ImageFilter
OUT = r'D:/ClaudeCode/MansLastStand/Game/Assets/Game/Resources/Textures'
os.makedirs(OUT, exist_ok=True)
want = set(sys.argv[1:])
def on(g): return not want or g in want

def save(name, a, mode=None):
    a = np.clip(a, 0, 1); a = (a * 255 + 0.5).astype(np.uint8); Image.fromarray(a, mode).save(f'{OUT}/{name}.png'); print(name, a.shape, flush=True)
def smooth(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def lerp(a, b, t): return a + (b - a) * t
def mix(c1, c2, t): return np.asarray(c1) * (1 - t[..., None]) + np.asarray(c2) * t[..., None]

# ---- tileable 2D noise
def tnoise(n, period, seed):
    r = np.random.default_rng(seed); g = r.random((period, period)); x = np.arange(n) * period / n; i = x.astype(int); f = x - i; f = f * f * f * (f * (f * 6 - 15) + 10); j = (i + 1) % period; i %= period
    a = g[np.ix_(i, i)]; b = g[np.ix_(i, j)]; c = g[np.ix_(j, i)]; d = g[np.ix_(j, j)]; fx = f[None, :]; fy = f[:, None]
    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy
def tfbm(n, period, octs, seed, gain=0.5):
    s = 0; w = 0; a = 1.0
    for o in range(octs):
        p = period * 2 ** o
        if p > n: break
        s = s + a * tnoise(n, p, seed + o * 31); w += a; a *= gain
    return s / w
def tcell(n, cells, seed):
    """tileable cellular noise: distance to nearest and second nearest point"""
    r = np.random.default_rng(seed); px = r.random((cells, cells)); py = r.random((cells, cells)); idr = r.random((cells, cells)); x = np.arange(n) * cells / n; X, Y = np.meshgrid(x, x); ix = X.astype(int); iy = Y.astype(int); d1 = np.full((n, n), 9.0); d2 = np.full((n, n), 9.0); idn = np.zeros((n, n))
    for a in (-1, 0, 1):
        for b in (-1, 0, 1):
            cx = (ix + a) % cells; cy = (iy + b) % cells; d = np.hypot(ix + a + px[cy, cx] - X, iy + b + py[cy, cx] - Y); m = d < d1; d2 = np.where(m, d1, np.minimum(d2, d)); idn = np.where(m, idr[cy, cx], idn); d1 = np.where(m, d, d1)
    return d1, d2, idn
def normal(h, strength):
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * strength; dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * strength; l = np.sqrt(dx * dx + dy * dy + 1); return np.stack([-dx / l * .5 + .5, dy / l * .5 + .5, 1 / l * .5 + .5], -1)
def blur(a, r):
    n = a.shape[0]; f = np.fft.fftfreq(n); g = np.exp(-2 * (math.pi * r) ** 2 * (f[:, None] ** 2 + f[None, :] ** 2)); return np.real(np.fft.ifft2(np.fft.fft2(a) * g))

# ------------------------------------------------------------------ hull panels
def rects(x, y, w, h, r, out, minsize, depth=0):
    if depth > 7 or (w <= minsize * 2 and h <= minsize * 2) or (depth > 2 and r.random() < 0.16): out.append((x, y, w, h)); return
    if w > h * r.uniform(0.7, 1.4) and w > minsize * 2: s = int(w * r.choice([.33, .5, .5, .62]) / 8) * 8; rects(x, y, s, h, r, out, minsize, depth + 1); rects(x + s, y, w - s, h, r, out, minsize, depth + 1)
    elif h > minsize * 2: s = int(h * r.choice([.33, .5, .5, .62]) / 8) * 8; rects(x, y, w, s, r, out, minsize, depth + 1); rects(x, y + s, w, h - s, r, out, minsize, depth + 1)
    else: out.append((x, y, w, h))

def panels(name, seed, minsize, wear=1.0, strength=5):
    n = 1024; r = np.random.default_rng(seed); H = np.zeros((n, n)); tone = np.zeros((n, n)); gloss = np.zeros((n, n)); rc = []; rects(0, 0, n, n, r, rc, minsize)
    for x, y, w, h in rc:
        lvl = r.choice([0, 0, 0, .35, -.3]); g = 3; H[y:y + h, x:x + w] = 1 + lvl; H[y:y + g, x:x + w] = 0; H[y:y + h, x:x + g] = 0; tone[y:y + h, x:x + w] = r.normal(0, .05); gloss[y:y + h, x:x + w] = r.normal(0, .06)
        k = r.random()
        if k < .30 and w > 70 and h > 70:                                   # inner plate
            m = 12; H[y + m:y + h - m, x + m:x + w - m] += .3; H[y + m:y + m + 2, x + m:x + w - m] -= .4; H[y + m:y + h - m, x + m:x + m + 2] -= .4
        elif k < .46 and w > 60 and h > 60:                                 # vent slats
            m = 14
            for q in range(y + m, y + h - m - 6, 12): H[q:q + 6, x + m:x + w - m] -= .7; tone[q:q + 6, x + m:x + w - m] -= .16
        elif k < .60 and w > 50 and h > 50:                                 # hatch
            cx, cy = x + w // 2, y + h // 2; R = min(w, h) // 3; Y, X = np.ogrid[max(0, cy - R - 2):cy + R + 2, max(0, cx - R - 2):cx + R + 2]; d = np.hypot(X - cx, Y - cy); s = H[max(0, cy - R - 2):cy + R + 2, max(0, cx - R - 2):cx + R + 2]; dd = d[:s.shape[0], :s.shape[1]]; s += np.where(dd < R, .35, 0) - np.where(np.abs(dd - R) < 2.2, .7, 0)
        if min(w, h) > 40:                                                  # rivets
            for q in range(x + 9, x + w - 5, 22):
                for p in (y + 8, y + h - 8): H[p - 1:p + 2, q - 1:q + 2] += .35
    fine = tfbm(n, 8, 7, seed + 1); streak = np.repeat(tnoise(n, 256, seed + 2)[:1], n, 0) * .5 + tfbm(n, 4, 5, seed + 3) * .5; cavity = np.clip(blur(H, 5) - H, 0, 1); dirt = np.clip(smooth(.5, .85, fine * .6 + streak * .5) * .8 + cavity * 1.6, 0, 1) * wear; scr = np.zeros((n, n)); im = Image.new('L', (n, n)); dr = ImageDraw.Draw(im)
    for _ in range(int(240 * wear)): x, y = r.integers(0, n, 2); a = r.normal(0, .5); l = r.integers(8, 70); dr.line((x, y, x + l * math.cos(a), y + l * math.sin(a)), fill=int(r.integers(60, 200)))
    scr = np.asarray(im) / 255.0; edge = np.clip(H - blur(H, 3), 0, 1); worn = np.clip(edge * 1.5 * smooth(.45, .7, tfbm(n, 16, 5, seed + 7)), 0, 1) * wear
    albedo = np.clip(.80 + tone + (fine - .5) * .10 - dirt * .34 + scr * .10 + worn * .22, 0, 1); smo = np.clip(.62 + gloss - dirt * .40 + (fine - .5) * .22 - scr * .12, 0, 1); ao = np.clip(1 - cavity * 1.6 - (H < .05) * .55, 0, 1)
    save(name + '_n', normal(blur(H, .8) + fine * .10 + scr * -.08, strength)); save(name + '_m', np.stack([albedo, ao, worn, smo], -1))   # R tone, G occlusion, B bare metal, A smoothness

if on('panels'): panels('panel', 11, 48); panels('plate', 23, 120, 1.25, 4)
if on('build'):
    n = 1024                                                               # concrete
    f = tfbm(n, 4, 8, 60); g = tfbm(n, 64, 4, 61); d1, d2, _ = tcell(n, 9, 62); w = tfbm(n, 6, 6, 63); crack = smooth(.035, .0, np.abs(d2 - d1) + (w - .5) * .16) * smooth(.52, .7, tfbm(n, 3, 4, 64)); H = np.ones((n, n))
    for k in range(0, n, 256): H[k:k + 4] = 0; H[:, k:k + 4] = 0
    pores = smooth(.72, .8, tnoise(n, 256, 66)); H2 = H * .6 + f * .5 + g * .25 - crack * .8 - pores * .25; tone = np.clip(.72 + (f - .5) * .42 + (g - .5) * .18 - crack * .3 - (H < .5) * .22, 0, 1); save('concrete_n', normal(H2, 4)); save('concrete_m', np.stack([tone, np.clip(1 - crack * .5 - (H < .5) * .5, 0, 1), np.zeros((n, n)), np.clip(.30 + (f - .5) * .3, 0, 1)], -1))
    x = np.arange(n) / n; c = (np.sin(x * math.tau * 32) * .5 + .5) ** .7; H = np.repeat(c[None], n, 0); f = tfbm(n, 4, 7, 70); rust = smooth(.52, .72, f * .7 + tfbm(n, 32, 4, 71) * .3); tone = np.clip(.62 + c[None] * .16 - rust * .22 + (f - .5) * .2, 0, 1); save('sheet_n', normal(H * 2.2 + f * .2, 3)); save('sheet_m', np.stack([tone, np.clip(.55 + H * .5, 0, 1), rust, np.clip(.55 - rust * .35, 0, 1)], -1))   # corrugated sheet
    r = np.random.default_rng(80); W = np.zeros((n, n, 4)); W[..., 0] = .30; W[..., 3] = .85; H = np.ones((n, n)); lit = np.zeros((n, n))   # office windows
    for j in range(16):
        for i in range(32):
            y, x = j * 64, i * 32; H[y + 14:y + 52, x + 4:x + 28] = .3; on_ = r.random(); v = 0 if on_ < .45 else r.uniform(.35, 1); lit[y + 14:y + 52, x + 4:x + 28] = v * (1 if r.random() < .7 else .6); W[y + 14:y + 52, x + 4:x + 28, 0] = .10; W[y:y + 14, x:x + 32, 0] = .62; W[y + 52:y + 64, x:x + 32, 0] = .62; W[y + 14:y + 52, x:x + 4, 0] = .5; W[y + 14:y + 52, x + 28:x + 32, 0] = .5
    f = tfbm(n, 4, 6, 81); W[..., 0] *= .85 + f * .3; W[..., 1] = lit; W[..., 3] = np.where(H < .5, .92, .35); save('windows_m', W); save('windows_n', normal(blur(H, .8), 3))
    L = np.zeros((n, n)); r = np.random.default_rng(90)                      # rows of tiny lights for big ships
    for j in range(0, n, 32):
        if r.random() < .45: continue
        x = 0
        while x < n:
            run = r.integers(3, 18)
            if r.random() < .55:
                for q in range(run):
                    if x + q * 12 + 6 < n and r.random() < .8: L[j + 12:j + 17, x + q * 12:x + q * 12 + 6] = r.uniform(.4, 1)
            x += run * 12 + r.integers(10, 90)
    save('shiplights', L)
if on('ground'):
    n = 1024
    def ground(name, col, H, strength, sm): save(name, np.concatenate([np.clip(col, 0, 1), np.clip(sm, 0, 1)[..., None]], -1)); save(name + '_n', normal(H, strength))
    f = tfbm(n, 8, 7, 100); g = tfbm(n, 64, 4, 101, .7); b = tfbm(n, 3, 5, 102); blades = np.zeros((n, n)); im = Image.new('F', (n * 2, n * 2)); dr = ImageDraw.Draw(im); r = np.random.default_rng(103)
    for _ in range(52000): x, y = r.integers(0, n * 2, 2); a = r.normal(-math.pi / 2, .9); l = r.integers(10, 30); dr.line((x, y, x + l * math.cos(a), y + l * math.sin(a)), fill=float(r.random()), width=2)
    q = np.asarray(im.resize((n, n), Image.BILINEAR)); q = np.maximum(q, 0); base = mix([.075, .115, .035], [.22, .27, .085], np.clip(q * .75 + f * .35, 0, 1)); base = base * (.75 + .5 * b[..., None]); base = mix(base, np.array([.30, .26, .13]), smooth(.60, .85, b) * .5 * q); ground('grass', base, q * 1.2 + f, 2.4, .16 + q * .10)
    d1, d2, idn = tcell(n, 26, 110); s1, s2, ids = tcell(n, 60, 111); f = tfbm(n, 6, 8, 112); peb = smooth(.42, .2, d1) * (idn > .55); sml = smooth(.42, .2, s1) * (ids > .4); H = f * 1.1 + peb * .9 + sml * .35; col = mix([.17, .125, .085], [.36, .28, .20], np.clip(f * 1.2 - .1, 0, 1)); col = mix(col, np.array([.40, .37, .33]), np.clip(peb * .8 + sml * .4, 0, 1)); ground('dirt', col, H, 3.2, .14 + peb * .15)
    a = np.abs(tfbm(n, 4, 8, 120) * 2 - 1); b = tfbm(n, 6, 8, 121); d1, d2, idn = tcell(n, 7, 122); w = tfbm(n, 5, 6, 125); e = smooth(-.12, .10, d2 - d1 + (w - .5) * .9); lay = np.sin((np.arange(n)[:, None] / n * 22 + b * 3.4) * math.tau) * .5 + .5; H = (1 - a) * 1.5 + e * .22 + b * 1.1 + lay * .20; col = mix([.13, .125, .12], [.42, .40, .37], np.clip(b * .75 + (1 - a) * .30 + lay * .10 - .1, 0, 1)); col = mix(col, np.array([.36, .29, .21]), smooth(.55, .8, tfbm(n, 3, 5, 123)) * .55); col *= (.80 + .20 * e)[..., None] * (.72 + .5 * smooth(0, .30, a))[..., None]; ground('rock', col, H, 5.5, .22 + (1 - e) * .1)
    f = tfbm(n, 5, 7, 130); rip = np.sin((np.arange(n)[None] / n * 26 + tfbm(n, 3, 5, 131) * 5) * math.tau) * .5 + .5; col = mix([.42, .35, .235], [.62, .54, .40], np.clip(f * .8 + rip * .28, 0, 1)); ground('sand', col, rip * .6 + f + tnoise(n, 256, 132) * .3, 1.8, .18 + 0 * f)
    f = tfbm(n, 4, 8, 140); col = mix([.80, .84, .90], [.97, .98, 1.0], f); ground('snow', col, f * 1.4 + tnoise(n, 256, 141) * .15, 2.0, .42 + f * .2)
    im = Image.new('RGBA', (1024, 1024), (0, 0, 0, 0)); dr = ImageDraw.Draw(im); r = np.random.default_rng(150)      # a twig full of leaves
    def leaf(x, y, a, l, w, c):
        p = []; q = []
        for k in range(9): t = k / 8; o = math.sin(t * math.pi) ** .8 * w; cx, cy = x + math.cos(a) * l * t, y + math.sin(a) * l * t; p.append((cx - math.sin(a) * o, cy + math.cos(a) * o)); q.append((cx + math.sin(a) * o, cy - math.cos(a) * o))
        dr.polygon(p + q[::-1], fill=c); dr.line((x, y, x + math.cos(a) * l, y + math.sin(a) * l), fill=(int(c[0] * .7), int(c[1] * .75), int(c[2] * .6), 255), width=3)
    for _ in range(430):
        R = 440 * math.sqrt(r.random()); t = r.random() * math.tau; x, y = 512 + R * math.cos(t), 512 + R * math.sin(t); v = r.uniform(.55, 1.15); c = (int(62 * v), int(92 * v), int(30 * v), 255); leaf(x, y, t + r.normal(0, .8), r.uniform(50, 88), r.uniform(12, 19), c)
    im.save(f'{OUT}/leaves.png'); im = Image.new('RGBA', (1024, 1024), (0, 0, 0, 0)); dr = ImageDraw.Draw(im)      # a conifer branch
    dr.line((512, 1010, 512, 60), fill=(70, 50, 32, 255), width=16)
    for side in (-1, 1):
        for k in range(30):
            y = 990 - k * 31; L = 400 * (1 - k / 33) * r.uniform(.8, 1.05); x2, y2 = 512 + side * L * .92, y - L * .42; dr.line((512, y, x2, y2), fill=(64, 48, 32, 255), width=6)
            for m in range(int(L / 7)):
                t = m / (L / 7); px, py = 512 + (x2 - 512) * t, y + (y2 - y) * t
                for s in (-1, 1): a = math.atan2(y2 - y, x2 - 512) + s * r.uniform(.5, 1.0); v = r.uniform(.6, 1.2); ln = r.uniform(26, 44) * (1 - t * .4); dr.line((px, py, px + math.cos(a) * ln, py + math.sin(a) * ln), fill=(int(34 * v), int(62 * v), int(32 * v), 255), width=5)
    im.save(f'{OUT}/needles.png'); n = 512; f = tfbm(n, 8, 6, 160); x = np.abs(np.sin((np.arange(n)[None] / n * 9 + tfbm(n, 4, 5, 161) * 1.6) * math.pi)); H = x * 1.2 + f; col = mix([.10, .075, .055], [.30, .235, .175], np.clip(x * .7 + f * .4 - .1, 0, 1)); ground('bark', col, H, 4, .12 + 0 * f); r = np.random.default_rng(170); im = Image.new('RGBA', (512, 512), (0, 0, 0, 0)); dr = ImageDraw.Draw(im)
    for _ in range(90):
        x = r.uniform(60, 452); h = r.uniform(200, 480); b = r.normal(0, 70); v = r.uniform(.6, 1.2); w = r.uniform(4, 8); pts = [(x + b * (t ** 2), 511 - h * t) for t in np.linspace(0, 1, 9)]; L = [(p[0] - w * (1 - i / 8.2), p[1]) for i, p in enumerate(pts)]; R = [(p[0] + w * (1 - i / 8.2), p[1]) for i, p in enumerate(pts)]; dr.polygon(L + R[::-1], fill=(int(72 * v), int(98 * v), int(36 * v), 255))
    im.save(f'{OUT}/grassblades.png')
if on('fx'):
    n = 512; Y, X = np.mgrid[0:n, 0:n]; x = (X - n / 2 + .5) / (n / 2); y = (Y - n / 2 + .5) / (n / 2); R = np.hypot(x, y); A = np.arctan2(y, x)
    save('glow', np.repeat((np.clip(1 - R, 0, 1) ** 2.6)[..., None], 4, -1)); f = tfbm(n, 4, 7, 200); f2 = tfbm(n, 6, 6, 201); body = smooth(1.0, .15, R + (f - .5) * .95); light = np.clip(.62 + (f2 - .5) * .9 - y * .18, 0, 1); save('smoke', np.stack([light, light, light, np.clip(body * (.5 + f * .8), 0, 1)], -1)); fl = smooth(1.0, .1, R + (f - .5) * 1.2); save('fire', np.stack([np.clip(fl * 1.7, 0, 1), np.clip(fl * 1.35 - .3, 0, 1), np.clip(fl * 1.3 - .72, 0, 1), fl], -1)); rays = np.clip(np.cos(A * 3) ** 40 + np.cos(A * 5 + 1) ** 60 + .8 * np.cos(A * 7 + 2.4) ** 50, 0, 1); save('flash', np.repeat(np.clip((rays * np.clip(1 - R, 0, 1) ** 1.6 + np.clip(1 - R * 2.2, 0, 1) ** 2 * 1.5), 0, 1)[..., None], 4, -1)); save('ring', np.repeat(np.clip(np.exp(-((R - .82) / .055) ** 2) + np.exp(-((R - .74) / .16) ** 2) * .28 * (R < .86), 0, 1)[..., None], 4, -1)); st = np.clip(np.exp(-np.abs(x) * 60) * np.exp(-np.abs(y) * 5) + np.exp(-np.abs(y) * 60) * np.exp(-np.abs(x) * 5), 0, 1) + np.exp(-R * R * 160); save('star', np.repeat(np.clip(st * smooth(1, .7, R), 0, 1)[..., None], 4, -1)); d1, d2, idn = tcell(n, 10, 210); scorch = smooth(1.0, .2, R + (f - .5) * .8); save('scorch', np.stack([f * .12, f * .10, f * .08, scorch * .9], -1))
    q = 2 / math.sqrt(3); hx = np.zeros((n, n)); s = 16
    U = X / n * s; V = Y / n * s * q; best = np.full((n, n), 9.0); sec = np.full((n, n), 9.0)
    for dv in range(-1, 2):
        row = np.floor(V) + dv; off = np.where(row.astype(int) % 2 == 0, 0, .5)
        for du in range(-1, 3): cx = np.floor(U - off) + du + off; d = np.hypot(U - cx, (V - row) / q); m = d < best; sec = np.where(m, best, np.minimum(sec, d)); best = np.where(m, d, best)
    save('hex', np.repeat(smooth(.12, .02, sec - best)[..., None], 4, -1)); m = 256; save('noise', np.stack([tfbm(m, 4, 6, 220), tfbm(m, 8, 5, 221), tfbm(m, 16, 4, 222), tnoise(m, 128, 223)], -1)); w = tfbm(1024, 5, 8, 230); w2 = tfbm(1024, 3, 8, 231); save('clouds', np.stack([smooth(.44, .72, w * .65 + w2 * .35)] * 3 + [w2], -1)); a = tfbm(n, 6, 6, 240); b = tfbm(n, 9, 5, 241); save('waves_n', normal(np.abs(a * 2 - 1) * -.8 + b, 5))
if on('town'):                                                             # bricks, roof tiles, planks and cobbles of the first age
    n = 1024; Y, X = np.mgrid[0:n, 0:n] / n; f = tfbm(n, 6, 6, 501); g = tfbm(n, 48, 3, 502); R = np.random.default_rng(77)
    def pick(ix, iy, nx, ny): return R.random((ny, nx))[iy % ny, ix % nx]
    def put(name, H, tone, ao, smo, k, wear=None): save(name + '_n', normal(H, k)); save(name + '_m', np.stack([np.clip(tone, 0, 1), np.clip(ao, 0, 1), np.zeros((n, n)) if wear is None else wear, np.clip(smo, 0, 1)], -1))
    ny, nx = 32, 12; v = Y * ny; row = np.floor(v).astype(int); u = X * nx + (row % 2) * .5; e = np.minimum(np.minimum(u % 1, 1 - u % 1) / nx, np.minimum(v % 1, 1 - v % 1) / ny); b = smooth(.0012, .0045, e); c = pick(np.floor(u).astype(int), row, nx, ny); put('brick', b * .8 + g * .15, lerp(np.full((n, n), .82), .45 + c * .38 + (g - .5) * .2, b), .45 + .55 * b, .18 + .16 * b + (f - .5) * .1, 5)
    ny, nx = 20, 16; v = Y * ny; row = np.floor(v).astype(int); u = X * nx + (row % 2) * .5; w = np.abs(np.sin(u * math.pi)) ** .6; lip = v % 1; c = pick(np.floor(u).astype(int), row, nx, ny); put('tiles', w * .55 + lip * .55, .50 + c * .30 + w * .12 + (f - .5) * .3 - smooth(.86, 1, lip) * .25, .35 + .65 * w * smooth(1.0, .84, lip), .30 + (g - .5) * .2, 7)
    nx = 14; u = X * nx; col = np.floor(u).astype(int); d = np.minimum(u % 1, 1 - u % 1); off = pick(col, col * 0, nx, 1); s = tfbm(n, 4, 4, 503); grain = np.sin((X * 90 + s * 5 + off * 40) * math.tau) * .5 + .5; b = smooth(.02, .07, d); put('planks', b * .7 + grain * .16, .50 + off * .28 + grain * .12 + (f - .5) * .22 - (1 - b) * .3, .4 + .6 * b, .28 + grain * .1, 4)
    a, b, i = tcell(n, 22, 504); k = smooth(.02, .20, b - a) * (1 - a * .45); put('cobble', k * .9 + g * .1, .38 + k * .30 + i * .24 * (k > .1) + (f - .5) * .25, .35 + .65 * k, .30 + k * .15, 6)
