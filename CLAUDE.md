# Boscis

Gorilla Tag-style VR game for Meta Quest 2/3, by Jay Mccue/Larpfx (call the owner "Larp").
You play a proboscis monkey (no legs, no tail) that moves by pushing the ground with its hands.

## How it's built
- Unity 6000.3.31f1, URP 17.3, OpenXR (Quest), WebXR Export for the browser/PC test build.
- **Nothing is built in the Unity editor.** The Boot scene is empty; everything (maps, boards, player, monsters)
  is created from C# at runtime. Start reading at `Assets/Boscis/Runtime/Game.cs`.
- Larp does not use Unity locally. **GitHub Actions builds everything** (`.github/workflows/build.yml`, GameCI):
  - `quest` job: APK, published as a GitHub release `v0.2.<run number>`.
  - `web` job: browser build deployed to GitHub Pages (https://larp2201.github.io/Boscis/). This is the PC test version.
  - Pushes to `main` that touch Assets/, Packages/, ProjectSettings/, Signing/ or the workflow start a build (~10 min with cache).
- Build script: `Assets/Boscis/Editor/BoscisBuild.cs` (settings, URP, XR, materials, web template patch).
- 3D models come from `tools/blender/make_characters.py and make_props.py` (Blender bpy) and are committed as FBX in `Assets/Boscis/Resources/Models`.
  Model parts are named `<Material>_<Part>`; moving parts have pivots at their joints.
- Unity secrets live in GitHub (UNITY_EMAIL, UNITY_PASSWORD, UNITY_LICENSE). Never ask for or print them.

## Code map
- `Assets/Boscis/Core` – pure C# game rules (no Unity): catalog of modes/maps, shop, save data, keypad, mining, net protocol.
  Tests: `tools/test-core.sh` (mono + NUnit).
- `Runtime/Player` – PlayerRig (VR + PC controls), GorillaMover (GT movement), XRInputs, Keys, Tools (pickaxe, spawn gun).
- `Runtime/Avatar` – MonkeyLook, grabbing/ripping, Gore.
- `Runtime/World` – GameMap base + HubMap, SchoolMap, ParkingLotMap (+ Backrooms), TownMap, Mirror.
- `Runtime/Hub` – Computer (room codes/name/colour), HubBoards (modes, story, shop, settings, keypad 888213 lab door, mod menu, VIP), Mine.
- `Runtime/Modes` – FreeRoam, MonsterMode, StoryMode, SandboxMode.
- `Runtime/Bots` – RunnerBot, MonsterBot (Brute, Crawler, Statue).
- `Runtime/Net` – NetSession: Unity Lobby + Relay room codes. Needs repo variable `BOSCIS_UNITY_PROJECT_ID` (not set yet).
- `Runtime/UI/WorldBoard.cs` – the in-world boards and poke buttons. World text uses `Resources/Shaders/WorldText.shader`.

## Layers
World 0 (climbable), Actor 1 (bots, buttons), Player 2 (your hands/colliders), MirrorOnly 3 (your own body: only mirrors draw it),
HudOnly 5 (on-screen text, never in mirrors).

## Checking changes
- No local Unity: check C# syntax with `mcs -langversion:7.2` over `Assets/Boscis` (only missing-type errors are expected),
  run `tools/test-core.sh`, then push and read the GitHub Actions log.
- Test on PC in the browser build: WASD, mouse or arrow keys, E/click to press buttons, H back to hub.
  From the browser console: `unityInstance.SendMessage('Boscis','DevTeleport','x,y,z,yaw')`, `DevStory` (1-3), `DevHub`, `DevLook`.

## Not done yet
Multiplayer project ID, Photon public servers, abilities/PvP/finishers, Mimic and Bun-Bun monsters, other modes from the design doc
(`docs/superpowers/specs/2026-12-20-boscis-design.md`).
