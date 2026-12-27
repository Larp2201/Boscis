using UnityEngine;
using UnityEngine.XR;

namespace Boscis
{
    /// <summary>
    /// Your fingers, one by one, for small things: keys, piano, marimba. Reach out and any fingertip can press something; or keep your hand
    /// over it and tap with the trigger (first finger), the grip (second) or A / X (thumb).
    /// </summary>
    public static class Digits
    {
        static readonly bool[] Now = new bool[6], Was = new bool[6];
        static int _frame = -9;

        static void Read()
        {
            if (_frame == Time.frameCount) return;
            bool fresh = Time.frameCount - _frame > 3;
            _frame = Time.frameCount;
            for (int i = 0; i < 6; i++)
            {
                var node = i < 3 ? XRNode.LeftHand : XRNode.RightHand;
                Was[i] = Now[i];
                float v = i % 3 == 0 ? XRInputs.Trigger(node) : i % 3 == 1 ? XRInputs.Grip(node) : XRInputs.Primary(node) ? 1f : 0f;
                Now[i] = v > (Now[i] ? 0.35f : 0.5f);
                if (fresh) Was[i] = Now[i];
            }
        }

        /// <summary>This finger was tapped in this frame.</summary>
        public static bool Tap(bool left, int finger) { Read(); int i = (left ? 0 : 3) + finger; return Now[i] && !Was[i]; }
        public static XRNode Node(bool left) => left ? XRNode.LeftHand : XRNode.RightHand;
    }

    /// <summary>The keys of a piano: five octaves, all of them work, with as many fingers as you have.</summary>
    public class Ivory : MonoBehaviour
    {
        const int Whites = 37;
        const float Step = 0.0367f, Top = 0.693f;
        static readonly int[] Major = { 0, 2, 4, 5, 7, 9, 11 };
        readonly int[] _on = { -1, -1, -1, -1, -1, -1 };
        readonly float[] _wait = new float[6], _lit = new float[4];
        readonly Transform[] _glow = new Transform[4];
        int _next;
        /// <summary>This finger has been over the keys, not only in them: leaning into the piano doesn't play it.</summary>
        readonly bool[] _ready = new bool[6];

        void Start()
        {
            for (int i = 0; i < _glow.Length; i++)
            {
                _glow[i] = Make.Box(transform, "Pressed", Vector3.zero, Vector3.one * 0.01f, "Highlight", 0f, false).transform;
                _glow[i].gameObject.layer = Layers.Small;
                _glow[i].gameObject.SetActive(false);
            }
        }

        /// <summary>Which note is under this place (in the piano's own space): 0 = the lowest C; -1 = beside the keys.</summary>
        static int Note(Vector3 p)
        {
            if (p.z < 0.045f || p.z > 0.275f) return -1;
            float f = (0.66f - p.x) / Step;
            int k = Mathf.RoundToInt(f);
            if (k < 0 || k >= Whites) return -1;
            if (p.z < 0.178f)
            {
                int b = Mathf.FloorToInt(f);
                if (b >= 0 && b < Whites - 1 && b % 7 != 2 && b % 7 != 6 && Mathf.Abs(f - b - 0.5f) < 0.27f) return Major[b % 7] + 1 + b / 7 * 12;
            }
            return Major[k % 7] + k / 7 * 12;
        }

        void Play(int note, float loud, Vector3 at, bool left)
        {
            Sfx.Note(Sfx.PianoKey(note / 12), transform.TransformPoint(at), 0.9f * loud, Mathf.Pow(2f, note % 12 / 12f));
            XRInputs.Buzz(Digits.Node(left), 0.25f, 0.03f);
            Toys.Last = "Piano " + note;
            int white = -1;
            for (int i = 0; i < 7; i++) if (Major[i] == note % 12) white = i;
            bool black = white < 0;
            if (black) for (int i = 0; i < 7; i++) if (Major[i] == note % 12 - 1) white = i;
            float x = 0.66f - (white + note / 12 * 7 + (black ? 0.5f : 0f)) * Step;
            var g = _glow[_next];
            g.localPosition = new Vector3(x, black ? 0.711f : 0.695f, black ? 0.115f : 0.21f);
            g.localScale = Vector3.one;
            g.GetComponent<MeshFilter>().sharedMesh = Slab(black);
            g.gameObject.SetActive(true);
            _lit[_next] = 0.18f;
            _next = (_next + 1) % _glow.Length;
        }

        static Mesh _w, _b;
        static Mesh Slab(bool black)
        {
            if (_w == null)
            {
                var a = Make.Box(null, "w", Vector3.zero, new Vector3(0.03f, 0.003f, 0.09f), "White", 0f, false);
                var c = Make.Box(null, "b", Vector3.zero, new Vector3(0.014f, 0.003f, 0.11f), "White", 0f, false);
                _w = a.GetComponent<MeshFilter>().sharedMesh; _b = c.GetComponent<MeshFilter>().sharedMesh;
                Destroy(a); Destroy(c);
            }
            return black ? _b : _w;
        }

        void LateUpdate()
        {
            for (int i = 0; i < _lit.Length; i++) if (_lit[i] > 0f && (_lit[i] -= Time.deltaTime) <= 0f) _glow[i].gameObject.SetActive(false);
            var g = Game.Instance;
            var rig = g != null ? g.Player : null;
            if (rig == null || (rig.HeadPosition - transform.position).sqrMagnitude > 6f) return;
            for (int h = 0; h < 2; h++)
            {
                bool left = h == 0;
                if (!rig.Dabs(left)) continue;
                for (int f = 0; f < 3; f++)
                {
                    int i = h * 3 + f;
                    Vector3 p = transform.InverseTransformPoint(rig.Fingertip(left, f));
                    int n = p.y < Top + 0.16f && p.y > Top - 0.12f ? Note(p) : -1;
                    if (n >= 0) rig.Delicate(left);
                    _wait[i] -= Time.deltaTime;
                    if (n >= 0 && Digits.Tap(left, f)) { Play(n, 0.85f, p, left); _on[i] = n; _wait[i] = 0.3f; continue; }
                    // The thumb hangs lower than the rest: it only plays when you tap with it.
                    bool down = n >= 0 && f < 2 && p.y < Top + (_on[i] >= 0 ? 0.058f : 0.044f);
                    if (n < 0 || p.y > Top + 0.062f) _ready[i] = p.y > Top + 0.062f;
                    if (!down) { if (_wait[i] <= 0f) _on[i] = -1; continue; }
                    if (_on[i] == n || !_ready[i] && _on[i] < 0) continue;
                    // Down on it, or sliding along: not faster than a hand can.
                    if (_wait[i] > 0f) continue;
                    Play(n, _on[i] >= 0 ? 0.6f : 1f, p, left);
                    _wait[i] = _on[i] >= 0 ? 0.11f : 0.07f;
                    _on[i] = n;
                    _ready[i] = false;
                }
            }
        }
    }
}
