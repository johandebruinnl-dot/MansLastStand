"""The music of Man's Last Stand, written as notes and played by synth.py. Usage: make_music.py [name ...]
One melody runs through everything: the Stand theme, in D minor. It is alone and slow in the menu, a hint on Earth,
stretched out between the stars, in the brass in battle, and complete when the armada comes."""
import re, sys
from concurrent.futures import ProcessPoolExecutor
from synth import *
N = dict(C=0, D=2, E=4, F=5, G=7, A=9, B=11)
def mid(s): m = re.match(r'([A-G])([#b]?)(-?\d)', s); return 12 * (int(m[3]) + 1) + N[m[1]] + (m[2] == '#') - (m[2] == 'b')
def line(s):
    """'D4:1.5 A4:.5 -:1' to a list of (start, midi or None, length)"""
    o, t = [], 0.0
    for w in s.split():
        if w == '|': continue
        n, d = w.split(':'); d = float(d); o.append((t, None if n == '-' else [mid(x) for x in n.split('+')], d)); t += d
    return o, t
CH = {'F#m': 'F# A C#', 'Bm': 'B D F#', 'Em': 'E G B'} | dict(Dm='D F A', Bb='Bb D F', F='F A C', C='C E G', Gm='G Bb D', A='A C# E', Am='A C E', D='D F# A', G='G B D', Dsus='D G A', Asus='A D E', Em7b5='E G Bb D', BbM7='Bb D F A', Eb='Eb G Bb', FM7='F A C E', Am7='A C E G', Dm9='D F A C E', Cadd='C D E G', Gm9='G Bb D F A')
def chord(n, lo):
    """the chord's notes packed upward from midi note lo"""
    o = []; p = lo
    for x in CH[n].split():
        m = mid(x + '0')
        while m < p: m += 12
        o.append(m); p = m
    return o
