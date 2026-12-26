"""Sound effects, built in layers. Usage: make_sfx.py [name ...]"""
import sys
from concurrent.futures import ProcessPoolExecutor
from synth import *
def crackle(n, rate, rng, lo=900, hi=7000, t=0.5): x = np.zeros(n); k = int(rate * n / SR); i = (rng.random(k) ** 1.7 * n).astype(int); x[np.minimum(i, n - 1)] = rng.uniform(-1, 1, k) * rng.random(k) ** 2; return bp(x, lo, hi, 2) * 9 * dec(n, t)
def tail(x, sec, wet, rng, bright=4000): ir = room(sec, rng, bright)[0]; y = conv(x, ir); z = np.zeros(len(y)); z[:len(x)] = x; return z + y * wet
def blast(d, size, rng):
    """size 0 small .. 1 huge"""
    n = int(d * SR); f = 75 - 38 * size; x = sweep(n, f * 3.2, f, 0.05 + 0.08 * size) * dec(n, 0.18 + 0.5 * size) * 1.2; b = ((40, 160, 1.3, .30 + .8 * size), (160, 500, 1.0, .20 + .45 * size), (500, 1600, .75, .10 + .24 * size), (1600, 5000, .5, .05 + .10 * size), (5000, 13000, .35, .02 + .04 * size)); x += sum(bp(noise(n, rng), lo, hi) * g * dec(n, t) for lo, hi, g, t in b); wob = 1 + .5 * lp(noise(n, rng), 9) * 25 * np.minimum(1, np.arange(n) / SR / .3); x *= np.clip(wob, .4, 1.7); x += crackle(n, 90 + 160 * size, rng, t=.25 + .5 * size) * .6; x[:int(.004 * SR)] += noise(int(.004 * SR), rng) * 1.6; return sat(x * .9, 2.2)
def s_boom_small(r): return tail(blast(.9, .12, r), .7, .16, r)
def s_boom(r): return tail(blast(1.9, .5, r), 1.3, .22, r)
def s_boom_big(r): return tail(blast(3.6, 1, r), 2.6, .32, r)
def s_gun(r):
    x = np.zeros(int(.42 * SR))
    for i in range(3): n = int(.13 * SR); y = bp(noise(n, r), 300, 6000, 2) * dec(n, .014) + sweep(n, 420, 110, .012) * dec(n, .03) * 1.1 + hp(noise(n, r), 5000) * dec(n, .004) * .6; o = int((.005 + i * .082) * SR); x[o:o + n] += y * r.uniform(.8, 1)
    return tail(sat(x, 2), .5, .14, r)
