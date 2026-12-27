# For the update after v0.6 (if there is one)

What Larp asked for, not for v0.6:

- **Models from BlenderKit** (blenderkit.com, a Blender add-on with a big library): use good ones from there instead of building everything ourselves.
  - Check the licence of every model first. The repo is public and the models are in it as FBX, so only take the ones marked CC0 (the same rule as for everything else) and put them in `CREDITS.md`.
    "Royalty free" ones: read the licence before using any, it probably doesn't allow putting the file itself online.
  - No real brands or logos, and mind the triangles: it has to run on a Quest 2.

- **Hijack the plane** (Banana Air): in the air, hold A as a passenger and it's yours to fly; police stars, everybody aboard hears about it, a new plane comes later.
  The cockpit (stick, dials, windscreen) is in the model already (`Airliner` in `tools/blender/make_island.py`).
- **Polish eight maps** with real models: school, backrooms, Station Peel, hospital, train, then Peel Land, Splash Banana and The Party.
  Doors for them are ready: `SchoolDoor`, `PushDoor`, `WardDoor` (`tools/blender/make_doors.py`, hung with `SwingDoor.Hang`).
- Larp's own list: still to come.

Seen on the way, could be nicer:

- The airport lounge looks plain.
