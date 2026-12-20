using UnityEngine;
using UnityEngine.XR;

namespace Boscis
{
    /// <summary>
    /// The local player: XR camera, tracked hands, Gorilla movement, the monkey body you see,
    /// arms reaching to your hands, and grabbing with grip.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class PlayerRig : MonoBehaviour
    {
        public Camera Camera { get; private set; }
        public GorillaMover Mover { get; private set; }
        public Transform LeftHandVisual { get; private set; }
        public Transform RightHandVisual { get; private set; }
        public HandGrab LeftGrab { get; private set; }
        public HandGrab RightGrab { get; private set; }
        public Vector3 HeadPosition => Camera.transform.position;
        /// <summary>Roughly where your belly is (used for monsters catching you).</summary>
        public Vector3 BodyPosition => Camera.transform.position + Vector3.down * 0.35f;

        Transform _tracking, _head, _leftTracked, _rightTracked, _bodyVisual;
        CapsuleCollider _bodyCollider;
        Transform _leftArm, _rightArm;
        bool _isMonster, _hadTracking;

        public static PlayerRig Create(Vector3 position, float yaw)
        {
            var root = new GameObject("Player");
            root.layer = Layers.Player;
            root.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            var rig = root.AddComponent<PlayerRig>();
            rig.Build();
            return rig;
        }

        void Build()
        {
            var body = gameObject.AddComponent<Rigidbody>();
            body.mass = 1f;
            body.constraints = RigidbodyConstraints.FreezeRotation;
            body.interpolation = RigidbodyInterpolation.None;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.linearDamping = 0.05f;

            var slippery = new PhysicsMaterial("PlayerSlip")
            {
                dynamicFriction = 0f, staticFriction = 0f, bounciness = 0f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounceCombine = PhysicsMaterialCombine.Minimum,
            };

            _tracking = new GameObject("TrackingSpace").transform;
            _tracking.SetParent(transform, false);

            _head = new GameObject("Head").transform;
            _head.SetParent(_tracking, false);
            _head.localPosition = new Vector3(0, 1.4f, 0);
            Camera = _head.gameObject.AddComponent<Camera>();
            Camera.tag = "MainCamera";
            Camera.nearClipPlane = 0.03f;
            Camera.farClipPlane = 300f;
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.backgroundColor = new Color(0.55f, 0.78f, 0.95f);
            Camera.stereoTargetEye = StereoTargetEyeMask.Both;
            _head.gameObject.AddComponent<AudioListener>();
            var headCol = _head.gameObject.AddComponent<SphereCollider>();
            headCol.radius = 0.15f;
            headCol.sharedMaterial = slippery;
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
            _leftTracked.localPosition = new Vector3(-0.25f, 1.0f, 0.2f);
            _rightTracked = new GameObject("RightTracked").transform;
            _rightTracked.SetParent(_tracking, false);
            _rightTracked.localPosition = new Vector3(0.25f, 1.0f, 0.2f);

            Mover = gameObject.AddComponent<GorillaMover>();
            Mover.Init(body, headCol, _leftTracked, _rightTracked);

            BuildVisuals();
            Application.onBeforeRender += ReadTracking;
        }

        void BuildVisuals()
        {
            // Your own monkey: body, belly, tail. Face, eyes and nose are hidden so they don't block your view.
            var holder = new GameObject("BodyVisual").transform;
            holder.SetParent(transform, false);
            _bodyVisual = holder;
            var model = MonkeyAvatar.BuildModel(holder, null);
            if (model != null)
            {
                foreach (var r in model.GetComponentsInChildren<Renderer>())
                {
                    string n = r.gameObject.name;
                    if (n.StartsWith("Face") || n.StartsWith("Eye") || n == "Nose") r.enabled = false;
                }
                foreach (var c in model.GetComponentsInChildren<Collider>()) Destroy(c);
            }
            Layers.SetRecursive(holder.gameObject, Layers.Player);

            LeftHandVisual = MonkeyAvatar.BuildHand(transform, true).transform;
            RightHandVisual = MonkeyAvatar.BuildHand(transform, false).transform;
            _leftArm = MonkeyAvatar.BuildArm(transform).transform;
            _rightArm = MonkeyAvatar.BuildArm(transform).transform;
            Layers.SetRecursive(LeftHandVisual.gameObject, Layers.Player);
            Layers.SetRecursive(RightHandVisual.gameObject, Layers.Player);
            Layers.SetRecursive(_leftArm.gameObject, Layers.Player);
            Layers.SetRecursive(_rightArm.gameObject, Layers.Player);

            LeftGrab = LeftHandVisual.gameObject.AddComponent<HandGrab>();
            LeftGrab.Init(XRNode.LeftHand, this);
            RightGrab = RightHandVisual.gameObject.AddComponent<HandGrab>();
            RightGrab.Init(XRNode.RightHand, this);
        }

        void OnDestroy() => Application.onBeforeRender -= ReadTracking;

        void Update()
        {
            XRInputs.EnsureFloorOrigin();
            ReadTracking();

            // The first tracked frame jumps the head and hands to their real spots: don't let that fling you.
            bool tracking = XRInputs.HasEverTracked(XRNode.CenterEye);
            if (tracking && !_hadTracking) Mover.Snap();
            _hadTracking = tracking;

            // Body collider hangs under the head and turns with it.
            Vector3 headLocal = transform.InverseTransformPoint(_head.position);
            _bodyCollider.transform.localPosition = headLocal + Vector3.down * 0.45f;

            if (transform.position.y < -30f) Game.Instance?.Respawn();
        }

        void LateUpdate()
        {
            // Visual body follows the head's yaw.
            float yaw = _head.eulerAngles.y;
            _bodyVisual.SetPositionAndRotation(_head.position, Quaternion.Euler(0, yaw, 0));

            PlaceHand(LeftHandVisual, Mover.LeftHand, XRInputs.Rotation(XRNode.LeftHand));
            PlaceHand(RightHandVisual, Mover.RightHand, XRInputs.Rotation(XRNode.RightHand));
            Vector3 shoulderL = _bodyVisual.TransformPoint(MonkeyAvatar.ShoulderLeft);
            Vector3 shoulderR = _bodyVisual.TransformPoint(MonkeyAvatar.ShoulderRight);
            MonkeyAvatar.StretchArm(_leftArm, shoulderL, LeftHandVisual.position);
            MonkeyAvatar.StretchArm(_rightArm, shoulderR, RightHandVisual.position);
        }

        void PlaceHand(Transform hand, Vector3 pos, Quaternion trackingRot)
        {
            hand.position = pos;
            hand.rotation = _tracking.rotation * trackingRot;
        }

        void ReadTracking()
        {
            if (_head == null) return;
            if (XRInputs.HasEverTracked(XRNode.CenterEye) || XRInputs.AnyTracking)
            {
                _head.localPosition = XRInputs.Position(XRNode.CenterEye);
                _head.localRotation = XRInputs.Rotation(XRNode.CenterEye);
            }
            if (XRInputs.HasEverTracked(XRNode.LeftHand))
            {
                _leftTracked.localPosition = XRInputs.Position(XRNode.LeftHand);
                _leftTracked.localRotation = XRInputs.Rotation(XRNode.LeftHand);
            }
            if (XRInputs.HasEverTracked(XRNode.RightHand))
            {
                _rightTracked.localPosition = XRInputs.Position(XRNode.RightHand);
                _rightTracked.localRotation = XRInputs.Rotation(XRNode.RightHand);
            }
        }

        /// <summary>Move the player so their head ends up over <paramref name="feet"/>, facing <paramref name="yaw"/>.</summary>
        public void Teleport(Vector3 feet, float yaw)
        {
            LeftGrab.Drop();
            RightGrab.Drop();
            float headYaw = _head.localEulerAngles.y;
            transform.rotation = Quaternion.Euler(0, yaw - headYaw, 0);
            Vector3 headOffset = _head.position - transform.position;
            headOffset.y = 0;
            transform.position = feet - headOffset + Vector3.up * 0.05f;
            Mover.Body.linearVelocity = Vector3.zero;
            Physics.SyncTransforms();
            Mover.Snap();
        }

        /// <summary>In Be the Monster your hands go big and red.</summary>
        public void SetMonster(bool on)
        {
            _isMonster = on;
            float s = on ? 1.6f : 1f;
            LeftHandVisual.localScale = new Vector3(-s, s, s);
            RightHandVisual.localScale = new Vector3(s, s, s);
            var mat = Palette.Mat(on ? "MonsterFur" : "Limb");
            foreach (var t in new[] { LeftHandVisual, RightHandVisual, _leftArm, _rightArm })
                foreach (var r in t.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
        }

        public bool IsMonster => _isMonster;
    }
}
