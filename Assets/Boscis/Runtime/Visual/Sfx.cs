using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// Every sound in the game by name. If there are recordings for it in Resources/Sfx/(name)/ one of those plays (a different one
    /// each time); otherwise it's made in code here.
    /// </summary>
    public static class Sfx
    {
        const int Rate = 22050;

        // ---- everyday
        public static AudioClip Click => Get("click", 0.05f, t => Mathf.Sin(t * 2400f * 6.283f) * Env(t, 0.05f));
        /// <summary>A key of an old keyboard going down.</summary>
        public static AudioClip Key => Get("key", 0.06f, t => (Noise() * 0.5f + Mathf.Sin(t * 1300f * 6.283f) * 0.3f) * Mathf.Exp(-t * 90f));
        public static AudioClip Hit => Get("hit", 0.18f, t => (Noise() * 0.7f + Mathf.Sin(t * 900f * 6.283f) * 0.4f) * Env(t, 0.18f));
        public static AudioClip Splat => Get("splat", 0.45f, t => (Low(0.35f) * 1.6f * Mathf.Exp(-t * 7f) + Mathf.Sin(6.283f * (150f * t - 120f * t * t)) * 0.4f * Mathf.Exp(-t * 12f)) * (0.6f + 0.4f * Mathf.Sin(t * 74f)));
        public static AudioClip Rip => Get("rip", 0.7f, t => (Noise() * (Mathf.Repeat(t * 46f, 1f) < 0.45f ? 1f : 0.2f) * 0.5f + Low(0.2f) * 1.3f) * Mathf.Exp(-Mathf.Abs(t - 0.22f) * 6f));
        public static AudioClip Coin => Get("coin", 0.3f, t => Mathf.Sin(t * (t < 0.08f ? 1320f : 1760f) * 6.283f) * Env(t, 0.3f) * 0.6f);
        public static AudioClip Door => Get("door", 0.9f, t => (Mathf.Sin(t * 95f * 6.283f + Mathf.Sin(t * 31f) * 5f) * 0.35f + Low(0.3f) * 0.7f) * Mathf.Sin(Mathf.Clamp01(t / 0.9f) * 3.1416f));
        public static AudioClip Rumble => Get("rumble", 2f, t => (Low(0.06f) * 2.2f + Mathf.Sin(t * 45f * 6.283f) * 0.4f) * Mathf.Sin(t / 2f * Mathf.PI));
        public static AudioClip Step => Get("step", 0.14f, t => Low(0.4f) * Env(t, 0.14f) * 1.1f);
        public static AudioClip Power => Get("power", 0.5f, t => Sweep(t, 300f, 1200f, 0.5f) * Env(t, 0.5f) * 0.4f);
        public static AudioClip Bell => Get("bell", 0.9f, t => (Mathf.Sin(t * 880f * 6.283f) + Mathf.Sin(t * 1320f * 6.283f) * 0.5f) * Mathf.Exp(-t * 4f) * 0.4f);
        public static AudioClip Squeak => Get("squeak", 0.25f, t => Sweep(t, 900f, 1500f, 0.25f) * Env(t, 0.25f) * 0.35f);
        public static AudioClip Win => Get("win", 0.9f, t => Mathf.Sin(t * (t < 0.15f ? 523f : t < 0.3f ? 659f : t < 0.45f ? 784f : 1046f) * 6.283f) * Env(t, 0.9f) * 0.4f);
        public static AudioClip Lose => Get("lose", 0.9f, t => Mathf.Sin(t * (t < 0.25f ? 392f : t < 0.5f ? 330f : 262f) * 6.283f) * Env(t, 0.9f) * 0.4f);
        /// <summary>A handful of bubbles: each one a short note that slides up.</summary>
        public static AudioClip Bubbles => Get("bubbles", 0.75f, t =>
        {
            float s = 0f;
            for (int k = 0; k < 7; k++)
            {
                float at = t - k * 0.085f - (k * 37 % 11) * 0.004f;
                if (at > 0f) s += Mathf.Sin(6.283f * (300f + (k * 53 % 7) * 70f) * (at + at * at * 3.2f)) * Mathf.Exp(-at * 24f) * Mathf.Min(1f, at * 300f);
            }
            return s * 0.42f;
        });
        public static AudioClip Burp => Get("burp", 0.75f, t => ((Mathf.Repeat(t * Mathf.Lerp(74f, 52f, t), 1f) < 0.4f ? 0.7f : -0.25f) + Low(0.3f) * 0.5f) * Mathf.Clamp01(t * 25f) * Mathf.Clamp01((0.75f - t) * 5f) * 0.6f);
        public static AudioClip Gulp => Get("gulp", 0.3f, t => Mathf.Sin(6.283f * (210f * t - 260f * t * t)) * Mathf.Exp(-t * 11f) * Mathf.Min(1f, t * 120f) * 0.6f);
        public static AudioClip Splash => Get("splash", 0.7f, t => Noise() * Mathf.Exp(-t * 5f) * (0.5f + 0.5f * Mathf.Sin(t * 60f)) * 0.7f);
        public static AudioClip Torch => Get("torch", 0.07f, t => (Mathf.Sin(t * 1700f * 6.283f) * 0.4f + Noise() * 0.4f) * Env(t, 0.02f + 0.05f * (t > 0.03f ? 1f : 0f)));

        // ---- hands on things
        /// <summary>A hand landing on something: "hard", "wood", "metal" or "soft".</summary>
        public static AudioClip Tap(string what) => Get("tap_" + what, 0.12f, t => Low(0.4f) * Env(t, 0.12f));
        public static AudioClip BloodDrip => Get("blooddrip", 0.12f, t => Sweep(t, 500f, 900f, 0.07f) * Mathf.Exp(-t * 40f) * 0.3f);

        // ---- things that live here (World/Critters.cs) and things to play with (Hub/Toys.cs)
        public static AudioClip Monkey => Get("monkey", 0.4f, t => Sweep(t, 420f, 640f, 0.4f) * Env(t, 0.4f) * 0.3f);
        public static AudioClip Munch => Get("munch", 0.5f, t => Noise() * 0.3f * Mathf.Max(0f, Mathf.Sin(t * 25f)));
        public static AudioClip Snore => Get("snore", 1.2f, t => Low(0.1f) * (0.5f + 0.5f * Mathf.Sin(t * 190f)) * Mathf.Sin(Mathf.Clamp01(t / 1.2f) * 3.1416f));
        public static AudioClip Chirp => Get("chirp", 0.2f, t => Sweep(t, 2600f, 3600f, 0.2f) * Env(t, 0.2f) * 0.2f);
        public static AudioClip Gull => Get("gull", 0.4f, t => Sweep(t, 1500f, 900f, 0.4f) * Env(t, 0.4f) * 0.2f);
        public static AudioClip Coo => Get("coo", 0.6f, t => Mathf.Sin(t * 450f * 6.283f) * Env(t, 0.6f) * 0.2f);
        public static AudioClip Flap => Get("flap", 0.6f, t => Low(0.4f) * Mathf.Max(0f, Mathf.Sin(t * 70f)) * Env(t, 0.6f));
        public static AudioClip Bat => Get("bat", 0.2f, t => Mathf.Sin(t * 5600f * 6.283f) * Mathf.Max(0f, Mathf.Sin(t * 110f)) * 0.08f);
        public static AudioClip Rat => Get("rat", 0.2f, t => Sweep(t, 2400f, 3000f, 0.2f) * Env(t, 0.2f) * 0.15f);
        public static AudioClip Bleep => Get("bleep", 0.2f, t => Mathf.Sin(t * (t < 0.1f ? 900f : 1350f) * 6.283f) * Env(t, 0.2f) * 0.2f);
        public static AudioClip BongoLow => Get("bongo_low", 0.4f, t => Mathf.Sin(t * 150f * 6.283f) * Mathf.Exp(-t * 13f) * 0.6f);
        public static AudioClip BongoHigh => Get("bongo_high", 0.3f, t => Mathf.Sin(t * 232f * 6.283f) * Mathf.Exp(-t * 15f) * 0.5f);
        /// <summary>A C on the piano, 0 = the lowest octave of five.</summary>
        public static AudioClip PianoKey(int octave)
        {
            float f = 65.41f * Mathf.Pow(2f, octave), fade = 1.6f + octave * 0.7f;
            return Get("piano" + octave, 2.2f, t => (Mathf.Sin(t * f * 6.283f) + 0.5f * Mathf.Sin(t * f * 2.001f * 6.283f) * Mathf.Exp(-t * fade) + 0.28f * Mathf.Sin(t * f * 3.004f * 6.283f) * Mathf.Exp(-t * fade * 1.8f) + 0.14f * Mathf.Sin(t * f * 4.01f * 6.283f) * Mathf.Exp(-t * fade * 2.6f)) * Mathf.Exp(-t * fade) * Mathf.Clamp01(t * 400f) * 0.3f);
        }
        public static AudioClip Marimba => Get("marimba", 0.9f, t => Mathf.Sin(t * 261.6f * 6.283f) * Mathf.Exp(-t * 5.5f) * 0.5f);
        // ---- the band
        public static AudioClip Kick => Get("drum_kick", 0.45f, t => Mathf.Sin((58f * t + 9f * (1f - Mathf.Exp(-t * 28f)) / 6.283f * 2.6f) * 6.283f) * Mathf.Exp(-t * 9f) * 0.95f + Noise() * 0.18f * Mathf.Exp(-t * 160f));
        public static AudioClip Snare => Get("drum_snare", 0.32f, t => (Noise() - Low(0.25f)) * 0.75f * Mathf.Exp(-t * 17f) + (Mathf.Sin(t * 186f * 6.283f) + 0.6f * Mathf.Sin(t * 331f * 6.283f)) * 0.42f * Mathf.Exp(-t * 26f));
        public static AudioClip Tom => Get("drum_tom", 0.6f, t => Mathf.Sin((112f * t + 0.9f * (1f - Mathf.Exp(-t * 16f))) * 6.283f) * Mathf.Exp(-t * 7.5f) * 0.8f + Noise() * 0.12f * Mathf.Exp(-t * 90f));
        public static AudioClip Hat => Get("drum_hat", 0.12f, t => { float n = Noise(); return (n - Low(0.75f)) * 0.75f * Mathf.Exp(-t * 48f); });
        public static AudioClip Crash => Get("drum_crash", 1.9f, t => { float n = Noise(); return (n - Low(0.6f)) * 0.62f * Mathf.Exp(-t * 2.4f) + Metal(t, 1f) * 0.10f * Mathf.Exp(-t * 2.8f); });
        public static AudioClip Ride => Get("drum_ride", 1.3f, t => { float n = Noise(); return Metal(t, 1.6f) * 0.17f * Mathf.Exp(-t * 3.4f) + (n - Low(0.7f)) * 0.22f * Mathf.Exp(-t * 5f); });
        static float Metal(float t, float k) => Mathf.Sin(t * 2093f * k * 6.283f) + Mathf.Sin(t * 2971f * k * 6.283f) + Mathf.Sin(t * 3767f * k * 6.283f) + Mathf.Sin(t * 4519f * k * 6.283f);
        static float Saw(float x) => (x - Mathf.Floor(x)) * 2f - 1f;
        /// <summary>For the band: a fat bass string, a brass horn, an old keyboard, and somebody singing "wah". All of them a C.</summary>
        public static AudioClip BassNote => Get("band_bass", 0.9f, t => (Mathf.Sin(t * 65.4f * 6.283f) + 0.45f * Mathf.Sin(t * 130.8f * 6.283f) * Mathf.Exp(-t * 6f) + 0.2f * Saw(t * 65.4f) * Mathf.Exp(-t * 14f)) * Mathf.Exp(-t * 3.2f) * 0.6f);
        public static AudioClip BrassNote => Get("band_horn", 0.6f, t => { float v = t * 261.6f + 0.004f * Mathf.Sin(t * 34f) * 6f, e = Mathf.Clamp01(t * 28f) * Mathf.Clamp01((0.6f - t) * 9f), s = 0; for (int k = 1; k < 9; k++) s += Mathf.Sin(v * k * 6.283f) / k * Mathf.Clamp01(1.3f - k * 0.12f + e * 0.3f); return s * e * 0.32f; });
        public static AudioClip Keys => Get("band_keys", 0.9f, t => { float s = Saw(t * 261.6f) + Saw(t * 262.9f) + 0.6f * Mathf.Sin(t * 523.2f * 6.283f); return s * 0.17f * Mathf.Clamp01(t * 90f) * Mathf.Exp(-t * 3.4f); });
        public static AudioClip Wah => Get("band_wah", 0.55f, t => { float v = t * 196f + 0.012f * Mathf.Sin(t * 38f), e = Mathf.Clamp01(t * 20f) * Mathf.Clamp01((0.55f - t) * 7f), o = Mathf.Lerp(3f, 6.5f, Mathf.Clamp01(t * 6f)), s = 0; for (int k = 1; k < 12; k++) s += Mathf.Sin(v * k * 6.283f) * Mathf.Exp(-(k - o) * (k - o) * 0.16f); return s * e * 0.24f; });
        /// <summary>One string of an electric guitar, a low E, through an amp that's a bit too loud.</summary>
        public static AudioClip Guitar
        {
            get
            {
                // A string is a wave going round in a loop that gets softer every time (Karplus and Strong).
                var line = new float[Mathf.RoundToInt(Rate / 82.41f)];
                int at = 0;
                bool set = false;
                return Get("guitar", 2.6f, t =>
                {
                    if (!set) { set = true; var r = new System.Random(4); for (int i = 0; i < line.Length; i++) line[i] = (float)r.NextDouble() * 2f - 1f; }
                    int b = (at + 1) % line.Length;
                    float s = line[at];
                    line[at] = (line[at] + line[b]) * 0.4985f;
                    at = b;
                    float x = s * 3.2f;
                    return x / (1f + Mathf.Abs(x)) * 0.62f;
                });
            }
        }
        public static AudioClip Crickets => Loop("crickets", 2f, t => Mathf.Sin(t * 4400f * 6.283185f) * Mathf.Max(0f, Mathf.Sin(t * 30f * 6.283185f)) * 0.04f);
        public static AudioClip Brook => Loop("brook", 5f, t => { float n = Noise(); return (n - Low(0.35f)) * 0.12f * (0.75f + 0.25f * Mathf.Sin(t * 7f) * Mathf.Sin(t * 2.6f)) + Low(0.2f) * 0.18f; });
        public static AudioClip RainLoop => Loop("rain", 4f, t => { float n = Noise(), drop = Mathf.Repeat(t * 37.3f + Mathf.Sin(t * 91f) * 3f, 1f); return (n - Low(0.55f)) * 0.16f + Low(0.12f) * 0.22f + (drop < 0.04f ? n * 0.14f : 0f); });
        public static AudioClip Radio => Loop("radio", 2f, t => Mathf.Sin(t * 220f * 6.283185f) * 0.1f);

        // ---- mining
        public static AudioClip Pick => Get("pick", 0.3f, t => (Mathf.Sin(t * 2150f * 6.283f) * 0.35f + Mathf.Sin(t * 3480f * 6.283f) * 0.22f) * Mathf.Exp(-t * 22f) + Noise() * 0.7f * Mathf.Exp(-t * 60f) + Low(0.25f) * Mathf.Exp(-t * 26f));
        public static AudioClip RockBreak => Get("rockbreak", 0.9f, t => Low(0.3f) * 1.5f * Mathf.Exp(-t * 5f) * (0.55f + 0.45f * Mathf.Sign(Mathf.Sin(t * 53f + Mathf.Sin(t * 17f) * 4f))) + Noise() * 0.4f * Mathf.Exp(-t * 18f));
        public static AudioClip Pebble => Get("pebble", 0.22f, t => Low(0.6f) * Mathf.Exp(-t * 30f) + Mathf.Sin(t * 1100f * 6.283f) * 0.25f * Mathf.Exp(-t * 45f));

        // ---- guns and power
        public static AudioClip Shot => Get("shot", 0.28f, t => (Noise() * Mathf.Exp(-t * 30f) + Low(0.2f) * 1.6f * Mathf.Exp(-t * 11f) + Sweep(t, 320f, 60f, 0.28f) * Mathf.Exp(-t * 18f)) * 0.75f);
        public static AudioClip Revolver => Get("shot_revolver", 0.7f, t => (Noise() * Mathf.Exp(-t * 20f) + Low(0.15f) * 2f * Mathf.Exp(-t * 8f)) * 0.75f);
        public static AudioClip Rattle => Get("shot_minigun", 0.2f, t => (Noise() * Mathf.Exp(-t * 30f) + Low(0.2f) * 1.6f * Mathf.Exp(-t * 14f)) * 0.7f);
        public static AudioClip Buckshot => Get("shot_shotgun", 0.8f, t => (Noise() * Mathf.Exp(-t * 14f) + Low(0.12f) * 2.2f * Mathf.Exp(-t * 5f)) * 0.8f);
        public static AudioClip Launch => Get("launch", 0.8f, t => (Noise() * Mathf.Exp(-t * 5f) * 0.6f + Low(0.12f) * 2f * Mathf.Exp(-t * 7f)) * 0.8f);
        public static AudioClip BigShot => Get("bigshot", 0.7f, t => (Noise() * Mathf.Exp(-t * 16f) + Low(0.12f) * 2.2f * Mathf.Exp(-t * 5f) + Sweep(t, 200f, 35f, 0.7f) * Mathf.Exp(-t * 8f)) * 0.8f);
        public static AudioClip Pew => Get("pew", 0.16f, t => Sweep(t, 1300f, 240f, 0.16f) * Env(t, 0.16f) * 0.5f);
        public static AudioClip Boom => Get("boom", 1.6f, t => Noise() * Mathf.Exp(-t * 9f) * 0.6f + Low(0.07f) * 3f * Mathf.Exp(-t * 2.8f) + Sweep(t, 110f, 25f, 1.6f) * Mathf.Exp(-t * 3.5f) * 0.6f);
        /// <summary>A revolver's hammer being pulled back; its cylinder being spun; a gun sliding over a table.</summary>
        public static AudioClip Cock => Get("cock", 0.18f, t => (Noise() * 0.6f + Mathf.Sin(t * 1500f * 6.283f) * 0.4f) * (Mathf.Exp(-t * 90f) + (t > 0.09f ? Mathf.Exp(-(t - 0.09f) * 70f) : 0f)));
        public static AudioClip Whoosh2 => Get("boost", 0.7f, t => (Low(0.12f + t * 0.3f) * 1.6f + Mathf.Sin(t * (300f + t * 900f) * 6.283f) * 0.14f) * Mathf.Sin(Mathf.Clamp01(t / 0.7f) * Mathf.PI));
        public static AudioClip Thud => Get("thud", 0.4f, t => (Mathf.Sin(6.283f * (52f * t + 14f * (1f - Mathf.Exp(-t * 26f)) / 26f * 6f)) * Mathf.Exp(-t * 13f) + Low(0.1f) * 1.4f * Mathf.Exp(-t * 20f)) * 0.9f);
        public static AudioClip Swish => Get("swish", 0.24f, t => Low(0.35f) * 1.5f * Mathf.Pow(Mathf.Sin(Mathf.Clamp01(t / 0.24f) * Mathf.PI), 2f));
        /// <summary>Horses: one hoof on the ground, and what they have to say about it.</summary>
        public static AudioClip Hoof => Get("hoof", 0.14f, t => (Low(0.22f) * 2.2f * Mathf.Exp(-t * 55f) + Mathf.Sin(t * 210f * 6.283f) * Mathf.Exp(-t * 48f) * 0.6f));
        public static AudioClip Neigh => Get("neigh", 1.1f, t => { float f = Mathf.Lerp(1350f, 520f, t / 1.1f) + 130f * Mathf.Sin(t * 75f); return (Mathf.Sin(t * f * 6.283f) * 0.5f + Mathf.Sin(t * f * 12.566f) * 0.25f + Noise() * 0.12f) * Mathf.Sin(Mathf.Clamp01(t / 1.1f) * Mathf.PI) * 0.7f; });
        /// <summary>An arrow that hits wood, and the string being pulled.</summary>
        public static AudioClip Snip => Get("snip", 0.55f, t => { float k = t % 0.18f; return (Low(0.7f) * Mathf.Exp(-k * 70f) + Mathf.Sin(t * 5200f * 6.283f) * Mathf.Exp(-k * 45f) * 0.25f) * 0.8f; });
        public static AudioClip Stuck => Get("stuck", 0.3f, t => Low(0.4f) * 2f * Mathf.Exp(-t * 60f) + Mathf.Sin(t * 130f * 6.283f) * Mathf.Exp(-t * 14f) * 0.4f);
        public static AudioClip String => Get("string", 0.4f, t => (Mathf.Repeat(t * 38f, 1f) < 0.12f ? 0.5f : 0f) * Noise() * (0.3f + t));
        /// <summary>A horn over the whole field.</summary>
        public static AudioClip Horn => Get("horn", 2.6f, t => { float e = Mathf.Clamp01(t * 6f) * Mathf.Clamp01((2.6f - t) * 1.6f), f = 146f + 6f * Mathf.Clamp01(t * 3f); return (Mathf.Sin(t * f * 6.283f) + 0.6f * Mathf.Sin(t * f * 12.566f) + 0.35f * Mathf.Sin(t * f * 18.85f) + 0.2f * Mathf.Sin(t * f * 25.13f)) * 0.36f * e; });
        /// <summary>A pan, a fish, a rubber chicken, a plunger, something that pops out of a pipe, and somebody who shouldn't have.</summary>
        public static AudioClip Bong => Get("bong", 1.3f, t => (Mathf.Sin(t * 612f * 6.283f) * 0.5f + Mathf.Sin(t * 1387f * 6.283f) * 0.28f + Mathf.Sin(t * 2210f * 6.283f) * 0.16f) * Mathf.Exp(-t * 4.2f) + Noise() * 0.5f * Mathf.Exp(-t * 160f));
        public static AudioClip Slap => Get("slap", 0.22f, t => (Noise() * 0.8f + Low(0.4f)) * Mathf.Exp(-t * 34f) + Low(0.15f) * 1.6f * Mathf.Exp(-t * 18f));
        public static AudioClip Squawk => Get("squawk", 0.62f, t => { float f = 720f + 420f * Mathf.Sin(Mathf.Clamp01(t / 0.62f) * 3.1416f) + 26f * Mathf.Sin(t * 190f); return Mathf.Clamp(Mathf.Sin(t * f * 6.283f) * 1.8f, -0.55f, 0.55f) * Mathf.Sin(Mathf.Clamp01(t / 0.62f) * 3.1416f); });
        public static AudioClip Plunge => Get("plunge", 0.3f, t => Mathf.Sin(6.283f * (180f * t + 520f * t * t)) * 0.6f * Mathf.Sin(Mathf.Clamp01(t / 0.3f) * 3.1416f) + Noise() * 0.4f * Mathf.Exp(-t * 90f));
        public static AudioClip Pop => Get("pop", 0.16f, t => Mathf.Sin(6.283f * (260f * t + 900f * t * t)) * Mathf.Exp(-t * 26f) * 0.9f);
        public static AudioClip Cough => Get("cough", 0.9f, t => { float u = Mathf.Repeat(t, 0.32f); return t > 0.88f ? 0f : (Low(0.5f) * 2f + Mathf.Sin(t * 210f * 6.283f + Mathf.Sin(t * 60f) * 3f) * 0.3f) * Mathf.Exp(-u * 17f) * Mathf.Clamp01(u * 90f); });
        public static AudioClip Charge => Get("charge", 1.0f, t => (Mathf.Sin(6.283f * (180f * t + 520f * t * t)) * 0.35f + Mathf.Sin(6.283f * (363f * t + 1040f * t * t)) * 0.18f) * Mathf.Clamp01(t * 2f));
        public static AudioClip Zap => Get("zap", 0.9f, t => (Mathf.Sin(6.283f * (1500f * t - 1150f * t * t)) * 0.45f + Noise() * 0.5f * Mathf.Exp(-t * 22f)) * Mathf.Exp(-t * 4.5f) + Low(0.1f) * 2.4f * Mathf.Exp(-t * 8f));
        public static AudioClip Chain => Loop("chainsaw", 1f, t => Mathf.Clamp((Mathf.Repeat(t * 96f, 1f) - 0.5f) * 1.3f + Mathf.Sin(t * 288f * 6.283185f) * 0.35f + Noise() * 0.22f, -0.8f, 0.8f) * (0.75f + 0.25f * Mathf.Sin(t * 24f * 6.283185f)));
        public static AudioClip ChainIdle => Loop("chainidle", 1f, t => (Mathf.Repeat(t * 26f, 1f) - 0.5f) * 0.6f * (Mathf.Repeat(t * 13f, 1f) < 0.5f ? 1f : 0.55f) + Low(0.2f) * 0.8f);
        public static AudioClip FireLoop => Loop("fireloop", 1.5f, t => Low(0.3f) * 1.5f + Noise() * 0.06f);
        public static AudioClip Clink => Get("tap_metal", 0.12f, t => Mathf.Sin(t * 5200f * 6.283f) * Mathf.Exp(-t * 60f) * 0.5f);
        public static AudioClip Knock => Get("tap_wood", 0.12f, t => Low(0.3f) * Mathf.Exp(-t * 50f) * 1.4f);
        public static AudioClip Twang => Get("twang", 0.45f, t => (Mathf.Sin(t * 170f * 6.283f) * Mathf.Exp(-t * 12f) * 0.7f + Low(0.4f) * Mathf.Exp(-t * 45f) * 1.5f));
        public static AudioClip Unfold => Get("unfold", 0.5f, t => Low(0.3f) * 2.4f * Mathf.Exp(-Mathf.Abs(t - 0.12f) * 14f));
        public static AudioClip Whirr => Get("whirr", 0.8f, t => (Noise() * 0.5f + Mathf.Sin(t * 1900f * 6.283f) * 0.3f) * Mathf.Exp(-Mathf.Repeat(t * (1f - t * 0.4f), 0.045f) * 160f) * (1f - t / 0.8f));
        public static AudioClip Slide => Get("slide", 0.6f, t => Low(0.3f) * 0.9f * Mathf.Sin(Mathf.Clamp01(t / 0.6f) * 3.1416f));
        public static AudioClip ClickEmpty => Get("empty", 0.12f, t => (Mathf.Sin(t * 700f * 6.283f) * 0.5f + Noise() * 0.5f) * Env(t, 0.03f + 0.09f * (t > 0.05f ? 1f : 0f)));
        public static AudioClip Laser => Get("laser", 0.3f, t => (Mathf.Sin(6.283f * (820f * t - 500f * t * t) + Mathf.Sin(t * 260f) * 2.2f) * 0.35f + Noise() * 0.06f) * Env(t, 0.3f));
        public static AudioClip Slam => Get("slam", 0.9f, t => Low(0.09f) * 2.8f * Mathf.Exp(-t * 5f) + Sweep(t, 90f, 30f, 0.9f) * Mathf.Exp(-t * 6f) * 0.7f + Noise() * 0.4f * Mathf.Exp(-t * 40f));

        // ---- monsters and dread
        public static AudioClip Growl => Get("growl", 1.4f, t => (Mathf.Sin(t * 62f * 6.283f + Mathf.Sin(t * 9f) * 4f + Mathf.Sin(t * 190f) * 1.6f) * 0.5f + Low(0.25f) * 0.9f) * (0.6f + 0.4f * Mathf.Sin(t * 41f)) * Mathf.Sin(Mathf.Clamp01(t / 1.4f) * 3.1416f));
        /// <summary>Every monster has its own voice.</summary>
        public static AudioClip Voice(MonsterKind kind) => Get("growl_" + kind, 1.2f, t => (Mathf.Sin(t * 62f * 6.283f + Mathf.Sin(t * 9f) * 4f) * 0.5f + Low(0.25f) * 0.9f) * Mathf.Sin(Mathf.Clamp01(t / 1.2f) * 3.1416f));
        /// <summary>Ice cracking somewhere in the dark.</summary>
        public static AudioClip Ice => Get("ice", 1.1f, t => (Mathf.Sin(6.283f * (1900f * t - 900f * t * t)) * 0.3f + Mathf.Sin(t * 3170f * 6.283f) * 0.15f + Noise() * 0.5f * (Mathf.Repeat(t * 23f + Mathf.Sin(t * 41f), 1f) < 0.12f ? 1f : 0.05f)) * Mathf.Exp(-t * 4f));
        /// <summary>Fire coming out, or air.</summary>
        public static AudioClip Hiss => Get("hiss", 1.6f, t => (Low(0.4f) * 1.3f + Noise() * 0.15f) * Mathf.Clamp01(t * 9f) * Mathf.Clamp01((1.6f - t) * 2.2f));
        public static AudioClip Laugh => Get("laugh", 1.4f, t => Mathf.Sin(t * 240f * 6.283f + Mathf.Sin(t * 31f) * 3f) * 0.3f * Mathf.Max(0f, Mathf.Sin(t * 26f)) * (1f - t / 1.4f));
        public static AudioClip Scream => Get("scream", 1.6f, t => (Sweep(t, 500f, 1100f, 1.6f) * 0.4f + Mathf.Sin(t * 730f * 6.283f + Mathf.Sin(t * 47f) * 6f) * 0.35f + Noise() * 0.2f) * Mathf.Sin(Mathf.Clamp01(t / 1.6f) * Mathf.PI));
        public static AudioClip Jump => Get("jumpscare", 1.2f, t => Mathf.Clamp((Mathf.Sin(t * 640f * 6.283f + Mathf.Sin(t * 71f) * 9f) + Mathf.Sin(t * 911f * 6.283f + Mathf.Sin(t * 53f) * 7f) + Noise() * 0.8f) * 0.8f, -1f, 1f) * Mathf.Exp(-t * 2.2f));
        public static AudioClip Heart => Get("heart", 0.5f, t => (Mathf.Sin(t * 52f * 6.283f) * Mathf.Exp(-t * 16f) + (t > 0.2f ? Mathf.Sin((t - 0.2f) * 44f * 6.283f) * Mathf.Exp(-(t - 0.2f) * 18f) * 0.75f : 0f)) * 0.95f);
        public static AudioClip Whisper => Get("whisper", 1.8f, t => Noise() * 0.16f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 13f + Mathf.Sin(t * 5f) * 3f)), 2f) * Mathf.Sin(Mathf.Clamp01(t / 1.8f) * 3.1416f));
        public static AudioClip Creak => Get("creak", 1.5f, t => Mathf.Sign(Mathf.Sin(t * (70f + 40f * Mathf.Sin(t * 2.2f)) * 6.283f)) * Low(0.5f) * 0.55f * Mathf.Sin(Mathf.Clamp01(t / 1.5f) * 3.1416f));
        public static AudioClip Bang => Get("bang", 1.4f, t => Low(0.08f) * 3f * Mathf.Exp(-t * 5f) + Mathf.Sin(t * 130f * 6.283f) * 0.3f * Mathf.Exp(-t * 7f));
        public static AudioClip Sting => Get("sting", 2.4f, t => (Mathf.Sin(t * 233f * 6.283f) + Mathf.Sin(t * 247f * 6.283f) + Mathf.Sin(t * 311f * 6.283f + Mathf.Sin(t * 5f))) * 0.22f * Mathf.Sin(Mathf.Clamp01(t / 2.4f) * 3.1416f));
        public static AudioClip Echo => Get("echo", 0.6f, t => Mathf.Sin(t * 1900f * 6.283f) * 0.3f * (Mathf.Exp(-Mathf.Repeat(t, 0.15f) * 60f)) * (1f - t / 0.6f));

        // ---- loops: whole waves and a crossfade, so they go round without a click
        public static AudioClip Engine => Loop("engine", 1f, t => (Mathf.Sin(t * 58f * 6.283185f) * 0.5f + Mathf.Sin(t * 116f * 6.283185f + Mathf.Sin(t * 29f * 6.283185f) * 1.2f) * 0.32f + Mathf.Sin(t * 29f * 6.283185f) * 0.3f) * (0.8f + 0.2f * Mathf.Sin(t * 14f * 6.283185f)) * 0.7f);
        public static AudioClip Motor => Loop("motor", 1f, t => (Mathf.Sin(t * 220f * 6.283185f) * 0.3f + Mathf.Sin(t * 441f * 6.283185f + Mathf.Sin(t * 55f * 6.283185f)) * 0.22f + Mathf.Sin(t * 883f * 6.283185f) * 0.07f) * 0.7f + Low(0.3f) * 0.12f);
        public static AudioClip Rolling => Loop("rolling", 1.5f, t => Low(0.35f) * 1.1f * (0.75f + 0.25f * Mathf.Sin(t * 22f * 6.283185f)) + Low(0.05f) * 0.9f);
        public static AudioClip JetLoop => Loop("jetloop", 1.5f, t => Low(0.25f) * 1.5f + Mathf.Sin(t * 88f * 6.283185f) * 0.2f);
        public static AudioClip Drone => Loop("drone", 8f, t => (Mathf.Sin(t * 41f * 6.283185f) + Mathf.Sin(t * 43.5f * 6.283185f) + Mathf.Sin(t * 61.5f * 6.283185f) * 0.5f) * 0.17f * (0.7f + 0.3f * Mathf.Sin(t * 0.25f * 6.283185f)) + Low(0.02f) * 1.1f);
        public static AudioClip CrowdHum => Loop("crowd", 6f, t => (Low(0.16f) * 0.9f + (Noise() - Low(0.2f)) * 0.05f) * (0.8f + 0.12f * Mathf.Sin(t * 1.047f * 2f) + 0.08f * Mathf.Sin(t * 5.236f)));
        public static AudioClip Roar => Get("roar", 4.5f, t => (Low(0.22f) * 1.9f + (Noise() - Low(0.3f)) * 0.16f) * Mathf.Clamp01(t * 5f) * Mathf.Exp(-t * 0.55f) * (0.85f + 0.15f * Mathf.Sin(t * 31f)));
        public static AudioClip Wind => Loop("wind", 8f, t => Low(0.05f + 0.035f * Mathf.Sin(t * 0.125f * 6.283185f)) * (1.4f + 0.6f * Mathf.Sin(t * 0.25f * 6.283185f)));
        public static AudioClip Hum => Loop("hum", 2f, t => (Mathf.Sin(t * 50f * 6.283185f) * 0.4f + Mathf.Sin(t * 100f * 6.283185f) * 0.25f + Mathf.Sin(t * 150f * 6.283185f) * 0.1f) * 0.4f + Low(0.1f) * 0.2f);
        public static AudioClip Cave => Loop("cave", 8f, t => Low(0.025f) * 1.6f + Mathf.Sin(t * 36.5f * 6.283185f) * 0.09f);
        public static AudioClip Drip => Get("drip", 0.35f, t => Sweep(t, 900f, 1700f, 0.09f) * Mathf.Exp(-t * 34f) * 0.5f + Mathf.Sin(t * 1250f * 6.283f) * 0.12f * Mathf.Exp(-t * 14f));

        /// <summary>Sounds that travel over the network by number.</summary>
        public static AudioClip ByIndex(int i)
        {
            switch (i)
            {
                case 0: return Click; case 1: return Hit; case 2: return Splat; case 3: return Growl; case 4: return Coin; case 5: return Door;
                case 6: return Boom; case 7: return Splash; case 8: return Power; case 9: return Bell; case 10: return ClickEmpty; case 11: return Squeak;
                case 12: return Scream; case 13: return Win; case 14: return Lose; case 16: return Laser; case 17: return Slam; case 18: return Echo;
                case 19: return Bang; case 20: return Whisper; case 21: return Rip; case 22: return Pick; case 23: return RockBreak; case 24: return Torch; case 25: return Laugh;
                case 26: return Cock; case 27: return Whirr; case 28: return Clink; case 29: return Swish; case 30: return Click; case 31: return Ice; case 32: return Hiss; case 33: return Horn; case 34: return Neigh; case 35: return Bong; case 36: return Squawk; case 37: return Slap; case 38: return Cough; case 39: return Pop;
                default: return Step;
            }
        }

        public static float Loudness => Mathf.Clamp01(Save.Data.Volume);

        public static void Play(AudioClip clip, Vector3 at, float volume = 1f)
        {
            if (clip == null || Loudness <= 0f) return;
            var go = new GameObject("Sound");
            go.transform.position = at;
            var a = go.AddComponent<AudioSource>();
            a.clip = clip;
            a.volume = volume;
            a.spatialBlend = 1f;
            a.minDistance = 1.2f;
            // Never quite the same twice. Tunes stay in tune.
            bool tune = clip.name.StartsWith("win") || clip.name.StartsWith("lose") || clip.name.StartsWith("bell") || clip.name.StartsWith("coin");
            a.pitch = tune ? 1f : Random.Range(0.94f, 1.06f);
            a.Play();
            Object.Destroy(go, clip.length / a.pitch + 0.1f);
        }

        /// <summary>The same sound, higher or lower: 2 = an octave up.</summary>
        public static void Note(AudioClip clip, Vector3 at, float volume, float pitch)
        {
            if (clip == null || Loudness <= 0f) return;
            var go = new GameObject("Note");
            go.transform.position = at;
            var a = go.AddComponent<AudioSource>();
            a.clip = clip;
            a.volume = volume;
            a.spatialBlend = 1f;
            a.minDistance = 1.5f;
            a.pitch = pitch;
            a.Play();
            Object.Destroy(go, clip.length / pitch + 0.1f);
        }

        /// <summary>A sound that isn't anywhere in particular: your own heart, the music of dread.</summary>
        public static AudioSource Looped(GameObject on, AudioClip clip, float volume, bool everywhere)
        {
            var a = on.AddComponent<AudioSource>();
            a.clip = clip;
            a.loop = true;
            a.volume = volume;
            a.spatialBlend = everywhere ? 0f : 1f;
            a.maxDistance = 30f;
            a.Play();
            return a;
        }

        // ---------------------------------------------------------------- where they come from

        static readonly Dictionary<string, AudioClip[]> Bank = new Dictionary<string, AudioClip[]>();

        static AudioClip Get(string name, float len, Wave f)
        {
            AudioClip[] c;
            if (!Bank.TryGetValue(name, out c) || c.Length == 0 || c[0] == null)
            {
                var raw = Resources.LoadAll<TextAsset>("Sfx/" + name);
                c = new AudioClip[Mathf.Max(1, raw.Length)];
                for (int i = 0; i < raw.Length; i++) c[i] = Unpack(name, raw[i]);
                if (raw.Length == 0) c[0] = Tone(name, len, f);
                Bank[name] = c;
            }
            return c[c.Length == 1 ? 0 : Random.Range(0, c.Length)];
        }

        static readonly AudioClip[] None = new AudioClip[0];
        /// <summary>All the recordings with this name, in order; none if there aren't any.</summary>
        public static AudioClip[] Lines(string name)
        {
            AudioClip[] c;
            if (Bank.TryGetValue(name, out c) && (c.Length == 0 || c[0] != null)) return c;
            var raw = Resources.LoadAll<TextAsset>("Sfx/" + name);
            if (raw.Length == 0) return Bank[name] = None;
            System.Array.Sort(raw, (a, b) => a.name.Length != b.name.Length ? a.name.Length.CompareTo(b.name.Length) : string.CompareOrdinal(a.name, b.name));
            c = new AudioClip[raw.Length];
            for (int i = 0; i < raw.Length; i++) c[i] = Unpack(name, raw[i]);
            return Bank[name] = c;
        }

        static readonly int[] Steps = { 7, 8, 9, 10, 11, 12, 13, 14, 16, 17, 19, 21, 23, 25, 28, 31, 34, 37, 41, 45, 50, 55, 60, 66, 73, 80, 88, 97, 107, 118, 130, 143, 157, 173, 190, 209, 230, 253, 279, 307, 337, 371, 408, 449, 494, 544, 598, 658, 724, 796, 876, 963,
            1060, 1166, 1282, 1411, 1552, 1707, 1878, 2066, 2272, 2499, 2749, 3024, 3327, 3660, 4026, 4428, 4871, 5358, 5894, 6484, 7132, 7845, 8630, 9493, 10442, 11487, 12635, 13899, 15289, 16818, 18500, 20350, 22385, 24623, 27086, 29794, 32767 };
        static readonly int[] StepMove = { -1, -1, -1, -1, 2, 4, 6, 8 };

        /// <summary>
        /// Recordings are packed four bits a sample (IMA ADPCM, by tools/sounds/make_sounds.py) and unpacked here. Unity's own packing for browsers
        /// is AAC: some browsers can't open that at all, and it leaves a gap every time a loop comes round.
        /// </summary>
        static AudioClip Unpack(string name, TextAsset raw)
        {
            var b = raw.bytes;
            int rate = System.BitConverter.ToInt32(b, 0), n = System.BitConverter.ToInt32(b, 4), at = 0, step = 0;
            var wave = new float[n];
            for (int i = 0; i < n; i++)
            {
                int code = (i & 1) == 0 ? b[8 + (i >> 1)] & 15 : b[8 + (i >> 1)] >> 4, s = Steps[step];
                int d = s >> 3;
                if ((code & 4) != 0) d += s;
                if ((code & 2) != 0) d += s >> 1;
                if ((code & 1) != 0) d += s >> 2;
                at = Mathf.Clamp((code & 8) != 0 ? at - d : at + d, -32768, 32767);
                step = Mathf.Clamp(step + StepMove[code & 7], 0, 88);
                wave[i] = at / 32768f;
            }
            var clip = AudioClip.Create(name, n, 1, rate, false);
            clip.SetData(wave, 0);
            Resources.UnloadAsset(raw);
            return clip;
        }

        /// <summary>Like Get, with the end faded into the start.</summary>
        static AudioClip Loop(string name, float len, Wave f)
        {
            AudioClip[] c;
            if (Bank.TryGetValue(name, out c) && c.Length > 0 && c[0] != null) return c[0];
            var raw = Resources.Load<TextAsset>("Sfx/Loops/" + name);
            if (raw != null) c = new[] { Unpack(name, raw) };
            else
            {
                int n = Mathf.CeilToInt(len * Rate), over = Mathf.Min(n / 3, Rate / 2);
                var d = new float[n + over];
                _low = 0f;
                for (int i = 0; i < d.Length; i++) d[i] = Mathf.Clamp(f(i / (float)Rate), -1f, 1f);
                for (int i = 0; i < over; i++) { float k = i / (float)over; d[i] = d[i] * k + d[n + i] * (1f - k); }
                System.Array.Resize(ref d, n);
                var clip = AudioClip.Create(name, n, 1, Rate, false);
                clip.SetData(d, 0);
                c = new[] { clip };
            }
            Bank[name] = c;
            return c[0];
        }

        static float Env(float t, float len) => Mathf.Clamp01(1f - t / len) * Mathf.Clamp01(t * 200f);
        static float Sweep(float t, float from, float to, float len) => Mathf.Sin(6.283f * (from * t + (to - from) * t * t / (2f * len)));

        static uint _seed = 12345;
        static float Noise()
        {
            _seed = _seed * 1664525u + 1013904223u;
            return ((_seed >> 8) & 0xffff) / 32768f - 1f;
        }

        static float _low;
        /// <summary>Muffled noise: the lower <paramref name="k"/>, the duller (thuds, rumble, wind).</summary>
        static float Low(float k) => _low += (Noise() - _low) * Mathf.Clamp(k, 0.005f, 1f);

        delegate float Wave(float t);

        static AudioClip Tone(string name, float seconds, Wave f)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            _low = 0f;
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(f(i / (float)Rate), -1f, 1f) * Mathf.Clamp01((n - i) / 60f);
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
