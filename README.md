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
- **The hub** is a research facility: mode boards, a computer for friends, a walk-in shop, a mine, and a secret room.
- **The mine:** grab the pickaxe at the entrance, break rocks in a cave full of tunnels, fill your bag, empty it into the cart, push it, get coins.
- **The shop:** hats, masks, better pickaxes, a bigger bag, abilities and monsters to play as. Daily quests level you up, or buy levels with coins.
- **Sandbox:** a spawn gun, welding, guns, cars you can drive, and you can turn into a monster.
- **Pulling people apart:** nose, hands, arms, head, or right through the middle. It grows back.
- **Rooms of 10** with codes or public rooms with a map vote. The host leaving doesn't end the room.

## Playing together

Walk to the computer in the hub, type a code and press JOIN: everyone who types the same code lands in the same room, on Quest, PC and
phone. Or press the public room button. There is nothing to set up and no account to make.

Players connect straight to each other. They find each other through the free public [PeerJS](https://peerjs.com) matchmaker, so if that is
down you can't join new rooms for a while. Because the connection is direct, players in a room could look up each other's IP address.
A few strict networks (some schools and offices) block this kind of connection.

## How it's built

Unity 6000.3.31f1, URP, OpenXR and WebXR. Everything (maps, boards, settings) is made from code, and GitHub Actions builds and tests it.
See `CLAUDE.md` for the tour of the code. Models come from `tools/blender` (`pip install bpy`).
The APK is signed with `Signing/boscis-sideload.keystore` so new versions install over old ones. It's only for sideloading;
make a private key before any store release.
