#!/usr/bin/env python3
"""Makes Assets/Boscis/Resources/Sfx/<name>/*.bytes out of recordings that anybody may use (all CC0; see CREDITS.md).

    python3 -I tools/sounds/make_sounds.py <folder with the unpacked packs> [names...]

The folder holds: oga/<OpenGameArt pack>/..., bsb/<BigSoundBank id>.ogg, fire/<The Free Firearm Sound Library>/...
Loops go in Sfx/Loops.
Every sound is a list of takes; the game plays a different one each time. A take is one or more layers mixed together:
(file, options): at = seconds or "loud" (start at the loudest moment), hit = the n-th separate hit in the file, len, rate (0.5 = an
octave lower and twice as long), gain, low/high = filter in Hz, room = echo.
"""
import glob, os, sys
import numpy as np, soundfile as sf
from scipy import signal

RATE = 32000
SRC = sys.argv[1]
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/Boscis/Resources/Sfx')
rng = np.random.default_rng(5)

def find(name):
    if name.isdigit(): return os.path.join(SRC, 'bsb', name + '.ogg')
    pack, f = name.split('/')
    roots = {'mw': '100-cc0-metal-and-wood-sfx', 'v2': '100-cc0-sfx-2', 'v1': '100-cc0-sfx', 'crash': '75-cc0-breaking-falling-hit-sfx', 'rpg': '80-cc0-rpg-sfx',
             'c1': '80-cc0-creature-sfx', 'c2': '80-cc0-creture-sfx-2', 'z': 'zombies-sound-pack', 'm': 'monster-sound-pack-volume-1', 'punch': '37-hitspunches',
             'splat': '8-wet-squish-slurp-impacts', 'crunch': '5-break-crunch-impacts', 'gore': '2-wooden-squish-splatter-sequences', 'slime': '40-cc0-water-splash-slime-sfx',
             'bang': '25-cc0-bang-firework-sfx', 'sci': '50-cc0-sci-fi-sfx', 'ui': 'interface-sounds', 'sw': '51-ui-sound-effects-buttons-switches-and-clicks', 'loop': '30-cc0-sfx-loops',
             'jing': '85-short-music-jingles', 'door': 'door-open-door-close-set', 'dark': 'dark-ambiences', 'dung': 'loopable-dungeon-ambience', 'wind1': 'wind1', 'steps': 'different-steps-on-wood-stone-leaves-gravel-and-mud',
             'moan': 'ghost-monster-voice-moaning-growling', 'gb': 'ghost-breath', 'gh': 'ghost', 'hb': 'heartbeat-sounds', 'hb1': 'heartbeat-single-sound', 'scr': 'horror-scream1',
             'steam': 'steam-release-sounds', 'far': 'muffled-distant-explosion', 'syn': 'synthesized-explosion', 'cas': '54-casino-sound-effects-cards-dice-chips'}
    base = os.path.join(SRC, 'fire') if pack == 'fire' else os.path.join(SRC, 'oga', roots[pack])
    hits = [p for p in glob.glob(glob.escape(base) + '/**/*', recursive=True) if os.path.isfile(p) and not os.path.basename(p).startswith('._')
            and os.path.basename(p).split('.')[0].replace('sfx100v2_', '').replace('bfh1_', '').replace('qubodup-', '').lower() == f.lower()]
    if not hits: raise SystemExit('no recording called ' + name)
    return sorted(hits)[0]

