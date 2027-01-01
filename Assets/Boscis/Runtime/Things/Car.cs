using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// A horse you can ride (War). The host's machine does the physics: two springs where its feet are, a push and some grip. Whoever sits on it
    /// rides along on their own machine (PlayerRig.Ride) and sends what they're doing. The legs: Steed.cs.
    /// VR: grab it to get on, pull the reins with your hands (or the left stick), triggers = go and stop, B = get off.
    /// </summary>
    public sealed class Car : MonoBehaviour
    {
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static readonly Vector3 Saddle = V(0, 2.0f, -0.1f), Reins = V(0, 1.62f, 0.3f), Box = V(0.6f, 1.8f, 1.5f);
        static readonly float[] Feet = { 0.5f, -0.56f };
        /// <summary>How far the reins turn each way, in degrees.</summary>
        public const float Lock = 40f, RimSize = 0.16f, Reach = 0.5f;
        const float Top = 0.95f, Sink = 0.07f, Mass = 140f, Fast = 13.5f, Throw = 13f;
        const float Spring = 9.81f * Mass / 2f / Sink, Damping = 1160f;

        public NetThing Thing { get; private set; }
        Actor _rider;
        float _steer, _gas, _brake, _heard = -9f, _lift, _pitch, _show;
        Pose _parked;
        readonly Dictionary<int, float> _ran = new Dictionary<int, float>();
        int _ground;
        Vector3 _last, _was;
        Steed _steed;
        static Game G => Game.Instance;

        /// <summary>The model, its colliders and its weight. Called while it stands straight at its own origin.</summary>
        public static void Dress(GameObject go)
        {
            var model = Make.Model("Horse", go.transform);
            var belly = go.AddComponent<CapsuleCollider>();
            belly.direction = 2; belly.center = new Vector3(0, 1.12f, -0.06f); belly.radius = 0.29f; belly.height = 1.55f;
            var throat = new GameObject("Neck");
            throat.transform.SetParent(go.transform, false);
            throat.transform.localPosition = new Vector3(0, 1.5f, 0.78f);
            throat.transform.localRotation = Quaternion.Euler(38f, 0, 0);
            var neck = throat.AddComponent<CapsuleCollider>();
            neck.radius = 0.15f; neck.height = 0.95f;
            // The saddle: you can point at it to get on, but nobody bumps into it.
            var seat = new GameObject("Door");
            seat.transform.SetParent(go.transform, false);
            var box = seat.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = V(0, 1.35f, -0.02f);
            box.size = V(0.8f, 0.9f, 1.5f);
            var car = go.AddComponent<Car>();
            if (model != null) car._steed = Steed.Of(go, model.transform);
        }

        void Start()
        {
            Thing = GetComponent<NetThing>();
            _parked = new Pose(transform.position, transform.rotation);
            _last = transform.position;
            var rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.automaticCenterOfMass = false;
                rb.centerOfMass = V(0, 0.6f, 0);
                rb.angularDamping = 0.6f;
                rb.maxAngularVelocity = 6f;
                rb.automaticInertiaTensor = false;
                rb.inertiaTensor = V(42f, 42f, 14f);
                rb.inertiaTensorRotation = Quaternion.identity;
            }
            Faraway.On(gameObject, "Horse", 14f);
        }

        // ---------------------------------------------------------------- getting on and off

        public static Car Of(NetThing t) => t != null ? t.GetComponent<Car>() : null;
        /// <summary>Where the rider's eyes are.</summary>
        public Vector3 Eye => transform.TransformPoint(Saddle);
        /// <summary>Which way it faces, ignoring slopes.</summary>
        public float Yaw
        {
            get
            {
                Vector3 f = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
                return f.sqrMagnitude > 0.01f ? Quaternion.LookRotation(f).eulerAngles.y : transform.eulerAngles.y;
            }
        }
        public Vector3 WheelCentre => transform.TransformPoint(Reins);
        public Vector3 WheelNormal => transform.up;

        /// <summary>Somewhere to stand next to it.</summary>
        public Vector3 Beside()
        {
            for (int i = 0; i < 4; i++)
            {
                Vector3 off = i < 2 ? V(i == 0 ? -0.95f : 0.95f, 1.1f, Saddle.z) : V(0, 1.1f, (i == 2 ? -1f : 1f) * 1.8f);
                Vector3 from = Eye, to = transform.TransformPoint(off);
                RaycastHit hit;
                if (Meets(from, to - from, (to - from).magnitude, out hit) || Physics.CheckSphere(to, 0.2f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                return Meets(to, Vector3.down, 4f, out hit) ? hit.point : to;
            }
            return transform.TransformPoint(V(0, 1.7f, 0));
        }

        static readonly RaycastHit[] Seen = new RaycastHit[24];
        /// <summary>The first solid thing that way that isn't this horse.</summary>
        bool Meets(Vector3 from, Vector3 dir, float range, out RaycastHit hit)
        {
            hit = default(RaycastHit);
            int n = Physics.RaycastNonAlloc(from, dir, Seen, range, Layers.WorldMask, QueryTriggerInteraction.Ignore);
            bool any = false;
            for (int i = 0; i < n; i++)
            {
                if (any && Seen[i].distance >= hit.distance || Seen[i].collider.transform.IsChildOf(transform)) continue;
                hit = Seen[i];
                any = true;
            }
            return any;
        }

        public void Ask(Vector3 at) => G.Do(new NetAct { Kind = ActKind.Sit, A = Thing.Id, P = Num.N(at) });
        public void AskOut() => G.Do(new NetAct { Kind = ActKind.Sit, A = Thing.Id, B = -1 });

        /// <summary>Host: somebody wants on or off.</summary>
        public void Sit(Actor who, bool on)
        {
            if (Thing == null) Thing = GetComponent<NetThing>(); // made this very moment: Start hasn't run yet
            if (!on)
            {
                if (_rider == who) _rider = null;
                who.Command(new NetAct { Kind = ActKind.Seat, A = Thing.Id, B = -1 });
                return;
            }
            if (_rider == who || !who.Alive || (who.Body - transform.position).sqrMagnitude > 36f) return;
            if (_rider != null) { who.Hud("Somebody's on it!", 1.5f); return; }
            _rider = who;
            who.Command(new NetAct { Kind = ActKind.Seat, A = Thing.Id });
        }

        public void Empty() { if (_rider != null) Sit(_rider, false); }
        public bool Anybody => _rider != null;
        public bool Carries(Actor a) => _rider != null && _rider == a;
        /// <summary>What somebody is riding, or null.</summary>
        public static Car Of(Actor a)
        {
            foreach (var t in NetThing.All.Values)
            {
                var c = t != null ? t.GetComponent<Car>() : null;
                if (c != null && c.Carries(a)) return c;
            }
            return null;
        }

        /// <summary>Host: what the rider's hands are doing.</summary>
        public void Control(Actor who, float steer, float gas, float brake, float lift)
        {
            if (_rider == null || _rider != who) return;
            _steer = Mathf.Clamp(steer, -1f, 1f);
            _gas = Mathf.Clamp01(gas);
            _brake = Mathf.Clamp01(brake);
            _lift = Mathf.Clamp(lift, -1f, 1f);
            _heard = Time.time;
        }

        // ---------------------------------------------------------------- running (host)

        static float Angle(float speed) => Mathf.Lerp(40f, 8f, Mathf.Sqrt(Mathf.Clamp01(Mathf.Abs(speed) / Fast)));

        void FixedUpdate()
        {
            if (Thing == null || Thing.Puppet || Thing.Body == null) return;
            var rb = Thing.Body;
            if (_rider != null && (_rider.Gone || !_rider.Alive)) _rider = null;
            bool driver = _rider != null;
            float dt = Time.fixedDeltaTime;
            if (!driver || Time.time - _heard > 0.7f) { _steer = Mathf.MoveTowards(_steer, 0, dt * 3f); _gas = _brake = _lift = 0f; }
            Thing.Anim = (NetThing.Mood)(byte)Mathf.RoundToInt(128f + _steer * 100f);
            if (transform.position.y < G.Map.FallY - 3f)
            {
                rb.position = _parked.position + Vector3.up * 0.5f;
                rb.rotation = _parked.rotation;
                rb.linearVelocity = rb.angularVelocity = Vector3.zero;
                return;
            }
            Vector3 vel = rb.linearVelocity;
            _was = vel;
            Thing.Speed = vel.magnitude;
            if (rb.isKinematic || rb.IsSleeping() && !driver) return;

            float along = Vector3.Dot(vel, transform.forward), load = rb.mass / 2f, turn = Angle(along) * _steer;
            _ground = 0;
            Vector3 floor = Vector3.zero;
            bool rear = false;
            for (int i = 0; i < 2; i++)
            {
                Vector3 from = transform.TransformPoint(V(0, Top, Feet[i]));
                const float reach = Top + Sink;
                RaycastHit hit;
                if (!Meets(from, -transform.up, reach, out hit)) continue;
                _ground++;
                floor += hit.normal;
                if (i == 1) rear = true;
                Vector3 v = rb.GetPointVelocity(hit.point);
                float push = Mathf.Max(0f, (reach - hit.distance) * Spring - Vector3.Dot(v, transform.up) * Damping);
                rb.AddForceAtPosition(transform.up * Mathf.Min(push, load * 60f), from);

                Quaternion way = i == 0 ? Quaternion.AngleAxis(turn, transform.up) * transform.rotation : transform.rotation;
                Vector3 fwd = Vector3.ProjectOnPlane(way * Vector3.forward, hit.normal).normalized, side = Vector3.ProjectOnPlane(way * Vector3.right, hit.normal).normalized;
                float vf = Vector3.Dot(v, fwd), vs = Vector3.Dot(v, side), drive = 0f;
                if (_gas > 0.05f) drive += (vf < -0.5f ? 12.4f : 8f * Mathf.Clamp01(1.05f - vf / Fast)) * _gas * (_pitch > 6f ? 1.8f : 1f);
                if (_brake > 0.05f) drive -= vf > 0.5f ? 12f * _brake : 5.3f * _brake * Mathf.Clamp01(1.05f + vf / 6f);
                if (_gas < 0.05f && _brake < 0.05f) drive -= Mathf.Clamp(vf * (driver ? 1.1f : 5f), -9f, 9f);
                rb.AddForceAtPosition((fwd * drive - side * Mathf.Clamp(vs * 10f, -17f, 17f)) * load, hit.point + transform.up * 0.6f);
            }
            // It goes round the corner you ask for, whatever the ground thinks of it.
            float round = 0f;
            if (_ground >= 1 && Mathf.Abs(along) > 0.4f)
            {
                float most = 15.8f / Mathf.Abs(along);
                round = Mathf.Clamp(along * Mathf.Tan(turn * Mathf.Deg2Rad) / 1.06f, -most, most);
                rb.AddTorque(transform.up * ((round - Vector3.Dot(rb.angularVelocity, transform.up)) * 7f), ForceMode.Acceleration);
            }
            Balance(rb, floor, along, round, rear, driver, dt);
            if (vel.sqrMagnitude > 9f && G.Mode != null) G.Mode.RunOver(_rider, this, vel);
        }

        /// <summary>It leans into corners, and rears up when you pull the reins.</summary>
        void Balance(Rigidbody rb, Vector3 floor, float along, float round, bool rear, bool driver, float dt)
        {
            Vector3 up = _ground > 0 ? floor.normalized : Vector3.up, fwd = Vector3.ProjectOnPlane(transform.forward, up).normalized;
            if (fwd.sqrMagnitude < 0.1f) fwd = Vector3.ProjectOnPlane(transform.up, up).normalized;
            float lean = driver ? Mathf.Clamp(Mathf.Atan(along * round / 9.81f) * Mathf.Rad2Deg, -42f, 42f) * 0.8f : 0f;
            bool can = driver && _lift > 0.04f && (rear || _pitch > 5f) && (along > 0.8f || _gas > 0.15f);
            _pitch = Mathf.MoveTowards(_pitch, can ? 8f + 44f * _lift : 0f, dt * (can ? 110f : 130f));
            var want = Quaternion.LookRotation(fwd, up) * Quaternion.Euler(-_pitch, 0, -lean);
            // Turn towards that, the short way round, without touching which way it's heading.
            Vector3 fix = Vector3.Cross(transform.up, want * Vector3.up) + transform.right * Vector3.Dot(Vector3.Cross(transform.forward, want * Vector3.forward), transform.right) * 0.5f;
            Vector3 spin = rb.angularVelocity - transform.up * Vector3.Dot(rb.angularVelocity, transform.up);
            rb.AddTorque((fix * 170f - spin * 21f) * (_ground > 0 || _pitch > 1f ? 1f : 0.45f), ForceMode.Acceleration);
        }

        /// <summary>It ran into something: it stops and you don't.</summary>
        void OnCollisionEnter(Collision c)
        {
            if (Thing == null || Thing.Puppet || Thing.Body == null || c.contactCount == 0 || _rider == null) return;
            if (c.rigidbody != null && c.rigidbody.mass < Mass * 0.3f || c.collider.name == "Barrier") return;
            Vector3 n = c.GetContact(0).normal;
            float hard = Mathf.Max(Mathf.Abs(Vector3.Dot(c.relativeVelocity, n)), -Vector3.Dot(_was, n));
            // The ground isn't what throws you off, unless you land on your head.
            if (hard < Throw || n.y > 0.6f && transform.up.y > 0.4f) return;
            var who = _rider;
            _rider = null;
            who.ClearUntil = Time.time + 1.2f;
            who.Command(new NetAct { Kind = ActKind.Seat, A = Thing.Id, B = -2, P = Num.N(_was * 0.55f + Vector3.up * 3.2f) });
        }

        /// <summary>Host: is this spot being hit right now? Once per person per bump.</summary>
        public bool Hits(int id, Vector3 body, Vector3 vel)
        {
            Vector3 p = transform.InverseTransformPoint(body), v = transform.InverseTransformDirection(vel);
            if (Mathf.Abs(p.x) > Box.x || Mathf.Abs(p.z) > Box.z || p.y < -0.4f || p.y > Box.y) return false;
            if (v.z * p.z < 0f && Mathf.Abs(p.x) < 0.9f) return false;
            float until;
            if (_ran.TryGetValue(id, out until) && Time.time < until) return false;
            _ran[id] = Time.time + 0.9f;
            return true;
        }

        // ---------------------------------------------------------------- how it looks

        void Update()
        {
            if (Thing == null) return;
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            Vector3 moved = transform.position - _last;
            _last = transform.position;
            float speed = moved.sqrMagnitude > 25f ? 0f : Vector3.Dot(moved, transform.forward) / dt;
            float want = Thing.Anim == NetThing.Mood.None ? 0f : ((byte)Thing.Anim - 128f) / 100f;
            _show = Mathf.Lerp(_show, want, 1f - Mathf.Exp(-14f * dt));
            if (_steed != null) _steed.Go(_pitch > 9f ? 0f : speed);
        }

        /// <summary>Where a hand holds the reins; -1 left, 1 right.</summary>
        public void Rim(float side, out Vector3 at, out Quaternion rot)
        {
            var spin = Quaternion.AngleAxis(_show * Lock, Vector3.up);
            at = transform.TransformPoint(Reins + spin * new Vector3(side * RimSize, 0, 0) - new Vector3(0, 0, 0.03f));
            rot = transform.rotation * spin * Quaternion.Euler(-38f, side * -14f, side * 24f);
        }
    }
}
