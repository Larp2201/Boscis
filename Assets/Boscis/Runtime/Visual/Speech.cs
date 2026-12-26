using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>What a monkey can mean. No words: real monkey noises, in Resources/Sfx/say_(name).</summary>
    public enum Line : byte { Beg, Ouch, Rage, Gun, Held, Flee, Hello, Chat, Nice, Wary, Shop, Road, Scream }

    /// <summary>
    /// Bots make themselves heard. The host decides who says what (<see cref="ActKind.Say"/>), every machine plays it where that bot is, moves its
    /// mouth, and gives every bot its own voice: a bit deeper or less deep than the next one's.
    /// </summary>
    public static class Speech
    {
        /// <summary>Somebody on the radio: no place, just in your ear.</summary>
        public const int Radio = -2;
        static readonly Dictionary<int, AudioSource> Mouths = new Dictionary<int, AudioSource>();
        static readonly int[] Last = new int[32];
        /// <summary>For the automatic playtest: everything that has been said out loud here.</summary>
        public static readonly HashSet<Line> Said = new HashSet<Line>();

        static string Name(Line l) => "say_" + l.ToString().ToLowerInvariant();
        public static int Count(Line l) => Sfx.Lines(Name(l)).Length;

        /// <summary>Host: this one says one of these (never the same twice in a row).</summary>
        public static void Tell(int id, Line what, int which = -1)
        {
            int n = Count(what);
            if (n == 0) return;
            if (which < 0) { which = Random.Range(0, n); if (n > 1 && which == Last[(int)what]) which = (which + 1) % n; Last[(int)what] = which; }
            Game.Instance.Emit(new NetAct { Kind = ActKind.Say, A = id, B = (int)what, F = which });
        }

        /// <summary>Somebody who's only here on this machine (a shopkeeper).</summary>
        public static void Aloud(MonkeyAvatar av, Line what, int which, int voice)
        {
            if (!Save.Data.BotVoices || Sfx.Loudness <= 0f) return;
            var all = Sfx.Lines(Name(what));
            if (all.Length > 0) Play(-10 - voice, av, what, all[Mathf.Abs(which) % all.Length], voice);
        }

        /// <summary>Everybody hears it.</summary>
        public static void Show(int id, Line what, int which)
        {
            if (!Save.Data.BotVoices || Sfx.Loudness <= 0f) return;
            var all = Sfx.Lines(Name(what));
            if (all.Length == 0) return;
            var clip = all[Mathf.Abs(which) % all.Length];
            var g = Game.Instance;
            var av = id == Radio ? null : g.AvatarOf(id);
            if (id != Radio && (av == null || (av.Body.position - g.Player.HeadPosition).sqrMagnitude > 26f * 26f)) return;
            Play(id, av, what, clip, id);
        }

        static void Play(int id, MonkeyAvatar av, Line what, AudioClip clip, int voice)
        {
            var g = Game.Instance;
            AudioSource old;
            if (Mouths.TryGetValue(id, out old) && old != null) Object.Destroy(old.gameObject);
            var go = new GameObject("Voice");
            var a = go.AddComponent<AudioSource>();
            if (av != null)
            {
                go.transform.SetParent(av.Body, false);
                if (av.Looks != null) av.Looks.Talk(clip.length);
            }
            else go.transform.SetParent(g.Player.Camera.transform, false);
            a.clip = clip;
            a.volume = av == null ? 0.85f : 1f;
            a.spatialBlend = av == null ? 0f : 1f;
            a.minDistance = 1.8f;
            a.maxDistance = 26f;
            a.rolloffMode = AudioRolloffMode.Linear;
            a.pitch = 0.88f + (voice * 7 % 11) * 0.013f;
            a.Play();
            Said.Add(what);
            Object.Destroy(go, clip.length / a.pitch + 0.1f);
            Mouths[id] = a;
        }

        /// <summary>It's dead: it stops talking.</summary>
        public static void Hush(int id)
        {
            AudioSource a;
            if (Mouths.TryGetValue(id, out a) && a != null) Object.Destroy(a.gameObject);
            Mouths.Remove(id);
        }
    }
}
