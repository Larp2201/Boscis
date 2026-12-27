using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// Everything you can ride: the buggy, the go-kart, the skateboard, the e-bike, the e-scooter and the plane (what makes them different is in
    /// Rides.cs). The host's machine does the physics: springy wheels, an engine and grip. Whoever sits in it rides along on their own
    /// machine (PlayerRig.Ride) and the one who drives sends what they're doing.
    /// VR: grab it to get on, turn the wheel or the handlebars with your hands (or the left stick), triggers = gas and brake, B = get off.
    /// </summary>
    public partial class Car : MonoBehaviour
    {
        static readonly Color[] Paints = { new Color(0.85f, 0.12f, 0.1f), new Color(0.1f, 0.35f, 0.85f), new Color(0.95f, 0.7f, 0.08f), new Color(0.12f, 0.6f, 0.25f), new Color(0.95f, 0.45f, 0.1f), new Color(0.55f, 0.2f, 0.75f) };

        public NetThing Thing { get; private set; }
        public RideSpec Spec { get; private set; }
        public RideKind Kind => Spec.Kind;
        public int Seats => Spec.Eyes.Length;
        /// <summary>How far the steering wheel turns each way, in degrees: far enough to feel, near enough to do without letting go.</summary>
        public float Lock => Spec.Lock;
        public float RimSize => Spec.Rim;
        /// <summary>Host: who sits where.</summary>
        Actor[] _in;
        float _steer, _gas, _brake, _heard = -9f, _tipped, _lift, _pitch, _power;
        Pose _parked;
        readonly Dictionary<int, float> _ran = new Dictionary<int, float>();
        int _ground;

        // what it looks like, on every machine
        Transform[] _tyres, _rims, _bars;
        Quaternion[] _tyreRest, _rimRest, _barRest;
        float[] _low;
        Transform _model;
        Transform[] _prop;
        Quaternion _modelRest;
        float _roll, _show, _bank;
        Vector3 _last;
        AudioSource _engine;

        /// <summary>The model, its colliders and its weight. Called while it stands straight at its own origin.</summary>
        public static void Dress(GameObject go, SpawnItem item)
        {
            var spec = Rides.Get(item);
            var model = Make.Model(spec.Model, go.transform);
            if (spec.Auto) Shell(go);
            else if (!spec.Alive) Shapes.Fit(go, spec.Model);
            // Its tracks lie on the ground, and they roll: without this they drag like a brake.
            if (spec.Tracks || spec.Kind == RideKind.Boat) foreach (var c in go.GetComponentsInChildren<Collider>()) if (!c.isTrigger) c.sharedMaterial = GorillaMover.Ice;
            else
            {
                var belly = go.AddComponent<CapsuleCollider>();
                belly.direction = 2; belly.center = new Vector3(0, 1.12f, -0.06f); belly.radius = 0.29f; belly.height = 1.55f;
                var throat = new GameObject("Neck");
                throat.transform.SetParent(go.transform, false);
                throat.transform.localPosition = new Vector3(0, 1.5f, 0.78f);
                throat.transform.localRotation = Quaternion.Euler(38f, 0, 0);
                var neck = throat.AddComponent<CapsuleCollider>();
                neck.radius = 0.15f; neck.height = 0.95f;
            }
            for (int i = 0; i < spec.Hubs.Length; i++)
            {
                if (spec.Alive) break;
                if (spec.Radius[i] < 0.08f) continue;
                // Hands feel the tyres; the ground doesn't, the springs keep them off it.
                var t = new GameObject("Tyre");
                t.transform.SetParent(go.transform, false);
                t.transform.localPosition = spec.Hubs[i];
                t.transform.localRotation = Quaternion.Euler(0, 0, 90f);
                t.transform.localScale = new Vector3(spec.Radius[i] * 2f, spec.Wide, spec.Radius[i] * 2f);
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
            box.center = spec.DoorAt;
            box.size = spec.DoorSize;
            var car = go.AddComponent<Car>();
            car.Know(spec, model != null ? model.transform : null);
        }

        /// <summary>A hull you can stand in, with a hole where the door is.</summary>
        static void Shell(GameObject go)
        {
            float[,] b =
            {
                { 0, 0.84f, 1f, 1.15f, 0.05f, 4.7f }, { 1.3f, 1.8f, 1f, 0.05f, 0.95f, 4.7f }, { -1.3f, 1.8f, -0.05f, 0.05f, 0.95f, 3.55f }, { -1.3f, 1.8f, 5.05f, 0.05f, 0.95f, 0.65f }, { 0, 2.93f, 1f, 1.2f, 0.07f, 4.7f },
                { 0, 1.8f, 5.75f, 1.2f, 1f, 0.1f }, { 0, 1.9f, -3.65f, 1.2f, 1f, 0.1f }, { 0, 1.7f, 6.6f, 0.8f, 0.7f, 0.8f }, { 0, 1.9f, -5.4f, 0.8f, 0.8f, 1.7f }, { -4.4f, 3f, 0.9f, 3.2f, 0.1f, 0.9f }, { 4.4f, 3f, 0.9f, 3.2f, 0.1f, 0.9f }, { 0, 3.9f, -7f, 0.08f, 1.2f, 0.8f },
            };
            for (int i = 0; i < b.GetLength(0); i++)
            {
                var c = go.AddComponent<BoxCollider>();
                c.center = new Vector3(b[i, 0], b[i, 1], b[i, 2]);
                c.size = new Vector3(b[i, 3], b[i, 4], b[i, 5]) * 2f;
            }
        }

        void Know(RideSpec spec, Transform model)
        {
            Spec = spec;
            _model = model;
            _in = new Actor[spec.Eyes.Length];
            int n = spec.Hubs.Length;
            _tyres = new Transform[n];
            _rims = new Transform[n];
            _tyreRest = new Quaternion[n];
            _rimRest = new Quaternion[n];
            _low = new float[n];
            var inv = Quaternion.Inverse(transform.rotation);
            for (int i = 0; i < n; i++)
            {
                _tyres[i] = Make.Find(transform, "Rubber_" + spec.Wheels[i]);
                _rims[i] = Make.Find(transform, "Metal_" + spec.Wheels[i]);
                if (_rims[i] == null) _rims[i] = Make.Find(transform, "Gold_" + spec.Wheels[i]);
                if (_tyres[i] != null) _tyreRest[i] = inv * _tyres[i].rotation;
                if (_rims[i] != null) _rimRest[i] = inv * _rims[i].rotation;
            }
            _bars = new Transform[spec.SteerParts.Length];
            _barRest = new Quaternion[_bars.Length];
            for (int i = 0; i < _bars.Length; i++)
            {
                _bars[i] = Make.Find(transform, spec.SteerParts[i]);
                if (_bars[i] != null) _barRest[i] = inv * _bars[i].rotation;
            }
            Hang();
            KnowBig();
            if (Spec.Model == "Bus") BusSign.Put(this);
            if (spec.Alive && _model != null) _steed = Steed.Of(gameObject, _model);
            if (_model != null) _modelRest = _model.localRotation;
            if (Kind == RideKind.Plane || spec.Remote) { _prop = new Transform[spec.Props.Length]; for (int i = 0; i < _prop.Length; i++) _prop[i] = Make.Find(transform, spec.Props[i]); }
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
                rb.centerOfMass = Spec.Centre;
                rb.angularDamping = 0.6f;
                rb.maxAngularVelocity = 6f;
                // It weighs what a plain block that size would, wherever its bars and seats are.
                rb.automaticInertiaTensor = false;
                rb.inertiaTensor = Spec.Spin;
                rb.inertiaTensorRotation = Quaternion.identity;
            }
            if (Thing != null)
            {
                var paint = Palette.Tinted("Paint", Spec.Paint ?? Paints[Thing.Id % Paints.Length]);
                foreach (var r in GetComponentsInChildren<Renderer>()) if (r.name.StartsWith("Paint_")) r.sharedMaterial = paint;
            }
            Faraway.On(gameObject, Spec.Model + " " + (Thing != null ? Thing.Id % Paints.Length : 0), Mathf.Clamp(Spec.Box.z * 9f, 14f, 60f));
            _engine = gameObject.AddComponent<AudioSource>();
            _engine.clip = Kind == RideKind.Board ? Sfx.Rolling : Spec.Electric ? Sfx.Motor : Sfx.Engine;
            _engine.loop = true;
            _engine.spatialBlend = 1f;
            _engine.minDistance = 2f;
            _engine.maxDistance = Kind == RideKind.Plane ? 90f : 45f;
            _engine.rolloffMode = AudioRolloffMode.Linear;
            _engine.volume = 0f;
        }

        // ---------------------------------------------------------------- getting in and out

        public static Car Of(NetThing t) => t != null ? t.GetComponent<Car>() : null;
        /// <summary>Where the eyes of whoever sits here are.</summary>
        public Vector3 Eye(int seat) => transform.TransformPoint(Spec.Eyes[Mathf.Clamp(seat, 0, Seats - 1)]);
        /// <summary>Which way it faces, ignoring slopes.</summary>
        public float Yaw
        {
            get
            {
                Vector3 f = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
                return f.sqrMagnitude > 0.01f ? Quaternion.LookRotation(f).eulerAngles.y : transform.eulerAngles.y;
            }
        }
        public Vector3 WheelCentre => transform.TransformPoint(Spec.SteerAt);
        public Vector3 WheelNormal => transform.TransformDirection(Spec.SteerAxis);
        /// <summary>Somewhere to stand next to this seat.</summary>
        public Vector3 Beside(int seat)
        {
            float side = seat % 2 == 0 ? -1f : 1f;
            for (int i = 0; i < 4; i++)
            {
                Vector3 off = i < 2 ? new Vector3(side * Spec.Beside, 1.1f, Spec.Eyes[Mathf.Clamp(seat, 0, Seats - 1)].z) : new Vector3(0, 1.1f, (i == 2 ? -1f : 1f) * (Spec.Box.z + 0.3f));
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

        /// <summary>Your hand is on it here: you get in (through the door, if it has any). On a door that stands open: it shuts.</summary>
        public void Ask(Vector3 at, bool straightIn = false)
        {
            int b = 0;
            if (Spec.Hinge.HasValue && !straightIn)
            {
                Vector3 p = transform.InverseTransformPoint(at);
                int side = p.x < 0f ? 0 : 1;
                // On a door that's open: that's the door you mean. In front of a shut one: open it first.
                if (_doorCol[side] != null && (_open & 1 << side) != 0 && _doorCol[side].bounds.Contains(at) && Mathf.Abs(p.x) > 0.86f || (_open & 1 << side) == 0) b = 2 + side;
            }
            bool opens = b >= 2 && (_open & 1 << b - 2) == 0;
            Game.Instance.Do(new NetAct { Kind = ActKind.Sit, A = Thing.Id, B = b, P = Num.N(at) });
            if (opens) StartCoroutine(ThenIn(at));
        }

        /// <summary>One grab is enough: the door swings open, and in you go.</summary>
        System.Collections.IEnumerator ThenIn(Vector3 at)
        {
            yield return new WaitForSeconds(0.45f);
            var me = Game.Instance != null ? Game.Instance.Player : null;
            if (me != null && !me.Driving && !me.Dead && !me.JustOut && (me.HeadPosition - at).sqrMagnitude < 9f) Ask(at, true);
        }

        // ---------------------------------------------------------------- doors

        int _open;                                  // everybody: which doors stand open (1 = left, 2 = right)
        readonly float[] _swing = new float[2], _since = new float[2];
        readonly Transform[] _door = new Transform[2];
        readonly BoxCollider[] _doorCol = new BoxCollider[2];
        public int Doors => _open;
        /// <summary>Ice is slippery.</summary>
        static float Hold => Game.Instance != null && Game.Instance.Map != null ? Game.Instance.Map.Slippery : 1f;

        /// <summary>For the automatic playtest: how far they stand open, in degrees.</summary>
        public float Swung => Mathf.Max(_swing[0], _swing[1]);

        void Hang()
        {
            if (!Spec.Hinge.HasValue) return;
            for (int s = 0; s < 2; s++)
            {
                Vector3 h = Spec.Hinge.Value;
                if (s == 1) h.x = -h.x;
                var d = new GameObject("Hinge").transform;
                d.SetParent(transform, false);
                d.localPosition = h;
                _door[s] = d;
                foreach (var m in new[] { "Paint_Door", "Glass_Door", "Metal_Door" }) { var part = Make.Find(transform, m + (s == 0 ? "L" : "R")); if (part != null) part.SetParent(d, true); }
                var box = d.gameObject.AddComponent<BoxCollider>();
                box.center = new Vector3(0, 0.26f, -0.54f);
                box.size = new Vector3(0.07f, 1.02f, 1.04f);
                d.gameObject.layer = gameObject.layer;
                _doorCol[s] = box;
            }
        }

        /// <summary>Host: a door opens or shuts.</summary>
        public void Swing(int side, bool? open = null)
        {
            if (!Spec.Hinge.HasValue || Thing == null) return;
            bool to = open ?? (_open & 1 << side) == 0;
            int now = to ? _open | 1 << side : _open & ~(1 << side);
            if (now != _open) G.Emit(new NetAct { Kind = ActKind.Fx, A = 22, B = Thing.Id, P = Num.N(transform.position), F = now });
        }

        /// <summary>Everybody: these stand open now.</summary>
        public void DoorsAre(int open)
        {
            for (int s = 0; s < 2; s++) if (((open ^ _open) & 1 << s) != 0) { _since[s] = Time.time; if (_door[s] != null && (open & 1 << s) != 0) Sfx.Play(Sfx.Click, _door[s].position, 0.9f); }
            _open = open;
        }

        void SwingDoors(float dt)
        {
            for (int s = 0; s < 2; s++)
            {
                if (_door[s] == null) continue;
                bool open = (_open & 1 << s) != 0;
                float to = open ? 68f : 0f, was = _swing[s];
                if (was != to)
                {
                    _swing[s] = Mathf.MoveTowards(was, to, dt * (open ? 190f : 260f) * (0.35f + Mathf.Sin(Mathf.Clamp01(was / 68f) * Mathf.PI)));
                    _door[s].localRotation = Quaternion.Euler(0, _swing[s] * (s == 0 ? 1f : -1f), 0);
                    _doorCol[s].isTrigger = _swing[s] > 0.5f; // a door that moves doesn't push anybody
                    if (_swing[s] == 0f) Sfx.Play(Sfx.Thud, _door[s].position, 0.7f);
                }
                // Nobody left it open: it falls shut when they're in, when it drives off, or after a while.
                if (open && Thing != null && !Thing.Puppet && (Time.time - _since[s] > 9f || _in[0] != null && _gas > 0.2f)) Swing(s, false);
            }
        }
        public void AskOut() => Game.Instance.Do(new NetAct { Kind = ActKind.Sit, A = Thing.Id, B = -1 });

        /// <summary>Host: somebody wants in (the driver's seat if it's free) or out.</summary>
        public void Sit(Actor who, bool on, Vector3 at)
        {
            if (Thing == null) Thing = GetComponent<NetThing>(); // made this very moment: Start hasn't run yet
            if (Spec.Remote) return;
            int was = SeatOf(who);
            if (!on)
            {
                if (was >= 0) _in[was] = null;
                if (was >= 0) Swing(was % 2, true); // you step out through the door
                // Out of a plane in the air: that's what the parachute is for.
                if (was >= 0 && (Kind == RideKind.Plane || Kind == RideKind.Saucer) && Aloft(transform.position, 4f)) Off(who, was, Thing.Body != null ? Thing.Body.linearVelocity * 0.5f + Vector3.up * 5f : Vector3.up * 5f);
                else who.Command(new NetAct { Kind = ActKind.Seat, A = Thing.Id, B = -1 });
                return;
            }
            if (was >= 0 || !who.Alive || (who.Body - transform.position).sqrMagnitude > Mathf.Max(36f, (Spec.Box.z + 4f) * (Spec.Box.z + 4f))) return;
            int best = _in[0] == null && (!Spec.Auto || _taken) ? 0 : -1;
            float bestD = float.MaxValue;
            for (int i = 1; best != 0 && i < Seats; i++)
            {
                if (_in[i] != null) continue;
                float d = (Eye(i) - at).sqrMagnitude;
                if (d < bestD) { bestD = d; best = i; }
            }
            if (best < 0) { who.Hud("It's full!", 1.5f); return; }
            _in[best] = who;
            if (Spec.Hinge.HasValue) StartCoroutine(ShutSoon(best % 2));
            who.Command(new NetAct { Kind = ActKind.Seat, A = Thing.Id, B = best });
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 5, P = Num.N(transform.position) });
        }

        System.Collections.IEnumerator ShutSoon(int side) { yield return new WaitForSeconds(0.7f); for (int s = 0; s < 2; s++) Swing(s, false); }

        /// <summary>How fast something else is moving it (Shuttle).</summary>
        public float Drift;
        public bool Anybody { get { foreach (var a in _in) if (a != null) return true; return false; } }
        /// <summary>Somebody took the stick of a plane that flies itself. It's theirs now.</summary>
        public bool Taken => _taken;
        bool _taken;
        /// <summary>You sit in the back of something that flies itself: hold A and it's yours.</summary>
        public bool CanHijack(int seat) => Spec.Auto && seat > 0;
        /// <summary>Host: a passenger goes up front.</summary>
        public bool Hijack(Actor who)
        {
            int was = SeatOf(who);
            if (!CanHijack(was) || Thing.Body == null) return false;
            if (_in[0] != null) { who.Hud("Somebody's flying already!", 1.5f); return false; }
            _in[was] = null;
            _in[0] = who;
            if (!_taken)
            {
                _taken = true;
                Thing.Body.isKinematic = false;
                Thing.Body.linearVelocity = transform.forward * Drift;
                Thing.Body.angularVelocity = Vector3.zero;
                _power = Drift > 8f ? 0.75f : 0f;
            }
            _heard = Time.time;
            who.Command(new NetAct { Kind = ActKind.Seat, A = Thing.Id, B = 0 });
            return true;
        }
        /// <summary>Host: everybody off.</summary>
        public void Empty() { for (int i = 0; i < Seats; i++) if (_in[i] != null) Sit(_in[i], false, transform.position); }

        /// <summary>Nothing under this spot for a while.</summary>
        static bool Aloft(Vector3 at, float high) => !Physics.Raycast(at + Vector3.up * 0.2f, Vector3.down, high, Layers.WorldMask, QueryTriggerInteraction.Ignore);

        /// <summary>Host: thrown out of the seat, this fast. High up you get a parachute.</summary>
        void Off(Actor who, int seat, Vector3 way)
        {
            if (seat >= 0) _in[seat] = null;
            who.ClearUntil = Time.time + 1.2f;
            who.Command(new NetAct { Kind = ActKind.Seat, A = Thing.Id, B = -2, P = Num.N(way) });
        }

        static Game G => Game.Instance;
        int SeatOf(Actor a) { for (int i = 0; i < Seats; i++) if (_in[i] != null && _in[i] == a) return i; return -1; }

        /// <summary>Host: what the driver's hands and feet are doing.</summary>
        public void Control(Actor who, float steer, float gas, float brake, float lift, int trick)
        {
            if (_in[0] == null || _in[0] != who) return;
            _steer = Mathf.Clamp(steer, -1f, 1f);
            _gas = Mathf.Clamp01(gas);
            _brake = Mathf.Clamp01(brake);
            _lift = Mathf.Clamp(lift, -1f, 1f);
            _heard = Time.time;
            if (trick > 0 && trick <= (int)Trick.Backflip) Do((Trick)trick);
            else if (trick == Bomb) Drop(who);
            else if (trick == Shoot) Fire(who);
            else if (trick == Blow && Spec.Remote) Boom();
            else if (trick == Suck && Spec.Beam) { _beam = !_beam; Thing.Act = (Gesture)(_beam ? 1 : 0); }
        }

        /// <summary>Host: somebody holds the remote for this.</summary>
        public void Steered(Actor by) { Thing = GetComponent<NetThing>(); _in[0] = by; _heard = Time.time; }
        public const int Blow = 103;
        /// <summary>Host: the drone goes off.</summary>
        public void Boom()
        {
            if (_over) return;
            _over = true;
            if (G.Mode != null) G.Mode.DroneBoom(_in[0], transform.position + Vector3.up * 0.15f);
            Destroy(gameObject);
        }

        /// <summary>What the driver's A button asks for on a bomber, where a board has its tricks.</summary>
        public const int Bomb = 100;
        /// <summary>A does something on this one, so it can't be the ability button.</summary>
        public bool WantsA => Kind == RideKind.Bike || Kind == RideKind.Board || Spec.Bombs || Spec.Gun || Spec.Beam;
        float _dropped = -9f;

        /// <summary>Host: one out of the bay, as fast as the plane goes.</summary>
        void Drop(Actor who)
        {
            if (!Spec.Bombs || Thing.Body == null || Time.time - _dropped < 0.35f || GameMap.Loose == null) return;
            if (!Aloft(transform.position, 3f)) { who.Hud("Take off first!", 1.2f); return; }
            _dropped = Time.time;
            var go = Props.Build(SpawnItem.AirBomb, transform.TransformPoint(new Vector3(0, 0.3f, 0.1f)), Yaw);
            go.transform.SetParent(GameMap.Loose, true);
            var t = NetThing.Host(go, NetThing.Prop, (byte)SpawnItem.AirBomb);
            t.Body = go.GetComponent<Rigidbody>();
            t.Body.linearVelocity = Thing.Body.linearVelocity + Vector3.down * 2f;
            foreach (var mine in go.GetComponentsInChildren<Collider>()) foreach (var c in GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(mine, c);
            go.AddComponent<Falling>().By = who;
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 1, P = Num.N(transform.position) });
        }

        /// <summary>How far the front wheels turn: less when you're fast, or you'd spin.</summary>
        float Angle(float speed) => Mathf.Lerp(Spec.Wide1, Spec.Wide2, Mathf.Sqrt(Mathf.Clamp01(Mathf.Abs(speed) / Spec.Fast)));
        /// <summary>Host: it doesn't go anywhere yet (the start of a race).</summary>
        public bool Held;
        /// <summary>Host: put it down here.</summary>
        public void Place(Vector3 at, float yaw)
        {
            var rb = Thing.Body;
            transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            if (rb == null) return;
            rb.position = at;
            rb.rotation = transform.rotation;
            rb.linearVelocity = rb.angularVelocity = Vector3.zero;
        }
        float _boosted = -9f;
        /// <summary>For the automatic playtest.</summary>
        public float Steer => _steer;
        public float Lift => _pitch;
        public bool InTheAir => _ground == 0;

        // ---------------------------------------------------------------- driving (host)

        void FixedUpdate()
        {
            if (Thing == null || Thing.Puppet || Thing.Body == null) return;
            var rb = Thing.Body;
            for (int i = 0; i < Seats; i++) if (_in[i] != null && (_in[i].Gone || !_in[i].Alive)) _in[i] = null;
            bool driver = _in[0] != null;
            float dt = Time.fixedDeltaTime;
            if (!driver || Time.time - _heard > 0.7f) { _steer = Mathf.MoveTowards(_steer, 0, dt * 3f); _gas = _brake = _lift = 0f; }
            Thing.Anim = (NetThing.Mood)(byte)Mathf.RoundToInt(128f + _steer * 100f);
            if (transform.position.y < G.Map.FallY - 3f)
            {
                if (_taken) { Crash(transform.position, Vector3.up); return; } // nobody parks a hijacked plane in the sea twice
                rb.position = _parked.position + Vector3.up * 0.5f;
                rb.rotation = _parked.rotation;
                rb.linearVelocity = rb.angularVelocity = Vector3.zero;
                _power = 0f;
                return;
            }
            if (Held) _gas = _brake = _lift = 0f;
            Vector3 vel = rb.linearVelocity;
            Thing.Speed = vel.magnitude;
            if (Spec.Auto && !_taken) { Thing.Speed = Drift; return; }
            if (rb.isKinematic || rb.IsSleeping() && !driver) return;
            if (Kind == RideKind.Boat) { Sail(rb, driver, dt); return; }
            if (Slide(rb, dt)) return;

            int n = Spec.Hubs.Length;
            float along = Vector3.Dot(vel, transform.forward), load = rb.mass / n, travel = Spec.Top + Spec.Sink;
            float turn = Angle(along) * _steer;
            _was = vel;
            if (driver && _ground > 0 && Time.time - _boosted > 0.8f && BoostPad.Under(transform.position) != null)
            {
                _boosted = Time.time;
                G.Emit(new NetAct { Kind = ActKind.Fx, A = 17, B = Thing.Id, P = Num.N(transform.position) });
            }
            if (Time.time - _boosted < 0.7f && along < Spec.Fast * 1.45f) rb.AddForce(transform.forward * 20f, ForceMode.Acceleration);
            _ground = 0;
            Vector3 floor = Vector3.zero;
            bool rear = false;
            for (int i = 0; i < n; i++)
            {
                Vector3 from = transform.TransformPoint(new Vector3(Spec.Hubs[i].x, Spec.Top, Spec.Hubs[i].z));
                float reach = travel - (Spec.Hubs[i].y - Spec.Radius[i]);
                RaycastHit hit;
                if (!Meets(from, -transform.up, reach, out hit)) continue;
                _ground++;
                floor += hit.normal;
                if (i >= n - 1) rear = true;
                Vector3 v = rb.GetPointVelocity(hit.point);
                float push = Mathf.Max(0f, (reach - hit.distance) * Spec.Spring - Vector3.Dot(v, transform.up) * Spec.Damping);
                push = Mathf.Min(push, load * 60f);
                rb.AddForceAtPosition(transform.up * push, from);

                Quaternion way = i < Spec.Front ? Quaternion.AngleAxis(turn, transform.up) * transform.rotation : transform.rotation;
                Vector3 fwd = Vector3.ProjectOnPlane(way * Vector3.forward, hit.normal).normalized, side = Vector3.ProjectOnPlane(way * Vector3.right, hit.normal).normalized;
                float vf = Vector3.Dot(v, fwd), vs = Vector3.Dot(Spec.Tracks ? vel : v, side);
                float drive = 0f;
                if (Kind == RideKind.Saucer) { if (driver && (_lift > 0.05f || _gas > 0.05f || _brake > 0.05f)) continue; }
                else if (Kind != RideKind.Plane)
                {
                    // On one wheel, that wheel does all the work.
                    float work = Kind == RideKind.Bike && _pitch > 6f ? 1.8f : 1f;
                    if (_gas > 0.05f) drive += (vf < -0.5f ? Spec.Pull * 1.55f * _gas : Spec.Pull * _gas * Mathf.Clamp01(1.05f - vf / Spec.Fast)) * work;
                    if (_brake > 0.05f) drive -= vf > 0.5f ? Spec.Stop * _brake : Spec.Pull * 0.66f * _brake * Mathf.Clamp01(1.05f + vf / 6f);
                }
                else if (_power < 0.05f && _brake > 0.05f) drive -= Mathf.Clamp(vf * 4f, -Spec.Stop, Spec.Stop);
                if (_gas < 0.05f && _brake < 0.05f && _power < 0.05f) drive -= Mathf.Clamp(vf * (driver ? Spec.Drag : 5f), -9f, 9f);
                Vector3 force = (fwd * drive - side * Mathf.Clamp(vs * 10f, -Spec.Grip * Hold, Spec.Grip * Hold)) * load;
                // Pushing a bit above the ground keeps it from flipping in corners.
                rb.AddForceAtPosition(force, hit.point + transform.up * (Kind == RideKind.Car ? 0.24f * Spec.Top / 0.75f : Spec.Centre.y));
            }
            // It goes round the corner the wheel asks for, whatever the tyres and the bumps think of it.
            float round = 0f;
            if (Spec.Tracks)
            {
                // One track forwards, one back: it turns where it stands.
                if (_ground >= 3)
                {
                    round = _steer * Mathf.Lerp(1.15f, 0.6f, Mathf.Abs(along) / Spec.Fast) * (along < -0.6f ? -1f : 1f);
                    rb.AddTorque(transform.up * ((round - Vector3.Dot(rb.angularVelocity, transform.up)) * 9f), ForceMode.Acceleration);
                }
            }
            else if (Kind != RideKind.Saucer && _ground >= (n + 1) / 2 && Mathf.Abs(along) > 0.4f)
            {
                float most = Spec.Grip * (0.4f + 0.6f * Hold) * 0.93f / Mathf.Abs(along);
                round = Mathf.Clamp(along * Mathf.Tan(turn * Mathf.Deg2Rad) / Spec.Base, -most, most);
                rb.AddTorque(transform.up * ((round - Vector3.Dot(rb.angularVelocity, transform.up)) * 7f), ForceMode.Acceleration);
            }
            if (Spec.Beam) Pull(dt);
            if (Kind == RideKind.Plane) Fly(rb, driver, dt);
            else if (Kind == RideKind.Saucer) Float(rb, driver, dt);
            else if (Kind != RideKind.Car) Balance(rb, floor, along, round, rear, driver, dt);
            else
            {
                // On its side or roof with somebody in it: roll back over.
                _tipped = driver && transform.up.y < 0.35f && vel.sqrMagnitude < 4f ? _tipped + dt : 0f;
                if (_tipped > 1.2f)
                {
                    _tipped = 0f;
                    rb.position += Vector3.up * 1.1f;
                    rb.rotation = Quaternion.Euler(0, Yaw, 0);
                    rb.linearVelocity = rb.angularVelocity = Vector3.zero;
                }
                else if (_ground == 0) rb.AddTorque(Vector3.Cross(transform.up, Vector3.up) * rb.mass * 2.5f);
            }
            if (vel.sqrMagnitude > 9f && !Spec.Remote && G.Mode != null) G.Mode.RunOver(_in[0], this, vel);
        }
        Vector3 _was;

        /// <summary>Two wheels (or four tiny ones) don't stay up by themselves: lean into corners, and pull the front up for a wheelie.</summary>
        void Balance(Rigidbody rb, Vector3 floor, float along, float round, bool rear, bool driver, float dt)
        {
            if (_soon != Trick.None)
            {
                if (Time.time > _soonUntil) _soon = Trick.None;
                else if (_ground == 0 && _rail == null && Time.time - _tricked >= 0.25f) { var now = _soon; _soon = Trick.None; Do(now); }
            }
            Vector3 up = _ground > 0 ? floor.normalized : Vector3.up, fwd = Vector3.ProjectOnPlane(transform.forward, up).normalized;
            if (fwd.sqrMagnitude < 0.1f) fwd = Vector3.ProjectOnPlane(transform.up, up).normalized;
            float lean = Mathf.Clamp(Mathf.Atan(along * round / 9.81f) * Mathf.Rad2Deg, -42f, 42f) * (Kind == RideKind.Board ? 0.25f : 0.8f);
            if (!driver) lean = Kind == RideKind.Bike && !Spec.Alive ? 7f : 0f; // on its stand
            // A wheelie needs the back wheel on the ground and a bit of speed or gas.
            bool can = Kind == RideKind.Bike && driver && _lift > 0.04f && (rear || _pitch > 5f) && (along > 0.8f || _gas > 0.15f);
            // The front goes as high as the bars are lifted, and stays there; push them down and it drops.
            _pitch = Mathf.MoveTowards(_pitch, can ? 8f + 44f * _lift : 0f, dt * (can ? 110f : _lift < -0.1f ? 260f : 130f));
            var want = Quaternion.LookRotation(fwd, up) * Quaternion.Euler(-_pitch, 0, -lean);
            // Turn towards that, the short way round, without touching which way it's heading.
            Vector3 fix = Vector3.Cross(transform.up, want * Vector3.up) + transform.right * Vector3.Dot(Vector3.Cross(transform.forward, want * Vector3.forward), transform.right) * 0.5f;
            Vector3 spin = rb.angularVelocity - transform.up * Vector3.Dot(rb.angularVelocity, transform.up);
            float firm = _ground > 0 || _pitch > 1f ? 1f : 0.45f;
            rb.AddTorque((fix * 170f - spin * 21f) * firm, ForceMode.Acceleration);
            if (_ground == 0 && Kind == RideKind.Board) rb.AddTorque(-transform.up * Vector3.Dot(rb.angularVelocity, transform.up) * 4f, ForceMode.Acceleration);
        }

        // ---------------------------------------------------------------- tricks (host)

        Rail _rail;
        float _slid = -9f, _tricked = -9f, _soonUntil;
        Trick _soon;

        void Do(Trick t)
        {
            var rb = Thing.Body;
            if (rb == null || Kind != RideKind.Board) return;
            // A quick thumb: do it as soon as the board's off the ground.
            if (t != Trick.Ollie && (Time.time - _tricked < 0.25f || _ground > 0)) { _soon = t; _soonUntil = Time.time + 0.4f; return; }
            if (Time.time - _tricked < 0.25f) return;
            if (t == Trick.Ollie)
            {
                if (_ground < 2 && _rail == null) return;
                _rail = null;
                _slid = Time.time;
                rb.linearVelocity += Vector3.up * 4.4f;
            }
            else if (_ground > 0 || _rail != null) return;
            _tricked = Time.time;
            Tell(t);
        }

        void Tell(Trick t) => G.Emit(new NetAct { Kind = ActKind.Fx, A = 15, B = Thing.Id, P = Num.N(transform.position), F = (int)t });

        /// <summary>On a rail the board goes where the rail goes.</summary>
        bool Slide(Rigidbody rb, float dt)
        {
            if (Kind != RideKind.Board || _in[0] == null) { _rail = null; return false; }
            Vector3 at;
            if (_rail == null)
            {
                if (_ground > 1 || Time.time - _slid < 0.35f || rb.linearVelocity.y > 1.2f) return false;
                var r = Rail.Near(transform.position, 0.45f, out at);
                if (r == null || Mathf.Abs(Vector3.Dot(rb.linearVelocity, (r.B - r.A).normalized)) < 1.5f) return false;
                _rail = r;
                Tell(Trick.Grind);
            }
            Vector3 way = (_rail.B - _rail.A).normalized;
            float speed = Vector3.Dot(rb.linearVelocity, way);
            Rail.Near(transform.position, 3f, out at);
            Vector3 a = _rail.A, b = _rail.B;
            float along = Vector3.Dot(transform.position - a, way) + speed * dt;
            if (along < 0f || along > (b - a).magnitude || Mathf.Abs(speed) < 0.8f)
            {
                _rail = null;
                _slid = Time.time;
                rb.linearVelocity += Vector3.up * 1.2f;
                return false;
            }
            rb.linearVelocity = way * Mathf.MoveTowards(speed, 0f, dt * 0.6f) + Vector3.ClampMagnitude((a + way * along + Vector3.up * 0.02f - transform.position) * 14f, 5f);
            var turn = Quaternion.LookRotation(Vector3.ProjectOnPlane(speed > 0f ? way : -way, Vector3.up));
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, turn, dt * 9f));
            rb.angularVelocity = Vector3.zero;
            return true;
        }

        // ---------------------------------------------------------------- flying (host)

        /// <summary>
        /// An easy plane: the faster it goes the better the wings carry, it goes where its nose points, banking turns it, and with your
        /// hand off the stick it levels itself. It can't leave the map: near the edge it turns back by itself.
        /// </summary>
        void Fly(Rigidbody rb, bool driver, float dt)
        {
            _power = Mathf.Clamp01(_power + (driver ? _gas * 0.7f - _brake * 0.9f : -0.35f) * dt);
            // Nobody at the stick and it's on the ground: the propeller stops and the brakes are on.
            if (!driver && _ground > 0) { _power = 0f; Vector3 u = rb.linearVelocity; float stop = Mathf.Exp(-3f * dt); rb.linearVelocity = new Vector3(u.x * stop, u.y, u.z * stop); }
            Vector3 v = rb.linearVelocity;
            float s = Vector3.Dot(v, transform.forward), carry = Mathf.Clamp01(s / 11f);
            carry *= carry;
            rb.AddForce(transform.forward * (_power * Spec.Pull - s * Mathf.Abs(s) * Spec.Pull / (Spec.Fast * Spec.Fast)), ForceMode.Acceleration);
            rb.AddForce(transform.up * (-Physics.gravity.y * carry * Mathf.Lerp(1f, Mathf.Clamp(1f / Mathf.Max(0.35f, transform.up.y), 1f, 1.5f), 0.8f)), ForceMode.Acceleration);
            if (_ground == 0)
            {
                // The air pushes it straight along its nose.
                Vector3 want = transform.forward * v.magnitude;
                rb.linearVelocity = Vector3.Lerp(v, new Vector3(want.x, Mathf.Lerp(v.y, want.y, carry), want.z), 1f - Mathf.Exp(-2.6f * carry * dt));
            }
            float roll = -Mathf.Asin(Mathf.Clamp(transform.right.y, -1f, 1f)) * Mathf.Rad2Deg, nose = Mathf.Asin(Mathf.Clamp(transform.forward.y, -1f, 1f)) * Mathf.Rad2Deg;
            float bank = _steer, pull = _lift;
            Vector3 home = G.Map.Middle - transform.position;
            home.y = 0f;
            // At this speed a turn takes a while: heading out, it starts earlier.
            float away = home.magnitude - G.Map.Wide + 34f * Mathf.Clamp01(0.4f - Vector3.Dot(v.normalized, home.normalized));
            if (_ground == 0 && away > 0f)
            {
                float off = Vector3.SignedAngle(Vector3.ProjectOnPlane(transform.forward, Vector3.up), home, Vector3.up);
                bank = Mathf.Lerp(bank, Mathf.Clamp(off / 25f, -1f, 1f), Mathf.Clamp01(away / 14f));
            }
            // A co-pilot: heading into the ground or a wall it pulls up and turns away in time. Push the stick all the way and it lets you.
            RaycastHit ahead;
            if (_ground == 0 && s > 6f && driver && pull > -0.85f && Physics.SphereCast(transform.position, 1.1f, v.normalized, out ahead, v.magnitude * 1.7f, Layers.WorldMask, QueryTriggerInteraction.Ignore) && ahead.rigidbody == null && ahead.collider.name != "Barrier")
            {
                float soon = 1f - Mathf.Clamp01(ahead.distance / (v.magnitude * 1.7f));
                bool landing = ahead.normal.y > 0.7f && _power < 0.45f && v.y > -4f;
                if (!landing)
                {
                    pull = Mathf.Max(pull, Mathf.Lerp(0.25f, 1f, soon));
                    if (ahead.normal.y < 0.6f)
                    {
                        float side = Vector3.Dot(ahead.normal, Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized);
                        bank = Mathf.Clamp(bank + (side >= 0f ? 1f : -1f) * Mathf.Lerp(0.5f, 1.6f, soon), -1f, 1f);
                    }
                }
            }
            // Full power on the runway: it takes off by itself.
            if (_ground > 0 && driver && _power > 0.6f && s > 10f) pull = Mathf.Max(pull, 0.35f);
            if (transform.position.y > G.Map.Middle.y + G.Map.High) pull = Mathf.Min(pull, -0.35f);
            float wantRoll = bank * 58f, wantNose = pull * 48f - (carry < 0.6f && _ground == 0 ? 28f * (1f - carry) : 0f);
            if (_ground > 0 && s < 9f) { wantNose = Mathf.Min(wantNose, 0f); return; }
            // Looping isn't in it, but steep climbs, dives and tight turns are.
            float turn = Mathf.Sin(roll * Mathf.Deg2Rad) * 46f * carry * Mathf.Clamp(20f / Mathf.Max(8f, s), 0.6f, 1.6f);
            Vector3 rate = transform.right * (Mathf.Clamp((nose - wantNose) * 2.4f, -62f, 62f) * Mathf.Deg2Rad)
                         - transform.forward * (Mathf.Clamp((wantRoll - roll) * 3f, -115f, 115f) * Mathf.Deg2Rad * (_ground > 0 ? 0.15f : 1f))
                         + Vector3.up * (turn * Mathf.Deg2Rad);
            rb.angularVelocity = Vector3.Lerp(rb.angularVelocity, rate, 1f - Mathf.Exp(-7f * Mathf.Max(0.15f, carry) * dt));
        }

        /// <summary>Hit something. A bike or a board stops and you don't; a plane doesn't survive it.</summary>
        void OnCollisionEnter(Collision c)
        {
            if (Thing == null || Thing.Puppet || Thing.Body == null || c.contactCount == 0 || _over) return;
            if (c.rigidbody != null && c.rigidbody.mass < Spec.Mass * 0.3f) return;
            if (c.collider.name == "Barrier") return; // the edge of the world: it only pushes back
            Vector3 n = c.GetContact(0).normal;
            float hard = Mathf.Max(Mathf.Abs(Vector3.Dot(c.relativeVelocity, n)), -Vector3.Dot(_was, n));
            if (Kind == RideKind.Plane)
            {
                bool wheels = n.y > 0.7f && transform.up.y > 0.8f; // a bad landing
                if (hard > (wheels ? 11f : 4.5f)) Debug.Log($"[Boscis] {Kind} hit {c.collider.name} at {c.GetContact(0).point}, {hard:0.0} m/s");
                if (hard > (wheels ? 11f : 4.5f)) Crash(c.GetContact(0).point, n);
                return;
            }
            // The ground isn't what throws you off, unless you land on your head.
            if (hard < Spec.Throw || n.y > 0.6f && transform.up.y > 0.4f) return;
            for (int i = 0; i < Seats; i++) if (_in[i] != null) Off(_in[i], i, _was * 0.55f + Vector3.up * 3.2f);
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 1, P = Num.N(transform.position) });
        }

        bool _over;
        /// <summary>Host: it breaks into its parts, and everybody in it hangs on a parachute. The building doesn't notice.</summary>
        void Crash(Vector3 at, Vector3 n)
        {
            if (_over) return;
            _over = true;
            for (int i = 0; i < Seats; i++) if (_in[i] != null) Off(_in[i], i, new Vector3(n.x * 7f - _was.x * 0.15f, 13f, n.z * 7f - _was.z * 0.15f)); // away from what you hit: on a hillside you'd land before the parachute opens
            G.Emit(new NetAct { Kind = ActKind.Fx, A = 16, B = Thing.Id, P = Num.N(at), Q = Num.N(_was) });
            if (G.Mode != null) G.Mode.Fireball(at);
            Destroy(gameObject, 0.15f);
        }

        /// <summary>Everybody: the plane comes apart into the pieces it was built from.</summary>
        public void Scatter(Vector3 at, Vector3 speed)
        {
            if (_model == null || GameMap.Loose == null) return;
            var bits = new List<Transform>();
            foreach (var r in _model.GetComponentsInChildren<MeshRenderer>()) if (r.name.Contains("_") && !r.name.StartsWith("White_Dials") && !r.name.StartsWith("Red_Needles") && !r.name.StartsWith("Metal_Wires")) bits.Add(r.transform);
            foreach (var b in bits)
            {
                var mesh = b.GetComponent<MeshFilter>();
                if (mesh == null || mesh.sharedMesh == null) continue;
                var go = new GameObject("Wreck") { layer = Layers.Actor };
                go.transform.SetParent(GameMap.Loose, false);
                go.transform.SetPositionAndRotation(b.position, b.rotation);
                go.transform.localScale = b.lossyScale;
                go.AddComponent<MeshFilter>().sharedMesh = mesh.sharedMesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = b.GetComponent<MeshRenderer>().sharedMaterials;
                var box = go.AddComponent<BoxCollider>();
                box.center = mesh.sharedMesh.bounds.center;
                box.size = mesh.sharedMesh.bounds.size * 0.8f;
                var body = go.AddComponent<Rigidbody>();
                body.mass = 5f;
                Vector3 mid = go.transform.TransformPoint(box.center);
                body.linearVelocity = -speed * 0.12f + (mid - at).normalized * Random.Range(2f, 6f) + Vector3.up * Random.Range(1f, 5f);
                body.angularVelocity = Random.insideUnitSphere * 7f;
                Destroy(go, Random.Range(7f, 11f));
            }
            _model.gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------- tricks: what you see

        Trick _trick;
        public Trick LastTrick => _trick;
        float _trickAt = -9f;
        public void Show(Trick t)
        {
            _trick = t;
            _trickAt = Time.time;
            Sfx.Play(t == Trick.Grind ? Sfx.Whirr : Sfx.Click, transform.position, 0.7f);
            if (t == Trick.Grind) Gore.Dust(transform.position, Vector3.up, 12);
            if (G.Player != null && G.Player.Car == this && t != Trick.Ollie) G.ShowHud(t == Trick.Shove ? "360 SHOVE-IT!" : t.ToString().ToUpperInvariant() + "!", 1.1f);
        }

        /// <summary>The board spins under your feet; the thing itself stays level.</summary>
        void Flip()
        {
            if (_model == null) return;
            float t = (Time.time - _trickAt) / 0.48f;
            if (t > 1f) { if (_flipped) { _flipped = false; _model.localRotation = _modelRest; _model.localPosition = Vector3.zero; } return; }
            _flipped = true;
            float e = t * t * (3f - 2f * t);
            Quaternion q = Quaternion.identity;
            if (_trick == Trick.Kickflip) q = Quaternion.Euler(0, 0, 360f * e);
            else if (_trick == Trick.Heelflip) q = Quaternion.Euler(0, 0, -360f * e);
            else if (_trick == Trick.Shove) q = Quaternion.Euler(0, 360f * e, 0);
            else if (_trick == Trick.Backflip) q = Quaternion.Euler(-360f * e, 0, 0);
            else if (_trick == Trick.Ollie) q = Quaternion.Euler(-32f * Mathf.Sin(t * Mathf.PI), 0, 0);
            _model.localRotation = q * _modelRest;
            _model.localPosition = new Vector3(0, 0.1f, 0) - q * new Vector3(0, 0.1f, 0);
        }
        bool _flipped;

        /// <summary>Host: is this spot being hit by the car right now? Once per person per bump.</summary>
        public bool Hits(int id, Vector3 body, Vector3 vel)
        {
            Vector3 p = transform.InverseTransformPoint(body), v = transform.InverseTransformDirection(vel);
            if (Mathf.Abs(p.x) > Spec.Box.x || Mathf.Abs(p.z) > Spec.Box.z || p.y < -0.4f || p.y > Spec.Box.y) return false;
            // On the bonnet or in the back isn't in front of it.
            if (Kind == RideKind.Car && Seats > 1 && p.y > 0.95f && Mathf.Abs(p.x) < 0.8f && Mathf.Abs(p.z) < 1.9f || v.z * p.z < 0f && Mathf.Abs(p.x) < 0.9f) return false;
            float until;
            if (_ran.TryGetValue(id, out until) && Time.time < until) return false;
            _ran[id] = Time.time + 0.9f;
            return true;
        }
        public bool Carries(Actor a) => SeatOf(a) >= 0;
        public bool Drives(Actor a) => SeatOf(a) == 0;
        /// <summary>What somebody is sitting in, or null.</summary>
        public static Car Of(Actor a)
        {
            foreach (var t in NetThing.All.Values)
            {
                var c = t != null ? t.GetComponent<Car>() : null;
                if (c != null && c.Carries(a)) return c;
            }
            return null;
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
            // The wheel in your own hands turns with them, right away.
            bool mine = G.Player != null && G.Player.AtTheWheel(this);
            _show = mine ? G.Player.Wheel / Lock : Mathf.Lerp(_show, want, 1f - Mathf.Exp(-14f * dt));
            _bank = mine ? G.Player.Stick : 0f;
            if (_steed != null) _steed.Go(_pitch > 9f ? 0f : speed); else Sound(Mathf.Abs(speed));
            if (_prop != null)
            {
                _turned = Mathf.Repeat(_turned + _engine.volume / Spec.Loud * 2600f * dt, 360f);
                foreach (var p in _prop) if (p != null) p.localRotation = PropAt(p);
            }
            if (Kind == RideKind.Board) Flip();
            else if (Kind == RideKind.Boat) Wake(speed);
            SwingDoors(dt);
            TurnTurret(dt);
            Glow(dt);
            if (Mathf.Abs(speed) < 0.03f && Mathf.Abs(_show - _drawn) < 0.004f && Mathf.Abs(_bank - _drawnBank) < 0.01f && Time.time > _again) return;
            if (Mathf.Abs(speed) >= 0.03f) _again = Time.time + 1f;
            _drawn = _show;
            _drawnBank = _bank;
            bool bike = Kind == RideKind.Bike, plane = Kind == RideKind.Plane;
            var steer = plane ? Quaternion.Euler(-_bank * Lock, 0, -_show * Lock) : Quaternion.AngleAxis(_show * Lock, Spec.SteerAxis);
            float turn = Angle(speed) * _show;
            for (int i = 0; i < Spec.Hubs.Length; i++)
            {
                if (_tyres[i] == null) continue;
                _roll = i == 0 ? Mathf.Repeat(_roll + speed * dt / Spec.Radius[0] * Mathf.Rad2Deg, 360f) : _roll;
                RaycastHit hit;
                float reach = Spec.Top + Spec.Sink - (Spec.Hubs[i].y - Spec.Radius[i]), down = reach;
                if (Meets(transform.TransformPoint(new Vector3(Spec.Hubs[i].x, Spec.Top, Spec.Hubs[i].z)), -transform.up, reach, out hit)) down = hit.distance;
                _low[i] = Mathf.Lerp(_low[i], Mathf.Clamp(reach - Spec.Sink - down, -Spec.Shift, Spec.Shift * 1.33f), 0.4f);
                bool front = i < Spec.Front;
                var way = !front ? Quaternion.identity : bike ? steer : Quaternion.AngleAxis(turn, Vector3.up);
                var rot = transform.rotation * way * Quaternion.AngleAxis(_roll * Spec.Radius[0] / Spec.Radius[i], Vector3.right);
                Vector3 hub = front && bike ? Spec.SteerPivot + steer * (Spec.Hubs[i] - Spec.SteerPivot) : Spec.Hubs[i];
                Vector3 at = transform.TransformPoint(hub + Vector3.up * _low[i]);
                _tyres[i].SetPositionAndRotation(at, rot * _tyreRest[i]);
                if (_rims[i] != null) _rims[i].SetPositionAndRotation(at, rot * _rimRest[i]);
            }
            for (int i = 0; i < _bars.Length; i++) if (_bars[i] != null) _bars[i].rotation = transform.rotation * steer * _barRest[i];
        }
        Steed _steed;
        float _drawn = 9f, _drawnBank, _again = 1f, _turned;
        readonly Dictionary<Transform, Quaternion> _propWas = new Dictionary<Transform, Quaternion>();
        Quaternion PropAt(Transform p)
        {
            Quaternion q;
            if (!_propWas.TryGetValue(p, out q)) _propWas[p] = q = Quaternion.Inverse(transform.rotation) * p.rotation;
            // Round the way it flies, whatever way the model's own axes point.
            return Quaternion.Inverse(p.parent.rotation) * transform.rotation * Quaternion.AngleAxis(_turned, Spec.Remote ? Vector3.up : Vector3.forward) * q;
        }

        void Sound(float speed)
        {
            if (_engine == null) return;
            var me = G.Player;
            bool on = speed > 0.4f || me != null && me.Car == this || _in[0] != null || Spec.Remote;
            float fast = Mathf.Clamp01(speed / Spec.Fast);
            float vol = !on ? 0f : Kind == RideKind.Board ? (_flipped ? 0f : fast * Spec.Loud) : Spec.Loud * (0.35f + fast * 0.65f);
            if (Spec.Electric) vol = on ? Spec.Loud * (0.05f + fast * 0.95f) : 0f;
            _engine.volume = Mathf.MoveTowards(_engine.volume, vol, Time.deltaTime * 0.8f);
            _engine.pitch = Mathf.Lerp(Spec.PitchLow, Spec.PitchHigh, fast);
            if (_engine.volume > 0.01f && !_engine.isPlaying) _engine.Play();
            else if (_engine.volume <= 0.01f && _engine.isPlaying) _engine.Stop();
        }

        /// <summary>Where a hand holds the steering wheel; -1 left, 1 right.</summary>
        public void Rim(float side, out Vector3 at, out Quaternion rot)
        {
            if (Kind == RideKind.Plane || Kind == RideKind.Board)
            {
                bool stick = Kind == RideKind.Plane && side > 0f;
                at = transform.TransformPoint(stick ? Spec.SteerAt : Spec.Eyes[0] + new Vector3(side * 0.28f, -0.45f, 0.18f));
                rot = transform.rotation * Quaternion.Euler(stick ? -60f : 20f, 0, 0);
                return;
            }
            var spin = Quaternion.AngleAxis(_show * Lock, Spec.SteerAxis);
            at = transform.TransformPoint(Spec.SteerAt + spin * new Vector3(side * RimSize, 0, 0) - new Vector3(0, 0, 0.03f));
            rot = transform.rotation * spin * Quaternion.Euler(-38f, side * -14f, side * 24f);
        }
    }
}
