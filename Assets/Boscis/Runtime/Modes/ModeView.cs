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
        readonly List<Transform> _marks = new List<Transform>();
        readonly StringBuilder _sb = new StringBuilder();

        public static ModeView Create(WorldInfo w)
        {
            var v = new GameObject("ModeView").AddComponent<ModeView>();
            v._world = w;
            v._mode = w.Mode < 0 ? (GameMode?)null : (GameMode)w.Mode;
            v._hazard = v.G.Map.WaterFrom;
            if (v._mode == GameMode.RussianRoulette) v._table = RouletteTable.Create(v.transform);
            return v;
        }

        public void Hear(RoundInfo r)
        {
            bool turn = _info != r || r.Phase != _info.Phase;
            _info = r;
            _time = r.Time;
            _turnTime = r.Hazard;
            foreach (var a in r.Actors)
            {
                var av = G.AvatarOf(a.Id);
                if (av == null) continue;
                bool dead = (a.Flags & ActorFlags.Dead) != 0;
                // A dead bot is its own body. Not on a chess board, though, and not when it was pretending to be a barrel.
                bool body = dead && (a.Flags & ActorFlags.Bot) != 0 && a.Look == 0 && _mode != GameMode.ChessBattle;
                av.SetCostume(a.Look, dead && !body, body);
                av.SetTint((a.Flags & ActorFlags.Infected) != 0 ? new Color(0.25f, 0.95f, 0.2f)
                    : (a.Flags & ActorFlags.Seeker) != 0 ? new Color(0.95f, 0.15f, 0.12f)
                    : _mode == GameMode.ChessBattle ? (a.Team == 1 ? new Color(0.95f, 0.91f, 0.82f) : new Color(0.13f, 0.11f, 0.13f))
                    : (Color?)null);
            }
            if (_mode == GameMode.Blackout && r.Phase == RoundPhase.Over && r.Extra == 1 && !_lit) { _lit = true; G.Map.Lights.Flicker(0.6f); G.Map.Lights.Set(1f, 1f, false, false); Sfx.Play(Sfx.Power, G.Player.HeadPosition); }
            if (_table != null) _table.Hear(r);
            Marks();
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

        void OnDestroy() { if (_red != null) Destroy(_red.gameObject); }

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
            if (goal && !string.IsNullOrEmpty(_info.Goal)) _sb.Append(_info.Goal).Append('\n');
            var me = Me;
            if (me.HasValue && _mode.HasValue && _info.Phase != RoundPhase.None)
            {
                var m = me.Value;
                bool dead = (m.Flags & ActorFlags.Dead) != 0;
                if (dead) _sb.Append("You're out. Float around and watch!\n");
                else if ((m.Flags & ActorFlags.Infected) != 0) _sb.Append("You're INFECTED: touch the others\n");
                else if (fresh && (m.Flags & ActorFlags.Seeker) != 0) _sb.Append("You're SEEKING\n");
                else if (fresh && (m.Flags & ActorFlags.Monster) != 0) _sb.Append("You're the MONSTER\n");
                else if (_mode == GameMode.PvP || _mode == GameMode.PvE || _mode == GameMode.ChessBattle) _sb.Append("Health ").Append(Mathf.Max(0, (int)m.Hp)).Append('/').Append(m.MaxHp).Append('\n');
                if (_mode == GameMode.ChessBattle && _info.Phase == RoundPhase.Playing)
                    _sb.Append(_info.Extra == m.Team ? "YOUR TURN " : "Their turn, keep shooting ").Append(Mathf.Max(0, Mathf.CeilToInt(_turnTime))).Append('\n');
            }
            if (_mode == GameMode.PvP || _mode == GameMode.KingOfTheHill || _mode == GameMode.PvE)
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
            if (!hill && !exit) return;
            if (_hill == null)
            {
                _hill = Make.Shape(PrimitiveType.Cylinder, transform, "Zone", Vector3.zero, Vector3.one, "Zone").transform;
                _beam = Make.Shape(PrimitiveType.Cylinder, transform, "Beam", Vector3.zero, Vector3.one, "Zone").transform;
                foreach (var t in new[] { _hill, _beam }) { t.gameObject.layer = Layers.Actor; t.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            }
            float r = hill ? HillMode.Radius : 1.6f, h = 0.35f + 0.1f * Mathf.Sin(Time.time * 3f);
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
            bool chess = before && _mode == GameMode.ChessBattle && Me.Value.Look >= 100, vote = before && _mode == GameMode.Blackout && _info.Extra == BlackoutMode.Voting;
            if (!chess && !vote) { if (_picker != null) { _picker.Shut(); _picker = null; } return; }
            if (vote) { MonsterVote(); return; }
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
            var n = (_info.Votes ?? "").Split(',');
            for (int i = 0; i < 2; i++)
            {
                string s = (i == 0 ? "ONE OF US" : "A BOT") + (n.Length > i && n[i] != "0" && n[i] != "" ? "\n" + n[i] : "");
                if (_choice[i] != null && _choice[i].Text != null && _choice[i].Text.text != s) _choice[i].Text.text = s;
            }
        }
        readonly PokeButton[] _choice = new PokeButton[2];

        /// <summary>A small board right in front of you, in reach of your hands.</summary>
        WorldBoard Close(string title, Vector2 size)
        {
            var cam = G.Player.Camera.transform;
            Vector3 f = cam.forward;
            f.y = 0;
            f = f.sqrMagnitude < 0.01f ? Vector3.forward : f.normalized;
            float k = G.Player.InVR ? 0.34f : 0.4f;
            Vector3 at = cam.position + f * (G.Player.InVR ? 0.52f : 0.85f) + Vector3.down * 0.16f;
            var b = WorldBoard.Create(new Pose(at, Quaternion.LookRotation(-f)), size, title, false, transform);
            b.transform.localScale = Vector3.one * k;
            foreach (var c in b.GetComponentsInChildren<Collider>()) if (!c.isTrigger) c.enabled = false; // never in the way
            return b;
        }
    }

    /// <summary>
    /// Finishers: kill somebody with your ability and the two of you get a four-second film of it, shot on a little planet far
    /// away from the map and shown on a cinema screen in front of you. The round just keeps going behind it.
    /// </summary>
    public class FinisherStage : MonoBehaviour
    {
        static FinisherStage _now;
        const float Seconds = 4.2f;
        static readonly Vector3 Place = new Vector3(0, 600f, 0);
        Ability _how;
        MonkeyAvatar _k, _v;
        Transform _screen, _banana;
        Camera _cam;
        RenderTexture _rt;
        Material _mat;
        float _t;
        bool _popped, _shot;

        public static void Stop() { if (_now != null) Destroy(_now.gameObject); _now = null; }

        public static void Play(int killer, int victim, Ability how)
        {
            var g = Game.Instance;
            if (g.MyId != killer && g.MyId != victim) return;
            var a = g.AvatarOf(killer);
            var b = g.AvatarOf(victim);
            if (a == null || b == null) return;
            Stop();
            _now = new GameObject("Finisher").AddComponent<FinisherStage>();
            _now.Build(a, b, how);
        }

        void Build(MonkeyAvatar killer, MonkeyAvatar victim, Ability how)
        {
            _how = how;
            transform.position = Place;
            Make.Shape(PrimitiveType.Sphere, transform, "Planet", new Vector3(0, -8f, 0), Vector3.one * 16f, how == Ability.BananaGun ? "Banana" : how == Ability.Parry ? "PaintBlue" : how == Ability.SuperSpeed ? "Orange" : "Purple");
            for (int i = 0; i < 9; i++) Make.Shape(PrimitiveType.Sphere, transform, "Star", Quaternion.Euler(i * 23f - 80f, i * 47f - 60f, 0) * Vector3.forward * 30f, Vector3.one * (0.3f + i % 3 * 0.25f), "Light");
            _k = Copy(killer);
            _v = Copy(victim);
            if (how == Ability.BananaGun)
            {
                var gun = Make.Model("BananaGun", _k.RightHand);
                if (gun != null) { gun.transform.localRotation = Fist.Gun(Quaternion.identity, false) * gun.transform.localRotation; gun.transform.localPosition += Fist.Palm; }
                _banana = new GameObject("Banana").transform;
                _banana.SetParent(transform, false);
                var m = Make.Model("Banana", _banana);
                if (m != null) m.transform.localScale *= 2.4f;
            }
            Layers.SetRecursive(gameObject, Layers.Actor);

            _rt = Make.Picture("Finisher", 768, 432);
            _cam = new GameObject("FinisherCamera").AddComponent<Camera>();
            _cam.transform.SetParent(transform, false);
            _cam.targetTexture = _rt;
            _cam.stereoTargetEye = StereoTargetEyeMask.None;
            _cam.cullingMask = 1 << Layers.Actor;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0.03f, 0.02f, 0.08f);
            _cam.farClipPlane = 80f;
            _cam.fieldOfView = 38f;
            _cam.depth = -9;

            _screen = new GameObject("FinisherScreen").transform;
            _mat = new Material(Palette.Mat("Screen"));
            _mat.SetTexture("_BaseMap", _rt);
            _mat.SetColor("_BaseColor", Color.white);
            _mat.renderQueue = 3900;
            Make.Shape(PrimitiveType.Cube, _screen, "Frame", new Vector3(0, 0, 0.012f), new Vector3(1.03f, 0.59f, 0.015f), "Black");
            var quad = Make.Shape(PrimitiveType.Quad, _screen, "Picture", Vector3.zero, new Vector3(1f, 0.5625f, 1f), "Screen");
            quad.GetComponent<Renderer>().sharedMaterial = _mat;
            Layers.SetRecursive(_screen.gameObject, Layers.HudOnly);
            PlaceScreen(1f);
        }

        MonkeyAvatar Copy(MonkeyAvatar of)
        {
            var c = MonkeyAvatar.Create(transform, false, Layers.Actor);
            c.SetLook(of.Fur.GetColor("_BaseColor"), of.HatId, of.FaceId, false);
            return c;
        }

        void OnDestroy()
        {
            if (_screen != null) Destroy(_screen.gameObject);
            if (_mat != null) Destroy(_mat);
            if (_rt != null) { _rt.Release(); Destroy(_rt); }
        }

        void PlaceScreen(float k)
        {
            var cam = Game.Instance.Player.Camera.transform;
            bool vr = Game.Instance.Player.InVR;
            Vector3 want = cam.position + cam.forward * (vr ? 1.25f : 0.8f) + cam.up * (vr ? 0.32f : 0.2f);
            _screen.position = Vector3.Lerp(_screen.position, want, k);
            _screen.rotation = Quaternion.LookRotation(_screen.position - cam.position);
            _screen.localScale = Vector3.one * (vr ? 0.85f : 0.52f) * Mathf.SmoothStep(0f, 1f, Mathf.Min(_t * 5f, (Seconds - _t) * 5f));
        }

        void LateUpdate()
        {
            _t += Time.deltaTime;
            if (_t >= Seconds) { Destroy(gameObject); return; }
            PlaceScreen(1f - Mathf.Exp(-9f * Time.deltaTime));

            Vector3 up = Vector3.up * MonkeyAvatar.BodyLength, k = new Vector3(-0.9f, 0, 0) + up, v = new Vector3(0.9f, 0, 0) + up, look = Vector3.up * 0.4f;
            Quaternion kr = Quaternion.LookRotation(Vector3.right), vr = Quaternion.LookRotation(Vector3.left);
            Vector3 kl = new Vector3(0.3f, -0.3f, 0.24f), krh = new Vector3(0.3f, -0.3f, -0.24f), vl = new Vector3(-0.3f, -0.35f, -0.24f), vrh = new Vector3(-0.3f, -0.35f, 0.24f);
            float zoom = 1f;
            bool fist = false;
            switch (_how)
            {
                case Ability.BananaGun:
                    krh = new Vector3(0.45f, -0.05f, -0.12f);
                    fist = true;
                    float f = Mathf.Clamp01((_t - 1.1f) / 0.35f);
                    _banana.localPosition = Vector3.Lerp(k + new Vector3(0.7f, 0, -0.1f), v, f);
                    _banana.localRotation = Quaternion.Euler(_t * 800f, 90f, 0);
                    _banana.gameObject.SetActive(_t > 1.1f && f < 1f);
                    if (_t > 1.1f && !_shot) { _shot = true; Sfx.Play(Sfx.Pew, Game.Instance.Player.HeadPosition, 0.8f); }
                    float puff = _t > 1.45f && !_popped ? 1f + Mathf.Pow(Mathf.Clamp01((_t - 1.45f) / 1.2f), 2f) * 1.6f + Mathf.Sin(_t * 40f) * 0.05f : 1f;
                    _v.transform.localScale = Vector3.one * puff; // swells up like a balloon
                    v /= puff;
                    if (_t > 2.65f) Pop(new Vector3(0.9f, 0.7f, 0));
                    break;
                case Ability.Parry:
                    float swing = Mathf.Clamp01((_t - 0.9f) / 0.25f);
                    if (_t < 1.2f) { v = Vector3.Lerp(new Vector3(1.6f, 0, 0) + up, new Vector3(0.1f, 0.15f, 0) + up, swing); vrh = Vector3.Lerp(vrh, new Vector3(-0.6f, 0, 0.1f), swing); }
                    else
                    {
                        if (!_shot) { _shot = true; Sfx.Play(Sfx.Bell, Game.Instance.Player.HeadPosition, 1f); Gore.Dust(Place + v + Vector3.left * 0.3f, Vector3.right, 20); }
                        float away = _t - 1.2f;
                        v = up + new Vector3(0.1f + away * 9f, away * 3.5f, away * 14f); // off into space
                        vr = Quaternion.Euler(away * 900f, 200f, away * 400f);
                        look = Vector3.Lerp(look, v * 0.4f, Mathf.Clamp01(away));
                    }
                    kl = krh = new Vector3(0.35f, -0.02f, 0);
                    kl.z = 0.12f; krh.z = -0.12f;
                    break;
                case Ability.SuperSpeed:
                    if (_t > 0.8f && _t < 2.4f)
                    {
                        float a = (_t - 0.8f) * 26f;
                        k = new Vector3(0.9f + Mathf.Cos(a) * 0.9f, 0.1f * Mathf.Sin(a * 3f), Mathf.Sin(a) * 0.9f) + up;
                        kr = Quaternion.LookRotation(new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)));
                        kl = kr * new Vector3(-0.2f, -0.2f, 0.4f); krh = kr * new Vector3(0.2f, -0.2f, 0.4f);
                        vr = Quaternion.Euler(0, _t * 700f, 0);
                        fist = true;
                    }
                    else if (_t >= 2.4f)
                    {
                        if (_t > 2.7f) _v.LosePart(BodyPart.Nose, 99f);
                        if (_t > 2.95f) _v.LosePart(BodyPart.LeftArm, 99f);
                        if (_t > 3.2f) _v.LosePart(BodyPart.RightArm, 99f);
                        if (_t > 3.45f) _v.LosePart(BodyPart.Half, 99f);
                        if (_t > 3.8f) Pop(new Vector3(0.9f, 0.5f, 0));
                    }
                    break;
                default: // super strength: over the head, once round, and into orbit
                    float lift = Mathf.SmoothStep(0, 1, Mathf.Clamp01((_t - 0.6f) / 0.7f));
                    kl = Vector3.Lerp(kl, new Vector3(0.05f, 0.5f, 0.2f), lift);
                    krh = Vector3.Lerp(krh, new Vector3(0.05f, 0.5f, -0.2f), lift);
                    fist = lift > 0.5f;
                    if (_t > 0.3f) k = Vector3.Lerp(k, new Vector3(0.1f, 0, 0) + up, Mathf.Clamp01((_t - 0.3f) / 0.3f));
                    float spin = Mathf.Clamp01((_t - 1.3f) / 0.9f);
                    kr = Quaternion.Euler(0, 90f + spin * spin * 720f, 0);
                    if (_t < 2.2f) { v = Vector3.Lerp(v, k + new Vector3(0, 0.75f, 0), lift); vr = kr * Quaternion.Euler(-90f * lift, 180f, 0); }
                    else
                    {
                        if (!_shot) { _shot = true; Sfx.Play(Sfx.BigShot, Game.Instance.Player.HeadPosition, 0.8f); }
                        float away = _t - 2.2f;
                        v = k + new Vector3(away * 3f, 0.75f + away * 11f, away * 5f);
                        vr = Quaternion.Euler(away * 1100f, 90f, 0);
                        look = Vector3.Lerp(look, v * 0.5f, Mathf.Clamp01(away * 1.5f));
                        zoom = 1f + away;
                        if (_t > 3.5f) Pop(v);
                    }
                    break;
            }
            Set(_k, k, kr, kl, krh, fist);
            if (!_popped) Set(_v, v, vr, vl, vrh, _how == Ability.Parry && _t < 1.3f);
            float o = -20f + _t * 14f;
            _cam.transform.localPosition = look + Quaternion.Euler(12f, o, 0) * new Vector3(0, 0, -4.6f * zoom);
            _cam.transform.LookAt(transform.TransformPoint(look));
        }

        void Set(MonkeyAvatar m, Vector3 head, Quaternion rot, Vector3 l, Vector3 r, bool fist)
        {
            float s = m.transform.localScale.x;
            Vector3 h = transform.position + head * s;
            m.Pose(h, rot, h + l * s, rot * Quaternion.Euler(20f, 0, 0), h + r * s, rot * Quaternion.Euler(20f, 0, 0), fist, fist);
        }

        void Pop(Vector3 at)
        {
            if (_popped) return;
            _popped = true;
            _v.gameObject.SetActive(false);
            Gore.Burst(Place + at, Vector3.up, 120);
            Gore.Dust(Place + at, Vector3.up, 30);
            Sfx.Play(Sfx.Splat, Game.Instance.Player.HeadPosition, 1f);
            if (_how != Ability.BananaGun) return;
            _banana.gameObject.SetActive(true); // all that's left
            _banana.localPosition = new Vector3(0.9f, 0.1f, 0);
            _banana.localRotation = Quaternion.identity;
        }
    }
}
