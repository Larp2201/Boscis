using UnityEngine;
using UnityEngine.XR;

namespace Boscis
{
    /// <summary>Cheats from the lab's mod menu.</summary>
    public static class Mods
    {
        public static bool Fly, Speed, LowGravity, Invincible;
        public static void Reset() { Fly = Speed = LowGravity = Invincible = false; }
    }

    /// <summary>
    /// The local player. In VR: Gorilla Tag arm movement. On PC/browser: WASD + mouse.
    /// Owns the camera, the monkey body you see, the hands and arms, grabbing and tools.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class PlayerRig : MonoBehaviour
    {
        public Camera Camera { get; private set; }
        public GorillaMover Mover { get; private set; }
        public Rigidbody Body { get; private set; }
        public Transform LeftHandVisual { get; private set; }
        public Transform RightHandVisual { get; private set; }
        public Grabber LeftGrab { get; private set; }
        public Grabber RightGrab { get; private set; }
        public ToolBelt Tools { get; private set; }
        public bool InVR { get; private set; }
        public bool IsMonster { get; private set; }
        public Vector3 HeadPosition => Camera.transform.position;
        public Vector3 BodyPosition => Camera.transform.position + Vector3.down * 0.35f;
        /// <summary>Where the PC player is aiming (a ray from the middle of the screen).</summary>
        public Ray AimRay => new Ray(Camera.transform.position, Camera.transform.forward);

        const float DesktopEye = 1.05f;   // monkey-height eyes on PC
        Transform _tracking, _head, _leftTracked, _rightTracked, _bodyVisual;
        CapsuleCollider _bodyCollider;
        SphereCollider _headCollider;
        Transform _leftArm, _rightArm;
        MonkeyLook _look;
        bool _hadTracking;
        float _pitch, _punch, _jumpCooldown;
        TextMesh _crosshair;

        public static PlayerRig Create(Vector3 feet, float yaw)
        {
            var root = new GameObject("Player");
            root.layer = Layers.Player;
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

            _tracking = new GameObject("TrackingSpace").transform;
            _tracking.SetParent(transform, false);
            _head = new GameObject("Head").transform;
            _head.SetParent(_tracking, false);
            _head.localPosition = new Vector3(0, DesktopEye, 0);
            Camera = _head.gameObject.AddComponent<Camera>();
            Camera.tag = "MainCamera";
            Camera.nearClipPlane = 0.03f;
            Camera.farClipPlane = 400f;
            Camera.fieldOfView = 70f;
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.backgroundColor = new Color(0.55f, 0.78f, 0.95f);
            Camera.stereoTargetEye = StereoTargetEyeMask.Both;
            Camera.cullingMask = ~(1 << Layers.MirrorOnly); // you can't see your own body (only in mirrors)
            _head.gameObject.AddComponent<AudioListener>();
            _headCollider = _head.gameObject.AddComponent<SphereCollider>();
            _headCollider.radius = 0.15f;
            _headCollider.sharedMaterial = slippery;
            _head.gameObject.layer = Layers.Player;

            var bodyColGo = new GameObject("BodyCollider");
            bodyColGo.layer = Layers.Player;
            bodyColGo.transform.SetParent(transform, false);
            _bodyCollider = bodyColGo.AddComponent<CapsuleCollider>();
            _bodyCollider.radius = 0.2f;
            _bodyCollider.height = 0.6f;
            _bodyCollider.sharedMaterial = slippery;

            _leftTracked = new GameObject("LeftTracked").transform;
            _leftTracked.SetParent(_tracking, false);
            _leftTracked.localPosition = new Vector3(-0.25f, 0.7f, 0.3f);
            _rightTracked = new GameObject("RightTracked").transform;
            _rightTracked.SetParent(_tracking, false);
            _rightTracked.localPosition = new Vector3(0.25f, 0.7f, 0.3f);

            Mover = gameObject.AddComponent<GorillaMover>();
            Mover.Init(Body, _headCollider, _leftTracked, _rightTracked);

            // Your own monkey (with its face, hat and badge) is only drawn in mirrors: in first person you just see your hands.
            _bodyVisual = new GameObject("BodyVisual").transform;
            _bodyVisual.SetParent(transform, false);
            _look = MonkeyLook.Build(_bodyVisual, false);

            LeftHandVisual = MonkeyLook.BuildHand(transform, true).transform;
            RightHandVisual = MonkeyLook.BuildHand(transform, false).transform;
            _leftArm = MonkeyLook.BuildArm(transform).transform;
            _rightArm = MonkeyLook.BuildArm(transform).transform;
            foreach (var t in new[] { LeftHandVisual, RightHandVisual })
                Layers.SetRecursive(t.gameObject, Layers.Player);
            ApplyLook();

            LeftGrab = LeftHandVisual.gameObject.AddComponent<Grabber>();
            LeftGrab.Init(XRNode.LeftHand, this);
            RightGrab = RightHandVisual.gameObject.AddComponent<Grabber>();
            RightGrab.Init(XRNode.RightHand, this);
            Tools = gameObject.AddComponent<ToolBelt>();
            Tools.Init(this);

            _crosshair = Make.Text(_head, "+", new Vector3(0, 0, 0.6f), 0.025f, new Color(1, 1, 1, 0.8f));
            _crosshair.gameObject.layer = Layers.HudOnly;
            Make.AlwaysOnTop(_crosshair);
            Save.Profile.Changed += ApplyLook;
            Application.onBeforeRender += ReadTracking;
            InVR = !XRInputs.VRActive;
            SwitchMode(XRInputs.VRActive);
        }

        void OnDestroy()
        {
            Application.onBeforeRender -= ReadTracking;
            Save.Profile.Changed -= ApplyLook;
        }

        /// <summary>Colour, hat and glasses from your save.</summary>
        public void ApplyLook()
        {
            if (_look == null) return;
            var d = Save.Data;
            _look.Apply(Save.PlayerColor, d.Hat, d.Face, d.Vip);
            var limb = IsMonster ? Palette.Mat("Brute") : _look.FurMaterial;
            foreach (var t in new[] { LeftHandVisual, RightHandVisual, _leftArm, _rightArm })
                foreach (var r in t.GetComponentsInChildren<Renderer>()) r.sharedMaterial = limb;
            // New hats/glasses are created by Apply, so re-tag the body (and arms) as mirror-only every time.
            Layers.SetRecursive(_bodyVisual.gameObject, Layers.MirrorOnly);
            Layers.SetRecursive(_leftArm.gameObject, Layers.MirrorOnly);
            Layers.SetRecursive(_rightArm.gameObject, Layers.MirrorOnly);
        }

        // ---------------------------------------------------------------- update

        void Update()
        {
            bool vr = XRInputs.VRActive;
            if (vr != InVR) SwitchMode(vr);

            if (InVR)
            {
                XRInputs.EnsureFloorOrigin();
                ReadTracking();
                bool tracking = XRInputs.HasEverTracked(XRNode.CenterEye);
                if (tracking && !_hadTracking) Mover.Snap();
                _hadTracking = tracking;
            }
            else DesktopUpdate();

            Vector3 headLocal = transform.InverseTransformPoint(_head.position);
            _bodyCollider.transform.localPosition = headLocal + Vector3.down * 0.45f;
            _crosshair.gameObject.SetActive(!InVR);

            if (transform.position.y < -40f) Game.Instance?.Respawn();
        }

        void FixedUpdate()
        {
            Body.useGravity = !Mods.Fly;
            if (Mods.LowGravity && !Mods.Fly) Body.AddForce(-Physics.gravity * 0.65f, ForceMode.Acceleration);

            // Stop sliding: on the ground with no hands pushing, bleed off sideways speed quickly.
            if (InVR && Grounded() && !Mover.LeftTouching && !Mover.RightTouching)
            {
                var v = Body.linearVelocity;
                float k = Mathf.Exp(-7f * Time.fixedDeltaTime);
                Body.linearVelocity = new Vector3(v.x * k, v.y, v.z * k);
            }
        }

        public bool Grounded()
        {
            Vector3 bottom = _bodyCollider.transform.position + Vector3.down * (_bodyCollider.height * 0.5f - _bodyCollider.radius);
            return Physics.SphereCast(bottom + Vector3.up * 0.05f, _bodyCollider.radius * 0.9f, Vector3.down, out _, 0.15f,
                                      Layers.WorldMask, QueryTriggerInteraction.Ignore);
        }

        void SwitchMode(bool vr)
        {
            InVR = vr;
            Mover.enabled = vr;
            if (vr)
            {
                _head.localRotation = Quaternion.identity;
                Cursor.lockState = CursorLockMode.None;
                Mover.Snap();
            }
            else
            {
                _head.localPosition = new Vector3(0, DesktopEye, 0);
                _leftTracked.localPosition = new Vector3(-0.25f, 0.7f, 0.3f);
                _rightTracked.localPosition = new Vector3(0.25f, 0.7f, 0.3f);
            }
        }

        // ---------------------------------------------------------------- PC controls

        void DesktopUpdate()
        {
            bool menuOpen = Tools.MenuOpen || Computer.Typing;
            // Click the game to grab the mouse; Esc lets go.
            if (Keys.MouseDown(0) && Cursor.lockState != CursorLockMode.Locked && !menuOpen) Cursor.lockState = CursorLockMode.Locked;
            if (Keys.Down(KeyCode.Escape)) Cursor.lockState = CursorLockMode.None;
            bool locked = Cursor.lockState == CursorLockMode.Locked;

            if (locked && !menuOpen)
            {
                Vector2 m = Keys.MouseDelta() * 0.12f;
                transform.Rotate(0, m.x, 0, Space.World);
                _pitch = Mathf.Clamp(_pitch - m.y, -85f, 85f);
            }
            // Arrow keys turn and look too (works even when the browser won't capture the mouse).
            if (!Computer.Typing)
            {
                float turn = 0f, look = 0f;
                if (Keys.Held(KeyCode.LeftArrow)) turn -= 1f;
                if (Keys.Held(KeyCode.RightArrow)) turn += 1f;
                if (Keys.Held(KeyCode.UpArrow)) look -= 1f;
                if (Keys.Held(KeyCode.DownArrow)) look += 1f;
                transform.Rotate(0, turn * 110f * Time.deltaTime, 0, Space.World);
                _pitch = Mathf.Clamp(_pitch + look * 80f * Time.deltaTime, -85f, 85f);
            }
            _head.localPosition = new Vector3(0, DesktopEye, 0);
            _head.localRotation = Quaternion.Euler(_pitch, 0, 0);

            // WASD movement on the ground (or anywhere when flying).
            Vector3 input = Vector3.zero;
            if (!Computer.Typing)
            {
                if (Keys.Held(KeyCode.W)) input.z += 1;
                if (Keys.Held(KeyCode.S)) input.z -= 1;
                if (Keys.Held(KeyCode.D)) input.x += 1;
                if (Keys.Held(KeyCode.A)) input.x -= 1;
            }
            float speed = (Keys.Held(KeyCode.LeftShift) ? 7.5f : 4.5f) * (Mods.Speed ? 2f : 1f);
            Vector3 wish = transform.TransformDirection(Vector3.ClampMagnitude(input, 1f)) * speed;
            var v = Body.linearVelocity;
            bool grounded = Grounded();
            float control = grounded || Mods.Fly ? 12f : 3f;
            v.x = Mathf.MoveTowards(v.x, wish.x, control * speed * Time.deltaTime);
            v.z = Mathf.MoveTowards(v.z, wish.z, control * speed * Time.deltaTime);
            if (Mods.Fly)
            {
                float up = (Keys.Held(KeyCode.Space) ? 1 : 0) - (Keys.Held(KeyCode.LeftControl) ? 1 : 0);
                v.y = Mathf.MoveTowards(v.y, up * speed, 20f * Time.deltaTime);
            }
            else
            {
                _jumpCooldown -= Time.deltaTime;
                if (!Computer.Typing && Keys.Down(KeyCode.Space) && grounded && _jumpCooldown <= 0f)
                {
                    v.y = Mods.LowGravity ? 7f : 5.2f;
                    _jumpCooldown = 0.25f;
                }
            }
            Body.linearVelocity = v;

            // Hands sit in front of you; the right one punches forward when you click.
            _punch = Mathf.MoveTowards(_punch, 0f, Time.deltaTime * 5f);
            float bob = grounded ? Mathf.Sin(Time.time * 9f) * Mathf.Min(0.03f, new Vector2(v.x, v.z).magnitude * 0.006f) : 0f;
            _leftTracked.localPosition = new Vector3(-0.26f, DesktopEye - 0.32f + bob, 0.42f);
            _rightTracked.localPosition = new Vector3(0.26f, DesktopEye - 0.32f - bob, 0.42f + _punch * 0.35f);
            var handRot = Quaternion.Euler(_pitch * 0.5f, 0, 0);
            _leftTracked.localRotation = handRot;
            _rightTracked.localRotation = handRot;
        }

        /// <summary>Testing helper: set the PC look-up/down angle.</summary>
        public void DevPitch(float pitch) => _pitch = Mathf.Clamp(pitch, -85f, 85f);

        /// <summary>PC: throw a punch with the right hand (used for catching, poking, hitting).</summary>
        public void Punch() => _punch = 1f;

        // ---------------------------------------------------------------- visuals

        void LateUpdate()
        {
            float yaw = _head.eulerAngles.y;
            _bodyVisual.SetPositionAndRotation(_head.position, Quaternion.Euler(0, yaw, 0));

            if (InVR)
            {
                PlaceHand(LeftHandVisual, Mover.LeftHand, _tracking.rotation * XRInputs.Rotation(XRNode.LeftHand));
                PlaceHand(RightHandVisual, Mover.RightHand, _tracking.rotation * XRInputs.Rotation(XRNode.RightHand));
            }
            else
            {
                PlaceHand(LeftHandVisual, _leftTracked.position, _head.rotation);
                PlaceHand(RightHandVisual, _rightTracked.position, _head.rotation);
            }
            MonkeyLook.StretchArm(_leftArm, _bodyVisual.TransformPoint(MonkeyLook.ShoulderLeft), LeftHandVisual.position);
            MonkeyLook.StretchArm(_rightArm, _bodyVisual.TransformPoint(MonkeyLook.ShoulderRight), RightHandVisual.position);
        }

        static void PlaceHand(Transform hand, Vector3 pos, Quaternion rot)
        {
            hand.position = pos;
            hand.rotation = rot;
        }

        void ReadTracking()
        {
            if (_head == null || !InVR) return;
            if (XRInputs.HasEverTracked(XRNode.CenterEye))
            {
                _head.localPosition = XRInputs.Position(XRNode.CenterEye);
                _head.localRotation = XRInputs.Rotation(XRNode.CenterEye);
            }
            if (XRInputs.HasEverTracked(XRNode.LeftHand))
            {
                _leftTracked.localPosition = LongArm(XRInputs.Position(XRNode.LeftHand));
                _leftTracked.localRotation = XRInputs.Rotation(XRNode.LeftHand);
            }
            if (XRInputs.HasEverTracked(XRNode.RightHand))
            {
                _rightTracked.localPosition = LongArm(XRInputs.Position(XRNode.RightHand));
                _rightTracked.localRotation = XRInputs.Rotation(XRNode.RightHand);
            }
        }

        /// <summary>
        /// Long monkey arms: your hands reach <see cref="ArmReach"/> times as far from your head as your real hands do,
        /// so the floor is easy to reach without bending down.
        /// </summary>
        public const float ArmReach = 1.35f;

        Vector3 LongArm(Vector3 hand)
        {
            Vector3 head = _head.localPosition;
            return head + (hand - head) * ArmReach;
        }

        /// <summary>Move the player so their head ends up over <paramref name="feet"/>, facing <paramref name="yaw"/>.</summary>
        public void Teleport(Vector3 feet, float yaw)
        {
            LeftGrab.Drop();
            RightGrab.Drop();
            float headYaw = InVR ? _head.localEulerAngles.y : 0f;
            transform.rotation = Quaternion.Euler(0, yaw - headYaw, 0);
            _pitch = 0f;
            Vector3 headOffset = _head.position - transform.position;
            headOffset.y = 0;
            transform.position = feet - headOffset + Vector3.up * 0.1f;
            Body.linearVelocity = Vector3.zero;
            Physics.SyncTransforms();
            Mover.Snap();
        }

        /// <summary>In Be the Monster your hands go big and dark.</summary>
        public void SetMonster(bool on)
        {
            IsMonster = on;
            float s = on ? 1.7f : 1f;
            LeftHandVisual.localScale = new Vector3(-s, s, s);
            RightHandVisual.localScale = new Vector3(s, s, s);
            ApplyLook();
        }
    }
}
