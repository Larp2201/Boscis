# Boscis

A Gorilla Tag-style VR game for Meta Quest 2 and 3. You're a proboscis monkey, you move with
your arms only, and there are monsters, modes and noses to rip off.

By: Jay Mccue/Larpfx

## Play it (v0.1)

1. Turn on **Developer Mode** for your headset in the Meta Horizon phone app.
2. Install **SideQuest** on your PC and plug the Quest in with a USB cable (allow USB debugging in the headset).
3. Open the newest release on this repo's **Releases** page and download `Boscis.apk`.
4. Drag `Boscis.apk` onto SideQuest. On the Quest, open **Library → Unknown Sources → Boscis**.

## What's in v0.1

- Gorilla Tag arm movement (push the ground/walls to move, throw yourself to jump).
- The **School** map: lobby, locker hallway, four classrooms, a tall gym with ropes, rafters and a climbing wall.
- Lobby boards: pick a mode, vote on a map, START, settings.
- **Bot is Monster**: you and 5 bot monkeys survive 2 minutes against the Brute or the Crawler.
- **Be the Monster**: you're the monster (big red hands); catch all 7 bot monkeys in 2.5 minutes.
- Grip near a monkey's nose to **rip it off** (throw it with grip release). Gore ON/OFF in Settings.

Coming next: online public servers (Photon Fusion), private rooms (Unity Relay), voice chat, abilities,
PvP finishers, Sandbox, the Mineshaft, more monsters (Statue, Mimic, Wilt, Ore Golem, Swarm, Bun-Bun) and maps.

## How it's built

- Unity 6000.3.31f1, URP, OpenXR (Meta Quest). Everything — scenes, maps, settings — is made from code,
  so there are no scene files to edit by hand.
- Every push to `main` builds the APK on GitHub Actions (GameCI) and publishes a release. Needs repo secrets
  `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`.
- Game rules (`Assets/Boscis/Core`) are plain C#, tested with `tools/test-core.sh` (mono + NUnit).
- Models come from `tools/blender/make_models.py` (`pip install bpy`).
- The APK is signed with `Signing/boscis-sideload.keystore` so new versions install over old ones.
  It's only for sideloading; make a private key before any store release.

Design: `docs/superpowers/specs/2026-12-20-boscis-design.md`
