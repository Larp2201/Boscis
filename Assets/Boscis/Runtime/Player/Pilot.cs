using UnityEngine;
using UnityEngine.XR;
using Boscis.Core;

namespace Boscis
{
    /// <summary>The Drone ability: you stand where you are with a remote in your hands. Its screen shows what the drone sees; the drone itself is a tiny ride (Rides.cs) that the host moves.</summary>
    public partial class PlayerRig
    {
        GameObject _remote;
        Camera _lens;
        RenderTexture _seen;
        Material _screen;
        int _drone = -1;
        float _droneSince, _droneSent, _nextPicture;
        Vector3 _droneAsked;
        float _droneLift;
        static readonly Vector3 Lens = new Vector3(0f, 0.1f, 0.27f);

        /// <summary>For the automatic playtest: your drone, if one's flying.</summary>
        public Car Drone => _drone >= 0 ? Car.Of(NetThing.Get(_drone)) : null;
        /// <summary>The host says that's yours.</summary>
        public void Fly(int id) { _drone = id; _droneSince = Time.time; }

        void Piloting(float dt)
        {
            if (!Using(Core.Ability.Drone) || Dead || Driving || Captive) { if (_remote != null && _remote.activeSelf) PutRemoteAway(); _drone = -1; return; }
            if (_remote == null || !_remote.activeSelf) TakeRemote();
            var car = Drone;
            if (car == null)
            {
                // Not here yet, or not here any more.
                if (Time.time - _droneSince > (_drone >= 0 ? 0.6f : 2.5f)) { Ability.Stop(); PutRemoteAway(); _drone = -1; }
                _lens.enabled = false;
                return;
            }
            _droneSince = Time.time;
            // It sees where it's heading, and hardly leans: your stomach thanks you.
            Vector3 way = Vector3.ProjectOnPlane(car.transform.forward, Vector3.up);
            _lens.transform.SetPositionAndRotation(car.transform.TransformPoint(Lens), Quaternion.LookRotation(way.sqrMagnitude > 0.01f ? way : Vector3.forward) * Quaternion.Euler(9f, 0, 0));
            Afar.Also(_lens.transform.position);
            _nextPicture -= dt;
            _lens.enabled = _nextPicture <= 0.002f;
            if (_lens.enabled) _nextPicture = Mathf.Max(_nextPicture + 1f / 24f, 0f);

            Vector2 st = InVR ? XRInputs.Stick(XRNode.LeftHand) : Controls.Move;
            if (Mathf.Abs(st.x) < 0.12f) st.x = 0f;
            if (Mathf.Abs(st.y) < 0.12f) st.y = 0f;
            float lift = InVR ? XRInputs.Trigger(XRNode.RightHand) - XRInputs.Trigger(XRNode.LeftHand) : Controls.Run ? 1f : Controls.Down ? -1f : 0f;
            if (Mathf.Abs(lift) < 0.1f) lift = 0f;
            var ask = new Vector3(st.x, Mathf.Max(0f, st.y), Mathf.Max(0f, -st.y));
            _droneSent += dt;
            if (_droneSent < (Game.Instance.IsHost ? 0f : 0.066f) || (ask - _droneAsked).sqrMagnitude < 0.0004f && Mathf.Abs(lift - _droneLift) < 0.02f && _droneSent < 0.25f) return;
            _droneSent = 0f;
            _droneAsked = ask;
            _droneLift = lift;
            Game.Instance.Do(new NetAct { Kind = ActKind.Steer, A = _drone, P = Num.N(ask), F = lift });
        }

        /// <summary>The red button.</summary>
        void BlowDrone() { if (Drone != null && Time.time - _tookRemote > 0.6f) Game.Instance.Do(new NetAct { Kind = ActKind.Steer, A = _drone, P = Num.N(Vector3.zero), B = Car.Blow }); }
        float _tookRemote;

        void TakeRemote()
        {
            if (_remote == null)
            {
                _remote = new GameObject("DroneRemote");
                _remote.transform.SetParent(transform.parent, false);
                Make.Model("DroneRemote", _remote.transform);
                var glass = new GameObject("Glass");
                glass.transform.SetParent(_remote.transform, false);
                glass.transform.localPosition = new Vector3(0f, 0.121f, -0.0055f);
                glass.transform.localScale = new Vector3(0.2f, 0.15f, 1f);
                glass.AddComponent<MeshFilter>().sharedMesh = MeshGen.Primitive(PrimitiveType.Quad);
                _screen = new Material(Palette.Mat("Screen")) { name = "DroneScreen" };
                glass.AddComponent<MeshRenderer>().sharedMaterial = _screen;
                Layers.SetRecursive(_remote, Layers.Actor);
                _lens = new GameObject("DroneLens").AddComponent<Camera>();
                _lens.transform.SetParent(transform.parent, false);
                _lens.stereoTargetEye = StereoTargetEyeMask.None;
                _lens.clearFlags = CameraClearFlags.Skybox;
                _lens.allowHDR = false;
                _lens.nearClipPlane = 0.05f;
                _lens.farClipPlane = 180f;
                _lens.fieldOfView = 78f;
                _lens.depth = -7;
                _lens.cullingMask = ~((1 << Layers.HudOnly) | (1 << Layers.Player));
                var far = new float[32];
                far[Layers.Small] = far[Layers.StillSmall] = 24f;
                _lens.layerCullDistances = far;
                _lens.enabled = false;
            }
            if (_seen == null)
            {
                _seen = Make.Picture("DroneSees", 480, 360);
                _seen.filterMode = FilterMode.Bilinear;
                _lens.targetTexture = _seen;
                _lens.aspect = 4f / 3f;
                _screen.SetTexture("_BaseMap", _seen);
                _screen.mainTexture = _seen;
                _screen.SetColor("_BaseColor", Color.white);
            }
            _remote.SetActive(true); // (whose drone it is, the host may have said already: when that's you, in the very same moment)
            _tookRemote = _droneSince = Time.time;
            _nextPicture = 0f;
            _droneAsked = Vector3.one * 9f;
            LeftGrab.Drop();
            RightGrab.Drop();
            HoldRemote();
        }

        void PutRemoteAway()
        {
            if (_remote == null) return;
            _remote.SetActive(false);
            _lens.enabled = false;
            _lens.targetTexture = null;
            if (_seen != null) { _seen.Release(); Destroy(_seen); _seen = null; }
        }

        /// <summary>Between your hands, the screen towards your eyes. Hands far apart: it stays in the left one.</summary>
        void HoldRemote()
        {
            if (_remote == null || !_remote.activeSelf) return;
            float size = Size;
            Vector3 l = LeftHandVisual.position, r = RightHandVisual.position, eye = HeadPosition, side = _head.right;
            bool both = InVR && (r - l).magnitude < 0.62f * size && Vector3.Dot(r - l, side) > 0.06f * size;
            Vector3 mid = both ? (l + r) * 0.5f : l + side * 0.1f * size;
            if (both) side = (r - l).normalized;
            if (!InVR) mid = eye + _head.forward * 0.42f * size - _head.up * 0.19f * size;
            Vector3 look = Vector3.ProjectOnPlane(mid + Vector3.up * 0.1f * size - eye, side);
            if (look.sqrMagnitude < 0.001f) look = _head.forward;
            var turn = Quaternion.LookRotation(look, Vector3.Cross(look, side));
            _remote.transform.SetPositionAndRotation(mid + turn * new Vector3(0f, 0.045f, 0f) * size, turn);
            _remote.transform.localScale = Vector3.one * size;
        }
    }
}
