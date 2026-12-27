using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>What a monkey that isn't going anywhere does with its hands. The host decides, everybody sees it (ThingState.More).</summary>
    public enum Gesture : byte { None, Sit, Scared, Reach, GunToHead, GunDown, Cheer, Wave, Eat, Drum, Dance, ChestBeat, Scratch, Sleep, Nose, Clap, Juggle, Beg, Punch, Pushup, Flip, Trip, Laugh, Think, Slash, Thrust, Draw, Ride }

    /// <summary>Where a monkey's head and hands are, seen from the spot it stands on. Hands: fingers +Z, back of the hand +Y.</summary>
    public struct Stance
    {
        public Vector3 Head, Left, Right;
        public Quaternion Look, LeftRot, RightRot;
        public Curl LeftCurl, RightCurl;

        public static Stance Lerp(Stance a, Stance b, float k) => new Stance
        {
            Head = Vector3.Lerp(a.Head, b.Head, k), Left = Vector3.Lerp(a.Left, b.Left, k), Right = Vector3.Lerp(a.Right, b.Right, k),
            Look = Quaternion.Slerp(a.Look, b.Look, k), LeftRot = Quaternion.Slerp(a.LeftRot, b.LeftRot, k), RightRot = Quaternion.Slerp(a.RightRot, b.RightRot, k),
            LeftCurl = b.LeftCurl, RightCurl = b.RightCurl, // fingers have their own smoothing
        };
    }

    /// <summary>
    /// Moves a bot's (or the Mimic's) monkey: running on its knuckles, pointing a gun, wriggling without arms, and every <see cref="Gesture"/>.
    /// Going from one to the next is always smooth.
    /// </summary>
    public sealed class Acting
    {
        Stance _now;
        bool _any;
        float _phase, _t;
        Gesture _was;
        // How it carries its weight: into a bend, back when it brakes, forward when it sets off.
        float _bank, _push, _faced, _paced;

        public Acting(int seed = 0) { _phase = seed * 1.7f % 10f; }
        float _recoil, _flinch;
        Vector2 _from;
        /// <summary>Its gun went off. How hard: 1 = a pistol.</summary>
        public void Recoil(float hard) => _recoil = Mathf.Min(1.6f, _recoil + hard);
        /// <summary>Something hit it, flying that way.</summary>
        public void Flinch(Transform feet, Vector3 way) { Vector3 l = feet.InverseTransformDirection(way); _from = new Vector2(l.x, l.z).normalized; _flinch = 1f; }

        /// <summary>What it's in the middle of.</summary>
        public Gesture Doing => _was;

        public void Animate(MonkeyAvatar m, Transform feet, float speed, bool reach, bool holding, Gesture act)
        {
            float dt = Time.deltaTime * (m.Far ? 3f : 1f);
            _phase += dt * (1.2f + speed * 2.4f);
            if (speed > 0.4f && act != Gesture.Punch && act != Gesture.Slash && act != Gesture.Thrust) act = Gesture.None;
            if (act != _was) { _was = act; _t = 0f; }
            _t += dt;
            var want = m.Arms == 0 ? Wriggle() : act != Gesture.None ? Act(act) : Walk(speed, reach, holding);
            _now = _any ? Stance.Lerp(_now, want, 1f - Mathf.Exp(-(speed > 0.5f ? 40f : 12f) * dt)) : want;
            if (_any && dt > 1e-4f && act == Gesture.None && m.Arms > 0)
            {
                float turn = Mathf.DeltaAngle(_faced, feet.eulerAngles.y) / dt;
                _bank = Mathf.Lerp(_bank, Mathf.Clamp(-turn * 0.09f * Mathf.Clamp01(speed / 3f), -17f, 17f), 1f - Mathf.Exp(-7f * dt));
                _push = Mathf.Lerp(_push, Mathf.Clamp((speed - _paced) / dt * 1.6f, -15f, 12f), 1f - Mathf.Exp(-6f * dt));
            }
            else { _bank = Mathf.Lerp(_bank, 0f, 1f - Mathf.Exp(-10f * dt)); _push = Mathf.Lerp(_push, 0f, 1f - Mathf.Exp(-10f * dt)); }
            _faced = feet.eulerAngles.y;
            _paced = Mathf.Lerp(_paced, speed, 1f - Mathf.Exp(-9f * dt));
            _any = true;
            Quaternion q = feet.rotation;
            _recoil = Mathf.MoveTowards(_recoil, 0f, dt * 6f);
            _flinch = Mathf.MoveTowards(_flinch, 0f, dt * 3.2f);
            if (_recoil > 0f || _flinch > 0f)
            {
                // Up and back with the gun; away from what hit it with the head.
                float k = _recoil * _recoil, f = _flinch * _flinch;
                var s = _now;
                if (holding)
                {
                    s.Right += new Vector3(0, 0.035f, -0.075f) * k;
                    s.RightRot = Quaternion.Euler(-13f * k, 0, 0) * s.RightRot;
                }
                s.Head += new Vector3(_from.x * 0.075f * f, -0.05f * f, _from.y * 0.075f * f - 0.02f * k);
                s.Look = Quaternion.Euler(_from.y * -16f * f - 3f * k, _from.x * 14f * f, _from.x * -12f * f) * s.Look;
                m.Pose(feet.TransformPoint(s.Head), q * s.Look, feet.TransformPoint(s.Left), q * s.LeftRot, feet.TransformPoint(s.Right), q * s.RightRot, s.LeftCurl, s.RightCurl);
                return;
            }
            if (act == Gesture.None && m.Arms > 0)
            {
                Vector3 head = _now.Head + new Vector3(-_bank * 0.0045f, -Mathf.Abs(_push) * 0.002f, _push * 0.006f);
                m.Pose(feet.TransformPoint(head), q * Quaternion.Euler(_push * 0.8f, -_bank * 0.7f, _bank) * _now.Look, feet.TransformPoint(_now.Left), q * _now.LeftRot, feet.TransformPoint(_now.Right), q * _now.RightRot, _now.LeftCurl, _now.RightCurl);
                return;
            }
            m.Pose(feet.TransformPoint(_now.Head), q * _now.Look, feet.TransformPoint(_now.Left), q * _now.LeftRot, feet.TransformPoint(_now.Right), q * _now.RightRot, _now.LeftCurl, _now.RightCurl);
        }

        /// <summary>On its knuckles. Running: each hand plants, pulls back, swings forward.</summary>
        Stance Walk(float speed, bool reach, bool holding)
        {
            float amp = Mathf.Clamp01(speed / 3f);
            bool still = !reach && amp < 0.05f;
            // Walking it goes left, right; flat out it gallops: both hands down nearly together, then a leap.
            float gallop = Mathf.SmoothStep(0f, 1f, (speed - 3.6f) / 2.4f), apart = Mathf.Lerp(Mathf.PI, 0.95f, gallop);
            // The body rides over the hand that's down and is thrown up when it lets go.
            float mid = _phase + apart * 0.5f, ride = Mathf.Lerp(0.5f - 0.5f * Mathf.Cos(_phase * 2f + 0.9f), 0.5f - 0.5f * Mathf.Cos(mid + 0.4f), gallop);
            float idle = 1f - amp, breath = Mathf.Sin(_phase * 1.5f), shift = Mathf.Sin(_phase * 0.37f);
            var s = new Stance
            {
                Head = new Vector3(Mathf.Sin(_phase) * -0.045f * amp * (1f - gallop) + shift * 0.028f * idle, 0.71f + ride * Mathf.Lerp(0.11f, 0.21f, gallop) * amp + breath * 0.011f, 0.05f * amp + Mathf.Sin(mid) * 0.05f * gallop),
                Look = Quaternion.Euler(Mathf.Lerp(0f, 5f + Mathf.Sin(mid + 0.6f) * 9f, gallop) + Mathf.Sin(_phase * 2f + 1.6f) * 3f * amp * (1f - gallop) + breath * 1.2f * idle,
                    Mathf.Sin(_phase) * 5f * amp * (1f - gallop) + shift * 4f * idle, Mathf.Sin(_phase) * 6f * amp * (1f - gallop) - shift * 3f * idle),
                LeftCurl = still, RightCurl = still,
            };
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f, turn = Mathf.Repeat((_phase + i * apart) / (Mathf.PI * 2f), 1f);
                const float Down = 0.52f; // that part of every round the hand stays put on the ground while the body goes over it
                float z, up = 0f, wrist = 0f;
                if (turn < Down) z = Mathf.Lerp(0.38f, -0.32f, turn / Down);
                else
                {
                    float k = (turn - Down) / (1f - Down);
                    z = Mathf.Lerp(-0.32f, 0.38f, Mathf.SmoothStep(0f, 1f, k));
                    up = Mathf.Sin(k * Mathf.PI);
                    wrist = Mathf.Lerp(62f, -24f, k) * up; // it hangs from the wrist going up and reaches for the ground coming down
                }
                Vector3 at = new Vector3(side * (0.27f + up * 0.03f * amp), 0.05f + up * Mathf.Lerp(0.20f, 0.27f, gallop) * amp, 0.16f + z * amp);
                Quaternion rot = Quaternion.Euler(wrist * amp, side * -8f, 0);
                if (reach) { at = new Vector3(side * 0.16f, 0.62f + Mathf.Sin(_phase * 2f + i) * 0.05f, 0.5f); rot = Quaternion.Euler(-12f, 0, 0); }
                if (i == 0) { s.Left = at; s.LeftRot = rot; } else { s.Right = at; s.RightRot = rot; }
            }
            if (!holding) return s;
            s.Right = s.Head + new Vector3(0.17f, -0.16f, 0.36f);
            s.RightRot = Fist.HandFor(Quaternion.identity, false);
            s.RightCurl = Curl.OnGun(0f);
            return s;
        }

        /// <summary>Nothing left to walk on: down on its belly.</summary>
        Stance Wriggle() => new Stance
        {
            Head = new Vector3(Mathf.Sin(_phase * 1.7f) * 0.05f, 0.5f + Mathf.Abs(Mathf.Sin(_phase * 2.3f)) * 0.05f, 0.18f),
            Look = Quaternion.Euler(28f + Mathf.Sin(_phase * 2.1f) * 16f, Mathf.Sin(_phase * 1.3f) * 22f, Mathf.Sin(_phase * 1.9f) * 12f),
            Left = new Vector3(-0.27f, 0.05f, 0.16f), Right = new Vector3(0.27f, 0.05f, 0.16f),
            LeftRot = Quaternion.identity, RightRot = Quaternion.identity,
        };

        // Which way a hand can be turned: palm away from you with the fingers up, back of the hand forward (a fist on your chest, food to your mouth).
        static readonly Quaternion PalmOut = Quaternion.LookRotation(Vector3.up, Vector3.back);

        static void Both(ref Stance s, Vector3 right, Quaternion rot, Curl curl)
        {
            s.Right = right;
            s.Left = new Vector3(-right.x, right.y, right.z);
            s.RightRot = rot;
            s.LeftRot = Mirror(rot);
            s.LeftCurl = s.RightCurl = curl;
        }

        /// <summary>The same turn seen in a mirror.</summary>
        static Quaternion Mirror(Quaternion q) => new Quaternion(q.x, -q.y, -q.z, q.w);

        /// <summary>Put the end of the barrel here, pointing along the gun.</summary>
        static void Gun(ref Stance s, Vector3 muzzle, Quaternion gun)
        {
            s.RightRot = Fist.HandFor(gun, false);
            s.Right = muzzle - gun * new Vector3(0, 0.068f, 0.28f) - s.RightRot * Fist.Palm;
            s.RightCurl = Curl.OnGun(0.2f);
        }

        Stance Act(Gesture g)
        {
            float t = _t, sin = Mathf.Sin(t * 9f), breath = Mathf.Sin(_phase * 1.3f) * 0.008f;
            // Sitting on its belly with its hands in front of it.
            var s = new Stance { Head = new Vector3(0, 0.6f + breath, 0), Look = Quaternion.Euler(Mathf.Sin(_phase * 0.4f) * 4f, Mathf.Sin(_phase * 0.27f) * 9f, 0) };
            Both(ref s, new Vector3(0.21f, 0.13f, 0.25f), Quaternion.Euler(0, -14f, 0), new Curl(0.45f, 0.5f, 0.4f));
            switch (g)
            {
                case Gesture.Scared:
                {
                    float shake = Mathf.Sin(t * 47f) * 0.007f + Mathf.Sin(t * 31f) * 0.005f;
                    s.Head = new Vector3(shake, 0.58f, -0.07f);
                    s.Look = Quaternion.Euler(-9f, Mathf.Sin(t * 2.3f) * 8f, shake * 260f);
                    Both(ref s, new Vector3(0.25f, 0.68f + shake, 0.13f), Quaternion.Euler(0, 0, 9f) * PalmOut, Curl.Open);
                    break;
                }
                case Gesture.Reach:
                {
                    // For what's on the table in front of it.
                    float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.32f));
                    s.Head.z += 0.07f * k;
                    s.Look = Quaternion.Euler(20f * k, 0, 0);
                    s.Right = Vector3.Lerp(s.Right, new Vector3(0.05f, 0.29f, 0.45f), k);
                    s.RightRot = Quaternion.Euler(0, -30f, 0);
                    s.RightCurl = new Curl(0.3f, 0.3f, 0.3f);
                    break;
                }
                case Gesture.GunToHead:
                {
                    float shake = Mathf.Sin(t * 39f) * 0.004f;
                    s.Look = Quaternion.Euler(4f, Mathf.Sin(t * 1.9f) * 5f, 5f);
                    s.Head.x -= 0.02f;
                    Gun(ref s, s.Head + new Vector3(0.135f + shake, 0.015f, -0.03f), Quaternion.LookRotation(new Vector3(-1f, 0.03f, 0.04f), Vector3.up));
                    break;
                }
                case Gesture.GunDown:
                    s.Look = Quaternion.Euler(16f, Mathf.Sin(t * 0.9f) * 14f, 0);
                    Gun(ref s, s.Head + new Vector3(0.1f, -0.36f + breath, 0.46f), Quaternion.Euler(24f, -24f, -18f));
                    break;
                case Gesture.Cheer:
                    s.Head.y = 0.64f + Mathf.Abs(sin) * 0.09f;
                    Both(ref s, new Vector3(0.24f, 0.98f + Mathf.Abs(sin) * 0.14f, 0.05f), Quaternion.Euler(0, 0, -12f + sin * 9f) * PalmOut, Curl.Open);
                    break;
                case Gesture.Clap:
                {
                    float open = 0.05f + Mathf.Abs(Mathf.Sin(t * 8.5f)) * 0.14f;
                    s.Head.y += Mathf.Abs(sin) * 0.03f;
                    Both(ref s, new Vector3(open, 0.42f, 0.32f), Quaternion.LookRotation(new Vector3(-0.15f, 0.75f, 0.65f), Vector3.right), Curl.Open);
                    break;
                }
                case Gesture.Wave:
                    s = Walk(0f, false, false);
                    s.Look = Quaternion.Euler(-4f, 0, Mathf.Sin(t * 4.5f) * 4f);
                    s.Right = new Vector3(0.31f + Mathf.Sin(t * 9f) * 0.05f, 0.98f, 0.1f);
                    s.RightRot = Quaternion.Euler(0, 0, -8f - Mathf.Sin(t * 9f) * 24f) * PalmOut;
                    s.RightCurl = Curl.Open;
                    break;
                case Gesture.Eat:
                {
                    // Up to the mouth, chew, down again.
                    float bite = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Sin(t * 1.7f) * 1.6f + 0.4f));
                    s.Look = Quaternion.Euler(bite * 5f + Mathf.Sin(t * 13f) * 1.6f * (1f - bite), 0, 0);
                    s.Right = Vector3.Lerp(new Vector3(0.17f, 0.3f, 0.32f), new Vector3(0.07f, 0.45f, 0.25f), bite);
                    s.RightRot = Quaternion.LookRotation(new Vector3(-0.62f, 0.72f, -0.1f), Vector3.forward);
                    s.RightCurl = new Curl(0.8f, 0.8f, 0.8f);
                    break;
                }
                case Gesture.Drum:
                    s.Head.y += 0.08f + Mathf.Abs(Mathf.Sin(t * 7f)) * 0.02f;
                    s.Look = Quaternion.Euler(12f + Mathf.Sin(t * 14f) * 6f, Mathf.Sin(t * 3.5f) * 10f, 0);
                    s.Left = new Vector3(-0.15f, 0.46f + Mathf.Max(0f, Mathf.Sin(t * 14f)) * 0.2f, 0.37f);
                    s.Right = new Vector3(0.15f, 0.46f + Mathf.Max(0f, -Mathf.Sin(t * 14f)) * 0.2f, 0.37f);
                    s.LeftRot = s.RightRot = Quaternion.Euler(8f, 0, 0);
                    s.LeftCurl = s.RightCurl = Curl.Open;
                    break;
                case Gesture.Dance:
                {
                    float b = Mathf.Sin(t * 6.3f), c = Mathf.Sin(t * 3.15f);
                    s.Head = new Vector3(c * 0.12f, 0.66f + Mathf.Abs(b) * 0.09f, 0);
                    s.Look = Quaternion.Euler(0, c * 28f, -c * 14f);
                    Both(ref s, new Vector3(0.3f, 0.6f, 0.16f), PalmOut, Curl.Open);
                    s.Right.y += c * 0.32f;
                    s.Left.y -= c * 0.32f;
                    break;
                }
                case Gesture.ChestBeat:
                {
                    float l = Mathf.Abs(Mathf.Sin(t * 10f)), r = Mathf.Abs(Mathf.Cos(t * 10f));
                    s.Head = new Vector3(0, 0.7f, 0);
                    s.Look = Quaternion.Euler(-16f, 0, 0);
                    Both(ref s, new Vector3(0.1f, 0.42f, 0.17f), Quaternion.LookRotation(new Vector3(-1f, 0.25f, 0), Vector3.forward), Curl.Fist);
                    s.Left.z += l * 0.17f;
                    s.Right.z += r * 0.17f;
                    s.Left.x -= l * 0.09f;
                    s.Right.x += r * 0.09f;
                    break;
                }
                case Gesture.Scratch:
                    s.Look = Quaternion.Euler(3f, -8f, -9f);
                    s.Right = new Vector3(0.13f, 0.74f + Mathf.Sin(t * 17f) * 0.022f, -0.02f);
                    s.RightRot = Quaternion.LookRotation(new Vector3(-0.75f, 0.2f, 0.25f), new Vector3(0.3f, 1f, 0));
                    s.RightCurl = new Curl(0.4f, 0.4f, 0.4f);
                    break;
                case Gesture.Nose:
                    // Flops its own nose from side to side. It never gets old.
                    s.Look = Quaternion.Euler(6f, 0, 0);
                    s.Right = new Vector3(0.05f + Mathf.Sin(t * 7f) * 0.06f, 0.48f, 0.27f);
                    s.RightRot = Quaternion.LookRotation(new Vector3(-0.7f, 0.5f, -0.3f), Vector3.forward);
                    s.RightCurl = new Curl(0.6f, 0.6f, 0.6f);
                    break;
                case Gesture.Juggle:
                    s.Look = Quaternion.Euler(-24f + Mathf.Sin(t * 5f) * 3f, Mathf.Sin(t * 5f) * 8f, 0);
                    Both(ref s, new Vector3(0.17f, 0.4f, 0.32f), Quaternion.Euler(0, 0, 180f), new Curl(0.3f, 0.3f, 0.3f));
                    s.Left.y += Mathf.Max(0f, Mathf.Sin(t * 10f)) * 0.09f;
                    s.Right.y += Mathf.Max(0f, -Mathf.Sin(t * 10f)) * 0.09f;
                    break;
                case Gesture.Beg:
                {
                    // Down low, hands together: please don't.
                    float shake = Mathf.Sin(t * 41f) * 0.006f;
                    s.Head = new Vector3(shake, 0.5f + Mathf.Sin(t * 3.1f) * 0.02f, 0.02f);
                    s.Look = Quaternion.Euler(-17f, Mathf.Sin(t * 2.7f) * 9f, shake * 400f);
                    Both(ref s, new Vector3(0.035f, 0.40f + Mathf.Sin(t * 9f) * 0.025f, 0.33f), Quaternion.LookRotation(new Vector3(-0.1f, 0.9f, 0.35f), Vector3.right), Curl.Open);
                    break;
                }
                case Gesture.Punch:
                {
                    // Back, and then all of it at once.
                    float back = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.13f)), hit = Mathf.Clamp01((t - 0.13f) / 0.09f), rest = Mathf.Clamp01((t - 0.3f) / 0.15f);
                    float k = hit * (1f - rest);
                    s.Head = new Vector3(0, 0.7f, -0.06f * back + 0.2f * k);
                    s.Look = Quaternion.Euler(4f, -22f * back + 40f * k, 0);
                    s.Right = Vector3.Lerp(new Vector3(0.27f, 0.52f, 0.2f - 0.22f * back), new Vector3(0.02f, 0.66f, 0.86f), k);
                    s.RightRot = Quaternion.Euler(-6f, -12f, -60f);
                    s.Left = new Vector3(-0.19f, 0.52f, 0.26f);
                    s.LeftRot = Quaternion.Euler(-60f, 20f, 60f);
                    s.LeftCurl = s.RightCurl = Curl.Fist;
                    break;
                }
                case Gesture.Slash:
                {
                    // Up over the shoulder, and down across the whole of you.
                    float back = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.14f)), cut = Mathf.Clamp01((t - 0.14f) / 0.12f), rest = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.32f) / 0.14f));
                    float k = cut * (1f - rest);
                    s.Head = new Vector3(0.03f * back - 0.06f * k, 0.72f, -0.04f * back + 0.16f * k);
                    s.Look = Quaternion.Euler(10f * k, 26f * back * (1f - cut) - 30f * k, -8f * k);
                    s.Right = Vector3.Lerp(Vector3.Lerp(new Vector3(0.2f, 0.52f, 0.34f), new Vector3(0.33f, 1.0f, -0.02f), back), new Vector3(-0.22f, 0.36f, 0.5f), k);
                    Vector3 blade = Vector3.Slerp(new Vector3(0.25f, 0.9f, -0.5f), new Vector3(-0.65f, -0.15f, 0.75f), k);
                    s.RightRot = Fist.HandForStick(Quaternion.LookRotation(Vector3.Cross(Vector3.Cross(blade, new Vector3(-0.6f, -0.6f, 0.4f)), blade), blade), false);
                    s.RightCurl = Curl.OnGun(0.4f);
                    break;
                }
                case Gesture.Thrust:
                {
                    float back = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.16f)), stab = Mathf.Clamp01((t - 0.16f) / 0.1f), rest = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.32f) / 0.14f));
                    float k = stab * (1f - rest);
                    s.Head = new Vector3(0, 0.7f, -0.05f * back + 0.2f * k);
                    s.Look = Quaternion.Euler(4f, 18f * back - 24f * k, 0);
                    s.Right = Vector3.Lerp(new Vector3(0.25f, 0.55f, 0.18f - 0.22f * back), new Vector3(0.1f, 0.62f, 0.68f), k);
                    s.RightRot = Fist.HandForStick(Quaternion.LookRotation(Vector3.down, new Vector3(-0.05f, 0.02f, 1f)), false);
                    s.Left = Vector3.Lerp(new Vector3(0.02f, 0.5f, 0.4f), new Vector3(-0.12f, 0.55f, 0.34f), k);
                    s.LeftRot = Quaternion.Euler(-20f, 40f, 50f);
                    s.RightCurl = s.LeftCurl = Curl.OnGun(0.4f);
                    break;
                }
                case Gesture.Draw:
                {
                    // The bow in one hand, the string at its cheek.
                    float pull = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Repeat(t, 1.7f) / 0.8f));
                    s.Head.y = 0.72f;
                    s.Look = Quaternion.Euler(0, 6f, 5f);
                    s.Right = new Vector3(0.12f, 0.66f, 0.5f);
                    s.RightRot = Fist.HandFor(Quaternion.identity, false);
                    s.RightCurl = Curl.OnGun(0.4f);
                    s.Left = Vector3.Lerp(new Vector3(0.08f, 0.66f, 0.38f), new Vector3(-0.1f, 0.67f, 0.02f), pull);
                    s.LeftRot = Quaternion.Euler(0, 30f, 60f);
                    s.LeftCurl = new Curl(0.9f, 0.9f, 0.6f);
                    break;
                }
                case Gesture.Ride:
                {
                    float bump = Mathf.Sin(t * 13f) * 0.018f;
                    s.Head = new Vector3(0, 0.64f + bump, 0.05f);
                    s.Look = Quaternion.Euler(6f + bump * 90f, Mathf.Sin(t * 0.7f) * 8f, 0);
                    s.Left = new Vector3(-0.08f, 0.2f + bump, 0.36f);
                    s.LeftRot = Quaternion.Euler(-10f, 25f, 40f);
                    s.Right = new Vector3(0.3f, 0.36f + bump, 0.2f);
                    s.RightRot = Fist.HandForStick(Quaternion.LookRotation(new Vector3(0, -1f, 0.3f), new Vector3(-0.04f, 0.3f, 1f)), false);
                    s.LeftCurl = s.RightCurl = Curl.OnGun(0.4f);
                    break;
                }
                case Gesture.Pushup:
                {
                    float down = 0.5f + 0.5f * Mathf.Sin(t * 4.2f);
                    s.Head = new Vector3(0, 0.27f + down * 0.24f, 0.2f);
                    s.Look = Quaternion.Euler(58f, 0, 0);
                    Both(ref s, new Vector3(0.25f, 0.04f, 0.2f), Quaternion.Euler(0, -20f, 0), Curl.Open);
                    break;
                }
                case Gesture.Flip:
                {
                    // Up, round, and down again. Then a moment to be proud of it.
                    float k = Mathf.Clamp01(t % 2.4f / 0.75f), up = Mathf.Sin(k * Mathf.PI);
                    s.Head = new Vector3(0, 0.62f + up * 0.95f, -0.05f);
                    Quaternion turn = Quaternion.Euler(-360f * Mathf.SmoothStep(0f, 1f, k), 0, 0);
                    s.Head = new Vector3(0, 0.32f + up * 0.95f, 0) + turn * new Vector3(0, 0.3f, 0);
                    s.Look = turn;
                    Both(ref s, Vector3.zero, Quaternion.identity, Curl.Open);
                    s.Right = s.Head + turn * new Vector3(0.24f, k < 1f ? -0.42f : 0.2f, 0.18f);
                    s.Left = s.Head + turn * new Vector3(-0.24f, k < 1f ? -0.42f : 0.2f, 0.18f);
                    s.RightRot = turn * (k < 1f ? Quaternion.Euler(70f, 0, 0) : PalmOut);
                    s.LeftRot = turn * (k < 1f ? Quaternion.Euler(70f, 0, 0) : Mirror(PalmOut));
                    break;
                }
                case Gesture.Trip:
                {
                    // Flat on its face, a moment to think about it, and up again.
                    float fall = Mathf.Clamp01(t / 0.35f), rise = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 2f) / 0.8f)), k = fall * fall * (1f - rise);
                    s.Head = Vector3.Lerp(new Vector3(0, 0.68f, 0), new Vector3(0, 0.15f, 0.5f), k);
                    s.Look = Quaternion.Euler(74f * k + (t > 2f ? Mathf.Sin(t * 14f) * 5f * rise : 0f), 0, 4f * k);
                    Both(ref s, Vector3.Lerp(new Vector3(0.24f, 0.1f, 0.2f), new Vector3(0.36f, 0.05f, 0.72f), k), Quaternion.Euler(0, 12f, 0), Curl.Open);
                    break;
                }
                case Gesture.Laugh:
                {
                    float ha = Mathf.Abs(Mathf.Sin(t * 11f));
                    s.Head = new Vector3(0, 0.6f + ha * 0.035f, -0.03f);
                    s.Look = Quaternion.Euler(-14f + ha * 9f, 0, Mathf.Sin(t * 2f) * 7f);
                    s.Left = new Vector3(-0.08f, 0.26f + ha * 0.02f, 0.2f); // holding its belly
                    s.LeftRot = Quaternion.LookRotation(new Vector3(1f, 0.1f, 0.1f), Vector3.forward);
                    s.Right = new Vector3(0.16f, 0.52f + ha * 0.03f, 0.5f);  // and pointing
                    s.RightRot = Quaternion.Euler(-8f, -8f, 0);
                    s.RightCurl = new Curl(0f, 1f, 1f);
                    break;
                }
                case Gesture.Think:
                    s.Look = Quaternion.Euler(-7f, 13f + Mathf.Sin(t * 0.7f) * 6f, 7f);
                    s.Right = new Vector3(0.045f, 0.43f + Mathf.Max(0f, Mathf.Sin(t * 6f)) * 0.012f, 0.2f);
                    s.RightRot = Quaternion.LookRotation(new Vector3(-0.55f, 0.8f, 0.05f), Vector3.forward);
                    s.RightCurl = new Curl(0.2f, 0.9f, 0.9f);
                    s.Left = new Vector3(-0.02f, 0.25f, 0.24f);
                    s.LeftRot = Quaternion.LookRotation(new Vector3(1f, 0.15f, 0), Vector3.forward);
                    break;
                case Gesture.Sleep:
                    // Head on its arms.
                    s.Head = new Vector3(0, 0.44f + Mathf.Sin(t * 1.6f) * 0.012f, 0.13f);
                    s.Look = Quaternion.Euler(52f + Mathf.Sin(t * 1.6f) * 2f, 0, 10f);
                    s.Left = new Vector3(-0.1f, 0.12f, 0.3f);
                    s.Right = new Vector3(0.12f, 0.1f, 0.32f);
                    s.RightRot = Quaternion.Euler(0, -60f, 0);
                    s.LeftRot = Quaternion.Euler(0, 60f, 0);
                    break;
            }
            return s;
        }
    }
}
