# Boscis — Design

By: Jay Mccue/Larpfx

## Intent

A Gorilla Tag-style VR game for Meta Quest 2 and 3 where you play as a proboscis monkey,
moving only with your arms, with far more to do than other Gorilla Tag-type games: lots of
modes, lots of maps, abilities, PvP finishers, a Gmod-style sandbox, monsters, mining and quests.
Made for Larp and friends first, shared as APK downloads on GitHub releases.

## Goals

- Gorilla Tag arm movement that feels right on Quest 2 (the performance floor) and Quest 3.
- Player = proboscis monkey (orange-brown fur, grey limbs, pot belly, big floppy nose).
  Noses and arms can be ripped off, thrown, and stuck onto things.
- A little cartoon gore: red splat + floppy limb, never realistic. Gore on/off in settings.
- Public online servers and private player-to-player rooms.
- Many modes and maps, a mineshaft levelling system, quests.

## Non-goals (for now)

- Meta store release (GitHub releases + SideQuest only).
- Real characters, audio or clips from TV shows (parody finishers only).
- Hand tracking (controllers only).

## Online (decided)

| | Public | Private / P2P |
|---|---|---|
| Service | Photon Fusion (free plan) | Unity Netcode + Relay + Lobby |
| Limit | 100 players total across all public servers | Relay free for first 50 average monthly CCU |
| Room size | 10 | 10 |
| Map | Vote: 3 random maps that fit the mode, 10 s, most hits wins | Host picks |
| Sandbox | Not allowed | Allowed |

- Voice: Unity Vivox for both (free to 5,000 players in voice).
- Gameplay code talks to one shared networking layer (`INetSession`), which has a Photon
  backend and a Unity backend, so each mode is written once.

## Modes

Be the Monster, Bot is Monster, Sandbox (private only), PvP, PvE, Don't Splash,
Russian Roulette, Chess Battle, Infection, Hide & Seek, King of the Hill.

- **Chess Battle:** pick a piece (limited number of each), you can only move where that piece
  could move, within 10 seconds; gorilla movement plus guns. Bishop = sniper, queen = minigun,
  pawn = handgun (others: builder's call).
- **Sandbox:** grab and weld any prop or limb to anything, tool gun with small functions
  (become the monster, spin, explode). Example: rip a monkey's arm off, weld it to his head,
  it spins and he flies like a helicopter.
- **PvP:** abilities parry, banana gun, super speed, super strength. Each ability has a
  3–5 s finisher cutscene after a kill (super speed: run, speed up, camera zooms out, run
  around the planet, smash into them, cut back).

## Monsters (player picks in Be the Monster; each map has a bot default)

Brute, Crawler, Statue (moves only when unseen; Backrooms default), Mimic (looks like a
monkey; replays short clips of players' own voice chat from that match only, deleted at match
end, "Mimic can use my voice" setting), Wilt (rotten flower monster, vine pull), Ore Golem
(Mineshaft default, wakes when you mine near it), Swarm, Bun-Bun (cute bunny follows one
monkey, randomly splits open and The Hollow — huge, skinny, long arms — bursts out and goes
for that monkey; you can throw the bunny away but nobody knows the timer).

## Maps

School, Backrooms, Parking Lot, Mineshaft, Jungle Treehouse, Night Rooftops, Abandoned Mall,
Moon Base, Pirate Ship. All low-poly with simple lighting so Quest 2 holds frame rate.

## Progress

Mineshaft: get a pickaxe, mine ore, level up; levels unlock abilities and cosmetics.
Daily quests.

## Constraints

- Larp's PC has no graphics card, so no Quest Link testing; builds go to the headset as APKs.
- No local Unity: GitHub Actions (GameCI) builds the APK and publishes a GitHub release.
  Unity license is in repo secrets (UNITY_LICENSE, UNITY_EMAIL, UNITY_PASSWORD).
- Everything (scenes, maps, rig, settings) is set up from code by an editor build script and
  runtime builders, so the repo has no hand-written Unity scene or asset files.
- Models are made with Blender (bpy) scripts in `tools/blender/` and exported as FBX.

## Approaches considered

1. **Unity + Meta/OpenXR + Photon Fusion (public) + Unity Netcode/Relay (private)** — picked.
   Free at Larp's size, Unity builds in the cloud, matches what Larp decided.
2. Photon for everything — simpler networking, but private rooms would eat the 100 public slots.
3. Godot — free and light, but Quest support and multiplayer services are weaker.

## Build order

1. **v0.1 core (offline):** monkey movement, Boscis monkey, School map, lobby with mode
   board and map vote board, Bot is Monster + Be the Monster against bots, nose rip + gore
   toggle, GitHub APK releases.
2. Online: Photon public rooms (needs Larp's Photon App ID), Unity private rooms (needs a
   Unity Cloud project), Vivox voice.
3. Combat: 4 abilities, PvP, finishers.
4. Sandbox + mineshaft + levels + quests.
5. Remaining modes, monsters and maps.

## Left to the builder

Exact movement tuning, art details, which gun the knight/rook/king get, extra modes' rules.
