using UnityEngine;
using UnityEngine.Rendering;

namespace Boscis
{
    /// <summary>Builds the whole game at startup: lighting, the School, the player, the lobby and the modes.</summary>
    public class Game : MonoBehaviour
    {
        public static Game Instance { get; private set; }
        public GameMap Map { get; private set; }
        public PlayerRig Player { get; private set; }
        public MonsterMode Rounds { get; private set; }
        public Lobby Lobby { get; private set; }

        TextMesh _hud;
        float _hudTimer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance != null) return;
            new GameObject("Boscis").AddComponent<Game>();
        }

        void Awake()
        {
            Instance = this;
            Layers.Setup();
            Time.fixedDeltaTime = 1f / 72f;
            Application.targetFrameRate = 120;

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.62f, 0.62f, 0.68f);
            RenderSettings.fog = false;
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.05f;
            sun.color = new Color(1f, 0.96f, 0.88f);
            sun.shadows = LightShadows.None;
            sun.transform.rotation = Quaternion.Euler(55f, -35f, 0f);
        }

        void Start()
        {
            Map = new GameObject("School").AddComponent<SchoolMap>();
            Map.Build();

            Player = PlayerRig.Create(Map.LobbySpawn.position, Map.LobbySpawn.rotation.eulerAngles.y);
            _hud = Make.Text(Player.Camera.transform, "", new Vector3(0, -0.2f, 0.9f), 0.035f, Color.white);

            Rounds = gameObject.AddComponent<MonsterMode>();
            Rounds.Init(this);
            Lobby = gameObject.AddComponent<Lobby>();
            Lobby.Init(this);

            ShowHud("Welcome to Boscis!\nMove by pushing the ground with your hands.", 6f);
        }

        public void ShowHud(string text, float seconds)
        {
            if (_hud == null) return;
            _hud.text = text;
            _hudTimer = seconds;
        }

        void Update()
        {
            if (_hudTimer > 0f)
            {
                _hudTimer -= Time.deltaTime;
                if (_hudTimer <= 0f && _hud != null) _hud.text = "";
            }
        }

        public void Respawn()
        {
            Player.Teleport(Map.LobbySpawn.position, Map.LobbySpawn.rotation.eulerAngles.y);
        }
    }
}
