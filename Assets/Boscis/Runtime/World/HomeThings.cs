using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// Lights in a computer and its keyboard that go through all the colours of the rainbow, one lamp after the other.
    /// Everything made of the materials Rgb0 to Rgb5 joins in; <see cref="On"/> adds the shine on the floor and the wall next to it.
    /// </summary>
    public class RgbGlow : MonoBehaviour
    {
        const float Round = 9f; // seconds for a whole rainbow
        static Texture2D _soft;
        Material _shine;
        Vector3[] _at, _way;
        float[] _size;

        public static RgbGlow On(Transform parent, Vector3[] at, Vector3[] way, float[] size)
        {
            var go = new GameObject("RgbGlow");
            go.transform.SetParent(parent, false);
            var g = go.AddComponent<RgbGlow>();
            g._at = at; g._way = way; g._size = size;
            return g;
        }

        void Start()
        {
            var shader = Resources.Load<Shader>("Shaders/WorldText");
            if (shader == null || _at == null) return;
            if (_soft == null)
            {
                const int n = 64;
                var px = new Color32[n * n];
                for (int i = 0; i < px.Length; i++)
                {
                    float x = (i % n + 0.5f) / n * 2f - 1f, y = (i / n + 0.5f) / n * 2f - 1f, k = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y));
                    px[i] = new Color32(255, 255, 255, (byte)(k * k * (3f - 2f * k) * 255f));
                }
                _soft = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Shine" };
                _soft.SetPixels32(px);
                _soft.Apply(false, true);
            }
            _shine = new Material(shader) { name = "Shine", mainTexture = _soft, renderQueue = 2990 };
            var mesh = new Mesh { name = "Shine" };
            var v = new Vector3[_at.Length * 4];
            var uv = new Vector2[v.Length];
            var c = new Color32[v.Length];
            var t = new int[_at.Length * 6];
            for (int i = 0; i < _at.Length; i++)
            {
                var q = Quaternion.LookRotation(-_way[i], Mathf.Abs(_way[i].y) > 0.9f ? Vector3.forward : Vector3.up);
                for (int k = 0; k < 4; k++)
                {
                    float x = k == 1 || k == 2 ? 1f : -1f, y = k > 1 ? 1f : -1f;
                    v[i * 4 + k] = _at[i] + q * new Vector3(x, y, 0) * _size[i];
                    uv[i * 4 + k] = new Vector2(x * 0.5f + 0.5f, y * 0.5f + 0.5f);
                    c[i * 4 + k] = new Color32(255, 255, 255, 255);
                }
                int b = i * 4, a = i * 6;
                t[a] = b; t[a + 1] = b + 2; t[a + 2] = b + 1; t[a + 3] = b; t[a + 4] = b + 3; t[a + 5] = b + 2;
            }
            mesh.vertices = v; mesh.uv = uv; mesh.colors32 = c; mesh.triangles = t;
            mesh.RecalculateBounds();
            gameObject.layer = Layers.Small;
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            gameObject.AddComponent<OwnMesh>();
            var r = gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = _shine;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        void Update()
        {
            float h = Time.time / Round;
            for (int i = 0; i < 6; i++) Palette.Mat("Rgb" + i).SetColor("_BaseColor", Color.HSVToRGB(Mathf.Repeat(h - i / 6f, 1f), 0.82f, 1f));
            // In the box itself, and what falls out of it: the colour of the middle fan.
            Color mid = Color.HSVToRGB(Mathf.Repeat(h - 1f / 6f, 1f), 0.85f, 1f);
            Palette.Mat("RgbDim").SetColor("_BaseColor", new Color(mid.r * 0.24f + 0.02f, mid.g * 0.24f + 0.02f, mid.b * 0.24f + 0.02f, 1f));
            if (_shine == null) return;
            mid.a = 0.34f;
            _shine.SetColor("_Color", mid);
        }

        void OnDestroy() { if (_shine != null) Destroy(_shine); }
    }

    /// <summary>A door in a house: shut when nobody's there, and it swings open for whoever comes up to it. It never pushes anybody.</summary>
    public class SwingDoor : MonoBehaviour
    {
        float _shut, _wide, _open, _speed, _look;
        bool _near;

        public static SwingDoor Add(GameObject door, float degrees)
        {
            var d = door.AddComponent<SwingDoor>();
            d._shut = door.transform.localEulerAngles.y;
            d._wide = degrees;
            return d;
        }

        /// <summary>
        /// A door (tools/blender/make_doors.py) on its hinge. When it's shut it runs from there towards `shutTo` degrees (0 = +Z, 90 = +X);
        /// it opens by `degrees`. Seen from its outside the hinge is on the right-hand side. `wide` stretches it to fit.
        /// </summary>
        public static GameObject Hang(Transform parent, string model, Vector3 hinge, float shutTo, float degrees, float wide = 1f, float high = 1f, string recolor = null, Color? color = null)
        {
            var door = Make.Model(model, parent, recolor != null && color.HasValue ? new System.Collections.Generic.Dictionary<string, Material> { { recolor, GameMap.Shared(recolor, color.Value) } } : null);
            if (door == null) return null;
            GameMap.Unseen(door);
            door.transform.localPosition = hinge;
            door.transform.localRotation = Quaternion.Euler(0, shutTo + 90f, 0);
            door.transform.localScale = new Vector3(wide, high, 1f);
            Layers.SetRecursive(door, Layers.Small);
            if (Mathf.Abs(degrees) > 0.5f) Add(door, degrees);
            return door;
        }

        bool Close(Vector3 p)
        {
            Vector3 d = p - transform.position;
            return d.y > -0.6f && d.y < 2.4f && d.x * d.x + d.z * d.z < 1.75f * 1.75f;
        }

        void Update()
        {
            _look -= Time.deltaTime;
            if (_look <= 0f)
            {
                _look = 0.15f;
                bool was = _near;
                var me = Game.Instance != null ? Game.Instance.Player : null;
                // Nobody sees a door from the other end of the street.
                if (me != null && _open < 0.01f && (me.BodyPosition - transform.position).sqrMagnitude > 34f * 34f) { _look = 0.6f; return; }
                _near = me != null && Close(me.BodyPosition);
                if (!_near) foreach (var t in NetThing.All.Values) if (t != null && t.Avatar != null && Close(t.Centre)) { _near = true; break; }
                if (_near != was) Sfx.Play(_near ? Sfx.Creak : Sfx.Knock, transform.position + Vector3.up, 0.35f);
            }
            float to = _near ? 1f : 0f;
            if (Mathf.Abs(_open - to) < 0.0005f && Mathf.Abs(_speed) < 0.001f) return;
            _open = Mathf.SmoothDamp(_open, to, ref _speed, _near ? 0.16f : 0.4f);
            transform.localRotation = Quaternion.Euler(0, _shut + _wide * _open, 0);
        }
    }
}
