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
