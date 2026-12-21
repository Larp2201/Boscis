using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
#if UNITY_WEBGL
using WebXR;
#endif

namespace Boscis
{
    /// <summary>
    /// Headset + controllers. Quest app: Unity's XR feature API (OpenXR). Browser: head through the same API,
    /// controllers through WebXR Export's events. Keeps the last good pose when tracking drops.
    /// </summary>
    public static class XRInputs
    {
        struct Pose { public Vector3 Pos; public Quaternion Rot; public bool Ever; }

        static readonly Dictionary<XRNode, Pose> Last = new Dictionary<XRNode, Pose>();
        static readonly List<XRInputSubsystem> Subsystems = new List<XRInputSubsystem>();
        static bool _floorSet;

        public static bool AnyTracking { get; private set; }

        /// <summary>True while a headset is actually rendering the game (Quest app, or "Enter VR" in the browser).</summary>
        public static bool VRActive
        {
            get
            {
#if UNITY_WEBGL
                return WebXRManager.Instance != null && WebXRManager.Instance.XRState == WebXRState.VR;
#else
                return XRSettings.isDeviceActive;
#endif
            }
        }

#if UNITY_WEBGL
        struct WebHand { public Vector3 Pos; public Quaternion Rot; public float Grip, Trigger; public bool A, B; public Vector2 Stick; public bool Ever; }
        static WebHand _webLeft, _webRight;
        static bool _subscribed;

        static void EnsureWebXR()
        {
            if (_subscribed) return;
            _subscribed = true;
            WebXRManager.OnControllerUpdate += data =>
            {
                if (!data.enabled) return;
                var h = new WebHand
                {
                    Pos = data.gripPosition, Rot = data.gripRotation, Grip = data.squeeze, Trigger = data.trigger,
                    A = data.buttonA > 0.5f, B = data.buttonB > 0.5f, Stick = new Vector2(data.thumbstickX, data.thumbstickY), Ever = true,
                };
                if (data.hand == (int)WebXRControllerHand.LEFT) _webLeft = h;
                else if (data.hand == (int)WebXRControllerHand.RIGHT) _webRight = h;
            };
        }

        static bool WebHandFor(XRNode node, out WebHand h)
        {
            EnsureWebXR();
            h = node == XRNode.LeftHand ? _webLeft : _webRight;
            return (node == XRNode.LeftHand || node == XRNode.RightHand) && h.Ever && VRActive;
        }
#endif

        /// <summary>Ask for floor-level tracking (called every frame until it works).</summary>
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
#if UNITY_WEBGL
            WebHand wh;
            if (WebHandFor(node, out wh))
            {
                p.Pos = wh.Pos; p.Rot = wh.Rot; p.Ever = true; AnyTracking = true;
                Last[node] = p;
                return p;
            }
#endif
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
                    p.Pos = pos; p.Rot = rot; p.Ever = true;
                    AnyTracking = true;
                }
            }
            Last[node] = p;
            return p;
        }

        public static float Grip(XRNode hand)
        {
#if UNITY_WEBGL
            WebHand h; if (WebHandFor(hand, out h)) return h.Grip;
#endif
            return Axis(hand, CommonUsages.grip);
        }

        public static float Trigger(XRNode hand)
        {
#if UNITY_WEBGL
            WebHand h; if (WebHandFor(hand, out h)) return h.Trigger;
#endif
            return Axis(hand, CommonUsages.trigger);
        }

        /// <summary>A / X button.</summary>
        public static bool Primary(XRNode hand)
        {
#if UNITY_WEBGL
            WebHand h; if (WebHandFor(hand, out h)) return h.A;
#endif
            bool b;
            return InputDevices.GetDeviceAtXRNode(hand).TryGetFeatureValue(CommonUsages.primaryButton, out b) && b;
        }

        /// <summary>B / Y button.</summary>
        public static bool Secondary(XRNode hand)
        {
#if UNITY_WEBGL
            WebHand h; if (WebHandFor(hand, out h)) return h.B;
#endif
            bool b;
            return InputDevices.GetDeviceAtXRNode(hand).TryGetFeatureValue(CommonUsages.secondaryButton, out b) && b;
        }

        public static Vector2 Stick(XRNode hand)
        {
#if UNITY_WEBGL
            WebHand h; if (WebHandFor(hand, out h)) return h.Stick;
#endif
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

    /// <summary>Edge detection for VR buttons (pressed this frame).</summary>
    public class ButtonEdge
    {
        bool _was;
        public bool Pressed(bool now)
        {
            bool p = now && !_was;
            _was = now;
            return p;
        }
    }
}