def s_cannon(r): n = int(.9 * SR); x = sweep(n, 210, 48, .035) * dec(n, .16) * 1.4 + bp(noise(n, r), 120, 1200) * dec(n, .07) * 1.2 + bp(noise(n, r), 1200, 8000) * dec(n, .018) * .9; x[:90] += noise(90, r) * 1.5; return tail(sat(x, 2.4), 1.0, .2, r)
def s_rocket(r): n = int(1.3 * SR); t = T(1.3); e = np.minimum(1, t / .03) * np.exp(-t / .42); x = bp(noise(n, r), 250, 2600, 2) * e + hp(noise(n, r), 3000, 2) * e * .4 * np.exp(-t / .2) + sweep(n, 160, 70, .2) * dec(n, .25) * .5; fl = 1 + .5 * np.sin(TAU * 31 * t + 3 * np.sin(TAU * 7 * t)); return tail(sat(x * fl, 1.6), .8, .15, r)
def s_laser(r): n = int(.5 * SR); t = T(.5); f = 420 + 1500 * np.exp(-t / .055); p = TAU * np.cumsum(f) / SR; x = np.sin(p + 1.6 * np.sin(p * 2.01) * np.exp(-t / .07)) * np.exp(-t / .10) + .5 * np.sin(p * .5) * np.exp(-t / .16); x += hp(noise(n, r), 4000) * np.exp(-t / .03) * .25; return tail(sat(x, 1.4), .7, .18, r)
def s_lance(r): n = int(1.7 * SR); t = T(1.7); e = np.minimum(1, t / .05) * np.where(t < .7, 1, np.exp(-(t - .7) / .22)); f = 92 * (1 + .012 * np.sin(TAU * 23 * t)); p = TAU * np.cumsum(f) / SR; x = sum(np.sin(p * k + k) / k ** .7 for k in (1, 2, 3, 5, 7, 11)) * .4 * e; x += peak(noise(n, r), 2400, .5) * e * .8 * (1 + .6 * np.sin(TAU * 47 * t)) + sweep(n, 1800, 300, .05) * dec(n, .09) * .8; return tail(sat(x, 1.9), 1.5, .3, r)
def s_plasma(r): n = int(.7 * SR); t = T(.7); f = 150 + 380 * np.exp(-t / .09); p = TAU * np.cumsum(f) / SR; x = np.sin(p + 3 * np.exp(-t / .12) * np.sin(p * 1.41)) * np.exp(-t / .16) + bp(noise(n, r), 400, 2400) * np.exp(-t / .07) * .6; return tail(sat(x, 1.8), .8, .2, r)
def s_rail(r): n = int(.9 * SR); t = T(.9); x = sweep(n, 3200, 120, .02) * dec(n, .06) * 1.0 + bp(noise(n, r), 1500, 11000, 2) * dec(n, .02) + sweep(n, 140, 42, .04) * dec(n, .2) * 1.1; x += sum(np.sin(TAU * q * t) * np.exp(-t / .12) for q in (1730, 2590, 3890)) * .10; return tail(sat(x, 2), 1.1, .24, r)
def s_warp(r): n = int(2.2 * SR); t = T(2.2); u = np.clip(t / .9, 0, 1); f = 60 * 2 ** (4.2 * u ** 2.2); p = TAU * np.cumsum(f) / SR; e = np.where(t < .9, u ** 1.6, np.exp(-(t - .9) / .3)); x = (np.sin(p) + .5 * np.sin(p * 1.5) + .3 * np.sin(p * 2.02)) * e * .6 + bp(noise(n, r), 300, 5000, 2) * e * .5; b = int(.9 * SR); m = n - b; x[b:] += sweep(m, 190, 36, .07) * dec(m, .4) * 1.2 + bp(noise(m, r), 80, 1500) * dec(m, .12) * .8; return tail(sat(x, 1.6), 2.0, .35, r)
def s_launch(r): n = int(5.5 * SR); t = T(5.5); e = np.minimum(1, t / .5) * np.where(t < 2.4, 1, np.exp(-(t - 2.4) / 1.1)); x = lp(noise(n, r), 130) * 3.2 * e + bp(noise(n, r), 130, 900) * 1.1 * e + bp(noise(n, r), 900, 5000) * .45 * e * np.exp(-t / 2.4); x *= 1 + .45 * lp(noise(n, r), 26) * 14; x += crackle(n, 420, r, 500, 5000, 2.4) * .5; return tail(sat(x, 1.5), 2.2, .2, r)
def s_crush(r): n = int(1.3 * SR); x = np.zeros(n); [x.__setitem__(slice(o, o + m), x[o:o + m] + (metal(r.uniform(.4, 1), r)[:m] * 1.3 + bp(noise(m, r), 200, 3500) * dec(m, .05))) for o, m in ((int(q * SR), int(.32 * SR)) for q in (0, .07, .16, .29, .45, .62, .8))]; x += lp(noise(n, r), 180) * dec(n, .3) * 1.6; return tail(sat(x, 1.8), .8, .15, r)
# ---- interface: short, soft, in tune with the music (D minor)
def tone(ms, d, dt, gap=0.0, v=.8, fm=1.2, dur=None, r=None):
    n = int((gap * (len(ms) - 1) + d) * SR); x = np.zeros(n)
    for i, m in enumerate(ms): o = int(i * gap * SR); q = n - o; t = np.arange(q) / SR; f = hz(m); x[o:] += (np.sin(TAU * f * t + fm * np.exp(-t / .05) * np.sin(TAU * f * 2 * t)) + .25 * np.sin(TAU * f * 3 * t) * np.exp(-t / .06)) * np.exp(-t / dt) * np.minimum(1, t / .002) * v
    return x
