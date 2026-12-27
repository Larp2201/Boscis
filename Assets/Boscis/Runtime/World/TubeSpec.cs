using UnityEngine;

namespace Boscis
{
    /// <summary>Where the accelerator's tunnel runs on a map, and where its two beams meet.</summary>
    public sealed class TubeSpec
    {
        public Vector3 Middle, Point;
        /// <summary>From the middle of the ring to the middle of the tunnel; the tunnel's own radius; how near is too near.</summary>
        public float Ring, Wide, Near = 7f;
        public bool In(Vector3 p)
        {
            Vector3 d = p - Middle;
            float across = new Vector2(d.x, d.z).magnitude - Ring;
            return across * across + d.y * d.y < Wide * Wide;
        }
    }
}
