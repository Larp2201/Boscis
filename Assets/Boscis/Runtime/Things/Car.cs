using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// A buggy you can drive (Sandbox). The host's machine does the physics: four springy wheels, an engine and grip. Whoever sits
    /// in it rides along on their own machine (PlayerRig.Ride) and the one behind the wheel sends what they're doing.
    /// VR: grab the car to get in, turn the wheel with your hands (or the left stick), triggers = gas and brake, B = get out.
    /// PC and phone: F / GRAB gets in, walk controls drive, jump or F gets out.
    /// </summary>
    public class Car : MonoBehaviour
    {
        public const int Seats = 4;
        const float Radius = 0.36f, Top = 0.75f, Travel = 0.85f, Spring = 2943f, Damping = 420f, Fast = 17f;
        /// <summary>Where your eyes are in each seat; the first one drives.</summary>
        static readonly Vector3[] Eyes = { new Vector3(-0.39f, 1.2f, -0.06f), new Vector3(0.39f, 1.2f, -0.06f), new Vector3(-0.39f, 1.2f, -0.96f), new Vector3(0.39f, 1.2f, -0.96f) };
        static readonly Vector3[] Hubs = { new Vector3(-0.78f, Radius, 1.3f), new Vector3(0.78f, Radius, 1.3f), new Vector3(-0.78f, Radius, -1.3f), new Vector3(0.78f, Radius, -1.3f) };
        /// <summary>How far the steering wheel turns each way, in degrees: far enough to feel, near enough to do without letting go.</summary>
        public const float Lock = 75f;
        public const float RimSize = 0.165f;
        static readonly string[] Names = { "FL", "FR", "BL", "BR" };
        static readonly Vector3 WheelAt = new Vector3(-0.38f, 0.965f, 0.42f), WheelAxis = new Vector3(0, 0.469f, -0.883f);
        static readonly Color[] Paints = { new Color(0.85f, 0.12f, 0.1f), new Color(0.1f, 0.35f, 0.85f), new Color(0.95f, 0.7f, 0.08f), new Color(0.12f, 0.6f, 0.25f), new Color(0.95f, 0.45f, 0.1f), new Color(0.55f, 0.2f, 0.75f) };

        public NetThing Thing { get; private set; }
        /// <summary>Host: who sits where.</summary>
        readonly Actor[] _in = new Actor[Seats];
        float _steer, _gas, _brake, _heard = -9f, _tipped;
        Pose _parked;
        readonly Dictionary<int, float> _ran = new Dictionary<int, float>();

        // what it looks like, on every machine
        readonly Transform[] _tyres = new Transform[4], _rims = new Transform[4];
        readonly Quaternion[] _tyreRest = new Quaternion[4], _rimRest = new Quaternion[4];
        readonly float[] _low = new float[4];
        Transform _wheel;
        Quaternion _wheelRest;
        float _roll, _show;
        Vector3 _last;
        AudioSource _engine;

        /// <summary>The model, its colliders and its weight. Called while it stands straight at its own origin.</summary>
        public static void Dress(GameObject go)
        {
            Make.Model("Buggy", go.transform);
            Shapes.Fit(go, "Buggy");
            foreach (var h in Hubs)
            {
                // Hands feel the tyres; the ground doesn't, the springs keep them off it.
                var t = new GameObject("Tyre");
                t.transform.SetParent(go.transform, false);
                t.transform.localPosition = h;
                t.transform.localRotation = Quaternion.Euler(0, 0, 90f);
                t.transform.localScale = new Vector3(Radius * 2f, 0.14f, Radius * 2f);
                var round = t.AddComponent<MeshCollider>();
                round.convex = true;
                round.sharedMesh = MeshGen.Primitive(PrimitiveType.Cylinder);
                round.excludeLayers = Layers.WorldMask;
            }
            // The seats and the cage: you can point at them to get in, but nobody bumps into them.
            var door = new GameObject("Door");
            door.transform.SetParent(go.transform, false);
            var box = door.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0, 1.2f, -0.35f);
            box.size = new Vector3(1.7f, 0.85f, 2.3f);
            go.AddComponent<Car>();
        }

        void Awake()
        {
            var inv = Quaternion.Inverse(transform.rotation);
            for (int i = 0; i < 4; i++)
            {
                _tyres[i] = Make.Find(transform, "Rubber_" + Names[i]);
                _rims[i] = Make.Find(transform, "Metal_" + Names[i]);
                if (_tyres[i] != null) _tyreRest[i] = inv * _tyres[i].rotation;
                if (_rims[i] != null) _rimRest[i] = inv * _rims[i].rotation;
            }
            _wheel = Make.Find(transform, "Black_Steer");
            if (_wheel != null) _wheelRest = inv * _wheel.rotation;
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
                rb.centerOfMass = new Vector3(0, 0.3f, 0);
                rb.angularDamping = 0.6f;
                rb.maxAngularVelocity = 6f;
                // It weighs what a plain block that size would, wherever its bars and seats are.
                rb.automaticInertiaTensor = false;
                rb.inertiaTensor = new Vector3(170f, 190f, 24.8f);
                rb.inertiaTensorRotation = Quaternion.identity;
            }
            if (Thing != null)
            {
                var paint = Palette.Tinted("Paint", Paints[Thing.Id % Paints.Length]);
                foreach (var r in GetComponentsInChildren<Renderer>()) if (r.name == "Paint_Body") r.sharedMaterial = paint;
            }
            _engine = gameObject.AddComponent<AudioSource>();
            _engine.clip = Sfx.Engine;
            _engine.loop = true;
            _engine.spatialBlend = 1f;
            _engine.minDistance = 2f;
            _engine.maxDistance = 45f;
            _engine.rolloffMode = AudioRolloffMode.Linear;
            _engine.volume = 0f;
        }

        // ---------------------------------------------------------------- getting in and out

        public static Car Of(NetThing t) => t != null ? t.GetComponent<Car>() : null;
        /// <summary>Where the eyes of whoever sits here are.</summary>
        public Vector3 Eye(int seat) => transform.TransformPoint(Eyes[Mathf.Clamp(seat, 0, Seats - 1)]);
        /// <summary>Which way it faces, ignoring slopes.</summary>
        public float Yaw
        {
            get
            {
                Vector3 f = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
                return f.sqrMagnitude > 0.01f ? Quaternion.LookRotation(f).eulerAngles.y : transform.eulerAngles.y;
            }
        }
        public Vector3 WheelCentre => transform.TransformPoint(WheelAt);
        public Vector3 WheelNormal => transform.TransformDirection(WheelAxis);
        /// <summary>Somewhere to stand next to this seat.</summary>
        public Vector3 Beside(int seat)
        {
            float side = seat % 2 == 0 ? -1f : 1f;
            for (int i = 0; i < 4; i++)
            {
                Vector3 off = i < 2 ? new Vector3(side * 1.45f, 1.1f, Eyes[seat].z) : new Vector3(0, 1.1f, i == 2 ? -2.7f : 2.7f);
                side = -side;
                Vector3 from = Eye(seat), to = transform.TransformPoint(off);
                RaycastHit hit;
                if (Meets(from, to - from, (to - from).magnitude, out hit) || Physics.CheckSphere(to, 0.2f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                if (Meets(to, Vector3.down, 4f, out hit)) return hit.point;
                return to;
            }
            return transform.TransformPoint(new Vector3(0, 1.7f, 0));
        }

        static readonly RaycastHit[] Seen = new RaycastHit[24];
        /// <summary>The first solid thing that way that isn't this car.</summary>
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

        public void Ask(Vector3 at) => Game.Instance.Do(new NetAct { Kind = ActKind.Sit, A = Thing.Id, P = Num.N(at) });
        public void AskOut() => Game.Instance.Do(new NetAct { Kind = ActKind.Sit, A = Thing.Id, B = -1 });

        /// <summary>Host: somebody wants in (the driver's seat if it's free) or out.</summary>
        public void Sit(Actor who, bool on, Vector3 at)
        {
            int was = SeatOf(who);
            if (!on)
            {
                if (was >= 0) _in[was] = null;
                who.Command(new NetAct { Kind = ActKind.Seat, A = Thing.Id, B = -1 });
                return;
            }
            if (was >= 0 || !who.Alive || (who.Body - transform.position).sqrMagnitude > 36f) return;
            int best = _in[0] == null ? 0 : -1;
            float bestD = float.MaxValue;
            for (int i = 1; best != 0 && i < Seats; i++)
            {
                if (_in[i] != null) continue;
                float d = (Eye(i) - at).sqrMagnitude;
                if (d < bestD) { bestD = d; best = i; }
            }
            if (best < 0) { who.Hud("It's full!", 1.5f); return; }
            _in[best] = who;
            who.Command(new NetAct { Kind = ActKind.Seat, A = Thing.Id, B = best });
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 5, P = Num.N(transform.position) });
        }

        static Game G => Game.Instance;
        int SeatOf(Actor a) { for (int i = 0; i < Seats; i++) if (_in[i] != null && _in[i] == a) return i; return -1; }

        /// <summary>Host: what the driver's hands and feet are doing.</summary>
        public void Control(Actor who, float steer, float gas, float brake)
        {
            if (_in[0] == null || _in[0] != who) return;
            _steer = Mathf.Clamp(steer, -1f, 1f);
            _gas = Mathf.Clamp01(gas);
            _brake = Mathf.Clamp01(brake);
            _heard = Time.time;
        }

        /// <summary>How far the front wheels turn: less when you're fast, or you'd spin.</summary>
        static float Angle(float speed) => Mathf.Lerp(36f, 15f, Mathf.Clamp01(Mathf.Abs(speed) / Fast));
        /// <summary>For the automatic playtest.</summary>
        public float Steer => _steer;

        // ---------------------------------------------------------------- driving (host)

        void FixedUpdate()
        {
            if (Thing == null || Thing.Puppet || Thing.Body == null) return;
            var rb = Thing.Body;
            for (int i = 0; i < Seats; i++) if (_in[i] != null && (_in[i].Gone || !_in[i].Alive)) _in[i] = null;
            bool driver = _in[0] != null;
            if (!driver || Time.time - _heard > 0.7f) { _steer = Mathf.MoveTowards(_steer, 0, Time.fixedDeltaTime * 3f); _gas = _brake = 0f; }
            Thing.Anim = (NetThing.Mood)(byte)Mathf.RoundToInt(128f + _steer * 100f);
            if (transform.position.y < G.Map.FallY - 3f)
            {
                rb.position = _parked.position + Vector3.up * 0.5f;
                rb.rotation = _parked.rotation;
                rb.linearVelocity = rb.angularVelocity = Vector3.zero;
                return;
            }
            Vector3 vel = rb.linearVelocity;
            Thing.Speed = vel.magnitude;
            if (rb.isKinematic || rb.IsSleeping() && !driver) return;

            float along = Vector3.Dot(vel, transform.forward), load = rb.mass * 0.25f;
            float turn = Angle(along) * _steer;
            int ground = 0;
            for (int i = 0; i < 4; i++)
            {
                Vector3 from = transform.TransformPoint(new Vector3(Hubs[i].x, Top, Hubs[i].z));
                RaycastHit hit;
                if (!Meets(from, -transform.up, Travel, out hit)) continue;
                ground++;
                Vector3 v = rb.GetPointVelocity(hit.point);
                float push = Mathf.Max(0f, (Travel - hit.distance) * Spring - Vector3.Dot(v, transform.up) * Damping);
                push = Mathf.Min(push, load * 60f);
                rb.AddForceAtPosition(transform.up * push, from);

                Quaternion way = i < 2 ? Quaternion.AngleAxis(turn, transform.up) * transform.rotation : transform.rotation;
                Vector3 fwd = Vector3.ProjectOnPlane(way * Vector3.forward, hit.normal).normalized, side = Vector3.ProjectOnPlane(way * Vector3.right, hit.normal).normalized;
                float vf = Vector3.Dot(v, fwd), vs = Vector3.Dot(v, side);
                float drive = 0f;
                if (_gas > 0.05f) drive += vf < -0.5f ? 14f * _gas : 9f * _gas * Mathf.Clamp01(1.05f - vf / Fast);
                if (_brake > 0.05f) drive -= vf > 0.5f ? 16f * _brake : 6f * _brake * Mathf.Clamp01(1.05f + vf / 6f);
                if (_gas < 0.05f && _brake < 0.05f) drive -= Mathf.Clamp(vf * (driver ? 0.7f : 5f), -9f, 9f);
                Vector3 force = (fwd * drive - side * Mathf.Clamp(vs * 10f, -15f, 15f)) * load;
                // Pushing a bit above the ground keeps it from flipping in corners.
                rb.AddForceAtPosition(force, hit.point + transform.up * 0.24f);
            }
            // It goes round the corner the wheel asks for, whatever the tyres and the bumps think of it.
            if (ground >= 2 && Mathf.Abs(along) > 0.4f)
            {
                float most = 14f / Mathf.Abs(along), round = Mathf.Clamp(along * Mathf.Tan(turn * Mathf.Deg2Rad) / 2.6f, -most, most);
                rb.AddTorque(transform.up * ((round - Vector3.Dot(rb.angularVelocity, transform.up)) * 7f), ForceMode.Acceleration);
            }
            // On its side or roof with somebody in it: roll back over.
            _tipped = driver && transform.up.y < 0.35f && vel.sqrMagnitude < 4f ? _tipped + Time.fixedDeltaTime : 0f;
            if (_tipped > 1.2f)
            {
                _tipped = 0f;
                rb.position += Vector3.up * 1.1f;
                rb.rotation = Quaternion.Euler(0, Yaw, 0);
                rb.linearVelocity = rb.angularVelocity = Vector3.zero;
            }
            else if (ground == 0) rb.AddTorque(Vector3.Cross(transform.up, Vector3.up) * rb.mass * 2.5f);
            if (vel.sqrMagnitude > 9f && G.Mode != null) G.Mode.RunOver(_in[0], this, vel);
        }

        /// <summary>Host: is this spot being hit by the car right now? Once per person per bump.</summary>
        public bool Hits(int id, Vector3 body, Vector3 vel)
        {
            Vector3 p = transform.InverseTransformPoint(body), v = transform.InverseTransformDirection(vel);
            if (Mathf.Abs(p.x) > 1.1f || Mathf.Abs(p.z) > 2.4f || p.y < -0.4f || p.y > 1.5f) return false;
            // On the bonnet or in the back isn't in front of it.
            if (p.y > 0.95f && Mathf.Abs(p.x) < 0.8f && Mathf.Abs(p.z) < 1.9f || v.z * p.z < 0f && Mathf.Abs(p.x) < 0.9f) return false;
            float until;
            if (_ran.TryGetValue(id, out until) && Time.time < until) return false;
            _ran[id] = Time.time + 0.9f;
            return true;
        }
        public bool Carries(Actor a) => SeatOf(a) >= 0;

        // ---------------------------------------------------------------- how it looks

        void Update()
        {
            if (Thing == null) return;
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            Vector3 moved = transform.position - _last;
            _last = transform.position;
            float speed = moved.sqrMagnitude > 25f ? 0f : Vector3.Dot(moved, transform.forward) / dt;
            float want = Thing.Anim == NetThing.Mood.None ? 0f : ((byte)Thing.Anim - 128f) / 100f;
            // The wheel in your own hands turns with them, right away.
            _show = G.Player != null && G.Player.AtTheWheel(this) ? G.Player.Wheel / Lock : Mathf.Lerp(_show, want, 1f - Mathf.Exp(-14f * dt));
            Sound(Mathf.Abs(speed));
            if (Mathf.Abs(speed) < 0.03f && Mathf.Abs(_show - _drawn) < 0.004f && Time.time > _again) return;
            if (Mathf.Abs(speed) >= 0.03f) _again = Time.time + 1f;
            _drawn = _show;
            _roll = Mathf.Repeat(_roll + speed * dt / Radius * Mathf.Rad2Deg, 360f);
            float turn = Angle(speed) * _show;
            for (int i = 0; i < 4; i++)
            {
                RaycastHit hit;
                float down = Travel;
                if (Meets(transform.TransformPoint(new Vector3(Hubs[i].x, Top, Hubs[i].z)), -transform.up, Travel, out hit)) down = hit.distance;
                _low[i] = Mathf.Lerp(_low[i], Mathf.Clamp(Top - down, -0.12f, 0.16f), 0.4f);
                var rot = transform.rotation * Quaternion.AngleAxis(i < 2 ? turn : 0f, Vector3.up) * Quaternion.AngleAxis(_roll, Vector3.right);
                Vector3 at = transform.TransformPoint(Hubs[i] + Vector3.up * _low[i]);
                if (_tyres[i] != null) _tyres[i].SetPositionAndRotation(at, rot * _tyreRest[i]);
                if (_rims[i] != null) _rims[i].SetPositionAndRotation(at, rot * _rimRest[i]);
            }
            if (_wheel != null) _wheel.rotation = transform.rotation * Quaternion.AngleAxis(_show * Lock, WheelAxis) * _wheelRest;
        }
        float _drawn = 9f, _again = 1f;

        void Sound(float speed)
        {
            if (_engine == null) return;
            var me = G.Player;
            bool on = speed > 0.4f || me != null && me.Car == this || _in[0] != null;
            float vol = on ? 0.16f + Mathf.Clamp01(speed / Fast) * 0.3f : 0f;
            _engine.volume = Mathf.MoveTowards(_engine.volume, vol, Time.deltaTime * 0.8f);
            _engine.pitch = 0.7f + speed / Fast * 1.5f;
            if (_engine.volume > 0.01f && !_engine.isPlaying) _engine.Play();
            else if (_engine.volume <= 0.01f && _engine.isPlaying) _engine.Stop();
        }

        /// <summary>Where a hand holds the steering wheel; -1 left, 1 right.</summary>
        public void Rim(float side, out Vector3 at, out Quaternion rot)
        {
            var spin = Quaternion.AngleAxis(_show * Lock, WheelAxis);
            at = transform.TransformPoint(WheelAt + spin * new Vector3(side * RimSize, 0, 0) - new Vector3(0, 0, 0.03f));
            rot = transform.rotation * spin * Quaternion.Euler(-38f, side * -14f, side * 24f);
        }
    }
}
