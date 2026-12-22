using UnityEngine;
using UnityEngine.XR;
using Boscis.Core;

namespace Boscis
{
    /// <summary>Cheats from the lab's mod menu.</summary>
    public static class Mods
    {
        public static bool Fly, Speed, LowGravity, Invincible;
        public static void Reset() { Fly = Speed = LowGravity = Invincible = false; }
    }

    /// <summary>
    /// You. In VR: Gorilla Tag arm movement, your hands exactly where your real hands are. On PC and phones: ordinary walking.
    /// Owns the camera, your monkey (you see your arms, mirrors show the rest), grabbing, tools, guns and abilities.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class PlayerRig : MonoBehaviour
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
        public AbilityClock Ability { get; private set; }
        public bool AbilitiesOn { get; set; }
        public bool InVR { get; private set; }
        public bool Dead { get; private set; }
        /// <summary>Can't walk (countdowns, waiting for your turn).</summary>
        public bool Frozen { get => Mover.Frozen; set => Mover.Frozen = value; }
        public MonsterKind? AsMonster => Avatar.AsMonster;
        /// <summary>1 = normal. The mode sets it for monsters.</summary>
        public float SpeedScale { get; set; } = 1f;
        /// <summary>The Swarm flies.</summary>
        public bool Flying { get; set; }
        public Vector3 HeadPosition => Camera.transform.position;
        public Vector3 BodyPosition => Camera.transform.position + Vector3.down * 0.32f;
        public Vector3 HandVelocity(bool left) => left ? LeftGrab.Velocity : RightGrab.Velocity;
        public bool LeftFist { get; private set; }
        public bool RightFist { get; private set; }

        /// <summary>What you're aiming at: from your eyes on PC and phone, along the gun in VR.</summary>
        public Ray AimRay => InVR
            ? new Ray(RightHandVisual.position + _tracking.rotation * XRInputs.AimRotation(XRNode.RightHand) * new Vector3(0, 0.05f, 0.1f), _tracking.rotation * XRInputs.AimRotation(XRNode.RightHand) * Vector3.forward)
            : new Ray(Camera.transform.position, Camera.transform.forward);

        const float DesktopEye = 0.95f;       // monkey-height eyes on PC
        /// <summary>In VR your belly rests on the floor this far under your eyes, so the ground is in easy reach.</summary>
        const float VRBelly = 0.6f;
        const float LongArmReach = 1.35f;
        const float HandLift = 0.03f;         // the mover keeps hands 5 cm off surfaces; the palm model needs only 2

        Transform _tracking, _head, _left, _right;
        CapsuleCollider _bodyCollider;
        SphereCollider _headCollider;
        bool _hadTracking, _turned;
        float _pitch, _punch, _jumpCooldown, _punchReady;
        readonly ButtonEdge _abilityButton = new ButtonEdge();
        Quaternion _leftLay = Quaternion.identity, _rightLay = Quaternion.identity;
        TextMesh _crosshair;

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
            Mover.Init(Body, _headCollider, _left, _right);

            Avatar = MonkeyAvatar.Create(transform, true, Layers.Player);
            LeftGrab = LeftHandVisual.gameObject.AddComponent<Grabber>();
            LeftGrab.Init(XRNode.LeftHand, this);
            RightGrab = RightHandVisual.gameObject.AddComponent<Grabber>();
            RightGrab.Init(XRNode.RightHand, this);
            Ability = new AbilityClock((Ability)Mathf.Clamp(Save.Data.Ability, 0, 3));
            Tools = gameObject.AddComponent<ToolBelt>();
            Tools.Init(this);

            _crosshair = Make.Text(_head, "+", new Vector3(0, 0, 0.6f), 0.025f, new Color(1, 1, 1, 0.85f));
            _crosshair.gameObject.layer = Layers.HudOnly;
            Make.AlwaysOnTop(_crosshair);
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

        /// <summary>Colour, hat and glasses from your save.</summary>
        public void ApplyLook()
        {
            var d = Save.Data;
            Page.PadButton("rip", d.SelfRip);
            Avatar.SetLook(Save.PlayerColor, d.Hat, d.Face, d.Vip);
            Avatar.OwnLayers(Layers.MirrorOnly, Layers.Player);
            if (!Ability.Active) Ability.Ability = (Ability)Mathf.Clamp(d.Ability, 0, 3);
        }

