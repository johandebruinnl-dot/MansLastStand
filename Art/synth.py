"""A small synthesizer in numpy: instruments, drums, rooms. Everything the game plays is made here."""
import os, subprocess, wave
import numpy as np
SR = 44100; OUT = r'D:/ClaudeCode/MansLastStand/Game/Assets/Game/Resources/Audio'; TAU = 2 * np.pi
def T(d): return np.arange(int(d * SR)) / SR
def hz(m): return 440.0 * 2 ** ((m - 69) / 12)
def noise(n, rng): return rng.standard_normal(n)
def shape(x, f):
    """Filter by a gain curve f(hz), no phase shift."""
    n = len(x); p = int(2 ** np.ceil(np.log2(n + 2048))); X = np.fft.rfft(x, p); return np.fft.irfft(X * f(np.fft.rfftfreq(p, 1 / SR)), p)[:n]
def lp(x, c, o=4): return shape(x, lambda f: 1 / np.sqrt(1 + (f / c) ** (2 * o)))
def hp(x, c, o=4): return shape(x, lambda f: 1 / np.sqrt(1 + (c / np.maximum(f, 1e-3)) ** (2 * o)))
def bp(x, a, b, o=3): return hp(lp(x, b, o), a, o)
def peak(x, c, w): return shape(x, lambda f: np.exp(-0.5 * (np.log2(np.maximum(f, 1) / c) / w) ** 2))
def env(n, a, r, hold=None, curve=2.0):
    """Rise over a seconds, stay, fall over the last r seconds."""
    e = np.ones(n); na = min(n, max(1, int(a * SR))); nr = min(n, max(1, int(r * SR))); e[:na] *= np.sin(np.linspace(0, np.pi / 2, na)) ** 1.5; e[-nr:] *= np.linspace(1, 0, nr) ** curve; return e
def dec(n, t): return np.exp(-np.arange(n) / SR / t)
def sweep(n, f0, f1, t):
    """Sine that glides from f0 to f1 with time constant t."""
    f = f1 + (f0 - f1) * dec(n, t); return np.sin(TAU * np.cumsum(f) / SR)
def sat(x, k=1.5): return np.tanh(x * k) / np.tanh(k)
def norm(x, p=0.9): return x * (p / max(1e-9, np.abs(x).max()))
def fade(x, a=0.002, r=0.02): x = x.copy(); na, nr = int(a * SR), int(r * SR); s = np.linspace(0, 1, na); e = np.linspace(1, 0, nr); x[:na] = (x[:na].T * s).T; x[-nr:] = (x[-nr:].T * e).T; return x
def room(sec, rng, bright=5000, dark=1.0, pre=0.012):
    """Stereo impulse of a large hall: high tones die first."""
    n = int(sec * 1.3 * SR); out = []
    for _ in range(2):
        x = np.zeros(n)
        for lo, hi, k in ((60, 250, 1.0), (250, 900, 0.92), (900, 2600, 0.70), (2600, bright, 0.42), (bright, 12000, 0.2)): x += bp(noise(n, rng), lo, hi, 4) * dec(n, sec * k / 6.9 * dark) * (1.0 if lo > 200 else 0.7)
        x *= np.minimum(1, np.arange(n) / (0.02 * SR)); p = int(pre * SR); x = np.concatenate([np.zeros(p), x[:n - p]])
        for _k in range(9): i = int(rng.uniform(0.008, 0.07) * SR); x[i] += rng.uniform(-1, 1) * 6
        out.append(x / np.sqrt((x ** 2).sum()))
    return np.array(out)
def conv(x, ir): n = len(x) + len(ir) - 1; p = int(2 ** np.ceil(np.log2(n))); return np.fft.irfft(np.fft.rfft(x, p) * np.fft.rfft(ir, p), p)[:n]
def save(name, x, rate=SR, q=5):
    x = np.asarray(x, dtype=np.float64); ch = 1 if x.ndim == 1 else 2; d = (np.clip(x if ch == 1 else x.T, -1, 1) * 32767).astype('<i2'); tmp = os.path.join(OUT, name + '.tmp.wav')
    with wave.open(tmp, 'wb') as w: w.setnchannels(ch); w.setsampwidth(2); w.setframerate(rate); w.writeframes(d.tobytes())
    subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-i', tmp, '-c:a', 'libvorbis', '-q:a', str(q), os.path.join(OUT, name + '.ogg')], check=True); os.remove(tmp)

