using UnityEngine;

namespace Boscis
{
    /// <summary>Sound effects made in code (no audio files needed).</summary>
    public static class Sfx
    {
        static AudioClip _click, _hit, _splat, _growl, _coin, _door, _rumble, _step;
        const int Rate = 22050;

        public static AudioClip Click => _click != null ? _click : (_click = Tone("click", 0.05f, t => Mathf.Sin(t * 2400f * 6.283f) * Env(t, 0.05f)));
        public static AudioClip Hit => _hit != null ? _hit : (_hit = Tone("hit", 0.18f, t => (Noise() * 0.7f + Mathf.Sin(t * 900f * 6.283f) * 0.4f) * Env(t, 0.18f)));
        public static AudioClip Splat => _splat != null ? _splat : (_splat = Tone("splat", 0.35f, t => Noise() * Mathf.Sin(t * 60f) * Env(t, 0.35f)));
        public static AudioClip Growl => _growl != null ? _growl : (_growl = Tone("growl", 1.2f, t => (Mathf.Sin(t * 70f * 6.283f + Mathf.Sin(t * 9f) * 4f) * 0.6f + Noise() * 0.25f) * Env(t, 1.2f)));
        public static AudioClip Coin => _coin != null ? _coin : (_coin = Tone("coin", 0.3f, t => Mathf.Sin(t * (t < 0.08f ? 1320f : 1760f) * 6.283f) * Env(t, 0.3f) * 0.6f));
        public static AudioClip Door => _door != null ? _door : (_door = Tone("door", 0.6f, t => (Mathf.Sin(t * 180f * 6.283f) * 0.4f + Noise() * 0.2f) * Env(t, 0.6f)));
        public static AudioClip Rumble => _rumble != null ? _rumble : (_rumble = Tone("rumble", 2f, t => (Noise() * 0.5f + Mathf.Sin(t * 45f * 6.283f) * 0.5f) * Mathf.Sin(t / 2f * Mathf.PI)));
        public static AudioClip Step => _step != null ? _step : (_step = Tone("step", 0.12f, t => Noise() * Env(t, 0.12f) * 0.6f));

        static readonly System.Collections.Generic.Dictionary<string, AudioClip> More = new System.Collections.Generic.Dictionary<string, AudioClip>();
        static AudioClip Get(string name, float len, Wave f)
        {
            AudioClip c;
            if (More.TryGetValue(name, out c) && c != null) return c;
            return More[name] = Tone(name, len, f);
        }
        static float Sweep(float t, float from, float to, float len) => Mathf.Sin(6.283f * (from * t + (to - from) * t * t / (2f * len)));

        public static AudioClip Shot => Get("shot", 0.22f, t => (Noise() * Mathf.Exp(-t * 28f) + Sweep(t, 320f, 60f, 0.22f) * Mathf.Exp(-t * 18f)) * 0.8f);
        public static AudioClip BigShot => Get("bigshot", 0.5f, t => (Noise() * Mathf.Exp(-t * 12f) + Sweep(t, 200f, 35f, 0.5f) * Mathf.Exp(-t * 8f)) * 0.9f);
        public static AudioClip Pew => Get("pew", 0.16f, t => Sweep(t, 1300f, 240f, 0.16f) * Env(t, 0.16f) * 0.5f);
        public static AudioClip Boom => Get("boom", 1.1f, t => (Noise() * Mathf.Exp(-t * 5f) * 0.8f + Sweep(t, 110f, 25f, 1.1f) * Mathf.Exp(-t * 3.5f)));
        public static AudioClip Splash => Get("splash", 0.7f, t => Noise() * Mathf.Exp(-t * 5f) * (0.5f + 0.5f * Mathf.Sin(t * 60f)) * 0.7f);
        public static AudioClip Power => Get("power", 0.5f, t => Sweep(t, 300f, 1200f, 0.5f) * Env(t, 0.5f) * 0.4f);
        public static AudioClip Bell => Get("bell", 0.9f, t => (Mathf.Sin(t * 880f * 6.283f) + Mathf.Sin(t * 1320f * 6.283f) * 0.5f) * Mathf.Exp(-t * 4f) * 0.4f);
        public static AudioClip ClickEmpty => Get("empty", 0.12f, t => (Mathf.Sin(t * 700f * 6.283f) * 0.5f + Noise() * 0.5f) * Env(t, 0.03f + 0.09f * (t > 0.05f ? 1f : 0f)));
        public static AudioClip Squeak => Get("squeak", 0.25f, t => Sweep(t, 900f, 1500f, 0.25f) * Env(t, 0.25f) * 0.35f);
        public static AudioClip Scream => Get("scream", 1.6f, t => (Sweep(t, 500f, 1100f, 1.6f) * 0.4f + Mathf.Sin(t * 730f * 6.283f + Mathf.Sin(t * 47f) * 6f) * 0.35f + Noise() * 0.2f) * Mathf.Sin(Mathf.Clamp01(t / 1.6f) * Mathf.PI));
        public static AudioClip Win => Get("win", 0.9f, t => Mathf.Sin(t * (t < 0.15f ? 523f : t < 0.3f ? 659f : t < 0.45f ? 784f : 1046f) * 6.283f) * Env(t, 0.9f) * 0.4f);
        public static AudioClip Lose => Get("lose", 0.9f, t => Mathf.Sin(t * (t < 0.25f ? 392f : t < 0.5f ? 330f : 262f) * 6.283f) * Env(t, 0.9f) * 0.4f);

        /// <summary>One second that loops without a click: every wave fits in it exactly.</summary>
        public static AudioClip Engine => Get("engine", 1f, t => (Mathf.Sin(t * 58f * 6.283185f) * 0.5f + Mathf.Sin(t * 116f * 6.283185f + Mathf.Sin(t * 29f * 6.283185f) * 1.2f) * 0.32f + Mathf.Sin(t * 29f * 6.283185f) * 0.3f) * (0.8f + 0.2f * Mathf.Sin(t * 14f * 6.283185f)) * 0.7f);

        /// <summary>Sounds that travel over the network by number.</summary>
        public static AudioClip ByIndex(int i)
        {
            switch (i)
            {
                case 0: return Click; case 1: return Hit; case 2: return Splat; case 3: return Growl; case 4: return Coin; case 5: return Door;
                case 6: return Boom; case 7: return Splash; case 8: return Power; case 9: return Bell; case 10: return ClickEmpty; case 11: return Squeak;
                case 12: return Scream; case 13: return Win; case 14: return Lose; default: return Step;
            }
        }

        public static void Play(AudioClip clip, Vector3 at, float volume = 1f)
        {
            if (clip != null) AudioSource.PlayClipAtPoint(clip, at, volume);
        }

        static float Env(float t, float len) => Mathf.Clamp01(1f - t / len) * Mathf.Clamp01(t * 200f);

        static uint _seed = 12345;
        static float Noise()
        {
            _seed = _seed * 1664525u + 1013904223u;
            return ((_seed >> 8) & 0xffff) / 32768f - 1f;
        }

        delegate float Wave(float t);

        static AudioClip Tone(string name, float seconds, Wave f)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(f(i / (float)Rate), -1f, 1f);
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
