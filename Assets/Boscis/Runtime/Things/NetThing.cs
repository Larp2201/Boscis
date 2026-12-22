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
        public const byte Runner = 1, Monster = 2, Prop = 3, Item = 4, Part = 5;
        [System.Flags] public enum Mood : byte { None = 0, Limp = 1, Armed = 2, Angry = 4, Asleep = 8, Weapon1 = 16, Weapon2 = 32, Weapon4 = 64 }

        /// <summary>Everything in the current world by id.</summary>
        public static readonly Dictionary<int, NetThing> All = new Dictionary<int, NetThing>();
        static int _next = 1000;

        public ushort Id { get; private set; }
        public byte Kind { get; private set; }
        public byte Variant { get; private set; }
        public Mood Anim;
        public float Speed;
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
        /// <summary>Host: seconds until it blows up (bombs), and when it's cleaned up (0 = never).</summary>
        public float Fuse, Expires;
        bool _quiet; // the whole world is going away: no need to tell anyone
        float _nextSend;
        Vector3 _sentPos, _goPos;
        Quaternion _goRot = Quaternion.identity;
        float _phase;
        GameObject _gun;
        int _gunId = -1;

        public bool CanGrab => (Kind == Prop || Kind == Part) && Body != null || (Kind == Runner && (Anim & Mood.Limp) != 0) || (Kind == Monster && Variant == (byte)MonsterKind.BunBun);
        public Vector3 Centre => Kind == Runner && Avatar != null ? Avatar.Body.position + Vector3.down * 0.25f : Kind == Monster ? transform.position + Vector3.up : transform.position;

        public static NetThing Get(int id)
        {
            NetThing t;
            return All.TryGetValue(id, out t) && t != null ? t : null;
        }

        /// <summary>Register something the host made.</summary>
        public static NetThing Host(GameObject go, byte kind, byte variant)
        {
            if (++_next > 65000) _next = 1000;
            while (All.ContainsKey(_next)) _next++;
            var t = go.AddComponent<NetThing>();
            t.Init(_next, kind, variant, false);
            return t;
        }

        void Init(int id, byte kind, byte variant, bool puppet)
        {
            Id = (ushort)id;
            Kind = kind;
            Variant = variant;
            Puppet = puppet;
            LastSeen = Time.time;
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
            bool moved = (transform.position - _sentPos).sqrMagnitude > 1e-5f || Kind == Runner || Kind == Monster || HeldBy >= 0;
            if (!moved && now < _nextSend) return false;
            _sentPos = transform.position;
            _nextSend = now + 1f;
            return true;
        }

        public ThingState State() => new ThingState
        {
            Id = Id, Kind = Kind, Variant = Variant, Anim = (byte)Anim, Speed = (byte)Mathf.Clamp(Speed * 20f, 0, 255),
            Pos = Num.N(transform.position), Rot = Num.N(transform.rotation),
        };

        /// <summary>A client heard about a thing.</summary>
        public static void Hear(ThingState s)
        {
            var t = Get(s.Id);
            if (t != null && (!t.Puppet || t.Kind != s.Kind || t.Variant != s.Variant))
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
                    look = MonsterVisual.Create(go.transform, (MonsterKind)s.Variant, s.Id);
                    MonsterBot.AddHitbox(go, (MonsterKind)s.Variant, s.Id);
                    break;
                case Prop: go = Props.Build((SpawnItem)s.Variant, Vector3.zero, 0f); break;
                case Item: go = StoryItem.Model(s.Variant); break;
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
            if (Look != null)
            {
                Look.SetAwake((Anim & Mood.Asleep) == 0);
                Look.Animate(Speed, (Anim & Mood.Angry) != 0);
            }
            if (Avatar != null) Animate();
        }

        void Animate()
        {
            if ((Anim & Mood.Limp) != 0) { Floppy(); return; }
            _phase += Time.deltaTime * (1.2f + Speed * 2.4f);
            bool armed = (Anim & Mood.Armed) != 0;
            ShowGun(armed ? ((int)(Anim & (Mood.Weapon1 | Mood.Weapon2 | Mood.Weapon4)) >> 4) : 0);
            MonsterVisual.PoseWalker(Avatar, transform, _phase, Speed, (Anim & Mood.Angry) != 0, armed);
        }

        /// <summary>A limp monkey: the whole thing is one floppy body, arms dangling.</summary>
        void Floppy()
        {
            ShowGun(0);
            var t = transform;
            Vector3 head = t.TransformPoint(new Vector3(0, 0.62f, 0));
            Vector3 down = Vector3.down * 0.42f;
            Vector3 l = t.TransformPoint(new Vector3(-0.2f, 0.42f, 0)) + down + t.right * -0.08f, r = t.TransformPoint(new Vector3(0.2f, 0.42f, 0)) + down + t.right * 0.08f;
            l.y = Mathf.Max(l.y, t.position.y - 0.12f);
            r.y = Mathf.Max(r.y, t.position.y - 0.12f);
            Avatar.PoseLimp(head, t.rotation, l, r);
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
            if (_gun == null) return;
            _gun.transform.localRotation = Fist.Gun(Quaternion.identity, false) * _gun.transform.localRotation;
            Layers.SetRecursive(_gun, Layers.Actor);
        }

        public Mood WithWeapon(WeaponId w) => (Mood)(((int)w & 7) << 4) | Mood.Armed;

        // ---------------------------------------------------------------- held things (host)

        void FixedUpdate()
        {
            if (Puppet || HeldBy < 0 || Body == null) return;
            var a = Game.Instance.FindActor(HeldBy);
            if (a == null || !a.Alive) { LetGo(Vector3.zero); return; }
            Quaternion hand = HeldLeft ? a.LeftRot : a.RightRot;
            Body.MovePosition((HeldLeft ? a.LeftHand : a.RightHand) + hand * HeldAt);
            Body.MoveRotation(hand * HeldTurn);
        }

        public void PickUp(int by, bool left, Vector3 handPos, Quaternion handRot)
        {
            if (Body == null) return;
            HeldBy = by;
            HeldLeft = left;
            Vector3 at;
            Quaternion turn;
            Grabber.Offset(this, handPos, handRot, out at, out turn);
            HeldAt = at;
            HeldTurn = turn;
            Body.isKinematic = true;
            foreach (var j in GetComponents<Joint>()) if (j.connectedBody == null) Destroy(j); // tears it off the world, not off its friends
        }

        public void LetGo(Vector3 velocity)
        {
            HeldBy = -1;
            if (Body == null) return;
            Body.isKinematic = false;
            Body.linearVelocity = Vector3.ClampMagnitude(velocity, 25f);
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
            return body;
        }
    }

    /// <summary>
    /// One hand's grabbing. VR: squeeze grip near something. PC: right-click (or F) on what you aim at.
    /// Noses and arms come off; everything loose gets picked up and thrown when you let go.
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
        float _ripWait;
        readonly Queue<Vector3> _vels = new Queue<Vector3>();
        static readonly Collider[] Hits = new Collider[32];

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
            _ripWait -= dt;
            if (HeldThing == null && !ReferenceEquals(HeldThing, null)) HeldThing = null;

            // A part you just ripped off arrives in your hand from the host.
            if (_ripWait > 0f && !Holding)
                foreach (var t in NetThing.All.Values)
                    if (t != null && t.Kind == NetThing.Part && t.HeldBy < 0 && (t.transform.position - transform.position).sqrMagnitude < 0.6f && t.Mine == null) { Hold(t); _ripWait = 0f; break; }

            // No arm, no holding.
            bool armless = !_rig.Avatar.Has(Left ? BodyPart.LeftArm : BodyPart.RightArm);
            if (Holding && armless) Drop();

            if (!_rig.Dead)
            {
                if (!_rig.InVR && !Left && Controls.RipSelf) RipSelf();
                if (_rig.InVR)
                {
                    bool gripping = XRInputs.Grip(Node) > 0.6f;
                    if (gripping && !_wasGripping && !armless && !_rig.Tools.HandBusy(Node)) TryGrabNear();
                    if (!gripping && _wasGripping) { Drop(); _ripWait = 0f; }
                    _wasGripping = gripping;
                }
                else if (!Left && !_rig.Tools.MenuOpen)
                {
                    if (Controls.Grab)
                    {
                        if (Holding) Drop();
                        else
                        {
                            // Picking up ore with the pickaxe out: put it away by itself.
                            if (_rig.Tools.Current == ToolKind.Pickaxe) _rig.Tools.Equip(ToolKind.Hands);
                            if (_rig.Tools.Current == ToolKind.Hands) TryGrabAimed();
                        }
                    }
                    else if (Holding && Controls.Use) Drop();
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

        /// <summary>PC and phone: left arm first, then the right one, then the nose.</summary>
        void RipSelf()
        {
            if (!Save.Data.SelfRip) { Game.Instance.ShowHud("Want to rip your own arms off?\nSwitch it on at the settings board in the hub", 3f); return; }
            var me = _rig.Avatar;
            var part = me.Has(BodyPart.LeftArm) ? BodyPart.LeftArm : me.Has(BodyPart.RightArm) ? BodyPart.RightArm : BodyPart.Nose;
            if (!me.Has(part)) { Game.Instance.ShowHud("Nothing left to rip off. It'll grow back.", 2f); return; }
            RipOwn(part, part == BodyPart.LeftArm ? transform.position : _rig.HeadPosition + _rig.Camera.transform.forward * 0.4f);
        }

        void RipOwn(BodyPart part, Vector3 at)
        {
            Game.Instance.Do(new NetAct { Kind = ActKind.Rip, A = Game.Instance.MyId, B = (int)part, F = Left ? 1 : 0, P = Num.N(at) });
            if (part != BodyPart.RightArm || Left) if (_rig.InVR || _rig.Tools.Current == ToolKind.Hands) _ripWait = 1.2f;
            XRInputs.Buzz(Node, 1f, 0.25f);
        }

        void TryGrabNear()
        {
            Vector3 palm = transform.position;
            int n = Physics.OverlapSphereNonAlloc(palm, 0.13f, Hits, Layers.AllButPlayer, QueryTriggerInteraction.Collide);
            Grab(n, palm);
        }

        void TryGrabAimed()
        {
            RaycastHit hit;
            if (!Physics.Raycast(_rig.AimRay, out hit, 3.2f, Layers.AllButPlayer, QueryTriggerInteraction.Collide)) return;
            _rig.Punch();
            int n = Physics.OverlapSphereNonAlloc(hit.point, 0.2f, Hits, Layers.AllButPlayer, QueryTriggerInteraction.Collide);
            Grab(n, hit.point);
        }

        void Grab(int n, Vector3 at)
        {
            int me = Game.Instance.MyId;
            RipSpot rip = null;
            NetThing thing = null;
            Grabbable local = null;
            float bestRip = float.MaxValue, best = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                float d = (Hits[i].bounds.center - at).sqrMagnitude;
                var r = Hits[i].GetComponent<RipSpot>();
                if (r != null && r.TargetId != me && d < bestRip) { rip = r; bestRip = d; }
                var t = Hits[i].GetComponentInParent<NetThing>();
                if (t != null && t.CanGrab && t.Mine == null && d < best) { thing = t; local = null; best = d; }
                var g = Hits[i].GetComponentInParent<Grabbable>();
                if (g != null && g.HeldBy == null && d < best) { local = g; thing = null; best = d; }
            }
            if (thing == null && local == null && rip != null)
            {
                Game.Instance.Do(new NetAct { Kind = ActKind.Rip, A = rip.TargetId, B = (int)rip.Part, F = Left ? 1 : 0, P = Num.N(transform.position) });
                _ripWait = 1.2f;
                XRInputs.Buzz(Node, 0.9f, 0.15f);
                return;
            }
            if (thing != null) Hold(thing);
            else if (local != null)
            {
                Held = local;
                local.HeldBy = this;
                local.Body.isKinematic = true;
                _at = Vector3.forward * 0.02f + Vector3.down * 0.08f;
                _turn = Quaternion.Inverse(transform.rotation) * local.transform.rotation;
                XRInputs.Buzz(Node, 0.4f, 0.05f);
            }
            else if (_rig.InVR && Save.Data.SelfRip)
            {
                var mine = _rig.Avatar.OwnPartAt(at, Left);
                if (mine.HasValue) RipOwn(mine.Value, at);
            }
        }

        void Hold(NetThing t)
        {
            HeldThing = t;
            Offset(t, transform.position, transform.rotation, out _at, out _turn);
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
        public static void Offset(NetThing t, Vector3 hand, Quaternion rot, out Vector3 at, out Quaternion turn)
        {
            Quaternion inv = Quaternion.Inverse(rot);
            turn = inv * t.transform.rotation;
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