# ---------------------------------------------------------------- instruments. Each returns (left, right)
NT = 4096
def table(f, amp):
    """One cycle with harmonics k of strength amp(k, hz), nothing above 15 kHz."""
    k = np.arange(1, max(2, int(15000 / f) + 1)); a = amp(k, k * f); rng = np.random.default_rng(int(f * 10)); ph = rng.uniform(0, TAU, len(k)); S = np.zeros(NT // 2 + 1, complex); m = k < NT // 2; S[k[m]] = a[m] * np.exp(1j * ph[m]); w = np.fft.irfft(S) * NT; return w / np.sqrt((w ** 2).mean() + 1e-12)
def read(w, ph): x = (ph % 1.0) * NT; i = x.astype(np.int64); fr = x - i; return w[i] * (1 - fr) + w[(i + 1) % NT] * fr
def ens(f, n, tabs, mix, voices, cents, vib, rng, vr=5.2):
    """Several players a little out of tune with each other, spread left to right."""
    t = np.arange(n) / SR; L = np.zeros(n); R = np.zeros(n)
    for v in range(voices):
        d = rng.uniform(-cents, cents) if voices > 1 else 0; depth = vib * np.minimum(1, t / 0.6); fr = f * 2 ** ((d + depth * np.sin(TAU * vr * rng.uniform(0.9, 1.1) * t + rng.uniform(0, TAU)) + 2 * np.sin(TAU * 0.31 * t + rng.uniform(0, TAU))) / 1200); ph = np.cumsum(fr) / SR + rng.uniform(); s = read(tabs[0], ph) * (1 - mix) + read(tabs[1], ph) * mix; p = 0.5 + 0.42 * ((v / max(1, voices - 1)) * 2 - 1) if voices > 1 else 0.5; L += s * np.cos(p * np.pi / 2); R += s * np.sin(p * np.pi / 2)
    return L / np.sqrt(voices), R / np.sqrt(voices)
def body(h, c, w, g): return 1 + g * np.exp(-0.5 * (np.log2(h / c) / w) ** 2)
def strings(f, d, v, rng, a=0.28, r=0.7):
    n = int((d + r) * SR); e = env(n, min(a, d * 0.6), r, curve=1.6); sw = np.clip(0.25 + 0.55 * v * e, 0, 1); k = lambda k, h: k ** -1.0 / (1 + (h / 5200) ** 3) * body(h, 480, .5, .8) * body(h, 2600, .5, .5); q = lambda k, h: k ** -1.7 / (1 + (h / 1500) ** 2); L, R = ens(f, n, (table(f, q), table(f, k)), sw, 6, 9, 9, rng); return L * e * v, R * e * v
def spicc(f, d, v, rng):
    n = int(0.42 * SR); e = dec(n, 0.10) * np.minimum(1, np.arange(n) / (0.006 * SR)); k = lambda k, h: k ** -0.95 / (1 + (h / 6000) ** 3) * body(h, 700, .5, .7); q = lambda k, h: k ** -1.8; L, R = ens(f, n, (table(f, q), table(f, k)), np.clip(e * 1.2 * v, 0, 1), 4, 8, 0, rng); b = bp(noise(n, rng), 1500, 6000) * dec(n, 0.012) * 0.25; return fade((L * e + b) * v), fade((R * e + b) * v)
def brass(f, d, v, rng, a=0.07, r=0.28):
    n = int((d + r) * SR); e = env(n, a, r, curve=1.8) * (0.82 + 0.18 * np.minimum(1, np.arange(n) / SR / max(0.2, d * 0.7))); br = np.clip(v * e * 1.05 + 0.25 * dec(n, 0.06) * v, 0, 1); k = lambda k, h: k ** -0.55 / (1 + (h / 2700) ** 2.4) * body(h, 1200, .6, .9); q = lambda k, h: k ** -1.6 / (1 + (h / 900) ** 2); L, R = ens(f, n, (table(f, q), table(f, k)), br, 4, 6, 6, rng, 4.8); return L * e * v, R * e * v
def horn(f, d, v, rng): n = int((d + 0.35) * SR); e = env(n, 0.10, 0.35, curve=1.6); k = lambda k, h: k ** -0.9 / (1 + (h / 1500) ** 2.2) * body(h, 520, .6, .9); q = lambda k, h: k ** -2.0 / (1 + (h / 700) ** 2); L, R = ens(f, n, (table(f, q), table(f, k)), np.clip(v * e, 0, 1), 3, 4, 7, rng, 5.0); return L * e * v, R * e * v
def choir(f, d, v, rng, a=0.5, r=1.1, vowel='a'):
    n = int((d + r) * SR); e = env(n, min(a, d * 0.6), r, curve=1.5); F = ((700, .16, 1), (1120, .14, .55), (2700, .12, .22), (3400, .12, .12)) if vowel == 'a' else ((380, .2, 1), (820, .16, .35), (2500, .12, .08)); k = lambda k, h: k ** -0.7 * (0.03 + sum(g * np.exp(-0.5 * (np.log2(h / c) / (w * 1.6)) ** 2) for c, w, g in F)); w = table(f, k); L, R = ens(f, n, (w, w), 0, 8, 14, 22, rng, 5.4); br = peak(noise(n, rng), 1800, 0.8) * 0.05; return (L + br) * e * v, (R + br) * e * v
def flute(f, d, v, rng): n = int((d + 0.18) * SR); e = env(n, 0.07, 0.18); w = table(f, lambda k, h: np.where(k == 1, 1, np.where(k == 2, .28, np.where(k == 3, .12, .03 * k ** -1.0)))); L, R = ens(f, n, (w, w), 0, 1, 0, 16, rng, 5.1); br = peak(noise(n, rng), f * 2, 0.5) * 0.10 + hp(noise(n, rng), 3000) * 0.012; x = (L * 1.41 + br) * e * v; return x * .7, x * .7
def _partials(f, d, rng, B, K, amp, tau):
    n = int(d * SR); t = np.arange(n) / SR; x = np.zeros(n)
    for k in range(1, K + 1):
        h = f * k * np.sqrt(1 + B * k * k)
        if h > 14000: break
        x += amp(k) * np.sin(TAU * h * t + rng.uniform(0, 1)) * np.exp(-t / tau(k, h))
    return x
def piano(f, d, v, rng):
    L_ = min(6.0, d + 2.2); c = 0.55 + 0.9 * (1 - v); s = 3.6 * (220 / f) ** 0.45; a = lambda k: k ** -(0.9 + c) * (1 - 0.35 * np.cos(np.pi * k / 7)); ta = lambda k, h: s / (1 + 0.35 * k) ; x = _partials(f * 0.9997, L_, rng, 0.0003, 18, a, ta); y = _partials(f * 1.0004, L_, rng, 0.0003, 18, a, ta); n = len(x); m = np.minimum(1, np.arange(n) / (0.003 * SR)); kn = lp(noise(n, rng), 900) * dec(n, 0.02) * 0.25 * v; off = int(d * SR); e = np.ones(n); e[off:] = np.exp(-np.arange(n - off) / SR / 0.5); g = 0.75 * v * m * e; return fade((x * .8 + y * .5 + kn) * g, r=.1), fade((x * .5 + y * .8 + kn) * g, r=.1)
def harp(f, d, v, rng): x = _partials(f, min(3.0, 0.9 + 260 / f), rng, 0.00008, 14, lambda k: k ** -1.35 * abs(np.sin(np.pi * k * 0.23)) * 1.6, lambda k, h: 0.75 * (260 / f) ** 0.4 / (1 + 0.25 * k)); n = len(x); x = (x + bp(noise(n, rng), 800, 4000) * dec(n, 0.006) * 0.3) * np.minimum(1, np.arange(n) / 60) * v; x = fade(x, r=.05); return x * .7, x * .7
def bell(f, d, v, rng): n = int(3.2 * SR); t = np.arange(n) / SR; x = np.sin(TAU * f * t + 2.2 * v * np.exp(-t / 0.25) * np.sin(TAU * f * 3.51 * t)) * np.exp(-t / 0.9) + 0.35 * np.sin(TAU * f * 2.004 * t) * np.exp(-t / 0.6) + 0.12 * np.sin(TAU * f * 5.4 * t) * np.exp(-t / 0.15); x = fade(x * v * 0.8, r=.2); y = np.roll(x, 37); return x * .75, y * .75
def bass(f, d, v, rng): n = int((d + 0.12) * SR); e = env(n, 0.012, 0.12); w = table(f, lambda k, h: k ** -1.5 / (1 + (h / 700) ** 3)); w2 = table(f, lambda k, h: k ** -0.9 / (1 + (h / 1600) ** 3)); L, R = ens(f, n, (w, w2), np.clip(0.5 * dec(n, 0.18) * v, 0, 1), 2, 3, 0, rng); return L * e * v, R * e * v
def sub(f, d, v, rng): n = int((d + 0.8) * SR); e = env(n, min(0.8, d * .4), 0.8); t = np.arange(n) / SR; x = (np.sin(TAU * f * t) + 0.25 * np.sin(TAU * 2 * f * t + 1) + .08 * np.sin(TAU * 3 * f * t)) * e * v; return x * .7, x * .7
def arp(f, d, v, rng): n = int(0.55 * SR); e = dec(n, 0.13) * np.minimum(1, np.arange(n) / 80); w = table(f, lambda k, h: k ** -2.0); w2 = table(f, lambda k, h: k ** -1.0 / (1 + (h / 3500) ** 3)); L, R = ens(f, n, (w, w2), np.clip(dec(n, 0.06) * v, 0, 1), 2, 6, 0, rng); return fade(L * e * v), fade(R * e * v)
def pad(f, d, v, rng): n = int((d + 1.8) * SR); e = env(n, min(1.6, d * .5), 1.8, curve=1.4); t = np.arange(n) / SR; k = lambda k, h: k ** -1.05 / (1 + (h / 2600) ** 2); q = lambda k, h: k ** -2.1; L, R = ens(f, n, (table(f, q), table(f, k)), np.clip(0.22 + 0.2 * np.sin(TAU * t / 7.3 + f), 0, 1), 5, 11, 3, rng); return L * e * v, R * e * v

# ---------------------------------------------------------------- drums
def taiko(v, rng, f=62): n = int(1.3 * SR); x = sweep(n, f * 2.3, f, 0.030) * dec(n, 0.30) + 0.5 * sweep(n, f * 3.6, f * 1.6, 0.02) * dec(n, 0.13) + bp(noise(n, rng), 90, 1300) * dec(n, 0.035) * 0.9 + bp(noise(n, rng), 1800, 6000) * dec(n, 0.008) * 0.35; return fade(sat(x * 1.1, 1.4) * v)
def boomd(v, rng): n = int(2.8 * SR); x = sweep(n, 95, 33, 0.09) * dec(n, 0.85) + lp(noise(n, rng), 220) * dec(n, 0.30) * 0.8; return fade(sat(x, 1.6) * v, r=.3)
def snare(v, rng): n = int(0.4 * SR); x = sweep(n, 260, 185, 0.02) * dec(n, 0.07) * .7 + bp(noise(n, rng), 1100, 9000, 2) * dec(n, 0.085) * .55; return fade(sat(x, 1.3) * v)
def hat(v, rng): n = int(0.09 * SR); return fade(hp(noise(n, rng), 7000) * dec(n, 0.018) * v * .5)
def shaker(v, rng): n = int(0.12 * SR); return fade(bp(noise(n, rng), 4500, 11000) * np.sin(np.linspace(0, np.pi, n)) ** 2 * v * .4)
def block(v, rng): n = int(0.16 * SR); t = np.arange(n) / SR; return fade((np.sin(TAU * 820 * t) + .5 * np.sin(TAU * 1330 * t)) * dec(n, 0.022) * v * .5)
def metal(v, rng): n = int(1.2 * SR); t = np.arange(n) / SR; x = sum(np.sin(TAU * q * t + rng.uniform(0, 6)) * np.exp(-t / d) for q, d in ((317, .4), (563, .3), (911, .24), (1487, .16), (2310, .1), (3719, .07))); return fade((x * .22 + bp(noise(n, rng), 900, 7000) * dec(n, .02) * .5) * v)
def swell(d, v, rng): n = int(d * SR); e = (np.arange(n) / n) ** 3; x = hp(noise(n, rng), 3500, 2) * e * .5 + bp(noise(n, rng), 700, 3500) * e ** 1.6 * .3; return fade(x * v, r=.03)
def crash(v, rng): n = int(3.0 * SR); x = hp(noise(n, rng), 3000, 2) * dec(n, .55) * .5 + bp(noise(n, rng), 5000, 12000) * dec(n, 1.0) * .25; return fade(x * v, r=.3)
