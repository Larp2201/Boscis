using UnityEngine;

namespace Boscis
{
    /// <summary>The robot arm on a lab bench: moves flasks about that aren't there. Wave at it and it waves back.</summary>
    public sealed class LabArm : MonoBehaviour
    {
        Transform _upper, _paint, _fore, _wire, _grip;
        float _turn, _lift, _bend, _toTurn, _toLift, _toBend, _wait, _hello;
        Vector3 _was;

        public static LabArm Create(Transform parent, Vector3 at)
        {
            var go = new GameObject("LabArm");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            var a = go.AddComponent<LabArm>();
            var m = Make.Model("RobotArm", go.transform);
            if (m == null) return a;
            foreach (var t in m.GetComponentsInChildren<Transform>())
                switch (t.name)
                {
                    case "Orange_Upper": a._upper = t; break;
                    case "Black_Upper": a._paint = t; break;
                    case "Orange_Fore": a._fore = t; break;
                    case "Black_Fore": a._wire = t; break;
                    case "Metal_Grip": a._grip = t; break;
                }
            if (a._upper == null || a._fore == null || a._grip == null) return a;
            // Hung on each other: turning one takes the next along.
            if (a._paint != null) a._paint.SetParent(a._upper, true);
            a._fore.SetParent(a._upper, true);
            if (a._wire != null) a._wire.SetParent(a._fore, true);
            a._grip.SetParent(a._fore, true);
            Layers.SetRecursive(go, Layers.Small);
            a._r0 = a._upper.localRotation; a._r1 = a._fore.localRotation; a._r2 = a._grip.localRotation;
            return a;
        }

        Quaternion _r0, _r1, _r2;

        void Update()
        {
            var g = Game.Instance;
            if (g == null || g.Player == null || _grip == null) return;
            Vector3 to = g.Player.HeadPosition - transform.position;
            if (to.sqrMagnitude > 14f * 14f) return;
            float dt = Mathf.Min(0.05f, Time.deltaTime);
            _wait -= dt;
            _hello -= dt;
            Vector3 hand = g.Player.RightHandVisual != null ? g.Player.RightHandVisual.position : Vector3.zero;
            if (_hello < -2f && to.sqrMagnitude < 9f && (hand - _was).magnitude / Mathf.Max(0.004f, Time.deltaTime) > 1.6f && hand.y > g.Player.HeadPosition.y - 0.1f) { _hello = 2.2f; Sfx.Play(Sfx.Bleep, transform.position, 0.6f); }
            _was = hand;
            if (_hello > 0f)
            {
                _toTurn = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                _toLift = -12f;
                _toBend = -62f + Mathf.Sin(_hello * 13f) * 24f;
            }
            else if (_wait <= 0f)
            {
                _wait = Random.Range(0.9f, 2.6f);
                _toTurn = Random.Range(-150f, 150f);
                _toLift = Random.Range(-18f, 34f);
                _toBend = Random.Range(-20f, 46f);
                if (to.sqrMagnitude < 25f) Sfx.Play(Sfx.Whirr, transform.position, 0.12f);
            }
            float k = 1f - Mathf.Exp(-(_hello > 0f ? 9f : 3.2f) * dt);
            _turn = Mathf.LerpAngle(_turn, _toTurn, k); _lift = Mathf.Lerp(_lift, _toLift, k); _bend = Mathf.Lerp(_bend, _toBend, k);
            transform.localRotation = Quaternion.Euler(0, _turn, 0);
            // Round the joint's own axis, whatever way the model was turned when it came in.
            Bend(_upper, _r0, _lift); Bend(_fore, _r1, _bend); Bend(_grip, _r2, -_bend * 0.4f);
        }

        void Bend(Transform t, Quaternion rest, float by) { t.localRotation = rest; t.rotation = Quaternion.AngleAxis(by, transform.right) * t.rotation; }
    }
}
