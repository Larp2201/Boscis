using UnityEngine;
using UnityEngine.XR;

namespace Boscis
{
    /// <summary>
    /// The electric guitar on its stand by the drums. Take it and it hangs in front of you: your left hand along the neck is the chord,
    /// your right hand across the strings plays it. Bring it back to its stand, or walk off, and it's on its stand again.
    /// </summary>
    public sealed class Guitarist : MonoBehaviour
    {
        static Game G => Game.Instance;
        // Whatever you grab, it goes together: E G A C D E.
        static readonly int[] Roots = { 0, 3, 5, 8, 10, 12, 15 };
        static readonly int[] Strings = { 0, 7, 12, 15, 19, 24 };
        const float Size = 0.86f;
        Vector3 _stand;
        Quaternion _turn;
        Transform _body;
        bool _worn, _known;
        Vector3 _was;
        float _yaw, _rest, _shake;
        int _next = -1, _chord;
        readonly float[] _due = new float[6];
        float _loud;

        public static Guitarist Create(Transform parent, Vector3 stand, float yaw)
        {
            var go = new GameObject("Guitar");
            go.transform.SetParent(parent, false);
            var g = go.AddComponent<Guitarist>();
            var q = Quaternion.Euler(0, yaw, 0);
            g._stand = stand + q * new Vector3(0, 0.44f, 0.05f);
            g._turn = q * Quaternion.Euler(-4f, 0, 0);
            g._body = go.transform;
            Make.Model("Guitar", go.transform);
            Layers.SetRecursive(go, Layers.Actor);
            go.transform.localScale = Vector3.one * Size;
            g.Back();
            return g;
        }

        // The model: neck = +Y, strings = +Z.
        void Back()
        {
            _worn = false;
            _body.localPosition = _stand;
            _body.localRotation = _turn;
        }

        void LateUpdate()
        {
            if (G == null || G.Player == null || G.Player.Tools == null || !G.Player.InVR) return;
            var rig = G.Player;
            float dt = Mathf.Min(0.05f, Time.deltaTime);
            for (int i = 0; i < 6; i++)
                if (_due[i] > 0f && (_due[i] -= dt) <= 0f)
                    Sfx.Note(Sfx.Guitar, _body.position, _loud * 0.32f, Mathf.Pow(2f, (Roots[_chord] + Strings[i]) / 12f));
            if (!_worn)
            {
                if ((rig.HeadPosition - _body.position).sqrMagnitude > 4f || rig.Dead) { _known = false; return; }
                foreach (bool left in new[] { true, false })
                {
                    var node = Digits.Node(left);
                    var hand = left ? rig.LeftHandVisual : rig.RightHandVisual;
                    if (hand == null || rig.Tools.HandBusy(node) || XRInputs.Grip(node) < 0.55f) continue;
                    Vector3 p = _body.InverseTransformPoint(hand.position);
                    if (Mathf.Abs(p.x) > 0.26f || Mathf.Abs(p.z) > 0.2f || p.y < -0.34f || p.y > 0.78f) continue;
                    _worn = true;
                    _known = false;
                    _yaw = rig.Camera.transform.eulerAngles.y;
                    Toys.Last = "Guitar taken";
                    XRInputs.Buzz(node, 0.5f, 0.06f);
                    G.ShowHud("Left hand on the neck, right hand strums", 3f);
                    return;
                }
                return;
            }
            bool home = (rig.HeadPosition - _stand).sqrMagnitude < 0.9f * 0.9f && XRInputs.Secondary(XRNode.RightHand);
            if (rig.Dead || rig.Driving || home || (rig.HeadPosition - _stand).sqrMagnitude > 7f * 7f) { Back(); return; }
            // It hangs on your chest and turns with you, a bit slower than your head.
            _yaw = Mathf.LerpAngle(_yaw, rig.Camera.transform.eulerAngles.y, 1f - Mathf.Exp(-5f * dt));
            var q = Quaternion.Euler(0, _yaw, 0);
            Vector3 at = rig.HeadPosition + q * new Vector3(0.05f, -0.40f, 0.21f);
            Vector3 neck = q * new Vector3(-0.92f, 0.32f, 0.12f);
            Vector3 hold = rig.LeftHandVisual.position - at;
            if (hold.magnitude > 0.18f && hold.magnitude < 0.95f && Vector3.Angle(hold, neck) < 55f) neck = hold;
            _body.position = at + _body.up * (Mathf.Sin(Time.time * 60f) * 0.004f * _shake);
            _body.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(q * new Vector3(0, 0.12f, 1f), neck), neck);
            _shake = Mathf.MoveTowards(_shake, 0f, dt * 3f);
            float along = _body.InverseTransformPoint(rig.LeftHandVisual.position).y;
            _chord = Mathf.Clamp(Mathf.FloorToInt((0.66f - along) / 0.075f), 0, Roots.Length - 1);
            Vector3 r = _body.InverseTransformPoint(rig.RightHandVisual.position);
            _rest -= dt;
            if (_known && _rest <= 0f && Mathf.Sign(r.x) != Mathf.Sign(_was.x) && Mathf.Abs(r.y) < 0.32f && r.z > -0.12f && r.z < 0.26f)
            {
                float v = Mathf.Abs(r.x - _was.x) / Mathf.Max(0.002f, Time.deltaTime);
                if (v > 0.35f && v < 30f) Strum(Mathf.Clamp(v / 2.2f, 0.35f, 1f), r.x < _was.x);
            }
            _was = r;
            _known = true;
        }

        void Strum(float loud, bool down)
        {
            _rest = 0.09f;
            _loud = loud;
            _shake = loud;
            for (int i = 0; i < 6; i++) _due[i] = 0.001f + (down ? i : 5 - i) * 0.011f;
            XRInputs.Buzz(XRNode.RightHand, 0.25f + loud * 0.5f, 0.05f);
            Toys.Last = "Guitar " + _chord;
        }
    }
}
