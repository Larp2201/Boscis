# Boscis v0.5: Larp's list (Update 1 approved)

Larp, 2026-12-23: "dont make it yet we plan rn then i tell you when to start making it". Wanted "for the morning". VR first.

## Asked for
1. Bugs: in roulette you drift backwards for ever; somewhere in the cave you fall off the map (a tester found it, place unknown).
2. Planes and real landmarks. No twin towers, nothing that looks like them.
3. Better animations. The monsters that are "not scary and stick like" (about 2, not named).
4. No text on jumpscares. Votes and settings (not said yet what's wrong).
5. Voices for the bots only: "please, no" when you hurt them. Larp suggested Fish Audio.
6. Headshots kill in one. Rip people in half from top to bottom ("vertically not horizontally right now"). Cheese gore mode.
7. Throw people, and they splat.
8. "when you pick someone up there arms spin about rapidly": not clear if that's a wish or a bug.
9. Fix explosions.
10. A better story. (Honour like in RDR2: NOT in this update, Larp said on 23 December: "that comes next update when i planned it".)

## Found so far (not proven in the game)
- Drift: `Freeze(true)` only stops `GorillaMover`; `PlayerRig.FixedUpdate` brakes only when no hand touches anything, and with frozen hands on the table nothing stops the body.
- Text on jumpscares: `Hud("You got caught!...")` / `Hud("Caught!...")` in `Modes.cs`, at the same moment as `Dread.Jump`.
- Arms: `NetThing.Struggle` swings a held bot's arms.
- Explosions: `Gore.Boom` is glowing chips, dust and a flash.
- Voices: Fish Audio's free plan is for personal, non-commercial use, its paid API allows more. Chatterbox (Resemble AI) is MIT and can be downloaded here; how fast and how good it is without a graphics card isn't tried yet. Neither is CC0: needs Larp's yes, and a line in `CREDITS.md`.

## Added later that evening
11. Only bots left in a round: a vote to end the match.
12. Hollow is the stick-figure one: new model. Ore Golem: scarier, and only in the Mineshaft. Gnash (the mine under the lab): a bit slower.
13. "do what you did to the school to every other map".
14. Blackout: you see more. Every 30 seconds everybody but the monster shows up blue through walls.
15. PvP bots "have AIMBOT": make them miss like people do.
16. Loading: no Unity logo, but a pixelated proboscis head that changes style about every 70 ms, like a glitch.
17. Remove the finishers.
18. Music with an option: a bass-boosted song like "Them Changes" when you die, calm music in the background, scary cave music in the caves. "dont use copyrighted songs".

## My calls (Larp can say no)
- "Them Changes" and Minecraft's music are copyrighted: everything gets made from scratch, in that mood.
- The glitching head keeps the same brightness: 14 bright flashes a second can set off seizures, above all in a headset.
- Everybody sees the blue pings, so who doesn't ping is the monster.
- Held people flail their arms wildly and funnily, unless Larp says it was a bug report.
- Statue stays as it is: only Hollow was named.
- Bots now roll dice for a hit and then always hit the middle (`RunnerBot.Fight`): give them real spread, and time to notice you.

## Proposed split
- Update 1 (overnight): bugs, aim, end vote, no finishers, Blackout, jumpscare text, explosions, headshots, throwing, ripping top to bottom, cheese, Hollow, Golem, Gnash, loading head, music, bot voices.
- Update 2: every map rebuilt like the school, planes and landmarks, animations, story.

## Added after that
19. The settings vote gets: can NPCs fight back or not.
20. NPCs do random things, have expressions, and their eyes move to look at you. Shoot one: it looks sad and says something like "you don't have to do this". If they may fight back: punch one and it punches back or rips your arm off, and 20 percent of the time it pulls a handgun and shoots.
21. Vehicles: go-kart, skateboard, plane, e-bike, e-scooter.
22. Maps: Eiffel Tower, some place in New York, Duke Street in Glasgow, and one more of our choice.
23. Football stadium map and a football mode: boots instead of hands, played like VRFS.
24. Skiing mode: hands turn into skis, trigger to go forward, a big map, a button that teleports you to the top of a mountain, a vote for a randomly made path that never ends, and unnecessarily fast.

## My calls on those (Larp can say no)
- New York = Times Square, with made-up adverts. No planes on that map.
- The one more = the pyramids in Egypt.
- Skiing: a setting that darkens the edges of your view at high speed, against feeling sick. Speed itself stays silly.
- No real brands, club badges or logos.

## Split in three (replaces the one above)
- Update 1: as above, plus 19 and 20 (they need the voices anyway).
- Update 2: vehicles, the four new maps, every old map rebuilt like the school.
- Update 3: football, skiing, animations, story.

## Go-ahead
Larp, 2026-12-23 ~21:55 UTC: "good, yeah like always focus on vr, dont let pc bugs stop you... no what js remove the pc and mobile versions, start now and publish and when your halfway done and done a feature send me a pic of it, and if you adding new models send me pics, send me a lot of pics but not too many". So: Update 1 gets built and published (Quest + VR in the browser) if every test passes. Players lose the PC and phone versions; the keyboard stays only as the way in for the automatic tests.

## Added while Update 1 was being built
25. Make the jumpscares themselves better, not only without text.
26. A setting that turns PvP off in the lobby, so players can't rip your head off.
27. Regenerate faster. Ripping a head off kills.

## One update after all
Larp, while it was being built: "do everything in this one update, we have like 10-15 hours dont worry". So Updates 1, 2 and 3 go out together, when everything is in and every test passes. Something that isn't good enough by then: tell Larp before publishing without it.

## Added while building (23 December, late evening)
- The Mimic's arms are wrong in the menus.
- Pictures of what Bun-Bun and the Mimic look like transformed.
- Bun-Bun: a way to turn back into a bunny.
- Website menu: black background, half see-through liquid glass buttons, the glitching proboscis head from the loading screen big behind them. Preview as an artifact.
- Sandbox: a vote (DESTRUCTION on/off) so buildings can be blown up. A shot knocks a chunk out of a wall; blowing up a house brings it down in chunks: not square, not too big. Must run on a Quest 2 without big frame drops (cap the loose chunks, only rebuild the wall that was hit). Planes never damage buildings (my call, told Larp).
  Plan: a hit box is cut into uneven convex cells around the hit (small near it, big far away); cells in the blast fly off as chunks, the rest becomes one mesh; its triangles are blanked out in the melted map piece (Stills). What has nothing under it any more falls too.
- Sandbox can be played on every map, new and old (planes not on the New York map).
- Town: a skate park. E-bike and e-scooter: wheelies. Skateboard: tricks. A raceway map for the go-karts.
- Better models for the plane, the go-kart and the bike (it's an E-bike).
- The e-bike should look like a Sur-Ron: an electric dirt bike (no logos).
- Gore: a limb stretches a little before it comes off, like a cheese pull, but faster.

## Added 2026-12-23, 23:00: the roadman bundle (first bundle)
Larp: "first bundle, roadman bundle it will be on display in a reworked shop, you take a elevator to a shopping center, you can buy guns for
your enventory in the lab, then the bundle will be on display, it will be free for now you get a free weapon, a knife, you get a puffer jacket
with a monterex logo, but change up the logo a bit, you get a balaclava, with a nose hole, on town lets a day and night cycle 4 min day 4 min night,
at night roadman monkeys go about, you also get the vehicle ability you choose wether it spawns a surron or a e scooter for 20 seconds in a game"
- Lift in the lab down to a shopping centre (the reworked shop): a gun shop (bought guns are kept: your inventory in the lab), masks, pickaxes, the bundle on a stand.
- Bundle, free: knife, puffer jacket (made-up brand and logo, "MONKEREX" with a banana, not the real one), balaclava with a hole for the nose, vehicle ability.
- Vehicle ability: choose e-bike or e-scooter; spawns under you for 20 seconds in a game.
- Town: 4 min day, 4 min night; at night roadman monkeys walk about (puffer, balaclava).
- Bundle also has a goggle beanie: two round lenses on the front, "PT COMPANY" on it, in black, white and grey (you pick the colour).
  Larp's picture: thick ribbed knit, ribs running together at the top, a high fold-up cuff; two big egg-shaped glossy black lenses (pointed ends towards
  the middle) with dark chrome rims on the cuff; small white serif print at the top of the lens on the right of the picture.

## Added 2026-12-23, late evening
- Better gun models (all of them) and more weapons ("also please make the gun models better and add more weapons"). The new ones are also sold in the gun shop.
- Shooting: no yellow line any more; a bang and a small muzzle flash at the end of the gun.
- Sniper easier to control: grab the barrel with your other hand and the aim (your hands' movement) slows down, so you hit from far away.
- Golden revolver: a straight handle.
- **Siege** (like the well-known one, own names, no logos), attackers against defenders, on any map:
  - Bomb: attackers find and disarm the bombs, defenders stop them.
  - Hostage: defenders hide a hostage first; attackers find them and take them to a safe spot. Attackers can rappel up and down walls.
- **Agent mode**: blend in with the monkeys, suppressed guns.
- **Helper of the monster** (variant of Be The Monster): work with the monster, ping where monkeys are or taze them.
- Website first, before everything else (asked 2026-12-24 just after midnight). Wanted ready for 3 pm on 24 December; more ideas may come.
- **Late addition (23:31):** make the PC (the lab's computer) smaller; on small gadgets (keyboard, the piano/marimba, buttons) let players use their FINGERS.

## Added on 24 December, at night
- Duke Street again, from Larp's own recording, only the main bit (Dunya to Lidl), shop names changed as little as possible, **modelled in Blender**, and not so many cars.
- Revolver handle: straight with a tiny bit of curve (done).
- Asked for a Blender polish of every map, the lab, the shop, cosmetics and monsters, then took it back: "i dont mean polish everything, just try get it out by 3".
  **So: out by 3 pm UK time comes first.** Order: Duke Street, broken things, missing features, tests, publish. Polish only with time left over.
- Then: "polish most things like monsters, some models, cosmetics, weapons and some parts of maps". **So polish is in again** (Blender), after Duke Street and the broken things, still aiming for 3 pm. If something doesn't fit, tell Larp which before publishing.

## Added 24 December, ~03:15 UK
- "also fix the vehicles in blender": go over every vehicle model (buggy, go-kart, skateboard, e-bike, e-scooter, plane) in Blender.
- New vehicle: a bomber like the B-2 (flat black flying wing, zigzag back edge). No real markings. Sandbox, drops bombs; bombs break buildings only
  when the "blow up buildings" vote is on. Crashing never damages buildings, and no planes on the New York map.

- **Siege walls (24 Dec):** only special wooden walls break in Siege, never all walls; shooting walls down works only in Sandbox (vote) and Siege.
- **Three car types** (24 Dec): the buggy that's there, a **supercar** (only a bit faster than the rest) and a **jeep** (same speed as the buggy), modelled in Blender.
  - Jeep: black, with doors you open to get in. Supercar: yellow. Buggy: stays red, two white stripes on the front.

- **Story: nothing corny** (Larp, 24 Dec). No jokes, speeches, confetti or cartoon villain. Quiet and uneasy: a voice on the radio that keeps things back, the Director only ever heard, people in cages you can walk past, and at the end a choice (shut it down / take the dose) without a big GOOD or BAD sign.
- **Story mode is OUT of this update** (Larp, 24 Dec: "we can just remove the story mode if it will make the update come sooner"). `StoryMode.cs` stays, nothing in the game leads to it.

- 24 Dec: the voices have to be deep and manly; somebody who loses an arm screams in agony (no moaning).
