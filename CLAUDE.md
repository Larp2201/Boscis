# Boscis

Gorilla Tag-style VR game for Meta Quest 2/3, by Jay Mccue/Larpfx (call the owner "Larp").
You play a proboscis monkey (no legs, no tail) that moves by pushing the ground with its hands.

## How it's built
- Unity 6000.3.31f1, URP 17.3, OpenXR (Quest), WebXR Export for the browser/PC test build.
- **Nothing is built in the Unity editor.** The Boot scene is empty; everything (maps, boards, player, monsters)
  is created from C# at runtime. Start reading at `Assets/Boscis/Runtime/Game.cs`.
- Larp does not use Unity locally. **GitHub Actions builds everything** (`.github/workflows/build.yml`, GameCI):
  - `quest` job: APK, published as a GitHub release `v0.2.<run number>`.
  - `web` job: browser build. `playtest` job: plays that build with a real browser (PC, phone, a pretend Quest 3, two players in one room)
    and fails on wrong hand positions, broken modes or errors. `publish` job: puts it on GitHub Pages (https://larp2201.github.io/Boscis/).
  - Releases and Pages are only published from `main`. Pushes to `main` that touch Assets/, Packages/, ProjectSettings/, Signing/ or the
    workflow start a build. Other branches: `gh api -X POST repos/larp2201/boscis/actions/workflows/build.yml/dispatches -f ref=<branch>`.
- Build script: `Assets/Boscis/Editor/BoscisBuild.cs` (settings, URP, XR, materials, web template patch).
- 3D models come from `tools/blender/make_characters.py and make_props.py` (Blender bpy) and are committed as FBX in `Assets/Boscis/Resources/Models`.
  Model parts are named `<Material>_<Part>`; moving parts have pivots at their joints.
- Unity secrets live in GitHub (UNITY_EMAIL, UNITY_PASSWORD, UNITY_LICENSE). Never ask for or print them.

## Code map
- `Assets/Boscis/Core` – pure C# game rules (no Unity): catalog of modes/maps, weapons, abilities, chess, roulette, quests, shop, save data, net messages.
  Tests: `tools/test-core.sh` (mono + NUnit).
- `Runtime/Game.cs` – start here. One player is the host and runs the rules (`Mode`); everybody (also when alone) asks with `Do`, shows with `Emit`.
- `Runtime/Player` – PlayerRig (VR + PC/phone), GorillaMover (GT movement), XRInputs (hand poses: read the comment on top before touching hands), Controls (keyboard/mouse/touch), Tools (pickaxe, spawn gun, guns).
- `Runtime/Avatar` – MonkeyAvatar (everyone's monkey, costumes, ripping), MonsterVisual, Gore.
- `Runtime/Things` – NetThing (anything loose that everybody sees), Props, Actor (players and bots, for the rules).
- `Runtime/World` – GameMap base; HubMap, SchoolMap, ParkingLotMap (+ Backrooms), TownMap, WildMaps (mineshaft, treehouse, pirate ship, moon), CityMaps (mall, rooftops, chess board, saloon), Mirror.
- `Runtime/Hub` – Computer (room codes/name/colour), HubBoards (all boards, keypad 888213 lab door), Mine.
- `Runtime/Modes` – ModeController base + one class per mode (Modes, Fights, StoryMode, Sandbox); ModeView draws the round for everybody, FinisherStage plays finisher films.
- `Runtime/Bots` – RunnerBot, MonsterBot (all 9 monsters).
- `Runtime/Net` – NetSession (rooms, syncing), Links (PeerLink: rooms over direct WebRTC lines, found through the public PeerJS matchmaker), Wires (the bare
  connections: `Boscis.jslib` in the browser, com.unity.webrtc on Quest; the web build removes that package), Voice.
- `Assets/WebGLTemplates/Boscis` – the web page: PLAY IN VR / ON PC / ON PHONE and the touch controls. `Plugins/WebGL/Boscis.jslib` – browser mic and connections.

## Layers
World 0 (climbable), Actor 1 (bots, buttons), Player 2 (your hands/colliders), MirrorOnly 3 (your own body: only mirrors draw it),
HudOnly 5 (on-screen text, never in mirrors).

## Checking changes
- `tools/typecheck.sh` compiles the runtime code without Unity (C# 7.2: no local functions), `tools/test-core.sh` runs the rule tests.
- Then run the workflow and read the playtest log. `python3 tools/playtest/shots.py log.txt folder` turns its IMG lines into pictures: look at them.
- PC: WASD, mouse, E/click use, right-click/F grab, Space jump/climb, Q ability, Tab items, R tool, X rip your own arm (if switched on in the settings), H hub.
  Browser console: `unityInstance.SendMessage('Boscis','DevMode','PvP,town')`, `DevMap`, `DevStory` (1-3), `DevTeleport` ('x,y,z,yaw'), `DevSkip`, `DevJoin`, `DevHub`, `DevReport`,
  `DevPublic`, `DevGun` (weapon number), `DevMenu` (spawn menu page 0-3), `DevSelfRip` (1/0), `DevLook` (pitch), `DevCarry` (teleport without letting go).

Design doc: `docs/superpowers/specs/2026-12-20-boscis-design.md`.
