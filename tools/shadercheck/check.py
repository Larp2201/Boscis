#!/usr/bin/env python3
"""Compiles every shader of the game without Unity (needs glslang-tools): finds typing mistakes, wrong types and names before a build does.
   python3 tools/shadercheck/check.py [name ...]"""
import os, re, subprocess, sys, tempfile, itertools
from concurrent.futures import ThreadPoolExecutor
here = os.path.dirname(os.path.abspath(__file__)); root = os.path.join(here, '../../Assets/Boscis/Resources/Shaders')
stub = open(os.path.join(here, 'Stub.hlsl')).read()

def passes(text):
    text = re.sub(r'//[^\n]*', '', text)
    common = '\n'.join(re.findall(r'HLSLINCLUDE(.*?)ENDHLSL', text, re.S))
    for body in re.findall(r'HLSLPROGRAM(.*?)ENDHLSL', text, re.S):
        yield common + '\n' + body

def jobs(name):
    text = open(os.path.join(root, name)).read()
    for n, body in enumerate(passes(text)):
        sets = []
        for line in re.findall(r'#pragma\s+(?:multi_compile|shader_feature)\w*\s+([^\n]*)', body):
            words = [w for w in line.split() if re.match(r'^_[A-Z]', w)]
            if words: sets.append(words)
        keys = [k for s in sets for k in s]
        want = [[], keys] + [[k] for k in keys]
        clean = re.sub(r'#include[^\n]*', '', re.sub(r'#pragma[^\n]*', '', body))
        for stage, short in (('vertex', 'vert'), ('fragment', 'frag')):
            m = re.search(r'#pragma\s+%s\s+(\w+)' % stage, body)
            if m:
                for k in want: yield name, n, short, m.group(1), k, clean

def run(job):
    name, n, short, entry, keys, body = job
    f = tempfile.NamedTemporaryFile('w', suffix='.hlsl', delete=False)
    f.write(''.join('#define %s 1\n' % k for k in keys) + stub + '\n#line 1\n' + body); f.close()
    out = subprocess.run(['glslangValidator', '-D', '-V', '--auto-map-bindings', '--auto-map-locations', '-S', short, '-e', entry, '-o', '/dev/null', f.name], capture_output=True, text=True)
    os.unlink(f.name)
    if out.returncode == 0: return None
    lines = [l for l in out.stdout.splitlines() if 'ERROR' in l][:4]
    return '%s pass %d %s %s\n    ' % (name, n, short, ' '.join(keys)) + '\n    '.join(l.replace(f.name, '') for l in lines) + '\n' + '\n'.join('      | ' + body.splitlines()[int(m.group(1)) - 1].strip()[:150] for m in [re.search(r':(\d+):', l) for l in lines] if m and 0 < int(m.group(1)) <= len(body.splitlines()))

names = sorted(f for f in os.listdir(root) if f.endswith('.shader') and (len(sys.argv) < 2 or f[:-7] in sys.argv[1:]))
todo = [j for n in names for j in jobs(n)]
with ThreadPoolExecutor(4) as pool: bad = [r for r in pool.map(run, todo) if r]
print('\n'.join(bad)); print('%d shaders, %d kinds, %d wrong' % (len(names), len(todo), len(bad)))
sys.exit(1 if bad else 0)
