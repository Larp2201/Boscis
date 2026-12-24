#!/usr/bin/env python3
"""Trims the spoken lines, makes them equally loud and packs them for the game: Resources/Sfx/say_<set>/say_<set>_<n>.bytes.

    python3 tools/sounds/pack_voices.py <folder with <set>_<n>.wav> set set ...
    python3 tools/sounds/pack_voices.py <folder "yelling sounds"> screams        (HaelDB, "Male Grunt/Yelling sounds", OpenGameArt, CC0)

The lines were spoken by a computer (Chatterbox, MIT licence): no real person's voice. The text of every line: tools/sounds/voices.txt.
"""
import glob, os, re, sys
import numpy as np, soundfile as sf
from scipy import signal
HERE = os.path.dirname(os.path.abspath(__file__)); RATE = 22050; OUT = os.path.join(HERE, '../../Assets/Boscis/Resources/Sfx')
src = open(os.path.join(HERE, 'make_sounds.py')).read(); exec(src[src.index('STEPS = ['):src.index('def save(')])
total = 0
def clean(f, rate=1.0):
    x, r = sf.read(f, always_2d=True); x = x.mean(1); to = int(RATE / rate); g = np.gcd(r, to); x = signal.resample_poly(x, to // g, r // g)
    b, a = signal.butter(2, 90, 'high', fs=RATE); x = signal.lfilter(b, a, x)
    e = np.sqrt(np.convolve(x * x, np.ones(441) / 441, 'same')); on = np.nonzero(e > e.max() * .035)[0]; return x[max(0, on[0] - 300):on[-1] + 1600]
def even(x, loud): k = 900; x = np.tanh(x / np.sqrt(np.mean(x[np.abs(x) > .02 * np.abs(x).max()] ** 2)) * loud) * .95; x[:120] *= np.linspace(0, 1, 120); x[-k:] *= np.linspace(1, 0, k); return x
# Somebody losing an arm: real men yelling, a little lower than they were, one breath after the other.
SCREAMS = ('yell11',), ('3yell9', 'yell4'), ('yell10', '3yell10'), ('3yell1', 'yell1'), ('yell2', 'yell5'), ('3yell6',), ('3yell2', '3yell1'), ('3yell16',)
if sys.argv[2:] == ['screams']:
    d = os.path.join(OUT, 'say_scream'); os.makedirs(d, exist_ok=True)
    for i, names in enumerate(SCREAMS):
        x = np.concatenate([np.concatenate([even(clean(os.path.join(sys.argv[1], n + '.wav'), .88), .30 if k == 0 else .24), np.zeros(1500)]) for k, n in enumerate(names)])
        n = int(.45 * RATE); t = np.arange(n) / RATE; ir = np.random.default_rng(2).normal(size=n) * np.exp(-t * 14) * .035; x = np.concatenate([x, np.zeros(n)]); x = np.clip(x + signal.fftconvolve(x, ir)[:len(x)], -.98, .98)
        b, y = pack(x, RATE); open(os.path.join(d, 'say_scream_%d.bytes' % (i + 1)), 'wb').write(b); print('scream %d  %.1f s' % (i + 1, len(x) / RATE))
        if os.environ.get('WAV'): sf.write(os.path.join(os.environ['WAV'], 'scream_%d.wav' % (i + 1)), x, RATE)
    sys.exit()
for s in sys.argv[2:]:
    d = os.path.join(OUT, 'say_' + s); os.makedirs(d, exist_ok=True); long = []
    for f in sorted(glob.glob(os.path.join(sys.argv[1], s + '_*.wav')), key=lambda f: int(re.findall(r'(\d+)\.wav', f)[0])):
        x, r = sf.read(f, always_2d=True); x = x.mean(1); g = np.gcd(r, RATE); x = signal.resample_poly(x, RATE // g, r // g)
        b, a = signal.butter(2, 90, 'high', fs=RATE); x = signal.lfilter(b, a, x)
        e = np.sqrt(np.convolve(x * x, np.ones(441) / 441, 'same')); on = np.nonzero(e > e.max() * .035)[0]; x = x[max(0, on[0] - 500):on[-1] + 1600]
        loud = np.sqrt(np.mean(x[np.abs(x) > .02] ** 2)); x = np.tanh(x / loud * .20) * .95; k = 900; x[:200] *= np.linspace(0, 1, 200); x[-k:] *= np.linspace(1, 0, k)
        b, y = pack(x, RATE); total += len(b); long.append(len(x) / RATE); open(os.path.join(d, 'say_%s_%s.bytes' % (s, re.findall(r'(\d+)\.wav', f)[0])), 'wb').write(b)
    print('%-6s %d lines  %s' % (s, len(long), ' '.join('%.1f' % l for l in long)))
print('%d kB' % (total / 1024))
