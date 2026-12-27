using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// Talking in rooms: off until you switch it on in settings. Phone quality (8 kHz), louder when you're close.
    /// The Mimic can play back something a player said during this match, but only from players who allow it, and
    /// everything is forgotten as soon as the match ends.
    /// </summary>
    public class Voice : MonoBehaviour
    {
        const int Rate = 8000, Chunk = 320; // 40 ms
        const float Reach = 22f;
        public static bool Talking { get; private set; }

        static readonly Dictionary<int, Speaker> Speakers = new Dictionary<int, Speaker>();
        static readonly List<float[]> Clips = new List<float[]>();
        static readonly Dictionary<int, List<float>> Recording = new Dictionary<int, List<float>>();
        static readonly float[] Decoded = new float[2048];

        readonly float[] _buffer = new float[Chunk];
        AudioClip _mic;
        int _read;
        bool _on;
        float _hold;

        sealed class Speaker { public AudioSource Source; public AudioClip Clip; public int Write; public float Until; }

        void Update()
        {
            var net = Game.Instance.Net;
            bool want = Save.Data.Voice && net != null && (net.InRoom || WyrmBody.Awake_ > 0 && Time.frameCount - WyrmBody.Awake_ < 600 || TalentView.Listening); // alone, only the Wyrm is listening
            if (want != _on) { _on = want; if (want) StartMic(); else StopMic(); }
            if (_on) while (ReadMic()) SendChunk();
            else Talking = false;
            foreach (var s in Speakers.Values) if (s.Source != null && s.Source.isPlaying && Time.time > s.Until) s.Source.Pause();
        }

        void StartMic()
        {
            if (Page.Here) { Page.MicStart(); return; }
#if !UNITY_WEBGL
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone))
            {
                UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone);
                _on = false; // try again next frame; the question stays up until it's answered
                return;
            }
#endif
            if (Microphone.devices.Length == 0) return;
            _mic = Microphone.Start(null, true, 2, Rate);
            _read = 0;
#endif
        }

        void StopMic()
        {
            Talking = false;
            if (Page.Here) { Page.MicStop(); return; }
#if !UNITY_WEBGL
            Microphone.End(null);
            _mic = null;
#endif
        }

        bool ReadMic()
        {
            if (Page.Here) return Page.MicRead(_buffer) > 0;
#if !UNITY_WEBGL
            if (_mic == null) return false;
            int at = Microphone.GetPosition(null), have = (at - _read + _mic.samples) % _mic.samples;
            if (have < Chunk) return false;
            _mic.GetData(_buffer, _read);
            _read = (_read + Chunk) % _mic.samples;
            return true;
#else
            return false;
#endif
        }

        void SendChunk()
        {
            TalentView.Heard(_buffer, Chunk, Rate);
            float loud = 0f;
            foreach (var s in _buffer) loud += s * s;
            loud = Mathf.Sqrt(loud / Chunk);
            _hold = loud > 0.012f ? 0.5f : _hold - (float)Chunk / Rate;
            Talking = _hold > 0f;
            if (Talking && Game.Instance != null && Game.Instance.Player != null) Sonar.Made(Game.Instance.Player.HeadPosition, 1.5f);
            if (!Talking) { FinishClip(Game.Instance.MyId); return; }
            var bytes = new byte[Chunk];
            for (int i = 0; i < Chunk; i++) bytes[i] = NetProtocol.ToMuLaw(_buffer[i]);
            Game.Instance.Net.SendVoice(bytes);
            if (Save.Data.MimicVoice) Record(Game.Instance.MyId, _buffer, Chunk);
        }

        /// <summary>A packet from player <paramref name="id"/>: two header bytes, then sound.</summary>
        public static void Hear(int id, byte[] packet)
        {
            var p = Game.Instance.Net.Remote(id);
            if (p == null) return;
            int n = Mathf.Min(packet.Length - 2, Decoded.Length);
            for (int i = 0; i < n; i++) Decoded[i] = NetProtocol.FromMuLaw(packet[i + 2]);
            if (((PlayerFlags)p.State.Flags & PlayerFlags.MimicVoiceOk) != 0) Record(id, Decoded, n);
            Play(id, Decoded, n, Num.U(p.State.Head), 1f);
        }

        static void Record(int id, float[] data, int n)
        {
            List<float> r;
            if (!Recording.TryGetValue(id, out r)) Recording[id] = r = new List<float>();
            for (int i = 0; i < n; i++) r.Add(data[i]);
            if (r.Count > Rate * 3) FinishClip(id);
        }

        static void FinishClip(int id)
        {
            List<float> r;
            if (!Recording.TryGetValue(id, out r) || r.Count == 0) return;
            if (r.Count > Rate * 0.7f) { Clips.Add(r.ToArray()); if (Clips.Count > 12) Clips.RemoveAt(0); }
            r.Clear();
        }

        /// <summary>The match is over: forget everything anybody said.</summary>
        public static void Forget() { Clips.Clear(); Recording.Clear(); }

        /// <summary>The Mimic says something one of you said. If nobody talked it just makes monkey noises.</summary>
        public static void Mimic(int pick, Vector3 at)
        {
            foreach (var id in new List<int>(Recording.Keys)) FinishClip(id);
            if (Clips.Count == 0) { Sfx.Play(Sfx.Squeak, at, 0.8f); return; }
            var c = Clips[Mathf.Abs(pick) % Clips.Count];
            Play(-1, c, c.Length, at, 0.88f);
        }

        static void Play(int who, float[] data, int n, Vector3 at, float pitch)
        {
            var cam = Game.Instance.Player.Camera.transform;
            Vector3 d = cam.InverseTransformPoint(at);
            float volume = Mathf.Clamp01(1.15f - d.magnitude / Reach);
            if (volume <= 0f) return;
            if (Page.Here) { Page.Play(who + 1, data, n, volume, Mathf.Clamp(d.x / Mathf.Max(1f, d.magnitude), -0.8f, 0.8f), pitch); return; }

            Speaker s;
            if (!Speakers.TryGetValue(who, out s) || s.Source == null)
            {
                var go = new GameObject("Voice_" + who);
                go.transform.SetParent(Game.Instance.transform, false);
                s = new Speaker { Source = go.AddComponent<AudioSource>(), Clip = AudioClip.Create("voice", Rate * 4, 1, Rate, false) };
                s.Source.clip = s.Clip;
                s.Source.loop = true;
                s.Source.spatialBlend = 1f;
                s.Source.minDistance = 2.5f;
                s.Source.maxDistance = Reach;
                s.Source.rolloffMode = AudioRolloffMode.Linear;
                Speakers[who] = s;
            }
            s.Source.transform.position = at;
            s.Source.pitch = pitch;
            int len = s.Clip.samples;
            if (!s.Source.isPlaying)
            {
                s.Write = (s.Source.timeSamples + Rate / 10) % len; // a tenth of a second of slack for a bumpy connection
                s.Source.Play();
                s.Until = Time.time + 0.1f;
            }
            var part = new float[Mathf.Min(n, len / 2)];
            System.Array.Copy(data, part, part.Length);
            s.Clip.SetData(part, s.Write);
            s.Write = (s.Write + part.Length) % len;
            s.Until = Mathf.Max(s.Until, Time.time) + part.Length / (float)Rate / pitch;
        }
    }
}