def click(n, r, lo, hi, t): return bp(noise(n, r), lo, hi) * dec(n, t)
def s_ui_hover(r): n = int(.05 * SR); return tone([86], .05, .008, fm=.3) * .6 + click(n, r, 3000, 9000, .003) * .2
def s_ui_click(r): n = int(.12 * SR); return tone([74], .12, .018, fm=.8) + click(n, r, 1200, 7000, .005) * .9 + sweep(n, 260, 120, .01) * dec(n, .02) * .7
def s_ui_select(r): return tone([81, 86], .16, .035, .035, fm=.5)
def s_ui_order(r): n = int(.215 * SR); return tone([74, 69], .17, .03, .045, fm=1.0) + click(n, r, 1000, 5000, .006) * .4
def s_ui_attack(r): n = int(.23 * SR); return sat(tone([62, 65], .18, .04, .05, fm=2.5) + click(n, r, 800, 5000, .01) * .7, 1.6)
def s_ui_back(r): return tone([74, 67], .15, .03, .04, fm=.6)
def s_ui_deny(r): n = int(.30 * SR); t = T(.3); x = (np.sign(np.sin(TAU * 116 * t)) * .35 + np.sin(TAU * 116 * t)) * np.exp(-t / .1) * (np.sin(TAU * 8 * t) > -.4); return lp(x, 1400)
def s_ui_place(r): n = int(.6 * SR); return sat(sweep(n, 180, 58, .03) * dec(n, .12) * 1.2 + bp(noise(n, r), 200, 2500) * dec(n, .05) * .7, 1.5) + metal(.5, r)[:n]
def s_ui_open(r): n = int(.35 * SR); t = T(.35); return bp(noise(n, r), 900, 6000, 2) * np.sin(np.pi * np.clip(t / .22, 0, 1)) ** 2 * .35 + tone([69, 76], .29, .06, .06, fm=.5) * .7
def s_ui_coin(r): return tone([88, 93], .5, .13, .07, fm=2.0)
def s_ui_treaty(r): return tail(tone([62, 69, 74, 78], 1.2, .4, .10, fm=.8), 1.4, .4, r)
def s_ui_research(r): return tail(tone([74, 81, 86], .7, .15, .06, fm=1.2), 1.0, .35, r)
def s_ui_built(r): x = tone([62, 69], .8, .2, .09, fm=1.0); x[:int(.5 * SR)] += metal(.45, r)[:int(.5 * SR)]; return tail(x, 1.0, .25, r)
def s_ui_ready(r): return tail(tone([69, 74, 69], .5, .10, .085, fm=1.4), .8, .2, r)
def chordpad(ms, d, r, f=strings, v=.7, gap=0): n = int((d + 1.6) * SR); x = np.zeros(n); [x.__setitem__(slice(int(i * gap * SR), int(i * gap * SR) + len(a)), x[int(i * gap * SR):int(i * gap * SR) + len(a)] + a) for i, a in ((i, sum(f(hz(m), d - i * gap, v, r))) for i, m in enumerate(ms))]; return x
def s_ui_tech(r): x = chordpad([62, 69, 74, 78], 1.3, r, v=.35, gap=.05); y = tone([74, 78, 81, 86], 1.4, .4, .09, fm=1.4); x[:len(y)] += y * 1.6; return tail(x, 1.8, .4, r)
def s_ui_goal(r): x = chordpad([62, 66, 69, 74], .9, r, horn, .6, .10); return tail(x, 1.6, .4, r)
def s_ui_era(r): x = chordpad([50, 57, 62, 66, 69, 74], 2.6, r, brass, .6, .12); b = boomd(1.6, r); x[:len(b)] += b[:len(x)] * 1.4; c = crash(.8, r); x[:len(c)] += c[:len(x)]; return tail(x, 2.6, .45, r)
def s_ui_victory(r): x = np.zeros(int(6.5 * SR)); [x.__setitem__(slice(int(o * SR), int(o * SR) + len(a)), x[int(o * SR):int(o * SR) + len(a)] + a) for o, a in [(o, sum(brass(hz(m), d, .7, r))) for o, d, ms in ((0, .3, (62, 57)), (.32, .3, (62, 57)), (.64, .7, (69, 62, 57)), (1.4, .3, (67, 62)), (1.72, .3, (69, 62)), (2.04, 2.6, (74, 69, 66, 62, 50))) for m in ms] + [(0, taiko(1.5, r)), (.64, taiko(1.5, r)), (2.04, boomd(2, r)), (2.04, crash(1, r))]]; return tail(x, 2.6, .45, r)
def s_ui_defeat(r): x = np.zeros(int(7 * SR)); [x.__setitem__(slice(int(o * SR), int(o * SR) + len(a)), x[int(o * SR):int(o * SR) + len(a)] + a) for o, a in [(o, sum(horn(hz(m), d, .7, r))) for o, d, ms in ((0, .9, (65, 57)), (1, .9, (64, 55)), (2, .9, (62, 53)), (3, 2.4, (61, 57, 52, 45))) for m in ms] + [(3, boomd(1.8, r))]]; return tail(x, 3, .5, r)
def s_ui_discovery(r): return tail(tone([69, 76, 81, 83, 88], 2.0, .6, .13, fm=1.8, v=.6), 2.8, .7, r)
def s_ui_contact(r): x = chordpad([50, 57, 63, 68], 2.2, r, choir, .6, .22); y = tone([75, 80, 74], 1.6, .5, .24, fm=3, v=.5); x[:len(y)] += y; return tail(x, 3, .6, r)
def s_ui_alarm(r):
    n = int(1.15 * SR); t = T(1.15); x = np.zeros(n)
    for o in (0, .38, .76): m = (t >= o) & (t < o + .27); q = t[m] - o; f = 587 + 293 * (q < .13); x[m] += (np.sin(TAU * f * q) + .4 * np.sin(TAU * f * 2 * q) + .3 * np.sin(TAU * f * 3 * q)) * np.minimum(1, q / .005) * np.minimum(1, (.27 - q) / .03)
    return tail(x * .7, .9, .25, r)
