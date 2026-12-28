using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// What you see of a round, on every machine: the timer and goal in the corner, who's what (costumes, colours), the water,
    /// the hill, the chess squares, the gun on the roulette table. It only looks at <see cref="RoundInfo"/>, never at the rules.
    /// </summary>
    public class ModeView : MonoBehaviour
    {
        Game G => Game.Instance;
        WorldInfo _world;
        GameMode? _mode;
        RoundInfo _info = new RoundInfo();
        float _time, _hazard, _text, _hurt, _turnTime;
        int _count = 99;
        bool _lit;
        Transform _water, _hill, _beam;
        Renderer _red;
        WorldBoard _picker;
        RouletteTable _table;
        BootWork _boots;
        SiegeView _siege;
        WarView _war;
        PartyView _party;
        IslandView _isle;
        TaleView _tale;
        BandView _band;
        PirateView _pirates;
        WayView _way;
        GeneralView _general;
        CabinView _cabin;
        RoyaleView _royale;
        WildsView _wilds;
        PoliceView _police;
        LoadsView _loads;
        readonly List<Transform> _marks = new List<Transform>();
        readonly StringBuilder _sb = new StringBuilder();

        public static ModeView Create(WorldInfo w)
        {
            var v = new GameObject("ModeView").AddComponent<ModeView>();
            v._world = w;
            v._mode = w.Mode < 0 ? (GameMode?)null : (GameMode)w.Mode;
            v._hazard = v.G.Map.WaterFrom;
            if (v._mode == GameMode.Football) v._boots = v.gameObject.AddComponent<BootWork>();
            if (v._mode == GameMode.Siege) v._siege = v.gameObject.AddComponent<SiegeView>();
            if (v._mode == GameMode.War) v._war = v.gameObject.AddComponent<WarView>();
            if (v._mode == GameMode.Band) v._band = v.gameObject.AddComponent<BandView>();
            if (v._mode == GameMode.Cabin) { v._cabin = v.gameObject.AddComponent<CabinView>(); v._loads = v.gameObject.AddComponent<LoadsView>(); }
            if (v._mode == GameMode.Wilds) v._wilds = v.gameObject.AddComponent<WildsView>();
            if (v._mode == GameMode.Royale) v._royale = v.gameObject.AddComponent<RoyaleView>();
            if (v._mode == GameMode.Police) { v._police = v.gameObject.AddComponent<PoliceView>(); v._loads = v.gameObject.AddComponent<LoadsView>(); }
            if (v._mode == GameMode.Pirates) { v._pirates = v.gameObject.AddComponent<PirateView>(); v._loads = v.gameObject.AddComponent<LoadsView>(); }
            if (v._mode == GameMode.General) v._general = v.gameObject.AddComponent<GeneralView>();
            if (v._mode == GameMode.Backrooms) v._way = WayView.On(v, w);
            if (PartyView.Wants(v._mode)) v._party = PartyView.On(v, v._mode.Value);
            if (v._mode == GameMode.OpenWorld) { v._isle = v.gameObject.AddComponent<IslandView>(); v._tale = v.gameObject.AddComponent<TaleView>(); }
            MonkeyAvatar.Nameless = v._mode == GameMode.Agent;
            if (v._mode == GameMode.RussianRoulette) v._table = RouletteTable.Create(v.transform);
            return v;
        }

        public void Hear(RoundInfo r)
        {
            bool turn = _info != r || r.Phase != _info.Phase;
            _info = r;
            _time = r.Time;
            _turnTime = r.Hazard;
            if (_band != null) _band.Hear(r);
            if (_pirates != null) _pirates.Hear(r);
            if (_cabin != null) _cabin.Hear(r);
            if (_way != null) _way.Hear(r);
            if (_general != null) _general.Hear(r);
            if (_royale != null) _royale.Hear(r);
            if (_wilds != null) _wilds.Hear(r);
            if (_police != null) _police.Hear(r);
            if (_loads != null) _loads.Hear(r);
            if (_isle != null) _isle.Hear(r);
            if (_tale != null) _tale.Hear(r);
            foreach (var a in r.Actors)
            {
                var av = G.AvatarOf(a.Id);
                if (av == null) continue;
                Kit(a, av);
                bool dead = (a.Flags & ActorFlags.Dead) != 0;
                // A dead bot is its own body. Not on a chess board, though, and not when it was pretending to be a barrel.
                bool body = dead && (a.Flags & ActorFlags.Bot) != 0 && a.Look == 0 && _mode != GameMode.ChessBattle;
                av.SetCostume(a.Look, dead && !body, body);
                av.SetTint(_mode == GameMode.Siege || _mode == GameMode.War ? (Color?)null : (a.Flags & ActorFlags.Infected) != 0 ? new Color(0.25f, 0.95f, 0.2f)
                    : (a.Flags & ActorFlags.Seeker) != 0 ? new Color(0.95f, 0.15f, 0.12f)
                    : _mode == GameMode.ChessBattle ? (a.Team == 1 ? new Color(0.95f, 0.91f, 0.82f) : new Color(0.13f, 0.11f, 0.13f))
                    : (Color?)null);
            }
            if (_mode == GameMode.Blackout && r.Phase == RoundPhase.Over && r.Extra == 1 && !_lit) { _lit = true; G.Map.Lights.Flicker(0.6f); G.Map.Lights.Set(1f, 1f, false, false); Sfx.Play(Sfx.Power, G.Player.HeadPosition); }
            if (_table != null) _table.Hear(r);
            if (_siege != null) _siege.Hear(r);
            if (_war != null) _war.Hear(r);
            if (_party != null) _party.Hear(r);
            if (_boots != null) { _boots.Hear(r); _boots.Heard(); }
            Marks();
            if (turn) _text = 0f;
        }

        /// <summary>What this mode puts on you: boots and a shirt, or skis.</summary>
        void Kit(ActorInfo a, MonkeyAvatar av)
        {
            if (_mode == GameMode.Football)
            {
                var c = FootballMode.Shirts[a.Team & 1];
                av.PutOn(Footwear.Boots, a.Team == 0 ? new Color(0.95f, 0.78f, 0.1f) : new Color(0.95f, 0.45f, 0.1f));
                av.Jacket("Jersey", c);
            }
            else if (_mode == GameMode.Skiing) av.PutOn(Footwear.Skis, Color.HSVToRGB(a.Id * 0.173f % 1f, 0.8f, 0.9f));
            else if (_mode == GameMode.Siege)
            {
                if (_info.Extra == SiegeMode.Voting || a.Team > 1) return;
                av.Jacket("Puffer", SiegeMode.Coats[a.Team]);
            }
            else if (_mode == GameMode.Agent && (a.Flags & ActorFlags.Turn) != 0) { av.Jacket("Puffer", new Color(0.045f, 0.045f, 0.055f)); return; }
            else if (_mode == GameMode.Ultras) av.Jacket("Puffer", UltrasMode.Coats[a.Team & 1]);
            else if (_mode == GameMode.CaptureBanana) av.Jacket("Puffer", CaptureMode.Coats[a.Team & 1]);
            else if (_mode == GameMode.Snowball) av.Jacket("Puffer", CaptureMode.Coats[a.Team & 1]);
            else if (_mode == GameMode.Heist) av.Jacket("Puffer", a.Team == 0 ? new Color(0.07f, 0.07f, 0.08f) : new Color(0.25f, 0.36f, 0.6f));
            else if (_mode == GameMode.War) av.Issue(WarView.Wears(_world.Map, a.Team));
            else return;
            if (a.Id == G.MyId) _dressed = true;
        }
        bool _dressed;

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
            MonkeyAvatar.Nameless = false;
            if (_dressed && G != null && G.Player != null) { G.Player.Avatar.Undress(); G.Player.ApplyLook(); }
        }

        ActorInfo? Me => G.InfoOf(G.MyId);

        void Update()
        {
            float dt = Time.deltaTime;
            _time = Mathf.Max(0f, _time - dt);
            _turnTime -= dt;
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
            Water(dt);
            Hill();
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
            // Here it says what to do next, or whose turn it is.
            bool goal = fresh || _mode == GameMode.Story || _mode == GameMode.RussianRoulette || _mode == GameMode.ChessBattle;
            if (_mode.HasValue)
            {
                if (fresh) _sb.Append(ModeCatalog.Get(_mode.Value).Name.ToUpperInvariant()).Append("   ");
                bool clock = _info.Phase == RoundPhase.Countdown || _info.Phase == RoundPhase.Playing && _mode != GameMode.Story && _mode != GameMode.PvE && _mode != GameMode.RussianRoulette && _mode != GameMode.Sandbox;
                if (clock) _sb.Append(Mathf.CeilToInt(_time) / 60).Append(':').Append((Mathf.CeilToInt(_time) % 60).ToString("00"));
                if (fresh || clock) _sb.Append('\n');
            }
            if (_mode == GameMode.Football && _info.Phase == RoundPhase.Playing) _sb.Append("Reds ").Append(_info.Extra / 100).Append(" - ").Append(_info.Extra % 100).Append(" Blues\n");
            if (_war != null && _info.Phase == RoundPhase.Playing) _war.Say(_sb);
            if (_isle != null && _info.Phase == RoundPhase.Playing) { _isle.Say(_sb); if (_tale != null) _tale.Say(_sb); }
            if (goal && !string.IsNullOrEmpty(_info.Goal)) _sb.Append(_info.Goal).Append('\n');
            var me = Me;
            if (me.HasValue && _mode.HasValue && _info.Phase != RoundPhase.None)
            {
                var m = me.Value;
                bool dead = (m.Flags & ActorFlags.Dead) != 0;
                if (_mode == GameMode.Siege && _info.Phase == RoundPhase.Playing)
                {
                    bool attack = m.Team == SiegeMode.Attackers, bomb = _info.Extra == SiegeMode.Bomb;
                    if (_info.Stage == SiegeMode.Ready) _sb.Append(attack ? "Get ready..." : bomb ? "Get in position" : "HIDE THE HOSTAGE").Append('\n');
                    else if (_info.Stage == SiegeMode.Attack && !dead) _sb.Append(attack ? bomb ? "Switch off both bombs" : "Bring back the hostage" : bomb ? "Guard the bombs" : "Guard the hostage").Append('\n');
                }
                if (_mode == GameMode.Agent && !dead && _info.Phase == RoundPhase.Playing)
                {
                    if (m.Team == AgentMode.Blown) _sb.Append("SPOTTED! Get out of sight\n");
                    else if (m.Team > 2) _sb.Append("Suspicion ").Append('|', Mathf.CeilToInt(m.Team / 5f)).Append('.', 20 - Mathf.CeilToInt(m.Team / 5f)).Append('\n');
                    _sb.Append("Targets ").Append(m.Score).Append('/').Append(AgentMode.Goal).Append('\n');
                }
                if (dead) _sb.Append(_mode == GameMode.War ? "" : _mode == GameMode.Siege ? "You're out until the next round\n" : _mode == GameMode.Agent ? "" : "You're out. Float around and watch!\n");
                else if ((m.Flags & ActorFlags.Infected) != 0) _sb.Append("You're INFECTED: touch the others\n");
                else if (_mode == GameMode.Juggernaut && (m.Flags & ActorFlags.Seeker) != 0) _sb.Append("JUGGERNAUT  ").Append(m.Hp).Append('/').Append(m.MaxHp).Append('\n');
                else if (fresh && (m.Flags & ActorFlags.Seeker) != 0) _sb.Append("You're SEEKING\n");
                else if (fresh && (m.Flags & ActorFlags.Monster) != 0) _sb.Append("You're the MONSTER\n");
                else if (_mode == GameMode.OpenWorld) { if (m.Team > 0 && m.Team <= IslandMap.Jobs.Count) _sb.Append(IslandMap.Jobs[m.Team - 1].Name).Append('\n').Append(IslandMap.Jobs[m.Team - 1].Say).Append('\n'); }
                else if (PartyView.Wants(_mode) && _mode != GameMode.HotPotato && _mode != GameMode.Sumo && _mode != GameMode.Parkour || _mode == GameMode.War || _mode == GameMode.Siege || _mode == GameMode.Agent || _mode == GameMode.PvP || _mode == GameMode.PvE || _mode == GameMode.ChessBattle) _sb.Append("Health ").Append(Mathf.Max(0, (int)m.Hp)).Append('/').Append(m.MaxHp).Append('\n');
                if (_mode == GameMode.ChessBattle && _info.Phase == RoundPhase.Playing)
                    _sb.Append(_info.Extra == m.Team ? "YOUR TURN " : "Their turn, keep shooting ").Append(Mathf.Max(0, Mathf.CeilToInt(_turnTime))).Append('\n');
            }
            if (_mode == GameMode.PvP || _mode == GameMode.KingOfTheHill || _mode == GameMode.PvE || _mode == GameMode.Skiing || _mode == GameMode.GunGame || _mode == GameMode.Juggernaut || _mode == GameMode.Duel || _mode == GameMode.Sumo)
                foreach (var a in _info.Actors.OrderByDescending(x => x.Score).Take(3)) _sb.Append(a.Score).Append("  ").Append(a.Name).Append(a.Id == G.MyId ? " (you)" : "").Append('\n');
            G.SetObjective(_sb.ToString());
        }

        // ---------------------------------------------------------------- things in the world

        void Water(float dt)
        {
            if (_mode != GameMode.DontSplash) return;
            if (_water == null)
            {
                _water = Make.Shape(PrimitiveType.Cube, transform, "Flood", Vector3.zero, new Vector3(300, 0.04f, 300), "Water").transform;
                var r = _water.GetComponent<Renderer>();
                r.sharedMaterial = Palette.Mat("Water");
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            if (_info.Phase != RoundPhase.None) _hazard = Mathf.MoveTowards(_hazard, _info.Hazard, dt * Mathf.Max(0.3f, Mathf.Abs(_info.Hazard - _hazard) * 2f));
            _water.position = new Vector3(0, _hazard - 0.02f + Mathf.Sin(Time.time * 1.3f) * 0.03f, 0);
        }

        void Hill()
        {
            bool hill = _mode == GameMode.KingOfTheHill && _info.Phase != RoundPhase.None, exit = _mode == GameMode.Story && _info.Extra == 1;
            bool home = _mode == GameMode.Siege && _info.Phase == RoundPhase.Playing && _info.Extra == SiegeMode.Hostage && _info.Stage == SiegeMode.Attack;
            if (_mode == GameMode.Siege && _hill != null) { _hill.gameObject.SetActive(home); _beam.gameObject.SetActive(home); }
            if (!hill && !exit && !home) return;
            if (_hill == null)
            {
                _hill = Make.Shape(PrimitiveType.Cylinder, transform, "Zone", Vector3.zero, Vector3.one, "Zone").transform;
                _beam = Make.Shape(PrimitiveType.Cylinder, transform, "Beam", Vector3.zero, Vector3.one, "Zone").transform;
                foreach (var t in new[] { _hill, _beam }) { t.gameObject.layer = Layers.Actor; t.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            }
            float r = hill ? HillMode.Radius : home ? SiegeMode.Zone : 1.6f, h = 0.35f + 0.1f * Mathf.Sin(Time.time * 3f);
            Vector3 at = Num.U(_info.Spot);
            _hill.position = at + Vector3.up * h * 0.5f;
            _hill.localScale = new Vector3(r * 2, h * 0.5f, r * 2);
            _beam.position = at + Vector3.up * 15f;
            _beam.localScale = new Vector3(0.5f, 15f, 0.5f);
        }

        // ---------------------------------------------------------------- chess

        static Square SquareOf(ActorInfo a) => new Square(a.Score % 8, a.Score / 8);

        /// <summary>Your square is gold, squares you can move to are green, and red where you'd take somebody.</summary>
        void Marks()
        {
            foreach (var m in _marks) if (m != null) Destroy(m.gameObject);
            _marks.Clear();
            var me = Me;
            if (_mode != GameMode.ChessBattle || !me.HasValue || _info.Phase != RoundPhase.Playing || (me.Value.Flags & ActorFlags.Dead) != 0 || me.Value.Look < 100) return;
            var mine = SquareOf(me.Value);
            Mark(mine, "Gold");
            if (_info.Extra != me.Value.Team) return;
            var alive = _info.Actors.Where(a => (a.Flags & ActorFlags.Dead) == 0).ToList();
            var own = alive.Where(a => a.Team == me.Value.Team && a.Id != me.Value.Id).Select(SquareOf).ToList();
            var enemy = alive.Where(a => a.Team != me.Value.Team).Select(SquareOf).ToList();
            foreach (var s in ChessRules.Moves((Piece)((me.Value.Look - 100) % 10), mine, me.Value.Team == 1, own, enemy)) Mark(s, enemy.Contains(s) ? "MonsterEye" : "NeonGreen");
        }

        void Mark(Square s, string mat)
        {
            const float T = ChessBoardMap.Tile;
            var root = new GameObject("Mark").transform;
            root.SetParent(transform, false);
            root.position = ChessBoardMap.At(s) + Vector3.up * 0.03f;
            for (int i = 0; i < 4; i++)
            {
                var q = Quaternion.Euler(0, i * 90f, 0);
                var e = Make.Shape(PrimitiveType.Cube, root, "Edge", q * new Vector3(0, 0, T * 0.45f), new Vector3(T * 0.9f, 0.03f, 0.12f), mat);
                e.transform.localRotation = q;
            }
            _marks.Add(root);
        }

        /// <summary>The board in front of you while there's something to choose before it starts.</summary>
        void Picker()
        {
            bool before = _info.Phase == RoundPhase.Countdown && _time > 0.6f && Me.HasValue;
            bool chess = before && _mode == GameMode.ChessBattle && Me.Value.Look >= 100, vote = before && _mode == GameMode.Blackout && _info.Extra == BlackoutMode.Voting, run = before && _mode == GameMode.Skiing && _info.Extra == SkiMode.Voting;
            bool enough = _info.OnlyBots && Me.HasValue && (Me.Value.Flags & ActorFlags.Dead) != 0;
            if (_picker != null && enough != _enough) { _picker.Shut(); _picker = null; }
            _enough = enough;
            if (enough) { EndVote(); return; }
            bool job = before && _mode == GameMode.Siege && _info.Extra == SiegeMode.Voting;
            if (job) { JobVote(); return; }
            if (!chess && !vote && !run) { if (_picker != null) { _picker.Shut(); _picker = null; } return; }
            if (vote) { MonsterVote(); return; }
            if (run) { RunVote(); return; }
            if (_picker != null) return;
            _picker = Close("PICK YOUR PIECE", new Vector2(2.9f, 1.5f));
            for (int i = 0; i < 6; i++)
            {
                int p = i;
                var w = Weapons.Get(ChessRules.GunOf((Piece)i));
                _picker.AddButton((Piece)i + " (" + (w != null ? w.Name : "-") + ")", new Vector2(-0.7f + (i % 2) * 1.4f, 0.26f - (i / 2) * 0.38f), new Vector2(1.32f, 0.32f),
                    () => G.Do(new NetAct { Kind = ActKind.Disguise, A = p }));
            }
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
        /// <summary>Skiing: which way down?</summary>
        void RunVote()
        {
            if (_picker == null)
            {
                _picker = Close("WHERE TO?", new Vector2(2.7f, 1.2f));
                for (int i = 0; i < 2; i++)
                {
                    string what = i == 0 ? "mountain" : "endless";
                    _choice[i] = _picker.AddButton("", new Vector2(-0.64f + i * 1.28f, -0.12f), new Vector2(1.18f, 0.52f), () => G.Do(new NetAct { Kind = ActKind.Vote, S = what }));
                }
            }
            Tally("THE MOUNTAIN", "NEVER-ENDING RUN");
        }
        /// <summary>Siege: bombs or a hostage?</summary>
        void JobVote()
        {
            if (_picker == null)
            {
                _picker = Close("WHAT'S THE JOB?", new Vector2(2.7f, 1.2f));
                for (int i = 0; i < 2; i++)
                {
                    string what = i == 0 ? "bomb" : "hostage";
                    _choice[i] = _picker.AddButton("", new Vector2(-0.64f + i * 1.28f, -0.12f), new Vector2(1.18f, 0.52f), () => G.Do(new NetAct { Kind = ActKind.Vote, S = what }));
                }
            }
            Tally("BOMBS", "HOSTAGE");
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
