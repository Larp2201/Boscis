"""Looks for a key that stands twice in one list of the code (new Dictionary { { key, ... } }). It compiles, but the game doesn't start."""
import glob, re, sys

bad = 0
for path in sorted(glob.glob('Assets/Boscis/**/*.cs', recursive=True)):
    src = open(path, encoding='utf-8').read()
    for m in re.finditer(r'new (?:Sorted)?Dictionary<[^;{}()]*>\s*(?:\([^()]*\))?\s*\{', src):
        i, depth, seen = m.end(), 1, {}
        while i < len(src) and depth:
            ch = src[i]
            if ch == '"' or ch == "'":
                j = i + 1
                while src[j] != ch: j += 2 if src[j] == '\\' else 1
                i = j + 1
                continue
            if src.startswith('//', i): i = src.index('\n', i); continue
            if ch == '{':
                depth += 1
                if depth == 2:
                    k = re.match(r'\{\s*("(?:[^"\\]|\\.)*"|\'(?:[^\'\\]|\\.)*\'|[\w.]+)\s*,', src[i:i + 200])
                    if k:
                        line = src.count('\n', 0, i) + 1
                        if k.group(1) in seen:
                            print(f'{path}:{line}: error: key {k.group(1)} is already on line {seen[k.group(1)]}'); bad = 1
                        seen[k.group(1)] = line
            elif ch == '}': depth -= 1
            i += 1
sys.exit(bad)