def s_ui_signal(r): n = int(5 * SR); t = T(5); e = np.minimum(1, t / .9) * np.exp(-np.maximum(0, t - 2.4) / 1.0); f = 38 * (1 + .03 * np.sin(TAU * .7 * t)); p = TAU * np.cumsum(f) / SR; x = sum(np.sin(p * k + k * k) * k ** -.45 for k in range(1, 26)) * .16 * e; x = x * (1 + .5 * np.sin(TAU * 5.3 * t)); g = tone([51, 57, 63], 4, 1.2, .5, fm=6, v=.4); x[:len(g)] += g[:n]; b = boomd(2, r); x[:len(b)] += b; return tail(sat(x, 1.5), 3.4, .55, r, 3000)
# ---- places
def s_ui_sign(r): x = chordpad([50, 57, 64], 2.0, r, choir, .5, .30); y = tone([81, 78, 76, 69], 2.0, .8, .30, fm=2.6, v=.55); x[:len(y)] += y; return tail(x, 3.4, .75, r)
def s_ui_door(r): # stones that turn, a breath, and water that stands up
    n = int(5.2 * SR); t = T(5.2); u = np.clip(t / 2.9, 0, 1); f = 34 * 2 ** (2.6 * u ** 2); p = TAU * np.cumsum(f) / SR; e = np.where(t < 2.9, u ** 1.4, np.exp(-(t - 2.9) / .35)); x = np.sin(p + 1.4 * np.sin(p * .5)) * e * .8 + lp(noise(n, r), 170) * 2.2 * np.minimum(1, t / .4) * np.exp(-np.maximum(0, t - 2.6) / .4)
    for k in range(7): o = int((.25 + .36 * k) * SR); q = metal(.6, r)[:int(.6 * SR)] * (.35 + .05 * k); x[o:o + len(q)] += q[:n - o]
    w = np.where(t > 2.85, np.exp(-(t - 2.85) / .75), 0) * np.minimum(1, np.maximum(0, t - 2.85) / .02); x += (bp(noise(n, r), 300, 5200, 2) * 1.3 + lp(noise(n, r), 260) * 2.6) * w; c = chordpad([50, 57, 62, 66, 69], 2.0, r, choir, .75); o = int(2.9 * SR); x[o:o + len(c)] += c[:n - o] * 1.2; return tail(x, 3.2, .45, r)
