using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace Boscis
{
    /// <summary>Anything you can pick up and throw (ripped noses and arms, props).</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Grabbable : MonoBehaviour
    {
        public Rigidbody Body { get; private set; }
        public Grabber HeldBy { get; set; }
        public float despawnAfter = 120f;
        public bool Frozen;
        float _age;

        void Awake() => Body = GetComponent<Rigidbody>();

        void Update()
        {
            if (HeldBy != null || despawnAfter <= 0) { _age = 0; return; }
            _age += Time.deltaTime;
            if (_age > despawnAfter) Destroy(gameObject);
        }

        public static Grabbable MakeProp(GameObject go, float mass)
        {
            var body = go.GetComponent<Rigidbody>();
            if (body == null) body = go.AddComponent<Rigidbody>();
            body.mass = mass;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var g = go.GetComponent<Grabbable>();
            return g != null ? g : go.AddComponent<Grabbable>();
        }
    }

    /// <summary>A body part that comes off when grabbed (noses and arms).</summary>
    public class Rippable : MonoBehaviour
    {
        public System.Action<Rippable> Ripped;
        public bool IsRipped { get; private set; }
        public bool IsLimb;

        public Grabbable Rip()
        {
            if (IsRipped) return null;
            IsRipped = true;
            var t = transform;
            Vector3 attach = t.position;
            Vector3 outward = (t.position - (t.parent != null ? t.parent.position : t.position));
            if (outward.sqrMagnitude < 1e-4f) outward = t.forward;

            Gore.Wound(t.parent, attach, outward.normalized, IsLimb ? 0.07f : 0.05f);
            Gore.Burst(attach, outward.normalized, IsLimb ? 70 : 45);

            t.SetParent(GameMap.Loose, true);
            foreach (var c in GetComponents<Collider>()) Destroy(c);
            var r = GetComponentInChildren<Renderer>();
            var col = gameObject.AddComponent<SphereCollider>();
            if (r != null)
            {
                col.center = t.InverseTransformPoint(r.bounds.center);
                col.radius = Mathf.Max(0.03f, r.bounds.extents.magnitude * 0.6f / Mathf.Max(0.0001f, t.lossyScale.x));
            }
            Layers.SetRecursive(gameObject, Layers.World);
            var g = Grabbable.MakeProp(gameObject, IsLimb ? 0.6f : 0.2f);
            if (Save.Gore) gameObject.AddComponent<Dripper>();
            Ripped?.Invoke(this);
            return g;
        }
    }

    /// <summary>
    /// One hand's grabbing. VR: squeeze grip near something. PC: right-click (or F) on what you aim at.
    /// Rippable parts come off; Grabbables get picked up and thrown when you let go.
    /// </summary>
    public class Grabber : MonoBehaviour
    {
        public XRNode Node { get; private set; }
        public Grabbable Held { get; private set; }
        public Vector3 Velocity { get; private set; }

        PlayerRig _rig;
        bool _wasGripping;
        Vector3 _lastPos;
        readonly Queue<Vector3> _vels = new Queue<Vector3>();
        static readonly Collider[] Hits = new Collider[24];

        public void Init(XRNode node, PlayerRig rig) { Node = node; _rig = rig; _lastPos = transform.position; }

        void LateUpdate()
        {
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            _vels.Enqueue((transform.position - _lastPos) / dt);
            if (_vels.Count > 5) _vels.Dequeue();
            Vector3 sum = Vector3.zero;
            foreach (var v in _vels) sum += v;
            Velocity = sum / _vels.Count;
            _lastPos = transform.position;

            if (_rig.InVR)
            {
                bool gripping = XRInputs.Grip(Node) > 0.6f;
                if (gripping && !_wasGripping && !_rig.Tools.HandBusy(Node)) TryGrabNear();
                if (!gripping && _wasGripping) Drop();
                _wasGripping = gripping;
            }
            else if (Node == XRNode.RightHand && !Computer.Typing && !_rig.Tools.MenuOpen)
            {
                bool grabKey = Keys.MouseDown(1) || Keys.Down(KeyCode.F);
                if (grabKey)
                {
                    if (Held != null) Drop();
                    else if (_rig.Tools.Current == ToolKind.Hands) TryGrabAimed();
                }
                // Left click while holding something throws it.
                if (Held != null && Keys.MouseDown(0)) Drop();
            }

            if (Held != null)
            {
                Vector3 hold = _rig.InVR ? transform.position : _rig.Camera.transform.TransformPoint(new Vector3(0.15f, -0.15f, 0.7f));
                Held.Body.MovePosition(hold);
                Held.Body.MoveRotation(transform.rotation);
            }
        }

        void TryGrabNear()
        {
            int n = Physics.OverlapSphereNonAlloc(transform.position, 0.14f, Hits, Layers.AllButPlayer, QueryTriggerInteraction.Collide);
            Grab(Hits, n, transform.position);
        }

        void TryGrabAimed()
        {
            RaycastHit hit;
            if (!Physics.Raycast(_rig.AimRay, out hit, 3f, Layers.AllButPlayer, QueryTriggerInteraction.Collide)) return;
            _rig.Punch();
            int n = Physics.OverlapSphereNonAlloc(hit.point, 0.2f, Hits, Layers.AllButPlayer, QueryTriggerInteraction.Collide);
            Grab(Hits, n, hit.point);
        }

        void Grab(Collider[] hits, int n, Vector3 at)
        {
            Grabbable best = null;
            float bestD = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var rip = hits[i].GetComponentInParent<Rippable>();
                if (rip != null && !rip.IsRipped)
                {
                    var g = rip.Rip();
                    if (g != null) { Hold(g); XRInputs.Buzz(Node, 0.9f, 0.15f); return; }
                }
                var grab = hits[i].GetComponentInParent<Grabbable>();
                if (grab == null || grab.HeldBy != null) continue;
                float d = (grab.transform.position - at).sqrMagnitude;
                if (d < bestD) { bestD = d; best = grab; }
            }
            if (best != null) { Hold(best); XRInputs.Buzz(Node, 0.4f, 0.05f); }
        }

        void Hold(Grabbable g)
        {
            Held = g;
            g.HeldBy = this;
            g.Body.isKinematic = true;
            g.Frozen = false;
        }

        public void Drop()
        {
            if (Held == null) return;
            var g = Held;
            Held = null;
            if (g == null) return;
            g.HeldBy = null;
            g.Body.isKinematic = false;
            g.Body.linearVelocity = _rig.InVR ? Velocity * 1.3f : _rig.Camera.transform.forward * 9f + Vector3.up * 1.5f;
        }
    }
}