        // ---------------------------------------------------------------- update

        void Update()
        {
            Controls.NewFrame(InVR ? null : Camera);
            bool vr = XRInputs.VRActive;
            if (vr != InVR) SwitchMode(vr);

            if (InVR)
            {
                XRInputs.EnsureFloorOrigin();
                ReadTracking();
                bool tracking = XRInputs.HasEverTracked(XRNode.CenterEye);
                if (tracking && !_hadTracking) Settle();
                _hadTracking = tracking;
                float boost = (Mods.Speed ? 1.5f : 1f) * (Using(Core.Ability.SuperSpeed) ? 1.7f : 1f) * SpeedScale;
                Mover.jumpMultiplier = 1.25f * Mathf.Sqrt(boost);
                Mover.maxJumpSpeed = 6.5f * boost;
                Turn();
            }
            else WalkUpdate();

            PlaceBody();
            _crosshair.gameObject.SetActive(!InVR && !Dead);
            Abilities();
            if (Game.Instance != null && Game.Instance.Map != null && HeadPosition.y < Game.Instance.Map.FallY) Game.Instance.Fell();
        }

        void PlaceBody()
        {
            Vector3 head = transform.InverseTransformPoint(_head.position);
            _bodyCollider.transform.localPosition = InVR ? head + Vector3.down * (VRBelly - 0.24f) : new Vector3(0, 0.42f, 0);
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

        void Abilities()
        {
            Ability.Tick(Time.deltaTime);
            bool press = InVR ? _abilityButton.Pressed(XRInputs.Primary(XRNode.RightHand)) : Controls.Ability && !Tools.MenuOpen;
            if (!press || Dead) return;
            if (!AbilitiesOn)
            {
                if (Game.Instance.Playing == GameMode.HideAndSeek) Game.Instance.Do(new NetAct { Kind = ActKind.Disguise });
                return;
            }
            if (!Ability.Use())
            {
                Game.Instance.ShowHud($"{Core.Abilities.Name(Ability.Ability)} ready in {Mathf.CeilToInt(Ability.CooldownLeft)}s", 1f);
                return;
            }
            Game.Instance.ShowHud(Core.Abilities.Name(Ability.Ability).ToUpperInvariant() + "!", 1f);
            Game.Instance.Emit(new NetAct { Kind = ActKind.Sound, A = 8, P = Num.N(HeadPosition) });
            Buzz(0.7f, 0.15f);
        }

        public bool Using(Ability a) => Ability.Active && Ability.Ability == a;

        void FixedUpdate()
        {
            bool fly = Mods.Fly || Dead || Flying;
            Body.useGravity = !fly;
            if (Mods.LowGravity && !fly) Body.AddForce(-Physics.gravity * 0.65f, ForceMode.Acceleration);
            if (Game.Instance != null && Game.Instance.Map != null && Game.Instance.Map.Gravity != 1f && !fly)
                Body.AddForce(Physics.gravity * (Game.Instance.Map.Gravity - 1f), ForceMode.Acceleration);
            if (InVR && fly)
            {
                // Point your left stick where you want to float.
                Vector2 st = XRInputs.Stick(XRNode.LeftHand);
                Body.linearVelocity = Vector3.MoveTowards(Body.linearVelocity, _head.rotation * new Vector3(st.x, 0, st.y) * 5f, 20f * Time.fixedDeltaTime);
            }
            // Stop sliding: on the ground with no hands pushing, bleed off sideways speed quickly.
            else if (InVR && Grounded() && !Mover.LeftTouching && !Mover.RightTouching)
            {
                var v = Body.linearVelocity;
                float k = Mathf.Exp(-7f * Time.fixedDeltaTime);
                Body.linearVelocity = new Vector3(v.x * k, v.y, v.z * k);
            }
        }

        public bool Grounded()
        {
            Vector3 bottom = _bodyCollider.transform.position + Vector3.down * (_bodyCollider.height * 0.5f - _bodyCollider.radius);
            return Physics.SphereCast(bottom + Vector3.up * 0.05f, _bodyCollider.radius * 0.9f, Vector3.down, out _, 0.12f, Layers.WorldMask, QueryTriggerInteraction.Ignore);
        }

        void SwitchMode(bool vr)
        {
            Vector3 feet = InVR ? _head.position + Vector3.down * VRBelly : transform.position;
            InVR = vr;
            Mover.enabled = vr;
            _bodyCollider.radius = vr ? 0.15f : 0.2f;
            _bodyCollider.height = vr ? 0.48f : 0.84f;
            _hadTracking = false;
            if (vr)
            {
                _head.localRotation = Quaternion.identity;
                Cursor.lockState = CursorLockMode.None;
                ReadTracking();
                Mover.Snap();
            }
            else
            {
                float yaw = _head.eulerAngles.y;
                transform.SetPositionAndRotation(feet + Vector3.up * 0.05f, Quaternion.Euler(0, yaw, 0));
                _head.localPosition = new Vector3(0, DesktopEye, 0);
                _head.localRotation = Quaternion.identity;
                _pitch = 0f;
            }
        }

        // ---------------------------------------------------------------- walking (PC, phone)

        void WalkUpdate()
        {
            bool busy = Tools.MenuOpen || Computer.Typing;
            // Click the game to grab the mouse; Esc lets go.
            if (!Controls.Phone && Keys.MouseDown(0) && Cursor.lockState != CursorLockMode.Locked) Cursor.lockState = CursorLockMode.Locked;
            if (Keys.Down(KeyCode.Escape)) Cursor.lockState = CursorLockMode.None;

            Vector2 look = Controls.TakeLook();
            transform.Rotate(0, look.x, 0, Space.World);
            _pitch = Mathf.Clamp(_pitch - look.y, -86f, 86f);
            _head.localPosition = new Vector3(0, DesktopEye, 0);
            _head.localRotation = Quaternion.Euler(_pitch, 0, 0);

            Vector2 move = Controls.Move;
            if (busy && !Controls.Phone) move = Vector2.zero;
            bool fly = Mods.Fly || Dead || Flying;
            float speed = (Controls.Run ? 6.8f : 4.4f) * (Mods.Speed ? 2f : 1f) * (Using(Core.Ability.SuperSpeed) ? 2.2f : 1f) * SpeedScale;
            Vector3 wish = Frozen ? Vector3.zero : (fly ? _head : transform).TransformDirection(new Vector3(move.x, 0, move.y)) * speed;
            var v = Body.linearVelocity;
            bool grounded = Grounded();
            float control = grounded || fly ? 12f : 3f;
            v.x = Mathf.MoveTowards(v.x, wish.x, control * speed * Time.deltaTime);
            v.z = Mathf.MoveTowards(v.z, wish.z, control * speed * Time.deltaTime);
            if (fly) v.y = Mathf.MoveTowards(v.y, wish.y + ((Controls.JumpHeld ? 1 : 0) - (Controls.Down ? 1 : 0)) * speed, 40f * Time.deltaTime);
            else
            {
                _jumpCooldown -= Time.deltaTime;
                if (Controls.Jump && !Frozen && _jumpCooldown <= 0f)
                {
                    // Monkeys climb: jump against a wall to hop up it.
                    RaycastHit wall;
                    bool climb = !grounded && Physics.SphereCast(_head.position + Vector3.down * 0.4f, 0.15f, transform.forward, out wall, 0.6f, Layers.WorldMask, QueryTriggerInteraction.Ignore);
                    if (grounded || climb)
                    {
                        v.y = Mods.LowGravity ? 7f : 5.4f;
                        _jumpCooldown = 0.28f;
                        Sfx.Play(Sfx.Step, HeadPosition, 0.4f);
                    }
                }
            }
            Body.linearVelocity = v;

            // Hands: swinging while you walk, out in front when you hold something.
            _punch = Mathf.MoveTowards(_punch, 0f, Time.deltaTime * 4.5f);
            float swing = grounded ? Mathf.Sin(Time.time * 9f) * Mathf.Min(1f, new Vector2(v.x, v.z).magnitude * 0.2f) : 0f;
            float jab = Mathf.Sin(_punch * Mathf.PI) * 0.4f;
            bool holding = RightGrab.Holding, tool = Tools.Current != ToolKind.Hands;
            Vector3 l = new Vector3(-0.24f, -0.27f + Mathf.Abs(swing) * 0.02f, 0.4f + swing * 0.06f);
            Vector3 r = holding ? new Vector3(0.14f, -0.2f, 0.62f) : tool ? new Vector3(0.2f, -0.2f, 0.4f) : new Vector3(0.24f, -0.27f + Mathf.Abs(swing) * 0.02f, 0.4f - swing * 0.06f);
            if (Tools.Current == ToolKind.Pickaxe) { r = new Vector3(0.24f, -0.24f + jab * 0.4f, 0.42f + jab * 0.4f); }
            else r += new Vector3(-jab * 0.35f, jab * 0.25f, jab);
            _left.position = _head.TransformPoint(l);
            _right.position = _head.TransformPoint(r);
            Quaternion rest = _head.rotation * Quaternion.Euler(12f, 0, 0);
            _left.rotation = rest * Quaternion.Euler(0, 14f, 0);
            if (Tools.Current == ToolKind.Pickaxe) _right.rotation = Fist.HandForStick(_head.rotation * Quaternion.Euler(-12f + Mathf.Sin(_punch * Mathf.PI) * 75f, 0, 0), false);
            else if (tool) _right.rotation = Fist.HandFor(_head.rotation * Quaternion.Euler(-Tools.Kick * 14f, 0, 0), false);
            else _right.rotation = rest * Quaternion.Euler(0, -14f, 0);
            LeftFist = false;
            RightFist = tool || holding || _punch > 0.05f;
        }

        /// <summary>PC: throw a punch with the right hand (catching, poking, hitting).</summary>
        public void Punch() => _punch = 1f;
        public void DevPitch(float pitch) => _pitch = Mathf.Clamp(pitch, -86f, 86f);

        // ---------------------------------------------------------------- hands

        void LateUpdate()
        {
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
                    LeftFist = XRInputs.Grip(XRNode.LeftHand) > 0.5f;
                    RightFist = XRInputs.Grip(XRNode.RightHand) > 0.5f || Tools.Current != ToolKind.Hands;
                }
                l = OnSurface(Mover.LeftTouching, Mover.LeftHand, Mover.LeftNormal, _left, LeftFist, step, ref _leftLay, ref lr);
                r = OnSurface(Mover.RightTouching, Mover.RightHand, Mover.RightNormal, _right, RightFist, step, ref _rightLay, ref rr);
            }
            Avatar.Pose(_head.position, _head.rotation, l, lr, r, rr, LeftFist, RightFist);
        }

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
            if (Save.Data.LongArms) p = _head.localPosition + (p - _head.localPosition) * LongArmReach;
            hand.localPosition = p;
            hand.localRotation = q;
        }

        // ---------------------------------------------------------------- orders

        Vector3 _lastFeet;

        /// <summary>First tracking after putting the headset on: drop to the floor instead of falling from eye height.</summary>
        void Settle()
        {
            Vector3 p = _head.position;
            transform.position += Vector3.up * (_lastFeet.y + VRBelly + 0.08f - p.y);
            Physics.SyncTransforms();
            Mover.Snap();
        }

        /// <summary>Move so you stand (or sit on your belly, in VR) at <paramref name="feet"/>, looking along <paramref name="yaw"/>.</summary>
        public void Teleport(Vector3 feet, float yaw, bool keepHolding = false)
        {
            if (!keepHolding) { LeftGrab.Drop(); RightGrab.Drop(); }
            float headYaw = InVR ? _head.localEulerAngles.y : 0f;
            transform.rotation = Quaternion.Euler(0, yaw - headYaw, 0);
            _pitch = 0f;
            Vector3 headOffset = _head.position - transform.position;
            transform.position = InVR ? feet + Vector3.up * (VRBelly + 0.08f) - headOffset : feet + Vector3.up * 0.06f;
            _lastFeet = feet;
            Body.position = transform.position;
            Body.linearVelocity = Vector3.zero;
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
            Tools.Equip(ToolKind.Hands);
            _bodyCollider.enabled = _headCollider.enabled = !dead;
            if (!dead) Avatar.Heal();
            Mover.Snap();
        }

        public void Push(Vector3 velocity)
        {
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
