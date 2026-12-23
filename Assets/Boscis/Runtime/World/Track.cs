using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>A line through the world with a smooth curve through its points: a race track, a ski run. Knows how far along it you are.</summary>
    public sealed class Track
    {
        public readonly Vector3[] P;
        public readonly float[] Along;
        public readonly bool Loop;
        public float Length { get; private set; }

        public Track(IList<Vector3> through, bool loop, float step = 2f)
        {
            Loop = loop;
            var pts = new List<Vector3>();
            int n = through.Count;
            for (int i = 0; i < (loop ? n : n - 1); i++)
            {
                Vector3 a = At(through, i - 1), b = At(through, i), c = At(through, i + 1), d = At(through, i + 2);
                int k = Mathf.Max(2, Mathf.RoundToInt((c - b).magnitude / step));
                for (int j = 0; j < k; j++) pts.Add(Curve(a, b, c, d, (float)j / k));
            }
            if (!loop) pts.Add(through[n - 1]);
            P = pts.ToArray();
            Along = new float[P.Length];
            for (int i = 1; i < P.Length; i++) Along[i] = Along[i - 1] + (P[i] - P[i - 1]).magnitude;
            Length = Along[P.Length - 1] + (loop ? (P[0] - P[P.Length - 1]).magnitude : 0f);
        }

        Vector3 At(IList<Vector3> t, int i) => Loop ? t[(i % t.Count + t.Count) % t.Count] : t[Mathf.Clamp(i, 0, t.Count - 1)];

        static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
            => 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);

        public int Wrap(int i) => Loop ? (i % P.Length + P.Length) % P.Length : Mathf.Clamp(i, 0, P.Length - 1);
        public Vector3 Way(int i) => (P[Wrap(i + 1)] - P[Wrap(i - 1)]).normalized;
        /// <summary>To the right, level.</summary>
        public Vector3 Right(int i) { Vector3 w = Way(i); return Vector3.Cross(Vector3.up, new Vector3(w.x, 0, w.z)).normalized; }
        /// <summary>How sharply it turns here: degrees per metre, positive = right.</summary>
        public float Bend(int i)
        {
            Vector3 a = Way(i - 2), b = Way(i + 2);
            a.y = b.y = 0;
            return Vector3.SignedAngle(a, b, Vector3.up) / Mathf.Max(0.5f, (P[Wrap(i + 2)] - P[Wrap(i - 2)]).magnitude);
        }

        /// <summary>The nearest point of the line. With a hint only the part around it is searched, so a bridge isn't mistaken for the road under it.</summary>
        public int Nearest(Vector3 at, int hint = -1, int reach = 12)
        {
            int best = 0;
            float d = float.MaxValue;
            int from = hint < 0 ? 0 : hint - reach, to = hint < 0 ? P.Length - 1 : hint + reach;
            for (int i = from; i <= to; i++)
            {
                int k = Wrap(i);
                Vector3 o = P[k] - at;
                o.y *= 2f;
                if (o.sqrMagnitude < d) { d = o.sqrMagnitude; best = k; }
            }
            return best;
        }

        /// <summary>The point this many metres further.</summary>
        public Vector3 Ahead(int i, float metres)
        {
            while (metres > 0f)
            {
                int n = Wrap(i + 1);
                if (n == i) break;
                metres -= (P[n] - P[i]).magnitude;
                i = n;
            }
            return P[i];
        }
    }

    /// <summary>Drive over it and you shoot forward.</summary>
    public class BoostPad : MonoBehaviour
    {
        public static readonly List<BoostPad> All = new List<BoostPad>();
        public float Wide = 1.6f, Long = 2.4f;
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);
        public static BoostPad Under(Vector3 at)
        {
            foreach (var b in All)
            {
                Vector3 p = b.transform.InverseTransformPoint(at);
                if (Mathf.Abs(p.x) < b.Wide && Mathf.Abs(p.z) < b.Long && Mathf.Abs(p.y) < 1f) return b;
            }
            return null;
        }
    }
}
