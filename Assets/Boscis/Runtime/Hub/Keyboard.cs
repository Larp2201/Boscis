using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// A real keyboard: every key goes down under your finger. All keys are one mesh with one picture on it (tools/textures/make_keys.py
    /// draws that out of <see cref="Layout"/>), so a hundred keys cost as much as one.
    /// Its face is +Z, the far side +Y, and the right-hand side is -X, like the boards.
    /// </summary>
    public class Keyboard : MonoBehaviour
    {
        /// <summary>Rows from far to near: name, or name*width, or name*width*height; _ is a gap. The half row between F1 and 1 is a row of its own.</summary>
        public const string Layout =
            "Esc _ F1 F2 F3 F4 _*0.5 F5 F6 F7 F8 _*0.5 F9 F10 F11 F12 _*0.25 Print Scroll Pause\n" +
            "\n" +
            "Tick 1 2 3 4 5 6 7 8 9 0 Minus Plus Back*2 _*0.25 Ins Home PgUp _*0.25 Num NDiv NMul NSub\n" +
            "Tab*1.5 Q W E R T Y U I O P BraL BraR Slash*1.5 _*0.25 Del End PgDn _*0.25 N7 N8 N9 NAdd*1*2\n" +
            "Caps*1.75 A S D F G H J K L Semi Quote Enter*2.25 _*3.5 N4 N5 N6\n" +
            "ShiftL*2.25 Z X C V B N M Comma Dot Quest ShiftR*2.75 _*1.25 Up _*1.25 N1 N2 N3 NEnter*1*2\n" +
            "CtrlL*1.5 WinL AltL*1.5 Space*7 AltR*1.5 WinR CtrlR*1.5 _*0.25 Left Down Right _*0.25 N0*2 NDot";
        public const float Wide = 22.5f, Deep = 6.5f, Unit = 0.05f;
        const float High = 0.024f, Travel = 0.012f;

        public sealed class Key { public string Name; public Rect At; public int First; public float Down, Shown; public bool Held; }
        public readonly List<Key> Keys = new List<Key>();
        /// <summary>Somebody pressed this one.</summary>
        public event Action<string> Pressed;
        public static Keyboard Here;

        Mesh _mesh;
        Vector3[] _verts;
        static Material _mat;
        readonly Key[] _under = new Key[2];
        readonly bool[] _was = { true, true };
        readonly float[] _wait = new float[2];
        readonly Vector3[] _tip = new Vector3[6];
        readonly int[] _seen = new int[6];

        public static Keyboard Create(Transform parent, Vector3 at, Quaternion turn, float scale)
        {
            var go = new GameObject("Keys") { layer = Layers.Actor };
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localRotation = turn;
            go.transform.localScale = Vector3.one * scale;
            var k = go.AddComponent<Keyboard>();
            k.Build();
            Here = k;
            return k;
        }

        public static List<Key> Read(string layout)
        {
            var keys = new List<Key>();
            float y = 0f;
            foreach (var row in layout.Split('\n'))
            {
                float x = 0f;
                foreach (var part in row.Split(' '))
                {
                    if (part.Length == 0) continue;
                    var p = part.Split('*');
                    float w = p.Length > 1 ? float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture) : 1f, h = p.Length > 2 ? float.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture) : 1f;
                    if (p[0] != "_") keys.Add(new Key { Name = p[0], At = new Rect(x, y, w, h) });
                    x += w;
                }
                y += row.Length == 0 ? 0.5f : 1f;
            }
            return keys;
        }

        void Build()
        {
            Keys.AddRange(Read(Layout));
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var tri = new List<int>();
            foreach (var k in Keys)
            {
                k.First = v.Count;
                // Foot and top of the cap; the top is smaller and a little further away, like on the real thing.
                Vector2 a = Spot(k.At.xMin, k.At.yMax), b = Spot(k.At.xMax, k.At.yMin);
                const float foot = 0.0022f, top = 0.0075f, back = 0.002f;
                var low = new[] { new Vector3(a.x - foot, a.y + foot, 0), new Vector3(b.x + foot, a.y + foot, 0), new Vector3(b.x + foot, b.y - foot, 0), new Vector3(a.x - foot, b.y - foot, 0) };
                var up = new[] { new Vector3(a.x - top, a.y + top + back, High), new Vector3(b.x + top, a.y + top + back, High), new Vector3(b.x + top, b.y - top + back, High), new Vector3(a.x - top, b.y - top + back, High) };
                Rect r = Rect.MinMaxRect(k.At.xMin / Wide, 1f - k.At.yMax / Deep, k.At.xMax / Wide, 1f - k.At.yMin / Deep);
                float px = 0.13f / Wide, py = 0.13f / Deep, ex = 0.03f / Wide, ey = 0.03f / Deep;
                Quad(v, uv, tri, up[0], up[1], up[2], up[3], new Vector2(r.xMin + px, r.yMin + py), new Vector2(r.xMax - px, r.yMin + py), new Vector2(r.xMax - px, r.yMax - py), new Vector2(r.xMin + px, r.yMax - py));
                for (int i = 0; i < 4; i++)
                {
                    int j = (i + 1) % 4;
                    // The rim of the key in the picture is the colour of its sides.
                    Vector2 c = i == 0 ? new Vector2(0, r.yMin + ey) : i == 2 ? new Vector2(0, r.yMax - ey) : new Vector2(i == 1 ? r.xMax - ex : r.xMin + ex, 0);
                    Vector2 s = i % 2 == 0 ? new Vector2(r.xMin + px, c.y) : new Vector2(c.x, r.yMin + py), e = i % 2 == 0 ? new Vector2(r.xMax - px, c.y) : new Vector2(c.x, r.yMax - py);
                    Quad(v, uv, tri, low[i], low[j], up[j], up[i], s, e, e, s);
                }
            }
            _verts = v.ToArray();
            _mesh = new Mesh { name = "Keys" };
            _mesh.MarkDynamic();
            _mesh.vertices = _verts;
            _mesh.uv = uv.ToArray();
            _mesh.triangles = tri.ToArray();
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var rend = gameObject.AddComponent<MeshRenderer>();
            if (_mat == null)
            {
                _mat = new Material(Palette.Mat("White")) { name = "Keys" };
                _mat.SetTexture("_BaseMap", Resources.Load<Texture2D>("Pictures/keys"));
                _mat.SetColor("_BaseColor", Color.white);
            }
            rend.sharedMaterial = _mat;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var box = gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true; // for pointing at it; your hands rest on the desk
            box.size = new Vector3(Wide * Unit, Deep * Unit, High);
            box.center = new Vector3(0, 0, High * 0.5f);
        }

        /// <summary>From places in the layout (x to the right, y towards you) to places on the keyboard.</summary>
        static Vector2 Spot(float x, float y) => new Vector2(-(x - Wide * 0.5f) * Unit, (Deep * 0.5f - y) * Unit);

        static void Quad(List<Vector3> v, List<Vector2> uv, List<int> tri, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            int n = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            uv.Add(ua); uv.Add(ub); uv.Add(uc); uv.Add(ud);
            // a, b, c, d go round against the clock for who looks at it; Unity wants them with the clock.
            tri.Add(n); tri.Add(n + 2); tri.Add(n + 1); tri.Add(n); tri.Add(n + 3); tri.Add(n + 2);
        }

        Key Under(Vector3 local)
        {
            float x = Wide * 0.5f - local.x / Unit, y = Deep * 0.5f - local.y / Unit;
            foreach (var k in Keys) if (k.At.Contains(new Vector2(x, y))) return k;
            return null;
        }

        /// <summary>Where a key is, for pointing at it.</summary>
        public Vector3? Where(string name)
        {
            foreach (var k in Keys)
                if (string.Equals(k.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    var c = Spot(k.At.center.x, k.At.center.y);
                    return transform.TransformPoint(new Vector3(c.x, c.y, High));
                }
            return null;
        }

        /// <summary>Pointing and clicking.</summary>
        public void PressAt(Vector3 world, XRNode hand) => Press(Under(transform.InverseTransformPoint(world)), hand);

        void Press(Key k, XRNode hand)
        {
            if (k == null) return;
            k.Down = 1f;
            XRInputs.Buzz(hand, 0.35f, 0.03f);
            Sfx.Play(Sfx.Key, transform.TransformPoint(new Vector3(Spot(k.At.center.x, 0).x, 0, 0)), 0.7f);
            if (Pressed != null) Pressed(k.Name);
        }

        void Fingers(int i, PlayerRig rig)
        {
            bool left = i == 0;
            if (!rig.Dabs(left)) { _under[i] = null; _was[i] = true; return; }
            _wait[i] -= Time.deltaTime;
            Key deepest = null;
            bool above = false;
            for (int f = 0; f < 3; f++)
            {
                Vector3 p = transform.InverseTransformPoint(rig.Fingertip(left, f));
                if (Mathf.Abs(p.x) > Wide * Unit * 0.5f || Mathf.Abs(p.y) > Deep * Unit * 0.5f || p.z < -0.24f || p.z > 0.2f) continue;
                above = true;
                // Tapping: whatever is under that finger.
                if (Digits.Tap(left, f)) { var k = Under(p); Press(k, Digits.Node(left)); _under[i] = k; _was[i] = true; _wait[i] = 0.3f; }
                // Reaching: the finger that gets there first. The thumb hangs lower than the rest, so it only taps.
                // Two at about the same time: you were pointing with the first.
                int n = i * 3 + f;
                Vector3 was = _tip[n];
                bool known = _seen[n] == Time.frameCount - 1;
                _tip[n] = p;
                _seen[n] = Time.frameCount;
                if (f > 1 || p.z >= High + 0.004f || deepest != null) continue;
                // The key is the one it came down on, not where the finger is by now, below it.
                if (known && was.z > High && was.z > p.z) p = Vector3.Lerp(was, p, (was.z - High) / (was.z - p.z));
                deepest = Under(p);
            }
            if (above) rig.Delicate(left);
            if (deepest == null) { if (_wait[i] <= 0f) { _under[i] = null; _was[i] = false; } return; }
            // One press each time a finger comes down; it can't slide over ten keys at once.
            if (!_was[i]) { _under[i] = deepest; Press(deepest, Digits.Node(left)); }
            _was[i] = true;
            if (_under[i] != null) _under[i].Held = true;
        }

        void Update()
        {
            foreach (var k in Keys) k.Held = false;
            var player = Game.Instance != null ? Game.Instance.Player : null;
            if (player != null && player.InVR && (player.HeadPosition - transform.position).sqrMagnitude < 9f)
            {
                Fingers(0, player);
                Fingers(1, player);
            }
            bool moved = false;
            foreach (var k in Keys)
            {
                if (!k.Held) k.Down = Mathf.MoveTowards(k.Down, 0f, Time.deltaTime * 7f);
                float want = k.Held ? 1f : Mathf.Clamp01(k.Down * 1.6f);
                if (Mathf.Approximately(want, k.Shown)) continue;
                float by = (k.Shown - want) * Travel;
                for (int i = k.First; i < k.First + 20; i++) _verts[i].z += by;
                k.Shown = want;
                moved = true;
            }
            if (moved) _mesh.vertices = _verts;
        }

        void OnDestroy() { if (_mesh != null) Destroy(_mesh); if (Here == this) Here = null; }
    }
}
