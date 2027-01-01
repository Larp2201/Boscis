using UnityEngine;
using UnityEngine.XR;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// You. In VR: Gorilla Tag arm movement, your hands exactly where your real hands are. On PC and phones: ordinary walking.
    /// Owns the camera, your monkey (you see your arms, mirrors show the rest), grabbing, tools, guns and abilities.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public partial class PlayerRig : MonoBehaviour
    {
        public Camera Camera { get; private set; }
        public GorillaMover Mover { get; private set; }
        public Rigidbody Body { get; private set; }
        public MonkeyAvatar Avatar { get; private set; }
        public Transform LeftHandVisual => Avatar.LeftHand;
        public Transform RightHandVisual => Avatar.RightHand;
        public Grabber LeftGrab { get; private set; }
        public Grabber RightGrab { get; private set; }
        public ToolBelt Tools { get; private set; }
        public bool InVR { get; private set; }
        public bool Dead { get; private set; }
        /// <summary>Can't walk (countdowns, waiting for your turn).</summary>
        public bool Frozen { get => _held || _stun > 0f; set => _held = value; }

        /// <summary>
        /// Held in place (on a stool, before the start)? Then nothing shoves you sideways either. Leaning over the roulette table to
        /// get the gun used to push you back a bit every time, for ever.
        /// </summary>
        void Pin()
        {
            var want = RigidbodyConstraints.FreezeRotation;
            if (_held && InVR && !Dead && !Captive) want |= RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionZ;
            if (Body.constraints != want) Body.constraints = want;
        }
        bool _held;
        float _stun, _boost = 1f, _boostLeft;
        public bool Stunned => _stun > 0f;
        /// <summary>For taking pictures: no hands, no words on the screen.</summary>
        public bool Photo
        {
            set
            {
                int hide = (1 << Layers.HudOnly) | (1 << Layers.Player);
                Camera.cullingMask = value ? Camera.cullingMask & ~hide : Camera.cullingMask | hide;
            }
        }
        public readonly TorchBattery Torch = new TorchBattery();
        /// <summary>1, or flickering when something awful is close.</summary>
        public float TorchShake { get; private set; } = 1f;
        /// <summary>What everybody should see you doing.</summary>
        public Doing Doing => (Torch.On || Tools.Shining != null) && !Dead ? Doing.Torch : Doing.None;
        /// <summary>No arms, no walking: monkeys have no legs.</summary>
        public bool Armless => !Dead && !AsMonster.HasValue && Avatar.Arms == 0;
        /// <summary>Being a monster changes how big you are, and how high your eyes.</summary>
        MonsterBody _monster;
        float Size => _monster != null ? _monster.Size : 1f;
        float Belly => VRBelly * Size;
        float Eye => _monster != null ? _monster.Eye : DesktopEye;
        public MonsterKind? AsMonster => Avatar.AsMonster;
        /// <summary>You're a monster that takes people in its hands.</summary>
        public bool Hunting => AsMonster.HasValue && AsMonster != MonsterKind.BunBun && !Dead && !Stunned;
        /// <summary>Your hands compared to a monkey's: a bigger one gets hold of more.</summary>
        public float HandSize => _monster != null ? Mathf.Max(1f, _monster.HandSize) : 1f;
        /// <summary>1 = normal. The mode sets it for monsters.</summary>
        public float SpeedScale { get; set; } = 1f;
        /// <summary>The Swarm flies.</summary>
        public bool Flying { get; set; }
        public Vector3 HeadPosition => Camera.transform.position;
        public Vector3 BodyPosition => Camera.transform.position + Vector3.down * 0.32f;
        public Vector3 HandVelocity(bool left) => left ? LeftGrab.Velocity : RightGrab.Velocity;
        /// <summary>The car you're in and your seat; the first seat drives.</summary>
        public Car Car { get; private set; }
        public bool Driving => Car != null;
        /// <summary>In the driver's seat: the hands belong to the wheel, the right trigger is the gas.</summary>
        public bool Steering => Car != null;
        /// <summary>Just got out: the same press of the button shouldn't put you right back in.</summary>
        public bool JustOut => Time.time - _outAt < 0.3f;
        float _outAt = -9f;
        float _rideYaw, _wheel, _steerSent;
        Vector3 _rideHead, _steered = Vector3.one * 9f;
        Vector3? _gripL, _gripR;
        readonly ButtonEdge _out = new ButtonEdge();
        public Curl LeftCurl { get; private set; }
        public Curl RightCurl { get; private set; }
        public bool LeftFist { get; private set; }
        public bool RightFist { get; private set; }

        /// <summary>What you're aiming at: from your eyes on PC and phone, along the gun in VR.</summary>
        public Ray AimRay => InVR
            ? new Ray((Tools.Left ? LeftHandVisual : RightHandVisual).position + Aiming * new Vector3(0, 0.05f, 0.1f), Aiming * Vector3.forward)
            : new Ray(Camera.transform.position, Camera.transform.forward);

        /// <summary>Which way the gun hand points. Through a scope every tremble is five times as big: there it follows small movements slowly.</summary>
        Quaternion Aiming => Scope.On || Tools.Braced ? _steady : _tracking.rotation * XRInputs.AimRotation(Tools.Node);
        Quaternion _steady = Quaternion.identity;
        void Steady()
        {
            var to = _tracking.rotation * XRInputs.AimRotation(Tools.Node);
            if (Tools.Braced) to = Tools.BothHands(to);
            if (!Scope.On && !Tools.Braced) { _steady = to; return; }
            // The other hand on the barrel: small movements turn it slowly, so you can hold it on something far away. Turn it far and it still comes along.
            float off = Quaternion.Angle(_steady, to), quick = Tools.Braced ? Scope.On ? Mathf.Lerp(1.6f, 14f, (off - 1.5f) / 9f) : Mathf.Lerp(5f, 30f, off / 8f) : Mathf.Lerp(7f, 50f, off / 3f);
            _steady = Quaternion.Slerp(_steady, to, 1f - Mathf.Exp(-quick * Time.deltaTime));
        }

        const float DesktopEye = 0.95f;       // monkey-height eyes on PC
        /// <summary>In VR your belly rests on the floor this far under your eyes, so the ground is in easy reach.</summary>
        const float VRBelly = 0.6f;
        /// <summary>The mover keeps hands 5 cm off surfaces. Your palm needs only 2 of those, a big monster's a bit more than all of them.</summary>
        float HandLift => 0.05f - 0.02f * (_monster != null ? _monster.HandSize : 1f);

        Transform _tracking, _head, _left, _right;
        CapsuleCollider _bodyCollider;
        SphereCollider _headCollider;
        bool _hadTracking, _turned;
        float _pitch, _punch, _jumpCooldown, _punchReady;
        readonly ButtonEdge _abilityButton = new ButtonEdge();
        Quaternion _leftLay = Quaternion.identity, _rightLay = Quaternion.identity;
        TextMesh _crosshair, _hint;

        public static PlayerRig Create(Vector3 feet, float yaw)
        {
            var root = new GameObject("Player") { layer = Layers.Player };
            root.transform.SetPositionAndRotation(feet, Quaternion.Euler(0, yaw, 0));
            var rig = root.AddComponent<PlayerRig>();
            rig.Build();
            return rig;
        }

        void Build()
        {
            Body = gameObject.AddComponent<Rigidbody>();
            Body.mass = 1f;
            Body.constraints = RigidbodyConstraints.FreezeRotation;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Body.linearDamping = 0.05f;
            var slippery = new PhysicsMaterial("PlayerSlip")
            {
                dynamicFriction = 0f, staticFriction = 0f, bounciness = 0f,
                frictionCombine = PhysicsMaterialCombine.Minimum, bounceCombine = PhysicsMaterialCombine.Minimum,
            };

            _tracking = Child("TrackingSpace", transform, Vector3.zero);
            _head = Child("Head", _tracking, new Vector3(0, DesktopEye, 0));
            Camera = _head.gameObject.AddComponent<Camera>();
            Camera.tag = "MainCamera";
            Camera.nearClipPlane = 0.03f;
            Camera.farClipPlane = 400f;
            var far = new float[32];
            far[Layers.Small] = far[Layers.StillSmall] = 32f;
            Camera.layerCullDistances = far;
            Camera.layerCullSpherical = true;
            Camera.fieldOfView = 72f;
            Camera.clearFlags = CameraClearFlags.Skybox;
            Camera.stereoTargetEye = StereoTargetEyeMask.Both;
            Camera.cullingMask = ~(1 << Layers.MirrorOnly); // your own head and belly are only drawn in mirrors
            _head.gameObject.AddComponent<AudioListener>();
            _headCollider = _head.gameObject.AddComponent<SphereCollider>();
            _headCollider.radius = 0.13f;
            _headCollider.sharedMaterial = slippery;

            var bodyGo = Child("BodyCollider", transform, Vector3.zero).gameObject;
            _bodyCollider = bodyGo.AddComponent<CapsuleCollider>();
            _bodyCollider.sharedMaterial = slippery;

            _left = Child("LeftTracked", _tracking, new Vector3(-0.25f, 0.6f, 0.3f));
            _right = Child("RightTracked", _tracking, new Vector3(0.25f, 0.6f, 0.3f));
            Mover = gameObject.AddComponent<GorillaMover>();
            Mover.belly = VRBelly;
            gameObject.AddComponent<Torches>();
            Mover.Init(Body, _headCollider, _left, _right);

            Avatar = MonkeyAvatar.Create(transform, true, Layers.Player);
            LeftGrab = LeftHandVisual.gameObject.AddComponent<Grabber>();
            LeftGrab.Init(XRNode.LeftHand, this);
            RightGrab = RightHandVisual.gameObject.AddComponent<Grabber>();
            RightGrab.Init(XRNode.RightHand, this);
            Tools = gameObject.AddComponent<ToolBelt>();
            Tools.Init(this);

            _crosshair = Make.Text(_head, "+", new Vector3(0, 0, 0.6f), 0.025f, new Color(1, 1, 1, 0.85f));
            _crosshair.gameObject.layer = Layers.HudOnly;
            Make.AlwaysOnTop(_crosshair);
            _hint = Make.Text(_head, "", new Vector3(0, -0.045f, 0.6f), 0.013f, new Color(1, 1, 1, 0.9f));
            _hint.gameObject.layer = Layers.HudOnly;
            Make.AlwaysOnTop(_hint);
            ApplyLook();
            Save.Profile.Changed += ApplyLook;
            Application.onBeforeRender += JustBeforeDrawing;
            InVR = !XRInputs.VRActive;
            SwitchMode(XRInputs.VRActive);
        }

        static Transform Child(string name, Transform parent, Vector3 at)
        {
            var t = new GameObject(name) { layer = Layers.Player }.transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            return t;
        }

        void OnDestroy()
        {
            Application.onBeforeRender -= JustBeforeDrawing;
            Save.Profile.Changed -= ApplyLook;
        }

        /// <summary>Your colour, from your save.</summary>
        public void ApplyLook()
        {
            var d = Save.Data;
            Avatar.SetLook(Save.PlayerColor);
            Avatar.OwnLayers(Layers.MirrorOnly, Layers.Player);
        }

        // ---------------------------------------------------------------- update

        void Update()
        {
            bool vr = XRInputs.VRActive;
            if (vr != InVR) SwitchMode(vr);
            Condition();

            if (InVR)
            {
                XRInputs.EnsureFloorOrigin();
                ReadTracking();
                bool tracking = XRInputs.HasEverTracked(XRNode.CenterEye);
                if (tracking && !_hadTracking) Settle();
                _hadTracking = tracking;
                float boost = SpeedScale * Pace;
                Mover.jumpMultiplier = 1.25f * Mathf.Sqrt(boost);
                Mover.maxJumpSpeed = 6.5f * boost;
                if (!Driving) Turn();
            }
            else WalkUpdate();
            if (!ReferenceEquals(Car, null)) RideUpdate();

            PlaceBody();
            OutOfRock();
            _crosshair.gameObject.SetActive(!InVR && !Dead);
            string hint = InVR || Dead ? "" : RightGrab.Hint();
            if (_hint.text != hint) _hint.text = hint;
            Abilities();
            if (Game.Instance != null && Game.Instance.Map != null && HeadPosition.y < Game.Instance.Map.FallY) Game.Instance.Fell();
        }

        void PlaceBody()
        {
            Vector3 head = transform.InverseTransformPoint(_head.position);
            _bodyCollider.transform.localPosition = InVR ? head + Vector3.down * (Belly - _bodyCollider.height * 0.5f) : new Vector3(0, _bodyCollider.height * 0.5f, 0);
        }

        void Turn()
        {
            float x = XRInputs.Stick(XRNode.RightHand).x;
            if (Tools.MenuOpen) x = 0f;
            float turn = 0f;
            if (Save.Data.SnapTurn)
            {
                if (Mathf.Abs(x) > 0.7f && !_turned) { turn = Mathf.Sign(x) * 45f; _turned = true; }
                else if (Mathf.Abs(x) < 0.35f) _turned = false;
            }
            else if (Mathf.Abs(x) > 0.2f) turn = x * 140f * Time.deltaTime;
            if (turn == 0f) return;
            transform.RotateAround(_head.position, Vector3.up, turn);
            Physics.SyncTransforms();
            Mover.Snap();
        }

        float _holding = -1f;
        /// <summary>The Hollow: a short press screams, holding the button folds you back up into Bun-Bun.</summary>
        void Shift(bool held)
        {
            if (held && _holding < 0f) _holding = 0f;
            else if (held && _holding < 90f)
            {
                _holding += Time.deltaTime;
                if (_holding < 0.9f) return;
                _holding = 99f;
                if (!Stunned) Game.Instance.Do(new NetAct { Kind = ActKind.Perk, A = 1, Q = Num.N(AimRay.direction) });
            }
            else if (!held)
            {
                if (_holding >= 0f && _holding < 90f && !Stunned) Game.Instance.Do(new NetAct { Kind = ActKind.Perk, Q = Num.N(AimRay.direction) });
                _holding = -1f;
            }
        }

        void Abilities()
        {
            bool held = InVR ? XRInputs.Primary(XRNode.RightHand) : Controls.AbilityHeld && !Tools.MenuOpen;
            bool press = InVR ? _abilityButton.Pressed(held) : Controls.Ability && !Tools.MenuOpen;
            if (Car != null) return; // that button does something on what you ride
            if (AsMonster == MonsterKind.Hollow && Game.Instance.Playing.HasValue && !Dead) { Shift(held); return; }
            _holding = -1f;
            if (!press || Dead) return;
            if (AsMonster.HasValue && Game.Instance.Playing.HasValue)
            {
                if (!Stunned) Game.Instance.Do(new NetAct { Kind = ActKind.Perk, Q = Num.N(AimRay.direction) });
            }
        }

        /// <summary>Everything that's going on with your body: stunned, sped up, missing arms, torch.</summary>
        void Condition()
        {
            float dt = Time.deltaTime;
            _stun -= dt;
            _boostLeft -= dt;
            bool monster = AsMonster.HasValue, floats = Dead || monster || Flying;
            Mover.Frozen = Frozen;
            Mover.Hanging = Dead || Flying || Driving || Captive;
            Remember(dt);
            Mover.LeftGone = !floats && !Avatar.Has(BodyPart.LeftArm);
            Mover.RightGone = !floats && !Avatar.Has(BodyPart.RightArm);
            Embody(AsMonster);

            // Torch: T on PC, the button on phones, press the left stick in VR.
            bool press = InVR ? _torchButton.Pressed(XRInputs.StickClick(XRNode.LeftHand)) : Controls.Torch;
            bool inRound = Game.Instance != null && Game.Instance.Playing.HasValue;
            if (press && !Dead)
            {
                if (!TorchAllowed) Game.Instance.ShowHud("No flashlights this round", 1.5f);
                else if (!Torch.Toggle() && Torch.Left < 0.05f) Game.Instance.ShowHud("Your flashlight is empty. Leave it off for a bit", 1.5f);
                else Sfx.Play(Sfx.Torch, HeadPosition, 0.7f);
            }
            if (Torch.On && (!TorchAllowed || Dead || InBlackout && monster)) Torch.Off();
            bool was = Torch.On;
            Torch.Tick(dt, inRound && !InBlackout ? 1f : 0f);
            if (was && !Torch.On && !Dead && TorchAllowed) { Sfx.Play(Sfx.ClickEmpty, HeadPosition); }
            float near = Dread.Near;
            if (near < 1f && Random.value < (1f - near) * 0.35f) TorchShake = Random.Range(0.1f, 0.8f); else TorchShake = Mathf.MoveTowards(TorchShake, 1f, dt * 9f);
        }
        readonly ButtonEdge _torchButton = new ButtonEdge();
        static bool InBlackout => Game.Instance != null && Game.Instance.Playing == GameMode.Blackout;
        public bool TorchAllowed => Game.Instance == null || Game.Instance.Playing == GameMode.Backrooms || !Game.Instance.Playing.HasValue || InBlackout || Game.Instance.Voted(LobbyRules.Dark) || (Game.Instance.World.Rules & (ushort)LobbyRules.Torches) != 0;

        /// <summary>One arm: half as fast. None: you're not going anywhere.</summary>
        float Pace => (_boostLeft > 0f ? _boost : 1f) * (Dead || AsMonster.HasValue || Flying ? 1f : Avatar.Arms == 2 ? 1f : Avatar.Arms == 1 ? 0.5f : 0f);

        public void Stun(float seconds)
        {
            _stun = Mathf.Max(_stun, seconds);
            Buzz(1f, 0.5f);
            Game.Instance.ShowHud("STUNNED!", Mathf.Min(seconds, 2f));
        }
        public void Boost(float scale, float seconds) { _boost = Mathf.Max(0f, scale); _boostLeft = seconds; }
        /// <summary>A new map: nothing carries over.</summary>
        public void FreshStart() { _held = _hasStood = false; _stun = _boostLeft = 0f; _boost = 1f; Torch.Refill(); if (InBlackout && !Torch.On) Torch.Toggle(); }

        /// <summary>Turn into (or back from) a monster: its height, its reach.</summary>
        void Embody(MonsterKind? kind)
        {
            var body = kind.HasValue ? MonsterBody.Of(kind.Value) : null;
            if (body == _monster) return;
            float was = InVR ? Belly : 0f;
            _monster = body;
            Resize();
            // Stay standing where you were.
            if (InVR) transform.position += Vector3.up * (Belly - was + 0.03f);
            Physics.SyncTransforms();
            LiftHands();
            Mover.Snap();
        }

        void Resize()
        {
            _tracking.localScale = Vector3.one * (InVR ? Size : 1f);
            _headCollider.radius = InVR ? 0.13f / Mathf.Max(1f, Size) : Mathf.Min(0.13f, Eye * 0.3f);
            Mover.belly = Belly;
            Mover.maxArmLength = 1.5f * Mathf.Max(1f, Size) * (_monster != null ? _monster.Reach : 1f);
            Mover.unstickDistance = Mathf.Max(1f, Size); // long arms push further before the hand lets go
            _bodyCollider.height = InVR ? 0.48f : Mathf.Min(0.84f, Eye);
            _bodyCollider.radius = InVR ? 0.15f : Mathf.Min(0.2f, Eye * 0.42f);
        }

        void FixedUpdate()
        {
            Pin();
            if (Body.isKinematic) return;
            if (Sea.Wet && !Dead && !Flying) { Swim(); return; }
            if (AtSea()) return;
            bool fly = Dead || Flying;
            Body.useGravity = !fly;
            if (Game.Instance != null && Game.Instance.Map != null && Game.Instance.Map.Gravity != 1f && !fly)
                Body.AddForce(Physics.gravity * (Game.Instance.Map.Gravity - 1f), ForceMode.Acceleration);
            if (InVR && fly)
            {
                // Point your left stick where you want to float.
                Vector2 st = XRInputs.Stick(XRNode.LeftHand);
                Vector3 go = _head.rotation * new Vector3(st.x, 0, st.y) * 5f * SpeedScale;
                Body.linearVelocity = Frozen ? Vector3.zero : Vector3.MoveTowards(Body.linearVelocity, go, 20f * Time.fixedDeltaTime);
            }
            // Stop sliding: on the ground with no hands pushing, bleed off sideways speed quickly.
            else if (InVR && !GorillaMover.Slick && Grounded() && !Mover.LeftTouching && !Mover.RightTouching)
            {
                var v = Body.linearVelocity;
                float k = Mathf.Exp(-7f * Time.fixedDeltaTime);
                Body.linearVelocity = new Vector3(v.x * k, v.y, v.z * k);
            }
        }

        readonly Vector3[] _strokeWas = new Vector3[2];
        float _strokeNoise;
        /// <summary>For the playtest: how fast the water lets you go right now.</summary>
        public float SwimSpeed => Sea.Wet ? Body.linearVelocity.magnitude : 0f;

        /// <summary>
        /// Under water: push the water away and you go the other way. Hands on their way forward hardly brake you (you'd turn them flat), a good stroke carries you
        /// a long way, and it helps a bit in the direction you're looking. Pushing off walls and the floor works like always.
        /// </summary>
        void Swim()
        {
            float dt = Time.fixedDeltaTime;
            Body.useGravity = false;
            Vector3 v = Body.linearVelocity;
            if (Frozen) { Body.linearVelocity = Vector3.zero; return; }
            if (InVR)
            {
                Vector3 look = _head.forward, push = Vector3.zero;
                float most = 0f;
                for (int i = 0; i < 2; i++)
                {
                    Vector3 at = (i == 0 ? _left : _right).localPosition, hand = Vector3.ClampMagnitude((at - _strokeWas[i]) / dt, 5f);
                    _strokeWas[i] = at;
                    bool useless = i == 0 ? Mover.LeftGone || Mover.LeftTouching : Mover.RightGone || Mover.RightTouching;
                    float fast = hand.magnitude;
                    if (useless || fast < 0.3f || Tools.MenuOpen || WristMenu.IsOpen) continue;
                    Vector3 world = transform.rotation * hand;
                    float ahead = Vector3.Dot(world / fast, look);
                    push -= world * Mathf.Lerp(1f, 0.08f, Mathf.InverseLerp(-0.1f, 0.55f, ahead));
                    most = Mathf.Max(most, ahead < 0.3f ? fast : 0f);
                }
                float strong = push.magnitude;
                if (strong > 0.01f)
                {
                    if (Vector3.Dot(push, look) > 0f) push = Vector3.Slerp(push / strong, look, 0.35f) * strong;
                    v += push * (3.1f * Pace * SpeedScale * Sea.Stroke * dt);
                }
                _strokeNoise -= dt;
                if (most > 1.7f && _strokeNoise <= 0f) { _strokeNoise = 0.55f; Sfx.Play(Sfx.Whoosh2, HeadPosition, 0.16f); Buzz(0.12f, 0.05f); }
            }
            v *= Mathf.Exp(-(InVR ? 0.65f : 0f) * dt);
            if (InVR) v.y -= 0.22f * dt;
            v += Sea.Pull(HeadPosition) * dt;
            float cap = 7.5f * Mathf.Max(1f, SpeedScale);
            Body.linearVelocity = v.sqrMagnitude > cap * cap ? Vector3.MoveTowards(v, v.normalized * cap, 25f * dt) : v;
        }

        bool _atSea;
        /// <summary>You're swimming in the sea right now (not the flood).</summary>
        public bool Bathing => _atSea;
        /// <summary>In the sea you float with your head out of the water. Swimming is what it is under water; hands on the sand push like always.</summary>
        bool AtSea()
        {
            float? sea = Game.Instance != null && Game.Instance.Map != null ? Game.Instance.Map.OpenSea : null;
            bool was = _atSea;
            float up = sea.HasValue ? HeadPosition.y - sea.Value : 9f;
            _atSea = up < (was ? 0.55f : 0.35f) && !Dead && !Flying && !Driving;
            if (!_atSea) return false;
            if (!was && Body.linearVelocity.y < -2.5f) { Gore.Splash(new Vector3(HeadPosition.x, sea.Value, HeadPosition.z)); Sfx.Play(Sfx.Splash, HeadPosition, 0.7f); }
            Swim();
            if (Frozen) return true;
            float dt = Time.fixedDeltaTime;
            Vector3 v = Body.linearVelocity;
            v.y += Mathf.Clamp((0.14f - up) * 13f, -9.81f, 7f) * dt;
            v.y *= Mathf.Exp(-1.8f * dt);
            // On a screen the keys swim.
            if (!InVR) { Vector2 m = Controls.Move; Vector3 go = Quaternion.Euler(0, _head.eulerAngles.y, 0) * new Vector3(m.x, 0, m.y) * 2.6f; v.x = Mathf.Lerp(v.x, go.x, 4f * dt); v.z = Mathf.Lerp(v.z, go.z, 4f * dt); }
            Body.linearVelocity = v;
            return true;
        }

        public bool Grounded()
        {
            Vector3 bottom = _bodyCollider.transform.position + Vector3.down * (_bodyCollider.height * 0.5f - _bodyCollider.radius);
            return Physics.SphereCast(bottom + Vector3.up * 0.05f, _bodyCollider.radius * 0.9f, Vector3.down, out _, 0.12f, Layers.WorldMask, QueryTriggerInteraction.Ignore);
        }

        void SwitchMode(bool vr)
        {
            LeaveCar(false);
            Seized(-1, false, Vector3.zero);
            Vector3 feet = InVR ? _head.position + Vector3.down * Belly : transform.position;
            InVR = vr;
            Mover.enabled = vr;
            Resize();
            _hadTracking = false;
            if (vr)
            {
                _head.localRotation = Quaternion.identity;
                Cursor.lockState = CursorLockMode.None;
                ReadTracking();
                LiftHands();
                Mover.Snap();
            }
            else
            {
                float yaw = _head.eulerAngles.y;
                transform.SetPositionAndRotation(feet + Vector3.up * 0.05f, Quaternion.Euler(0, yaw, 0));
                _head.localPosition = new Vector3(0, Eye, 0);
                _head.localRotation = Quaternion.identity;
                _pitch = 0f;
            }
        }

        // ---------------------------------------------------------------- walking (PC, phone)

        void WalkUpdate()
        {
            bool busy = Tools.MenuOpen || WristMenu.IsOpen;
            // Click the game to grab the mouse; Esc lets go.
            if (Keys.MouseDown(0) && Cursor.lockState != CursorLockMode.Locked) Cursor.lockState = CursorLockMode.Locked;
            if (Keys.Down(KeyCode.Escape)) Cursor.lockState = CursorLockMode.None;

            Vector2 look = Controls.TakeLook();
            if (Driving) _rideYaw += look.x; else transform.Rotate(0, look.x, 0, Space.World);
            _pitch = Mathf.Clamp(_pitch - look.y, -86f, 86f);
            // Eyes glide to the right height when you turn into something.
            _head.localPosition = new Vector3(0, Mathf.MoveTowards(_head.localPosition.y, Eye, Time.deltaTime * 4f), 0);
            _head.localRotation = Quaternion.Euler(_pitch, 0, 0);

            Vector2 move = Controls.Move;
            if (busy) move = Vector2.zero;
            bool fly = Dead || Flying || Sea.Wet;
            float speed = (Controls.Run ? 6.8f : 4.4f) * SpeedScale * Pace;
            Vector3 wish = Frozen ? Vector3.zero : (fly ? _head : transform).TransformDirection(new Vector3(move.x, 0, move.y)) * speed;
            if (Driving) { RideHands(); return; }
            if (Captive) { Hands(false, Vector3.zero); return; }
            var v = Body.linearVelocity;
            bool grounded = Grounded();
            if (Armless && !fly && move.sqrMagnitude > 0.05f && _tellArms < Time.time) { _tellArms = Time.time + 4f; Game.Instance.ShowHud("You can't move without arms!\nThey grow back in a bit", 2f); }
            float control = grounded || fly ? 12f : 3f;
            float stop = control * Mathf.Max(speed, 2f) * Time.deltaTime; // no arms means no speed, but you still come to a stop
            v.x = Mathf.MoveTowards(v.x, wish.x, stop);
            v.z = Mathf.MoveTowards(v.z, wish.z, stop);
            if (fly) v.y = Mathf.MoveTowards(v.y, wish.y + ((Controls.JumpHeld ? 1 : 0) - (Controls.Down ? 1 : 0)) * speed, 40f * Time.deltaTime);
            else
            {
                _jumpCooldown -= Time.deltaTime;
                if (Controls.Jump && !Frozen && !Armless && _jumpCooldown <= 0f)
                {
                    // Monkeys climb: jump against a wall to hop up it.
                    RaycastHit wall;
                    bool climb = !grounded && Physics.SphereCast(_head.position + Vector3.down * 0.4f, 0.15f, transform.forward, out wall, 0.6f, Layers.WorldMask, QueryTriggerInteraction.Ignore);
                    if (grounded || climb)
                    {
                        v.y = 5.4f * Mathf.Sqrt(Mathf.Max(1f, _monster != null ? SpeedScale : 1f));
                        _jumpCooldown = 0.28f;
                        Sfx.Play(Sfx.Step, HeadPosition, 0.4f);
                    }
                }
            }
            Body.linearVelocity = v;
            Hands(grounded, v);
        }
        float _tellArms;

        void Hands(bool grounded, Vector3 v)
        {
            // Hands: swinging while you walk, out in front when you hold something.
            _punch = Mathf.MoveTowards(_punch, 0f, Time.deltaTime * 4.5f);
            float swing = grounded ? Mathf.Sin(Time.time * 9f) * Mathf.Min(1f, new Vector2(v.x, v.z).magnitude * 0.2f) : 0f;
            float jab = Mathf.Sin(_punch * Mathf.PI) * 0.4f;
            bool holding = RightGrab.Holding, tool = Tools.Current != ToolKind.Hands;
            Vector3 l = new Vector3(-0.24f, -0.27f + Mathf.Abs(swing) * 0.02f, 0.4f + swing * 0.06f);
            Vector3 r = holding ? new Vector3(0.14f, -0.2f, 0.62f) : tool ? new Vector3(0.2f, -0.2f, 0.4f) : new Vector3(0.24f, -0.27f + Mathf.Abs(swing) * 0.02f, 0.4f - swing * 0.06f);
            if (Tools.OnStick) { r = new Vector3(0.24f, -0.24f + jab * 0.4f, 0.42f + jab * 0.4f); }
            else r += new Vector3(-jab * 0.35f, jab * 0.25f, jab);
            if (_monster != null)
            {
                // Big arms need more room in front of your face, small ones less. They reach for things: monsters don't put their hands away.
                float k = Mathf.Lerp(1f, _monster.HandSize, 0.72f);
                l = new Vector3(l.x * k, l.y * Mathf.Lerp(1f, k, 0.75f), l.z * k);
                r = new Vector3(r.x * k, r.y * Mathf.Lerp(1f, k, 0.75f), r.z * k);
            }
            _left.position = _head.TransformPoint(l);
            _right.position = _head.TransformPoint(r);
            Quaternion rest = _head.rotation * Quaternion.Euler(12f, 0, 0);
            _left.rotation = rest * Quaternion.Euler(0, 14f, 0);
            if (Tools.OnStick) _right.rotation = Fist.HandForStick(_head.rotation * Quaternion.Euler(-12f + Mathf.Sin(_punch * Mathf.PI) * 75f, 0, 0), false);
            else if (tool) _right.rotation = Fist.HandFor(_head.rotation * Quaternion.Euler(-Tools.Kick * 14f, 0, 0), false);
            else _right.rotation = rest * Quaternion.Euler(0, -14f, 0);
            LeftFist = false;
            RightFist = tool || holding || _punch > 0.05f;
            LeftCurl = Curl.Open;
            RightCurl = Tools.OnStick ? Curl.OnHandle : tool ? Curl.OnGun(Controls.UseHeld ? 1f : 0f) : RightFist ? Curl.Fist : Curl.Open;
        }

        /// <summary>PC: throw a punch with the right hand (catching, poking, hitting).</summary>
        public void Punch() => _punch = 1f;
        /// <summary>PC: tugging at something that won't come off yet.</summary>
        public void Struggle() => _punch = Mathf.Max(_punch, 0.55f + Mathf.Sin(Time.time * 38f) * 0.25f);
        public void DevPitch(float pitch) => _pitch = Mathf.Clamp(pitch, -86f, 86f);

        // ---------------------------------------------------------------- hands

        void LateUpdate()
        {
            if (!ReferenceEquals(Car, null)) FollowCar();
            if (Captive) FollowFist();
            if (InVR) Steady();
            PlaceHands(true);
            LeftGrab.Tick();
            RightGrab.Tick();
            Tools.PlaceTool();
        }

        /// <summary>The headset gives a fresher pose right before each frame is drawn: use it, or your hands trail behind.</summary>
        void JustBeforeDrawing()
        {
            if (!InVR || _head == null) return;
            ReadTracking();
            PlaceHands(false);
            Tools.PlaceTool();
        }

        void PlaceHands(bool step)
        {
            Vector3 l = _left.position, r = _right.position;
            Quaternion lr = _left.rotation, rr = _right.rotation;
            if (InVR)
            {
                if (step)
                {
                    LeftFist = XRInputs.Grip(XRNode.LeftHand) > 0.5f && !Fine(true) || Tools.HandBusy(XRNode.LeftHand);
                    RightFist = XRInputs.Grip(XRNode.RightHand) > 0.5f && !Fine(false) || Tools.HandBusy(XRNode.RightHand);
                    LeftCurl = Fingers(XRNode.LeftHand);
                    RightCurl = Fingers(XRNode.RightHand);
                }
                l = OnSurface(Mover.LeftTouching, Mover.LeftHand, Mover.LeftNormal, _left, LeftFist, step, ref _leftLay, ref lr);
                r = OnSurface(Mover.RightTouching, Mover.RightHand, Mover.RightNormal, _right, RightFist, step, ref _rightLay, ref rr);
                OnRim(true, _gripL, ref l);
                OnRim(false, _gripR, ref r);
                // The hand with a gun or a pickaxe in it closes around that.
                if (Tools.HandBusy(XRNode.LeftHand)) lr = Holding(XRNode.LeftHand);
                if (Tools.HandBusy(XRNode.RightHand)) rr = Holding(XRNode.RightHand);
            }
            if (InVR && Tools.Braced)
            {
                // The other hand holds the barrel, wherever that is.
                if (Tools.Left) { r = Tools.Fore(l, lr); RightCurl = Curl.OnHandle; } else { l = Tools.Fore(r, rr); LeftCurl = Curl.OnHandle; }
            }
            Avatar.Pose(_head.position, _head.rotation, l, lr, r, rr, LeftCurl, RightCurl);
        }

        /// <summary>Where your real hand is, before it was put on a wall or a barrel.</summary>
        public Vector3 RealHand(bool left) => (left ? _left : _right).position;

        Quaternion Holding(XRNode node)
        {
            bool left = node == XRNode.LeftHand;
            return Tools.OnStick ? Fist.HandForStick(_tracking.rotation * XRInputs.ToolRotation(node), left) : Fist.HandFor(Tools.Braced && node == Tools.Node ? _steady : _tracking.rotation * XRInputs.AimRotation(node), left);
        }

        readonly int[] _fine = { -9, -9 };
        /// <summary>This hand is over something small (keys): its fingers only dip instead of closing, and it doesn't make a fist.</summary>
        public void Delicate(bool left) => _fine[left ? 0 : 1] = Time.frameCount;
        readonly int[] _point = { -9, -9 };
        /// <summary>The same with one finger: the first one points, the others are out of the way.</summary>
        public void Pointing(bool left) { Delicate(left); _point[left ? 0 : 1] = Time.frameCount; }
        bool Fine(bool left) => Time.frameCount - _fine[left ? 0 : 1] < 4;
        /// <summary>This hand can press little things with its fingers.</summary>
        public bool Dabs(bool left) => InVR && !Dead && Avatar.Has(left ? BodyPart.LeftHand : BodyPart.RightHand) && Avatar.Has(left ? BodyPart.LeftArm : BodyPart.RightArm) && !Tools.HandBusy(left ? XRNode.LeftHand : XRNode.RightHand);
        public Vector3 Fingertip(bool left, int finger) => Avatar.Fingertip(left, finger);

        /// <summary>Three fingers, three buttons: the trigger closes the first, the grip the second, A (or X) the thumb.</summary>
        Curl Fingers(XRNode node) => Tools.HandBusy(node) ? Tools.OnStick ? Curl.OnHandle : Curl.OnGun(XRInputs.Trigger(node))
            : Time.frameCount - _point[node == XRNode.LeftHand ? 0 : 1] < 4 ? new Curl(Mathf.Lerp(0.02f, 0.4f, XRInputs.Trigger(node)), 0.92f, 0.75f)
            : Fine(node == XRNode.LeftHand) ? new Curl(Mathf.Lerp(0.02f, 0.4f, XRInputs.Trigger(node)), Mathf.Lerp(0.02f, 0.4f, XRInputs.Grip(node)), XRInputs.Primary(node) ? 0.45f : 0f)
            : new Curl(Mathf.Lerp(0.06f, 1f, XRInputs.Trigger(node)), Mathf.Lerp(0.08f, 1f, XRInputs.Grip(node)), XRInputs.Primary(node) ? 1f : 0.05f);

        /// <summary>In the air a hand is exactly where yours is. On a surface it rests its palm on it.</summary>
        Vector3 OnSurface(bool touching, Vector3 stopped, Vector3 normal, Transform tracked, bool fist, bool step, ref Quaternion lay, ref Quaternion rot)
        {
            Quaternion want = Quaternion.identity;
            if (touching && !fist && Vector3.Angle(rot * Vector3.up, normal) < 80f) want = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(rot * Vector3.up, normal), 0.8f);
            if (step) lay = Quaternion.Slerp(lay, want, 1f - Mathf.Exp(-22f * Time.deltaTime));
            rot = lay * rot;
            return touching ? stopped - normal * HandLift : Mover.CurrentHand(tracked);
        }

        void ReadTracking()
        {
            if (XRInputs.HasEverTracked(XRNode.CenterEye))
            {
                _head.localPosition = XRInputs.Position(XRNode.CenterEye);
                _head.localRotation = XRInputs.Rotation(XRNode.CenterEye);
            }
            Track(XRNode.LeftHand, _left);
            Track(XRNode.RightHand, _right);
        }

        void Track(XRNode node, Transform hand)
        {
            if (!XRInputs.HasEverTracked(node)) return;
            Vector3 p = XRInputs.Position(node);
            Quaternion q = XRInputs.HandRotation(node);
            // The grip pose is the middle of your fist; our hand's origin is its palm, which is right there.
            float reach = (_monster != null ? _monster.Reach : 1f);
            if (reach != 1f) p = _head.localPosition + (p - _head.localPosition) * reach;
            hand.localPosition = p;
            hand.localRotation = q;
        }

        // ---------------------------------------------------------------- driving

        /// <summary>The host gave you a seat (or, with -1, says you're out).</summary>
        public void Ride(Car car, int seat)
        {
            if (seat < 0 || car == null) { LeaveCar(true); return; }
            LeaveCar(false);
            Car = car;
            LeftGrab.Drop();
            RightGrab.Drop();
            Tools.Holster(); // both hands free: the trigger is the gas. As a passenger you can take a gun out while you ride, as the driver only with your left hand.
            Solid(false);
            _rideHead = InVR ? _head.localPosition * Size : new Vector3(0, Eye, 0);
            _rideYaw = InVR ? -_head.localEulerAngles.y : 0f;
            _pitch = 0f;
            _wheel = 0f;
            _gripL = _gripR = null;
            FollowCar();
            Physics.SyncTransforms();
            _liftL = _liftR = 0f;
            Game.Instance.ShowHud(InVR ? "Hold the reins to steer (or use the left stick)\nRight trigger: go   Left trigger: stop\nB: get off" : "W A S D rides\nF or Space: get off", 4f);
        }

        /// <summary>Thrown off.</summary>
        public void Thrown(Vector3 way)
        {
            if (ReferenceEquals(Car, null)) return;
            LeaveCar(false);
            Body.linearVelocity = way;
            _stun = Mathf.Max(_stun, 0.25f);
            Buzz(0.8f, 0.2f);
        }

        /// <summary>Your body doesn't bump into anything while you sit in a car.</summary>
        void Solid(bool on)
        {
            if (!on) Body.linearVelocity = Vector3.zero;
            Body.isKinematic = !on;
            _bodyCollider.enabled = _headCollider.enabled = on && !Dead;
            Mover.enabled = on && InVR;
            Mover.Snap();
        }

        /// <summary><paramref name="stand"/>: put your feet down next to the horse.</summary>
        void LeaveCar(bool stand)
        {
            if (ReferenceEquals(Car, null)) return;
            var car = Car;
            Car = null;
            _outAt = Time.time;
            _gripL = _gripR = null;
            Solid(true);
            if (!stand) return;
            float yaw = _head.eulerAngles.y;
            Teleport(car != null ? car.Beside() : _head.position + Vector3.down * 0.9f, yaw, true);
        }

        void RideUpdate()
        {
            if (Car == null) { LeaveCar(true); return; } // it's gone
            bool exit = InVR ? _out.Pressed(XRInputs.Secondary(XRNode.RightHand)) : (Controls.Jump || Controls.Grab) && !Tools.MenuOpen;
            if (exit) { Car.AskOut(); return; }
            float steer, gas, brake, lift = 0f;
            if (InVR)
            {
                // First sit where the car is now: hands are measured against the wheel, and at speed one frame is a long way.
                FollowCar();
                Vector2 st = XRInputs.Stick(XRNode.LeftHand);
                float turned = 0f;
                int hands = Hold(true, ref _gripL, ref turned) + Hold(false, ref _gripR, ref turned);
                bool a = XRInputs.Primary(XRNode.RightHand) && !Tools.HandBusy(XRNode.RightHand);
                if (Mathf.Abs(st.x) > 0.2f) _wheel = Mathf.MoveTowards(_wheel, st.x * Car.Lock, 300f * Time.deltaTime);
                else if (hands > 0) _wheel = Mathf.Clamp(_wheel + turned / hands, -Car.Lock, Car.Lock);
                else _wheel = Mathf.MoveTowards(_wheel, 0f, 300f * Time.deltaTime);
                steer = _wheel / Car.Lock;
                gas = Mathf.Max(Tools.HandBusy(XRNode.RightHand) ? 0f : XRInputs.Trigger(XRNode.RightHand), st.y);
                brake = Mathf.Max(Tools.HandBusy(XRNode.LeftHand) ? 0f : XRInputs.Trigger(XRNode.LeftHand), -st.y);
                lift = a ? 0.8f : hands > 0 ? (_liftL + _liftR) / hands : 0f;
                if (gas < 0.12f) gas = 0f;
                if (brake < 0.12f) brake = 0f;
            }
            else
            {
                Vector2 m = Tools.MenuOpen ? Vector2.zero : Controls.Move;
                _wheel = Mathf.MoveTowards(_wheel, m.x * Car.Lock, (Mathf.Abs(m.x) > 0.05f ? 190f : 300f) * Time.deltaTime);
                steer = _wheel / Car.Lock;
                gas = Mathf.Clamp01(m.y * 1.2f);
                brake = Mathf.Clamp01(-m.y * 1.2f);
                if (Controls.AbilityHeld) lift = 1f;
            }
            var now = new Vector3(steer, gas, brake);
            _steerSent += Time.deltaTime;
            if (_steerSent < (Game.Instance.IsHost ? 0f : 0.066f) || (now - _steered).sqrMagnitude < 0.0004f && Mathf.Abs(lift - _lifted) < 0.02f && _steerSent < 0.25f) return;
            _steerSent = 0f;
            _steered = now;
            _lifted = lift;
            Game.Instance.Do(new NetAct { Kind = ActKind.Steer, A = Car.Thing.Id, P = Num.N(now), F = lift });
        }


        float _lifted, _liftL, _liftR;

        /// <summary>Where your real hand is, whatever the hand you see is doing.</summary>
        Vector3 TrueHand(bool left) => Mover.CurrentHand(left ? _left : _right);
        public bool OnWheel(bool left, float more = 0f) => Car != null && (TrueHand(left) - Car.WheelCentre).sqrMagnitude < (Car.Reach + more) * (Car.Reach + more);

        float _lowL, _lowR, _topL, _topR;
        /// <summary>A hand on the steering wheel turns it.</summary>
        int Hold(bool left, ref Vector3? grip, ref float turned)
        {
            var node = left ? XRNode.LeftHand : XRNode.RightHand;
            bool on = XRInputs.Grip(node) > 0.4f && !Tools.HandBusy(node) && (grip.HasValue ? (TrueHand(left) - Car.WheelCentre).sqrMagnitude < (Car.Reach + 0.24f) * (Car.Reach + 0.24f) : OnWheel(left));
            if (!on) { grip = null; if (left) _liftL = 0f; else _liftR = 0f; return 0; }
            // Pulling the handlebars up: measured from you, because the bike comes up with them.
            float high = transform.InverseTransformPoint(TrueHand(left)).y;
            if (!grip.HasValue) { if (left) _lowL = _topL = high; else _lowR = _topR = high; }
            // Up is up and down is down, as far as you move them. Pushed below where you took hold of them, that's the new bottom:
            // the next wheelie starts from there.
            // The bike came up under your hands, so what counts is how far you push from where they were highest.
            float top = Mathf.Max(left ? _topL : _topR, high);
            if (top - high > 0.12f) { top = high; if (left) _lowL = high + 0.07f; else _lowR = high + 0.07f; }
            if (left) _topL = top; else _topR = top;
            float low = left ? _lowL : _lowR, moved = high - low, up = moved > 0f ? Mathf.Clamp01((moved - 0.03f) / 0.13f) : -Mathf.Clamp01((-moved - 0.02f) / 0.05f);
            if (moved < -0.07f) { if (left) _lowL = high + 0.07f; else _lowR = high + 0.07f; }
            if (left) _liftL = up; else _liftR = up;
            // Seen from the car, or the wheel would turn when the car does.
            Vector3 n = Car.transform.InverseTransformDirection(Car.WheelNormal);
            Vector3 now = Vector3.ProjectOnPlane(Car.transform.InverseTransformPoint(TrueHand(left)) - Car.transform.InverseTransformPoint(Car.WheelCentre), n);
            if (now.sqrMagnitude < 0.0016f) return 1;
            if (grip.HasValue) turned += Vector3.SignedAngle(grip.Value, now, n);
            else XRInputs.Buzz(node, 0.4f, 0.05f);
            grip = now;
            return 1;
        }

        /// <summary>A hand that holds the wheel is drawn on its rim.</summary>
        void OnRim(bool left, Vector3? grip, ref Vector3 at)
        {
            if (Car == null) return;
            if (!grip.HasValue) return;
            at = Car.WheelCentre + Car.transform.TransformDirection(grip.Value.normalized) * Car.RimSize;
        }

        /// <summary>Stay in your seat. In VR you can lean around in it.</summary>
        void FollowCar()
        {
            if (Car == null) return;
            transform.rotation = Quaternion.Euler(0, Car.Yaw + _rideYaw, 0);
            transform.position = Car.Eye - transform.rotation * _rideHead;
            if (!InVR) RideHands();
        }

        /// <summary>PC and phone: hands on the wheel, or on your knees.</summary>
        void RideHands()
        {
            if (Car == null) return;
            bool tool = Tools.Current != ToolKind.Hands;
            Vector3 at;
            Quaternion rot;
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                var hand = i == 0 ? _left : _right;
                Car.Rim(side, out at, out rot);
                hand.SetPositionAndRotation(at, rot);
            }
            if (tool)
            {
                _right.position = _head.TransformPoint(new Vector3(0.2f, -0.2f, 0.4f));
                _right.rotation = Tools.OnStick ? Fist.HandForStick(_head.rotation * Quaternion.Euler(-12f, 0, 0), false) : Fist.HandFor(_head.rotation * Quaternion.Euler(-Tools.Kick * 14f, 0, 0), false);
            }
            LeftFist = RightFist = true;
            LeftCurl = new Curl(0.8f, 0.8f, 0.7f);
            RightCurl = Tools.OnStick ? Curl.OnHandle : tool ? Curl.OnGun(Controls.UseHeld ? 1f : 0f) : LeftCurl;
        }

        // ---------------------------------------------------------------- in a monster's fist

        int _captor = -1;
        bool _captorLeft;
        /// <summary>A monster has you. You can look around and flail, and that's it.</summary>
        public bool Captive => _captor >= 0 || _perched;

        /// <summary>The host: this one has got you, in that hand. Or, with -1, it let you go: <paramref name="push"/>.</summary>
        public void Seized(int by, bool left, Vector3 push)
        {
            if (_perched) Unperch(Vector3.zero);
            if (by < 0)
            {
                if (_captor < 0) return;
                _captor = -1;
                Solid(true);
                Vector3 back;
                // Squeezed into a wall? Then back to the last good place.
                if (!Dead && Physics.CheckSphere(HeadPosition, 0.1f, Layers.WorldMask, QueryTriggerInteraction.Ignore) && LastStood(out back)) Teleport(back, _head.eulerAngles.y);
                else Push(push);
                return;
            }
            LeaveCar(false);
            LeftGrab.Drop();
            RightGrab.Drop();
            _captor = by;
            _captorLeft = left;
            Solid(false);
            Buzz(1f, 0.6f);
        }

        // ---------------------------------------------------------------- sitting in something that hangs

        bool _perched;
        Vector3 _perchHead, _perchAt;

        /// <summary>You sit here now (your eyes are here). Whoever you sit in moves you: <see cref="Perched"/>.</summary>
        public void Perch(Vector3 eyes)
        {
            LeaveCar(false);
            LeftGrab.Drop();
            RightGrab.Drop();
            _perched = true;
            _perchHead = _head.localPosition;
            _perchAt = eyes;
            Solid(false);
            Buzz(0.5f, 0.1f);
        }

        /// <summary>Every frame: your seat is here. False = you're not sitting any more. <paramref name="lean"/>: which way you lean, -1 to 1, in the world.</summary>
        public bool Perched(Vector3 eyes, out Vector2 lean)
        {
            lean = Vector2.zero;
            if (!_perched || Dead || !InVR) return false;
            _perchAt = eyes;
            Vector3 off = transform.rotation * (_head.localPosition - _perchHead) * Size;
            lean = new Vector2(off.x, off.z) / 0.16f;
            Vector2 st = XRInputs.Stick(XRNode.LeftHand);
            if (st.magnitude > 0.25f) { Vector3 way = Quaternion.Euler(0, _head.eulerAngles.y, 0) * new Vector3(st.x, 0, st.y); lean += new Vector2(way.x, way.z); }
            lean = Vector2.ClampMagnitude(lean, 1f);
            return true;
        }

        public void Unperch(Vector3 way)
        {
            if (!_perched) return;
            _perched = false;
            Solid(true);
            Vector3 back;
            if (!Dead && Physics.CheckSphere(HeadPosition, 0.1f, Layers.WorldMask, QueryTriggerInteraction.Ignore) && LastStood(out back)) Teleport(back, _head.eulerAngles.y);
            else Push(way);
        }

        /// <summary>Where your head and hands are.</summary>
        public struct Whole { public Vector3 Head, Left, Right; public Quaternion HeadRot, LeftRot, RightRot; }

        /// <summary>What everybody else sees of you.</summary>
        public Whole Shown => new Whole
        {
            Head = HeadPosition, HeadRot = Camera.transform.rotation, Left = LeftHandVisual.position, LeftRot = LeftHandVisual.rotation,
            Right = RightHandVisual.position, RightRot = RightHandVisual.rotation,
        };

        void FollowFist()
        {
            if (_perched)
            {
                if (Dead) Unperch(Vector3.zero);
                else transform.position = _perchAt - transform.rotation * (_perchHead * Size);
                return;
            }
            var av = Game.Instance.AvatarOf(_captor);
            if (av == null || Dead) { Seized(-1, false, Vector3.zero); return; }
            Vector3 to = (_captorLeft ? av.LeftHand : av.RightHand).position + Grabber.ChestToEyes;
            transform.position += (to - _head.position) * (1f - Mathf.Exp(-16f * Time.deltaTime));
        }

        // ---------------------------------------------------------------- orders

        Vector3 _lastFeet;

        /// <summary>First tracking after putting the headset on: drop to the floor instead of falling from eye height.</summary>
        void Settle()
        {
            Vector3 p = _head.position;
            transform.position += Vector3.up * (_lastFeet.y + Belly + 0.08f - p.y);
            Physics.SyncTransforms();
            LiftHands(_lastFeet.y);
            Mover.Snap();
        }

        /// <summary>
        /// Arms hang lower than a belly. Put down on your belly, your hands would be in the ground and stay under it:
        /// so you start up on your hands instead.
        /// </summary>
        void LiftHands(float? floor = null)
        {
            if (!InVR || Dead || Driving || Captive) return;
            RaycastHit under;
            if (!floor.HasValue) { if (!Mover.Floor(out under)) return; floor = under.point.y; }
            Mover.Rise(Mover.HandsBelow(floor.Value));
            Body.position = transform.position;
        }

        Vector3 _air;
        bool _hasAir;

        /// <summary>
        /// A cave is one thin skin of rock with nothing behind it. However you got through (fast, flying, or with your real head in the
        /// wall), you're back where you still had air around you.
        /// </summary>
        void OutOfRock()
        {
            var map = Game.Instance != null ? Game.Instance.Map : null;
            if (map == null || Dead || Driving) { _hasAir = false; return; }
            Vector3 head = HeadPosition;
            if (!map.InRock(head)) { _air = head; _hasAir = true; return; }
            if (!_hasAir || (_air - head).sqrMagnitude > 25f) { Game.Instance.Fell(); return; }
            transform.position += _air - head;
            Body.position = transform.position;
            Body.linearVelocity = Vector3.zero;
            Physics.SyncTransforms();
            PlaceBody();
            Mover.Snap();
        }

        // Where you last stood on something real. Should you ever fall out of the map, that's where you go back to.
        Vector3 _stood;
        float _standing;
        bool _hasStood;

        void Remember(float dt)
        {
            if (Dead || Frozen || Driving || Captive || Flying || !Grounded()) { _standing = 0f; return; }
            _standing += dt;
            if (_standing < 0.35f) return;
            _standing = 0f;
            Vector3 at, feet = (InVR ? HeadPosition + Vector3.down * Belly : transform.position) + Vector3.up * 0.1f;
            if (!GameMap.NavPoint(feet, 1.2f, out at) || Mathf.Abs(at.y - feet.y) > 0.6f) return;
            _stood = at;
            _hasStood = true;
        }

        /// <summary>The last place you stood in this map, if there is one.</summary>
        public bool LastStood(out Vector3 at) { at = _stood; return _hasStood; }

        /// <summary>Move so you stand (or sit on your belly, in VR) at <paramref name="feet"/>, looking along <paramref name="yaw"/>.</summary>
        public void Teleport(Vector3 feet, float yaw, bool keepHolding = false)
        {
            if (Car != null) Car.AskOut();
            LeaveCar(false);
            Seized(-1, false, Vector3.zero);
            if (!keepHolding) { LeftGrab.Drop(); RightGrab.Drop(); }
            float headYaw = InVR ? _head.localEulerAngles.y : 0f;
            transform.rotation = Quaternion.Euler(0, yaw - headYaw, 0);
            _pitch = 0f;
            Vector3 headOffset = _head.position - transform.position;
            transform.position = InVR ? feet + Vector3.up * (Belly + 0.08f) - headOffset : feet + Vector3.up * 0.06f;
            _lastFeet = feet;
            Body.position = transform.position;
            Body.linearVelocity = Vector3.zero;
            Physics.SyncTransforms();
            LiftHands(feet.y);
            PlaceBody();
            Mover.Snap();
        }

        /// <summary>Everything about you moves along with a lift: what you hold, how you stand, your hands.</summary>
        public void Shift(System.Func<Vector3, Vector3> to, float turn)
        {
            LeftGrab.Drop();
            RightGrab.Drop();
            transform.position = to(transform.position);
            transform.rotation = Quaternion.Euler(0, turn, 0) * transform.rotation;
            _lastFeet = to(_lastFeet);
            Body.position = transform.position;
            Body.rotation = transform.rotation;
            Physics.SyncTransforms();
            PlaceBody();
            Mover.Snap();
        }

        public void SetDead(bool dead)
        {
            if (Dead == dead) return;
            Dead = dead;
            LeftGrab.Drop();
            RightGrab.Drop();
            LeaveCar(false);
            Seized(-1, false, Vector3.zero);
            Tools.Holster();
            _bodyCollider.enabled = _headCollider.enabled = !dead;
            if (!dead) Avatar.Heal();
            Mover.Snap();
        }

        public void Push(Vector3 velocity)
        {
            if (Body.isKinematic) return;
            Body.linearVelocity += velocity;
            Mover.Snap();
        }

        public void Buzz(float strength, float seconds)
        {
            XRInputs.Buzz(XRNode.LeftHand, strength, seconds);
            XRInputs.Buzz(XRNode.RightHand, strength, seconds);
        }
    }
}
