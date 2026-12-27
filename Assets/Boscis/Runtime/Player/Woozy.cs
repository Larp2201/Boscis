using UnityEngine;

namespace Boscis
{
    /// <summary>What a pint does: for twenty seconds the world breathes, the edges go dark and your hands push a bit to the side. More pints, more of it, up to a point.</summary>
    public sealed class Woozy : MonoBehaviour
    {
        const float For = 20f;
        static Woozy _me;
        static float _left, _much;
        static readonly int Id = Shader.PropertyToID("_BoscisWoozy");
        /// <summary>0 to 1: how far gone you are. Sway: which way your hands go wrong.</summary>
        public static float Now { get; private set; }
        public static float Sway => Now * (Mathf.Sin(Time.time * 1.15f) + 0.4f * Mathf.Sin(Time.time * 2.7f));

        /// <summary>How dark the edges are (PlayerRig.Rush draws them).</summary>
        public static float Dim => Now * (0.42f + 0.25f * Mathf.Sin(Time.time * 1.9f));

        public static void Drink(float more)
        {
            _much = Mathf.Min(1f, Mathf.Max(_much, 0.35f) + more);
            _left = For;
            if (_me == null) _me = new GameObject("Woozy").AddComponent<Woozy>();
        }

        public static void Sober() { _left = 0f; _much = 0f; Now = 0f; Shader.SetGlobalFloat(Id, 0f); }

        void Update()
        {
            var g = Game.Instance;
            _left -= Time.deltaTime;
            float want = _left <= 0f || g == null || g.Player == null || g.Player.Dead ? 0f : _much * Mathf.Clamp01(_left / 4f);
            Now = Mathf.MoveTowards(Now, want, Time.deltaTime * 0.35f);
            Shader.SetGlobalFloat(Id, Now);
            if (Now > 0f || _left > 0f) return;
            Sober();
            Destroy(gameObject);
            _me = null;
        }
    }
}
