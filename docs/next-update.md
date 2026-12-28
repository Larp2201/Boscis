# v0.7: Larp's list (27 Dec)

Reference pictures and clips are for looking at only: never in the repo or the game.
Saving and testing happen on the branch; `main` only gets what's ready to be released.

## Asked for

1. **Polish everything with BlenderKit models** (the player's own model and what belongs to it are fine as they are).
   Only CC0 (repo and game are public), credited in `CREDITS.md`, no real brands or logos, thin enough for a Quest 2, our own materials.
   First: school, backrooms, Station Peel, hospital, train, Peel Land (carnival), Splash Banana, The Party. Doors for them are ready (`make_doors.py`). The airport lounge looks plain too.
2. **Hijack the plane** (Banana Air): in the air, hold A and it's yours. The cockpit is in the model already.
3. **Drone**: an ability, you fly it.
4. **Water Towers**: a map after the photo. Two round concrete tanks with ribs on tall pillars, a big one and a low wide one, green fence, road, a long low building, evening sun. You spawn on top of the tower; falling off kills you.
5. **Ray tracing setting**: nice light, reflections, everything. Greyed out on Quest 2 and any other headset that can't run it; fine on PC VR.
6. **Talent show**: do something on a stage, people or bots rate you. Standing still 0, a speech 3, singing 7, a magic trick 9.
7. **Particle accelerator**: a lab map, the main bit is the tube. Every 20 seconds it zaps: whoever is in the tube gets a mutation for 20 seconds; whoever is too near the spot where the particles collide explodes after 5 seconds.
8. **Beach** map (if there is none), with ice cream you can stick to people; it melts off after 10 seconds.
9. **Snowball fight** map.
10. **More items, easter eggs and everything.**
11. **Open world, sandbox version**: the island map in Sandbox, with your quests and the spawn gun.
12. **Open world, normal version: a quest line** (below). All islands two times bigger. The military base is a proper facility, and so is the PBI's.
13. **No needless writing in the maps** ("he is behind you" on a mirror and so on): done.

## Left over from v0.6 (published with these checks still failing)

- **The Bacteria's stab** (`Grabber.Stab`): never seen to work in a test. The first test aimed wrong; that's fixed, so now it shows whether the move itself works.
- Jumping on skis on the endless run: fine. The test looked for 0.27 s, but a jump may wait 0.35 s until you touch the snow.
- Harpoon, pirate chest and piano finisher: the tests were at fault and are fixed here, but haven't run since.

## The quest line

The whole plan, mission by mission: `docs/story.md`.

Larp has gone over it: `docs/story.md` counts. 32 missions, two endings, no honour system, friends play the gang members you've found.
Side missions (somebody asks for a sandwich or a vape: take them to the shop and buy one) give respect, and respect makes the shops cheaper.

Standing rules still count: bots make monkey noises, no voices (the line is text), nothing corny.

## Larp's list after playing v0.6 (27 Dec, evening): all of it in v0.7, finished before 29 December

How: code everything first, without test builds; then go through the whole game, everything, for bugs and for things that look bad.
Every update is meant to be bigger than the one before.

Wrong in v0.6:
1. One of the cave maps has holes in it.
2. In the cave, looking at the lab, the lab is dark. Put a flashlight at the caves.
3. Go near an instrument and it starts playing by itself, very fast.
4. No vehicle works in the open world.
5. The open world is really laggy. More performance everywhere on normal settings.
6. The arcade games don't work.
7. The TV is too loud.
8. Bundles can't be taken off again.
9. Some items don't show up for other players (flags, pyros).
10. Haircuts have to wrap round the head.
11. The pillars in the lab go into the mirror. Check positions everywhere.
12. No plain textures on things; real grass.

New:
13. Boats round the islands that players can drive.
14. Backrooms mode: you progress through the levels. More levels (look them up).
15. Ray tracing mode, performance mode, video and graphics settings; you say which headset you have and it sets everything, or you choose yourself.
16. The story (`docs/story.md`).
17. More maps for the War mode, and a general's map: like a 3D strategy game, and you can take part in the battles.
18. More weapons, more items.
19. Drones and the Water Towers (built already).
20. Graphics modes, on top of performance / normal: **Ray tracing** = detailed geometry, PBR textures, planar reflections, emissive bloom, volumetric fog, colour grading, and rain (greyed out on Quest 2). **Epic** = about half of that (PBR textures, bloom, colour grading).
21. Whatever nobody is looking at shouldn't be drawn, the open world first of all.
22. The planes and the airport models are bad (Larp, 27 Dec): make them again, properly (airliner, small plane, bomber, terminal, control tower, what stands around in the airport).

## Larp, 27 Dec, 22:30: scope is closed
Only what's already on the list, nothing invented on top (the only extra allowed: new monsters for the new backrooms maps). Quick.
Open world: don't flood the island with quests, just a couple of side missions here and there. The story shows one mission at a time.

Scrapped by Larp (27 Dec): the ray tracing setting and the talent show.

## Added by Larp, 27 Dec late evening
23. (scrapped by Larp: YouTube on the flame stick)
24. The third island is locked until you've beaten the story.
25. Small interactions around the open world.
26. A PC in every house you live in, with a desktop and a mouse you move. Programs with an icon and a name under it: `colour.exe` (paint brush: pick your colour), `mission-replay.exe` (play finished missions again), `cs2.exe` (says the file is corrupted, never opens). Wallpaper and the cs2 icon: drawn by Larp, `tools/textures/desktop/wallpaper.png` and `cs2.png`.
27. Anything else that fits, small.

28. (28 Dec) Correction to 26: the PC is not in every house but in every gang hideout of the story. Arc 1: the warehouse, an office PC. Arc 2: a better, black office PC. Arc 3 part 1: a dirty old one. Arc 3 part 2: the good (black) office PC. Story beaten: the gaming PC (the setup from the Duke Street flat).
29. Duke Street flats: every flat gets its own floor, and the sign over the door that says 2/2 becomes 2/3.
30. Going into each arc: a short film shot of the part of the island you're on, in bold text ARC 1 / ARC 2 / ARC 3: PART 1 / ARC 3: PART 2. Other fonts are allowed.
31. The diner map: fix it up a bit.
32. (28 Dec) The piano in the lab: the keys look weird and most of them are missing.
