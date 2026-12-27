using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// The map's daylight and lamps, turned up and down together: dusk in scary rounds, nothing at all in a blackout,
    /// flickering when something is near.
    /// </summary>
    public class MapLights : MonoBehaviour
    {
        sealed class Lamp { public Light Light; public float Full, Next, Wobble = 1f; public bool Broken; }
        readonly List<Lamp> _lamps = new List<Lamp>();
        GameMap _map;
        float _day = 1f, _lamp = 1f;            // where we're going
        float _dimLeft, _dimTo, _flicker, _flickNow = 1f, _flickNext;
        float _shownDay = 1f, _shownLamp = 1f;

        /// <summary>0..1: how much daylight is showing now.</summary>
        public float Day { get; private set; } = 1f;
        public bool Mist { get; private set; }
        /// <summary>Lamps misbehave now and then.</summary>
        public bool Haunted { get; private set; }

        /// <summary>You're down in a cave: hardly any light but what you bring.</summary>
        public bool Under { get; private set; }

        /// <summary>Not one light on, not even the sky (Blackout): all you've got is what's on your forehead. Monsters and the dead do see a bit.</summary>
        public bool Black { get; private set; }
        bool _black;
        /// <summary>How dark Blackout is: 1 = nothing at all. A little is left, so you see walls right in front of you as shapes.</summary>
        const float Pitch = 0.86f;
        static readonly int BlackId = Shader.PropertyToID("_BoscisBlack"), MouthId = Shader.PropertyToID("_BoscisMouth"), OutId = Shader.PropertyToID("_BoscisOut");

        // Day and night (Town): four minutes of each.
        public const float DayLong = 240f;
        const float Fade = 16f;
        /// <summary>The sun goes up and down here.</summary>
        public bool Cycle { get; private set; }
        /// <summary>What time it is, in seconds since sunrise. The host's clock counts (RoundInfo.Clock).</summary>
        public float Clock { get; private set; } = 110f;
        /// <summary>0 = day, 1 = night.</summary>
        public float Night { get; private set; }
        /// <summary>1 = the sun is just going up or down.</summary>
        public float Dusk { get; private set; }

        public void SetClock(float t) { if (Mathf.Abs(Mathf.DeltaAngle(t / DayLong * 180f, Clock / DayLong * 180f)) > 1.5f) Clock = Mathf.Repeat(t, DayLong * 2f); }

        void Turn(float dt)
        {
            Clock = Mathf.Repeat(Clock + dt, DayLong * 2f);
            // How long until the sun crosses the horizon, or since it did.
            float set = Clock - DayLong, up = Clock > DayLong ? Clock - DayLong * 2f : Clock;
            Night = Clock > DayLong * 0.5f && Clock < DayLong * 1.5f ? Mathf.SmoothStep(0f, 1f, (set + Fade) / (Fade * 2f)) : 1f - Mathf.SmoothStep(0f, 1f, (up + Fade) / (Fade * 2f));
            Dusk = Mathf.Clamp01(1f - Mathf.Min(Mathf.Abs(set), Mathf.Abs(up)) / (Fade * 1.6f));
            _day = Mathf.Lerp(1f, Until(0.15f), Night);
            _lamp = Mathf.Lerp(0.35f, 1.15f, Night);
        }

        public void Init(GameMap map) { _map = map; Palette.Dim(1f, 1f); Shader.SetGlobalFloat(BlackId, 0f); Shader.SetGlobalVector(OutId, Vector4.zero); }
        /// <summary>For painting them into the map.</summary>
        public List<Stills.Lamp> Painted()
        {
            var list = new List<Stills.Lamp>();
            foreach (var l in _lamps)
            {
                Color c = l.Light.color.linear * l.Full;
                list.Add(new Stills.Lamp { At = l.Light.transform.position, Light = new Vector3(c.r, c.g, c.b), Range = l.Light.range, Broken = l.Broken });
            }
            return list;
        }

        /// <summary>The lamps nearest to you that burn, the nearest first (Shine: they glow in the mist).</summary>
        public void Near(Vector3 eye, float reach, int most, List<Light> into)
        {
            foreach (var l in _lamps)
            {
                if (l.Light == null || l.Light.intensity * l.Full <= 0.01f) continue;
                float d = (l.Light.transform.position - eye).sqrMagnitude;
                if (d > reach * reach) continue;
                int i = into.Count;
                while (i > 0 && (into[i - 1].transform.position - eye).sqrMagnitude > d) i--;
                if (i >= most) continue;
                into.Insert(i, l.Light);
                if (into.Count > most) into.RemoveAt(most);
            }
        }

        public void Add(Light l) => _lamps.Add(new Lamp { Light = l, Full = l.intensity, Broken = _lamps.Count % 4 == 2 });

        /// <summary>What a mode looks like. Everything's bright unless it's meant to be scary.</summary>
        public void ForMode(GameMode? mode, string map)
        {
            if (map == "hub") return;
            Cycle = _map.Nights && mode != GameMode.Story && mode != GameMode.BotIsMonster && mode != GameMode.BeTheMonster && mode != GameMode.Blackout;
            if (Cycle) { Turn(0f); Set(_day, _lamp, false, false, true); }
            switch (mode)
            {
                case GameMode.Story: Set(Until(map == "backrooms" ? 0.26f : 0.12f), 0.8f, true, true, true); break;
                case GameMode.BotIsMonster: Set(Until(0.17f), 0.85f, true, true, true); break;
                case GameMode.BeTheMonster: Set(Until(0.22f), 0.9f, true, true, true); break;
                case GameMode.Blackout: Set(0f, 0f, true, false, true); Black = _black = true; Shader.SetGlobalFloat(BlackId, Pitch); Show(0f, 0f, true); break;
            }
            // Voted for: not a light on anywhere.
            if (mode.HasValue && mode != GameMode.Blackout && Game.Instance.Voted(LobbyRules.Dark)) { Cycle = false; Set(Until(0.035f), 0.02f, true, true, true); }
        }

        /// <summary>How far to turn this map's daylight down until it's this dark (night maps are nearly there already).</summary>
        static readonly Color CaveDark = new Color(0.012f, 0.011f, 0.016f);
        /// <summary>Underground: what the dark looks like here, and how far you see.</summary>
        public Color Dark { get; private set; } = CaveDark;
        public float See { get; private set; } = 38f;

        float Until(float ambient) => Mathf.Min(1f, ambient / Mathf.Max(0.02f, _map.Brightness));

        public void Set(float day, float lamps, bool mist, bool haunted, bool now = false)
        {
            _black = false;
            _day = day;
            _lamp = lamps;
            Mist = mist;
            Haunted = haunted;
            if (!now) return;
            Day = _day;
            Show(_day, _lamp, true);
        }

        /// <summary>Everything drops to almost nothing for a while.</summary>
        public void Dim(float seconds, float to = 0.08f) { _dimLeft = Mathf.Max(_dimLeft, seconds); _dimTo = to; }
        public void Flicker(float seconds) => _flicker = Mathf.Max(_flicker, seconds);

        void Update()
        {
            float dt = Time.deltaTime;
            if (Cycle) Turn(dt);
            _dimLeft -= dt;
            _flicker -= dt;
            _flickNext -= dt;
            if (_flicker <= 0f) _flickNow = 1f;
            else if (_flickNext <= 0f) { _flickNext = Random.Range(0.03f, 0.16f); _flickNow = Random.value < 0.5f ? Random.Range(0.05f, 0.35f) : 1f; }
            float k = _dimLeft > 0f ? _dimTo : 1f;
            // Monsters see fine in the dark.
            var g = Game.Instance;
            bool under = g != null && g.Player != null && _map.InCave(g.Player.HeadPosition);
            if (under != Under) { Under = under; _glow = -1f; Dark = CaveDark; See = 38f; }
            // Every cave has its own dark.
            var cave = under ? _map.CaveAt(g.Player.HeadPosition) : null;
            Color dark = cave != null ? cave.Fog : CaveDark;
            float see = cave != null ? cave.See : 38f;
            if (under && (Mathf.Abs(See - see) > 0.05f || Mathf.Abs(Dark.r - dark.r) + Mathf.Abs(Dark.g - dark.g) + Mathf.Abs(Dark.b - dark.b) > 0.002f))
            {
                Dark = Color.Lerp(Dark, dark, dt * 1.6f);
                See = Mathf.MoveTowards(See, see, dt * 8f);
                _glow = -1f;
            }
            bool eyes = g != null && g.Player != null && Mist && (g.Player.AsMonster.HasValue || _black && g.Player.Dead);
            bool black = _black && !eyes;
            if (black != Black) { Black = black; Shader.SetGlobalFloat(BlackId, black ? Pitch : 0f); _glow = -1f; }
            Day = Mathf.MoveTowards(Day, Mathf.Max((under ? Mathf.Min(_day, Until(cave != null ? cave.Day : 0.075f)) : _day) * (eyes ? 1f : k), eyes ? Until(_black ? 0.2f : 0.34f) : 0f), dt * (k < 1f ? 2.5f : 0.7f));
            float lamp = Mathf.MoveTowards(_shownLamp, _lamp * k, dt * (k < 1f ? 4f : 1.2f));
            Show(Day * Mathf.Lerp(1f, _flickNow, 0.35f), lamp, false);
        }

        void Show(float day, float lamp, bool force)
        {
            _shownLamp = lamp;
            var me = Game.Instance != null && Game.Instance.Player != null ? Game.Instance.Player.HeadPosition : Vector3.zero;
            float bad = 1f;
            foreach (var l in _lamps)
            {
                if (l.Light == null) continue;
                if (Haunted && l.Broken)
                {
                    // One in four has a bad contact.
                    l.Next -= Time.deltaTime;
                    if (l.Next <= 0f) { bool low = l.Wobble > 0.6f; l.Wobble = low ? Random.Range(0.05f, 0.4f) : 1f; l.Next = low ? Random.Range(0.04f, 0.2f) : Random.Range(0.08f, 1f) * (Random.value < 0.2f ? 5f : 1f); }
                }
                else l.Wobble = 1f;
                if (l.Broken) bad = l.Wobble;
                float want = l.Full * lamp * _flickNow * l.Wobble;
                if (Mathf.Abs(l.Light.intensity - want) > 0.004f) l.Light.intensity = want;
                // Only what moves still needs the real lamp: nobody misses it far away.
                float far = l.Light.range + 24f;
                bool on = want > 0.01f && (me - l.Light.transform.position).sqrMagnitude < far * far;
                if (l.Light.enabled != on) l.Light.enabled = on;
            }
            Stills.Shine(lamp * _flickNow, lamp * _flickNow * bad);
            if (!force && Mathf.Abs(day - _shownDay) < 0.004f && Mathf.Abs(Dusk - _shownDusk) < 0.02f && Mathf.Abs(_glow - lamp * _flickNow) < 0.01f) return;
            _shownDay = day;
            _shownDusk = Dusk;
            _glow = lamp * _flickNow;
            if (Black) Palette.Dim(0f, 0f);
            else Palette.Dim(Under ? Mathf.Max(0.02f, 0.85f * _glow) : Mathf.Max(0.02f, Mathf.Lerp(day, 1f, 0.35f) * _glow), Mathf.Max(0.03f, day));
            float real = Day;
            Day = day;
            if (Game.Instance != null) Game.Instance.ApplyMood();
            Day = real;
            // From down in the mine you look back into a lab with its lights on.
            var mouth = Under && !Black ? _map.CaveMouth : null;
            Color outside = mouth.HasValue ? _map.Daylight.linear * (Mathf.Max(0f, _day - day) * 1.15f) : Color.black;
            Shader.SetGlobalVector(MouthId, mouth ?? Vector4.zero);
            Shader.SetGlobalVector(OutId, new Vector4(outside.r, outside.g, outside.b, mouth.HasValue ? 1f : 0f));
        }
        float _glow = 1f, _shownDusk;
    }
}