def root(n, lo): m = mid(CH[n].split()[0] + '0'); return m + 12 * int(np.ceil((lo - m) / 12))
class Song:
    def __init__(s, name, bpm, beats, seed, hall=2.8, bright=5500):
        s.name, s.b, s.n = name, 60 / bpm, int(beats * 60 / bpm * SR); s.dry = np.zeros((2, s.n)); s.wet = np.zeros((2, s.n)); s.rng = np.random.default_rng(seed); s.hall, s.bright = hall, bright
    def put(s, x, beat, g=1.0, send=0.3, pan=0.0, hum=0.008):
        """adds sound at a beat; what runs past the end comes back at the start, so the loop has no seam"""
        L, R = x if isinstance(x, tuple) else (x, x); i = (int(beat * s.b * SR) + int(s.rng.normal(0, hum) * SR)) % s.n; n = len(L); gl, gr = g * min(1, 1 - pan), g * min(1, 1 + pan); k = 0
        while k < n: m = min(n - k, s.n - i); a = np.array([L[k:k + m] * gl, R[k:k + m] * gr]); s.dry[:, i:i + m] += a; s.wet[:, i:i + m] += a * send; k += m; i = 0
    def play(s, f, notes, at=0, v=.7, g=1.0, send=.3, pan=0.0, tr=0, legato=1.0, hum=.008, swell=0.0, **k):
        """notes: a text line, or a list from line()"""
        o, T_ = line(notes) if isinstance(notes, str) else (notes, 0)
        for t, ms, d in o:
            if ms is None: continue
            vv = np.clip(v * (1 + swell * (t / max(1, T_) - .5)) * s.rng.uniform(.93, 1.05), .05, 1.2)
            for m in ms: s.put(f(hz(m + tr), d * s.b * legato, vv, s.rng, **k), at + t, g, send, pan, hum)
    def chords(s, f, prog, at=0, lo=50, each=4, v=.6, g=.5, send=.45, extra=None, **k):
        for i, c in enumerate(prog.split()):
            for m in chord(c, lo) + ([chord(c, lo)[extra] + 12] if extra is not None else []): s.put(f(hz(m), each * s.b * .98, v * s.rng.uniform(.92, 1.05), s.rng, **k), at + i * each, g, send, s.rng.uniform(-.15, .15), .012)
    def roots(s, f, prog, at=0, lo=33, each=4, v=.8, g=.7, send=.12, pat=((0, 1.0),), **k):
        for i, c in enumerate(prog.split()):
            for j, (t, d) in enumerate(pat): s.put(f(hz(root(c, lo)), d * each * s.b * .96, v, s.rng, **k), at + (i + t) * each, g, send, 0, .005)
    def figure(s, f, prog, pat, step, at=0, lo=62, each=4, v=.6, g=.4, send=.35, pan=.25, acc=4, echo=0):
        """broken chords: pat are places in the chord, 3 is the first note an octave up"""
        for i, c in enumerate(prog.split()):
            q = chord(c, lo); q = q + [x + 12 for x in q] + [x + 24 for x in q]
            for j in range(int(each / step)):
                p = pat[j % len(pat)]
                if p is None: continue
                w = f(hz(q[p]), step * s.b, v * (1.15 if j % acc == 0 else .8) * s.rng.uniform(.9, 1.08), s.rng); s.put(w, at + i * each + j * step, g, send, pan * (1 if j % 2 else -1), .004)
                for e in range(echo): s.put(w, at + i * each + (j + 3 * (e + 1)) * step, g * .42 ** (e + 1), send, -pan * (1 if (j + e) % 2 else -1), 0)
    def drum(s, fn, hits, g=1.0, send=.25, pan=0.0, **k):
        for t, v in hits: s.put(fn(v * s.rng.uniform(.9, 1.05), s.rng, **k), t, g, send, pan, .004)
    def bars(s, pat, a, b, per=4): return [(a + i * per + t, v) for i in range(int((b - a) / per)) for t, v in pat]
    def done(s, level=.155):
        ir = room(s.hall, s.rng, s.bright); M = [np.fft.rfft(np.pad(q, (0, max(0, s.n - len(q))))[:s.n]) for q in ir]; x = np.array([s.dry[c] + np.fft.irfft(np.fft.rfft(s.wet[c]) * M[c], s.n) for c in range(2)])
        F = np.fft.rfftfreq(s.n, 1 / SR); eq = (1 / np.sqrt(1 + (30 / np.maximum(F, 1)) ** 6)) * (1 + .35 / (1 + (3500 / np.maximum(F, 1)) ** 2)) * (1 - .22 * np.exp(-.5 * (np.log2(np.maximum(F, 1) / 280) / .6) ** 2)); x = np.array([np.fft.irfft(np.fft.rfft(c) * eq, s.n) for c in x])
        # a slow leveller, then a soft ceiling
        e = np.sqrt(np.fft.irfft(np.fft.rfft((x ** 2).mean(0)) * np.exp(-F * 1.2 * np.pi), s.n).clip(1e-9)); x = x * (np.median(e) / np.maximum(e, np.median(e) * .25)) ** .35; x *= level / np.sqrt((x ** 2).mean()); x = np.tanh(x * 1.15) / 1.15; x *= min(1, .93 / np.abs(x).max()); save('music_' + s.name, x, q=6)
        m = x.mean(0); X = np.abs(np.fft.rfft(m)) ** 2; b = lambda a, c: 10 * np.log10(X[(F >= a) & (F < c)].sum() / X.sum() + 1e-9); q = np.sqrt((x[:, :s.n // 8 * 8].reshape(2, 8, -1) ** 2).mean((0, 2))); return f'{s.name:10} {s.n / SR:6.1f} s  peak {np.abs(x).max():.2f}  rms {np.sqrt((x ** 2).mean()):.3f}  bass {b(20, 150):.0f}  low {b(150, 500):.0f}  mid {b(500, 2000):.0f}  high {b(2000, 6000):.0f}  air {b(6000, 16000):.0f} dB  seam {abs(x[:, 0] - x[:, -1]).max():.3f}  loudness by part {" ".join(f"{v:.2f}" for v in q)}'
# ------------------------------------------------------------------ the Stand theme
A1 = 'D4:1.5 A4:.5 A4:2 | Bb4:1 A4:1 F4:2 | A4:1.5 G4:.5 F4:1 C5:1 | G4:3 E4:1 | G4:1 A4:1 Bb4:1 D5:1 | A4:2 F4:1 D4:1 | D4:1 F4:1 G4:1 F4:1 | E4:2 C#4:2'; A1c = 'Dm Bb F C Gm Dm Bb A'
B1 = 'D5:2 C5:1 Bb4:1 | C5:2 G4:1 C5:1 | A4:1.5 Bb4:.5 C5:2 | D5:1 C5:1 A4:2 | Bb4:2 D5:1 F5:1 | E5:2 D5:1 C5:1 | D5:4 | A4:4'; B1c = 'Bb C F Dm Bb C Dsus D'; B1cm = 'Bb C F Dm Bb C Dsus A'
CTR = 'F4:2 E4:2 | D4:2 D4:2 | C4:2 F4:2 | E4:2 G4:2 | D4:2 G4:2 | F4:2 D4:2 | Bb3:2 D4:2 | C#4:2 A3:2'
def menu():
    s = Song('menu', 69, 128, 11, 3.6); s.roots(sub, 'Dm Dm Bb A', 0, 26, 4, .7, .55, .1); s.play(piano, 'D4:1.5 A4:.5 A4:2 | Bb4:1 A4:1 F4:2 | G4:1 F4:1 D4:2 | E4:4', 0, .55, .8, .5); s.play(piano, 'D3+A3:4 | Bb2+F3:4 | G2+D3:4 | A2+E3:4', 0, .4, .7, .5); s.chords(pad, 'Dm Bb Gm A', 0, 50, 4, .5, .16)
    s.play(piano, A1, 16, .6, .8, .45); s.figure(piano, A1c, (0, 2, 3, 2, 4, 2, 3, 2), .5, 16, 45, 4, .35, .5, .45, .12, 8); s.chords(strings, A1c, 16, 53, 4, .45, .24, .5); s.roots(strings, A1c, 16, 33, 4, .5, .3, .4); s.roots(sub, A1c, 16, 26, 4, .6, .4, .1)
    s.play(horn, A1, 48, .75, .75, .5, -.2); s.play(strings, CTR, 48, .5, .4, .5, .25); s.chords(strings, A1c, 48, 57, 4, .55, .26, .5); s.roots(bass, A1c, 48, 33, 4, .6, .35, .2); s.roots(strings, A1c, 48, 33, 4, .6, .34, .4); s.figure(harp, A1c, (0, 1, 2, 3, 4, 5, 4, 3), .5, 48, 57, 4, .5, .4, .5, .4, 8)
    s.put(swell(3.4, .7, s.rng), 76, .5, .4); s.play(strings, B1, 80, .85, .5, .5, .15, 0, 1.0); s.play(strings, B1, 80, .7, .34, .5, .2, 12); s.play(horn, B1, 80, .7, .5, .5, -.25, 0); s.chords(choir, B1c, 80, 55, 4, .7, .22, .6); s.chords(strings, B1c, 80, 50, 4, .7, .24, .5); s.roots(bass, B1c, 80, 33, 4, .75, .45, .2); s.roots(brass, B1c, 80, 38, 4, .45, .3, .4); s.figure(harp, B1c, (0, 2, 3, 5, 6, 5, 3, 2), .5, 80, 57, 4, .55, .35, .5, .4, 8)
    s.drum(boomd, [(80, .8), (88, .6), (96, .8), (104, 1.0)], .6, .4); s.drum(taiko, [(94.5, .4), (95, .5), (95.5, .6), (102.5, .4), (103, .5), (103.5, .7)], .5, .5); s.drum(crash, [(80, .5), (104, .6)], .35, .5)
    s.play(piano, 'A4:1.5 D5:.5 D5:2 | C5:1 Bb4:1 F4:2 | G4:1.5 A4:.5 Bb4:2 | A4:4', 112, .5, .8, .5); s.play(piano, 'D3+A3:4 | Bb2+F3:4 | G2+D3:4 | A2+E3:4', 112, .4, .7, .5); s.chords(strings, 'Dm Bb Gm Asus', 112, 53, 4, .4, .2, .5); s.roots(sub, 'Dm Bb Gm A', 112, 26, 4, .6, .4, .1); s.play(bell, 'A5:4 | F5:4 | D5:4 | E5:4', 112, .3, .2, .7, .3); return s.done(.13)
def earth():
    s = Song('earth', 84, 224, 22, 2.2, 6500); a = 'Dm C G Dm Dm F C G'; b = 'F C Dm Bb F C Gm Am'; c = 'Bb F C Dm Bb F Gm A'; f1 = (0, 2, 3, 4, 3, 2, 4, 2)
    form = [('a', 0), ('a', 32), ('b', 64), ('a', 96), ('c', 128), ('b', 160), ('a', 192)]; P = dict(a=a, b=b, c=c)
    for i, (k, t) in enumerate(form):
        p = P[k]; s.figure(harp, p, f1 if k != 'c' else (0, 2, 4, 3, 5, 4, 3, 2), .5, t, 57, 4, .5, .52, .35, .3, 4); s.chords(pad if k == 'a' else strings, p, t, 53, 4, .45, .17 if k == 'a' else .20, .45); s.roots(bass, p, t, 33, 4, .55, .42, .1, ((0, .375), (.375, .25), (.75, .25)) if i else ((0, 1.0),))
        if i in (1, 3, 5): s.figure(piano, p, (0, None, 3, None, 2, None, 4, 3), .5, t, 69, 4, .35, .38, .45, .2, 8)
    s.play(flute, 'A4:3 D5:1 | C5:2 G4:2 | B4:3 A4:1 | A4:4 | D5:2 F5:1 E5:1 | C5:3 A4:1 | G4:2 E5:2 | D5:4', 32, .55, .42, .5, -.15); s.play(strings, 'C5:2 F5:2 | E5:3 D5:1 | D5:2 A4:2 | Bb4:4 | A4:2 C5:2 | G4:3 A4:1 | Bb4:2 D5:2 | C5:4', 64, .55, .34, .5, .15); s.play(horn, 'A3:4 | G3:4 | F3:4 | F3:2 D3:2 | C4:4 | E4:4 | D4:4 | C4:4', 64, .5, .42, .5, -.3)
    s.play(flute, 'D5:1.5 E5:.5 F5:2 | E5:1 D5:1 C5:2 | D5:1.5 C5:.5 B4:2 | A4:4 | F5:2 E5:1 D5:1 | C5:2 A4:2 | E5:1 D5:1 C5:1 G4:1 | B4:4', 96, .55, .42, .5, -.15)
    th = 'D5:1.5 C5:.5 Bb4:2 | A4:1 C5:1 F5:2 | E5:1.5 D5:.5 C5:1 G4:1 | A4:4 | D5:1.5 C5:.5 Bb4:2 | C5:1 A4:1 F4:2 | G4:1 A4:1 Bb4:1 D5:1 | C#5:4'; s.play(strings, th, 128, .7, .42, .5, .1); s.play(horn, th, 128, .6, .42, .5, -.2, -12); s.play(strings, 'F4:4 | F4:4 | G4:4 | F4:4 | F4:4 | F4:4 | D4:4 | E4:4', 128, .5, .28, .5, .3)
    s.play(flute, 'C5:2 F5:2 | E5:3 G5:1 | F5:2 D5:2 | D5:4 | C5:1 D5:1 F5:2 | G5:3 E5:1 | D5:2 Bb4:2 | C5:4', 160, .5, .36, .5, -.15); s.play(strings, 'A4:4 | G4:4 | A4:4 | F4:4 | A4:4 | C5:4 | Bb4:4 | A4:4', 160, .5, .26, .5, .2); s.play(piano, 'D4:1.5 A4:.5 A4:2 | G4:1 E4:1 C4:2 | D4:1.5 B4:.5 A4:2 | F4:4 | D4:1.5 A4:.5 A4:2 | C5:1 A4:1 F4:2 | E4:1 G4:1 C5:2 | B4:4', 192, .42, .6, .5)
    s.drum(shaker, s.bars([(i * .5, .75 if i % 2 else .45) for i in range(8)], 32, 192), .55, .15, .35); s.drum(block, s.bars([(0, .5), (1.5, .4), (3, .45)], 64, 96) + s.bars([(0, .5), (1.5, .4), (3, .45), (3.5, .3)], 128, 192), .35, .35, -.4); s.drum(taiko, s.bars([(0, .5), (2.5, .3)], 96, 192), .34, .35, f=74); s.drum(boomd, [(128, .5), (160, .4)], .4, .4); return s.done(.115)
def space():
    s = Song('space', 58, 160, 33, 5.0, 4200); p = 'Dm9 BbM7 FM7 Cadd Gm9 Dm9 BbM7 Am7'
    for t, v in ((0, .5), (64, .6)): s.chords(pad, p, t, 48, 8, v, .22, .6); s.roots(sub, p, t, 26, 8, .7, .5, .1)
    s.chords(pad, 'Eb BbM7 Gm9 Asus', 128, 50, 8, .6, .22, .6); s.roots(sub, 'Eb Bb Gm A', 128, 26, 8, .7, .5, .1); s.figure(bell, p, (0, None, 4, None, 7, None, 5, None, 3, None, None, None, 6, None, 2, None), .5, 0, 69, 8, .32, .20, .8, .5, 4, 2); s.figure(bell, p, (0, 4, None, 7, None, 5, 8, None, 3, None, 6, None, 9, None, 5, None), .5, 64, 69, 8, .32, .18, .8, .5, 4, 2)
    s.play(choir, 'D4:6 A4:2 | A4:8 | Bb4:4 A4:4 | F4:8 | A4:6 G4:2 | F4:4 C5:4 | G4:8 | E4:8', 32, .6, .34, .7, -.1, 0, 1.0, .02, vowel='o'); s.play(strings, 'D5:6 C5:2 | Bb4:8 | C5:6 G4:2 | A4:8 | Bb4:4 D5:4 | A4:8 | D5:6 C5:2 | E5:8', 64, .45, .26, .7, .2); s.play(horn, 'D3:8 | F3:8 | A3:8 | G3:8 | Bb3:4 A3:4 | F3:8 | D3:8 | E3:8', 64, .4, .30, .7, -.3); s.play(choir, 'G4+Bb4:8 | F4+A4:8 | D4+Bb4:8 | E4+A4:8', 128, .55, .22, .7, 0, 0, 1, .02, vowel='o'); s.play(piano, 'Eb5:3 D5:1 Bb4:4 | A4:3 F4:1 D4:4 | Bb4:3 A4:1 G4:4 | A4:8', 128, .35, .5, .75)
    for t in (24, 56, 88, 120, 152): s.put(peak(noise(int(7 * SR), s.rng), s.rng.uniform(500, 1400), .35) * np.sin(np.linspace(0, np.pi, int(7 * SR))) ** 2 * .3, t, .35, .8, s.rng.uniform(-.6, .6))
    s.drum(boomd, [(0, .35), (64, .5), (128, .45)], .5, .6); return s.done(.10)
OST = (0, 0, 2, 0, 3, 0, 2, 0)
def battle():
    s = Song('battle', 132, 256, 44, 1.9, 6500); a = 'Dm Dm Bb C Dm Dm Gm A'; b = 'Bb C Dm Dm Bb C A A'; c = 'Gm Gm Dm Dm Eb Eb A A'
    form = [(a, 0), (a, 32), (b, 64), (a, 96), (c, 128), (b, 160), (a, 192), (c, 224)]
    for i, (p, t) in enumerate(form):
        s.figure(spicc, p, OST, .5, t, 50, 4, .85, .62, .25, .25, 4); s.figure(spicc, p, (0, 1, 2, 1, 3, 1, 2, 1), .25, t, 62, 4, .55 if i else .3, .26, .3, .3, 4) if i not in (0, 4) else None; s.roots(bass, p, t, 33, 4, .85, .55, .08, tuple((k / 8, .11) for k in (0, 1, 3, 4, 6, 7))); s.chords(strings, p, t, 53, 4, .55, .15 if i else .09, .35)
        s.drum(taiko, s.bars([(0, 1.0), (.75, .5), (1.5, .75), (2, .6), (3, .8), (3.5, .55)], t, t + 32), .62 if i else .45, .22); s.drum(hat, s.bars([(k * .5, .7 if k % 2 else .4) for k in range(8)], t, t + 32), .3, .1, .4) if i not in (0, 4) else None; s.drum(snare, s.bars([(1, .7), (3, .8), (3.75, .4)], t, t + 32), .36, .25, -.1) if i in (2, 3, 5, 6) else None
        s.drum(boomd, [(t, .8), (t + 16, .6)], .5, .3); s.drum(crash, [(t, .6)], .32, .4); s.drum(metal, s.bars([(2.5, .5)], t, t + 32, 8), .35, .4, .5); s.put(swell(1.8, .8, s.rng), t + 28, .4, .3)
    m = 'D4:1 D4:.5 F4:.5 A4:2 | A4:1 G4:.5 F4:.5 D4:2 | Bb4:1.5 A4:.5 F4:2 | G4:1 E4:1 C4:2 | D4:1 D4:.5 F4:.5 A4:2 | D5:1.5 C5:.5 A4:2 | Bb4:1 A4:1 G4:2 | A4:3 C#4:1'
    s.play(brass, m, 32, .85, .52, .3, -.15, 0, .92); s.play(brass, m, 96, .9, .52, .3, -.15, 0, .92); s.play(strings, m, 96, .9, .4, .35, .2, 12); s.play(brass, 'D5:2 Bb4:2 | C5:2 G4:2 | A4:1.5 Bb4:.5 A4:2 | F4:4 | D5:2 F5:2 | E5:2 C5:2 | C#5:4 | A4:4', 64, .85, .5, .35, -.15); s.play(horn, 'F4:4 | E4:4 | D4:4 | A3:4 | F4:4 | G4:4 | E4:4 | E4:4', 64, .8, .45, .35, .2)
    s.play(strings, 'G4:4 | Bb4:4 | A4:4 | F4:4 | G4:4 | Bb4:4 | A4:4 | C#5:4', 128, .75, .42, .4, .1); s.play(choir, 'D4:8 | A4:8 | Bb4:8 | A4:8', 128, .8, .36, .5); s.drum(brass_hit, [(t + o, .9) for t in (128, 144) for o in (0, 1.5, 3)], .5, .4)
    s.play(brass, A1, 160, .95, .5, .35, -.15, 0, .95); s.play(horn, A1, 160, .9, .45, .35, .2, -12); s.play(brass, m, 192, .95, .52, .3, -.15, 0, .92); s.play(strings, m, 192, .9, .42, .35, .2, 12); s.play(brass, m, 192, .8, .34, .3, .1, -12, .92); s.play(brass, 'G3:2 Bb3:2 | D4:4 | A3:2 D4:2 | F4:4 | G4:2 Eb4:2 | Bb4:4 | A4:4 | E4:2 C#4:2', 224, .85, .5, .35); return s.done(.17)
def brass_hit(v, rng): return sum(brass(hz(m), .28, v, rng)[0] for m in (38, 45, 50, 53, 57)) * .7
def laststand():
    s = Song('laststand', 104, 224, 55, 3.0, 6000); form = [('i', 0), ('A', 32), ('A2', 64), ('B', 96), ('m', 128), ('A3', 160), ('B2', 192)]; I = 'Dm Dm Bb Bb Gm Gm A A'
    for k, t in form:
        p = I if k == 'i' else 'Gm Dm Eb Bb Gm Dm Em7b5 A' if k == 'm' else B1c if k == 'B' else B1cm if k == 'B2' else A1c; big = k in ('A3', 'B', 'B2')
        s.figure(spicc, p, (0, 2, 3, 2, 4, 2, 3, 2), .5, t, 50, 4, .75, .46, .3, .25, 4); s.figure(spicc, p, (0, 2, 1, 2), .25, t, 62, 4, .5, .2, .3, .3, 4) if big else None; s.roots(bass, p, t, 33, 4, .8, .5, .1, ((0, .5), (.5, .25), (.75, .25))); s.chords(strings, p, t, 53, 4, .7, .22, .45); s.roots(strings, p, t, 38, 4, .7, .3, .4)
        s.drum(taiko, s.bars([(0, 1.0), (1.5, .55), (2, .8), (3, .6), (3.5, .7)], t, t + 32), .62 if big else .42, .3); s.drum(boomd, [(t + q, .8) for q in ((0, 8, 16, 24) if big else (0, 16))], .55, .35); s.drum(crash, [(t, .7)] + ([(t + 16, .5)] if big else []), .36, .5); s.put(swell(2.2, .9, s.rng), t + 28.2, .45, .4)
        s.drum(snare, s.bars([(1, .6), (2.5, .35), (3, .7), (3.5, .3), (3.75, .35)], t, t + 32), .3, .35, -.1) if big else None
    s.play(horn, 'D3:4 | A3:4 | Bb3:4 | F3:4 | G3:4 | D4:4 | E4:4 | C#4:4', 0, .7, .5, .45, -.2); s.play(horn, A1, 32, .85, .62, .45, -.15); s.play(strings, CTR, 32, .6, .36, .45, .25); s.play(strings, A1, 64, .85, .5, .45, .1, 12); s.play(brass, A1, 64, .7, .4, .4, -.15); s.chords(choir, A1c, 64, 57, 4, .75, .18, .55)
    s.play(brass, B1, 96, .92, .5, .4, -.1); s.play(strings, B1, 96, .9, .44, .45, .15, 12); s.chords(choir, B1c, 96, 57, 4, .9, .24, .55); s.play(horn, 'F4:4 | E4:4 | F4:4 | F4:4 | F4:4 | G4:4 | G4:4 | F#4:4', 96, .8, .42, .4, .25)
    s.play(choir, 'D4:4 | F4:4 | G4:4 | F4:4 | Bb4:4 | A4:4 | G4:4 | E4:4', 128, .85, .42, .6, 0); s.play(choir, 'Bb4:4 | A4:4 | Bb4:4 | D5:4 | D5:4 | F5:4 | E5:4 | C#5:4', 128, .8, .36, .6, .15); s.play(piano, 'G4:1 A4:1 Bb4:2 | A4:3 F4:1 | G4:1 Bb4:1 Eb5:2 | D5:4 | Bb4:1 C5:1 D5:2 | F5:3 D5:1 | E5:2 D5:1 Bb4:1 | A4:4', 128, .6, .7, .5)
    s.play(brass, A1, 160, 1.0, .54, .4, -.15); s.play(brass, A1, 160, .85, .36, .4, .1, -12); s.play(strings, A1, 160, .95, .46, .45, .15, 12); s.chords(choir, A1c, 160, 57, 4, .95, .25, .55); s.play(brass, B1.replace('A4:4', 'A4:2 C#5:2'), 192, 1.0, .54, .4, -.1); s.play(strings, B1.replace('A4:4', 'A4:2 C#5:2'), 192, .95, .48, .45, .15, 12); s.chords(choir, B1cm, 192, 57, 4, 1.0, .26, .55); s.play(brass, 'Bb3:4 | C4:4 | F3:4 | D3:4 | Bb3:4 | C4:4 | D4:4 | A3:4', 192, .8, .36, .4, .2); return s.done(.16)
def intro():
    """For the opening film: one bar is three seconds, and every cut of intro.json falls on a bar. It is played once, so it ends."""
    s = Song('intro', 80, 160, 66, 4.2, 6000); at = dict(dawn=0, furnace=16, rivals=32, launch=44, yard=60, ring=76, wake=92, battle=108, title=132)
    # dawn: the theme alone on a piano
    s.roots(sub, 'Dm Dm Bb A', 0, 26, 4, .7, .5, .1); s.play(piano, 'D4:1.5 A4:.5 A4:2 | Bb4:1 A4:1 F4:2 | G4:1 F4:1 D4:2 | E4:4', 0, .6, .85, .55); s.play(piano, 'D3+A3:4 | D3+A3:4 | Bb2+F3:4 | A2+E3:4', 0, .42, .7, .55); s.chords(pad, 'Dm9 Dm9 BbM7 Asus', 0, 53, 4, .4, .2, .6); s.play(bell, '-:2 A5:2 | -:4 | -:2 D6:2 | -:4', 0, .3, .22, .7, .3); s.put(swell(2.6, .5, s.rng), 12.4, .4, .4)
    # furnaces: work, iron, a pulse
    p = 'Dm C G Dm'; s.figure(harp, p, (0, 2, 3, 4, 3, 2, 4, 2), .5, 16, 57, 4, .55, .5, .35, .3, 4); s.figure(spicc, p, OST, .5, 16, 50, 4, .6, .36, .25, .2, 4); s.roots(bass, p, 16, 33, 4, .7, .5, .1, ((0, .5), (.5, .5))); s.play(horn, 'D4:1.5 A4:.5 A4:2 | G4:1 E4:1 C5:2 | B4:1.5 A4:.5 G4:1 D5:1 | A4:4', 16, .7, .6, .45, -.15); s.chords(strings, p, 16, 53, 4, .45, .22, .45)
    s.drum(metal, s.bars([(1, .7), (3, .5), (3.5, .35)], 16, 32), .42, .4, .4); s.drum(boomd, [(16, .7), (24, .6)], .5, .4); s.drum(taiko, s.bars([(0, .55), (2.5, .35)], 16, 32), .4, .3)
    # rivals: the same iron, now with guns
    p = 'Dm Eb A'; s.figure(spicc, p, OST, .5, 32, 50, 4, .85, .55, .25, .25, 4); s.roots(bass, p, 32, 33, 4, .85, .55, .1, ((0, .5), (.5, .25), (.75, .25))); s.play(brass, 'D4:1 D4:.5 F4:.5 A4:2 | Bb4:1 A4:.5 G4:.5 Eb4:2 | E4:2 C#4:2', 32, .85, .52, .3, -.15, 0, .92); s.drum(taiko, s.bars([(0, 1.0), (.75, .5), (1.5, .75), (2, .6), (3, .8), (3.5, .55)], 32, 44), .55, .25); s.drum(snare, s.bars([(1, .5), (2.5, .3), (3, .6), (3.5, .3), (3.75, .35)], 32, 44), .28, .35, -.1); s.drum(crash, [(32, .5)], .3, .4)
    # launch: four beats of breath, then up
    s.chords(strings, 'Dsus Bb F C', 44, 57, 4, .7, .3, .5); s.put(swell(3.0, .9, s.rng), 44, .6, .4); s.drum(boomd, [(48, 1.0), (56, .7)], .65, .45); s.drum(crash, [(48, .7)], .4, .5); s.roots(sub, 'D Bb F C', 44, 26, 4, .8, .55, .1); s.play(strings, 'D5:2 C5:1 Bb4:1 | C5:2 F5:2 | E5:2 D5:1 G5:1', 48, .85, .5, .5, .12); s.play(strings, 'D5:2 C5:1 Bb4:1 | C5:2 F5:2 | E5:2 D5:1 G5:1', 48, .75, .3, .5, .2, 12); s.play(horn, 'Bb3:2 D4:2 | F4:2 A4:2 | G4:2 E4:2', 48, .8, .5, .45, -.2); s.figure(harp, 'Bb F C', (0, 1, 2, 3, 4, 5, 4, 3), .25, 48, 57, 4, .45, .32, .4, .35, 8)
    # the shipyard: wide and warm
    p = 'F Gm Bb C'; s.chords(strings, p, 60, 57, 4, .6, .3, .5); s.chords(choir, p, 60, 55, 4, .6, .18, .6); s.roots(bass, p, 60, 33, 4, .6, .4, .15); s.play(horn, 'A4:1.5 Bb4:.5 C5:2 | D5:1 C5:1 Bb4:2 | D5:1.5 C5:.5 F5:2 | E5:4', 60, .8, .6, .5, -.15); s.play(strings, 'A4:1.5 Bb4:.5 C5:2 | D5:1 C5:1 Bb4:2 | D5:1.5 C5:.5 F5:2 | E5:4', 60, .7, .34, .5, .2, 12); s.figure(harp, p, (0, 2, 3, 4, 5, 4, 3, 2), .5, 60, 57, 4, .5, .4, .4, .3, 4); s.drum(boomd, [(60, .6), (68, .5)], .45, .4)
    # the ring: nobody there
    s.chords(pad, 'Dm9 BbM7', 76, 50, 8, .55, .3, .7); s.roots(sub, 'Dm Bb', 76, 26, 8, .6, .4, .1); s.play(choir, 'A4:3 G4:1 | A4:4 | F4:3 G4:1 | D4:4', 76, .55, .36, .8, 0, 0, 1.0, .02, vowel='o'); s.play(flute, '-:2 E5:2 | F5:1 E5:1 A4:2 | -:2 D5:2 | C5:1 A4:3', 76, .45, .34, .7, -.2); s.play(bell, 'A5:3 E6:1 | -:3 D6:1 | F6:4 | -:2 C6:2', 76, .32, .26, .8, .35)
    # the wake: something is under way
    s.roots(sub, 'Eb D Eb', 92, 26, 4, .95, .6, .15); s.play(brass, 'Eb3:4 | D3:4 | Eb3:2 E3:1.6 -:.4', 92, .8, .5, .5, 0); s.play(strings, 'Eb4+Bb4:4 | D4+A4:4 | Eb4+Bb4:2 E4+B4:1.6 -:.4', 92, .7, .34, .5, .1, 0, 1.0, .01, .8); s.drum(metal, [(92, .8), (95, .5), (96, .8), (99, .5), (100, .9), (102, .7), (103, .8)], .42, .6, -.3); s.drum(boomd, [(92, .9), (96, .8), (100, .9), (102, .7)], .6, .5); s.drum(taiko, [(100 + k * .5, .4 + k * .08) for k in range(7)], .5, .4); s.put(swell(2.6, 1.0, s.rng), 104, .7, .4)
    # the stand: the whole theme, and the name of the game on its last two bars
    p = A1c; s.figure(spicc, p, (0, 2, 3, 2, 4, 2, 3, 2), .5, 108, 50, 4, .8, .44, .3, .25, 4); s.figure(spicc, p, (0, 2, 1, 2), .25, 108, 62, 4, .5, .2, .3, .3, 4); s.roots(bass, p, 108, 33, 4, .85, .52, .1, ((0, .5), (.5, .25), (.75, .25))); s.play(brass, A1, 108, .98, .54, .4, -.15); s.play(brass, A1, 108, .85, .34, .4, .1, -12); s.play(strings, A1, 108, .95, .46, .45, .15, 12); s.chords(choir, A1c, 108, 57, 4, .95, .24, .55)
    s.drum(taiko, s.bars([(0, 1.0), (1.5, .55), (2, .8), (3, .6), (3.5, .7)], 108, 140), .6, .3); s.drum(boomd, [(108, 1.0), (116, .8), (124, .8), (132, 1.0)], .6, .4); s.drum(crash, [(108, .8), (124, .5), (132, .8)], .4, .5); s.drum(snare, s.bars([(1, .6), (2.5, .35), (3, .7), (3.5, .3), (3.75, .35)], 108, 132), .3, .35, -.1); s.put(swell(2.8, .9, s.rng), 136.2, .6, .4)
    # the end: a major chord that is allowed to ring
    s.chords(strings, 'D', 140, 50, 9, .8, .4, .6); s.chords(choir, 'D', 140, 57, 9, .8, .26, .7); s.play(brass, 'D3+A3+D4+F#4:5', 140, .8, .4, .5); s.play(horn, 'D4:2 A4:7', 140, .8, .55, .6, -.15); s.roots(sub, 'D', 140, 26, 9, .9, .6, .2); s.drum(boomd, [(140, 1.0)], .7, .5); s.drum(crash, [(140, .9)], .45, .6); s.play(piano, '-:4 D5:1.5 A5:.5 A5:4', 140, .45, .6, .7)
    return s.done(.13)
def beyond():
    """Behind the rings: the same harp as at home, but the key has turned to major and the floor is gone."""
    s = Song('beyond', 72, 192, 71, 4.6, 5600); a = 'D G D A Bm G Em A'; b = 'G A Bm F#m G D Em A'; c = 'BbM7 FM7 Gm9 Dm9 Eb Bb Gm A'
    for t, p, v in ((0, a, .4), (32, a, .5), (64, b, .6), (96, c, .5), (128, a, .6), (160, b, .55)): s.chords(pad, p, t, 50, 4, v, .20, .6); s.roots(sub, p, t, 26, 4, .6, .42, .1)
    for t, p in ((0, a), (32, a), (64, b), (128, a), (160, b)): s.figure(harp, p, (0, 2, 4, 5, 7, 5, 4, 2), .5, t, 57, 4, .45, .42, .5, .35, 8)
    s.figure(bell, a, (None, None, 6, None, None, 8, None, None), .5, 32, 69, 4, .3, .18, .8, .5, 4, 2); s.figure(bell, c, (0, None, 4, None, 7, None, 5, None), .5, 96, 69, 4, .34, .20, .8, .5, 4, 2); s.figure(bell, b, (None, 8, None, None, 6, None, None, 5), .5, 160, 69, 4, .3, .17, .8, .5, 4, 2)
    s.play(flute, 'F#5:3 E5:1 | D5:2 B4:2 | A4:3 F#4:1 | E4:4 | D5:2 F#5:2 | G5:3 F#5:1 | E5:2 B4:2 | C#5:4', 32, .5, .40, .6, -.15); s.play(choir, 'B4:4 | C#5:4 | D5:4 | A4:4 | B4:4 | A4:4 | G4:4 | A4:4', 64, .6, .34, .7, .1, 0, 1.0, .02, vowel='o'); s.play(strings, 'D5:2 G5:2 | E5:2 A5:2 | F#5:3 D5:1 | C#5:4 | D5:2 B4:2 | F#5:3 E5:1 | G5:2 E5:2 | E5:4', 64, .55, .32, .6, .2)
    s.play(horn, 'D4:4 | C4:4 | Bb3:4 | A3:4 | G3:4 | F3:4 | Bb3:4 | C#4:4', 96, .5, .38, .6, -.25); s.play(piano, 'D5:1.5 A5:.5 A5:2 | C5:3 A4:1 | Bb4:1 D5:1 G5:2 | F5:4 | G5:1.5 Eb5:.5 Bb4:2 | F5:3 D5:1 | Bb4:2 G4:2 | E5:4', 96, .4, .62, .65)
    s.play(strings, 'F#5:3 E5:1 | D5:2 G5:2 | A5:3 F#5:1 | E5:4 | F#5:2 B5:2 | B5:3 A5:1 | G5:2 E5:2 | E5:4', 128, .65, .40, .6, .1); s.play(horn, 'A3:4 | B3:4 | A3:4 | C#4:4 | D4:4 | B3:4 | G3:4 | A3:4', 128, .6, .42, .6, -.2); s.chords(choir, a, 128, 57, 4, .6, .20, .7); s.play(flute, 'B4:4 | C#5:4 | F#5:3 D5:1 | C#5:4 | B4:2 D5:2 | A4:4 | G4:2 B4:2 | A4:4', 160, .42, .34, .7, -.15)
    s.drum(boomd, [(64, .4), (128, .5)], .4, .6); [s.put(swell(3.2, .5, s.rng), t, .32, .6) for t in (60.6, 124.6)]; return s.done(.11)
SONGS = dict(beyond=beyond, menu=menu, earth=earth, space=space, battle=battle, laststand=laststand, intro=intro)
def one(k): return SONGS[k]()
if __name__ == '__main__':
    with ProcessPoolExecutor(5) as p:
        for r in p.map(one, sys.argv[1:] or SONGS): print(r, flush=True)
