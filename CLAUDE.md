# Boscis

Gorilla Tag-style VR game for Meta Quest 2/3, by Jay Mccue/Larpfx (call the owner "Larp").
You play a proboscis monkey (no legs, no tail) that moves by pushing the ground with its hands.

## How it's built
- Unity 6000.3.31f1, URP 17.3, OpenXR (Quest), WebXR Export for the browser/PC test build.
- **Nothing is built in the Unity editor.** The Boot scene is empty; everything (maps, boards, player, monsters)
  is created from C# at runtime. Start reading at `Assets/Boscis/Runtime/Game.cs`.
- Larp does not use Unity locally. **GitHub Actions builds everything** (`.github/workflows/build.yml`, GameCI):
  - `quest` job: APK; `release` job: publishes it as a GitHub release `v0.2.<run number>`.
  - `web` job: browser build. `playtest` job: plays that build with a real browser (PC, phone, a pretend Quest 3, two players in one room)
    and fails on wrong hand positions, broken modes or errors. `publish` job: puts it on GitHub Pages (https://larp2201.github.io/Boscis/).
  - Releases and Pages are only published from `main`, and only after every playtest part and the APK are done (`release` and `publish` jobs). Pushes to `main` that touch Assets/, Packages/, ProjectSettings/, Signing/ or the
    workflow start a build. Other branches: `gh api -X POST repos/larp2201/boscis/actions/workflows/build.yml/dispatches -f ref=<branch>`.
- Build script: `Assets/Boscis/Editor/BoscisBuild.cs` (settings, URP, XR, materials, web template patch).
- 3D models come from `tools/blender/make_characters.py, make_props.py, make_gore.py, make_town.py and make_moon.py` (Blender bpy) and are committed as FBX in `Assets/Boscis/Resources/Models`.
  `make_hulls.py` makes the convex pieces that moving things use as hitboxes (`Hulls.bytes`): run it again after changing the shape of anything that moves. The computer's keys: `tools/textures/make_keys.py`.
  Model parts are named `<Material>_<Part>`; moving parts have pivots at their joints.
- Textures: `tools/textures/make_textures.py` (real ones, CC0) → `Resources/Textures`; which material uses which: `Runtime/Palette.cs`.
- Sounds: `tools/sounds/make_sounds.py` (real recordings, CC0) → `Resources/Sfx/<name>/*.bytes` (a random one plays each time), loops in `Sfx/Loops`.
  They're packed by the script and unpacked by `Sfx.cs`, not by Unity: some browsers can't open what Unity makes of sounds. Names and the made-up fallback: `Runtime/Visual/Sfx.cs`. Everything borrowed is in `CREDITS.md`: only take CC0.
- Speed: `Runtime/World/Stills.cs` melts everything that never moves into big pieces when a map is built and paints the lamps' light into them;
  `Runtime/Visual/Pace.cs` turns details up and down to keep the frame rate (setting on the watch: AUTO / FAST / PRETTY, and an FPS counter).
  Something on a map that must move or be switched on and off can't be a plain still: see how `Stills.Merge` picks them.
- Unity secrets live in GitHub (UNITY_EMAIL, UNITY_PASSWORD, UNITY_LICENSE). Never ask for or print them.

## Code map
- `Assets/Boscis/Core` – pure C# game rules (no Unity): catalog of modes/maps, weapons, abilities, chess, roulette, quests, shop, save data, net messages.
  Tests: `tools/test-core.sh` (mono + NUnit).
- `Runtime/Game.cs` – start here. One player is the host and runs the rules (`Mode`); everybody (also when alone) asks with `Do`, shows with `Emit`.
- `Runtime/Player` – PlayerRig (VR + PC/phone, sitting in cars), GorillaMover (GT movement), XRInputs (hand poses: read the comment on top before touching hands; players can turn their hands in steps of 15° in the watch's settings), Controls (keyboard/mouse/touch), Tools (ToolBelt: what's in your hand and in your slots), Pockets (the slots on your body), SpawnGun (its menu, preview and tools). Rules for slots: `Core/Inventory.cs`.
- `Runtime/Avatar` – MonkeyAvatar (everyone's monkey, costumes, body parts), Hand (three fingers: trigger, grip, A), Acting + Habits (gestures of bots, what they hold and hum), Holes (a bullet leaves a hole you can look through),
  MonsterVisual, Anatomy + Slicer (where a monster comes apart, and cutting its mesh there), MonsterPiece (a torn-off piece), BodySlicer (cuts a monkey in two), Gore.
- `Runtime/Things` – NetThing (anything loose that everybody sees; also Grabber: grabbing and pulling parts off), Car (drivable buggy, Sandbox), Carcass (a dead monster), Props, Actor (players and bots, for the rules).
  Playing as a monster you grab somebody and tear them apart (`ModeController.Seize/Maul`); monsters themselves only come apart in the Sandbox (`Breakable`).
- `Runtime/World` – GameMap base; Walkable (where bots can walk: built per map, prints CUTOFF for a spot nobody can reach), Shapes (hitboxes: things that stay put use their own mesh, moving ones the hulls), Critters (birds, bats, rats, fish, butterflies: one mesh per swarm), MapLights (flicker, dark, Blackout's pitch black: `_BoscisBlack` in the shaders); HubMap (lab facility), CaveMesh + MineCave (the mine: one bumpy rock surface around rooms and tunnels, light painted in), SchoolMap, ParkingLotMap (+ Backrooms), TownMap, MineshaftMap, WildMaps (treehouse, pirate ship, moon), CityMaps (mall, rooftops, chess board, saloon), Mirror.
- `Resources/Previews/<map>.jpg` – the map pictures on the lobby screen (the playtest takes new ones: shots `photo-<map>`).
- Sniper: `Player/Scope.cs` (a real picture in the eyepiece). Blackout's forehead light: `Player/Torches.cs`, only you see your own. Roulette: `Modes/Fights.cs` + RouletteTable (a revolver you pick up).
- Guns: origin = the grip, how fingers hold it = `Holds` in `Avatar/Hand.cs`, where it sits = `Fist.Palm`.
- Menus are holograms: `UI/Holo.cs`, `UI/WorldBoard.cs`, `Resources/Shaders/Hologram.shader`.
- `Runtime/Hub` – WristMenu (the watch: monster, ability, quests, story, settings, mods), Computer + Keyboard + Crt (an old white PC without a mouse: arrow keys, name/colour/code), Toys (drums, marimba, punch bag, hoop, tyre swing, radio, robot), HubBoards (the lobby screen and votes, keypad 888213 opens the secret admin room: unlock everything, long arms, mods), Shop (walk-in shop, buying levels), Mine (pickaxe rack, ore bag, rocks, cart). What things cost: `Core/Progress.cs`.
- `Runtime/Modes` – ModeController base + one class per mode (Modes, Fights, StoryMode, Sandbox); ModeView draws the round for everybody, FinisherStage plays finisher films.
- `Runtime/Bots` – RunnerBot, MonsterBot (all 9 monsters), Idle (what bots do when there's nothing to do; places for it: `GameMap.Pastimes`).
- `Runtime/Net` – NetSession (rooms, syncing), Links (PeerLink: rooms over direct WebRTC lines, found through the public PeerJS matchmaker), Wires (the bare
  connections: `Boscis.jslib` in the browser, com.unity.webrtc on Quest; the web build removes that package), Voice.
- `Assets/WebGLTemplates/Boscis` – the web page: PLAY IN VR / ON PC / ON PHONE and the touch controls. `Plugins/WebGL/Boscis.jslib` – browser mic and connections.

## Layers
World 0 (climbable), Actor 1 (bots, buttons), Player 2 (your hands/colliders), MirrorOnly 3 (your own body: only mirrors draw it),
HudOnly 5 (on-screen text, never in mirrors), Small 6 (little things, not drawn past 32 m),
Still 7 and StillSmall 8 (the melted map pieces: only for drawing, the colliders stay where they were).

## Checking changes
- Playtest parts for VR: `vr`, `vrplay` (hands, computer, toys), `vrbeasts` (taking monsters apart), `vrroulette`, `vrleap` (the same leap as a monkey and as big and small monsters), `vrpeople` (tearing people), `vrguns` (holes, scope), `life` (hub, bots with nothing to do, animals).
- `tools/typecheck.sh` compiles the runtime code without Unity (C# 7.2: no local functions), `tools/test-core.sh` runs the rule tests.
- Then run the workflow and read the playtest log. `python3 tools/playtest/shots.py log.txt folder` turns its IMG lines into pictures: look at them.
- PC: WASD, mouse, E/click use, right-click/F grab, Space jump/climb, Q ability, Tab items, 1-4 slots, R next slot, F at a car gets in/out, F at somebody rips that part off (hold for head/in two), X rip your own arm (if switched on in the settings), H hub.
  Browser console: `unityInstance.SendMessage('Boscis','DevMode','PvP,town')`, `DevMap`, `DevStory` (1-3), `DevTeleport` ('x,y,z,yaw'), `DevSkip`, `DevJoin`, `DevHub`, `DevReport`,
  `DevPublic`, `DevItem` (pick a spawn item), `DevCoins`, `DevBot` ('x,y,z,yaw': nearest bot stands still there), `DevGun` (weapon number), `DevMenu` (spawn menu page 0-4), `DevSelfRip` (1/0), `DevLook` (pitch), `DevCarry` (teleport without letting go),
  `DevBeast` ('kind,x,y,z,yaw': a monster to take apart), `DevLimb`, `DevPart`, `DevVote` (Blackout: who's the monster), `DevFind` (point at a button; 'key X' = a key of the computer), `DevSit` (into the nearest car), `DevGraphics` (0 auto, 1 fast, 2 pretty), `DevFrames` (n: every picture counts as 1/n second, for measuring movement on a slow machine; 0 = normal).

Design doc: `docs/superpowers/specs/2026-12-20-boscis-design.md`.
