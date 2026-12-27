using System;

namespace Boscis.Core
{
    /// <summary>Battle Royale's circle: it waits, then it moves and shrinks to a new one inside the old one, five times.</summary>
    public sealed class Ring
    {
        public struct Stage { public float Wait, Close, Size; public int Sting; }
        public static readonly Stage[] Stages =
        {
            new Stage { Wait = 45, Close = 35, Size = 0.60f, Sting = 3 }, new Stage { Wait = 28, Close = 28, Size = 0.55f, Sting = 5 }, new Stage { Wait = 20, Close = 24, Size = 0.50f, Sting = 8 },
            new Stage { Wait = 14, Close = 20, Size = 0.42f, Sting = 12 }, new Stage { Wait = 10, Close = 24, Size = 0.08f, Sting = 18 },
        };
        public int Step { get; private set; }
        public bool Closing { get; private set; }
        public float Left { get; private set; }
        public float X { get; private set; } public float Z { get; private set; } public float R { get; private set; }
        public float NextX { get; private set; } public float NextZ { get; private set; } public float NextR { get; private set; }
        public int Sting => Stages[Math.Min(Step, Stages.Length - 1)].Sting;
        public bool Over => Step >= Stages.Length;
        float _fromX, _fromZ, _fromR;
        readonly Random _rng;

        public Ring(float x, float z, float r, Random rng) { X = x; Z = z; R = r; _rng = rng; Left = Stages[0].Wait; Aim(); }

        void Aim()
        {
            if (Over) { NextX = X; NextZ = Z; NextR = R; return; }
            NextR = R * Stages[Step].Size;
            double a = _rng.NextDouble() * Math.PI * 2, d = Math.Sqrt(_rng.NextDouble()) * (R - NextR) * 0.85;
            NextX = X + (float)(Math.Cos(a) * d); NextZ = Z + (float)(Math.Sin(a) * d);
        }

        /// <summary>True when it starts to close or has just stopped.</summary>
        public bool Tick(float dt)
        {
            if (Over) return false;
            Left -= dt;
            if (Closing)
            {
                float k = 1f - Math.Max(0f, Left) / Stages[Step].Close;
                X = _fromX + (NextX - _fromX) * k; Z = _fromZ + (NextZ - _fromZ) * k; R = _fromR + (NextR - _fromR) * k;
            }
            if (Left > 0f) return false;
            if (!Closing) { Closing = true; Left = Stages[Step].Close; _fromX = X; _fromZ = Z; _fromR = R; return true; }
            Closing = false;
            Step++;
            Left = Over ? 0f : Stages[Step].Wait;
            Aim();
            return true;
        }

        public bool Inside(float x, float z, float slack = 0f) { float dx = x - X, dz = z - Z, r = Math.Max(0.5f, R - slack); return dx * dx + dz * dz <= r * r; }
        public static float Long { get { float t = 0; foreach (var s in Stages) t += s.Wait + s.Close; return t; } }
    }
}
