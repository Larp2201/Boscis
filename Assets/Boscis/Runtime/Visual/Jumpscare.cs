using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// It got you. First everything's black and quiet, one heartbeat... and then it's there, never the same way twice. Around you it's
    /// pitch dark, so all you see is it. Your view itself is never moved, and nothing flashes: that makes people sick, not scared.
    /// </summary>
    public class Jumpscare : MonoBehaviour
    {
        enum Way { Rush, Above, Side, Stare }

        const float Silence = 0.45f, Over = 0.16f;
        static int _last = -1;
        static Mesh _inside;

        MonsterVisual _it;
        Way _way;
        float _t, _eye, _near, _side, _hold;
        bool _screamed, _beat;
        Transform _dark;

        /// <summary>The moment before: everything else goes quiet.</summary>
        public bool Quiet => _t < Silence;

        public static Jumpscare Play(Transform eyes, MonsterKind kind)
        {
            var go = new GameObject("Jumpscare");
            go.transform.SetParent(eyes, false);
            var j = go.AddComponent<Jumpscare>();
            int way = Random.Range(0, 4);
            if (way == _last) way = (way + 1 + Random.Range(0, 3)) % 4;
            _last = way;
            j._way = (Way)way;
            j._side = Random.value < 0.5f ? -1f : 1f;
            j._hold = j._way == Way.Stare ? 0.75f : 0f;
            j._eye = Eye(kind);
            j._near = kind == MonsterKind.BunBun ? 0.5f : kind == MonsterKind.Brute || kind == MonsterKind.OreGolem || kind == MonsterKind.Gnash || kind == MonsterKind.Sporeback || kind == MonsterKind.Cinder || kind == MonsterKind.Clown || kind == MonsterKind.Diver || kind == MonsterKind.Wyrm || kind == MonsterKind.Warden || kind == MonsterKind.Krampus || kind == MonsterKind.Wendigo || kind == MonsterKind.Lurch ? 1.05f : 0.85f;
            // The dark: the inside of a black ball around your head.
            var dark = new GameObject("Dark");
            dark.transform.SetParent(go.transform, false);
            dark.transform.localScale = Vector3.one * 5.5f;
            dark.AddComponent<MeshFilter>().sharedMesh = Inside();
            var r = dark.AddComponent<MeshRenderer>();
            r.sharedMaterial = Palette.Mat("Darkness");
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            j._dark = dark.transform;
            j._it = MonsterVisual.Create(go.transform, kind, 3);
            j._it.Worn = true;
            Layers.SetRecursive(go, Layers.HudOnly);
            j._it.gameObject.SetActive(false);
            j.Update();
            return j;
        }

        /// <summary>How high its eyes are.</summary>
        static float Eye(MonsterKind kind)
        {
            switch (kind)
            {
                case MonsterKind.Brute: return 1.95f;
                case MonsterKind.Hollow: return 2.65f;
                case MonsterKind.Sporeback: return 1.5f;
                case MonsterKind.Shard: return 2.1f;
                case MonsterKind.Cinder: return 2.05f;
                case MonsterKind.Stitches: return 1.88f;
                case MonsterKind.Longneck: return 2.88f;
                case MonsterKind.Clown: return 1.92f;
                case MonsterKind.Diver: return 1.88f;
                case MonsterKind.Conductor: return 2.12f;
                case MonsterKind.Bacteria: return 2.78f;
                case MonsterKind.Partygoer: return 2.15f;
                case MonsterKind.Wyrm: return 1.82f;
                case MonsterKind.Lurch: return 1.92f;
                case MonsterKind.Krampus: return 2.22f;
                case MonsterKind.Wendigo: return 2.36f;
                case MonsterKind.Warden: return 2.78f;
                case MonsterKind.OreGolem: return 1.9f;
                case MonsterKind.Crawler: return 0.7f;
                case MonsterKind.Mimic: return 0.85f;
                case MonsterKind.Swarm: return 1f;
                case MonsterKind.BunBun: return 0.3f;
                default: return 1.75f;
            }
        }

        static Mesh Inside()
        {
            if (_inside != null) return _inside;
            var ball = Make.Shape(PrimitiveType.Sphere, null, "Ball", Vector3.zero, Vector3.one, "Darkness");
            _inside = Instantiate(ball.GetComponent<MeshFilter>().sharedMesh);
            Destroy(ball);
            var t = _inside.triangles;
            for (int i = 0; i < t.Length; i += 3) { int a = t[i]; t[i] = t[i + 1]; t[i + 1] = a; }
            _inside.triangles = t;
            _inside.name = "Inside";
            return _inside;
        }

        void Update()
        {
            _t += Time.deltaTime;
            var g = Game.Instance;
            if (!_beat) { _beat = true; Sfx.Play(Sfx.Heart, transform.position, 1f); g.Player.Buzz(0.35f, 0.08f); }
            float t = _t - Silence;
            if (t < 0f) { Torches.Fright = 0f; return; }
            if (!_it.gameObject.activeSelf) _it.gameObject.SetActive(true);
            // Stare: it was standing there all along. You can just make it out.
            float rush = t - _hold;
            if (rush < 0f) { Torches.Fright = 0.12f; Pose(2.4f, 0f, 0f, 0f, 0f, 0f); return; }
            if (!_screamed)
            {
                _screamed = true;
                Sfx.Play(Sfx.Jump, transform.position, 1f);
                Sfx.Play(Sfx.Scream, transform.position, 1f);
                Sfx.Play(Sfx.Slam, transform.position, 0.9f);
                g.Player.Buzz(1f, 0.9f);
            }
            const float show = 1.35f;
            if (rush > show + Over) { Destroy(gameObject); return; }
            if (rush > show) { _it.gameObject.SetActive(false); Torches.Fright = 0f; return; } // and black
            Torches.Fright = 1f;
            float k = Mathf.Clamp01(rush / 0.17f), hit = k * k, creep = Mathf.Clamp01((rush - 0.17f) / (show - 0.17f));
            float far = Mathf.Lerp(2.5f, _near, hit) - creep * 0.16f, shake = 0.045f * k;
            switch (_way)
            {
                case Way.Above: Pose(Mathf.Lerp(0.95f, _near, hit) - creep * 0.12f, Mathf.Lerp(1.6f, 0f, hit), 0f, 180f, shake, 0f); break;
                case Way.Side: Pose(Mathf.Lerp(1.5f, _near, hit) - creep * 0.16f, 0f, _side * Mathf.Lerp(80f, 0f, hit), _side * Mathf.Lerp(50f, 12f, hit), shake, 0f); break;
                default: Pose(far, 0f, 0f, 0f, shake, 0f); break;
            }
        }

        /// <summary>Puts its eyes this far in front of yours: <paramref name="up"/> above them, turned aside and rolled over.</summary>
        void Pose(float far, float up, float aside, float roll, float shake, float lean)
        {
            _it.Animate(shake > 0f ? 6f : 0f, shake > 0f);
            Quaternion q = Quaternion.Euler(0, aside, 0) * Quaternion.Euler(Random.Range(-60f, 60f) * shake, 180f + Random.Range(-80f, 80f) * shake, roll + Random.Range(-130f, 130f) * shake);
            Vector3 eye = Quaternion.Euler(0, aside, 0) * new Vector3(0, up, far) + Random.insideUnitSphere * shake;
            _it.transform.localRotation = q;
            _it.transform.localPosition = eye - q * new Vector3(0, _eye, 0);
        }

        void OnDestroy() => Torches.Fright = 0f;
    }

    /// <summary>A bloody hand on a wall: a palm, three fingers and a thumb, and it may slide down.</summary>
    public class Handprint : MonoBehaviour
    {
        static Mesh _left, _right;
        Transform _smear;
        float _long, _t;

        public static void Leave(Vector3 at, Vector3 normal, bool left, float slide)
        {
            if (_left == null) { _left = Shape(-1f); _right = Shape(1f); }
            var go = new GameObject("Handprint") { layer = Layers.Actor };
            go.transform.SetParent(GameMap.Loose, false);
            go.transform.position = at + normal * 0.006f;
            go.transform.rotation = Quaternion.LookRotation(-normal) * Quaternion.Euler(0, 0, Random.Range(-28f, 28f));
            go.transform.localScale = Vector3.one * Random.Range(1f, 1.25f);
            go.AddComponent<MeshFilter>().sharedMesh = left ? _left : _right;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Palette.Mat("Blood");
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Destroy(go, 45f);
            if (slide <= 0f) return;
            var h = go.AddComponent<Handprint>();
            h._long = slide;
            h._smear = Make.Box(go.transform, "Smear", Vector3.zero, new Vector3(0.07f, 0.01f, 0.002f), "Blood", 0f, false, 0f).transform;
            h._smear.rotation = Quaternion.LookRotation(-normal);
            h.Update();
        }

        void Update()
        {
            _t += Time.deltaTime;
            float len = _long * (1f - Mathf.Exp(-_t * 0.7f));
            _smear.position = transform.position + Vector3.down * len * 0.5f;
            _smear.localScale = new Vector3(0.075f, len, 0.002f);
            if (_t > 8f) enabled = false;
        }

        static Mesh Shape(float side)
        {
            var v = new List<Vector3>();
            var t = new List<int>();
            Blot(v, t, new Vector3(0, 0, 0), new Vector2(0.046f, 0.05f), 0f);
            for (int i = 0; i < 3; i++)
            {
                float a = (i - 1) * 17f;
                Blot(v, t, Quaternion.Euler(0, 0, -a) * new Vector3(0, 0.085f, 0), new Vector2(0.014f, 0.04f), -a);
            }
            Blot(v, t, new Vector3(-side * 0.058f, 0.012f, 0), new Vector2(0.013f, 0.032f), side * 52f);
            var m = new Mesh { name = "Handprint" };
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            var n = new Vector3[v.Count];
            var c = new Color32[v.Count];
            for (int i = 0; i < n.Length; i++) { n[i] = Vector3.back; c[i] = new Color32(255, 255, 255, 255); }
            m.normals = n;
            m.colors32 = c;
            m.RecalculateBounds();
            return m;
        }

        static void Blot(List<Vector3> v, List<int> t, Vector3 at, Vector2 size, float turn)
        {
            int first = v.Count;
            const int n = 16;
            v.Add(at);
            var q = Quaternion.Euler(0, 0, turn);
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n, w = 1f + 0.09f * Mathf.Sin(a * 3f + first) + 0.05f * Mathf.Sin(a * 7f);
                v.Add(at + q * new Vector3(Mathf.Cos(a) * size.x * w, Mathf.Sin(a) * size.y * w, 0));
            }
            for (int i = 0; i < n; i++) { t.Add(first); t.Add(first + 1 + (i + 1) % n); t.Add(first + 1 + i); }
        }
    }
}
