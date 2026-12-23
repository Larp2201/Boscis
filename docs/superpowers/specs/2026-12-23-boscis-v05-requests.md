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
