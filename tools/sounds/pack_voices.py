#!/usr/bin/env python3
"""Trims the spoken lines, makes them equally loud and packs them for the game: Resources/Sfx/say_<set>/say_<set>_<n>.bytes.

    python3 tools/sounds/pack_voices.py <folder with <set>_<n>.wav> set set ...

The lines were spoken by a computer (Chatterbox, MIT licence): no real person's voice. The text of every line: tools/sounds/voices.txt.
"""
import glob, os, re, sys
import numpy as np, soundfile as sf
from scipy import signal
HERE = os.path.dirname(os.path.abspath(__file__)); RATE = 22050; OUT = os.path.join(HERE, '../../Assets/Boscis/Resources/Sfx')
src = open(os.path.join(HERE, 'make_sounds.py')).read(); exec(src[src.index('STEPS = ['):src.index('def save(')])
total = 0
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
