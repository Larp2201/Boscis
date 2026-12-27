"""Saves what the TV in the lab shows, for the browser version: python3 -I tools/tv/feed.py <site folder>
The headset asks TikTok itself and always has the newest videos; a web page isn't allowed to, so it gets this (names, pictures, no videos)."""
import json, os, re, sys, urllib.request

WHO = "larpfx_"
out = os.path.join(sys.argv[1], "tv")


def get(url):
    with urllib.request.urlopen(urllib.request.Request(url, headers={"User-Agent": "Mozilla/5.0"}), timeout=20) as r:
        return r.read()


def value(text, name):
    at = text.index('"%s":' % name) + len(name) + 3
    return json.JSONDecoder().raw_decode(text, at)[0]


page = get("https://www.tiktok.com/embed/@" + WHO).decode("utf-8", "replace")
who, clips = value(page, "userInfo"), value(page, "videoList")
os.makedirs(out, exist_ok=True)
feed = {"userInfo": {"nickname": who["nickname"], "signature": who.get("signature", ""), "avatarThumbUrl": "tv/me.jpg"}, "videoList": []}
open(os.path.join(out, "me.jpg"), "wb").write(get(who["avatarThumbUrl"]))
for c in clips[:10]:
    if not re.fullmatch(r"\d+", c["id"]):
        continue
    open(os.path.join(out, c["id"] + ".jpg"), "wb").write(get(c["coverUrl"]))
    text = " ".join(w for w in c.get("desc", "").split() if not w.startswith("@"))  # nobody else's names
    feed["videoList"].append({"id": c["id"], "desc": text, "coverUrl": "tv/%s.jpg" % c["id"], "playAddr": "", "width": c.get("width", 0), "height": c.get("height", 0)})
json.dump(feed, open(os.path.join(out, "feed.json"), "w"))
print("the TV has", len(clips[:10]), "videos of", WHO)
