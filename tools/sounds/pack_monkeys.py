#!/usr/bin/env python3
"""What the bots say: real monkeys and apes. Cuts them out of recordings from freesound.org (all CC0) into Resources/Sfx/say_<set>/.

    python3 -I tools/sounds/pack_monkeys.py <folder with <freesound id>.mp3>

Listen before you add one: half of what's called "chimpanzee" is a man talking about a chimpanzee.
A take is one or more cuts (id, start, length, rate), one after the other; rate 0.85 = lower and slower, the size of a proboscis monkey.
"""
import glob, os, sys
import numpy as np, soundfile as sf
from scipy import signal
HERE = os.path.dirname(os.path.abspath(__file__)); RATE = 22050; OUT = os.path.join(HERE, '../../Assets/Boscis/Resources/Sfx')
src = open(os.path.join(HERE, 'make_sounds.py')).read(); exec(src[src.index('STEPS = ['):src.index('def save(')])
GIBBON, BABOON, HOOT, SIAMANG, LEMUR, LAR, RING, VERVET = 675432, 675433, 437955, 819670, 320057, 879231, 874273, 846533
TAKES = {
    # losing an arm: all the way
    'scream': (.30, [[(400087, .13, 2.4, .86)], [(219816, 0, 2.3, .82)], [(675430, .74, 1.95, .7)], [(833439, 1.15, 1.4, .78), (833439, 2.82, .42, .74)], [(674253, .27, 2.3, .8)],
                     [(400086, .63, 2.6, .86)], [(400086, 8.94, 2.4, .84)], [(397054, .2, .55, .8), (400087, 2.4, 2.1, .84)]]),
    'ouch': (.24, [[(400084, 5.24, .27, .85)], [(400084, 5.93, .52, .88)], [(400084, 8.44, .54, .85)], [(833439, 2.82, .42, .82)], [(BABOON, 8.55, .44, .86)], [(BABOON, 4.89, .54, .84)], [(400086, 5.51, .7, .85)]]),
    # please don't: small, quick and high
    'beg': (.20, [[(RING, .02, .64, .8), (RING, 2.37, .85, .78)], [(GIBBON, 4.29, .43, .84), (GIBBON, 4.92, .69, .8)], [(GIBBON, 5.79, .43, .82), (GIBBON, 6.4, .47, .8), (GIBBON, 7.1, .34, .78)],
                  [(GIBBON, 10.32, .5, .82), (GIBBON, 11.76, .4, .8)], [(GIBBON, 12.47, .53, .8), (GIBBON, 13.58, .45, .84)], [(GIBBON, 16.42, .55, .8), (GIBBON, 5.79, .43, .78)]]),
    'flee': (.26, [[(GIBBON, 2.53, 1.6, .85)], [(GIBBON, 15.01, 1.2, .82)], [(BABOON, 6.71, 1.1, .85)], [(400086, 6.38, 1.78, .86)]]),
    'held': (.24, [[(GIBBON, 14.25, .57, .82), (GIBBON, 18, .7, .8)], [(BABOON, 22.03, 1.06, .84)], [(BABOON, 23.33, .38, .84), (GIBBON, 13.58, .45, .78)], [(400084, 6.83, 1.45, .85)]]),
    'rage': (.28, [[(BABOON, 10, 2, .8)], [(BABOON, 24.57, 1.78, .8)], [(BABOON, 17.41, 1.67, .78)], [(397054, .2, .55, .75), (59834, 0, .5, .8)], [(400084, .59, 2.4, .8)], [(400085, 3.03, 2.6, .85)]]),
    'gun': (.26, [[(59834, 0, .5, .7), (BABOON, 19.68, 1.56, .8)], [(BABOON, 12.54, 1.05, .78)], [(392786, .31, .72, .75), (392786, 1.29, .62, .75)], [(400085, 7.55, 1.3, .82)]]),
    # when nothing's wrong
    'hello': (.18, [[(LAR, .03, 1, .85)], [(HOOT, 5.18, 1.7, .82)], [(400085, 1.44, 1.35, .9)], [(LEMUR, .22, 1.13, .95)], [(RING, 1.11, .44, .8)]]),
    'chat': (.16, [[(LEMUR, 1.71, 1.15, .95)], [(LEMUR, 4.17, .8, .9), (LEMUR, 5.4, .48, .95)], [(SIAMANG, .15, .5, .95), (SIAMANG, 1.1, .22, .95)], [(LEMUR, 14.51, .98, .92)], [(SIAMANG, 14.57, .26, .9), (SIAMANG, 15.15, .4, .9)],
                   [(LEMUR, 16.09, .7, .9)], [(332724, 1.17, .47, .95), (332724, 1.93, .44, .95)], [(LAR, 8.52, .75, .85)], [(VERVET, .32, .69, .9)], [(LAR, 5.18, 1.05, .9)]]),
    'nice': (.17, [[(LEMUR, 12.72, .9, 1)], [(RING, 3.82, .56, .8)], [(SIAMANG, 10.14, .47, 1), (SIAMANG, 11.22, .41, 1)], [(LAR, 3.63, .96, .9)]]),
    'wary': (.17, [[(LEMUR, 10.31, .93, .8)], [(332724, .54, .17, .8), (332724, 1.17, .47, .8)], [(VERVET, .32, .69, .72)], [(LEMUR, 20.18, .72, .78)]]),
    'shop': (.18, [[(LAR, 1.82, 1.2, .85)], [(LEMUR, .22, 1.13, .88), (LEMUR, 8.7, .43, .95)], [(400085, 1.44, 1.35, .84)], [(SIAMANG, 16.24, .27, .9), (SIAMANG, 16.74, .27, .9), (SIAMANG, 15.15, .4, .86)]]),
    'road': (.20, [[(LEMUR, 24.22, 1.96, .76)], [(BABOON, 12.2, .18, .75), (BABOON, 12.54, 1.05, .74)], [(354039, .65, 1.4, .85)], [(354039, 4.37, 2.2, .82)], [(HOOT, 1.65, 1.68, .75)], [(LEMUR, 10.31, .93, .7), (LEMUR, 21.37, .97, .72)]]),
}
_files = {}
def cut(i, at, long, rate):
    if i not in _files: _files[i] = sf.read(os.path.join(sys.argv[1], '%d.mp3' % i), always_2d=True)
    x, r = _files[i]; x = x[max(0, int((at - .02) * r)):int((at + long + .05) * r)].mean(1)
    to = int(RATE / rate); g = np.gcd(r, to); x = signal.resample_poly(x, to // g, r // g)
    x = signal.sosfilt(signal.butter(3, 130, 'high', fs=RATE, output='sos'), x)
    # What's under it is a zoo with visitors: what's quieter than the monkey goes.
    e = np.sqrt(np.convolve(x * x, np.ones(900) / 900, 'same')); x = x * np.clip((e / (e.max() + 1e-9) - .05) / .12, 0, 1)
    a, b = min(len(x), 300), min(len(x), 1500); x[:a] *= np.linspace(0, 1, a); x[-b:] *= np.linspace(1, 0, b); return x / (np.abs(x).max() + 1e-9)
total = 0
for s, (loud, takes) in TAKES.items():
    d = os.path.join(OUT, 'say_' + s); os.makedirs(d, exist_ok=True); long = []
    for f in glob.glob(os.path.join(d, 'say_*')): os.remove(f)
    for i, cuts in enumerate(takes):
        x = np.concatenate([np.concatenate([cut(*c), np.zeros(700)]) for c in cuts])
        x = np.tanh(x / np.sqrt(np.mean(x[np.abs(x) > .06] ** 2)) * loud) * .95
        b, _ = pack(x, RATE); total += len(b); long.append(len(x) / RATE); open(os.path.join(d, 'say_%s_%d.bytes' % (s, i + 1)), 'wb').write(b)
        if os.environ.get('WAV'): sf.write(os.path.join(os.environ['WAV'], '%s_%d.wav' % (s, i + 1)), x, RATE)
    print('%-7s %s' % (s, ' '.join('%.1f' % l for l in long)))
print('%d kB' % (total / 1024))
