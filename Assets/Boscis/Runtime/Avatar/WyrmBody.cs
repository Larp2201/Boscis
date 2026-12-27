using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// The Whispering Wyrm: ten metres of pale snake with a face on the front. The body is one skin over a row of points that follow each other,
    /// so it really winds around corners and up stairs. The head's model: tools/blender/make_monsters.py.
    /// </summary>
    public class WyrmBody : MonoBehaviour
    {
        const int Points = 15, Between = 3, Round = 12, Rows = (Points - 1) * Between + 1;
        const float Gap = 0.72f, HeadSize = 1.45f;
        /// <summary>A doll in a menu: it lies curled up.</summary>
        public bool Tame;
        /// <summary>What you can hit: the head, then the body from front to back.</summary>
        public readonly List<Transform> Pieces = new List<Transform>();
        public static int Awake_;
        readonly Vector3[] _at = new Vector3[Points], _shown = new Vector3[Points];
        readonly float[] _floor = new float[Points];
        Vector3[] _v, _n;
        Mesh _mesh;
        MeshRenderer _skin;
        float _phase, _rear, _whisper = 4f, _dead;
        int _look, _burst, _drawn = -1;
        bool _laid;

        public static WyrmBody Create(Transform parent, int seed)
        {
            var go = new GameObject("Wyrm");
            go.transform.SetParent(parent, false);
            var w = go.AddComponent<WyrmBody>();
            w._phase = seed * 1.3f;
            var head = new GameObject("Face").transform;
            head.SetParent(go.transform, false);
            head.localScale = Vector3.one * HeadSize;
            Make.Model("WyrmHead", head);
            w.Pieces.Add(head);
            for (int i = 1; i < Points; i++) { var hold = new GameObject("Piece" + i).transform; hold.SetParent(go.transform, false); w.Pieces.Add(hold); }
            w.Build();
            w.Curl();
            return w;
        }

        void OnDestroy() { if (_mesh != null) Destroy(_mesh); }

        /// <summary>How thick it is, k = 0 at the neck to 1 at the tip of its tail. Lumps like knuckles, because it has too many joints.</summary>
        static float Thick(float k)
        {
            float lump = Mathf.Pow(Mathf.Max(0f, Mathf.Cos(k * 6.2832f * 6f)), 6f) * 0.055f;
            return Mathf.Lerp(0.27f, 0.42f, Mathf.Clamp01(k * 5f)) * Mathf.Sqrt(Mathf.Clamp01((1.002f - k) * 2.6f)) + lump * Mathf.Clamp01((0.9f - k) * 5f);
        }

        void Build()
        {
            int per = Round + 1;
            _v = new Vector3[Rows * per];
            _n = new Vector3[_v.Length];
            var uv = new Vector2[_v.Length];
            var c = new Color[_v.Length];
            var t = new int[(Rows - 1) * Round * 6];
            for (int r = 0; r < Rows; r++)
                for (int a = 0; a < per; a++)
                {
                    int i = r * per + a;
                    float k = r / (Rows - 1f), under = Mathf.Clamp01(-Mathf.Sin(a * 6.2832f / Round) * 1.3f - 0.1f);
                    uv[i] = new Vector2(a / (float)Round * 2.4f, k * Gap * (Points - 1));
                    float blotch = Mathf.PerlinNoise(k * 21f, a % Round * 0.55f + 3f), g = 0.72f + 0.36f * Mathf.PerlinNoise(k * 60f + 9f, a % Round * 0.9f);
                    c[i] = Color.Lerp(new Color(g, g * 0.97f, g * 0.95f), new Color(0.40f, 0.27f, 0.26f), Mathf.Clamp01((blotch - 0.5f) * 2.4f) * 0.7f + under * 0.35f);
                    c[i].a = 1f;
                    if (r == Rows - 1 || a == Round) continue;
                    int q = (r * Round + a) * 6;
                    t[q] = i; t[q + 1] = i + 1; t[q + 2] = i + per;
                    t[q + 3] = i + 1; t[q + 4] = i + per + 1; t[q + 5] = i + per;
                }
            _mesh = new Mesh { name = "WyrmSkin" };
            _mesh.MarkDynamic();
            _mesh.vertices = _v;
            _mesh.normals = _n;
            _mesh.uv = uv;
            _mesh.colors = c;
            _mesh.triangles = t;
            var go = new GameObject("Skin");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _skin = go.AddComponent<MeshRenderer>();
            _skin.sharedMaterial = Palette.Mat("Wyrm");
        }

        /// <summary>Pulls the skin over the points (in this object's own space).</summary>
        void Dress()
        {
            int per = Round + 1;
            for (int r = 0; r < Rows; r++)
            {
                int s = Mathf.Min(r / Between, Points - 2);
                float f = r / (float)Between - s;
                Vector3 a = _shown[Mathf.Max(0, s - 1)], b = _shown[s], c = _shown[s + 1], d = _shown[Mathf.Min(Points - 1, s + 2)];
                Vector3 p = 0.5f * (2f * b + (c - a) * f + (2f * a - 5f * b + 4f * c - d) * f * f + (3f * b - a - 3f * c + d) * f * f * f);
                Vector3 way = 0.5f * (c - a + 2f * (2f * a - 5f * b + 4f * c - d) * f + 3f * (3f * b - a - 3f * c + d) * f * f);
                if (way.sqrMagnitude < 1e-6f) way = c - b;
                Vector3 side = Vector3.Cross(Vector3.up, way);
                side = side.sqrMagnitude < 1e-6f ? Vector3.right : side.normalized;
                Vector3 up = Vector3.Cross(way, side).normalized;
                float k = r / (Rows - 1f), wide = Thick(k) * (1f + 0.035f * Mathf.Sin(_phase * 2.2f - k * 14f));
                for (int j = 0; j < per; j++)
                {
                    float t = j * 6.2832f / Round;
                    Vector3 o = side * Mathf.Cos(t) + up * Mathf.Sin(t);
                    _v[r * per + j] = p + o * wide;
                    _n[r * per + j] = o;
                }
            }
            _mesh.vertices = _v;
            _mesh.normals = _n;
            _mesh.RecalculateBounds();
        }

        /// <summary>Lying in a coil with its head up, where nothing moves it.</summary>
        void Curl()
        {
            for (int i = 0; i < Points; i++) _shown[i] = Rest(i) + Vector3.up * Mathf.Sin(_phase * 1.4f - i * 0.6f) * 0.012f;
            Pieces[0].localPosition = Rest(0) + new Vector3(0, 0.02f, 0.38f);
            Pieces[0].localRotation = Quaternion.Euler(Mathf.Sin(_phase) * 2f, 0, 0);
            for (int i = 1; i < Points; i++) Pieces[i].localPosition = _shown[i];
            Dress();
        }

        static Vector3 Rest(int i)
        {
            if (i == 0) return new Vector3(0, 1.62f, 0.30f);
            if (i == 1) return new Vector3(0, 1.36f, -0.24f);
            if (i == 2) return new Vector3(0.02f, 0.78f, -0.5f);
            float a = (i - 3) * 44f * Mathf.Deg2Rad, r = 1.0f - Mathf.Max(0, i - 10) * 0.05f;
            return new Vector3(0.2f + Mathf.Sin(a) * r, i > 10 ? 0.4f + (i - 10) * 0.16f : 0.38f, 0.15f - Mathf.Cos(a) * r);
        }

        public void Animate(float speed, bool angry)
        {
            float dt = Time.deltaTime, s = Mathf.Abs(transform.lossyScale.y);
            _phase += dt * (1.2f + speed * 1.1f);
            if (Tame || gameObject.layer == Layers.HudOnly) { Curl(); return; }
            if (_drawn == Time.frameCount) return; // a costume is asked twice
            _drawn = Time.frameCount;
            Awake_ = Time.frameCount;
            // Going about it keeps its face low; when it hears something it rises and looks.
            _rear = Mathf.Lerp(_rear, angry ? 0.45f + 0.25f * Mathf.Sin(_phase * 0.7f) : Mathf.Clamp01(1f - speed * 0.35f), 1f - Mathf.Exp(-3f * dt));
            Vector3 head = transform.TransformPoint(new Vector3(Mathf.Sin(_phase * 0.8f) * 0.18f, Mathf.Lerp(0.82f, 1.62f, _rear) + Mathf.Sin(_phase * 1.7f) * 0.05f, 0.1f));
            if (!_laid || (head - _at[0]).sqrMagnitude > 36f)
            {
                _laid = true;
                for (int i = 0; i < Points; i++) { _at[i] = head - transform.forward * Gap * s * i; _floor[i] = transform.position.y; }
            }
            _at[0] = head;
            _floor[0] = transform.position.y;
            // One point a frame feels where the ground is: they're never all wrong at once.
            _look = _look % (Points - 1) + 1;
            RaycastHit hit;
            if (Physics.Raycast(_at[_look] + Vector3.up * 0.5f, Vector3.down, out hit, 4f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) _floor[_look] = hit.point.y;
            for (int i = 1; i < Points; i++)
            {
                float high = i == 1 ? Mathf.Lerp(0.6f, 1.36f, _rear) : i == 2 ? Mathf.Lerp(0.42f, 0.78f, _rear) : 0.38f;
                _at[i].y = Mathf.Lerp(_at[i].y, _floor[i] + high * s, 1f - Mathf.Exp(-9f * dt));
                Vector3 d = _at[i] - _at[i - 1];
                _at[i] = _at[i - 1] + (d.sqrMagnitude > 1e-5f ? d.normalized : -transform.forward) * Gap * s;
            }
            for (int i = 0; i < Points; i++)
            {
                Vector3 way = _at[Mathf.Max(0, i - 1)] - _at[Mathf.Min(i + 1, Points - 1)];
                Vector3 side = Vector3.Cross(Vector3.up, way);
                Vector3 at = _at[i] + (side.sqrMagnitude > 1e-5f ? side.normalized : Vector3.zero) * Mathf.Sin(_phase * 1.5f - i * 0.8f) * Mathf.Min(i, 3) * 0.06f * s;
                _shown[i] = transform.InverseTransformPoint(at);
                if (i > 0) Pieces[i].localPosition = _shown[i];
            }
            Dress();
            // The face looks ahead, a little to one side, then to the other. Sometimes its head just tips over.
            Quaternion look = transform.rotation * Quaternion.Euler(angry ? Random.Range(-1.5f, 1.5f) : Mathf.Sin(_phase * 0.6f) * 6f, Mathf.Sin(_phase * 0.45f) * (angry ? 5f : 24f), Mathf.Sin(_phase * 0.31f) * (angry ? 12f : 20f));
            Pieces[0].SetPositionAndRotation(_at[0] + look * new Vector3(0, 0.02f, 0.38f) * s, look);
            _whisper -= dt;
            if (_whisper > 0f) return;
            _whisper = Random.Range(2.5f, 6f);
            Sfx.Play(Sfx.Whisper, _at[Random.Range(0, Points)], angry ? 0.9f : 0.5f);
        }

        /// <summary>Dead: it bursts, from the face to the tail.</summary>
        public void Fall()
        {
            _dead += Time.deltaTime;
            while (_burst < Points && _dead > 0.1f + _burst * 0.13f)
            {
                var p = Pieces[_burst];
                if (_burst == 0) p.gameObject.SetActive(false);
                for (int i = 0; i <= _burst && _burst + 1 < Points; i++) _shown[i] = _shown[_burst + 1]; // the skin pulls back to what's left
                Dress();
                Gore.Burst(p.position, Vector3.up, 18);
                Lump.Throw(p.position, Vector3.up * 2.4f, 2, Save.Gore ? Inside.Flesh : Inside.Stuffing);
                Sfx.Play(Sfx.Splat, p.position, 0.7f);
                _burst++;
            }
            if (_burst >= Points && _skin.enabled) _skin.enabled = false;
        }
    }
}
