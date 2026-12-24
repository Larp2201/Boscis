#!/usr/bin/env python3
"""The music in the game, made here from nothing (nobody else's song in it). Writes Resources/Sfx/music_<name>/music_<name>_1.bytes.

    python3 tools/sounds/make_music.py [calm cave dead] [--wav folder]

calm: goes round in the lab and on quiet maps. cave: the mine. dead: what you hear when you die, with far too much bass.
"""
import os, re, sys
import numpy as np
from scipy import signal

HERE = os.path.dirname(os.path.abspath(__file__)); RATE = 22050; RNG = np.random.default_rng(11)
OUT = os.path.join(HERE, '../../Assets/Boscis/Resources/Sfx')
src = open(os.path.join(HERE, 'make_sounds.py')).read(); exec(src[src.index('STEPS = ['):src.index('def save(')])  # pack()
note = lambda n: 440 * 2 ** ((n - 69) / 12)

class Song:
    """A piece that goes round: whatever sticks out at the end starts again at the front."""
    def __init__(s, secs): s.n = int(secs * RATE); s.y = np.zeros((s.n,))
    def put(s, at, x, g=1.0): np.add.at(s.y, (int(at * RATE) + np.arange(len(x))) % s.n, x * g)
    def room(s, secs, wet, low=3200):
        t = np.arange(int(secs * RATE * 1.6)) / RATE; ir = RNG.normal(size=len(t)) * np.exp(-t * 6.9 / secs); b, a = signal.butter(1, low, fs=RATE); ir = signal.lfilter(b, a, ir); ir /= np.sqrt((ir * ir).sum())
        k = np.zeros(s.n); np.add.at(k, np.arange(len(ir)) % s.n, ir); s.y = s.y + wet * np.fft.irfft(np.fft.rfft(s.y) * np.fft.rfft(k), s.n)
    def eq(s, lo, hi):
        f = np.fft.rfftfreq(s.n, 1 / RATE); s.y = np.fft.irfft(np.fft.rfft(s.y) / np.sqrt(1 + (lo / np.maximum(f, 1)) ** 4) / np.sqrt(1 + (f / hi) ** 4), s.n)

def tt(d): return np.arange(int(d * RATE)) / RATE
def pad(f, d, soft=5, up=1.2):
    """Warm strings: a few saws a hair apart, with the top taken off."""
    t = tt(d); y = sum(np.sin(6.2832 * f * h * c * t + p) / h ** 1.7 for h in range(1, soft + 1) for c, p in ((.9975, 0), (1, 1.3), (1.0028, 2.6)))
    return y * np.minimum(1, t / up) * np.minimum(1, (d - t) / up) / 3
def pluck(f, d=1.6):
    t = tt(d); return (np.sin(6.2832 * f * t) * np.exp(-t * 3.2) + .28 * np.sin(6.2832 * f * 2 * t) * np.exp(-t * 6) + .10 * np.sin(6.2832 * f * 5.4 * t) * np.exp(-t * 26)) * np.minimum(1, t * 400)
def bass(f, d): t = tt(d); return (np.sin(6.2832 * f * t) + .25 * np.sin(12.566 * f * t)) * np.minimum(1, t * 60) * np.minimum(1, (d - t) * 12) * np.exp(-t * .8)
def even(x, loud): x = x / (np.sqrt((x * x).mean()) + 1e-9) * loud; return np.tanh(x * 1.1) / 1.1

def calm():
    beat = 60 / 74; bar = beat * 4; s = Song(bar * 16)
    chords = [(41, (57, 60, 64, 67)), (43, (55, 59, 62, 69)), (40, (55, 59, 62, 64)), (45, (57, 60, 64, 71)), (38, (57, 60, 65, 69)), (43, (55, 60, 62, 65)), (36, (55, 59, 64, 67)), (36, (55, 60, 64, 69))]
    for i in range(16):
        root, c = chords[i % 8]
        for n in c: s.put(i * bar, pad(note(n), bar + 1.1), .10)
        s.put(i * bar, bass(note(root), beat * 2.6), .34); s.put(i * bar + beat * 2.5, bass(note(root + (12 if i % 4 == 3 else 0)), beat * 1.3), .22)
        # A thumb piano that takes its time; busier the second time round.
        order = (0, 2, 3, 1, 2, 3) if i % 2 == 0 else (3, 1, 2, 0, 3, 2)
        where = (0, 1.5, 2.5, 3) if i < 8 else (0, .75, 1.5, 2.5, 3, 3.5)
        for k, w in enumerate(where): s.put(i * bar + w * beat + RNG.uniform(0, .018), pluck(note(c[order[k]] + 12)), RNG.uniform(.15, .24))
        if i >= 8:
            for w in (1, 3): x = tt(.09); s.put((i * 4 + w) * beat, np.diff(RNG.normal(size=len(x) + 1)) * np.exp(-x * 55), .035)
    s.room(2.6, .55); s.eq(45, 5200); return even(s.y, .13)

