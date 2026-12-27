using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>What the small modes share: coming back after a while, falling off the map, and things everybody sees (Info.Options, drawn by PartyView).</summary>
    public abstract class PartyMode : ModeController
    {
        protected float Beat;
        /// <summary>Something for everybody to see: what it is, who has it (-1 = nobody) and where it is.</summary>
        protected static string Mark(string look, int owner, Vector3 at) => look + " " + owner + " " + Num.S(at.x) + " " + Num.S(at.y) + " " + Num.S(at.z);

        /// <summary>True twice a second or so: often enough to think.</summary>
        protected bool Now(float dt, float every = 0.4f)
        {
            Beat -= dt;
            if (Beat > 0f) return false;
            Beat = every;
            return true;
        }

        /// <summary>Off the edge: that's the end of you.</summary>
        protected void Falling()
        {
            foreach (var a in Actors.ToList()) if (a.Alive && !a.InFilm && a.Body.y < Map.Drop) Kill(a.LastHitBy, a);
        }

        protected void Return(Actor a, float after, System.Func<Vector3> where, System.Action<Actor> kit) => StartCoroutine(Later(after, () =>
        {
            if (a.Gone || a.Alive || !Playing) return;
            a.Revive();
            Put(a, where());
            kit(a);
            Dirty();
        }));

        protected static readonly WeaponId[] Fair = { WeaponId.Pistol, WeaponId.Revolver, WeaponId.Smg, WeaponId.Rifle, WeaponId.Shotgun, WeaponId.Crossbow, WeaponId.BananaGun, WeaponId.DoubleBarrel };
        protected void Gun(Actor a, WeaponId w) { a.Give(WeaponId.None, true); a.Give(w, true); }
        protected Actor First => Actors.OrderByDescending(a => a.Score).First();
        protected void All(string text, float seconds = 2f) => G.Emit(new NetAct { Kind = ActKind.HudAll, S = text, F = seconds });

        /// <summary>The two start points that are furthest from each other.</summary>
        protected void Ends(out Vector3 a, out Vector3 b)
        {
            var s = Map.RunnerSpawns.Concat(Map.MonsterSpawns).ToList();
            a = b = s[0];
            foreach (var p in s) foreach (var q in s) if ((p - q).sqrMagnitude > (a - b).sqrMagnitude) { a = p; b = q; }
        }

        /// <summary>A place to stand somewhere round this one.</summary>
        protected Vector3 Round(Vector3 at, float far)
        {
            Vector3 p;
            for (int i = 0; i < 8; i++)
                if (GameMap.NavPoint(at + Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward * Random.Range(far * 0.4f, far), 1.5f, out p) && Mathf.Abs(p.y - at.y) < 2f) return p;
            return at;
        }
    }

    /// <summary>1v1: one against one, the same gun for both, first to five. More people? The loser goes to the back of the queue.</summary>
    public class DuelMode : PartyMode
    {
        protected override int Needs => 2;
        protected override int Fill => 2;
        protected override bool Combat => true;
        protected override bool Finishes => true;
        protected override float Length => 420f;
        public const int Goal = 5;
        static readonly WeaponId[] Guns = { WeaponId.Pistol, WeaponId.Revolver, WeaponId.Shotgun, WeaponId.Sniper, WeaponId.Smg, WeaponId.Rifle, WeaponId.Crossbow, WeaponId.Katana, WeaponId.Bow, WeaponId.Launcher, WeaponId.DoubleBarrel, WeaponId.Shuriken, WeaponId.Knife, WeaponId.BoltRifle, WeaponId.WarHammer };
        readonly List<Actor> _queue = new List<Actor>();
        Actor _a, _b;
        float _hold = -1f, _bout;
        bool _on;
        int _round;

        protected override void Setup()
        {
            Info.Goal = $"First to {Goal} rounds";
            _queue.AddRange(Shuffled(Actors));
            foreach (var a in Actors) a.Freeze(true);
            foreach (var a in People) a.Hud($"1V1\nSame gun for both. First to {Goal}!", 4f);
        }

        protected override void OnStart() => Next();

        void Next()
        {
            if (!Playing) return;
            _queue.RemoveAll(a => a.Gone);
            if (_queue.Count < 2) return;
            _a = _queue[0]; _b = _queue[1];
            _round++;
            var s = Map.RunnerSpawns;
            var gun = Guns[Rng.Next(Guns.Length)];
            foreach (var a in _queue.ToList())
            {
                bool plays = a == _a || a == _b;
                if (!plays) { if (a.Alive) a.Die(); a.Hud($"{_a.Name}  vs  {_b.Name}", 3f); continue; }
                if (!a.Alive) a.Revive();
                a.Hp = a.MaxHp;
                a.LastHitBy = null;
                Put(a, s[(a == _a ? 0 : 1) % s.Count]);
                Gun(a, gun);
                a.Freeze(true);
                if (a.IsBot) { ((BotActor)a).Bot.Foe = null; }
                a.Hud($"ROUND {_round}\n{(a == _a ? _b : _a).Name}\n{Weapons.Get(gun).Name}", 2.4f);
            }
            _on = false;
            _hold = 3f;
            Info.Extra = _round;
            Dirty();
        }

        protected override void Tick(float dt)
        {
            if (!_on && _hold > 0f)
            {
                _hold -= dt;
                if (_hold > 0f) return;
                _on = true;
                _bout = 0f;
                foreach (var a in new[] { _a, _b }) { a.Freeze(false); a.Hud("FIGHT!", 1f); }
                G.Emit(new NetAct { Kind = ActKind.Sound, A = 9, P = Num.N(_a.Body) });
                Freshen(_a, _b); Freshen(_b, _a);
            }
            if (!_on) return;
            _bout += dt;
            Falling();
            // Nobody hides for ever.
            if (_bout > 50f && Now(dt, 1f)) foreach (var a in new[] { _a, _b }) if (a.Alive) { a.Spot((a == _a ? _b : _a).Id.ToString(), 1.2f); }
        }
        static void Freshen(Actor a, Actor foe) { if (a.IsBot) ((BotActor)a).Bot.Foe = foe; }

        protected override bool CanHurt(Actor by, Actor target) => _on && base.CanHurt(by, target) && (by == _a || by == _b) && (target == _a || target == _b);

        protected override void OnKill(Actor by, Actor target)
        {
            if (!_on || target != _a && target != _b) return;
            _on = false;
            Won(target == _a ? _b : _a, target);
        }

        void Won(Actor won, Actor lost)
        {
            won.Score++;
            if (won.IsBot) ((BotActor)won).Bot.Foe = null;
            if (!lost.IsBot || !won.IsBot) { won.Hud($"{won.Score} : {lost.Score}", 2f); lost.Hud($"{lost.Score} : {won.Score}", 2f); }
            if (!won.IsBot) won.Quest(QuestKind.KillInPvP);
            _queue.Remove(lost);
            _queue.Add(lost);
            Dirty();
            if (won.Score >= Goal) { Finish($"{won.Name} WINS THE DUEL!", a => a == won, 60, 20); return; }
            StartCoroutine(Later(2.6f, Next));
        }

        protected override void OnJoin(Actor a) { _queue.Add(a); if (_queue.Count > 2) a.Die(); }
        protected override void OnLeave(Actor a)
        {
            _queue.Remove(a);
            if (a != _a && a != _b || !Playing) return;
            _on = false; _hold = -1f;
            if (_queue.Count < 2) _queue.Add(SpawnBot(SafeSpot(a)));
            StartCoroutine(Later(1.5f, Next));
        }
        protected override void TimeUp() { var best = First; Finish($"{best.Name} WINS THE DUEL!", a => a == best, 60, 20); }
    }

    /// <summary>Gun Game: every kill gives you the next gun. The last one is a frying pan. Get hit with something you swing and you lose one.</summary>
    public class GunGameMode : PartyMode
    {
        protected override int Needs => 2;
        protected override int Fill => 8;
        protected override bool Combat => true;
        protected override float Length => 480f;
        public static readonly WeaponId[] Ladder = { WeaponId.Pistol, WeaponId.Smg, WeaponId.Shotgun, WeaponId.Rifle, WeaponId.Revolver, WeaponId.Minigun, WeaponId.Crossbow, WeaponId.Sniper, WeaponId.Launcher, WeaponId.Bow, WeaponId.Shuriken, WeaponId.Railgun, WeaponId.Knife, WeaponId.FryingPan };

        protected override void Setup()
        {
            Info.Goal = $"{Ladder.Length} guns. One kill each!";
            foreach (var a in Actors) { Gun(a, Ladder[0]); a.Hud("GUN GAME\nA kill gives you the next gun", 4f); }
        }

        protected override void Tick(float dt)
        {
            Falling();
            if (!Now(dt)) return;
            foreach (var b in Bots) b.Foe = Nearest(b.transform.position, a => a != b.Actor && Bots.Count(o => o != b && o.Foe == a) < 2);
        }

        protected override void OnKill(Actor by, Actor target)
        {
            Return(target, 2.5f, () => SafeSpot(target), a => Gun(a, Ladder[a.Score]));
            if (by == null || by == target || !by.Alive) return;
            var with = Weapons.Get(by.Weapon);
            if (with != null && with.Melee && target.Score > 0) { target.Score--; target.Hud($"{by.Name} took your gun!", 2f); }
            by.Score++;
            by.Quest(QuestKind.KillInPvP);
            if (by.Score >= Ladder.Length) { by.Score = Ladder.Length; Finish($"{by.Name} WENT THROUGH ALL OF THEM!", a => a == by, 60); return; }
            Gun(by, Ladder[by.Score]);
            by.Hud($"{by.Score + 1} / {Ladder.Length}\n{Weapons.Get(Ladder[by.Score]).Name}", 1.6f);
            if (by.Score == Ladder.Length - 1) All($"{by.Name} is on the FRYING PAN!", 2.5f);
        }

        protected override void OnJoin(Actor a) { Gun(a, Ladder[0]); Put(a, SafeSpot(a)); }
        protected override void TimeUp() { var best = First; Finish($"{best.Name} WINS!", a => a == best, 50); }
    }

    /// <summary>Juggernaut: one of you is huge, slow and has a minigun. Whoever brings them down is next.</summary>
    public class JuggernautMode : PartyMode
    {
        protected override int Needs => 2;
        protected override int Fill => 8;
        protected override bool Combat => true;
        protected override float Length => 300f;
        const int Goal = 30, Health = 700;
        Actor _jug;
        float _point;

        protected override void Setup()
        {
            Info.Goal = $"Kill the Juggernaut to become it. First to {Goal}!";
            foreach (var a in Actors) { Gun(a, Fair[Rng.Next(Fair.Length)]); a.Hud("JUGGERNAUT\nBring it down and it's your turn", 4f); }
        }

        protected override void OnStart() => Crown(Actors[Rng.Next(Actors.Count)]);

        void Crown(Actor a)
        {
            if (a == null || a.Gone) return;
            _jug = a;
            Info.Extra = a.Id;
            a.Set(ActorFlags.Seeker, true);
            a.MaxHp = a.Hp = Health;
            Gun(a, WeaponId.Minigun);
            a.Speed(0.82f);
            a.Hud("YOU ARE THE JUGGERNAUT", 2.5f);
            foreach (var o in Actors) if (o != a) o.Hud($"{a.Name} IS THE JUGGERNAUT", 2f);
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 3, P = Num.N(a.Body) });
            Info.Options.Clear();
            Info.Options.Add(Mark("crown", a.Id, a.Body));
            Dirty();
        }

        void Strip(Actor a) { a.Set(ActorFlags.Seeker, false); a.MaxHp = 100; a.Hp = Mathf.Min(a.Hp, 100); a.Speed(1f); }

        protected override bool CanHurt(Actor by, Actor target) => base.CanHurt(by, target) && (by == _jug || target == _jug || by == target);

        protected override void Tick(float dt)
        {
            Falling();
            if (_jug == null || _jug.Gone) { Crown(Actors[Rng.Next(Actors.Count)]); return; }
            _point += dt;
            if (_point > 4f && _jug.Alive) { _point = 0f; Score(_jug, 1); }
            if (!Now(dt)) return;
            foreach (var b in Bots) b.Foe = b.Actor == _jug ? Nearest(b.transform.position, a => a != _jug) : _jug.Alive ? _jug : null;
        }

        void Score(Actor a, int n)
        {
            a.Score += n;
            Dirty();
            if (a.Score >= Goal) Finish($"{a.Name} CAN'T BE STOPPED!", x => x == a, 60);
        }

        protected override void OnKill(Actor by, Actor target)
        {
            bool jug = target == _jug;
            if (jug) Strip(target);
            Return(target, jug ? 4f : 2.5f, () => SafeSpot(target), a => Gun(a, Fair[Rng.Next(Fair.Length)]));
            if (by == null || by == target) { if (jug) { _jug = Nearest(target.Body, a => a != target) ?? target; Crown(_jug); } return; }
            by.Quest(QuestKind.KillInPvP);
            Score(by, jug ? 4 : 2);
            if (jug && Playing) Crown(by);
        }

        protected override void OnJoin(Actor a) { Gun(a, WeaponId.Rifle); Put(a, SafeSpot(a)); }
        protected override void TimeUp() { var best = First; Finish($"{best.Name} WINS!", a => a == best, 50); }
    }

    /// <summary>Capture the Banana: two teams, two golden bananas. Fetch theirs, bring it home, keep yours.</summary>
    public class CaptureMode : PartyMode
    {
        protected override int Needs => 4;
        protected override int Fill => 10;
        protected override bool Combat => true;
        protected override float Length => 420f;
        public const int Goal = 3;
        public static readonly Color[] Coats = { new Color(0.85f, 0.13f, 0.1f), new Color(0.12f, 0.32f, 0.9f) };
        static readonly string[] Names = { "RED", "BLUE" };
        readonly Vector3[] _home = new Vector3[2], _at = new Vector3[2];
        readonly Actor[] _has = new Actor[2];
        readonly float[] _lies = new float[2];
        readonly int[] _won = new int[2];

        protected override void Setup()
        {
            Ends(out _home[0], out _home[1]);
            int i = 0;
            foreach (var a in Shuffled(People).Concat(Bots.Select(b => (Actor)b.Actor))) Join(a, i++ % 2);
            for (int t = 0; t < 2; t++) _at[t] = _home[t];
            foreach (var a in People) a.Hud($"CAPTURE THE BANANA\nYou're {Names[a.Team]}. Take theirs, bring it home!", 5f);
            Show();
        }

        void Join(Actor a, int team)
        {
            a.Team = (byte)team;
            Put(a, Round(_home[team], 3.5f), _home[1 - team]);
            Gun(a, Fair[Rng.Next(Fair.Length)]);
        }

        void Show()
        {
            Info.Goal = $"RED {_won[0]} : {_won[1]} BLUE";
            Info.Options.Clear();
            for (int t = 0; t < 2; t++) { Info.Options.Add(Mark("base" + t, -1, _home[t])); Info.Options.Add(Mark("gold" + t, _has[t] != null ? _has[t].Id : -1, _at[t])); }
            Dirty();
        }

        protected override bool CanHurt(Actor by, Actor target) => base.CanHurt(by, target) && by.Team != target.Team;

        protected override void Tick(float dt)
        {
            Falling();
            for (int t = 0; t < 2; t++)
            {
                var who = _has[t];
                if (who != null)
                {
                    if (!who.Alive) { Drop(t); continue; }
                    _at[t] = who.Feet;
                    if ((who.Body - _home[1 - t]).sqrMagnitude < 7f) { Home(who, t); if (!Playing) return; }
                    continue;
                }
                bool away = (_at[t] - _home[t]).sqrMagnitude > 1f;
                if (away) { _lies[t] += dt; if (_lies[t] > 20f) { Back(t, null); continue; } }
                var near = Nearest(_at[t] + Vector3.up * 0.4f, a => a.Team != t || away);
                if (near == null || (near.Body - _at[t] - Vector3.up * 0.4f).sqrMagnitude > 1.7f) continue;
                if (near.Team == t) { Back(t, near); continue; }
                _has[t] = near;
                near.Speed(0.88f);
                near.Hud("YOU'VE GOT IT! Bring it home!", 2f);
                foreach (var a in Actors) if (a != near) a.Hud(a.Team == t ? $"{near.Name} has your banana!" : $"{near.Name} has their banana!", 1.8f);
                G.Emit(new NetAct { Kind = ActKind.Sound, A = 9, P = Num.N(near.Body) });
                Show();
            }
            if (!Now(dt)) return;
            int n = 0;
            foreach (var b in Bots)
            {
                var me = b.Actor;
                int mine = me.Team, theirs = 1 - mine;
                bool guard = n++ % 4 >= 2;
                b.Goal = _has[theirs] == me ? _home[mine] : _has[mine] != null ? _at[mine] : guard ? _home[mine] + new Vector3(Mathf.Sin(n * 2f), 0, Mathf.Cos(n * 2f)) * 5f : _has[theirs] != null ? _at[theirs] : _at[theirs];
                var foe = Nearest(b.transform.position, a => a.Team != mine);
                // Whoever has it runs; the others shoot when somebody's near.
                b.Foe = _has[theirs] != me && foe != null && ((foe.Body - b.transform.position).sqrMagnitude < 90f || foe == _has[mine]) ? foe : null;
            }
        }

        void Drop(int t)
        {
            var who = _has[t];
            _has[t] = null;
            _lies[t] = 0f;
            if (who != null) who.Speed(1f);
            Vector3 p;
            if (!GameMap.NavPoint(_at[t], 4f, out p)) p = _home[t];
            _at[t] = p;
            Show();
        }

        void Back(int t, Actor by)
        {
            _at[t] = _home[t]; _has[t] = null; _lies[t] = 0f;
            foreach (var a in Actors) if (a.Team == t) a.Hud("Your banana is back", 1.5f);
            Show();
        }

        void Home(Actor who, int t)
        {
            who.Speed(1f);
            who.Score++;
            _won[1 - t]++;
            Back(t, null);
            All($"{Names[1 - t]} GOT ONE!  {_won[0]} : {_won[1]}", 2.5f);
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 13, P = Num.N(who.Body) });
            if (_won[1 - t] >= Goal) Finish($"{Names[1 - t]} WINS {Mathf.Max(_won[0], _won[1])} : {Mathf.Min(_won[0], _won[1])}!", a => a.Team == 1 - t, 60, 20);
        }

        protected override void OnKill(Actor by, Actor target)
        {
            for (int t = 0; t < 2; t++) if (_has[t] == target) Drop(t);
            if (by != null && by != target) by.Quest(QuestKind.KillInPvP);
            Return(target, 4f, () => Round(_home[target.Team], 3.5f), a => Gun(a, Fair[Rng.Next(Fair.Length)]));
        }

        protected override void OnJoin(Actor a) => Join(a, Actors.Count(x => x != a && x.Team == 0) <= Actors.Count(x => x != a && x.Team == 1) ? 0 : 1);
        protected override void OnLeave(Actor a) { for (int t = 0; t < 2; t++) if (_has[t] == a) Drop(t); }
        protected override void TimeUp()
        {
            int w = _won[0] == _won[1] ? -1 : _won[0] > _won[1] ? 0 : 1;
            Finish(w < 0 ? "A DRAW!" : $"{Names[w]} WINS!", a => a.Team == w, 50, 20);
        }
    }

    /// <summary>Hot Potato: it's going to blow. Touch somebody and it's theirs.</summary>
    public class PotatoMode : PartyMode
    {
        protected override int Needs => 3;
        protected override int Fill => 8;
        protected override float Length => 400f;
        protected override bool JoinMidRound => false;
        Actor _has, _from;
        float _fuse, _safe, _pause;

        protected override void Setup()
        {
            Info.Goal = "Don't be holding it when it blows";
            foreach (var a in People) { a.Give(WeaponId.None); a.Hud("HOT POTATO\nTouch somebody to get rid of it!", 4f); }
        }

        protected override void OnStart() => Fresh();

        void Fresh()
        {
            var left = Actors.Where(a => a.Alive).ToList();
            if (left.Count < 2) return;
            _fuse = Mathf.Lerp(13f, 24f, (float)Rng.NextDouble());
            _from = null;
            Pass(left[Rng.Next(left.Count)]);
        }

        void Pass(Actor to)
        {
            if (_has != null) _has.Speed(1f);
            _from = _has;
            _has = to;
            _safe = 0.7f;
            to.Speed(1.16f);
            to.Hud("YOU'VE GOT THE POTATO!", 1.4f);
            if (_from != null) G.Emit(new NetAct { Kind = ActKind.Sound, A = 1, P = Num.N(to.Body) });
            Show();
        }

        void Show()
        {
            Info.Options.Clear();
            if (_has != null) Info.Options.Add(Mark("potato", _has.Id, _has.Body));
            Info.Hazard = _fuse;
            Dirty();
        }

        protected override void Tick(float dt)
        {
            Falling();
            if (_pause > 0f) { _pause -= dt; if (_pause <= 0f) Fresh(); return; }
            if (_has == null || !_has.Alive) { _has = null; Fresh(); return; }
            _fuse -= dt;
            _safe -= dt;
            Info.Hazard = _fuse;
            if (_fuse <= 0f)
            {
                var gone = _has;
                _has = null;
                _pause = 2.5f;
                Info.Options.Clear();
                G.Emit(new NetAct { Kind = ActKind.Explosion, P = Num.N(gone.Body), F = 3f });
                All($"{gone.Name} got mashed!", 2f);
                Kill(_from, gone);
                return;
            }
            var next = _safe > 0f ? null : Nearest(_has.Body, a => a != _has && (a != _from || _safe < -1.2f) && Touches(_has, a));
            if (next != null) Pass(next);
            if (!Now(dt, 0.25f)) return;
            foreach (var b in Bots)
            {
                bool mine = b.Actor == _has;
                b.Prey = mine && _safe <= 0.3f ? Nearest(b.transform.position, a => a != _has && a != _from) ?? _from : null;
                b.Threat = !mine && _has != null ? _has.Body : (Vector3?)null;
            }
        }

        protected override void OnKill(Actor by, Actor target)
        {
            int left = AliveCount;
            foreach (var a in Actors) if (a.Alive) a.Score++;
            if (left == 1) { var w = Actors.First(a => a.Alive); Finish($"{w.Name} KEPT COOL!", a => a == w, 60, 15); }
        }
        protected override void OnLeave(Actor a) { if (_has == a) _has = null; if (Playing && AliveCount == 1) { var w = Actors.First(x => x.Alive); Finish($"{w.Name} KEPT COOL!", x => x == w, 40, 15); } }
        protected override void TimeUp() => Finish("ENOUGH POTATOES!", a => a.Alive, 40, 15);
    }

    /// <summary>Heist: crack the vault, carry the money to the van. The guards don't like it.</summary>
    public class HeistMode : PartyMode
    {
        protected override int Fill => 4 + Guards;
        protected override bool Combat => true;
        protected override float Length => 420f;
        const int Guards = 6, Bags = 8;
        const float Crack = 25f;
        Vector3 _van, _vault;
        float _drill;
        int _lying, _home;
        readonly Dictionary<Actor, bool> _carry = new Dictionary<Actor, bool>();

        protected override void Setup()
        {
            Ends(out _van, out _vault);
            Info.Goal = "Stand at the vault to crack it";
            // People rob, bots do both.
            int robbers = People.Count();
            foreach (var a in Actors)
            {
                bool guard = a.IsBot && robbers >= Mathf.Max(4, People.Count());
                if (a.IsBot && !guard) robbers++;
                Join(a, guard ? 1 : 0);
            }
            foreach (var a in People) a.Hud($"HEIST\nCrack the vault, then {Bags} bags into the van", 5f);
            Show();
        }

        void Join(Actor a, int team)
        {
            a.Team = (byte)team;
            Put(a, Round(team == 0 ? _van : _vault, team == 0 ? 3.5f : 7f), team == 0 ? _vault : _van);
            Gun(a, team == 1 ? (Rng.Next(3) == 0 ? WeaponId.Shotgun : WeaponId.Pistol) : Fair[Rng.Next(Fair.Length)]);
        }

        void Show()
        {
            Info.Options.Clear();
            Info.Options.Add(Mark("van", -1, _van));
            Info.Options.Add(Mark(_drill < Crack ? "vault" : "open", -1, _vault));
            for (int i = 0; i < _lying; i++) Info.Options.Add(Mark("bag", -1, _vault + Quaternion.Euler(0, i * 45f, 0) * new Vector3(0, 0, 1.1f)));
            foreach (var c in _carry) if (c.Value) Info.Options.Add(Mark("bag", c.Key.Id, c.Key.Body));
            Info.Goal = _drill < Crack ? $"Stand at the vault: {Mathf.FloorToInt(_drill / Crack * 100f)}%" : $"Money in the van: {_home} / {Bags}";
            Dirty();
        }

        bool Has(Actor a) { bool b; return _carry.TryGetValue(a, out b) && b; }
        protected override bool CanHurt(Actor by, Actor target) => base.CanHurt(by, target) && by.Team != target.Team;

        protected override void Tick(float dt)
        {
            Falling();
            if (_drill < Crack)
            {
                int n = Actors.Count(a => a.Alive && a.Team == 0 && (a.Body - _vault).sqrMagnitude < 9f);
                if (n > 0) _drill += dt * (0.6f + 0.4f * Mathf.Min(4, n));
                if (_drill >= Crack)
                {
                    _lying = Bags;
                    All("IT'S OPEN! Grab the money!", 2.5f);
                    G.Emit(new NetAct { Kind = ActKind.Explosion, P = Num.N(_vault + Vector3.up), F = 2f });
                    Show();
                }
            }
            foreach (var a in Actors)
            {
                if (!a.Alive || a.Team != 0) continue;
                if (_lying > 0 && !Has(a) && (a.Body - _vault).sqrMagnitude < 4f)
                {
                    _lying--;
                    _carry[a] = true;
                    a.Speed(0.85f);
                    a.Hud("Money! To the van!", 1.6f);
                    G.Emit(new NetAct { Kind = ActKind.Sound, A = 9, P = Num.N(a.Body) });
                    Show();
                }
                else if (Has(a) && (a.Body - _van).sqrMagnitude < 9f)
                {
                    _carry[a] = false;
                    _home++;
                    a.Score++;
                    a.Speed(1f);
                    a.Hud($"{_home} / {Bags}", 1.4f);
                    Show();
                    if (_home >= Bags) { Finish("THE MONEY'S GONE!", x => x.Team == 0, 70, 20); return; }
                }
            }
            if (!Now(dt)) return;
            Show();
            foreach (var b in Bots)
            {
                var me = b.Actor;
                if (me.Team == 0) { b.Goal = Has(me) || _drill >= Crack && _lying == 0 ? _van : _vault; var g = Nearest(b.transform.position, a => a.Team == 1); b.Foe = g != null && !Has(me) && (g.Body - b.transform.position).sqrMagnitude < 80f ? g : null; }
                else
                {
                    var thief = Nearest(b.transform.position, a => a.Team == 0 && Has(a)) ?? Nearest(b.transform.position, a => a.Team == 0);
                    b.Goal = _vault;
                    b.Foe = thief != null && ((thief.Body - b.transform.position).sqrMagnitude < 200f || Has(thief)) ? thief : null;
                }
            }
        }

        protected override void OnKill(Actor by, Actor target)
        {
            if (Has(target)) { _carry[target] = false; _lying++; target.Speed(1f); Show(); }
            if (by != null && by != target) by.Quest(QuestKind.KillInPvP);
            int team = target.Team;
            Return(target, team == 0 ? 5f : 9f, () => Round(team == 0 ? _van : _vault, 4f), a => Gun(a, team == 1 ? WeaponId.Pistol : Fair[Rng.Next(Fair.Length)]));
        }

        protected override void OnJoin(Actor a) => Join(a, 0);
        protected override void OnLeave(Actor a) { if (Has(a)) { _lying++; _carry.Remove(a); } }
        protected override void TimeUp() => Finish(_home >= Bags / 2 ? $"TIME'S UP, but {_home} bags is not bad" : "THE GUARDS WIN!", a => a.Team == (_home >= Bags / 2 ? 0 : 1), 40, 15);
    }

    /// <summary>Sumo: one ring, no guns. Push them all off.</summary>
    public class SumoMode : PartyMode
    {
        protected override int Needs => 2;
        protected override int Fill => 6;
        protected override float Length => 300f;
        const int Goal = 3;
        float _hold;
        bool _on;

        protected override void Setup()
        {
            Info.Goal = $"Push them off. First to {Goal} rounds!";
            foreach (var a in Actors) { a.Give(WeaponId.None); a.Freeze(true); }
            foreach (var a in People) a.Hud("SUMO\nPunch them out of the ring!", 4f);
            Line();
        }

        void Line()
        {
            int i = 0;
            foreach (var a in Shuffled(Actors))
            {
                if (!a.Alive) a.Revive();
                a.LastHitBy = null;
                a.Freeze(true);
                Vector3 p = Quaternion.Euler(0, i++ * 360f / Actors.Count, 0) * new Vector3(0, 0, SumoMap.Radius * 0.62f);
                Put(a, SumoMap.Centre0 + p, SumoMap.Centre0);
                if (a.IsBot) { ((BotActor)a).Bot.Foe = null; }
            }
            _hold = 3f;
            _on = false;
            Dirty();
        }

        protected override void Tick(float dt)
        {
            if (!_on)
            {
                _hold -= dt;
                if (_hold > 0f || AliveCount < 2) return;
                _on = true;
                foreach (var a in Actors) { a.Freeze(false); a.Hud("PUSH!", 1f); }
                G.Emit(new NetAct { Kind = ActKind.Sound, A = 9, P = Num.N(SumoMap.Centre0) });
            }
            foreach (var a in Actors.ToList())
            {
                a.Timer -= dt;
                if (!a.Alive) continue;
                // A bot that's shoved over the edge has to be helped down: it would stop there by itself.
                Vector3 off = a.Body - SumoMap.Centre0;
                float out1 = new Vector2(off.x, off.z).magnitude;
                if (a.IsBot && a.Timer > 0f && out1 > SumoMap.Radius - 0.85f && !((BotActor)a).Bot.Limp) ((BotActor)a).Bot.Fall(SumoMap.Centre0 + new Vector3(off.x, 0, off.z) * 0.4f);
                if (off.y < -0.9f || out1 > SumoMap.Radius + 1.4f) { Kill(a.LastHitBy, a); if (!_on || !Playing) return; }
            }
            if (!Now(dt, 0.5f)) return;
            foreach (var b in Bots) b.Foe = Nearest(b.transform.position, a => a != b.Actor && (!a.IsBot || Bots.Count(o => o.Foe == a) < 3));
        }

        protected override bool CanShove(Actor by, Actor target) => _on;
        protected override void OnPunch(Actor by, Actor target)
        {
            target.LastHitBy = by;
            target.Timer = 0.55f;
            // More than a shove here.
            Vector3 way = target.Body - by.Body;
            way.y = 0;
            target.Push(way.normalized * (target.IsBot ? 9f : 5.5f) + Vector3.up * 2.2f);
        }

        protected override void OnKill(Actor by, Actor target)
        {
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 1, P = Num.N(target.Body) });
            if (by != null && by != target) by.Hud($"{target.Name} is out!", 1.2f);
            if (!_on || AliveCount > 1) return;
            _on = false;
            var w = Actors.FirstOrDefault(a => a.Alive);
            if (w == null) { StartCoroutine(Later(2f, Line)); return; }
            w.Score++;
            All($"{w.Name} WINS THE ROUND", 2f);
            if (w.Score >= Goal) { Finish($"{w.Name} IS THE GRAND CHAMPION!", a => a == w, 60); return; }
            StartCoroutine(Later(2.6f, () => { if (Playing) Line(); }));
        }

        protected override void OnJoin(Actor a) { a.Give(WeaponId.None); a.Die(); }
        protected override void OnLeave(Actor a) { if (_on && AliveCount < 2) { _on = false; StartCoroutine(Later(1f, () => { if (Playing) Line(); })); } }
        protected override void TimeUp() { var best = First; Finish($"{best.Name} WINS!", a => a == best, 50); }
    }

    /// <summary>Parkour: from cloud to cloud with your hands. The gates are where you come back when you fall.</summary>
    public class ParkourMode : PartyMode
    {
        protected override int Fill => 6;
        protected override float Length => 420f;
        sealed class Runner { public Actor Who; public int Gate, Step; public float Rest, Done = -1f, Skill; }
        readonly List<Runner> _all = new List<Runner>();
        float _began;
        int _finished;

        protected override void Setup()
        {
            Info.Goal = "Climb to the end. Gates save where you are.";
            foreach (var a in Actors) Line(a);
            foreach (var a in People) a.Hud("PARKOUR RACE\nFrom block to block, up to the golden banana!", 5f);
        }

        void Line(Actor a)
        {
            _all.Add(new Runner { Who = a, Skill = 0.8f + (float)Rng.NextDouble() * 0.5f, Rest = (float)Rng.NextDouble() });
            a.Give(WeaponId.None);
            Put(a, Map.RunnerSpawns[(_all.Count - 1) % Map.RunnerSpawns.Count], SkyCourseMap.Steps[1]);
            if (!Playing) a.Freeze(true);
        }

        protected override void OnStart() { _began = Time.time; foreach (var a in Actors) { a.Freeze(false); a.Hud("GO!", 1f); } }

        protected override void Tick(float dt)
        {
            var steps = SkyCourseMap.Steps;
            var gates = SkyCourseMap.Gates;
            foreach (var r in _all.ToList())
            {
                var a = r.Who;
                if (a.Gone || !a.Alive) continue;
                if (a.IsBot && r.Done < 0f)
                {
                    // Bots hop from one to the next, some quicker than others, and now and then one misses.
                    var bot = ((BotActor)a).Bot;
                    r.Rest -= dt;
                    if (!bot.Hopping && r.Rest <= 0f && r.Step + 1 < steps.Count)
                    {
                        r.Step++;
                        bool miss = Rng.NextDouble() < 0.025 && r.Step > 3;
                        float t = 0.75f / r.Skill;
                        bot.HopTo(steps[r.Step] + (miss ? new Vector3(1.9f, -14f, 0) : new Vector3((r.Skill - 1f) * 0.8f, 0, 0)), miss ? 1.6f : t);
                        r.Rest = (miss ? 1.7f : t) + 0.35f + (float)Rng.NextDouble() * 0.8f / r.Skill;
                        if (miss) { r.Step = gates[r.Gate]; var rr = r; StartCoroutine(Later(1.65f, () => { if (!rr.Who.Gone) ((BotActor)rr.Who).Bot.HopTo(steps[rr.Step], 0.3f); })); }
                    }
                }
                else if (a.Body.y < steps[gates[r.Gate]].y - 11f || a.Body.y < Map.Drop) { Put(a, steps[gates[r.Gate]], steps[Mathf.Min(steps.Count - 1, gates[r.Gate] + 1)]); a.Hud("Whoops", 1f); }
                if (r.Done >= 0f || r.Gate + 1 >= gates.Count) continue;
                Vector3 g = steps[gates[r.Gate + 1]], d = a.Body - g;
                if (d.x * d.x + d.z * d.z > 6.5f || d.y < -0.6f || d.y > 4f) continue;
                r.Gate++;
                a.Score = r.Gate;
                Dirty();
                if (r.Gate + 1 < gates.Count) { a.Hud($"GATE {r.Gate} / {gates.Count - 1}", 1.2f); G.Emit(new NetAct { Kind = ActKind.Sound, A = 9, P = Num.N(a.Body) }); continue; }
                r.Done = Time.time - _began;
                _finished++;
                a.Score = gates.Count + 10 - _finished;
                All($"{a.Name} is {RaceMode.Nth(_finished)}!", 2f);
                if (_finished == 1) Info.Time = Mathf.Min(Info.Time, 60f);
                if (_all.All(x => x.Who.IsBot || x.Who.Gone || x.Done >= 0f)) { var w = First; Finish($"{w.Name} WAS THE FASTEST!", x => x == w, 60, 25); return; }
            }
        }

        protected override void OnJoin(Actor a) { Line(a); a.Freeze(false); }
        protected override void OnLeave(Actor a) => _all.RemoveAll(r => r.Who == a);
        protected override void TimeUp() { var w = First; Finish($"{w.Name} GOT THE FURTHEST!", x => x == w, 50, 20); }
    }

    /// <summary>Boss Fight: one of the monsters, but three times the size of it, and everybody against it.</summary>
    public class BossMode : PartyMode
    {
        protected override int Fill => 6;
        protected override bool Combat => true;
        protected override float Length => 420f;
        static readonly MonsterKind[] Kinds = { MonsterKind.Brute, MonsterKind.Gnash, MonsterKind.Hollow, MonsterKind.Crawler, MonsterKind.BunBun };
        static readonly WeaponId[] Guns = { WeaponId.Rifle, WeaponId.Minigun, WeaponId.Shotgun, WeaponId.Launcher, WeaponId.Sniper, WeaponId.Revolver, WeaponId.Smg, WeaponId.Crossbow };
        MonsterBot _boss;
        int _left, _full, _lives;
        float _slam = 9f, _minions = 22f;

        protected override void Setup()
        {
            _lives = 4 + 3 * People.Count();
            Info.Goal = "Everybody against one";
            foreach (var a in Actors) { Gun(a, Guns[Rng.Next(Guns.Length)]); a.Hud("BOSS FIGHT\nIt's big. Keep moving, keep shooting!", 5f); }
        }

        protected override void OnStart()
        {
            var at = Map.MonsterSpawns.Count > 0 ? Map.MonsterSpawns[0] : Map.HillSpots[0];
            _full = _left = 4;
            Rise(Kinds[Rng.Next(Kinds.Length)], at);
            All($"{Monsters.Count} MONSTER. {_lives} LIVES.", 2.5f);
        }

        /// <summary>Its health is four bodies long: every time one is used up it gets angrier.</summary>
        void Rise(MonsterKind kind, Vector3 at)
        {
            _boss = SpawnMonster(kind, at, Caught);
            _boss.Pace = 0.75f + 0.12f * (_full - _left);
            _boss.gameObject.AddComponent<Giant>();
            _boss.OnDeath = (m, by) =>
            {
                Vector3 p = m.transform.position;
                if (by != null) by.Score += 5;
                _left--;
                Info.Hazard = _left / (float)_full;
                Boom(null, p + Vector3.up, 0, 4f);
                if (_left <= 0) { Finish("THE BOSS IS DOWN!", a => true, 80, 80); return; }
                All(_left == 1 ? "IT'S FURIOUS!" : $"IT GETS BACK UP!  {_left} LEFT", 2f);
                StartCoroutine(Later(2.4f, () => { if (Playing) Rise(kind, p); }));
            };
            Info.Options.Clear();
            Info.Options.Add(Mark("boss", _boss.Thing.Id, at));
            Info.Hazard = _left / (float)_full;
            Dirty();
        }

        void Caught(MonsterBot m, Actor a)
        {
            if (!a.Alive || Mods.Invincible && a is LocalActor) return;
            Hurt(null, a, m == _boss ? 45 : 25);
            a.Push((a.Body - m.transform.position).normalized * 8f + Vector3.up * 5f);
            m.Rest(m == _boss ? 0.9f : 1.6f);
        }

        protected override void Tick(float dt)
        {
            Falling();
            if (_boss != null && !_boss.Dead)
            {
                _slam -= dt;
                if (_slam <= 0f)
                {
                    // It jumps on the spot and everybody near it flies.
                    _slam = Random.Range(7f, 11f) - (_full - _left);
                    Vector3 p = _boss.transform.position;
                    G.Emit(new NetAct { Kind = ActKind.Explosion, P = Num.N(p), F = 6f });
                    foreach (var a in Actors.ToList())
                    {
                        float d = (a.Body - p).magnitude;
                        if (!a.Alive || d > 9f) continue;
                        a.Push((a.Body - p).normalized * 9f + Vector3.up * 6f);
                        Hurt(null, a, Mathf.RoundToInt(30f * (1f - d / 12f)));
                    }
                }
                _minions -= dt;
                if (_minions <= 0f && Monsters.Count < 4 && _left < _full) { _minions = 20f; SpawnMonster(MonsterKind.Crawler, _boss.transform.position + _boss.transform.right * 2.5f, Caught); }
            }
            if (!Now(dt)) return;
            foreach (var b in Bots)
            {
                MonsterBot near = null;
                foreach (var m in Monsters) if (m != null && !m.Dead && (near == null || (m.transform.position - b.transform.position).sqrMagnitude < (near.transform.position - b.transform.position).sqrMagnitude)) near = m;
                if (near == null) { b.Threat = null; continue; }
                float d = (near.transform.position - b.transform.position).magnitude;
                b.Threat = d < 7f ? near.transform.position : (Vector3?)null;
                b.Goal = d > 15f ? near.transform.position : (Vector3?)null;
                b.Watch = near.transform.position;
                if (d < 24f && Random.value < 0.5f) b.Shoot(near);
            }
        }

        protected override bool CanHurt(Actor by, Actor target) => by == null && Playing;

        protected override void OnKill(Actor by, Actor target)
        {
            _lives--;
            if (_lives <= 0 && AliveCount == 0) { Finish("THE BOSS WINS!", a => false, 20, 15); return; }
            if (_lives < 0) { if (AliveCount == 0) Finish("THE BOSS WINS!", a => false, 20, 15); return; }
            All($"{target.Name} is down. {_lives} lives left", 1.6f);
            Return(target, 4f, () => SafeSpot(target), a => Gun(a, Guns[Rng.Next(Guns.Length)]));
        }

        protected override void OnJoin(Actor a) { Gun(a, WeaponId.Rifle); Put(a, SafeSpot(a)); }
        protected override void TimeUp() => Finish("THE BOSS WALKED AWAY", a => false, 20, 20);
    }

    /// <summary>Last Monkey Standing: one life, guns lie about, and the circle gets smaller.</summary>
    public class LastMode : PartyMode
    {
        protected override int Needs => 4;
        protected override int Fill => 14;
        protected override bool Combat => true;
        protected override bool Finishes => true;
        protected override float Length => 300f;
        protected override bool JoinMidRound => false;
        sealed class Lying { public WeaponId Gun; public Vector3 At; }
        readonly List<Lying> _guns = new List<Lying>();
        Vector3 _mid;
        float _wide, _sting;
        static readonly WeaponId[] Loot = { WeaponId.Pistol, WeaponId.Pistol, WeaponId.Revolver, WeaponId.Shotgun, WeaponId.Smg, WeaponId.Rifle, WeaponId.Sniper, WeaponId.Launcher, WeaponId.Crossbow, WeaponId.Katana, WeaponId.Minigun, WeaponId.Railgun, WeaponId.FryingPan, WeaponId.Flamer, WeaponId.BlackHole };

        protected override void Setup()
        {
            Info.Goal = "One life. Find a gun, stay in the circle.";
            foreach (var a in Actors) { a.Give(WeaponId.None, true); a.Freeze(true); a.Hud("LAST MONKEY STANDING\nOne life. Find a gun!", 5f); }
            Vector3 lo = Map.RunnerSpawns[0], hi = lo;
            foreach (var s in Map.RunnerSpawns.Concat(Map.HillSpots)) { lo = Vector3.Min(lo, s); hi = Vector3.Max(hi, s); }
            foreach (var s in Map.ItemSpots.Concat(Map.HillSpots)) Lay(s);
            for (int i = 0; i < 80 && _guns.Count < 24; i++)
            {
                Vector3 p;
                if (GameMap.NavPoint(new Vector3(Mathf.Lerp(lo.x, hi.x, (float)Rng.NextDouble()), Mathf.Lerp(lo.y, hi.y, (float)Rng.NextDouble()), Mathf.Lerp(lo.z, hi.z, (float)Rng.NextDouble())), 3f, out p) && Walkable.Joined(Map.Spawn.position, p)) Lay(p);
            }
            _mid = Map.HillSpots.Count > 0 ? Map.HillSpots[Rng.Next(Map.HillSpots.Count)] : Map.RunnerSpawns[Rng.Next(Map.RunnerSpawns.Count)];
            _wide = 12f;
            foreach (var s in Map.RunnerSpawns) _wide = Mathf.Max(_wide, Vector2.Distance(new Vector2(s.x, s.z), new Vector2(_mid.x, _mid.z)) + 6f);
            Info.Spot = Num.N(_mid);
            Info.Hazard = _wide;
            Info.Extra = Mathf.RoundToInt(_wide);
            Show();
        }

        void Lay(Vector3 at)
        {
            foreach (var g in _guns) if ((g.At - at).sqrMagnitude < 6f) return;
            _guns.Add(new Lying { Gun = Loot[Rng.Next(Loot.Length)], At = at });
        }

        void Show()
        {
            Info.Options.Clear();
            foreach (var g in _guns) Info.Options.Add(Mark("gun" + (int)g.Gun, -1, g.At));
            Dirty();
        }

        protected override void OnStart() { foreach (var a in Actors) { a.Freeze(false); a.Hud("GO!", 1f); } }

        protected override void Tick(float dt)
        {
            Falling();
            // It starts to close after 25 seconds, and takes three minutes.
            Info.Hazard = Mathf.Lerp(Info.Extra, 2.5f, Mathf.Clamp01((Length - 25f - Info.Time) / 180f));
            _sting -= dt;
            if (_sting <= 0f)
            {
                _sting = 1f;
                foreach (var a in Actors.ToList())
                {
                    Vector3 d = a.Body - _mid;
                    if (!a.Alive || a.InFilm || d.x * d.x + d.z * d.z < Info.Hazard * Info.Hazard) continue;
                    Hurt(null, a, 7);
                    a.Hud("GET BACK IN THE CIRCLE!", 0.9f);
                    if (!Playing) return;
                }
            }
            bool taken = false;
            foreach (var a in Actors)
            {
                if (!a.Alive) continue;
                for (int i = _guns.Count - 1; i >= 0; i--)
                {
                    var g = _guns[i];
                    if ((a.Body - g.At - Vector3.up * 0.4f).sqrMagnitude > 1.2f || a.IsBot && a.Weapon != WeaponId.None) continue;
                    _guns.RemoveAt(i);
                    if (a.Weapon == WeaponId.None) a.Give(g.Gun, true); else a.Also(g.Gun);
                    a.Hud(Weapons.Get(g.Gun).Name, 1.2f);
                    taken = true;
                    break;
                }
            }
            if (taken) Show();
            if (!Now(dt)) return;
            foreach (var b in Bots)
            {
                Vector3 p = b.transform.position, d = p - _mid;
                bool outside = d.x * d.x + d.z * d.z > (Info.Hazard - 2f) * (Info.Hazard - 2f);
                var foe = Nearest(p, a => a != b.Actor);
                Lying want = null;
                if (b.Actor.Weapon == WeaponId.None) foreach (var g in _guns) if (want == null || (g.At - p).sqrMagnitude < (want.At - p).sqrMagnitude) want = g;
                b.Goal = outside ? _mid : want != null ? want.At : foe != null && Info.Time < Length - 60f ? foe.Feet : (Vector3?)null;
                b.Foe = !outside && foe != null && (foe.Body - p).sqrMagnitude < (b.Actor.Weapon == WeaponId.None ? 4f : 260f) ? foe : null;
            }
        }

        protected override void OnKill(Actor by, Actor target)
        {
            int left = AliveCount;
            if (by != null && by != target) { by.Score++; by.Quest(QuestKind.KillInPvP); by.Hud($"{target.Name} is out", 1.2f); }
            target.Hud($"You came {RaceMode.Nth(left + 1)}", 3f);
            if (target.Weapon != WeaponId.None) { Vector3 p; if (GameMap.NavPoint(target.Feet, 2f, out p)) { _guns.Add(new Lying { Gun = target.Weapon, At = p }); Show(); } }
            Done(left);
        }

        void Done(int left)
        {
            if (!Playing || left > 1) { Info.Goal = $"Monkeys left: {left}"; return; }
            var w = Actors.FirstOrDefault(a => a.Alive);
            Finish(w != null ? $"{w.Name} IS THE LAST MONKEY STANDING!" : "NOBODY'S LEFT!", a => a == w, 80, 15);
        }
        protected override void OnLeave(Actor a) => Done(AliveCount);
        protected override void TimeUp() { var best = Actors.Where(a => a.Alive).OrderByDescending(a => a.Hp).FirstOrDefault(); Finish($"{(best != null ? best.Name : "Nobody")} WINS!", a => a == best, 60, 15); }
    }

    /// <summary>Demolition Derby: a bowl full of cars, and the last one that still drives wins.</summary>
    public class DerbyMode : PartyMode
    {
        protected override int Needs => 2;
        protected override int Fill => 8;
        protected override float CountdownTime => 7f;
        protected override float Length => 240f;
        protected override bool JoinMidRound => false;
        sealed class Driver { public Actor Who; public Car Car; public Vector3 Was; public float Hurt, Back, Aim, Flip; public Driver Foe; }
        readonly List<Driver> _all = new List<Driver>();
        static readonly SpawnItem[] Cars = { SpawnItem.Car, SpawnItem.Jeep, SpawnItem.Car, SpawnItem.Supercar };

        protected override void Setup()
        {
            Info.Goal = "Ram them. The last one driving wins!";
            int i = 0;
            foreach (var a in Actors)
            {
                a.MaxHp = a.Hp = 200;
                Vector3 p = Quaternion.Euler(0, i * 360f / Actors.Count, 0) * new Vector3(0, 0.25f, DerbyMap.Radius * 0.7f);
                float yaw = Quaternion.LookRotation(new Vector3(-p.x, 0, -p.z)).eulerAngles.y;
                var item = Cars[i++ % Cars.Length];
                var go = Props.Build(item, p, yaw);
                go.transform.SetParent(GameMap.Loose, true);
                NetThing.Host(go, NetThing.Prop, (byte)item).Body = go.GetComponent<Rigidbody>();
                var d = new Driver { Who = a, Car = go.GetComponent<Car>() };
                d.Car.Held = true;
                _all.Add(d);
                Put(a, p + Quaternion.Euler(0, yaw, 0) * Vector3.left * 2.2f);
                StartCoroutine(Later(0.6f, () => In(d)));
                a.Hud("DEMOLITION DERBY\nRight trigger: go. Hit them with your bumper!", 5f);
            }
        }

        void In(Driver d) { if (!d.Who.Gone && d.Who.Alive && d.Car != null && !d.Car.Carries(d.Who)) d.Car.Sit(d.Who, true, d.Car.transform.position); }

        protected override void Think()
        {
            if (Info.Phase != RoundPhase.Countdown && !Playing) return;
            foreach (var d in _all)
            {
                if (d.Who.Gone || d.Car == null || !d.Who.Alive) continue;
                d.Aim += Time.deltaTime;
                if (d.Aim > 1.5f) { d.Aim = 0f; In(d); }
            }
        }

        protected override void OnStart() { foreach (var d in _all) { if (d.Car != null) d.Car.Held = false; d.Who.Hud("SMASH!", 1.2f); } }

        protected override bool CanHurt(Actor by, Actor target) => Playing && by != target;

        protected override void Tick(float dt)
        {
            foreach (var d in _all.ToList())
            {
                if (d.Car == null || !d.Who.Alive || d.Who.Gone) continue;
                var body = d.Car.GetComponent<Rigidbody>();
                Vector3 v = body.linearVelocity, jolt = v - d.Was;
                d.Was = v;
                d.Hurt -= dt;
                jolt.y = 0;
                if (d.Hurt <= 0f && jolt.magnitude > 3.2f)
                {
                    var other = _all.Where(o => o != d && o.Car != null && (o.Car.transform.position - d.Car.transform.position).sqrMagnitude < 34f).OrderBy(o => (o.Car.transform.position - d.Car.transform.position).sqrMagnitude).FirstOrDefault();
                    if (other != null)
                    {
                        d.Hurt = 0.45f;
                        // Your bumper is the hard end; your side isn't.
                        Vector3 to = (other.Car.transform.position - d.Car.transform.position).normalized;
                        float nose = Vector3.Dot(d.Car.transform.forward, to), soft = nose > 0.75f ? 0.35f : 1f;
                        int pain = Mathf.RoundToInt((jolt.magnitude - 2f) * 6f * soft);
                        G.Emit(new NetAct { Kind = ActKind.Sound, A = 1, P = Num.N(d.Car.transform.position) });
                        if (pain > 0) Dent(d, other, pain);
                        if (!Playing) return;
                    }
                }
                // On its roof: a push back onto its wheels, but it costs you.
                if (d.Car.transform.up.y < 0.25f && d.Car.Thing.Speed < 2f) { d.Flip += dt; if (d.Flip > 2.5f) { d.Flip = 0f; d.Car.Place(d.Car.transform.position + Vector3.up * 0.8f, d.Car.Yaw); Dent(d, null, 20); if (!Playing) return; } } else d.Flip = 0f;
                if (d.Who.IsBot) Drive(d, dt);
            }
        }

        void Dent(Driver d, Driver by, int pain)
        {
            d.Who.Hp -= pain;
            if (by != null) d.Who.LastHitBy = by.Who;
            d.Who.Ouch();
            Dirty();
            if (d.Who.Hp > 0) return;
            Vector3 at = d.Car.transform.position;
            if (by != null) { by.Who.Score++; by.Who.Hud($"You wrecked {d.Who.Name}!", 1.6f); by.Who.Quest(QuestKind.KillInPvP); }
            var car = d.Car;
            d.Car = null;
            Boom(null, at + Vector3.up * 0.5f, 0, 5f);
            Kill(by != null ? by.Who : null, d.Who);
            if (car != null) Destroy(car.gameObject);
        }

        void Drive(Driver d, float dt)
        {
            d.Back -= dt;
            if (d.Foe == null || d.Foe.Car == null || !d.Foe.Who.Alive || Random.value < dt * 0.12f)
                d.Foe = _all.Where(o => o != d && o.Car != null && o.Who.Alive).OrderBy(o => (o.Car.transform.position - d.Car.transform.position).magnitude + Random.value * 14f).FirstOrDefault();
            if (d.Foe == null || !d.Car.Carries(d.Who)) return;
            Vector3 to = Quaternion.Euler(0, -d.Car.Yaw, 0) * (d.Foe.Car.transform.position - d.Car.transform.position);
            float turn = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, near = new Vector2(to.x, to.z).magnitude;
            // Too close to turn, or stuck against something: back off for a run-up.
            if (d.Back <= 0f && (near < 5f && Mathf.Abs(turn) > 40f || d.Car.Thing.Speed < 0.7f)) d.Back = Random.Range(0.9f, 1.8f);
            if (d.Back > 0f) d.Car.Control(d.Who, Mathf.Clamp(-turn / 30f, -1f, 1f), 0f, 1f, 0f, 0);
            else d.Car.Control(d.Who, Mathf.Clamp(turn / 22f, -1f, 1f), Mathf.Abs(turn) > 80f ? 0.55f : 1f, 0f, 0f, 0);
        }

        protected override void OnKill(Actor by, Actor target) => Done();
        void Done()
        {
            var left = Actors.Where(a => a.Alive).ToList();
            if (Playing && left.Count <= 1) Finish(left.Count == 1 ? $"{left[0].Name} IS STILL DRIVING!" : "EVERYBODY'S SCRAP!", a => left.Contains(a), 70, 20);
        }
        protected override void OnLeave(Actor a) { foreach (var d in _all) if (d.Who == a && d.Car != null) Destroy(d.Car.gameObject); _all.RemoveAll(d => d.Who == a); Done(); }
        protected override void TimeUp() { var best = Actors.Where(a => a.Alive).OrderByDescending(a => a.Hp).FirstOrDefault(); Finish($"{(best != null ? best.Name : "Nobody")} WINS!", a => a == best, 60, 20); }
    }

    /// <summary>The boss is this much bigger than the monster it's made of. Everybody puts it on what they see.</summary>
    public class Giant : MonoBehaviour
    {
        public const float Size = 2.1f;
        void Start() { transform.localScale = Vector3.one * Size; }
    }
}
