using System;

namespace Boscis.Core
{
    /// <summary>Secret random countdown until Bun-Bun splits open. Tick returns true exactly once.</summary>
    public sealed class BunBunTimer
    {
        public float HatchAt { get; }
        public float Elapsed { get; private set; }
        public bool Hatched { get; private set; }

        public BunBunTimer(Random rng, float minSeconds, float maxSeconds)
        {
            HatchAt = minSeconds + (float)rng.NextDouble() * (maxSeconds - minSeconds);
        }

        public bool Tick(float dt)
        {
            if (Hatched) return false;
            Elapsed += dt;
            if (Elapsed < HatchAt) return false;
            Hatched = true;
            return true;
        }
    }
}
