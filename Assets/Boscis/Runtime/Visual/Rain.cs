using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// Rain (switched on by hand, or on the VIDEO page). It knows how high the roofs round you are: it feels for them from above, a few spots a frame, and keeps that as a little picture
    /// the shaders read. So it stays dry under a roof, the ground outside gets wet and shiny, and drops burst where they land.
    /// </summary>
    public sealed class Rain : MonoBehaviour
    {
        const int Wide = 48;
        const float Cell = 1f;
        static readonly int RoofId = Shader.PropertyToID("_BoscisRoof"), RoofAtId = Shader.PropertyToID("_BoscisRoofAt"), WetId = Shader.PropertyToID("_BoscisWet"), HardId = Shader.PropertyToID("_BoscisRain");
        static Rain _me;
        static bool _may;
        /// <summary>For the playtest: 1 rains now, 0 doesn't, -1 as it comes.</summary>
        public static int Force = -1;
        public static float Much => _me != null ? _me._much : 0f;
        public static bool Falling => _me != null && _me._much > 0.05f;

        Texture2D _roof;
        readonly float[] _high = new float[Wide * Wide];
        readonly Color[] _px = new Color[Wide * Wide];
        readonly int[] _of = new int[Wide * Wide]; // which place on the map this pixel holds now
        GameMap _map;
        float _much, _wet, _clock, _write, _told;
        int _next;
        bool _changed;
        MeshRenderer _drops;
        AudioSource _sound;

        public static void Allow(bool on)
        {
            _may = on;
            if (!on && _me != null) { Destroy(_me.gameObject); _me = null; Shader.SetGlobalVector(WetId, Vector4.zero); }
            if (on && _me == null) _me = new GameObject("Rain").AddComponent<Rain>();
        }

        void Awake()
        {
            _roof = new Texture2D(Wide, Wide, TextureFormat.RGBAHalf, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, name = "Roofs" };
            _clock = Random.Range(0f, 40f);
            var go = new GameObject("Drops") { layer = Layers.Actor };
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = Shower();
            _drops = go.AddComponent<MeshRenderer>();
            _drops.sharedMaterial = new Material(Resources.Load<Shader>("Shaders/Rain"));
            _drops.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _drops.receiveShadows = false;
            _drops.enabled = false;
            _sound = gameObject.AddComponent<AudioSource>();
            _sound.clip = Sfx.RainLoop; _sound.loop = true; _sound.spatialBlend = 0f; _sound.volume = 0f;
        }

        void OnDestroy() { if (_roof != null) Destroy(_roof); if (_me == this) { _me = null; Shader.SetGlobalVector(WetId, Vector4.zero); } }

        /// <summary>One mesh: streaks (uv.y below 1.5) and the rings where drops land (above). Where each one is, the shader works out from the seed in its position.</summary>
        static Mesh Shower()
        {
            const int streaks = 1300, rings = 380;
            int n = streaks + rings;
            var v = new Vector3[n * 4]; var uv = new Vector2[n * 4]; var t = new int[n * 6];
            var was = Random.state;
            Random.InitState(7);
            for (int i = 0; i < n; i++)
            {
                var seed = new Vector3(Random.value, Random.value, Random.value);
                float kind = i < streaks ? 0f : 2f;
                for (int k = 0; k < 4; k++) { v[i * 4 + k] = seed; uv[i * 4 + k] = new Vector2(k % 2, k / 2 + kind); }
                int a = i * 4, b = i * 6;
                t[b] = a; t[b + 1] = a + 2; t[b + 2] = a + 1; t[b + 3] = a + 1; t[b + 4] = a + 2; t[b + 5] = a + 3;
            }
            Random.state = was;
            return new Mesh { name = "Rain", vertices = v, uv = uv, triangles = t, bounds = new Bounds(Vector3.zero, Vector3.one * 9999f) };
        }

        void LateUpdate()
        {
            var g = Game.Instance;
            if (g == null || g.Player == null || g.Map == null || !_may) return;
            if (g.Map != _map) { _map = g.Map; for (int i = 0; i < _of.Length; i++) { _of[i] = int.MinValue; _high[i] = 999f; _px[i] = new Color(999f, 0, 0, 0); } _changed = true; }
            _clock += Time.deltaTime;
            bool rains = _map.Rains && !Film.On && (Force >= 0 ? Force == 1 : Mathf.Repeat(_clock, 210f) < 130f);
            _much = Mathf.MoveTowards(_much, rains ? 1f : 0f, Time.deltaTime / 6f);
            if (Mathf.Abs(_much - _told) > 0.08f || _much != _told && (_much == 0f || _much == 1f)) { _told = _much; g.ApplyMood(); } // clouds come in and the light goes grey
            _wet = Mathf.MoveTowards(_wet, _much > 0.3f ? 1f : _map.Rains ? 0f : -1f, Time.deltaTime / (_much > 0.3f ? 14f : 40f));
            if (!_map.Rains) _wet = 0f;
            _wet = Mathf.Max(0f, _wet);
            Vector3 eye = g.Player.Camera.transform.position;
            if (_much > 0f || _wet > 0f) Feel(eye);
            _drops.enabled = _much > 0.02f && !_map.InCave(eye);
            Shader.SetGlobalVector(WetId, new Vector4(_wet, _much, 0, 0));
            Shader.SetGlobalVector(HardId, new Vector4(_much, _map.OpenSea ?? -999f, 0, 0));
            bool under = High(eye) > eye.y + 0.5f;
            float loud = _much * (under ? 0.10f : 0.26f) * Save.Data.Volume;
            _sound.volume = Mathf.MoveTowards(_sound.volume, loud, Time.deltaTime * 0.3f);
            if (_sound.volume > 0.005f && !_sound.isPlaying) _sound.Play();
            else if (_sound.volume <= 0.005f && _sound.isPlaying) _sound.Stop();
        }

        static int Place(int x, int z) => unchecked(x * 73856093 ^ z * 19349663);
        float High(Vector3 p) { int x = Mathf.FloorToInt(p.x / Cell), z = Mathf.FloorToInt(p.z / Cell), i = Mod(z) * Wide + Mod(x); return _of[i] == Place(x, z) ? _high[i] : -999f; }
        static int Mod(int a) { int m = a % Wide; return m < 0 ? m + Wide : m; }

        void Feel(Vector3 eye)
        {
            int cx = Mathf.FloorToInt(eye.x / Cell) - Wide / 2, cz = Mathf.FloorToInt(eye.z / Cell) - Wide / 2;
            for (int k = 0, rays = 0; k < 500 && rays < 40; k++)
            {
                _next = (_next + 1) % (Wide * Wide);
                // From the middle outwards would be nicer, but this is every spot within a second and never the same one twice.
                int hop = _next * 1009 % (Wide * Wide), x = cx + hop % Wide, z = cz + hop / Wide, i = Mod(z) * Wide + Mod(x), what = Place(x, z);
                if (_of[i] == what) continue;
                rays++;
                RaycastHit hit;
                float y = Physics.Raycast(new Vector3((x + 0.5f) * Cell, eye.y + 45f, (z + 0.5f) * Cell), Vector3.down, out hit, 90f, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? hit.point.y : -200f;
                _of[i] = what;
                _high[i] = y;
                _px[i] = new Color(y, 0, 0, 0);
                _changed = true;
            }
            _write -= Time.deltaTime;
            if (!_changed || _write > 0f) return;
            _changed = false;
            _write = 0.12f;
            _roof.SetPixels(_px);
            _roof.Apply(false);
            Shader.SetGlobalTexture(RoofId, _roof);
            Shader.SetGlobalVector(RoofAtId, new Vector4(1f / (Wide * Cell), Wide * Cell * 0.5f - 1.5f, 0, 0));
        }
    }
}
