using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>PvP: guns, one ability each, finishers. First to ten, or the most when time runs out.</summary>
    public class PvPMode : ModeController
    {
        protected override int Needs => 2;
        public const int Goal = 10;
        protected override float Length => 300f;
        protected override bool Combat => true;
        static readonly WeaponId[] Guns = { WeaponId.Pistol, WeaponId.Revolver, WeaponId.Shotgun, WeaponId.Sniper, WeaponId.Minigun, WeaponId.Launcher };
        float _think;

        protected override void Setup()
        {
            Info.Goal = $"First to {Goal}. You get two new guns every life.";
            foreach (var a in Actors) { Arm(a); a.Hud("PVP\nA / Q: your ability. Get a kill with it for a finisher!", 5f); }
        }

        /// <summary>Two different guns: one in your hand, one on your hip.</summary>
        void Arm(Actor a)
        {
            int first = Rng.Next(Guns.Length);
            a.Give(WeaponId.None, true);
            a.Give(Guns[first], true);
            a.Also(Guns[(first + 1 + Rng.Next(Guns.Length - 1)) % Guns.Length]);
        }

        protected override void Tick(float dt)
        {
            _think -= dt;
            if (_think > 0f) return;
            _think = 0.5f;
            foreach (var b in Bots) b.Foe = Nearest(b.transform.position, a => a != b.Actor);
        }

        protected override void OnKill(Actor by, Actor target)
        {
            if (by != null && by != target)
            {
                by.Score++;
                by.Hud($"You splatted {target.Name}!", 1.5f);
                by.Quest(QuestKind.KillInPvP);
                target.Hud($"{by.Name} got you.\nBack in 4...", 3f);
            }
            if (by != null && by.Score >= Goal) { Finish($"{by.Name} WINS!", a => a == by, 60); return; }
            StartCoroutine(Later(4f, () => Back(target)));
        }

        void Back(Actor a)
        {
            if (a.Gone || a.Alive || !Playing) return;
            a.Revive();
            Put(a, SafeSpot(a));
            Arm(a);
            Dirty();
        }

        protected override void OnJoin(Actor a) { Arm(a); Put(a, SafeSpot(a)); }
        protected override void TimeUp()
        {
            var best = Actors.OrderByDescending(a => a.Score).First();
            Finish($"{best.Name} WINS with {best.Score}!", a => a == best, 50);
        }
    }

    /// <summary>PvE: six waves of monsters against everybody. Better guns every wave; the fallen come back between waves.</summary>
    public class WavesMode : ModeController
    {
        protected override int Fill => 4;
        protected override float Length => 900f;
        protected override float CountdownTime => 8f;
        protected override bool Combat => true;
        protected override bool CanHurt(Actor by, Actor target) => false; // no shooting your friends
        static readonly WeaponId[] Guns = { WeaponId.Pistol, WeaponId.Shotgun, WeaponId.Revolver, WeaponId.Sniper, WeaponId.Launcher, WeaponId.Minigun };
        int _wave;
        float _rest, _think, _drip;
        readonly Queue<MonsterKind> _coming = new Queue<MonsterKind>();

        protected override void Setup()
        {
            Info.Goal = $"{Waves.Count} waves. Stay alive!";
            foreach (var a in Actors) { a.Give(Guns[0], true); a.Hud("PVE WAVES\nEveryone against the monsters!", 5f); }
        }

        protected override void OnStart() => NextWave();

        void NextWave()
        {
            _wave++;
            Info.Extra = _wave;
            foreach (var a in Actors)
            {
                if (!a.Alive) { a.Revive(); Put(a, SafeSpot(a)); }
                a.Hp = a.MaxHp;
                a.Give(Guns[Mathf.Min(_wave - 1, Guns.Length - 1)], true);
                a.Hud($"WAVE {_wave}\nNew gun: {Weapons.Get(a.Weapon).Name}", 2.5f);
            }
            foreach (var k in Shuffled(Waves.For(_wave, People.Count()))) _coming.Enqueue(k);
            Dirty();
        }

        protected override void Tick(float dt)
        {
            _drip -= dt;
            if (_coming.Count > 0 && _drip <= 0f)
            {
                _drip = 1.1f;
                // They come from wherever nobody's standing.
                var spots = Map.MonsterSpawns.Concat(Map.RunnerSpawns).OrderByDescending(s => { var n = Nearest(s, a => true); return n == null ? 0f : Mathf.Min(25f, (n.Body - s).magnitude) + Random.value * 8f; }).ToList();
                var m = SpawnMonster(_coming.Dequeue(), spots[0], Touched);
                m.OnDeath = (x, by) => { if (by != null) { by.Score++; Dirty(); } };
            }
            _think -= dt;
            if (_think <= 0f)
            {
                _think = 0.3f;
                foreach (var b in Bots)
                {
                    MonsterBot near = null;
                    float best = 30f * 30f;
                    foreach (var m in Monsters) { float d = (m.transform.position - b.transform.position).sqrMagnitude; if (d < best) { best = d; near = m; } }
                    b.Threat = near != null && best < 25f ? near.transform.position : (Vector3?)null;
                    b.Shoot(near);
                }
            }
            Info.Goal = _rest > 0f ? $"Wave {_wave} beaten! Next one in {Mathf.CeilToInt(_rest)}" : $"Wave {_wave}/{Waves.Count}   Monsters: {Monsters.Count + _coming.Count}";
            if (_rest > 0f) { _rest -= dt; if (_rest <= 0f) NextWave(); return; }
            if (Monsters.Count > 0 || _coming.Count > 0) return;
            foreach (var a in People) a.Quest(QuestKind.BeatWaves);
            if (_wave >= Waves.Count) { Finish("YOU BEAT ALL THE WAVES!", a => true, 90); return; }
            _rest = 7f;
            Dirty();
        }

        void Touched(MonsterBot m, Actor a)
        {
            if (!Playing) return;
            if (a.Is(PlayerFlags.Parry)) { m.Hurt(60, a); a.Hud("PARRY!", 0.8f); return; }
            a.Push((a.Body - m.transform.position).normalized * 5f + Vector3.up * 3f);
            Hurt(null, a, m.Kind == MonsterKind.Hollow || m.Kind == MonsterKind.OreGolem ? 40 : m.Kind == MonsterKind.Swarm ? 14 : 25);
        }

        protected override void OnKill(Actor by, Actor target)
        {
            target.Hud("You're down!\nYou'll be back next wave.", 3f);
            if (!People.Any(p => p.Alive)) Finish($"The monsters win. You got to wave {_wave}.", null, 0, 10 + _wave * 8);
        }

        protected override void OnJoin(Actor a) { a.Give(Guns[Mathf.Clamp(_wave - 1, 0, Guns.Length - 1)], true); Put(a, SafeSpot(a)); }
        protected override void TimeUp() => Finish("Out of time!", null, 0, 30);
    }

    /// <summary>
    /// Chess Battle: two teams on a giant board. When it's your team's turn you have ten seconds to get to a square your
    /// piece could move to (gorilla movement and all); landing on an enemy takes them out. Everyone can shoot the whole time.
    /// Lose your king and you lose.
    /// </summary>
    public class ChessMode : ModeController
    {
        protected override int Needs => 10;
        protected override int Fill => 10;
        protected override float CountdownTime => 14f;
        protected override float Length => 420f;
        protected override bool Combat => true;
        protected override bool JoinMidRound => false;
        const byte White = 1, Black = 2;
        byte _turn = Black;
        float _left, _wait;

        protected override bool CanHurt(Actor by, Actor target) => Playing && by != target && by.Team != target.Team;

        protected override void Setup()
        {
            Info.Goal = "Pick your piece!";
            int n = 0;
            foreach (var a in Actors) a.Team = n++ % 2 == 0 ? White : Black;
            foreach (byte team in new[] { White, Black })
            {
                var list = Actors.Where(a => a.Team == team).ToList();
                var pieces = ChessRules.Team(list.Count);
                for (int i = 0; i < list.Count; i++) Be(list[i], pieces[i]);
            }
            foreach (var t in new[] { White, Black }) LineUp(t);
            foreach (var a in People) a.Hud($"You're the {(a.Team == White ? "WHITE" : "BLACK")} {a.Piece}.\nPick another piece on the board next to you.", 6f);
        }

        void Be(Actor a, Piece p)
        {
            a.Piece = p;
            a.Look = (byte)(100 + (int)p + (a.Team == Black ? 10 : 0));
            a.MaxHp = a.Hp = ChessRules.HpOf(p);
        }

        void LineUp(byte team)
        {
            var count = new Dictionary<Piece, int>();
            foreach (var a in Actors.Where(x => x.Team == team))
            {
                int i;
                count.TryGetValue(a.Piece, out i);
                count[a.Piece] = i + 1;
                Settle(a, ChessRules.Home(a.Piece, i, team == White), true);
            }
        }

        void Settle(Actor a, Square s, bool place)
        {
            a.Square = s;
            a.Score = (short)(s.X + s.Y * 8);
            if (!place) return;
            Vector3 at = ChessBoardMap.At(s);
            a.Teleport(at, a.Team == White ? 0f : 180f);
            if (a.IsBot) ((BotActor)a).Bot.HopTo(at, 0.1f); // bots hop from square to square, they don't walk
            a.Freeze(!a.IsBot);
        }

        public override void Request(Actor who, NetAct a)
        {
            if (a.Kind != ActKind.Disguise || Info.Phase != RoundPhase.Countdown) return;
            var want = (Piece)Mathf.Clamp(a.A, 0, 5);
            if (want == who.Piece) return;
            var same = Actors.Where(x => x.Team == who.Team && x.Piece == want).ToList();
            var bot = same.FirstOrDefault(x => x.IsBot);
            bool room = same.Count < ChessRules.Limit(want);
            if (bot != null && (!room || want == Piece.King || want == Piece.Queen)) Be(bot, who.Piece); // swap with a bot
            else if (!room) { who.Hud($"{same[0].Name} already has the {want}", 1.5f); return; }
            else if (who.Piece == Piece.King) { who.Hud("Someone has to be the king!", 1.5f); return; }
            Be(who, want);
            LineUp(who.Team);
            Dirty();
        }

        protected override void OnStart()
        {
            foreach (var a in Actors) a.Give(ChessRules.GunOf(a.Piece));
            NextTurn();
        }

        void NextTurn()
        {
            _turn = _turn == White ? Black : White;
            var team = Actors.Where(a => a.Team == _turn && a.Alive).ToList();
            _left = team.Any(a => !a.IsBot) ? ChessRules.TurnSeconds : 3.5f;
            Info.Extra = _turn;
            foreach (var a in Actors)
            {
                a.Set(ActorFlags.Turn, a.Team == _turn);
                if (!a.IsBot) a.Freeze(a.Team != _turn);
            }
            foreach (var a in team) if (!a.IsBot) a.Hud($"YOUR TURN: move like a {a.Piece.ToString().ToLowerInvariant()}!", 1.6f);
            // Bots pick a square now and hop there; captures first.
            var taken = new HashSet<Square>(team.Select(a => a.Square));
            foreach (var a in team.OfType<BotActor>())
            {
                var moves = Legal(a).Where(s => !taken.Contains(s)).ToList();
                if (moves.Count == 0 || a.Piece == Piece.King && Rng.Next(3) > 0) continue;
                var enemy = moves.Where(s => Actors.Any(e => e.Team != a.Team && e.Alive && e.Square.Equals(s))).ToList();
                var to = enemy.Count > 0 && Rng.Next(3) > 0 ? enemy[Rng.Next(enemy.Count)] : moves[Rng.Next(moves.Count)];
                taken.Add(to);
                a.Bot.HopTo(ChessBoardMap.At(to), 1.1f);
            }
            Dirty();
        }

        List<Square> Legal(Actor a)
        {
            var own = Actors.Where(x => x != a && x.Team == a.Team && x.Alive).Select(x => x.Square).ToList();
            var enemy = Actors.Where(x => x.Team != a.Team && x.Alive).Select(x => x.Square).ToList();
            return ChessRules.Moves(a.Piece, a.Square, a.Team == White, own, enemy);
        }

        void EndTurn()
        {
            foreach (var a in Actors.Where(x => x.Team == _turn && x.Alive).ToList())
            {
                Square now;
                bool on = ChessBoardMap.Of(a.Feet, out now);
                if (on && now.Equals(a.Square)) { Tidy(a); continue; }
                if (!on || !Legal(a).Any(s => s.Equals(now)))
                {
                    Settle(a, a.Square, true);
                    a.Hud($"A {a.Piece.ToString().ToLowerInvariant()} can't go there! -25", 2f);
                    Hurt(null, a, 25);
                    continue;
                }
                Settle(a, now, false);
                Tidy(a);
                var victim = Actors.FirstOrDefault(e => e.Team != a.Team && e.Alive && e.Square.Equals(now));
                if (victim == null) continue;
                a.Hud($"You took the {victim.Piece.ToString().ToLowerInvariant()}!", 2f);
                victim.Hud($"{a.Name} landed on you!", 2f);
                Kill(a, victim);
                if (!Playing) return;
            }
            NextTurn();
        }

        /// <summary>Nudge somebody back to the middle of their square if they're near its edge.</summary>
        void Tidy(Actor a)
        {
            if (a.IsBot) return;
            Vector3 at = ChessBoardMap.At(a.Square), d = a.Feet - at;
            if (Mathf.Abs(d.x) > 1f || Mathf.Abs(d.z) > 1f) a.Teleport(at, a.HeadRot.eulerAngles.y);
        }

        protected override void Tick(float dt)
        {
            _left -= dt;
            Info.Hazard = _left;
            if (_left <= 0f) { EndTurn(); if (!Playing) return; }
            _wait -= dt;
            if (_wait > 0f) return;
            _wait = 0.7f;
            foreach (var b in Bots)
            {
                b.Aim = 0.26f;
                b.Foe = Actors.Where(a => a.Alive && a.Team != b.Actor.Team && (a.Body - b.transform.position).magnitude < Weapons.Get(b.Actor.Weapon == WeaponId.None ? WeaponId.Pistol : b.Actor.Weapon).Range)
                    .OrderBy(a => (a.Body - b.transform.position).sqrMagnitude + Rng.Next(60)).FirstOrDefault();
            }
        }

        protected override void OnKill(Actor by, Actor target)
        {
            if (by != null) by.Quest(QuestKind.KillInPvP);
            byte other = target.Team == White ? Black : White;
            if (target.Piece == Piece.King || !Actors.Any(a => a.Team == target.Team && a.Alive))
                Finish($"{(other == White ? "WHITE" : "BLACK")} WINS! The {(target.Team == White ? "white" : "black")} king is down.", a => a.Team == other, 70, 15);
        }

        protected override void OnLeave(Actor a)
        {
            if (Info.Phase == RoundPhase.Over || !a.Alive || a.Piece != Piece.King) return;
            var heir = Actors.Where(x => x.Team == a.Team && x.Alive).OrderBy(x => x.IsBot ? 0 : 1).FirstOrDefault();
            if (heir == null) return;
            Be(heir, Piece.King);
            heir.Give(ChessRules.GunOf(Piece.King));
            heir.Hud("Your king left. You're the king now!", 3f);
        }

        protected override void TimeUp()
        {
            int w = Actors.Where(a => a.Team == White && a.Alive).Sum(a => a.Hp), b = Actors.Where(a => a.Team == Black && a.Alive).Sum(a => a.Hp);
            Finish(w == b ? "A DRAW!" : (w > b ? "WHITE" : "BLACK") + " WINS on health!", a => a.Team == (w > b ? White : Black), 50, 15);
        }
    }

    /// <summary>
    /// Russian Roulette, cartoon style: a big gold cannon in the middle of the table with six chambers and one banana bomb.
    /// On your turn: PULL, or PASS (once per game). BANG and you're launched through the roof. Last one sitting wins.
    /// </summary>
    public class RouletteMode : ModeController
    {
        protected override int Needs => 2;
        protected override int Fill => 6;
        protected override bool JoinMidRound => false;
        protected override float Length => 900f;
        RouletteChamber _gun;
        readonly List<Actor> _order = new List<Actor>();
        int _at;
        float _left, _bot;
        bool _busy;

        protected override void Setup()
        {
            _gun = new RouletteChamber(Rng);
            _order.AddRange(Shuffled(Actors));
            for (int i = 0; i < _order.Count; i++)
            {
                var seat = Map.Seats[i % Map.Seats.Count];
                var a = _order[i];
                a.Teleport(seat.position, seat.rotation.eulerAngles.y);
                if (a.IsBot) { ((BotActor)a).Bot.HopTo(seat.position, 0.1f); ((BotActor)a).Bot.transform.rotation = seat.rotation; }
                else a.Freeze(true);
                a.Score = 1; // passes left
            }
            Info.Extra = -1;
            Info.Hazard = _gun.Left;
            Info.Goal = "Six chambers, one banana bomb.";
            foreach (var a in People) a.Hud("RUSSIAN ROULETTE\nPULL or PASS. You can only pass once!", 5f);
        }

        protected override void OnStart() { _at = -1; NextTurn(); }

        void NextTurn()
        {
            _busy = false;
            var alive = _order.Where(a => a.Alive && !a.Gone).ToList();
            if (alive.Count <= 1)
            {
                var w = alive.FirstOrDefault();
                Finish(w == null ? "NOBODY'S LEFT!" : $"{w.Name} WINS! Still sitting.", a => a == w, 80, 12);
                return;
            }
            for (int i = 0; i < _order.Count; i++)
            {
                _at = (_at + 1) % _order.Count;
                if (_order[_at].Alive && !_order[_at].Gone) break;
            }
            var now = _order[_at];
            foreach (var a in Actors) a.Set(ActorFlags.Turn, a == now);
            Info.Extra = now.Id;
            Info.Hazard = _gun.Left;
            Info.Spot = Num.N(now.Body);
            bool watching = !alive.Any(a => !a.IsBot);
            _left = 12f;
            _bot = watching ? 0.7f : Random.Range(1.3f, 2.8f);
            Info.Goal = $"{now.Name}'s turn. Chambers left: {_gun.Left}";
            if (!now.IsBot) now.Hud($"YOUR TURN\n1 in {_gun.Left} that it goes BANG", 2.5f);
            Dirty();
        }

        protected override void Tick(float dt)
        {
            if (_busy) return;
            var now = _order[_at];
            if (now.Gone || !now.Alive) { NextTurn(); return; }
            _left -= dt;
            if (now.IsBot)
            {
                _bot -= dt;
                if (_bot > 0f) return;
                if (now.Score > 0 && _gun.Left <= 3 && Rng.Next(_gun.Left) == 0) Pass(now); else Pull(now);
            }
            else if (_left <= 0f) { now.Hud("Too slow, pulling for you!", 1.5f); Pull(now); }
        }

        public override void Request(Actor who, NetAct a)
        {
            if (!Playing || _busy || who != _order[_at]) return;
            if (a.Kind == ActKind.RoulettePull) Pull(who);
            else if (a.Kind == ActKind.RoulettePass) { if (who.Score > 0) Pass(who); else who.Hud("You already used your pass!", 1.5f); }
        }

        void Pass(Actor a)
        {
            a.Score = 0;
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 0, P = Num.N(a.Body) });
            G.Emit(new NetAct { Kind = ActKind.HudAll, S = a.Name + " passes!", F = 1.2f });
            _busy = true;
            StartCoroutine(Later(0.8f, NextTurn));
        }

        void Pull(Actor a)
        {
            _busy = true;
            bool bang = _gun.Pull();
            Info.Hazard = bang ? 0 : _gun.Left;
            Dirty();
            StartCoroutine(Later(0.7f, () =>
            {
                if (a.Gone || !Playing) { NextTurn(); return; }
                if (!bang)
                {
                    G.Emit(new NetAct { Kind = ActKind.Sound, A = 10, P = Num.N(Map.Centre + Vector3.up) });
                    a.Hud("click...", 1f);
                    StartCoroutine(Later(0.9f, NextTurn));
                    return;
                }
                G.Emit(new NetAct { Kind = ActKind.Explosion, P = Num.N(a.Body), F = 1.2f });
                G.Emit(new NetAct { Kind = ActKind.HudAll, S = "BANG! Bye " + a.Name, F = 2f });
                Kill(null, a);
                a.Push(Vector3.up * 14f);
                StartCoroutine(Later(2.4f, NextTurn));
            }));
        }

        protected override void TimeUp() => Finish("The saloon is closing!", a => a.Alive, 30);
    }
}
