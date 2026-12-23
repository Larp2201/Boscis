using System.Numerics;

namespace Boscis.Core
{
    /// <summary>Ring buffer of recent velocities; the average is what you get when you let go of a wall.</summary>
    public sealed class VelocityHistory
    {
        readonly Vector3[] _samples;
        int _count, _next;

        public VelocityHistory(int size) { _samples = new Vector3[size < 1 ? 1 : size]; }

        public void Add(Vector3 v)
        {
            _samples[_next] = v;
            _next = (_next + 1) % _samples.Length;
            if (_count < _samples.Length) _count++;
        }

        public void Clear() { _count = 0; _next = 0; }

        public Vector3 Average
        {
            get
            {
                if (_count == 0) return Vector3.Zero;
                var sum = Vector3.Zero;
                for (int i = 0; i < _count; i++) sum += _samples[i];
                return sum / _count;
            }
        }
    }

    public static class LocomotionMath
    {
        /// <summary>Gorilla-style jump: fast throws get multiplied, slow ones don't, and nothing beats maxSpeed.</summary>
        public static Vector3 ReleaseVelocity(Vector3 average, float jumpMultiplier, float maxSpeed, float boostAbove)
        {
            var v = average;
            if (v.Length() > boostAbove) v *= jumpMultiplier;
            float len = v.Length();
            if (len > maxSpeed) v = v / len * maxSpeed;
            return v;
        }

        /// <summary>Playing a monster this many times the size of a monkey: how fast you go and how hard you push off, compared to one. The bigger, the faster and bouncier.</summary>
        public static float Pace(float size) => 1.12f + (size - 1f) * 0.85f;
    }
}
