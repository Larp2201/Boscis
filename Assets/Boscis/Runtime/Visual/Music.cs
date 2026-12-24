using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// The music, if you want any (a switch in the settings on your watch): calm in the lab and on maps in daylight, uneasy in caves, and
    /// something with far too much bass when you die. All of it made by tools/sounds/make_music.py. Nothing plays while something hunts you:
    /// then you have to listen.
    /// </summary>
    public class Music : MonoBehaviour
    {
        static Game G => Game.Instance;
        AudioSource _bed, _dead;
        AudioClip _calm, _cave, _grave;
        bool _was;
        float _rest;
        /// <summary>For the automatic playtest: what's playing.</summary>
        public static string Now = "";

        void Start()
        {
            _calm = First("music_calm");
            _cave = First("music_cave");
            _grave = First("music_dead");
            _bed = Source(true);
            _dead = Source(false);
            _dead.clip = _grave;
        }

        static AudioClip First(string name) { var all = Sfx.Lines(name); return all.Length > 0 ? all[0] : null; }

        AudioSource Source(bool loop)
        {
            var a = gameObject.AddComponent<AudioSource>();
            a.loop = loop;
            a.spatialBlend = 0f;
            a.volume = 0f;
            a.playOnAwake = false;
            a.priority = 10;
            return a;
        }

        void Update()
        {
            if (G == null || G.Map == null || G.Player == null) return;
            float dt = Time.deltaTime;
            bool on = Save.Data.Music, dead = G.Player.Dead && G.Playing.HasValue && G.Playing != GameMode.Sandbox;
            if (dead && !_was && on && _grave != null) { _dead.Stop(); _dead.volume = 0.5f; _dead.Play(); }
            _was = dead;
            if (_dead.isPlaying && (!dead || !on)) { _dead.volume = Mathf.MoveTowards(_dead.volume, 0f, dt * 0.8f); if (_dead.volume <= 0f) _dead.Stop(); }
            var want = !on || _dead.isPlaying ? null : Fitting();
            if (_bed.clip != want || want == null)
            {
                _bed.volume = Mathf.MoveTowards(_bed.volume, 0f, dt * 0.25f);
                if (_bed.volume <= 0.001f && _bed.clip != want) { _bed.Stop(); _bed.clip = want; _rest = 1.5f; }
            }
            else
            {
                if (_rest > 0f) { _rest -= dt; return; }
                if (!_bed.isPlaying) _bed.Play();
                _bed.volume = Mathf.MoveTowards(_bed.volume, want == _cave ? 0.34f : 0.2f, dt * 0.08f);
            }
            Now = _dead.isPlaying ? "dead" : _bed.isPlaying && _bed.volume > 0.01f ? _bed.clip == _cave ? "cave" : "calm" : "";
        }

        AudioClip Fitting()
        {
            if (G.Map.InCave(G.Player.HeadPosition) || G.World.Map == "mineshaft") return _cave;
            if (G.Map.Lights.Haunted) return null;
            return _calm;
        }
    }
}
