using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// What you see of a round, on every machine: the timer and goal in the corner and who's what. It only looks at <see cref="RoundInfo"/>, never at the rules.
    /// </summary>
    public class ModeView : MonoBehaviour
    {
        Game G => Game.Instance;
        WorldInfo _world;
        GameMode? _mode;
        RoundInfo _info = new RoundInfo();
        float _time, _text, _hurt;
        int _count = 99;
        bool _lit, _dressed;
        Renderer _red;
        WorldBoard _picker;
        WarView _war;
        WayView _way;
        readonly StringBuilder _sb = new StringBuilder();

        public static ModeView Create(WorldInfo w)
        {
            var v = new GameObject("ModeView").AddComponent<ModeView>();
            v._world = w;
            v._mode = w.Mode < 0 ? (GameMode?)null : (GameMode)w.Mode;
            if (v._mode == GameMode.War) v._war = v.gameObject.AddComponent<WarView>();
            if (v._mode == GameMode.Backrooms) v._way = WayView.On(v, w);
            return v;
        }

        public void Hear(RoundInfo r)
        {
            bool turn = _info != r || r.Phase != _info.Phase;
            _info = r;
            _time = r.Time;
            if (_way != null) _way.Hear(r);
            foreach (var a in r.Actors)
            {
                var av = G.AvatarOf(a.Id);
                if (av == null) continue;
                if (_mode == GameMode.War) { av.Issue(WarView.Wears(_world.Map, a.Team)); if (a.Id == G.MyId) _dressed = true; }
                // A dead bot is its own body.
                bool dead = (a.Flags & ActorFlags.Dead) != 0, body = dead && (a.Flags & ActorFlags.Bot) != 0 && a.Look == 0;
                av.SetCostume(a.Look, dead && !body, body);
                av.SetTint(_mode != GameMode.War && (a.Flags & ActorFlags.Infected) != 0 ? new Color(0.46f, 0.52f, 0.36f) : (Color?)null);
            }
            if (_mode == GameMode.Blackout && r.Phase == RoundPhase.Over && r.Extra == 1 && !_lit) { _lit = true; G.Map.Lights.Flicker(0.6f); G.Map.Lights.Set(1f, 1f, false, false); Sfx.Play(Sfx.Power, G.Player.HeadPosition); }
            if (_war != null) _war.Hear(r);
            if (turn) _text = 0f;
        }

        /// <summary>You got hit: a flash of red.</summary>
        public void Hurt()
        {
            _hurt = 0.3f;
            if (_red != null) return;
            var q = Make.Shape(PrimitiveType.Quad, G.Player.Camera.transform, "Ouch", new Vector3(0, 0, 0.2f), new Vector3(1.6f, 1.6f, 1f), "Ghost");
            q.layer = Layers.HudOnly;
            _red = q.GetComponent<Renderer>();
            _red.sharedMaterial = Palette.Tinted("Ghost", new Color(0.9f, 0.05f, 0.03f, 0.3f));
            _red.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void OnDestroy()
        {
            if (_red != null) Destroy(_red.gameObject);
            if (_dressed && G != null && G.Player != null) { G.Player.Avatar.Undress(); G.Player.ApplyLook(); }
        }

        ActorInfo? Me => G.InfoOf(G.MyId);

        void Update()
        {
            float dt = Time.deltaTime;
            _time = Mathf.Max(0f, _time - dt);
            if (_red != null)
            {
                _hurt -= dt;
                _red.enabled = _hurt > 0f;
                if (_hurt > 0f) _red.sharedMaterial.SetColor("_BaseColor", new Color(0.9f, 0.05f, 0.03f, _hurt));
            }
            if (_info.Phase == RoundPhase.Countdown)
            {
                int n = Mathf.CeilToInt(_time);
                if (n != _count && n <= 3 && n > 0) { G.ShowHud(n.ToString(), 0.9f); Sfx.Play(Sfx.Click, G.Player.HeadPosition, 0.6f); }
                _count = n;
            }
            Picker();
            _text -= dt;
            if (_text <= 0f) { _text = 0.25f; Say(); }
        }

        // ---------------------------------------------------------------- the corner text

        const float Fresh = 12f;             // how long you're told what this is and what to do; after that it's only in the way
        string _told = "";
        float _toldAt;
        void Say()
        {
            _sb.Length = 0;
            string what = (_mode.HasValue ? _mode.Value.ToString() : "") + (_info.Phase == RoundPhase.Playing ? "+" : "-") + _info.Goal;
            if (what != _told) { _told = what; _toldAt = Time.time; }
            bool fresh = _info.Phase == RoundPhase.Countdown || Time.time < _toldAt + Fresh;
            if (_mode.HasValue)
            {
                if (fresh) _sb.Append(ModeCatalog.Get(_mode.Value).Name.ToUpperInvariant()).Append("   ");
                bool clock = _info.Phase == RoundPhase.Countdown || _info.Phase == RoundPhase.Playing && _mode != GameMode.Backrooms;
                if (clock) _sb.Append(Mathf.CeilToInt(_time) / 60).Append(':').Append((Mathf.CeilToInt(_time) % 60).ToString("00"));
                if (fresh || clock) _sb.Append('\n');
            }
            if (_war != null && _info.Phase == RoundPhase.Playing) _war.Say(_sb);
            if (fresh && !string.IsNullOrEmpty(_info.Goal)) _sb.Append(_info.Goal).Append('\n');
            var me = Me;
            if (me.HasValue && _mode.HasValue && _info.Phase != RoundPhase.None)
            {
                var m = me.Value;
                if ((m.Flags & ActorFlags.Dead) != 0) _sb.Append(_mode == GameMode.War ? "" : "You're dead\n");
                else if ((m.Flags & ActorFlags.Infected) != 0) _sb.Append("You're infected: touch the others\n");
                else if (fresh && (m.Flags & ActorFlags.Monster) != 0) _sb.Append("You're the monster\n");
                else if (_mode == GameMode.War) _sb.Append("Health ").Append(m.Hp).Append('/').Append(m.MaxHp).Append('\n');
            }
            G.SetObjective(_sb.ToString());
        }

        /// <summary>The board in front of you while there's something to choose.</summary>
        void Picker()
        {
            bool vote = _info.Phase == RoundPhase.Countdown && _time > 0.6f && Me.HasValue && _mode == GameMode.Blackout && _info.Extra == BlackoutMode.Voting;
            bool enough = _info.OnlyBots && Me.HasValue && (Me.Value.Flags & ActorFlags.Dead) != 0;
            if (_picker != null && enough != _enough) { _picker.Shut(); _picker = null; }
            _enough = enough;
            if (enough) EndVote();
            else if (vote) MonsterVote();
            else if (_picker != null) { _picker.Shut(); _picker = null; }
        }

        /// <summary>Blackout: who's the monster this time?</summary>
        void MonsterVote()
        {
            if (_picker == null)
            {
                _picker = Close("WHO'S THE MONSTER?", new Vector2(2.7f, 1.2f));
                for (int i = 0; i < 2; i++)
                {
                    string what = i == 0 ? "player" : "bot";
                    _choice[i] = _picker.AddButton("", new Vector2(-0.64f + i * 1.28f, -0.12f), new Vector2(1.18f, 0.52f), () => G.Do(new NetAct { Kind = ActKind.Vote, S = what }));
                }
            }
            Tally("ONE OF US", "A BOT");
        }
        readonly PokeButton[] _choice = new PokeButton[2];
        bool _enough;

        /// <summary>You're out, everybody's out, and the bots are having all the fun.</summary>
        void EndVote()
        {
            if (_picker == null)
            {
                _picker = Close("ONLY BOTS LEFT", new Vector2(2.7f, 1.2f));
                for (int i = 0; i < 2; i++)
                {
                    string what = i == 0 ? "end" : "stay";
                    _choice[i] = _picker.AddButton("", new Vector2(-0.64f + i * 1.28f, -0.12f), new Vector2(1.18f, 0.52f), () => G.Do(new NetAct { Kind = ActKind.Vote, S = what }));
                }
            }
            Tally("END IT", "KEEP WATCHING");
        }

        void Tally(string a, string b)
        {
            var n = (_info.Votes ?? "").Split(',');
            for (int i = 0; i < 2; i++)
            {
                string s = (i == 0 ? a : b) + (n.Length > i && n[i] != "0" && n[i] != "" ? "\n" + n[i] : "");
                if (_choice[i] != null && _choice[i].Text != null && _choice[i].Text.text != s) _choice[i].Text.text = s;
            }
        }

        /// <summary>A small board right in front of you, in reach of your hands.</summary>
        static WorldBoard _asks;
        /// <summary>A menu hangs in front of your nose.</summary>
        public static bool Asking => _asks != null || Reads != null && Reads.gameObject.activeInHierarchy;
        /// <summary>A board that already says everything the round's text says (The General).</summary>
        internal static WorldBoard Reads;

        internal WorldBoard Close(string title, Vector2 size)
        {
            var cam = G.Player.Camera.transform;
            Vector3 f = cam.forward;
            f.y = 0;
            f = f.sqrMagnitude < 0.01f ? Vector3.forward : f.normalized;
            float k = G.Player.InVR ? 0.34f : 0.4f;
            Vector3 at = cam.position + f * (G.Player.InVR ? 0.52f : 0.85f) + Vector3.down * 0.16f;
            var b = WorldBoard.Create(new Pose(at, Quaternion.LookRotation(-f)), size, title, false, transform);
            _asks = b;
            b.transform.localScale = Vector3.one * k;
            foreach (var c in b.GetComponentsInChildren<Collider>()) if (!c.isTrigger) c.enabled = false; // never in the way
            return b;
        }
    }
}
