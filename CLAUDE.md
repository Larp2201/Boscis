# Boscis

Gorilla Tag-style VR game for Meta Quest 2/3, by Larpfx (call the owner "Larp").
You play a proboscis monkey (no legs, no tail) that moves by pushing the ground with its hands.

## How it's built
- Unity 6000.3.31f1, URP 17.3, OpenXR (Quest), WebXR Export for the browser/PC test build.
- **Nothing is built in the Unity editor.** The Boot scene is empty; everything (maps, boards, player, monsters)
  is created from C# at runtime. Start reading at `Assets/Boscis/Runtime/Game.cs`.
- Larp does not use Unity locally. **GitHub Actions builds everything** (`.github/workflows/build.yml`, GameCI):
  - `quest` job: APK; `release` job: publishes it as a GitHub release `v0.7.<run number>`.
  - `web` job: browser build. `playtest` job: plays that build with a real browser (a pretend Quest 3 and Quest 2, a keyboard, two players in one room), split in parts that run side by side,
    and fails on wrong hand positions, broken modes or errors. `publish` job: puts it on GitHub Pages (https://larp2201.github.io/Boscis/).
  - Releases and Pages are only published from `main`, and only after every playtest part and the APK are done (`release` and `publish` jobs). Pushes to `main` that touch Assets/, Packages/, ProjectSettings/, Signing/ or the
    workflow start a build. Other branches: `gh api -X POST repos/larp2201/boscis/actions/workflows/build.yml/dispatches -f ref=<branch>`.
- Build script: `Assets/Boscis/Editor/BoscisBuild.cs` (settings, URP, XR, materials, web template patch).
- 3D models come from `tools/blender/make_characters.py, make_props.py, make_gore.py, make_town.py, make_moon.py, make_guns.py (weapons), make_gear.py (clothes, boots, skis), make_places.py (big pieces for maps) and make_glasgow.py` (Blender bpy) and are committed as FBX in `Assets/Boscis/Resources/Models`.
  `make_hulls.py` makes the convex pieces that moving things use as hitboxes (`Hulls.bytes`): run it again after changing the shape of anything that moves. The computer's keys: `tools/textures/make_keys.py`.
  Model parts are named `<Material>_<Part>`; moving parts have pivots at their joints.
- Textures: `tools/textures/make_textures.py` (real ones, CC0) → `Resources/Textures`; which material uses which: `Runtime/Palette.cs`.
- Sounds: `tools/sounds/make_sounds.py` (real recordings, CC0) → `Resources/Sfx/<name>/*.bytes` (a random one plays each time), loops in `Sfx/Loops`.
  They're packed by the script and unpacked by `Sfx.cs`, not by Unity: some browsers can't open what Unity makes of sounds. Names and the made-up fallback: `Runtime/Visual/Sfx.cs`. Everything borrowed is in `CREDITS.md`: only take CC0.
- Speed: `Runtime/World/Stills.cs` melts everything that never moves into big pieces when a map is built and paints the lamps' light into them;
  `Runtime/Visual/Pace.cs` turns details up and down to keep the frame rate (setting on the watch: AUTO / FAST / PRETTY, and an FPS counter).
  Something on a map that must move or be switched on and off can't be a plain still: see how `Stills.Merge` picks them.
- The bots don't talk: they make monkey noises, real ones (`tools/sounds/pack_monkeys.py`, CC0 from freesound; `Speech.cs` still says which kind when). No voices, Larp doesn't want them. Music: `make_music.py` (our own) and `Runtime/Visual/Music.cs`.
- To look at a map without a build: `tools/mapview/view.sh TownMap out.jpg "x,y,z,yaw,pitch" …` (darker than the game).
- Unity secrets live in GitHub (UNITY_EMAIL, UNITY_PASSWORD, UNITY_LICENSE). Never ask for or print them.

## What Larp wants (keep it like this)
- **VR only.** Players don't get a PC or phone version any more; the keyboard way of playing exists for the tests (`?test` in the address).
- Story mode is out (v0.5): the code is still there (`Modes/StoryMode.cs`) but nothing leads to it. When it comes back: nothing corny.
- Buildings break only in Sandbox (vote DESTRUCTION) and Siege (there only the special wooden walls). On New York only holes, nothing falls down, no planes; never twin towers or anything like them. Planes never damage buildings.
- No real brands, logos or club badges: change them a little (MONKEREX, PT COMPANY). No honour system yet.

## Code map
- `Assets/Boscis/Core` – pure C# game rules (no Unity): catalog of modes/maps, weapons, abilities, chess, roulette, quests, shop, save data, net messages.
  Tests: `tools/test-core.sh` (mono + NUnit).
- `Runtime/Game.cs` – start here. One player is the host and runs the rules (`Mode`); everybody (also when alone) asks with `Do`, shows with `Emit`.
- `Runtime/Player` – PlayerRig (VR + PC/phone, sitting in cars), GorillaMover (GT movement), XRInputs (hand poses: read the comment on top before touching hands; players can turn their hands in steps of 15° in the watch's settings), Controls (keyboard/mouse/touch), Tools (ToolBelt: what's in your hand and in your slots), Pockets (the slots on your body), SpawnGun (its menu, preview and tools). Rules for slots: `Core/Inventory.cs`.
- `Runtime/Avatar` – MonkeyAvatar (everyone's monkey, costumes, body parts), Hand (three fingers: trigger, grip, A), Acting + Habits (gestures of bots, what they hold and hum), Holes (a bullet leaves a hole you can look through),
  MonsterVisual, Anatomy + Slicer + Taffy (it stretches before it tears), Face (eyes, expressions), Gear (jackets, boots, skis), MonsterBody (where a monster comes apart, and cutting its mesh there), MonsterPiece (a torn-off piece), BodySlicer (cuts a monkey in two), Gore.
- Movement: `Acting.Walk` (monkeys), `MonsterVisual.Animate` (monsters: weight, stride, twitches).
- `Runtime/Things` – NetThing (anything loose that everybody sees; also Grabber: grabbing and pulling parts off), Car + Rides (everything you can ride: buggy, supercar, jeep with doors, go-kart, skateboard, e-bike, scooter, plane, bomber; one `RideSpec` each), Carcass (a dead monster), Props, Actor (players and bots, for the rules).
  Playing as a monster you grab somebody and tear them apart (`ModeController.Seize/Maul`); monsters themselves only come apart in the Sandbox (`Breakable`).
- `Runtime/World` – GameMap base; Walkable (where bots can walk: built per map, prints CUTOFF for a spot nobody can reach), Shapes (hitboxes: things that stay put use their own mesh, moving ones the hulls), Critters (birds, bats, rats, fish, butterflies: one mesh per swarm), MapLights (flicker, dark, Blackout's pitch black: `_BoscisBlack` in the shaders); HubMap (lab facility), CaveMesh + MineCave (the mine: one bumpy rock surface around rooms and tunnels, light painted in), SchoolMap, ParkingLotMap (+ Backrooms), TownMap, MineshaftMap, WildMaps (treehouse, pirate ship, moon), CityMaps (mall, rooftops, chess board, saloon), Mirror; CityKit + ParisMap, NewYorkMap, GlasgowMap (Duke Street, from Dunya to Lidl), EgyptMap; StadiumMap, MountainMap (+ the endless run), RacewayMap + Track; CentreMap (the shopping centre under the shop, by Lift); Mason + Wrecks (walls that break: `Stills.Keep`), WoodWall (Siege).
- v0.6 maps: DeepCave + DeepCaves + DeepDecor (the mine's four segments), OldLift, HubHall + HubWing (the lab's new halls), RoomKit (rooms inside town houses), GlasgowFlat + HomeThings, WarMaps (Japan, trenches, antiquity), Raceways (neon, jungle, ice), ArenaMaps (duel arenas, sumo, sky course, derby bowl), IslandMap (Banana Island + its twenty `Job`s), AirportMap (airport, dead airfield; `AirMap.Tube` for anything round), HospitalMap (+ the desert train), TempleMap (volcano), ParkMaps (water park, theme park, space station). Things that move by themselves there: Rolling, BigTurn, Turning, SlopeFun (rails, avalanche on the ski mountain).
- `Resources/Previews/<map>.jpg` – the map pictures on the lobby screen (the playtest takes new ones: shots `photo-<map>`).
- Sniper: `Player/Scope.cs` (a real picture in the eyepiece). Blackout's forehead light: `Player/Torches.cs`, only you see your own. Roulette: `Modes/Fights.cs` + RouletteTable (a revolver you pick up).
- Guns: origin = the grip, how fingers hold it = `Holds` in `Avatar/Hand.cs`, where it sits = `Fist.Palm`.
- Menus are holograms: `UI/Holo.cs`, `UI/WorldBoard.cs`, `Resources/Shaders/Hologram.shader`.
- `Runtime/Hub` – WristMenu (the watch: monster, ability, quests, settings, mods), Computer + Keyboard + Crt (an old white PC without a mouse: arrow keys, name/colour/code), Toys (drums, marimba, punch bag, hoop, tyre swing, radio, robot), HubBoards (the lobby screen and votes, keypad 888213 opens the secret admin room: unlock everything, long arms, mods), Shop (walk-in shop, buying levels), Bundle (roadman bundle on show, shopkeepers), Mine (pickaxe rack, ore bag, rocks, cart). What things cost: `Core/Progress.cs`.
- `Runtime/Modes` – ModeController base + one class per mode (Modes, Fights, Sandbox, BlackoutMode, FootballMode, SkiMode, RaceMode, SiegeMode: bomb and hostage, AgentMode + HelperMode); ModeView (and SiegeView) draws the round for everybody. Lobby votes: `LobbyRules` in Core.
- `Modes/Parties.cs` (eleven small modes on one base, `PartyMode`; what stands in the world travels as marks in `RoundInfo.Options`) + `PartyView.cs` (draws them), `IslandMode.cs` (Open World jobs), War mode, `Arsenal`, `Powers` (what new weapons and abilities do; the player's side: `Player/Arsenal`, `Player/Powers`; how they look: `Visual/Gadgets`, `Visual/PowerShow`, `Avatar/AvatarPowers`), `Things/Gizmos` (sandbox gadgets).
- Finishers: `Core/Finishers.cs`, `Visual/Film.cs` + `FilmScenes.cs` (cameras and choreography; both players frozen and invincible), `FilmFall` (dying in the War mode). Going into a map: `Visual/Portal.cs`.
- `Runtime/Bots` – RunnerBot, MonsterBot (all 9 monsters), Idle (what bots do when there's nothing to do; places for it: `GameMap.Pastimes`), Temper (begging, fighting back), Nightlife (roadmen in the town at night). What they say: `Visual/Speech.cs`.
- `Visual/Jumpscare.cs`, `Visual/Loading.cs` (the glitching head instead of Unity's logo), `Player/Digits.cs` (real fingers on keys and drums), `Player/Rappel.cs`, `Player/Skis.cs`.
- `Runtime/Net` – NetSession (rooms, syncing), Links (PeerLink: rooms over direct WebRTC lines, found through the public PeerJS matchmaker), Wires (the bare
  connections: `Boscis.jslib` in the browser, com.unity.webrtc on Quest; the web build removes that package), Voice.
- `Assets/WebGLTemplates/Boscis` – the web page: one button, PLAY IN VR (`look.js` draws the background). `Plugins/WebGL/Boscis.jslib` – browser mic and connections.

- v0.6, part two. Modes: `RoyaleMode/View` (+ Core `Ring`), `WildsMode/View` + `WildsMap` + Core `Wilds` (survival world, a new island from `World.Seed`, the Aether at (420,60,0)), `PirateMode/View` + `SeaMap` (Core `Voyage`), `CabinMode/View` + `CabinMap` (Core `Winter`, `Hunch`), `PoliceMode/View` (Core `Loads`, `Knocks`), `UltrasMode`, `BandMode/View` + `ClubMap`, `PipeMode`, `StalkerMode`, `CheatedMode` (a map and a mode, never a punishment for mods).
- Open world: `IslandMap`, `IslandEast`, `IslandLife`, `IslandView`, `Shuttle`, `Underworld` (Core `Lair`, `Breaks`, `Loops`, `Slices`); the island map on the watch.
- Vote settings: `World/Flood.cs`, `Visual/Tape.cs` (camcorder), Stalker (`Sonar.cs`). Vote covers: `UI/Covers.cs`. Drinking: `Woozy`, `GlasgowLife/Pint`. Buses: `BusLine`, `BusStop`, `BusSign`. Barber: `Hub/Barber.cs`. TV: `Hub/Telly.cs` + `tools/tv`. Camera that floats after you: `PeelCam`, `PeelRecorder`; motion blur: `Rush`.
- Easter eggs: `Hub/Eggs.cs` (yours alone, never sent), rooms behind them: `World/HubNowhere.cs`.
- Newer Blender scripts: make_monsters, make_sofas, make_pipes, make_rides, make_hair, make_signs, make_barber, make_island, make_icons, make_peelcam, make_sea, make_cabin, make_wilds, make_eggs, make_doors (doors that swing: `SwingDoor.Hang` in `World/HomeThings.cs`) (`tools/blender`). Whatever players see is a real model, never a box.
- Can everybody walk everywhere? `tools/mapview/shells.py` writes the hitboxes of the models, then `tools/mapview/view.sh <MapClass> out.ppm walk` prints CUTOFF for spots nobody can reach. Run shells.py again after changing a model.

- v0.7. Maps: `WaterTowersMap` (`Deadly`: falling off kills), `BeachMap` (ice cream that sticks: `Mess.cs`), `SnowFortsMap` (`Snowy`; `SnowballMode`), `ColliderMap` (Core `TubeSpec`, `Modes/Collider.cs`, `TubeShow`; it fires every 20 s).
  Drone: `Player/Pilot.cs`. Hijacking the plane: hold A in the air. New Blender scripts: make_towers, make_drone, make_beach, make_collider, make_airport.
- The Backrooms as a way out (`Core/WayOut.cs`: the levels in order, `Modes/BackroomsMode.cs` + `WayView`; maps on `World/LevelMap.cs`: `BackroomsLevels.cs`, `DreamMap.cs` with Dream Core (nights: `DreamClock`) and the car park; models: make_levels). Playtest `vrway`, console `DevWay`.
- The General (`Core/Realm.cs` rules, `Modes/GeneralMode.cs` + `GeneralView`, `WarRoomMap`): a war on a table; battles are the War mode with `World.Level` 1. New war maps: `World/WarMaps2.cs`, models: make_realm. Playtest `vrgeneral`, console `DevGeneral`.
- The open world's story: Core `Tale` (every mission and its steps, `Respect`), `Modes/TaleMode.cs` (runs it, for the host), `TaleView` (the gang, your next step), `Visual/FilmTale.cs` (four films); places by name: `World/IslandSouth.cs` (`Spots`; also the south, the west, the woods and the third island). One mission at a time, only a few job signs at once (`Offered`). Models: make_isles. Playtest `vrtale`, console `DevTale`.
- PCs in the gang's hideouts (and in a flat on Duke Street): `Hub/HomePc.cs` on `Crt`, models make_desk; pictures `Resources/Desktop.bytes` from `tools/textures/desktop`. Missions again: `TaleMode.Rerun`. Films when an arc begins: `FilmTale.Arc1`, letters make_titles. The third island is shut until the story is done: `TaleMode.Guard`. Console `DevPc` ('x y' clicks there).
- The tenement on Duke Street: six flats, `World/GlasgowFlat.cs`. Diner: make_diner. Things that do something when touched (toilets, vending machines, beds…): `World/Touchy.cs`, hangs itself on every `Prop` with that model.
- Newest weapons: make_moreguns.
- VIDEO page: `Core/Looks.cs`, `Visual/Shine.cs` (EPIC), `Visual/Rain.cs`. No ray tracing and no talent show: Larp scrapped both.
- Furniture from BlenderKit (CC0 only): `tools/blender/make_kit.py` → `Kit…` models with one shared picture per batch (`KitA`, `KitB`), drawn with the mesh's own uv (`Palette.Dress`). Credit them in `CREDITS.md`. Hanging ones have their origin at the top.
- No creepy writing on walls ("he is behind you"): only signs that would really be there.

## Layers
World 0 (climbable), Actor 1 (bots, buttons), Player 2 (your hands/colliders), MirrorOnly 3 (your own body: only mirrors draw it),
HudOnly 5 (on-screen text, never in mirrors), Small 6 (little things, not drawn past 32 m),
Still 7 and StillSmall 8 (the melted map pieces: only for drawing, the colliders stay where they were).

## Checking changes
- Your own hands and arms as a monster (only you see them): `tools/blender/make_paws.py` → `Paw<Monster>`, `Arm<Monster>`; put on in `MonkeyAvatar.Paws`. Playtest: `vrpaws` (`DevBe` n, `DevPerk`).
- v0.7 parts: `vrtowers`, `vrhijack`, `vrdrone`, `vrbeach`, `vrsnow`, `vrtube` (`DevZap`).
- v0.6, part two: `vrscary`, `vrstreet`, `vrisle`, `vrsea`, `vrcabin`, `vrroyale`, `vrwilds`, `vregg`. Console: `DevCabin` (also police, royale and wilds: see `Dev…` in the mode), `DevSea`, `DevIsle`, `DevBand`, `DevBus`, `DevEgg`, `DevCam`, `DevBlur`, `DevHide`, `DevType`, `DevBlind` (1 = don't draw, much faster waiting).
- v0.6 parts: `caves:0-3`, `vrbeasts:0-4`, `vrlab`, `vrodd` (odd shop, vape), `vrpowers:0-1`, `vrfilm:0-3` (finishers), `vrwar:0-2`, `vrparty:0-2` (small modes, Banana Island).
- Playtest parts for VR: `vr`, `vrplay` (hands, computer, toys), `vrbeasts` (taking monsters apart), `vrroulette`, `vrleap` (the same leap as a monkey and as big and small monsters), `vrpeople` (tearing people), `vrguns` (holes, scope), `vrrides:0-3`, `vrsport:0-1` (football, skiing), `vrteams:0-2` (Siege, hostage, Agent and Helper), `smash` (destruction), `shop` (lift, bundle, night), `page` (the website), `maps:0-3`, `modes:0-2`, `life` (hub, bots with nothing to do, animals).
- `tools/typecheck.sh` compiles the runtime code without Unity (C# 7.2: no local functions), `tools/test-core.sh` runs the rule tests.
- Then run the workflow and read the playtest log. `python3 tools/playtest/shots.py log.txt folder` turns its IMG lines into pictures: look at them.
- PC: WASD, mouse, E/click use, right-click/F grab, Space jump/climb, Q ability, Tab items, 1-4 slots, R next slot, F at a car gets in/out, F at somebody rips that part off (hold for head/in two), X rip your own arm (if switched on in the settings), H hub.
  Browser console: `unityInstance.SendMessage('Boscis','DevMode','PvP,town')`, `DevMap`, `DevTeleport` ('x,y,z,yaw'), `DevSkip`, `DevJoin`, `DevHub`, `DevReport`,
  `DevPublic`, `DevItem` (pick a spawn item), `DevCoins`, `DevBot` ('x,y,z,yaw': nearest bot stands still there), `DevGun` (weapon number), `DevMenu` (spawn menu page 0-4), `DevSelfRip` (1/0), `DevLook` (pitch), `DevCarry` (teleport without letting go),
  `DevBeast` ('kind,x,y,z,yaw': a monster to take apart), `DevLimb`, `DevPart`, `DevVote` (Blackout: who's the monster), `DevFind` (point at a button; 'key X' = a key of the computer), `DevSit` (into the nearest car), `DevGraphics` (0 auto, 1 fast, 2 pretty), `DevRide` ('kind,x,y,z,yaw'), `DevDoor`, `DevSmash`, `DevBomb` (empty: find a house, 'x,y,z': drop a bomb there), `DevClock` (seconds: 0 = morning in the town), `DevGo` (Siege/Agent: 'siege', 'start', 'wall', 'mark', 'guard', 'prey'), `DevFilm`/`DevFinish` (finishers), `DevWar` ('flag n', 'class n', 'die', 'end', 'calm'), `DevSlope` ('rail', 'slide'), `DevSpawn` ('Kind,x,y,z,yaw'), `DevMod`, `DevWear`, `DevClear`, `DevJob` (finish job n of Banana Island), `DevFrames` (n: every picture counts as 1/n second, for measuring movement on a slow machine; 0 = normal).

Design doc: `docs/superpowers/specs/2026-12-20-boscis-design.md`.