def cave():
    L = 66.0; s = Song(L)
    for at, n, d, g in ((0, 33, 24, .5), (20, 32, 24, .5), (42, 29, 26, .55)):          # the floor of it: very low, never quite in tune
        s.put(at, pad(note(n), d, 6, 6), g); s.put(at, pad(note(n + 7) * 1.006, d, 3, 7), g * .35)
    for at, ns, d in ((8, (56, 57), 12), (27, (59, 60, 65), 13), (48, (53, 54), 14)):    # notes that sit too close together, swelling up and away
        for n in ns: s.put(at, pad(note(n), d, 3, d * .45), .085)
    for at, n, g in ((3, 69, .3), (4.6, 68, .22), (17, 76, .2), (18.9, 75, .24), (33, 72, .26), (34.2, 69, .2), (36.8, 68, .24), (52, 80, .14), (53.6, 76, .2), (60, 69, .22)):
        x = pluck(note(n) * RNG.uniform(.996, 1.004), 3.2); s.put(at, x, g)
        if at in (17, 52): s.put(at + 6, x[::-1], g * .5)                                # the same, backwards
    for at in (13.5, 31, 44, 58): x = tt(2.4); s.put(at, np.sin(6.2832 * (52 * x - 5 * x * x)) * np.exp(-x * 2.4) * np.minimum(1, x * 50), .55)   # something far down falls over
    t = np.arange(s.n) / RATE; b, a = signal.butter(2, [180, 520], 'band', fs=RATE); w = signal.lfilter(b, a, RNG.normal(size=s.n + RATE)); w = w[RATE:]; k = RATE * 2; w[:k] = w[:k] * np.linspace(0, 1, k); w[-k:] *= np.linspace(1, 0, k)
    s.y += w * .20 * (.6 + .4 * np.sin(6.2832 * 3 * t / L)); s.room(5.5, .9, 2200); s.eq(28, 3600); return even(s.y, .13)

def dead():
    """Eleven seconds of slow funk with the bass turned up until it breaks."""
    beat = 60 / 92; s16 = beat / 4; s = Song(beat * 18)
    def low(n, d):
        t = tt(d); f = note(n); p = 6.2832 * f * (t + .010 * (1 - np.exp(-t * 40)) * 3); wah = np.minimum(1, t * 14) * np.exp(-t * 3)
        return np.tanh((np.sin(p) + .5 * np.sin(2 * p) * (.3 + wah) + .30 * np.sin(3 * p) * wah + .18 * np.sin(5 * p) * wah) * 3.2) * np.minimum(1, t * 250) * np.minimum(1, (d - t) * 40)
    def kick(): t = tt(.42); return np.tanh(np.sin(6.2832 * (44 * t + 9 * (1 - np.exp(-t * 30)))) * np.exp(-t * 6) * 3)
    def clap(): t = tt(.22); n = RNG.normal(size=len(t)); b, a = signal.butter(2, [900, 5200], 'band', fs=RATE); return signal.lfilter(b, a, n) * (np.exp(-t * 24) + .7 * (np.abs(t - .012) < .004) + .7 * (np.abs(t - .024) < .004))
    line = [(0, 28, 3), (3, 28, 1), (5, 35, 1.4), (7, 33, 1), (8, 38, 2.4), (11, 35, 1), (13, 31, 1.6), (15, 30, 1)], [(0, 24, 3), (3, 24, 1), (5, 31, 1.4), (7, 33, 1), (8, 36, 2), (10, 35, 1.6), (12, 31, 2), (14, 26, 1), (15, 27, 1)]
    for b in range(4):
        for k, n, d in line[b % 2]: s.put((b * 16 + k) * s16, low(n + (12 if b == 3 and k == 8 else 0), d * s16 * .96), .55)
        for k in (0, 6, 10) + ((15,) if b % 2 else ()): s.put((b * 16 + k) * s16, kick(), .8)
        for k in (4, 12): s.put((b * 16 + k) * s16, clap(), .55)
        for k in range(16): x = tt(.05); s.put((b * 16 + k + (.18 if k % 2 else 0)) * s16, np.diff(RNG.normal(size=len(x) + 1)) * np.exp(-x * (110 if k % 4 != 2 else 38)), .06)
        for n in ((55, 59, 62, 66) if b % 2 == 0 else (52, 55, 59, 64)): s.put((b * 16 + 2) * s16, pad(note(n), beat * 1.4, 7, .03), .12); s.put((b * 16 + 9) * s16, pad(note(n), beat * .5, 7, .02), .10)
    s.put(64 * s16, low(28, beat * 1.9), .7); s.put(64 * s16, kick(), .9)
    y = s.y; b, a = signal.butter(2, 120, fs=RATE); y = np.tanh((y + 1.6 * signal.lfilter(b, a, y)) * 1.5) * .62; k = int(.5 * RATE); y[-k:] *= np.linspace(1, 0, k) ** 2; return y

wav = sys.argv[sys.argv.index('--wav') + 1] if '--wav' in sys.argv else None
want = [a for a in sys.argv[1:] if a in ('calm', 'cave', 'dead')] or ['calm', 'cave', 'dead']
for n in want:
    x = np.clip(globals()[n](), -1, 1); b, y = pack(x, RATE); d = os.path.join(OUT, 'music_' + n); os.makedirs(d, exist_ok=True); open(os.path.join(d, 'music_%s_1.bytes' % n), 'wb').write(b)
    print('%s %.1f s  %d kB  seam %.3f' % (n, len(x) / RATE, len(b) / 1024, abs(x[0] - x[-1])))
    if wav:
        import wave
        with wave.open(os.path.join(wav, n + '.wav'), 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(RATE); w.writeframes((x * 32767).astype('<i2').tobytes())
