using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// How you go into a map: the air tears open in front of you, you see where it leads, and it swallows you. Then a tunnel, for as long
    /// as the map takes to build, and a hole at its end that opens on the new place.
    /// It comes to you: you don't move, so nobody gets sick.
    /// </summary>
    public class Portal : MonoBehaviour
    {
        public const float Swallow = 2.1f; // from the first spark until you're in it
        const float Radius = 1.5f, Out = 1.1f;
        static Portal _on;
        static readonly int Open = Shader.PropertyToID("_Open"), Speed = Shader.PropertyToID("_Speed"), Alpha = Shader.PropertyToID("_Alpha");

        /// <summary>You're in the tunnel: nothing else has to hide the building of the map.</summary>
        public static bool Up => _on != null;

        Transform _eyes, _gate, _ball;
        Material _hole, _tunnel;
        Vector3 _from;
        Quaternion _way;
        float _t, _end = -1f, _far;
        bool _inside;
        int _waited;
        AudioSource _hum;

        /// <summary>Opens one in front of you. Building the map is up to somebody else: <see cref="Arrive"/> when it's there.</summary>
        public static void Enter(Transform eyes, string map)
        {
            var shader = Resources.Load<Shader>("Shaders/Portal");
            if (shader == null || _on != null) return;
            _on = new GameObject("Portal").AddComponent<Portal>();
            DontDestroyOnLoad(_on.gameObject);
            _on.Build(eyes, shader, map);
        }

        static Color GlowOf(string map)
        {
            int h = 0;
            foreach (char c in map ?? "") h = h * 31 + c;
            return Color.HSVToRGB(Mathf.Repeat(0.52f + (h & 255) / 255f * 0.42f, 1f), 0.75f, 1f); // blue, violet, pink: never the green of a menu
        }

        void Build(Transform eyes, Shader shader, string map)
        {
            _eyes = eyes;
            var pic = ModePictures.OfMap(map);
            var glow = GlowOf(map);
            float yaw = eyes.eulerAngles.y;
            _way = Quaternion.Euler(0, yaw, 0);
            _from = eyes.position + _way * new Vector3(0, 0.12f, 3.1f);
            _hole = Mat(shader, 0f, 3050, pic, glow, 4f);
            _tunnel = Mat(shader, 1f, 4700, pic, glow, 8f);
            _gate = Piece("Gate", Disc(), _hole);
            _gate.localScale = Vector3.one * Radius * 1.3f;
            _ball = Piece("Tunnel", null, _tunnel);
            _ball.localScale = Vector3.one * 5f;
            _ball.gameObject.SetActive(false);
            Sfx.Play(Sfx.Power, _from, 0.8f);
            _hum = Sfx.Looped(_gate.gameObject, Sfx.JetLoop, 0f, false);
            LateUpdate();
        }

        static Material Mat(Shader shader, float kind, int queue, Texture pic, Color glow, float test)
        {
            var m = new Material(shader) { name = "Portal", renderQueue = queue };
            m.SetFloat("_Kind", kind);
            m.SetFloat("_ZTest", test);
            m.SetFloat(Open, 0f);
            if (pic != null) m.SetTexture("_MainTex", pic);
            m.SetColor("_Glow", glow.linear);
            return m;
        }

        Transform Piece(string name, Mesh mesh, Material mat)
        {
            var go = mesh == null ? Make.Shape(PrimitiveType.Sphere, transform, name, Vector3.zero, Vector3.one, "Black") : new GameObject(name);
            go.transform.SetParent(transform, false);
            if (mesh != null) { go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>(); }
            var c = go.GetComponent<Collider>();
            if (c != null) Destroy(c);
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            Layers.SetRecursive(go, Layers.HudOnly);
            return go.transform;
        }

        static Mesh _disc;
        static Mesh Disc()
        {
            if (_disc != null) return _disc;
            _disc = new Mesh { name = "PortalGate" };
            _disc.vertices = new[] { new Vector3(-1, -1, 0), new Vector3(1, -1, 0), new Vector3(1, 1, 0), new Vector3(-1, 1, 0) };
            _disc.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            _disc.RecalculateBounds();
            return _disc;
        }

        /// <summary>The new map stands: out you come.</summary>
        public static void Arrive()
        {
            if (_on == null) return;
            _on.In();
            _on._waited = 0;
            _on._end = 0f;
            _on._way = Quaternion.Euler(0, _on._eyes.eulerAngles.y, 0);
        }

        void In()
        {
            if (_inside) return;
            _inside = true;
            _gate.gameObject.SetActive(false);
            _ball.gameObject.SetActive(true);
        }

        void LateUpdate()
        {
            if (_eyes == null) { Destroy(gameObject); return; }
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            _t += dt;
            if (!_inside)
            {
                float open = Mathf.Clamp01(_t / 0.9f), come = Mathf.Clamp01((_t - 1.05f) / (Swallow - 1.05f));
                open = 1f - (1f - open) * (1f - open);
                _hole.SetFloat(Open, open);
                come = come * come * come;
                Vector3 to = _eyes.position + _eyes.forward * 0.05f;
                _gate.position = Vector3.Lerp(_from, to, come);
                _gate.rotation = _way;
                _gate.localScale = Vector3.one * Radius * (1.3f + come * 1.9f);
                if (_hum != null) { _hum.volume = 0.25f * open + 0.35f * come; _hum.pitch = 0.5f + open * 0.3f + come * 0.7f; }
                if (Random.value < dt * 40f) Gore.Spore(_from + _way * (Quaternion.Euler(0, 0, Random.Range(0f, 360f)) * Vector3.right * Radius * open), _way * Random.insideUnitSphere * 1.2f, 0.8f);
                var g = Game.Instance;
                if (g != null && Time.frameCount % 5 == 0) g.Player.Buzz(0.1f + come * 0.7f, 0.05f);
                if (_t >= Swallow - 0.12f) { In(); Sfx.Play(Sfx.Whoosh2, _eyes.position, 1f); }
            }
            _far += dt * (_end < 0f ? 1.1f : 0.5f);
            if (!_inside) return;
            _ball.SetPositionAndRotation(_eyes.position, _way);
            _tunnel.SetFloat(Speed, _far);
            if (_end < 0f)
            {
                // The host changed its mind, or the room fell apart: don't leave anybody in here.
                if (_t > Swallow + 9f) Arrive();
                return;
            }
            // The first pictures of a new map come slowly: wait for them.
            if (_waited++ < 6) return;
            _end += dt;
            float k = Mathf.Clamp01((_end - 0.25f) / Out);
            _tunnel.SetFloat(Open, k * k * (3f - 2f * k));
            if (_hum != null) _hum.volume = 0.6f * (1f - k);
            if (k >= 1f) Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (_on == this) _on = null;
            if (_hole != null) Destroy(_hole);
            if (_tunnel != null) Destroy(_tunnel);
        }
    }
}
