using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// Thirty monkeys at once would be six hundred little pieces to draw. The ones close to you are whole; everybody further away is a handful of
    /// simple shapes in one mesh, made again for every picture: body, belly, nose, arms, hat, what's in their hand and what they sit on.
    /// </summary>
    public class Horde : MonoBehaviour
    {
        static Horde _on;
        /// <summary>How many it draws now (for the playtest).</summary>
        public static int Count => _on != null ? _on._n : 0;
        readonly List<Vector3> _v = new List<Vector3>(4096), _nn = new List<Vector3>(4096);
        readonly List<Color32> _c = new List<Color32>(4096);
        readonly List<int> _t = new List<int>(8192);
        Mesh _mesh;
        int _n;
        bool _none;
        readonly HashSet<MonkeyAvatar> _far = new HashSet<MonkeyAvatar>();

        public static Horde Begin(Transform on)
        {
            if (_on != null) return _on;
            var c = new GameObject("Horde").AddComponent<Horde>();
            c.transform.SetParent(on, false);
            return _on = c;
        }

        void Awake()
        {
            _mesh = new Mesh { name = "Crowd" };
            _mesh.MarkDynamic();
            gameObject.layer = Layers.Actor;
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var r = gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = Palette.Mat("White");
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void OnDestroy()
        {
            foreach (var a in _far) if (a != null) a.Distant(false);
            if (_mesh != null) Destroy(_mesh);
            if (_on == this) _on = null;
        }

        /// <summary>The more there are, the closer you have to be to see them whole.</summary>
        float Near { get { int p = Pace.Level; return (p == 0 ? 22f : p == 1 ? 17f : p == 2 ? 13f : 9f) * (_crowd < 9 ? 2.2f : _crowd < 18 ? 1.5f : 1f); } }
        int _crowd;

        void LateUpdate()
        {
            var g = Game.Instance;
            if (g == null || g.Player == null) return;
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            Vector3 eye = g.Player.Camera.transform.position;
            Vector3 look = g.Player.Camera.transform.forward;
            bool film = g.Player.Watching;
            _v.Clear(); _nn.Clear(); _c.Clear(); _t.Clear();
            _n = 0;
            float near = Near;
            int crowd = 0;
            foreach (var t in NetThing.All.Values)
                if (t != null && t.Avatar != null && (t.Kind == NetThing.Runner || t.Kind == NetThing.Corpse)) { crowd++; One(t.Avatar, t, eye, look, near, film); }
            foreach (var p in g.Net.Remotes) if (p != null && p.Avatar != null) { crowd++; One(p.Avatar, null, eye, look, near, film); }
            _crowd = crowd;
            if (_n == 0 && _none) return;
            _none = _n == 0;
            _mesh.Clear();
            _mesh.SetVertices(_v);
            _mesh.SetNormals(_nn);
            _mesh.SetColors(_c);
            _mesh.SetTriangles(_t, 0);
            _mesh.bounds = new Bounds(eye, Vector3.one * 600f);
        }

        void One(MonkeyAvatar a, NetThing t, Vector3 eye, Vector3 look, float near, bool film)
        {
            Vector3 d = a.Body.position - eye;
            float dist = d.magnitude;
            bool far = !film && a.Skinned && dist > (a.Far ? near : near + 2.5f);
            a.Distant(far);
            if (far) _far.Add(a); else _far.Remove(a);
            var steed = t != null ? t.Horse : null;
            if (steed != null) steed.Distant(far);
            if (!far || Vector3.Dot(d, look) < -4f || dist > 260f) return;
            _n++;
            Color32 fur = a.Hue, cloth = a.Coloured, dark = Color.Lerp(a.Hue, Color.black, 0.35f);
            var b = a.Body;
            Vector3 right = b.right;
            bool dressed = a.Issued.HasValue && !string.IsNullOrEmpty(a.Issued.Value.Coat);
            if (a.Has(BodyPart.Head)) Tube(b.TransformPoint(new Vector3(0, 0.13f, 0)), b.TransformPoint(new Vector3(0, -0.13f, 0.01f)), 0.07f, 0.115f, right, fur, 6, true);
            Tube(b.TransformPoint(new Vector3(0, -0.13f, 0)), b.TransformPoint(new Vector3(0, -0.36f, 0.02f)), 0.12f, 0.17f, right, dressed ? cloth : fur, 6, false);
            Tube(b.TransformPoint(new Vector3(0, -0.36f, 0.02f)), b.TransformPoint(new Vector3(0, -0.56f, 0)), 0.17f, 0.09f, right, fur, 6, true);
            if (a.Has(BodyPart.Nose)) Tube(b.TransformPoint(new Vector3(0, 0.0f, 0.11f)), b.TransformPoint(new Vector3(0, -0.1f, 0.18f)), 0.03f, 0.035f, right, new Color32(214, 140, 120, 255), 4, true);
            for (int s = 0; s < 2; s++)
            {
                if (!a.Has(s == 0 ? BodyPart.LeftArm : BodyPart.RightArm)) continue;
                Vector3 sh = b.TransformPoint(s == 0 ? MonkeyAvatar.ShoulderLeft : MonkeyAvatar.ShoulderRight);
                Transform low = a.PartOf(s == 0 ? 2 : 5), hand = s == 0 ? a.LeftHand : a.RightHand;
                Tube(sh, low.position, 0.05f, 0.042f, right, dressed ? cloth : fur, 4, false);
                Tube(low.position, hand.position, 0.042f, 0.05f, right, fur, 4, false);
                Tube(hand.position - hand.forward * 0.03f, hand.position + hand.forward * 0.1f, 0.05f, 0.03f, hand.right, dark, 4, true);
            }
            if (a.Issued.HasValue)
            {
                var u = a.Issued.Value;
                if (!string.IsNullOrEmpty(u.Hat) && a.Has(BodyPart.Head)) Tube(b.TransformPoint(new Vector3(0, 0.2f, 0)), b.TransformPoint(new Vector3(0, 0.07f, 0)), 0.03f, u.Hat == "Jingasa" ? 0.23f : 0.15f, right, u.Hat == "NinjaHood" ? new Color32(24, 24, 28, 255) : (Color32)Color.Lerp(cloth, Color.grey, 0.45f), 6, true);
                if (u.Shield && a.Has(BodyPart.LeftHand)) { var h = a.LeftHand; Slab(h.TransformPoint(new Vector3(0, 0.08f, -0.06f)), h.right * 0.25f, h.forward * 0.4f, cloth); }
                if (u.Banner)
                {
                    Vector3 root = b.TransformPoint(new Vector3(0, -0.45f, -0.18f)), top = b.TransformPoint(new Vector3(0, 0.82f, -0.18f));
                    Tube(root, top, 0.015f, 0.015f, right, new Color32(70, 48, 30, 255), 3, false);
                    Slab(Vector3.Lerp(root, top, 0.7f) - right * 0.13f, right * 0.13f, (top - root).normalized * 0.35f, cloth);
                }
            }
            if (t == null) return;
            var w = Weapons.Get(t.Gun);
            if (w != null && (t.Anim & NetThing.Mood.Armed) != 0 && !t.Limp && a.Has(BodyPart.RightHand))
            {
                var h = a.RightHand;
                Vector3 at = h.TransformPoint(Fist.Palm);
                var q = w.Melee ? Fist.Stick(h.rotation, false) : Fist.Gun(h.rotation, false);
                Color32 steel = new Color32(150, 152, 160, 255), wood = new Color32(98, 66, 40, 255), black = new Color32(40, 40, 44, 255);
                if (w.Id == WeaponId.Spear) { Tube(at + q * Vector3.down * 0.65f, at + q * Vector3.up * 1.15f, 0.016f, 0.016f, q * Vector3.right, wood, 3, false); Tube(at + q * Vector3.up * 1.15f, at + q * Vector3.up * 1.42f, 0.035f, 0.002f, q * Vector3.right, steel, 4, false); }
                else if (w.Melee) Tube(at + q * Vector3.down * 0.1f, at + q * Vector3.up * w.Reach, 0.022f, 0.014f, q * Vector3.right, steel, 3, false);
                else if (w.Id == WeaponId.Bow) { Tube(at, at + q * new Vector3(0, 0.6f, -0.08f), 0.018f, 0.01f, q * Vector3.right, wood, 3, false); Tube(at, at + q * new Vector3(0, -0.6f, -0.08f), 0.018f, 0.01f, q * Vector3.right, wood, 3, false); }
                else if (w.Id != WeaponId.Shuriken) Tube(at + q * new Vector3(0, 0.04f, -0.2f), at + q * new Vector3(0, 0.05f, w.Pellets > 1 || w.Range > 60f ? 0.75f : 0.42f), 0.032f, 0.02f, q * Vector3.right, w.Id == WeaponId.BoltRifle ? wood : black, 4, true);
            }
            if (steed != null) Horse(steed);
        }

        void Horse(Steed s)
        {
            var t = s.transform;
            Color32 coat = new Color32(92, 58, 36, 255), mane = new Color32(38, 26, 20, 255);
            Vector3 r = t.right;
            Tube(t.TransformPoint(new Vector3(0, 1.12f, 0.55f)), t.TransformPoint(new Vector3(0, 1.12f, -0.62f)), 0.24f, 0.26f, r, coat, 6, true);
            Tube(t.TransformPoint(new Vector3(0, 1.2f, 0.5f)), t.TransformPoint(new Vector3(0, 1.75f, 0.98f)), 0.17f, 0.1f, r, coat, 5, false);
            Tube(t.TransformPoint(new Vector3(0, 1.8f, 0.92f)), t.TransformPoint(new Vector3(0, 1.52f, 1.32f)), 0.11f, 0.06f, r, coat, 5, true);
            Tube(t.TransformPoint(new Vector3(0, 1.2f, -0.76f)), t.TransformPoint(new Vector3(0, 0.62f, -0.98f)), 0.07f, 0.03f, r, mane, 4, false);
            for (int i = 0; i < 4; i++)
            {
                Vector3 hip = t.TransformPoint(new Vector3(i % 2 == 0 ? -0.15f : 0.15f, 1.0f, i < 2 ? 0.46f : -0.56f));
                Tube(hip, s.Hoof(i), 0.08f, 0.045f, r, coat, 4, false);
            }
        }

        /// <summary>A tube from a to b, with or without lids.</summary>
        void Tube(Vector3 a, Vector3 b, float ra, float rb, Vector3 side, Color32 c, int n, bool lids)
        {
            Vector3 d = b - a;
            if (d.sqrMagnitude < 1e-8f) return;
            d.Normalize();
            Vector3 x = side - d * Vector3.Dot(side, d);
            x = x.sqrMagnitude < 1e-4f ? Vector3.Cross(d, Mathf.Abs(d.y) < 0.9f ? Vector3.up : Vector3.right).normalized : x.normalized;
            Vector3 y = Vector3.Cross(d, x);
            int k = _v.Count;
            for (int i = 0; i < n; i++)
            {
                float w = i * Mathf.PI * 2f / n;
                Vector3 o = x * Mathf.Cos(w) + y * Mathf.Sin(w);
                _v.Add(a + o * ra); _nn.Add(o); _c.Add(c);
                _v.Add(b + o * rb); _nn.Add(o); _c.Add(c);
            }
            for (int i = 0; i < n; i++)
            {
                int p = k + i * 2, q = k + (i + 1) % n * 2;
                _t.Add(p); _t.Add(q); _t.Add(p + 1); _t.Add(q); _t.Add(q + 1); _t.Add(p + 1);
            }
            if (!lids) return;
            for (int e = 0; e < 2; e++)
            {
                int m = _v.Count;
                _v.Add(e == 0 ? a - d * ra * 0.4f : b + d * rb * 0.4f); _nn.Add(e == 0 ? -d : d); _c.Add(c);
                for (int i = 0; i < n; i++)
                {
                    int p = k + i * 2 + e, q = k + (i + 1) % n * 2 + e;
                    if (e == 0) { _t.Add(m); _t.Add(q); _t.Add(p); } else { _t.Add(m); _t.Add(p); _t.Add(q); }
                }
            }
        }

        /// <summary>A flat thing you can see from both sides.</summary>
        void Slab(Vector3 at, Vector3 x, Vector3 y, Color32 c)
        {
            Vector3 n = Vector3.Cross(x, y).normalized;
            for (int f = 0; f < 2; f++)
            {
                int k = _v.Count;
                Vector3 z = f == 0 ? n : -n;
                _v.Add(at - x - y); _v.Add(at + x - y); _v.Add(at + x + y); _v.Add(at - x + y);
                for (int i = 0; i < 4; i++) { _nn.Add(z); _c.Add(c); }
                if (f == 1) { _t.Add(k); _t.Add(k + 2); _t.Add(k + 1); _t.Add(k); _t.Add(k + 3); _t.Add(k + 2); } else { _t.Add(k); _t.Add(k + 1); _t.Add(k + 2); _t.Add(k); _t.Add(k + 2); _t.Add(k + 3); }
            }
        }
    }
}
