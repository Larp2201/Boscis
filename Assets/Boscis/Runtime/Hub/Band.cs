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

        bool _bass;
        /// <summary>The bass: longer, four fat strings, one note at a time.</summary>
        public static Guitarist Create(Transform parent, Vector3 stand, float yaw, bool bass = false)
        {
            var go = new GameObject(bass ? "Bass" : "Guitar");
            go.transform.SetParent(parent, false);
            var g = go.AddComponent<Guitarist>();
            var q = Quaternion.Euler(0, yaw, 0);
            g._stand = stand + q * new Vector3(0, 0.44f, 0.05f);
            g._turn = q * Quaternion.Euler(-4f, 0, 0);
            g._body = go.transform;
            g._bass = bass;
            Make.Model(go.name, go.transform);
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
                    if (_bass) Sfx.Note(Sfx.BassNote, _body.position, _loud * 0.7f, Mathf.Pow(2f, (Roots[_chord] - 8f) / 12f));
                    else Sfx.Note(Sfx.Guitar, _body.position, _loud * 0.32f, Mathf.Pow(2f, (Roots[_chord] + Strings[i]) / 12f));
            if (!_worn)
            {
                if ((rig.HeadPosition - _body.position).sqrMagnitude > 4f || rig.Dead) { _known = false; return; }
                foreach (bool left in new[] { true, false })
                {
                    var node = Digits.Node(left);
                    var hand = left ? rig.LeftHandVisual : rig.RightHandVisual;
                    if (hand == null || rig.Tools.HandBusy(node) || XRInputs.Grip(node) < 0.55f) continue;
                    Vector3 p = _body.InverseTransformPoint(hand.position);
                    if (Mathf.Abs(p.x) > 0.26f || Mathf.Abs(p.z) > 0.2f || p.y < -0.34f || p.y > (_bass ? 1f : 0.78f)) continue;
                    _worn = true;
                    _known = false;
                    _yaw = rig.Camera.transform.eulerAngles.y;
                    Toys.Last = name + " taken";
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
            if (_bass) _due[0] = 0.001f;
            else for (int i = 0; i < 6; i++) _due[i] = 0.001f + (down ? i : 5 - i) * 0.011f;
            XRInputs.Buzz(XRNode.RightHand, 0.25f + loud * 0.5f, 0.05f);
            Toys.Last = name + " " + _chord;
        }
    }

    /// <summary>The trumpet on its stand. Squeeze to take it; the trigger blows, and the higher you point it the higher it goes.</summary>
    public sealed class Trumpeter : MonoBehaviour
    {
        static Game G => Game.Instance;
        static readonly int[] Notes = { -12, -10, -8, -5, -3, 0, 2, 4, 7, 9, 12 };
        Pose _home;
        Transform _body;
        bool _held, _left, _blow;
        int _note;
        float _next, _puff;

        public static Trumpeter Create(Transform parent, Vector3 stand, float yaw)
        {
            var go = new GameObject("TrumpetStand");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = stand;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            var t = go.AddComponent<Trumpeter>();
            var model = Make.Model("Trumpet", go.transform);
            t._body = new GameObject("Trumpet").transform;
            t._body.SetParent(go.transform, false);
            t._body.localPosition = new Vector3(0, 0.57f, 0); // where your fingers go
            foreach (var r in model.GetComponentsInChildren<Renderer>()) if (!r.name.EndsWith("_Stand")) r.transform.SetParent(t._body, true);
            Layers.SetRecursive(go, Layers.Actor);
            t._home = new Pose(t._body.localPosition, Quaternion.identity);
            return t;
        }

        void LateUpdate()
        {
            var rig = G != null ? G.Player : null;
            if (rig == null || rig.Tools == null || !rig.InVR) return;
            if (!_held)
            {
                if ((rig.HeadPosition - _body.position).sqrMagnitude > 4f || rig.Dead) return;
                foreach (bool left in new[] { true, false })
                {
                    var node = Digits.Node(left);
                    var hand = left ? rig.LeftHandVisual : rig.RightHandVisual;
                    if (hand == null || rig.Tools.HandBusy(node) || XRInputs.Grip(node) < 0.55f || (hand.position - _body.position).sqrMagnitude > 0.24f * 0.24f) continue;
                    _held = _blow = true;
                    _left = left;
                    Toys.Last = "Trumpet taken";
                    XRInputs.Buzz(node, 0.5f, 0.06f);
                    G.ShowHud("Trigger: blow\nPoint it up: higher", 3f);
                    break;
                }
                if (!_held) return;
            }
            var mine = Digits.Node(_left);
            if (XRInputs.Grip(mine) < 0.35f || rig.Tools.HandBusy(mine) || rig.Dead || (rig.HeadPosition - transform.position).sqrMagnitude > 81f)
            {
                _held = false;
                _body.localPosition = _home.position;
                _body.localRotation = _home.rotation;
                return;
            }
            XRInputs.Lend(mine);
            var palm = _left ? rig.LeftHandVisual : rig.RightHandVisual;
            _puff = Mathf.MoveTowards(_puff, 0f, Time.deltaTime * 4f);
            _body.SetPositionAndRotation(palm.TransformPoint(Fist.Palm) + palm.forward * _puff * 0.012f, Fist.Gun(palm.rotation, _left));
            float up = Mathf.Asin(Mathf.Clamp(_body.forward.y, -1f, 1f)) * Mathf.Rad2Deg;
            int note = Mathf.Clamp(Mathf.RoundToInt((up + 45f) / 9f), 0, Notes.Length - 1);
            bool blow = XRInputs.Trigger(mine) > 0.45f;
            _next -= Time.deltaTime;
            if (blow && (!_blow || note != _note && _next <= 0f || _next < -0.36f))
            {
                _note = note;
                _next = 0.1f;
                _puff = 1f;
                Sfx.Note(Sfx.BrassNote, _body.position + _body.forward * 0.4f, 0.8f, Mathf.Pow(2f, Notes[note] / 12f));
                XRInputs.Buzz(mine, 0.4f, 0.05f);
                Toys.Last = "Trumpet " + note;
            }
            _blow = blow;
        }
    }
}
