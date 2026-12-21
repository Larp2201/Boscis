using System;
using UnityEngine;
using UnityEngine.XR;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// Builds and runs the whole game from code: the player, the current map, the current mode, multiplayer and
    /// the HUD. You start in the Hub.
    /// </summary>
    public class Game : MonoBehaviour
    {
        public static Game Instance { get; private set; }
        public GameMap Map { get; private set; }
        public PlayerRig Player { get; private set; }
        public NetSession Net { get; private set; }
        public ModeController Mode { get; private set; }

        Light _sun;
        TextMesh _hud, _objective;
        float _hudTimer, _hubHold;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance != null) return;
            new GameObject("Boscis").AddComponent<Game>();
        }

        void Awake()
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Layers.Setup();
            Time.fixedDeltaTime = 1f / 72f;
            Application.targetFrameRate = 120;
            _sun = new GameObject("Sun").AddComponent<Light>();
            _sun.type = LightType.Directional;
            _sun.shadows = LightShadows.None;
            _sun.transform.SetParent(transform, false);
        }

        void Start()
        {
            Player = PlayerRig.Create(Vector3.zero, 0f);
            Player.transform.SetParent(transform, true);
            Net = gameObject.AddComponent<NetSession>();
            _hud = Make.Text(Player.Camera.transform, "", new Vector3(0, -0.12f, 0.9f), 0.032f, Color.white);
            _objective = Make.Text(Player.Camera.transform, "", new Vector3(-0.42f, 0.27f, 0.95f), 0.022f, new Color(1f, 0.92f, 0.6f), TextAnchor.UpperLeft);
            _objective.alignment = TextAlignment.Left;
            _hud.gameObject.layer = Layers.HudOnly;
            _objective.gameObject.layer = Layers.HudOnly;
            Make.AlwaysOnTop(_hud);
            Make.AlwaysOnTop(_objective);
            GoHub();
            ShowHud("Welcome to Boscis!\n" + (Player.InVR ? "Push the ground with your hands to move." : "Click to play. WASD + mouse. Esc frees the mouse."), 6f);
        }

        // ------------------------------------------------------------ maps and modes

        public void GoHub() => Load("hub", go => go.AddComponent<FreeRoam>());

        public void StartMode(GameMode mode, string mapId)
        {
            switch (mode)
            {
                case GameMode.Sandbox:
                    Load("town", go => go.AddComponent<SandboxMode>());
                    break;
                case GameMode.Story:
                    StartStory(Mathf.Clamp(Save.Data.StoryUnlocked, 1, 3));
                    break;
                default:
                    Load(mapId, go => { var m = go.AddComponent<MonsterMode>(); m.Mode = mode; return m; });
                    break;
            }
        }

        public void StartStory(int level)
        {
            level = Mathf.Clamp(level, 1, 3);
            Load(MapCatalog.StoryLevels[level - 1], go => { var m = go.AddComponent<StoryMode>(); m.Level = level; return m; });
        }

        void Load(string mapId, Func<GameObject, ModeController> makeMode)
        {
            // Switch the old map and mode off right away (Destroy only happens at the end of the frame),
            // so the new map's monsters can't latch onto the old map's walking grid.
            if (Mode != null) { Mode.gameObject.SetActive(false); Destroy(Mode.gameObject); }
            Mode = null;
            if (Map != null) { Map.gameObject.SetActive(false); Destroy(Map.gameObject); }
            Map = null;
            SetObjective("");
            Player.RightGrab.Drop();
            Player.LeftGrab.Drop();

            Map = GameMap.Create(mapId);
            Map.ApplyMood(Player.Camera, _sun);
            if (mapId == "hub") HubBoards.Build(Map);
            Player.Tools.SetAllowed(Map.AllowPickaxe, Map.AllowGun);
            Player.Teleport(Map.Spawn.position, Map.Spawn.rotation.eulerAngles.y);

            var modeGo = new GameObject("Mode");
            Mode = makeMode(modeGo);
            Mode.Begin();
        }

        public void Respawn()
        {
            if (Map != null) Player.Teleport(Map.Spawn.position, Map.Spawn.rotation.eulerAngles.y);
        }

        // ------------------------------------------------------------ HUD

        public void ShowHud(string text, float seconds)
        {
            if (_hud == null) return;
            _hud.text = text;
            _hudTimer = seconds;
        }

        public void SetObjective(string text)
        {
            if (_objective != null) _objective.text = text;
        }

        void Update()
        {
            Save.Tick();
            if (_hudTimer > 0f)
            {
                _hudTimer -= Time.deltaTime;
                if (_hudTimer <= 0f && _hud != null) _hud.text = "";
            }

            // Back to the hub: H on PC, hold X for 1.5 s in VR.
            if (Map != null && Map.Id != "hub")
            {
                if (!Player.InVR && Keys.Down(KeyCode.H)) { GoHub(); return; }
                if (Player.InVR)
                {
                    if (XRInputs.Primary(XRNode.LeftHand))
                    {
                        _hubHold += Time.deltaTime;
                        if (_hubHold > 1.5f) { _hubHold = 0f; GoHub(); return; }
                    }
                    else _hubHold = 0f;
                }
            }

            // Online: clients follow the host to whatever map they're on.
            if (Net != null && Net.InRoom && !Net.IsHost && !string.IsNullOrEmpty(Net.HostMap) && Map != null && Net.HostMap != Map.Id)
            {
                string target = Net.HostMap;
                ShowHud("Following the host to " + MapCatalog.Get(target).Name, 2f);
                Load(target, go => go.AddComponent<FreeRoam>());
            }
        }

        // ------------------------------------------------------------ testing helpers
        // Only reachable from the browser's developer console, e.g.
        //   unityInstance.SendMessage('Boscis', 'DevTeleport', '17,0,-3,0')
        // They let the PC test version jump straight to things instead of walking there.

        public void DevTeleport(string args)
        {
            var p = args.Split(',');
            if (p.Length < 3) return;
            float x = float.Parse(p[0], System.Globalization.CultureInfo.InvariantCulture);
            float y = float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture);
            float z = float.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture);
            float yaw = p.Length > 3 ? float.Parse(p[3], System.Globalization.CultureInfo.InvariantCulture) : 0f;
            Player.Teleport(new Vector3(x, y, z), yaw);
        }

        public void DevLook(string pitch) => Player.DevPitch(float.Parse(pitch, System.Globalization.CultureInfo.InvariantCulture));
        public void DevStory(string level) => StartStory(int.Parse(level));
        public void DevMode(string modeAndMap)
        {
            var p = modeAndMap.Split(',');
            if (Enum.TryParse(p[0], out GameMode m)) StartMode(m, p.Length > 1 ? p[1] : "school");
        }
        public void DevHub(string _) => GoHub();

        void OnApplicationPause(bool paused) { if (paused) Save.Flush(); }
        void OnApplicationQuit() => Save.Flush();
    }
}
