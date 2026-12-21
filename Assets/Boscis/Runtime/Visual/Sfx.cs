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
