# Boscis

A Gorilla Tag-style VR game for Meta Quest 2 and 3. You're a proboscis monkey, you move with your arms only,
and there are monsters, modes and noses to rip off.

By: Jay Mccue/Larpfx

## Play in the browser

Open **https://larp2201.github.io/Boscis/**

- **Quest:** open it in the Quest's own browser and press **PLAY IN VR**. Nothing to install.
- **PC:** press **PLAY ON PC**. WASD + mouse, no arm movement needed.
- **Phone:** press **PLAY ON PHONE**. Left thumb walks, right thumb looks, tap buttons to press them.

## Install on a Quest

1. Turn on **Developer Mode** for your headset in the Meta Horizon phone app.
2. Install **SideQuest** on your PC and plug the Quest in with a USB cable (allow USB debugging in the headset).
3. Open the newest release on this repo's **Releases** page and download `Boscis.apk`.
4. Drag `Boscis.apk` onto SideQuest. On the Quest, open **Library > Unknown Sources > Boscis**.

## What's in it

- **Modes:** Bot is Monster, Be the Monster, Infection, Hide and Seek, King of the Hill, Don't Splash, PvP, Waves, Chess Battle,
  Russian Roulette (with a banana cannon), Sandbox, and a three-level Story.
- **Maps:** School, Parking Lot, Backrooms, Mineshaft, Abandoned Mall, Moon Base, Jungle Treehouse, Night Rooftops, Pirate Ship, Town, Chess Board, Banana Saloon.
- **Four abilities** you unlock by mining, with finishers; daily quests; a hat shop; and a secret lab.
- **Rooms of 10** with codes or public rooms with a map vote. The host leaving doesn't end the room.

## Turning on online play (once)

1. On https://cloud.unity.com make a project, and switch on **Lobby** and **Relay** in it.
2. Copy its **Project ID**.
3. In this repo: Settings > Secrets and variables > Actions > **Variables** > New variable `BOSCIS_UNITY_PROJECT_ID`, paste the ID.
4. Run the build again (Actions > Build Boscis > Run workflow).

## How it's built

Unity 6000.3.31f1, URP, OpenXR and WebXR. Everything (maps, boards, settings) is made from code, and GitHub Actions builds and tests it.
See `CLAUDE.md` for the tour of the code. Models come from `tools/blender` (`pip install bpy`).
The APK is signed with `Signing/boscis-sideload.keystore` so new versions install over old ones. It's only for sideloading;
make a private key before any store release.
