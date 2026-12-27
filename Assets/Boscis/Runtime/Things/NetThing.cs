using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// Anything the host looks after that everyone should see: bots, monsters, props, ripped-off parts, story items.
    /// On the host (and when you play alone) these are the real things. On everyone else's machine they're puppets
    /// that follow what the host says.
    /// </summary>
    public class NetThing : MonoBehaviour
    {
        /// <summary>Corpse: the body of a monkey, one of the players' or a bot's. A monster's stays the thing it was, only limp.</summary>
        public const byte Runner = 1, Monster = 2, Prop = 3, Item = 4, Part = 5, Corpse = 6;
        [System.Flags] public enum Mood : byte { None = 0, Limp = 1, Armed = 2, Angry = 4, Asleep = 8 }

        /// <summary>Everything in the current world by id.</summary>
        public static readonly Dictionary<int, NetThing> All = new Dictionary<int, NetThing>();
        static int _next = 1000;

        public ushort Id { get; private set; }
        public byte Kind { get; private set; }
        public ushort Variant { get; private set; }
        /// <summary>Host: it's still the same thing, but it has lost something.</summary>
        public void Change(ushort variant) { if (Puppet) return; Variant = variant; Hurry(); }
        /// <summary>Host: everybody should hear about this one right away.</summary>
        public void Hurry() => _nextSend = 0f;
        /// <summary>A dead monkey: a bit for every part it has lost.</summary>
        public byte Missing;
        /// <summary>A monster: which one, whatever it has lost.</summary>
        public MonsterKind Beast => Limbs.KindOf(Variant);
        public bool Limp => (Anim & Mood.Limp) != 0;
        public Mood Anim;
        /// <summary>A bot: the weapon it holds, and whether it sits on a horse.</summary>
        public WeaponId Gun;
        public bool Mounted;
        public float Speed;
        /// <summary>A monkey: what it does with its hands while it isn't going anywhere.</summary>
        public Gesture Act;
        /// <summary>A monkey: how it feels.</summary>
        public Feeling Mind;
        float _swinging;
        /// <summary>Host: it throws a punch.</summary>
        public void Swing() => _swinging = Time.time + 0.45f;
        public bool Swinging => Time.time < _swinging;
        public bool Puppet { get; private set; }
        public MonkeyAvatar Avatar;
        public MonsterVisual Look;
        public Rigidbody Body;
        /// <summary>Who is holding it (an actor's id), or -1.</summary>
        public int HeldBy = -1;
        public bool HeldLeft;
        public Vector3 HeldAt;
        public Quaternion HeldTurn = Quaternion.identity;
        /// <summary>You're holding a puppet: it follows your hand right away instead of waiting for the host.</summary>
        public Grabber Mine;
        public float LastSeen;
        /// <summary>When it came into the world, and whether strings of goo already hang on to it (Taffy).</summary>
        public float Born;
        public bool Tied;
        /// <summary>When something was last torn off it, as far as this machine knows.</summary>
        public float TornAt = -9f;
        /// <summary>Host: seconds until it blows up (bombs), and when it's cleaned up (0 = never).</summary>
        public float Fuse, Expires;
        bool _quiet; // the whole world is going away: no need to tell anyone
        float _nextSend;
        Vector3 _sentPos, _goPos;
        Quaternion _goRot = Quaternion.identity;
        Acting _acting;
        GameObject _gun;
        int _gunId = -1;

        public bool CanGrab => (Kind == Prop && !Rides.Is((SpawnItem)Variant) || Kind == Part) && Body != null || (Kind == Runner || Kind == Corpse) && Limp || (Kind == Monster && Beast == MonsterKind.BunBun);
        /// <summary>A monster takes hold of a monkey that's still on its feet, too.</summary>
        public bool CanTake(bool monster) => CanGrab || monster && Kind == Runner && !Limp;
        public Vector3 Centre => Avatar != null ? Avatar.Body.position - Avatar.Body.up * 0.25f : Kind == Monster ? transform.position + transform.up * (Beast == MonsterKind.Crawler || Beast == MonsterKind.BunBun ? 0.4f : 1f) : transform.position;

        public static NetThing Get(int id)
        {
            NetThing t;
            return All.TryGetValue(id, out t) && t != null ? t : null;
        }

        /// <summary>Register something the host made.</summary>
        public static NetThing Host(GameObject go, byte kind, ushort variant)
        {
            if (++_next > 65000) _next = 1000;
            while (All.ContainsKey(_next)) _next++;
            var t = go.AddComponent<NetThing>();
            t.Init(_next, kind, variant, false);
            return t;
        }

        void Init(int id, byte kind, ushort variant, bool puppet)
        {
            Id = (ushort)id;
            Kind = kind;
            Variant = variant;
            Puppet = puppet;
            LastSeen = Born = Time.time;
            _goPos = transform.position;
            _goRot = transform.rotation;
            All[id] = this;
        }

        void OnDestroy()
        {
            NetThing t;
            if (All.TryGetValue(Id, out t) && t == this) All.Remove(Id);
            if (!Puppet && !_quiet && Game.Instance != null && Game.Instance.Net != null) Game.Instance.Net.ThingGone(Id);
        }

        public static void Clear()
        {
            foreach (var t in new List<NetThing>(All.Values)) if (t != null) { t._quiet = true; t.gameObject.SetActive(false); Destroy(t.gameObject); }
            All.Clear();
        }

        // ---------------------------------------------------------------- host -> everyone

        /// <summary>Moving things go out every time; things that sit still only once a second.</summary>
        public bool Due(float now)
        {
            bool moved = (transform.position - _sentPos).sqrMagnitude > 1e-5f || Kind == Runner || Kind == Monster && !Limp || HeldBy >= 0 || Kind == Prop && (_sentGun != Gun || _sentAct != Act);
            if (!moved && now < _nextSend) return false;
            _sentPos = transform.position;
            _sentGun = Gun; _sentAct = Act;
            _nextSend = now + 1f;
            return true;
        }

        WeaponId _sentGun;
        Gesture _sentAct;

        public ThingState State() => new ThingState
        {
            Id = Id, Kind = Kind, Variant = Variant, Anim = (byte)Anim, Speed = (byte)Mathf.Clamp(Speed * 20f, 0, 255), More = Kind == Corpse ? Missing : (byte)((byte)Act & 31 | Mathf.Min(7, (int)Mind) << 5), Gun = (byte)((int)Gun & 127 | (Mounted ? 128 : 0)),
            Pos = Num.N(transform.position), Rot = Num.N(transform.rotation),
        };

        /// <summary>A client heard about a thing.</summary>
        public static void Hear(ThingState s)
        {
            var t = Get(s.Id);
            if (t != null && t.Puppet && t.Kind == Monster && s.Kind == Monster && t.Variant != s.Variant && Limbs.KindOf(t.Variant) == Limbs.KindOf(s.Variant))
            {
                // The same one, minus a limb. (You may have seen it come off just before the host's next message says so.)
                int lost = Limbs.LostOf(s.Variant);
                if (t.Look == null || (t.Look.Lost & ~lost) == 0 || Time.time > t.TornAt + 1.5f)
                {
                    t.Variant = s.Variant;
                    if (t.Look != null) t.Look.SetLost(lost, t.Beast == MonsterKind.Swarm);
                }
            }
            else if (t != null && (!t.Puppet || t.Kind != s.Kind || t.Variant != s.Variant))
            {
                if (!t.Puppet) return;
                All.Remove(s.Id);
                Destroy(t.gameObject);
                t = null;
            }
            if (t == null)
            {
                t = MakePuppet(s);
                if (t == null) return;
            }
            t.LastSeen = Time.time;
            t._goPos = Num.U(s.Pos);
            t._goRot = Num.U(s.Rot);
            t.Anim = (Mood)s.Anim;
            t.Speed = s.Speed / 20f;
            t.Gun = (WeaponId)(s.Gun & 127);
            t.Mounted = (s.Gun & 128) != 0;
            if (t.Kind != Corpse) { t.Act = (Gesture)(s.More & 31); t.Mind = (Feeling)(s.More >> 5); }
            else if (s.More != t.Missing) { byte was = t.Missing; t.Missing = s.More; Carcass.Show(t.Avatar, was, s.More, true); }
            if ((t.transform.position - t._goPos).sqrMagnitude > 9f) t.transform.SetPositionAndRotation(t._goPos, t._goRot);
        }

        static NetThing MakePuppet(ThingState s)
        {
            GameObject go;
            MonkeyAvatar avatar = null;
            MonsterVisual look = null;
            switch (s.Kind)
            {
                case Runner:
                    go = new GameObject("Bot");
                    avatar = MonkeyAvatar.Create(go.transform, false, Layers.Actor);
                    BotLook.Dress(avatar, s.Variant);
                    avatar.MakeTarget(s.Id);
                    break;
                case Monster:
                    go = new GameObject("Monster");
                    look = MonsterVisual.Create(go.transform, Limbs.KindOf(s.Variant), s.Id);
                    look.Loud = true;
                    look.MakeTarget(s.Id);
                    look.SetLost(Limbs.LostOf(s.Variant));
                    MonsterBot.Steady(go);
                    break;
                case Corpse:
                    go = new GameObject("Body");
                    avatar = MonkeyAvatar.Create(go.transform, false, Layers.Actor);
                    avatar.MakeTarget(s.Id);
                    Carcass.Dress(avatar, s.Variant);
                    break;
                case Prop: go = Props.Build((SpawnItem)s.Variant, Vector3.zero, 0f); break;
                case Item: go = StoryItem.Model((byte)s.Variant); break;
                case Part: go = Props.BuildPart(s.Variant); break;
                default: return null;
            }
            go.transform.SetPositionAndRotation(Num.U(s.Pos), Num.U(s.Rot));
            go.transform.SetParent(GameMap.Loose, true);
            var t = go.AddComponent<NetThing>();
            t.Avatar = avatar;
            t.Look = look;
            t.Body = go.GetComponent<Rigidbody>();
            if (t.Body != null) t.Body.isKinematic = true;
            t.Init(s.Id, s.Kind, s.Variant, true);
            if (avatar != null) Holes.Catch(s.Id);
            return t;
        }

        // ---------------------------------------------------------------- every frame

        void Update()
        {
            if (Puppet)
            {
                if (Mine != null) { Vector3 p; Quaternion q; Mine.HoldPose(this, out p, out q); transform.SetPositionAndRotation(p, q); }
                else
                {
                    float k = 1f - Mathf.Exp(-14f * Time.deltaTime);
                    transform.position = Vector3.Lerp(transform.position, _goPos, k);
                    transform.rotation = Quaternion.Slerp(transform.rotation, _goRot, k);
                }
                if (Time.time - LastSeen > 4f) { Destroy(gameObject); return; }
            }
            else if (Expires > 0f && Time.time > Expires && HeldBy < 0) { Destroy(gameObject); return; }
            if (Look != null && Limp) Look.Flop();
            else if (Look != null)
            {
                Look.SetAwake((Anim & Mood.Asleep) == 0);
                Look.Act = Act;
                Look.Animate(Speed, (Anim & Mood.Angry) != 0);
            }
            if (Avatar != null) Animate();
        }

        /// <summary>Everybody sees it: its gun kicks.</summary>
        public void Kicks(WeaponId w)
        {
            if (_acting != null) _acting.Recoil(w == WeaponId.Shotgun || w == WeaponId.Sniper || w == WeaponId.Revolver || w == WeaponId.Launcher ? 1.5f : w == WeaponId.Minigun || w == WeaponId.Smg || w == WeaponId.Rifle ? 0.6f : w == WeaponId.Taser ? 0.2f : 1f);
        }

        /// <summary>...and it gets hit, by something flying that way.</summary>
        public void Winces(Vector3 way) { if (_acting != null && !Limp) _acting.Flinch(transform, way); }

        void Animate()
        {
            Avatar.Down = Limp;
            if (Avatar.Looks != null)
                Avatar.Looks.Feel(Kind == Corpse || Limp && (Anim & Mood.Angry) == 0 ? Feeling.Dead : Limp ? Feeling.Scared : Act == Gesture.Sleep ? Feeling.Asleep
                    : Act == Gesture.Beg ? Feeling.Sad : Act == Gesture.Scared ? Feeling.Scared : Mind != Feeling.Calm ? Mind : (Anim & (Mood.Angry | Mood.Armed)) != 0 ? Feeling.Angry
                    : Act == Gesture.Dance || Act == Gesture.Wave || Act == Gesture.Cheer || Act == Gesture.Clap || Act == Gesture.Juggle || Act == Gesture.Laugh ? Feeling.Happy
                    : Act == Gesture.Trip ? Feeling.Pain : Act == Gesture.Pushup ? Feeling.Angry : Feeling.Calm);
            if (Limp) { if (_habits != null) _habits.Drop(); if (_steed != null) { Mounted = false; Saddle(); } Floppy(); return; }
            // Far away nobody sees the difference between every picture and one in three.
            if (Avatar.Far && (Time.frameCount + Id) % 3 != 0) return;
            _swings = false;
            bool armed = (Anim & Mood.Armed) != 0 && Avatar.Has(BodyPart.RightHand);
            ShowGun(armed ? (int)Gun : 0);
            if (Mounted || _steed != null) Saddle();
            if (_acting == null) _acting = new Acting(Id);
            if (Avatar.Shoes == Footwear.Skis) { OnSkis(); return; }
            if (_steed != null) { _acting.Animate(Avatar, _steed.Seat, 0f, false, armed, Act == Gesture.None || Act == Gesture.Punch ? Gesture.Ride : Act); return; }
            _acting.Animate(Avatar, transform, Speed, (Anim & Mood.Angry) != 0, armed, Act == Gesture.None && armed && Gun == WeaponId.Bow && Speed < 0.5f ? Gesture.Draw : Act);
            if (Kind != Runner) return;
            if (_habits == null) _habits = new Habits(Avatar, transform);
            // In a round they keep their mouths shut, except to show off: you'd hear where everybody is.
            bool playing = Game.Instance.Playing.HasValue && Game.Instance.Playing != GameMode.Sandbox;
            _habits.Tick(Speed > 0.4f ? Gesture.None : Act, armed || playing && Act != Gesture.Cheer && Act != Gesture.Wave || Act == Gesture.Scared);
        }

        /// <summary>Knees bent (well), both skis on the snow, leaning into the turn.</summary>
        void OnSkis()
        {
            var t = transform;
            float yaw = t.eulerAngles.y, dt = Mathf.Max(1e-4f, Time.deltaTime);
            _lean = Mathf.Lerp(_lean, Mathf.Clamp(Mathf.DeltaAngle(_leanYaw, yaw) / dt * 0.25f, -22f, 22f), 1f - Mathf.Exp(-5f * dt));
            _leanYaw = yaw;
            bool up = Act == Gesture.Cheer;
            var q = t.rotation * Quaternion.Euler(0, 0, -_lean);
            Vector3 head = t.position + q * new Vector3(0, up ? 0.62f : 0.54f, 0.08f);
            float lift = up ? 0.75f + 0.12f * Mathf.Sin(Time.time * 8f + Id) : 0.06f;
            Vector3 l = t.TransformPoint(new Vector3(-0.17f, lift, up ? 0.1f : 0.2f)), r = t.TransformPoint(new Vector3(0.17f, lift, up ? 0.1f : 0.2f));
            Quaternion hands = up ? t.rotation * Quaternion.Euler(-50f, 0, 0) : t.rotation;
            Avatar.Pose(head, q * Quaternion.Euler(up ? -10f : 12f, 0, 0), l, hands, r, hands, Curl.Fist, Curl.Fist);
        }
        float _lean, _leanYaw;

        Habits _habits;
        Vector3 _swingL, _swingR, _speedL, _speedR;
        bool _swings;

        /// <summary>A limp monkey: the whole thing is one floppy body. The arms hang from it and swing, and lie on the floor when there is one.</summary>
        void Floppy()
        {
            ShowGun(0);
            var t = transform;
            Vector3 head = t.TransformPoint(new Vector3(0, 0.62f, 0));
            Vector3 sl = head + t.rotation * MonkeyAvatar.ShoulderLeft, sr = head + t.rotation * MonkeyAvatar.ShoulderRight;
            if (!_swings) { _swings = true; _swingL = Avatar.LeftHand.position; _swingR = Avatar.RightHand.position; _speedL = _speedR = Vector3.zero; }
            // Alive, and in somebody's fist: both arms go round like mad.
            if ((Anim & Mood.Angry) != 0) { Flail(ref _swingL, ref _speedL, sl, -1f); Flail(ref _swingR, ref _speedR, sr, 1f); }
            else { Swing(ref _swingL, ref _speedL, sl, -t.right); Swing(ref _swingR, ref _speedR, sr, t.right); }
            if (Time.time - _tugLAt < 0.12f) { _swingL = sl + Vector3.ClampMagnitude(_tugL - sl, 1.1f); _speedL = Vector3.zero; }
            if (Time.time - _tugRAt < 0.12f) { _swingR = sr + Vector3.ClampMagnitude(_tugR - sr, 1.1f); _speedR = Vector3.zero; }
            Avatar.PoseLimp(head, t.rotation, _swingL, _swingR);
        }

        Vector3 _tugL, _tugR;
        float _tugLAt = -9f, _tugRAt = -9f;
        /// <summary>Somebody's pulling on this arm: it stretches along with their hand.</summary>
        public void Tug(bool left, Vector3 hand) { if (left) { _tugL = hand; _tugLAt = Time.time; } else { _tugR = hand; _tugRAt = Time.time; } }

        /// <summary>Windmills: round and round, faster than you can look, and not quite the same on both sides.</summary>
        void Flail(ref Vector3 hand, ref Vector3 speed, Vector3 shoulder, float side)
        {
            float t = Time.time * (17f + side * 2.3f) + Id * 0.7f, wild = Mathf.Sin(Time.time * 5.1f + Id + side) * 0.35f;
            Vector3 to = shoulder + transform.rotation * (new Vector3(side * (0.22f + wild * 0.2f), Mathf.Sin(t), Mathf.Cos(t)).normalized * (0.5f + 0.06f * Mathf.Sin(t * 0.37f)));
            float dt = Mathf.Max(1e-4f, Time.deltaTime);
            speed = Vector3.ClampMagnitude((to - hand) / dt, 9f);
            hand = Vector3.Lerp(hand, to, 1f - Mathf.Exp(-40f * dt));
        }

        /// <summary>One hand on a dead arm: gravity, the length of the arm, and whatever it lies on.</summary>
        static void Swing(ref Vector3 hand, ref Vector3 speed, Vector3 shoulder, Vector3 side)
        {
            const float arm = 0.6f;
            float dt = Mathf.Min(0.033f, Time.deltaTime);
            if (dt <= 0f) return;
            speed = (speed + Physics.gravity * dt) * Mathf.Exp(-2.2f * dt);
            Vector3 next = hand + speed * dt + side * 0.15f * dt, way = next - shoulder;
            if (way.sqrMagnitude > arm * arm) next = shoulder + way.normalized * arm;
            RaycastHit hit;
            way = next - shoulder;
            if (Physics.Raycast(shoulder, way, out hit, way.magnitude + 0.05f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) next = hit.point + hit.normal * 0.045f;
            speed = Vector3.ClampMagnitude((next - hand) / dt, 8f);
            hand = next;
        }

        void ShowGun(int id)
        {
            if (id == _gunId) return;
            _gunId = id;
            if (_gun != null) Destroy(_gun);
            _gun = null;
            var w = Weapons.Get((WeaponId)id);
            if (w == null || Avatar == null) return;
            _gun = Make.Model(w.Model, Avatar.RightHand);
            if (_gun != null && w.Id == WeaponId.Bow) BowString.On(_gun.transform);
            if (_gun != null && w.Show) Ultras.Dress(_gun, w.Id); // a flag has cloth and a flare burns, also in somebody else's hand
            if (_gun == null) return;
            _gun.transform.localRotation = (ToolBelt.Stick(w) ? Fist.Stick(Quaternion.identity, false) : Fist.Gun(Quaternion.identity, false)) * _gun.transform.localRotation;
            _gun.transform.localPosition += Fist.Palm;
            Layers.SetRecursive(_gun, Layers.Actor);
        }

        public Mood WithWeapon(WeaponId w) { Gun = w; return Mood.Armed; }

        Steed _steed;
        public Steed Horse => _steed;
        /// <summary>The horse under it. Fallen off (or dead)? It runs away.</summary>
        void Saddle()
        {
            if (!Mounted) { if (_steed != null) _steed.Bolt(); _steed = null; return; }
            if (_steed == null) { _steed = Steed.Under(transform, Id); _steed.Hit(Id); }
            _steed.Go(Speed);
        }

        // ---------------------------------------------------------------- held things (host)

        void FixedUpdate()
        {
            if (Puppet || HeldBy < 0 || Body == null) return;
            var a = Game.Instance.FindActor(HeldBy);
            if (a == null || !a.Alive || Kind == Runner && Time.time < a.StunAt - 2.5f) { LetGo(Vector3.zero); return; }
            Quaternion hand = HeldLeft ? a.LeftRot : a.RightRot;
            Vector3 to = (HeldLeft ? a.LeftHand : a.RightHand) + hand * HeldAt;
            // Just picked up (or your hand jumped): it's there, instead of ramming everything on the way.
            if ((to - Body.position).sqrMagnitude > 0.09f) { Body.position = to; Body.rotation = hand * HeldTurn; return; }
            Body.MovePosition(to);
            Body.MoveRotation(hand * HeldTurn);
        }

        public void PickUp(int by, bool left, Vector3 handPos, Quaternion handRot)
        {
            if (Body == null) return;
            HeldBy = by;
            HeldLeft = left;
            Vector3 at;
            Quaternion turn;
            Grabber.Offset(this, handPos, handRot, left, out at, out turn);
            HeldAt = at;
            HeldTurn = turn;
            Body.isKinematic = true;
            Body.excludeLayers = 1 << Layers.Actor | 1 << Layers.Player; // a leg you're pulling doesn't drag its body along, or push you
            foreach (var j in GetComponents<Joint>()) if (j.connectedBody == null) Destroy(j); // tears it off the world, not off its friends
        }

        public void LetGo(Vector3 velocity)
        {
            HeldBy = -1;
            if (Body == null) return;
            Body.isKinematic = false;
            Body.excludeLayers = 0;
            Body.linearVelocity = Vector3.ClampMagnitude(velocity, 25f);
            _thrown = Time.time;
        }

        float _thrown = -9f, _smacked = -9f;
        /// <summary>Host: somebody was thrown at a wall.</summary>
        void OnCollisionEnter(Collision hit)
        {
            if (Puppet || HeldBy >= 0 || Kind != Runner && Kind != Corpse || !Limp || Time.time - _smacked < 0.4f || hit.contactCount == 0) return;
            float speed = hit.relativeVelocity.magnitude;
            if (speed < 6.5f || hit.gameObject.layer != Layers.World) return;
            _smacked = Time.time;
            var c = hit.GetContact(0);
            Game.Instance.Mode.Splat(this, c.point, c.normal, speed, Time.time - _thrown < 5f);
        }
    }

    /// <summary>Things that only exist on your own machine (ore chunks).</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Grabbable : MonoBehaviour
    {
        public Rigidbody Body { get; private set; }
        public Grabber HeldBy { get; set; }
        public float despawnAfter = 120f;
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
            Physical(go, mass);
            var g = go.GetComponent<Grabbable>();
            return g != null ? g : go.AddComponent<Grabbable>();
        }

        public static Rigidbody Physical(GameObject go, float mass)
        {
            var body = go.GetComponent<Rigidbody>();
            if (body == null) body = go.AddComponent<Rigidbody>();
            body.mass = mass;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            // Two things in the same spot (a limb that was part of the other a moment ago) slide apart instead of flying off.
            body.maxDepenetrationVelocity = 1.5f;
            return body;
        }
    }

    /// <summary>
    /// One hand's grabbing. VR: squeeze grip near something. PC: right-click (or F) on what you aim at.
    /// Everything loose gets picked up and thrown when you let go.
    /// Monkeys come apart: take hold of a nose, hand, arm or head and pull until it tears off. Take hold of their belly with one
    /// hand and any other bit with the other and pull them in two. PC: small parts come off at once, big ones while you hold F.
    /// </summary>
    public class Grabber : MonoBehaviour
    {
        public XRNode Node { get; private set; }
        public bool Left => Node == XRNode.LeftHand;
        public Grabbable Held { get; private set; }
        public NetThing HeldThing { get; private set; }
        public bool Holding => Held != null || HeldThing != null;
        public Vector3 Velocity { get; private set; }
        /// <summary>When this hand last let go of something: that click isn't also a punch.</summary>
        public float LastDrop { get; private set; } = -9f;

        PlayerRig _rig;
        bool _wasGripping;
        Vector3 _lastPos, _at;
        Quaternion _turn = Quaternion.identity;
        float _expect;                  // something the host is about to put in this hand...
        byte _expectKind;               // ...is one of these
        float _stowUntil;
        Tug _tug;
        float _heldAt;
        readonly Queue<Vector3> _vels = new Queue<Vector3>();
        static readonly Collider[] Hits = new Collider[32];
        bool _pinched, _pinching;

        /// <summary>Between your finger and thumb: somebody's finger?</summary>
        bool Pinch()
        {
            Vector3 at = (_rig.Fingertip(Left, 0) + _rig.Fingertip(Left, 2)) * 0.5f;
            int n = Physics.OverlapSphereNonAlloc(at, 0.1f, Hits, Layers.AllButPlayer, QueryTriggerInteraction.Collide), me = Game.Instance.MyId;
            for (int i = 0; i < n; i++)
            {
                var r = Hits[i].GetComponent<RipSpot>();
                if (r == null || r.TargetId == me || r.Part != BodyPart.LeftHand && r.Part != BodyPart.RightHand) continue;
                var av = Game.Instance.AvatarOf(r.TargetId);
                var f = av != null ? av.FingerAt(r.Part == BodyPart.LeftHand, at, 0.085f) : null;
                if (!f.HasValue) continue;
                Tie(r.TargetId, f, r.transform, at);
                return true;
            }
            if (!Save.Data.SelfRip) return false;
            var own = _rig.Avatar.FingerAt(!Left, at, 0.05f);
            if (own.HasValue) Tie(me, own, Other.transform, at);
            return own.HasValue;
        }

        bool _stuck, _fist;
        float _stabAt = -9f;

        /// <summary>The Bacteria's fingers are skewers: push them into somebody and they're on them.</summary>
        bool Stab()
        {
            if (Time.time < _stabAt + 0.7f || Vector3.Dot(Velocity - _rig.Body.linearVelocity, transform.forward) < 1.5f) return false;
            Vector3 palm = transform.position, tip = (_rig.Fingertip(Left, 0) + _rig.Fingertip(Left, 1)) * 0.5f;
            int n = Physics.OverlapCapsuleNonAlloc(palm, tip, 0.12f, Hits, Layers.AllButPlayer, QueryTriggerInteraction.Collide), people = 0, me = Game.Instance.MyId;
            // Only people: whatever else is in the way, isn't what you were after.
            for (int i = 0; i < n; i++)
            {
                var thing = Hits[i].GetComponentInParent<NetThing>();
                var h = Hits[i].GetComponent<Hitbox>();
                if (thing != null ? thing.Kind == NetThing.Runner && !thing.Limp && thing.HeldBy < 0 : h != null && h.TargetId != me && h.TargetId < 1000 && Game.Instance.AvatarOf(h.TargetId) != null) Hits[people++] = Hits[i];
            }
            if (people == 0) return false;
            _stabAt = Time.time;
            Grab(people, Vector3.Lerp(palm, tip, 0.6f));
            return Holding || _tug != null;
        }

        /// <summary>Holding on to somebody, pulling.</summary>
        sealed class Tug
        {
            public int Id;              // whose
            public BodyPart? Part;      // null: just their fur
            public Transform On;
            public Vector3 Off;         // where the hand was, seen from the part
            public MonsterVisual Beast; // a monster's limb: it comes along with your hand
            public Vector3 Spot;        // ...and where that was
            public float Time;          // PC: how long you've been at it
            public bool Hinted;
            public bool Holds;          // a player, and this hand has all of them (monsters)
        }

        /// <summary>Lets go of whoever this hand was holding on to.</summary>
        void Untie()
        {
            var t = _tug;
            _tug = null;
            if (t != null && t.Holds) Game.Instance.Do(new NetAct { Kind = ActKind.Release, A = t.Id, P = Num.N(Velocity * 1.35f) });
        }

        /// <summary>A monster has this player in its fist: they hang where that hand is.</summary>
        public bool Grips(int id) => _tug != null && _tug.Holds && _tug.Id == id;
        /// <summary>From the fist round somebody's chest up to their eyes.</summary>
        public static readonly Vector3 ChestToEyes = Vector3.up * 0.3f;

        Grabber Other => Left ? _rig.RightGrab : _rig.LeftGrab;
        /// <summary>The host is about to give us one of these (something you ripped off, or out of a slot).</summary>
        /// <summary>How far it is to the nearest bit of it, squared: the pivot of a long arm is up at its shoulder.</summary>
        float Away(NetThing t)
        {
            float far = (t.transform.position - transform.position).sqrMagnitude;
            foreach (var c in t.GetComponentsInChildren<Collider>()) far = Mathf.Min(far, c.bounds.SqrDistance(transform.position));
            return far;
        }

        public void Expect(byte kind) { _expect = 1.2f; _expectKind = kind; }

        public void Init(XRNode node, PlayerRig rig) { Node = node; _rig = rig; _lastPos = transform.position; }

        public void Tick()
        {
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            _vels.Enqueue((transform.position - _lastPos) / dt);
            if (_vels.Count > 6) _vels.Dequeue();
            Vector3 sum = Vector3.zero;
            foreach (var v in _vels) sum += v;
            Velocity = sum / _vels.Count;
            _lastPos = transform.position;
            _expect -= dt;
            if (HeldThing == null && !ReferenceEquals(HeldThing, null)) HeldThing = null;

            // A part you just ripped off arrives in your hand from the host.
            if (_expect > 0f && !Holding)
                foreach (var t in NetThing.All.Values)
                    if (t != null && t.Kind == _expectKind && (t.HeldBy < 0 || t.Kind == NetThing.Runner && t.HeldBy == Game.Instance.MyId) && t.CanGrab && Away(t) < 0.8f && t.Mine == null) { Hold(t); _expect = 0f; break; }

            // No hand, no holding.
            bool handless = _rig.Shod || !_rig.Avatar.Has(Left ? BodyPart.LeftHand : BodyPart.RightHand);
            if (Holding && handless) Drop();
            if (handless || _rig.Dead) Untie();
            // The host didn't let you have it.
            if (HeldThing != null && HeldThing.Kind == NetThing.Runner && !HeldThing.Limp && Time.time > _heldAt + 0.8f) Drop();

            if (!_rig.Dead)
            {
                if (!_rig.InVR && !Left && Controls.RipSelf) RipSelf();
                if (_rig.InVR)
                {
                    // The trigger is your first finger: with that one and your thumb you pinch, and what you pinch is a single finger of somebody.
                    float squeeze = XRInputs.Trigger(Node);
                    if (squeeze > 0.6f && !_pinched && !_wasGripping && !Holding && _tug == null && !handless && !_rig.Tools.HandBusy(Node) && !_rig.Tools.MenuOpen && !_rig.Frozen) _pinching = Pinch();
                    _pinched = squeeze > 0.6f || _pinched && squeeze > 0.35f;
                    _pinching &= _pinched;
                    if (_pinching) _wasGripping = true;
                    bool fist = XRInputs.Grip(Node) > 0.6f;
                    if (!_stuck && !fist && !_pinching && !Holding && _tug == null && _rig.AsMonster == MonsterKind.Bacteria && _rig.Hunting && !_rig.Frozen && !handless && !_rig.Tools.HandBusy(Node) && !_rig.Tools.MenuOpen) _stuck = Stab();
                    if (_stuck) _wasGripping = true;
                    // They stay on until you close your hand and open it again.
                    if (_stuck && (_fist && !fist || !Holding && _tug == null && Time.time > _stabAt + 1f)) _stuck = false;
                    _fist = fist;
                    bool gripping = fist || _pinching || _stuck;
                    if (gripping && !_wasGripping && !handless && !_rig.Tools.GripPressed(Left)) TryGrabNear();
                    if (!gripping && _wasGripping)
                    {
                        _expect = 0f;
                        Untie();
                        if (_rig.Tools.GripReleased(Left, this)) _stowUntil = Time.time + 1f;
                    }
                    if (!gripping && Holding && Time.time > _stowUntil) Drop();
                    if (gripping && _tug != null) Pull();
                    _wasGripping = gripping;
                }
                else if (!Left && !_rig.Tools.MenuOpen && !_rig.Driving)
                {
                    if (Controls.Grab)
                    {
                        if (Holding) Drop(); else if (!handless) TryGrabAimed();
                    }
                    else if (Holding && Controls.Use) Drop();
                    if (_tug != null) PullAimed();
                }
            }

            Carry(HeldThing != null ? HeldThing.gameObject : Held != null ? Held.gameObject : null);
            if (Held != null)
            {
                Held.Body.MovePosition(transform.position + transform.rotation * _at);
                Held.Body.MoveRotation(transform.rotation * _turn);
            }
        }

        GameObject _carried;
        readonly List<GameObject> _solid = new List<GameObject>();
        float _solidAgain;

        /// <summary>What you hold isn't solid to yourself: it would push you around, and your hands would climb on it.
        /// Shortly after you let go it's part of the world again.</summary>
        void Carry(GameObject now)
        {
            if (now == _carried)
            {
                if (now == null && _solid.Count > 0 && Time.time > _solidAgain) Solid();
                return;
            }
            Solid();
            if (now == null)
            {
                // Just let go: it's still in your hand, so give it a moment.
                if (_carried != null) Ghost(_carried);
                _solidAgain = Time.time + 0.3f;
            }
            else Ghost(now);
            _carried = now;
        }

        void Ghost(GameObject go)
        {
            foreach (var c in go.GetComponentsInChildren<Collider>())
                if (c.gameObject.layer == Layers.World) { c.gameObject.layer = Layers.Actor; _solid.Add(c.gameObject); }
        }

        void Solid()
        {
            var other = _rig == null ? null : Left ? _rig.RightGrab : _rig.LeftGrab;
            foreach (var g in _solid)
            {
                if (g == null) continue;
                // Passed to the other hand: that one makes it solid again.
                if (other != null && other._carried != null && g.transform.IsChildOf(other._carried.transform)) other._solid.Add(g);
                else g.layer = Layers.World;
            }
            _solid.Clear();
        }

        void OnDisable() => Solid();

        /// <summary>PC and phone: left hand, left arm, right hand, right arm, then the nose.</summary>
        void RipSelf()
        {
            if (!Save.Data.SelfRip) { Game.Instance.ShowHud("Want to rip your own arms off?\nSwitch it on in the settings on your wrist", 3f); return; }
            var me = _rig.Avatar;
            foreach (var part in new[] { BodyPart.LeftHand, BodyPart.LeftArm, BodyPart.RightHand, BodyPart.RightArm, BodyPart.Nose })
            {
                if (!me.Has(part)) continue;
                bool left = part == BodyPart.LeftHand || part == BodyPart.LeftArm;
                Rip(Game.Instance.MyId, part, left ? _rig.LeftHandVisual.position : _rig.HeadPosition + _rig.Camera.transform.forward * 0.4f);
                return;
            }
            Game.Instance.ShowHud("Nothing left to rip off. It'll grow back.", 2f);
        }

        void Rip(int id, BodyPart part, Vector3 at)
        {
            Game.Instance.Do(new NetAct { Kind = ActKind.Rip, A = id, B = (int)part, F = Left ? 1 : 0, P = Num.N(at) });
            bool mine = id == Game.Instance.MyId && (part == (Left ? BodyPart.LeftArm : BodyPart.RightArm) || part == (Left ? BodyPart.LeftHand : BodyPart.RightHand) || FingerPart.Is(part) && FingerPart.LeftOf(part) == Left);
            if (!mine && !Holding && !_rig.Tools.HandBusy(Node)) Expect(NetThing.Part);
            XRInputs.Buzz(Node, 1f, 0.25f);
        }

        /// <summary>How far you have to pull before it gives.</summary>
        static float Need(BodyPart p)
        {
            if (LimbPart.Is(p)) { var l = LimbPart.LimbOf(p); return l == Limb.Body ? 0.26f : l == Limb.Head ? 0.24f : 0.2f; }
            if (FingerPart.Is(p)) return 0.11f;
            switch (p)
            {
                case BodyPart.Nose: return 0.13f;
                case BodyPart.LeftHand:
                case BodyPart.RightHand: return 0.18f;
                case BodyPart.Head: return 0.28f;
                case BodyPart.Half: return 0.3f;
                default: return 0.22f;
            }
        }

        bool PullsOn(int id) => _tug != null && _tug.Id == id || HeldThing != null && HeldThing.Id == id;

        /// <summary>VR: you've got hold of a bit of somebody. The further you pull, the more it buzzes; then it tears.</summary>
        void Pull()
        {
            var t = _tug;
            if (t.On == null || !t.On.gameObject.activeInHierarchy) { Untie(); return; }
            if (t.Part == null) return;
            Vector3 hand = transform.position;
            var floppy = NetThing.Get(t.Id);
            if (floppy != null && floppy.Limp && IsArm(t.Part.Value)) floppy.Tug(t.Part == BodyPart.LeftArm || t.Part == BodyPart.LeftHand, hand);
            var stuck = t.Beast == null && (floppy == null || !floppy.Limp || !IsArm(t.Part.Value)) ? Game.Instance.AvatarOf(t.Id) : null;
            Vector3 from = t.On.TransformPoint(t.Off);
            if (stuck != null) from = stuck.Slack(from);
            float pulled = t.Beast != null ? t.Beast.Pull(LimbPart.LimbOf(t.Part.Value), t.Off, hand) : (hand - from).magnitude, need = Need(t.Part.Value);
            // It gives a little first: the part comes along with your hand and gets longer and thinner.
            var mate = Other;
            if (stuck != null) stuck.Strain(t.Part == BodyPart.Half && mate.PullsOn(t.Id) ? Way(t.Id, hand, mate.transform.position) : t.Part.Value, hand - from, pulled / need);
            // Tearing somebody in two: the other hand only has to hold on.
            if (t.Part != BodyPart.Half && mate._tug != null && mate._tug.Id == t.Id && mate._tug.Part == BodyPart.Half) return;
            if (pulled > 0.03f) XRInputs.Buzz(Node, Mathf.Clamp01(pulled / need) * 0.6f, 0.03f);
            if (pulled < need) return;
            if (t.Part == BodyPart.Half && !mate.PullsOn(t.Id))
            {
                if (!t.Hinted) Game.Instance.ShowHud("Hold on to them with your other hand too,\nthen pull them in two", 2f);
                t.Hinted = true;
                if (pulled > 0.7f) _tug = null;
                return;
            }
            _tug = null;
            var part = t.Part.Value;
            if (part == BodyPart.Half) part = Way(t.Id, hand, mate.transform.position);
            Rip(t.Id, part, hand);
        }

        /// <summary>In two: from the skull down, unless you're pulling their head one way and their bottom the other.</summary>
        static BodyPart Way(int id, Vector3 a, Vector3 b)
        {
            var av = Game.Instance.AvatarOf(id);
            if (av == null || av.Body == null || !av.Has(BodyPart.Side)) return BodyPart.Half;
            return Mathf.Abs(Vector3.Dot((a - b).normalized, av.Body.up)) > 0.86f ? BodyPart.Half : BodyPart.Side;
        }

        static bool IsArm(BodyPart p) => p == BodyPart.LeftArm || p == BodyPart.RightArm || p == BodyPart.LeftHand || p == BodyPart.RightHand;

        /// <summary>PC and phone: big parts come off after half a second of holding the button.</summary>
        void PullAimed()
        {
            var t = _tug;
            if (!Controls.GrabHeld || t.On == null || !t.On.gameObject.activeInHierarchy || (t.Spot - _rig.HeadPosition).sqrMagnitude > 16f) { _tug = null; return; }
            t.Time += Time.deltaTime;
            _rig.Struggle();
            Vector3 spot = t.On.position;
            if (t.Beast != null)
            {
                spot = t.Beast.Model != null ? t.Beast.Model.TransformPoint(t.Off) : t.Spot;
                t.Beast.Pull(LimbPart.LimbOf(t.Part.Value), t.Off, spot + (_rig.HeadPosition + Vector3.down * 0.3f - spot).normalized * (0.1f + t.Time * 0.4f));
            }
            if (t.Time < 0.55f) return;
            _tug = null;
            Rip(t.Id, t.Part.Value, spot);
        }

        void TryGrabNear()
        {
            Vector3 palm = transform.position;
            // On the steering wheel you're steering, not grabbing.
            if (_rig.Driving && _rig.OnWheel(Left)) return;
            int n = Physics.OverlapSphereNonAlloc(palm, 0.13f * _rig.HandSize, Hits, Layers.AllButPlayer, QueryTriggerInteraction.Collide);
            bool any = false;
            for (int i = 0; i < n && !any; i++) any = Hits[i].gameObject.layer != Layers.World || Hits[i].GetComponentInParent<Rigidbody>() != null;
            // Getting into something doesn't have to be a matter of centimetres.
            var car = any || _rig.Driving ? null : CarNear(palm);
            if (car != null) { if (!_rig.JustOut) car.Ask(palm); return; }
            Grab(n, palm);
        }

        static readonly Collider[] Wide = new Collider[24];
        /// <summary>Something to ride within reach of this hand.</summary>
        public static Car CarNear(Vector3 palm)
        {
            int n = Physics.OverlapSphereNonAlloc(palm, 0.42f, Wide, Layers.AllButPlayer, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) { var c = Wide[i].GetComponentInParent<Car>(); if (c != null && !c.Spec.Remote) return c; }
            return null;
        }

        void TryGrabAimed()
        {
            RaycastHit hit;
            if (!Aimed(out hit)) return;
            var car = hit.collider.GetComponentInParent<Car>();
            if (car != null) { if (!_rig.JustOut) car.Ask(hit.point); return; }
            int n = Physics.OverlapSphereNonAlloc(hit.point, 0.2f, Hits, Layers.AllButPlayer, QueryTriggerInteraction.Collide);
            // With the pickaxe out you can still pick up what you mined.
            var ore = hit.collider.GetComponentInParent<OreChunk>();
            if (ore != null && OreSack.Mine != null && OreSack.Mine.Put(ore)) { _rig.Punch(); return; }
            // Hands full of gun: put it away first, but only for something you can really take.
            if (_rig.Tools.Current != ToolKind.Hands)
            {
                bool any = false;
                for (int i = 0; i < n && !any; i++) any = Hits[i].GetComponent<RipSpot>() != null || Hits[i].GetComponentInParent<Grabbable>() != null || Hits[i].GetComponentInParent<NetThing>() != null && Hits[i].GetComponentInParent<NetThing>().CanGrab;
                if (!any || _rig.Using(Ability.BananaGun)) return;
                _rig.Tools.Holster();
            }
            _rig.Punch();
            Grab(n, hit.point);
        }

        bool Aimed(out RaycastHit hit)
        {
            var ray = _rig.AimRay;
            float left = 3.2f;
            for (int i = 0; i < 3; i++)
            {
                if (!Physics.Raycast(ray, out hit, left, Layers.AllButPlayer, QueryTriggerInteraction.Collide)) return false;
                if (ToolBelt.TargetOf(hit.collider) != Game.Instance.MyId) return true;
                left -= hit.distance;
                ray.origin = hit.point + ray.direction * 0.03f;
            }
            hit = default(RaycastHit);
            return false;
        }

        static bool Lifts => !Game.Instance.Playing.HasValue || Game.Instance.Playing == GameMode.Sandbox || Game.Instance.Playing == GameMode.Siege; // the hostage

        float _hintAt;
        string _hint = "";
        /// <summary>PC and phone: what the grab button would do right now.</summary>
        public string Hint()
        {
            if (Time.time < _hintAt) return _hint;
            _hintAt = Time.time + 0.12f;
            _hint = "";
            if (_rig.Dead || _rig.Driving || _rig.Tools.MenuOpen || Holding || _tug != null) return _hint;
            RaycastHit hit;
            if (!Aimed(out hit)) return _hint;
            string key = "F: ";
            if (hit.collider.GetComponentInParent<Car>() != null) return _hint = key + "get on";
            if (hit.collider.GetComponentInParent<PickRack>() != null) return _hint = key + (hit.collider.GetComponentInParent<PickRack>().transform.InverseTransformPoint(hit.point).y > 1.12f ? "take a flashlight" : "take the pickaxe");
            if (hit.collider.GetComponentInParent<RouletteTable>() != null) return _hint = key + "pick up the gun";
            if (OreSack.Mine != null && hit.collider.GetComponentInParent<OreChunk>() != null) return _hint = key + "in the bag";
            if (_rig.Tools.Current != ToolKind.Hands) return _hint;
            if (hit.collider.GetComponentInParent<Grabbable>() != null) return _hint = key + "pick up";
            var thing = hit.collider.GetComponentInParent<NetThing>();
            if (thing != null && thing.CanGrab) return _hint = key + "pick up";
            RipSpot rip = null;
            float best = float.MaxValue;
            int n = Physics.OverlapSphereNonAlloc(hit.point, 0.2f, Hits, Layers.AllButPlayer, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                var r = Hits[i].GetComponent<RipSpot>();
                float d = r != null ? Away(Hits[i], hit.point) : 0f;
                if (r != null && r.TargetId != Game.Instance.MyId && d < best) { best = d; rip = r; }
            }
            if (rip == null) return _hint;
            string hold = "Hold F: rip ";
            if (LimbPart.Is(rip.Part))
            {
                var beast = NetThing.Get(rip.TargetId);
                var l = LimbPart.LimbOf(rip.Part);
                bool bug = beast != null && beast.Beast == MonsterKind.Swarm;
                return _hint = hold + (bug ? "one out of the air" : l == Limb.Body ? "its belly open" : l == Limb.Head ? "its head off" : l == Limb.ArmL || l == Limb.ArmR ? "its arm off" : "its leg off");
            }
            switch (rip.Part)
            {
                case BodyPart.Nose: return _hint = key + "rip nose off";
                case BodyPart.Head: return _hint = hold + "head off";
                case BodyPart.Half: return _hint = hold + "in two";
                case BodyPart.LeftHand:
                case BodyPart.RightHand: return _hint = key + "rip hand off";
                default: return _hint = key + "rip arm off";
            }
        }

        /// <summary>How well a spot fits where you point: what you're touching wins, then the closest middle.</summary>
        static float Away(Collider c, Vector3 at) => (c.ClosestPoint(at) - at).sqrMagnitude * 20f + (c.bounds.center - at).sqrMagnitude;

        void Grab(int n, Vector3 at)
        {
            int me = Game.Instance.MyId;
            // With your own hands you can lift a bot off its feet as well, where nobody's fighting for real.
            bool hunts = _rig.InVR && _rig.Hunting, lifts = _rig.InVR && !hunts && Lifts, beasts = Game.Instance.Mode != null ? Game.Instance.Mode.Breakable : Game.Instance.Playing == GameMode.Sandbox;
            RipSpot rip = null;
            NetThing thing = null;
            Grabbable local = null;
            Hitbox fur = null;
            Car car = null;
            PickRack rack = null;
            float bestRip = float.MaxValue, best = float.MaxValue, thingAway = float.MaxValue;
            var other = Other;
            for (int i = 0; i < n; i++)
            {
                float d = (Hits[i].bounds.center - at).sqrMagnitude;
                var r = Hits[i].GetComponent<RipSpot>();
                if (r != null && r.TargetId != me && (beasts || !LimbPart.Is(r.Part)) && Away(Hits[i], at) < bestRip) { rip = r; bestRip = Away(Hits[i], at); }
                var h = Hits[i].GetComponent<Hitbox>();
                if (h != null && h.TargetId != me && Game.Instance.AvatarOf(h.TargetId) != null) fur = h;
                var t = Hits[i].GetComponentInParent<NetThing>();
                if (t != null && t.CanTake(hunts) && t.Mine == null && t != other.HeldThing && d < best) { thing = t; local = null; best = d; thingAway = Away(Hits[i], at); }
                var g = Hits[i].GetComponentInParent<Grabbable>();
                if (g != null && g.HeldBy == null && d < best) { local = g; thing = null; best = d; }
                if (car == null) car = Hits[i].GetComponentInParent<Car>();
                if (rack == null) rack = Hits[i].GetComponentInParent<PickRack>();
                var table = Hits[i].GetComponentInParent<RouletteTable>();
                if (table != null && table.Take(Left)) return;
            }
            // A floppy monkey: the first hand picks it up, and what the other hand takes hold of then can be torn off.
            bool body = thing != null && (thing.Kind == NetThing.Runner || thing.Kind == NetThing.Corpse);
            // Your other hand has somebody, and this one is on them: that's what you want to pull on, not the arm of theirs that lies around.
            if (thing != null && !body && rip != null && bestRip <= thingAway && other.PullsOn(rip.TargetId)) thing = null;
            if (thing != null && !(body && rip != null && rip.TargetId == thing.Id && (other.PullsOn(thing.Id) || thing.HeldBy >= 0))) { Hold(thing); return; }
            if (local != null)
            {
                // PC and phone: straight into the bag.
                var chunk = _rig.InVR || OreSack.Mine == null ? null : local.GetComponent<OreChunk>();
                if (chunk != null && OreSack.Mine.Put(chunk)) return;
                Held = local;
                local.HeldBy = this;
                local.Body.isKinematic = true;
                _at = Vector3.forward * 0.02f + Vector3.down * 0.08f;
                _turn = Quaternion.Inverse(transform.rotation) * local.transform.rotation;
                XRInputs.Buzz(Node, 0.4f, 0.05f);
                return;
            }
            if (rack != null) { rack.Take(Left, at); return; }
            var pint = Pint.Near(at);
            if (pint != null) { pint.Take(Left); return; }
            if (fur == null && rip == null && car == null && _rig.Tools.Scoop(Left, at)) return;
            // A monster takes a whole player in its fist. What its other hand gets hold of after that comes off.
            int prey = fur != null ? fur.TargetId : rip != null ? rip.TargetId : -1;
            if (lifts && prey >= 1000 && !other.PullsOn(prey) && (rip == null || rip.Part == BodyPart.Half || fur != null && rip.Part == BodyPart.Head && Away(rip.GetComponent<Collider>(), at) > 0.012f))
            {
                var bot = NetThing.Get(prey);
                if (bot != null && bot.Kind == NetThing.Runner && !bot.Limp)
                {
                    // It hangs in this hand from now on, like anything else you pick up.
                    Expect(NetThing.Runner);
                    Game.Instance.Do(new NetAct { Kind = ActKind.Grab, A = prey, B = Left ? 1 : 0, P = Num.N(at) });
                    XRInputs.Buzz(Node, 0.7f, 0.1f);
                    return;
                }
            }
            if (hunts && prey >= 0 && prey < 1000 && !other.PullsOn(prey))
            {
                Tie(prey, null, fur != null ? fur.transform : rip.transform, at);
                _tug.Holds = true;
                Game.Instance.Do(new NetAct { Kind = ActKind.Grab, A = prey, B = Left ? 1 : 0, P = Num.N(transform.position) });
                return;
            }
            if (rip != null)
            {
                bool big = rip.Part == BodyPart.Head || rip.Part == BodyPart.Half || LimbPart.Is(rip.Part);
                if (!_rig.InVR && !big) { Rip(rip.TargetId, rip.Part, transform.position); return; }
                Tie(rip.TargetId, rip.Part, rip.transform, at);
                return;
            }
            if (fur != null && _rig.InVR) { Tie(fur.TargetId, null, fur.transform, at); return; }
            if (car != null) { if (!_rig.Driving) car.Ask(at); return; }
            if (!_rig.InVR || !Save.Data.SelfRip) return;
            var mine = _rig.Avatar.OwnPartAt(at, Left);
            if (mine.HasValue) Tie(me, mine, mine == BodyPart.Nose ? _rig.Avatar.Body : other.transform, at);
        }

        void Tie(int id, BodyPart? part, Transform on, Vector3 at)
        {
            Vector3 hand = _rig.InVR ? transform.position : at;
            var thing = NetThing.Get(id);
            // A floppy arm comes along with your hand: how far you've pulled it is measured from the body.
            if (part.HasValue && IsArm(part.Value) && thing != null && thing.Limp && thing.Avatar != null) on = thing.transform;
            _tug = new Tug { Id = id, Part = part, On = on, Off = on.InverseTransformPoint(hand), Spot = hand };
            // A monster's hit boxes are in the space of the model standing still, whatever the limb is doing.
            if (part.HasValue && LimbPart.Is(part.Value) && thing != null && thing.Look != null && thing.Look.Model != null) _tug.Beast = thing.Look;
            XRInputs.Buzz(Node, 0.5f, 0.06f);
        }

        void Hold(NetThing t)
        {
            HeldThing = t;
            _heldAt = Time.time;
            Offset(t, transform.position, transform.rotation, Left, out _at, out _turn);
            if (t.Puppet) t.Mine = this;
            Game.Instance.Do(new NetAct { Kind = ActKind.Grab, A = t.Id, B = Left ? 1 : 0, P = Num.N(transform.position) });
            XRInputs.Buzz(Node, 0.4f, 0.05f);
        }

        public void HoldPose(NetThing t, out Vector3 p, out Quaternion q)
        {
            p = transform.position + transform.rotation * _at;
            q = transform.rotation * _turn;
        }

        /// <summary>Small things sit in the palm; big things stay where you took hold of them.</summary>
        public static void Offset(NetThing t, Vector3 hand, Quaternion rot, bool left, out Vector3 at, out Quaternion turn)
        {
            if (t.Kind == NetThing.Part && Props.IsArm(t.Variant))
            {
                // An arm is held like a club, by the end that was a shoulder.
                turn = Fist.Stick(Quaternion.identity, left);
                at = turn * new Vector3(0, -0.1f, 0);
                return;
            }
            Quaternion inv = Quaternion.Inverse(rot);
            turn = inv * t.transform.rotation;
            if (t.Kind == NetThing.Part)
            {
                // A nose, a head, half a monkey: at your fingertips, not inside your arm.
                var b = Make.RenderBounds(t.transform);
                at = inv * (t.transform.position - b.center) + new Vector3(0, -0.01f, 0.05f + Mathf.Min(0.3f, Mathf.Max(b.extents.x, b.extents.y, b.extents.z) * 0.75f));
                return;
            }
            at = inv * (t.transform.position - hand);
            float size = 0.12f;
            foreach (var c in t.GetComponentsInChildren<Collider>()) size = Mathf.Max(size, c.bounds.extents.magnitude);
            at = Vector3.ClampMagnitude(at, size + 0.08f);
        }

        public void Drop()
        {
            Vector3 v = _rig.InVR ? Velocity * 1.35f : _rig.Camera.transform.forward * 10f + Vector3.up * 1.6f + _rig.Body.linearVelocity;
            if (HeldThing != null)
            {
                var t = HeldThing;
                HeldThing = null;
                t.Mine = null;
                Game.Instance.Do(new NetAct { Kind = ActKind.Release, A = t.Id, P = Num.N(v), Q = Num.N(t.transform.position) });
            }
            HeldThing = null;
            if (Held == null) { Held = null; return; }
            var g = Held;
            Held = null;
            g.HeldBy = null;
            g.Body.isKinematic = false;
            LastDrop = Time.time;
            // PC and phone: aim at the mine cart and it goes in, instead of flying over it.
            RaycastHit hit;
            var cart = !_rig.InVR && g.GetComponent<OreChunk>() != null && Physics.Raycast(_rig.AimRay, out hit, 4f, Layers.AllButPlayer, QueryTriggerInteraction.Ignore) ? hit.collider.GetComponentInParent<MineCart>() : null;
            if (cart != null && cart.Load(g)) return;
            g.Body.linearVelocity = v;
        }
    }
}
