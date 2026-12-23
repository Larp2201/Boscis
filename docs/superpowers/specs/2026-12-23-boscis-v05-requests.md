# Boscis v0.5: Larp's list (being planned, NOT approved to build yet)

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
10. Honour like in RDR2. After that a better story.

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
- Update 2: every map rebuilt like the school, planes and landmarks, animations, honour, story.
