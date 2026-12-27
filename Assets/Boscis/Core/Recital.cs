using System;
using System.Collections.Generic;

namespace Boscis.Core
{
    /// <summary>What somebody did on the stage of the talent show, and what the jury gives for it.</summary>
    public enum Act { Nothing, Speech, Singing, Magic }

    /// <summary>
    /// Listens to a microphone and tells talking from singing. Somebody who sings stays on a note for a while; in talking the pitch slides all the time.
    /// Nothing is kept: only how long there was talking and how long there was a held note.
    /// </summary>
    public sealed class Recital
    {
        /// <summary>Quieter than this is nobody saying anything.</summary>
        public const float Quiet = 0.012f;
        /// <summary>A note counts when it's held this long (seconds), and doesn't leave this many semitones round its middle.</summary>
        public const float Held = 0.32f, Steady = 0.9f;

        /// <summary>Seconds with a voice in them, and how many of those were held notes.</summary>
        public float Voice { get; private set; }
        public float Notes { get; private set; }
        readonly List<float> _run = new List<float>();
        float _runTime;

        public static int Marks(Act a) { return a == Act.Magic ? 9 : a == Act.Singing ? 7 : a == Act.Speech ? 3 : 0; }

        public Act Verdict { get { return Voice < 1.5f ? Act.Nothing : Notes > 1.2f && Notes > Voice * 0.3f ? Act.Singing : Act.Speech; } }

        public void Clear() { Voice = Notes = _runTime = 0f; _run.Clear(); }

        /// <summary>The next bit of sound: about a 25th of a second at a time.</summary>
        public void Hear(float[] s, int n, int rate)
        {
            float time = (float)n / rate, sum = 0f;
            for (int i = 0; i < n; i++) sum += s[i] * s[i];
            if (Math.Sqrt(sum / n) < Quiet) { Break(); return; }
            Voice += time;
            float hz = Pitch(s, n, rate);
            if (hz <= 0f) { Break(); return; }
            float note = 12f * (float)Math.Log(hz / 55.0, 2.0);
            if (_run.Count > 0)
            {
                float mid = 0f;
                foreach (float x in _run) mid += x;
                mid /= _run.Count;
                if (Math.Abs(note - mid) > Steady) Break();
            }
            _run.Add(note);
            float was = _runTime;
            _runTime += time;
            // Long enough: all of it counts, from its beginning.
            if (_runTime >= Held) Notes += was >= Held ? time : _runTime;
        }

        void Break() { _run.Clear(); _runTime = 0f; }

        /// <summary>How high a voice is in this bit, in hertz; 0 = no clear pitch (a hiss, a click, a few people at once).</summary>
        public static float Pitch(float[] s, int n, int rate)
        {
            int lo = rate / 700, hi = Math.Min(rate / 75, n / 2), at = 0;
            var c = new float[hi + 2];
            float best = 0f;
            for (int lag = lo; lag <= hi; lag++)
            {
                float a = 0f, b = 0f, d = 0f;
                for (int i = 0; i + lag < n; i++) { a += s[i] * s[i + lag]; b += s[i] * s[i]; d += s[i + lag] * s[i + lag]; }
                c[lag] = a / (float)Math.Sqrt(b * d + 1e-9f);
                if (c[lag] > best) best = c[lag];
            }
            if (best < 0.6f) return 0f;
            // The first top that's nearly as good as the best one: later ones are the same note, an octave down.
            for (int lag = lo + 1; lag < hi; lag++) if (c[lag] > best * 0.9f && c[lag] >= c[lag - 1] && c[lag] >= c[lag + 1]) { at = lag; break; }
            if (at == 0) return 0f;
            float l = c[at - 1], m = c[at], r = c[at + 1], bend = l - 2f * m + r, off = Math.Abs(bend) > 1e-6f ? 0.5f * (l - r) / bend : 0f;
            return rate / (at + off);
        }
    }
}
