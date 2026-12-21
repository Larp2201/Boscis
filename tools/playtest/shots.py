"""Turns the IMG lines in a playtest log back into pictures:  python3 tools/playtest/shots.py log.txt outfolder"""
import base64, collections, os, re, sys
parts = collections.defaultdict(dict)
for line in open(sys.argv[1], errors="ignore"):
    m = re.search(r"IMG (\S+) (\d+) (\S+)", line)
    if m and re.fullmatch(r"[\w-]+", m[1]): parts[m[1]][int(m[2])] = m[3]
os.makedirs(sys.argv[2], exist_ok=True)
for name, p in parts.items():
    open(os.path.join(sys.argv[2], name + ".jpg"), "wb").write(base64.b64decode("".join(p[k] for k in sorted(p))))
print(len(parts), "pictures")