def s_ui_step(r): n = int(1.5 * SR); t = T(1.5); e = np.sin(np.pi * np.clip(t / .9, 0, 1)) ** 2; x = bp(noise(n, r), 350, 3200, 2) * e * .6 + lp(noise(n, r), 300) * e * 1.4 + np.sin(TAU * np.cumsum(180 + 420 * np.clip(t / .8, 0, 1)) / SR) * e * .22; return tail(x, 1.8, .5, r)
def s_ui_strike(r): x = chordpad([38, 45, 46, 53], 3.0, r, brass, .8, .10); b = boomd(1.5, r); x[:len(b)] += b[:len(x)] * 1.5; y = chordpad([74, 75], 2.6, r, choir, .5, .2); x[:len(y)] += y[:len(x)]; return tail(sat(x, 1.3), 3.0, .5, r)
def s_ui_bloom(r): x = tone([62, 66, 69, 73, 74, 78, 81, 85, 86], 3.0, .9, .16, fm=.9, v=.55); y = chordpad([50, 57, 62, 66], 2.4, r, strings, .4, .2); m = min(len(x), len(y)); x[:m] += y[:m]; return tail(x, 2.6, .55, r)
def s_amb_earth(r):
    n = int(40 * SR); o = []; m = lambda per: np.fft.irfft(np.fft.rfft(noise(n, r)) * (np.fft.rfftfreq(n, 1 / SR) < 1 / per) , n)
    for c in range(2): w = np.fft.irfft(np.fft.rfft(noise(n, r)) * (lambda f: np.exp(-0.5 * (np.log2(np.maximum(f, 1) / 330) / 1.1) ** 2))(np.fft.rfftfreq(n, 1 / SR)), n); g = m(3); g = .55 + .35 * g / np.abs(g).max(); lv = np.fft.irfft(np.fft.rfft(noise(n, r)) * (lambda f: np.exp(-0.5 * (np.log2(np.maximum(f, 1) / 4200) / .7) ** 2))(np.fft.rfftfreq(n, 1 / SR)), n); o.append(w / w.std() * .10 * g + lv / lv.std() * .012 * g ** 2)
    x = np.array(o)
    for _ in range(26):
        s = r.uniform(0, 37); f0 = r.uniform(2300, 4300); k = r.integers(2, 6); pan = r.uniform(.15, .85); lvl = r.uniform(.008, .035)
        for i in range(k): d = r.uniform(.05, .13); q = T(d); f = f0 * (1 + r.uniform(-.12, .2) * np.sin(np.pi * q / d) + .03 * np.sin(TAU * 38 * q)); y = np.sin(TAU * np.cumsum(f) / SR) * np.sin(np.pi * q / d) ** 1.5 * lvl; a = int((s + i * r.uniform(.13, .19)) * SR); x[0, a:a + len(y)] += y * np.cos(pan * np.pi / 2); x[1, a:a + len(y)] += y * np.sin(pan * np.pi / 2)
    return x * 1.4
def s_amb_space(r):
    n = int(40 * SR); F = np.fft.rfftfreq(n, 1 / SR); t = np.arange(n) / SR; o = []
    for c in range(2): w = np.fft.irfft(np.fft.rfft(noise(n, r)) * np.exp(-0.5 * (np.log2(np.maximum(F, 1) / 90) / .8) ** 2), n); a = np.fft.irfft(np.fft.rfft(noise(n, r)) * np.exp(-0.5 * (np.log2(np.maximum(F, 1) / 1500) / .5) ** 2), n); o.append(w / w.std() * .10 + a / a.std() * .006 * (1 + .8 * np.sin(TAU * t / 10 + c * 2)) + .05 * np.sin(TAU * 36.7 * round(36.7 * 40) / 40 / 36.7 * t) + .02 * np.sin(TAU * round(73.6 * 40) / 40 * t) * (1 + np.sin(TAU * t / 8)))
    return np.array(o) * 1.3
ALL = [k[2:] for k in dict(globals()) if k.startswith('s_')]
LEVEL = dict(gun=.7, laser=.7, ui_hover=.5, ui_click=.55, ui_select=.5, ui_order=.55, ui_back=.5, ui_deny=.6, ui_open=.5, ui_alarm=.75)
def one(k):
    r = np.random.default_rng(sum(map(ord, k)) * 7919); x = globals()['s_' + k](r)
    if not k.startswith('amb'): x = fade(norm(x - x.mean(), LEVEL.get(k, .9)), .0008, min(.25, len(x) / SR * .3))
    save(k, x, q=4); m = x if x.ndim == 1 else x.mean(0); X = np.abs(np.fft.rfft(m)) ** 2; f = np.fft.rfftfreq(len(m), 1 / SR); return f'{k:14} {x.shape[-1] / SR:5.2f} s  peak {np.abs(x).max():.2f}  rms {np.sqrt((x ** 2).mean()):.3f}  centre {(X * f).sum() / X.sum():6.0f} Hz' + ('  BAD' if not np.isfinite(x).all() else '')
if __name__ == '__main__':
    with ProcessPoolExecutor(6) as p: print('\n'.join(p.map(one, sys.argv[1:] or ALL)))
