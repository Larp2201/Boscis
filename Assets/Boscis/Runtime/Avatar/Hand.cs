using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>How far each of a hand's three fingers is closed, 0..1. In VR: trigger, grip and the A (or X) button.</summary>
    public struct Curl
    {
        public float Index, Middle, Thumb;
        public Curl(float index, float middle, float thumb) { Index = index; Middle = middle; Thumb = thumb; }
        public static readonly Curl Open = new Curl(0.06f, 0.08f, 0.05f), Fist = new Curl(1f, 1f, 1f);
        /// <summary>Round a grip; the first finger is on the trigger.</summary>
        public static Curl OnGun(float trigger) => new Curl(0.42f + 0.4f * trigger, 0.92f, 0.85f);
        public static implicit operator Curl(bool fist) => fist ? Fist : Open;

        /// <summary>What another player's fingers are doing, from the three bits they send for each hand.</summary>
        public static Curl From(byte fingers, bool left)
        {
            var f = (Fingers)fingers;
            return new Curl((f & (left ? Fingers.LeftTrigger : Fingers.RightTrigger)) != 0 ? 1f : 0.06f,
                            (f & (left ? Fingers.LeftGrip : Fingers.RightGrip)) != 0 ? 1f : 0.08f,
                            (f & (left ? Fingers.LeftButton : Fingers.RightButton)) != 0 ? 1f : 0.05f);
        }

        public static byte Bits(Curl left, Curl right)
        {
            var f = Fingers.None;
            if (left.Index > 0.4f) f |= Fingers.LeftTrigger;
            if (left.Middle > 0.4f) f |= Fingers.LeftGrip;
            if (left.Thumb > 0.4f) f |= Fingers.LeftButton;
            if (right.Index > 0.4f) f |= Fingers.RightTrigger;
            if (right.Middle > 0.4f) f |= Fingers.RightGrip;
            if (right.Thumb > 0.4f) f |= Fingers.RightButton;
            return (byte)f;
        }
    }

    /// <summary>
    /// Bends the fingers of the "Hand" model. Each finger is two parts, Limb_Index1 and Limb_Index2 and so on, turning at their joints.
    /// </summary>
    public sealed class HandRig
    {
        sealed class Finger
        {
            public Transform One, Two;
            public Quaternion ToModel, RestOne, RestTwo; // model -> parent of One, and how the parts sit when straight
            public Quaternion BendOne, BendTwo;          // all the way closed, in the model's own axes
            public float Now;
        }

        readonly Finger[] _fingers = new Finger[3];
        public Renderer[] Renderers { get; private set; }
        int _frame = -1;

        // Straight: which way each part points in the model (right hand, palm down, fingers +Z). Closed: which way it ends up pointing.
        static readonly Vector3[,] Ways =
        {
            { new Vector3(-0.10f, -0.10f, 1f), new Vector3(-0.05f, -0.30f, 1f), new Vector3(-0.02f, -1f, 0.12f), new Vector3(0.05f, -0.25f, -0.95f) },
            { new Vector3(0.10f, -0.10f, 1f), new Vector3(0.05f, -0.30f, 1f), new Vector3(0.02f, -1f, 0.12f), new Vector3(-0.05f, -0.25f, -0.95f) },
            { new Vector3(-0.95f, -0.20f, 0.72f), new Vector3(-0.45f, -0.24f, 1f), new Vector3(0.10f, -0.75f, 0.75f), new Vector3(1f, -0.05f, 0.30f) },
        };
        static readonly string[] Names = { "Index", "Middle", "Thumb" };

        /// <summary>Call this before the model is mirrored for a left hand.</summary>
        public static HandRig Build(GameObject model)
        {
            if (model == null) return null;
            var rig = new HandRig { Renderers = model.GetComponentsInChildren<Renderer>(true) };
            var inv = Quaternion.Inverse(model.transform.parent != null ? model.transform.parent.rotation : Quaternion.identity);
            for (int i = 0; i < 3; i++)
            {
                var one = Make.Find(model.transform, "Limb_" + Names[i] + "1");
                var two = Make.Find(model.transform, "Limb_" + Names[i] + "2");
                var nail = Make.Find(model.transform, "Eye_" + Names[i] + "Nail");
                if (one == null || two == null) { Debug.LogWarning("[Boscis] the hand model has no " + Names[i]); continue; }
                if (nail != null) nail.SetParent(two, true);
                two.SetParent(one, true);
                var f = new Finger { One = one, Two = two };
                f.ToModel = inv * one.parent.rotation;
                f.RestOne = inv * one.rotation;
                f.RestTwo = two.localRotation;
                Vector3 d1 = Ways[i, 0].normalized, d2 = Ways[i, 1].normalized;
                f.BendOne = Quaternion.FromToRotation(d1, Ways[i, 2].normalized);
                f.BendTwo = Quaternion.FromToRotation(d2, Quaternion.Inverse(f.BendOne) * Ways[i, 3].normalized);
                rig._fingers[i] = f;
            }
            rig.Set(Curl.Open, true);
            return rig;
        }

        /// <summary>Fingers move towards this over a few frames, or right away.</summary>
        public void Set(Curl c, bool now = false)
        {
            float step = now ? 1f : _frame == Time.frameCount ? 0f : Time.deltaTime * 11f;
            _frame = Time.frameCount;
            Bend(_fingers[0], c.Index, step);
            Bend(_fingers[1], c.Middle, step);
            Bend(_fingers[2], c.Thumb, step);
        }

        static void Bend(Finger f, float to, float step)
        {
            if (f == null || step <= 0f) return;
            float was = f.Now;
            f.Now = Mathf.MoveTowards(f.Now, Mathf.Clamp01(to), step);
            if (was == f.Now && step < 1f) return;
            f.One.localRotation = Quaternion.Inverse(f.ToModel) * Quaternion.Slerp(Quaternion.identity, f.BendOne, f.Now) * f.RestOne;
            f.Two.localRotation = Quaternion.Inverse(f.RestOne) * Quaternion.Slerp(Quaternion.identity, f.BendTwo, f.Now) * f.RestOne * f.RestTwo;
        }
    }
}
