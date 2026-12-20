using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace Boscis
{
    /// <summary>
    /// Reads the headset and Touch controllers through Unity's XR feature API (works with OpenXR on Quest).
    /// Keeps the last good pose when tracking drops so nothing jumps.
    /// </summary>
    public static class XRInputs
    {
        struct Pose { public Vector3 Pos; public Quaternion Rot; public bool Ever; }

        static readonly Dictionary<XRNode, Pose> Last = new Dictionary<XRNode, Pose>();
        static readonly List<XRInputSubsystem> Subsystems = new List<XRInputSubsystem>();
        static bool _floorSet;

        public static bool AnyTracking { get; private set; }

        /// <summary>Ask for floor-level tracking (call every frame until it works).</summary>
        public static void EnsureFloorOrigin()
        {
            if (_floorSet) return;
            SubsystemManager.GetSubsystems(Subsystems);
            foreach (var s in Subsystems)
            {
                if (!s.running) continue;
                if ((s.GetSupportedTrackingOriginModes() & TrackingOriginModeFlags.Floor) != 0
                    && s.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor))
                    _floorSet = true;
            }
        }

        public static Vector3 Position(XRNode node) => Get(node).Pos;
        public static Quaternion Rotation(XRNode node) => Get(node).Rot;
        public static bool HasEverTracked(XRNode node) => Get(node).Ever;

        static Pose Get(XRNode node)
        {
            Pose p;
            Last.TryGetValue(node, out p);
            if (!p.Ever) p.Rot = Quaternion.identity;
            var device = InputDevices.GetDeviceAtXRNode(node);
            if (device.isValid)
            {
                bool tracked;
                if (!device.TryGetFeatureValue(CommonUsages.isTracked, out tracked)) tracked = true;
                Vector3 pos = Vector3.zero;
                Quaternion rot = Quaternion.identity;
                bool gotPos = tracked && device.TryGetFeatureValue(
                    node == XRNode.CenterEye ? CommonUsages.centerEyePosition : CommonUsages.devicePosition, out pos);
                bool gotRot = tracked && device.TryGetFeatureValue(
                    node == XRNode.CenterEye ? CommonUsages.centerEyeRotation : CommonUsages.deviceRotation, out rot);
                if (gotPos && gotRot && !float.IsNaN(pos.x))
                {
                    p.Pos = pos;
                    p.Rot = rot;
                    p.Ever = true;
                    AnyTracking = true;
                }
            }
            Last[node] = p;
            return p;
        }

        public static float Grip(XRNode hand) => Axis(hand, CommonUsages.grip);
        public static float Trigger(XRNode hand) => Axis(hand, CommonUsages.trigger);

        public static bool Primary(XRNode hand)
        {
            bool b;
            return InputDevices.GetDeviceAtXRNode(hand).TryGetFeatureValue(CommonUsages.primaryButton, out b) && b;
        }

        public static Vector2 Stick(XRNode hand)
        {
            Vector2 v;
            return InputDevices.GetDeviceAtXRNode(hand).TryGetFeatureValue(CommonUsages.primary2DAxis, out v) ? v : Vector2.zero;
        }

        static float Axis(XRNode hand, InputFeatureUsage<float> usage)
        {
            float v;
            return InputDevices.GetDeviceAtXRNode(hand).TryGetFeatureValue(usage, out v) ? v : 0f;
        }

        public static void Buzz(XRNode hand, float amplitude = 0.3f, float seconds = 0.04f)
        {
            var d = InputDevices.GetDeviceAtXRNode(hand);
            HapticCapabilities caps;
            if (d.isValid && d.TryGetHapticCapabilities(out caps) && caps.supportsImpulse)
                d.SendHapticImpulse(0, amplitude, seconds);
        }
    }
}
