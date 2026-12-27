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
    ///
    /// Two poses per hand:
    ///  - Grip: where your palm is: the middle of the tube your closed hand makes. +Z runs along the tube (the handle) out past
    ///    your thumb and +X points right. The handle of a Touch controller leans back, so -Y is NOT where your fingers point:
    ///    it's 45 degrees below that.
    ///  - Aim: where the controller points (+Z), which is also where the fingers of a flat hand point. Guns use this one too.
    /// <see cref="HandRotation"/> makes "fingers = +Z, back of the hand = +Y" out of the two, which is how our hand models are made.
    /// </summary>
    public static class XRInputs
    {
        struct Pose { public Vector3 Pos; public Quaternion Rot; public bool Ever; }

        static readonly Dictionary<XRNode, Pose> Last = new Dictionary<XRNode, Pose>();
        static readonly List<XRInputSubsystem> Subsystems = new List<XRInputSubsystem>();
        static bool _floorSet;

        /// <summary>Handle of a tool held in the fist: up the tube (+Y of the tool) with its business side along the fingers.</summary>
        static readonly Quaternion GripToTool = Quaternion.LookRotation(Vector3.down, Vector3.forward);

        /// <summary>Open-hand rotation (fingers +Z, back of hand +Y) in tracking space.</summary>
        public static Quaternion HandRotation(XRNode hand)
        {
            bool left = hand == XRNode.LeftHand;
            // Hands that don't match yours? The wrist menu turns them in steps of 15 degrees.
            Vector3 fingers = AimRotation(hand) * Quaternion.Euler(Save.Data.HandTilt * -15f, 0, 0) * Vector3.forward, back = Rotation(hand) * (left ? Vector3.left : Vector3.right);
            if (Vector3.Cross(fingers, back).sqrMagnitude < 0.01f) back = Rotation(hand) * Vector3.up;
            return Quaternion.LookRotation(fingers, back) * Quaternion.Euler(0, 0, Save.Data.HandRoll * (left ? -15f : 15f));
        }
        public static Quaternion ToolRotation(XRNode hand) => Rotation(hand) * GripToTool;

        /// <summary>True while a headset is actually rendering the game (Quest app, or "Play in VR" in the browser).</summary>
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
        struct WebHand { public Pose Grip, Aim; public float Squeeze, Trigger; public bool A, B, Click; public Vector2 Stick; }
        static WebHand _webLeft, _webRight;
        static bool _subscribed;

        public static void EnsureWebXR()
        {
            if (_subscribed) return;
            _subscribed = true;
            WebXRManager.OnControllerUpdate += data =>
            {
                if (!data.enabled) return;
                bool noGrip = data.gripPosition == Vector3.zero;
                var h = new WebHand
                {
                    Grip = new Pose { Pos = noGrip ? data.position : data.gripPosition, Rot = noGrip ? data.rotation * Quaternion.Euler(-45f, 0, 0) : data.gripRotation, Ever = true },
                    Aim = new Pose { Pos = data.position, Rot = data.rotation, Ever = true },
                    Squeeze = data.squeeze, Trigger = data.trigger,
                    A = data.buttonA > 0.5f, B = data.buttonB > 0.5f, Stick = new Vector2(data.thumbstickX, data.thumbstickY), Click = data.thumbstick > 0.5f,
                };
                if (data.hand == (int)WebXRControllerHand.LEFT) _webLeft = h;
                else if (data.hand == (int)WebXRControllerHand.RIGHT) _webRight = h;
            };
        }

        static bool WebHandFor(XRNode node, out WebHand h)
        {
            EnsureWebXR();
            h = node == XRNode.LeftHand ? _webLeft : _webRight;
            return (node == XRNode.LeftHand || node == XRNode.RightHand) && h.Grip.Ever;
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

        static readonly InputFeatureUsage<Vector3> PointerPosition = new InputFeatureUsage<Vector3>("PointerPosition");
        static readonly InputFeatureUsage<Quaternion> PointerRotation = new InputFeatureUsage<Quaternion>("PointerRotation");

        /// <summary>Where the controller points, in tracking space.</summary>
        public static Quaternion AimRotation(XRNode hand)
        {
#if UNITY_WEBGL
            WebHand wh;
            if (WebHandFor(hand, out wh)) return wh.Aim.Rot;
#endif
            Quaternion q;
            if (InputDevices.GetDeviceAtXRNode(hand).TryGetFeatureValue(PointerRotation, out q) && (q.x != 0 || q.y != 0 || q.z != 0)) return q;
            // No pointer pose from the headset: on Touch controllers it's the grip tilted 45 degrees forward.
            return Rotation(hand) * Quaternion.Euler(45f, 0, 0);
        }

        static Pose Get(XRNode node)
        {
            Pose p;
            Last.TryGetValue(node, out p);
            if (!p.Ever) p.Rot = Quaternion.identity;
#if UNITY_WEBGL
            WebHand wh;
            if (WebHandFor(node, out wh)) return wh.Grip;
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
                if (gotPos && gotRot && !float.IsNaN(pos.x) && rot != default(Quaternion))
                {
                    p.Pos = pos; p.Rot = rot; p.Ever = true;
                }
            }
            Last[node] = p;
            return p;
        }

        static int _lentLeft = -9, _lentRight = -9;
        /// <summary>This hand holds something with buttons of its own (the Flame Stick): say so every frame, and for the rest of the game A, B and the stick aren't pressed. It reads them with MyPrimary, MySecondary and MyStick.</summary>
        public static void Lend(XRNode hand) { if (hand == XRNode.LeftHand) _lentLeft = Time.frameCount; else _lentRight = Time.frameCount; }
        static bool Lent(XRNode hand) => Time.frameCount - (hand == XRNode.LeftHand ? _lentLeft : _lentRight) < 2;

        public static float Grip(XRNode hand)
        {
#if UNITY_WEBGL
            WebHand h; if (WebHandFor(hand, out h)) return h.Squeeze;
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
        public static bool Primary(XRNode hand) => Lent(hand) ? false : MyPrimary(hand);
        public static bool MyPrimary(XRNode hand)
        {
#if UNITY_WEBGL
            WebHand h; if (WebHandFor(hand, out h)) return h.A;
#endif
            bool b;
            return InputDevices.GetDeviceAtXRNode(hand).TryGetFeatureValue(CommonUsages.primaryButton, out b) && b;
        }

        /// <summary>B / Y button.</summary>
        public static bool Secondary(XRNode hand) => Lent(hand) ? false : MySecondary(hand);
        public static bool MySecondary(XRNode hand)
        {
#if UNITY_WEBGL
            WebHand h; if (WebHandFor(hand, out h)) return h.B;
#endif
            bool b;
            return InputDevices.GetDeviceAtXRNode(hand).TryGetFeatureValue(CommonUsages.secondaryButton, out b) && b;
        }

        /// <summary>Pressing the stick in.</summary>
        public static bool StickClick(XRNode hand)
        {
#if UNITY_WEBGL
            WebHand h; if (WebHandFor(hand, out h)) return h.Click;
#endif
            bool b;
            return InputDevices.GetDeviceAtXRNode(hand).TryGetFeatureValue(CommonUsages.primary2DAxisClick, out b) && b;
        }

        public static Vector2 Stick(XRNode hand) => Lent(hand) ? Vector2.zero : MyStick(hand);
        public static Vector2 MyStick(XRNode hand)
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
#if UNITY_WEBGL
            if (VRActive) WebXRManager.Instance.HapticPulse(hand == XRNode.LeftHand ? WebXRControllerHand.LEFT : WebXRControllerHand.RIGHT, amplitude, seconds * 1000f);
#else
            var d = InputDevices.GetDeviceAtXRNode(hand);
            HapticCapabilities caps;
            if (d.isValid && d.TryGetHapticCapabilities(out caps) && caps.supportsImpulse)
                d.SendHapticImpulse(0, amplitude, seconds);
#endif
        }

        /// <summary>For checking hand alignment from outside (automatic tests, bug reports).</summary>
        public static string Report()
        {
            System.Func<Vector3, string> F = v => v.ToString("F3");
            string s = "";
            foreach (var n in new[] { XRNode.LeftHand, XRNode.RightHand })
                s += $"{n} grip {F(Position(n))} fingers {F(HandRotation(n) * Vector3.forward)} back {F(HandRotation(n) * Vector3.up)} aim {F(AimRotation(n) * Vector3.forward)}\n";
            return s + $"Head {F(Position(XRNode.CenterEye))} looking {F(Rotation(XRNode.CenterEye) * Vector3.forward)}";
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
