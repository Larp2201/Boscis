using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// What you see instead of the Unity logo: black, and Boscis' head in fat pixels that jumps to another style every 70 thousandths of a
    /// second. All styles are equally bright (tools/textures/make_loading.py): it glitches, but it never flashes.
    /// The head hangs in the room and drifts after you when you turn: a picture glued to your eyes makes people sick.
    /// </summary>
    public class Loading : MonoBehaviour
    {
        const int Styles = 10, Bits = 14;
        const float Beat = 0.07f, Size = 1.15f, Far = 1.7f, Fade = 0.25f;

        static Loading _on;
        /// <summary>Somebody is looking at the head right now.</summary>
        public static bool Up => _on != null;

        Transform _eyes, _head;
        Material _black, _picture;
        Mesh _mesh;
        Vector3[] _home, _now;
        float _t, _long, _next, _yaw;
        int _style;

        /// <summary>Black with the head in it for this long. It's whole from the start: only its style changes (Larp wants no pieces flying together).</summary>
        public static void Show(Transform eyes, float seconds)
        {
            if (_on != null) { _on._long = Mathf.Max(_on._long, _on._t + seconds); return; }
            var tex = Resources.Load<Texture2D>("Loading/head");
            var shader = Resources.Load<Shader>("Shaders/Loading");
            if (tex == null || shader == null) return;
            _on = new GameObject("Loading").AddComponent<Loading>();
            _on.Build(eyes, seconds, tex, shader);
        }

        void Build(Transform eyes, float seconds, Texture2D tex, Shader shader)
        {
            _eyes = eyes;
            _long = seconds;
            _yaw = eyes.eulerAngles.y;
            _black = new Material(shader) { name = "Black", renderQueue = 4800 };
            _black.SetColor("_Color", Color.black);
            _picture = new Material(shader) { name = "Head", renderQueue = 4801 };
            _picture.SetTexture("_BaseMap", tex);
            _picture.SetTextureScale("_BaseMap", new Vector2(1f / Styles, 1f));
            var ball = Make.Shape(PrimitiveType.Sphere, transform, "Dark", Vector3.zero, Vector3.one * 6f, "Black");
            var c = ball.GetComponent<Collider>();
            if (c != null) Destroy(c);
            ball.GetComponent<MeshRenderer>().sharedMaterial = _black;

            int n = Bits * Bits;
            _home = new Vector3[n * 4];
            _now = new Vector3[n * 4];
            var uv = new Vector2[n * 4];
            var tris = new int[n * 6];
            for (int i = 0; i < n; i++)
            {
                int x = i % Bits, y = i / Bits;
                for (int k = 0; k < 4; k++)
                {
                    var at = new Vector2((x + (k & 1)) / (float)Bits, (y + (k >> 1)) / (float)Bits);
                    uv[i * 4 + k] = at;
                    _home[i * 4 + k] = new Vector3((at.x - 0.5f) * Size, (at.y - 0.5f) * Size, 0);
                }
                int v = i * 4, t = i * 6;
                tris[t] = v; tris[t + 1] = v + 2; tris[t + 2] = v + 1; tris[t + 3] = v + 1; tris[t + 4] = v + 2; tris[t + 5] = v + 3;
            }
            _mesh = new Mesh { name = "Head" };
            _mesh.vertices = _home;
            _mesh.uv = uv;
            _mesh.triangles = tris;
            _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4f);
            var h = new GameObject("Head");
            h.transform.SetParent(transform, false);
            h.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var r = h.AddComponent<MeshRenderer>();
            r.sharedMaterial = _picture;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _head = h.transform;
            Layers.SetRecursive(gameObject, Layers.HudOnly);
            Glitch();
            LateUpdate();
        }

        void Glitch()
        {
            int s = Random.Range(0, Styles - 1);
            _style = s >= _style ? s + 1 : s;
            _picture.SetTextureOffset("_BaseMap", new Vector2(_style / (float)Styles, 0));
            // Every now and then a row slips sideways by a few pixels.
            int row = Random.Range(0, Bits * 2);
            float slip = Random.Range(-3, 4) * Size / 56f;
            for (int i = 0; i < Bits * Bits; i++)
            {
                var off = new Vector3(i / Bits == row ? slip : 0f, 0, 0);
                for (int c = 0; c < 4; c++) _now[i * 4 + c] = _home[i * 4 + c] + off;
            }
            _mesh.vertices = _now;
        }

        void LateUpdate()
        {
            if (_eyes == null) { Destroy(gameObject); return; }
            // A map that takes long to build is one long frame: it shouldn't use up the time the head is on.
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            _t += dt;
            _next -= dt;
            if (_next <= 0f) { _next = Beat; Glitch(); }
            Vector3 f = _eyes.forward;
            if (new Vector2(f.x, f.z).sqrMagnitude > 0.05f) _yaw = Mathf.LerpAngle(_yaw, Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, 1f - Mathf.Exp(-5f * dt));
            transform.position = _eyes.position;
            var q = Quaternion.Euler(0, _yaw, 0);
            _head.SetPositionAndRotation(_eyes.position + q * new Vector3(0, -0.03f, Far), q);
            float a = Mathf.Clamp01((_long + Fade - _t) / Fade);
            _black.SetColor("_Color", new Color(0, 0, 0, a));
            _picture.SetColor("_Color", new Color(1, 1, 1, a));
            if (_t > _long + Fade) Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (_on == this) _on = null;
            if (_black != null) Destroy(_black);
            if (_picture != null) Destroy(_picture);
            if (_mesh != null) Destroy(_mesh);
        }
    }
}