def load(name):
    x, r = sf.read(find(name), always_2d=True)
    x = x.mean(1)
    if r != RATE:
        g = np.gcd(int(r), RATE)
        x = signal.resample_poly(x, RATE // g, int(r) // g)
    return x

def level(x, ms=8):
    n = max(1, int(RATE * ms / 1000))
    return np.sqrt(np.maximum(np.convolve(x * x, np.ones(n) / n, 'same'), 0))

def hits(x):
    """Where separate hits start."""
    e = level(x, 15); on = e > e.max() * 0.16; out = []; quiet = 1 << 30
    for i in range(0, len(x), 160):
        if on[i]:
            if quiet > RATE * 0.09: out.append(i)
            quiet = 0
        else: quiet += 160
    return out

def fade(x, a=0.002, b=0.03):
    n, m = min(len(x), int(a * RATE) + 1), min(len(x), int(b * RATE) + 1)
    x = x.copy(); x[:n] *= np.linspace(0, 1, n); x[-m:] *= np.linspace(1, 0, m) ** 1.5
    return x

def layer(name, at=None, hit=None, len_=None, rate=1.0, gain=1.0, low=None, high=None, room=0.0, late=0.0, trim=True, back=False, **kw):
    x = load(name)
    if hit is not None:
        h = hits(x); i = max(0, h[min(hit, len(h) - 1)] - int(0.004 * RATE)); x = x[i:]
    elif at == 'loud':
        i = max(0, int(np.argmax(level(x, 60))) - int(0.08 * RATE)); x = x[i:]
    elif at is not None: x = x[int(at * RATE):]
    elif trim:
        e = level(x); on = np.nonzero(e > e.max() * 0.05)[0]; x = x[max(0, on[0] - 60):on[-1] + int(0.05 * RATE)]
    if len_ is not None: x = x[:int(len_ * RATE)]
    if back: x = x[::-1]
    if rate != 1.0: x = signal.resample(x, max(8, int(len(x) / rate)))
    if low: x = signal.sosfilt(signal.butter(2, low, 'low', fs=RATE, output='sos'), x)
    if high: x = signal.sosfilt(signal.butter(2, high, 'high', fs=RATE, output='sos'), x)
    x = fade(x, 0.0015 if len_ is None or len_ < 1.2 else 0.03, min(0.25, len(x) / RATE * 0.35))
    x = x / (np.abs(x).max() + 1e-9) * gain
    if room > 0:
        n = int(room * RATE); tail = rng.standard_normal(n) * np.exp(-np.arange(n) / RATE * 6.5 / room)
        tail = signal.sosfilt(signal.butter(1, [160, 3200], 'band', fs=RATE, output='sos'), tail)
        w = signal.fftconvolve(x, tail); w *= 0.4 / (np.abs(w).max() + 1e-9) * gain
        w[:len(x)] += x; x = w
    if late: x = np.concatenate([np.zeros(int(late * RATE)), x])
    return x

def take(layers, loud=0.2, longest=4.0):
    parts = [layer(n, len_=o.get('len'), **{k: v for k, v in o.items() if k != 'len'}) for n, o in layers]
    x = np.zeros(max(len(p) for p in parts))
    for p in parts: x[:len(p)] += p
    x = x[:int(longest * RATE)]
    x = signal.sosfilt(signal.butter(1, 32, 'high', fs=RATE, output='sos'), x)
    # The same loudness for everything, then round off what sticks out.
    x *= loud / (level(x, 60).max() + 1e-9)
    x = np.tanh(x * 1.05) / 1.05
    m = np.abs(x).max()
    if m > 0.97: x *= 0.97 / m
    return fade(x, 0.001, 0.03)

def loop(name, at, length, over=0.6, rate=1.0, loud=0.12, low=None, high=None, extra=None):
    """A piece that goes round and round: its end is faded into its start."""
    n, m = int(length * RATE), int(over * RATE)
    x = load(name)[int(at * RATE):]
    if rate != 1.0: x = signal.resample(x[:int((n + m) * rate) + 9], n + m + 9)
    if low: x = signal.sosfilt(signal.butter(2, low, 'low', fs=RATE, output='sos'), x)
    if high: x = signal.sosfilt(signal.butter(2, high, 'high', fs=RATE, output='sos'), x)
    if len(x) < n + m: raise SystemExit('%s is too short for a loop of %.1f s' % (name, length))
    x = x[:n + m]
    # Even out: a loop that gets louder and softer gives itself away.
    e = level(x, 700); x = x / (e / e.mean() * 0.7 + 0.3)
    k = np.sin(np.linspace(0, np.pi / 2, m))
    y = x[:n].copy(); y[:m] = x[:m] * k + x[n:n + m] * k[::-1]
    y *= loud / (np.sqrt((y * y).mean()) + 1e-9)
    return np.tanh(y)

def one(*names, **o): return [[(n, dict(o))] for n in names]
L = lambda n, **o: (n, o)

SOUNDS = {
    # everyday
    'click': one('ui/click_001', 'ui/click_002', 'ui/click_003', len=0.12, loud=0.12),
    'key': [[L('sw/%s' % a, len=0.1, rate=r), L('ui/%s' % b, len=0.08, gain=0.5, rate=0.7)] for a, b, r in (('click1', 'click_002', .8), ('click2', 'click_003', .85), ('click3', 'click_001', .8), ('click4', 'click_002', .9), ('click5', 'click_003', .8))],
    'hit': one('punch/hit10', 'punch/hit12', 'punch/hit15', 'punch/hit17', 'punch/hit18', 'punch/hit31', len=0.35),
    'splat': [[L('splat/impactsplat0%d' % i, len=0.8), L('slime/slime_%02d' % s, gain=0.5, late=0.05), L('punch/hit%d' % h, gain=0.5, low=900)] for i, s, h in ((1, 3, 26), (2, 8, 28), (3, 10, 29), (6, 13, 27))],
    'rip': [[L('crunch/impactcrunch0%d' % c, len=0.8, gain=0.9), L('splat/impactsplat0%d' % s, gain=0.7, late=0.12), L('slime/slime_%02d' % q, gain=0.6, late=0.3)] for c, s, q in ((2, 4, 3), (3, 5, 6), (5, 1, 11), (1, 6, 14))]
           + [[L('gore/crack12', hit=0, len=0.9), L('splat/impactsplat02', gain=0.6, late=0.2)]],
    'coin': one('rpg/item_coins_01', 'rpg/item_coins_02', 'rpg/item_coins_03', loud=0.13),
    'door': [[L('door/DoorOpen0%d' % i, len=1.6), L('mw/metal_slam_01', gain=0.35, rate=0.7)] for i in (1, 3, 5)],
    'rumble': [[L('1022', at='loud', len=2.6, rate=0.7, low=700), L('far/NenadSimic%20-%20Muffled%20Distant%20Explosion', len=2.5, gain=0.6)]],
    'step': one('v2/footstep_01', 'v2/footstep_02', 'crash/hit_08', 'crash/hit_06', len=0.3, low=2600, loud=0.14),
    'power': [[L('rpg/spell_01'), L('rpg/spell_fire_07', gain=0.6)], [L('rpg/spell_02'), L('rpg/spell_fire_05', gain=0.6)]],
    'bell': one('v1/bell_01', 'v1/bell_02', 'v1/bell_03', len=1.6, loud=0.13),
    'squeak': one('mw/wood_squeak_01', 'mw/wood_squeak_02', rate=0.8, loud=0.12),
    'win': one('jing/jingles_STEEL10', 'jing/jingles_SAX02', 'jing/jingles_PIZZA10', loud=0.15),
    'lose': one('jing/jingles_SAX07', 'jing/jingles_PIZZA14', 'jing/jingles_STEEL07', loud=0.15),
    'splash': one('slime/splash_02', 'slime/splash_05', 'slime/splash_07', 'slime/splash_11'),
    'torch': one('sw/switch1', 'sw/switch7', 'sw/switch13', len=0.15, loud=0.1),
    # hands on things
    'tap_hard': one('punch/hit22', 'crash/hit_08', 'punch/hit21', 'mw/wood_hit_05', len=0.16, loud=0.13),
    'tap_wood': one('crash/wood_hit_01', 'crash/wood_hit_03', 'mw/wood_hit_07', 'mw/wood_hit_08', 'mw/wood_hit_09', len=0.2, loud=0.13),
    'tap_metal': one('crash/metal_hit_02', 'crash/metal_hit_04', 'crash/metal_hit_05', 'mw/metal_sheet_05', len=0.3, loud=0.11),
    'tap_soft': one('steps/leaves01', 'steps/leaves02', 'steps/gravel', hit=0, len=0.22, loud=0.09) + one('steps/mud02', hit=1, len=0.22, loud=0.09),
    # mining: metal on stone, then crumbs
    'pick': [[L('mw/hammer_0%d' % h, rate=0.85), L('mw/metal_hit_0%d' % m, gain=0.4), L('crash/rock_hit_01', gain=0.9, rate=0.7), L('crash/rock_falling_0%d' % r, gain=0.3, late=0.07), L('crash/hit_08', gain=0.6, rate=0.8)]
             for h, m, r in ((1, 4, 4), (2, 5, 5), (3, 2, 8), (4, 1, 9), (1, 5, 7))],
    'rockbreak': [[L('crash/rock_breaking_0%d' % b, rate=0.75), L('crash/rock_falling_0%d' % f, gain=0.7, late=0.1), L('rpg/stones_0%d' % s, gain=0.5, late=0.25)] for b, f, s in ((1, 1, 1), (3, 3, 3), (1, 9, 2), (3, 1, 4))],
    'pebble': one('crash/rock_falling_04', 'crash/rock_falling_05', 'crash/rock_falling_06', 'crash/rock_falling_08', 'crash/rock_falling_02', loud=0.13),
    # guns: one recording per gun
    'shot': one('fire/A_42P', 'fire/F_47P', 'fire/R_35P', hit=0, len=0.9, loud=0.3),
    'shot_revolver': one('fire/S_14P', 'fire/V_22P', hit=0, len=1.1, loud=0.32),
    'shot_minigun': one('fire/C_28P', 'fire/D_32P', 'fire/U_14P', hit=0, len=0.32, loud=0.26),
    'shot_shotgun': one('fire/H_21P', 'fire/O_21P', 'fire/O_17P', hit=0, len=1.3, loud=0.34),
    'bigshot': one('fire/B_24P', 'fire/L_17P', 'fire/M_21P', hit=0, len=1.7, loud=0.34),
    'launch': [[L('sci/rocket_01', len=1.2), L('bang/cannon_0%d' % i, gain=0.9)] for i in (2, 4)],
    'pew': one('sci/shoot_01', 'sci/shoot_02', len=0.3, loud=0.15),
    'boom': [[L('v1/explosion', len=1.8), L('syn/synthetic_explosion_1', gain=0.8, len=2.2), L('crash/rock_falling_01', gain=0.2, late=0.4)],
             [L('bang/cannon_05', rate=0.6), L('far/NenadSimic%20-%20Muffled%20Distant%20Explosion', len=2.4), L('crash/falling_04', gain=0.25, late=0.35)],
             [L('sci/explosion_01', len=2.0), L('bang/bang_03', rate=0.6), L('crash/rock_falling_03', gain=0.25, late=0.3)]],
    # the roulette gun: hammer back, cylinder spun, over the felt to the next one
    'cock': [[L('rpg/lock_01', len=0.25), L('sw/switch22', len=0.12, gain=0.7, late=0.09)], [L('rpg/lock_03', len=0.25), L('sw/switch22', len=0.12, gain=0.7, late=0.11)]],
    'whirr': [[L('cas/chip-lay-%d' % n, len=0.05, rate=1.35, gain=1 - 0.045 * k, late=0.028 * k + 0.0019 * k * k) for k in range(17)] for n in (1, 2)],
    'slide': [[L('cas/card-slide-%d' % i, rate=0.42, gain=1), L('cas/chips-collide-%d' % j, len=0.2, gain=0.25, rate=0.7, late=0.45)] for i, j in ((1, 1), (4, 2), (6, 3))],
    'empty': [[L('rpg/lock_02'), L('1988', gain=0.7, late=0.05)], [L('sw/switch22', len=0.15)]],
    'laser': one('1758', '1759', 'sci/retro_laser_01', loud=0.15),
    'slam': [[L('c2/stomp_01', rate=0.7), L('bang/cannon_02', gain=0.6, rate=0.7), L('crash/rock_falling_0%d' % r, gain=0.35, late=0.12)] for r in (1, 3)],
    # monsters
    'growl': one('z/zombie-16', 'z/zombie-17', 'z/zombie-18', 'z/zombie-21', rate=0.85),
    'growl_Brute': [[L('c2/roar_0%d' % i, rate=0.55), L('c1/monster_04', rate=0.6, gain=0.5)] for i in (4, 5, 6)],
    'growl_Crawler': [[L('c2/bug_10', rate=0.5), L('c2/bug_05', rate=0.6, late=0.3)], [L('c2/monster_16', rate=0.6), L('c2/bug_08', rate=0.5, gain=0.6)], [L('m/Monster-2', rate=0.8)]],
    'growl_Statue': [[L('rpg/item_stone_03', rate=0.4), L('crash/rock_falling_03', rate=0.6, gain=0.5)], [L('rpg/stones_02', rate=0.45)], [L('0580', at='loud', len=1.6)]],
    'growl_Mimic': one('c1/troll_01', 'c1/troll_02', 'c2/human_03', 'c2/human_05', rate=0.6, room=0.5),
    'growl_Wilt': [[L('3205', at='loud', len=1.0, rate=0.6), L('c1/breath', rate=0.4, gain=0.7)], [L('mw/wood_misc_03', rate=0.35), L('gb/ghostbreath', at='loud', len=1.2, gain=0.5)]],
    'growl_OreGolem': [[L('crash/rock_falling_01', rate=0.5), L('rpg/creature_roar_03', rate=0.55)], [L('rpg/stones_01', rate=0.45), L('c2/roar_05', rate=0.45)]],
    'growl_Swarm': [[L('0822', at=1.0, len=1.3)], [L('0822', at=20.0, len=1.1, rate=1.2), L('c2/bug_12', gain=0.5)]],
    'growl_BunBun': [[L('c1/cute_05', rate=0.7), L('m/Monster-1', rate=0.7, late=0.35)], [L('c1/cute_09', rate=0.65), L('c2/monster_13', rate=0.6, late=0.4)]],
    'growl_Hollow': one('moan/GhostMoan01', 'moan/GhostMoan05', high=90, len=2.4, room=0.7) + one('gh/ghost', rate=0.8),
    'growl_Gnash': [[L('c2/monster_19', rate=0.6), L('c1/roar_02', rate=0.6)], [L('c2/monster_20', rate=0.7), L('c1/eat_04', rate=0.6, gain=0.6)], [L('c1/monster_07', rate=0.5), L('c2/monster_17', rate=0.7)]],
    'growl_Umbra': [[L('gb/ghostbreath', rate=0.7, len=2.2), L('moan/GhostMoan03', len=3.0, gain=0.7)], [L('3256', at='loud', len=1.6, rate=0.6), L('moan/GhostMoan04', len=2.6, gain=0.7)]],
    'scream': one('c1/scream_01', 'c1/scream_02', rate=0.72, room=0.5) + one('1662', len=1.9),
    'jumpscare': [[L('scr/scream_horror1_0', at='loud', len=1.7), L('bang/cannon_01', rate=0.55), L('v1/gong_01', rate=0.5, gain=0.5, len=1.5)], [L('c2/monster_19', rate=0.8), L('c1/scream_01', rate=0.6), L('bang/cannon_03', rate=0.5), L('v1/gong_02', rate=0.45, gain=0.6, len=1.5)]],
    'heart': one('hb1/heartbeat', low=400),
    'whisper': one('3255', at='loud', len=2.2, loud=0.1, room=0.5) + one('3256', at='loud', len=2.2, loud=0.1, room=0.5) + one('3255', at=2.0, len=2.0, loud=0.1, room=0.5) + one('3256', at=6.0, len=2.0, loud=0.1, room=0.5),
    'creak': one('3205', '3206', '3208', at='loud', len=1.9, loud=0.13, room=0.6) + one('3207', at=2.4, len=2.2, loud=0.13, room=0.6),
    'bang': [[L('v1/slam_0%d' % i, room=1.1, rate=0.8), L('mw/wood_slam_0%d' % w, gain=0.6, rate=0.7)] for i, w in ((1, 1), (3, 3), (5, 4))] + [[L('0103', at='loud', len=1.6, room=0.8)]],
    'sting': [[L('v1/gong_01', rate=0.42, len=1.4), L('dark/ambience-3', at='loud', len=2.6, gain=0.6)], [L('v1/gong_02', rate=0.38, len=1.4), L('3545', at='loud', len=2.4, gain=0.5, rate=0.7)]],
    'laugh': one('0475', '2093', rate=0.8, len=2.4, room=0.7, loud=0.12),
    'drip': one('1384', '1385', '1387', hit=1, len=0.6, loud=0.09, room=0.7) + one('1384', '1387', hit=4, len=0.6, loud=0.09, room=0.7),
    'blooddrip': one('slime/slime_04', 'slime/slime_16', 'slime/splash_09', 'slime/bubble_02', len=0.2, loud=0.07),
}
LOOPS = {
    'engine': dict(name='0966', at=20, length=3, over=0.5, low=5000),
    'jetloop': dict(name='loop/noise_02', at=0.2, length=2.5, low=2600, over=0.4),
    'drone': dict(name='dung/dungeon_ambient_1_0', at=40, length=14, over=2.0, rate=0.6, low=1200),
    'wind': dict(name='wind1/wind2', at=5, length=10, over=2.0),
    'hum': dict(name='2118', at=1, length=4, over=0.8, loud=0.08),
    'cave': dict(name='dung/dungeon_ambient_1_0', at=1, length=14, over=2.0),
}

STEPS = [7, 8, 9, 10, 11, 12, 13, 14, 16, 17, 19, 21, 23, 25, 28, 31, 34, 37, 41, 45, 50, 55, 60, 66, 73, 80, 88, 97, 107, 118, 130, 143, 157, 173, 190, 209, 230, 253, 279, 307, 337, 371, 408, 449, 494, 544, 598, 658, 724, 796, 876, 963,
         1060, 1166, 1282, 1411, 1552, 1707, 1878, 2066, 2272, 2499, 2749, 3024, 3327, 3660, 4026, 4428, 4871, 5358, 5894, 6484, 7132, 7845, 8630, 9493, 10442, 11487, 12635, 13899, 15289, 16818, 18500, 20350, 22385, 24623, 27086, 29794, 32767]
MOVE = (-1, -1, -1, -1, 2, 4, 6, 8)

def pack(x, rate):
    """IMA ADPCM, four bits a sample: how fast, how many, then the samples (Sfx.Unpack reads it). Also gives back what it will sound like."""
    want = np.clip(x * 32767, -32768, 32767).astype(int).tolist(); at = step = 0; codes = []; heard = []
    for w in want:
        s = STEPS[step]; d = w - at; c = 0
        if d < 0: c = 8; d = -d
        if d >= s: c |= 4; d -= s
        if d >= s >> 1: c |= 2; d -= s >> 1
        if d >= s >> 2: c |= 1
        m = (s >> 3) + (s if c & 4 else 0) + (s >> 1 if c & 2 else 0) + (s >> 2 if c & 1 else 0)
        at = max(-32768, min(32767, at - m if c & 8 else at + m)); step = max(0, min(88, step + MOVE[c & 7]))
        codes.append(c); heard.append(at)
    if len(codes) & 1: codes.append(0)
    c = np.array(codes, 'u1'); return np.array([rate, len(want)], '<i4').tobytes() + (c[0::2] | c[1::2] << 4).tobytes(), np.array(heard) / 32768

def save(name, takes):
    d = os.path.join(OUT, name); os.makedirs(d, exist_ok=True)
    for f in os.listdir(d): os.remove(os.path.join(d, f))
    size = 0; off = []
    for i, x in enumerate(takes):
        b, y = pack(x, RATE); size += len(b); off.append(10 * np.log10((x * x).mean() / (((x - y) ** 2).mean() + 1e-12)))
        with open(os.path.join(d, '%s_%d.bytes' % (name, i + 1)), 'wb') as f: f.write(b)
    print('%-14s %d takes  %s s  %d kB  noise -%d dB' % (name, len(takes), '/'.join('%.1f' % (len(x) / RATE) for x in takes), size / 1024, min(off)))

want = sys.argv[2:]
for n, takes in SOUNDS.items():
    if want and n not in want: continue
    save(n, [take([(f, {k: v for k, v in o.items() if k != 'loud'}) for f, o in t], loud=next((o['loud'] for _, o in t if 'loud' in o), 0.2)) for t in takes])
for n, o in LOOPS.items():
    if want and n not in want: continue
    y = signal.resample_poly(np.tile(loop(**o), 3), 441, 640); n3 = len(y) // 3; y = y[n3:n3 * 2]      # 22050 a second, still going round
    os.makedirs(os.path.join(OUT, 'Loops'), exist_ok=True)
    with open(os.path.join(OUT, 'Loops', n + '.bytes'), 'wb') as f: f.write(pack(y, 22050)[0])
    print('%-14s loop  %.1f s  %d kB' % (n, len(y) / 22050, len(y) / 2048))
