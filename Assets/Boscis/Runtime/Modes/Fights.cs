using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>PvP: guns, one ability each. First to ten, or the most when time runs out.</summary>
    public class PvPMode : ModeController
    {
        protected override int Needs => 2;
        protected override bool Finishes => true;
        public const int Goal = 10;
        protected override float Length => 300f;
        protected override bool Combat => true;
        static readonly WeaponId[] Guns = { WeaponId.Pistol, WeaponId.Revolver, WeaponId.Shotgun, WeaponId.Sniper, WeaponId.Minigun, WeaponId.Launcher, WeaponId.Smg, WeaponId.Rifle, WeaponId.Crossbow };
        float _think;

        protected override void Setup()
        {
            Info.Goal = $"First to {Goal}. You get two new guns every life.";
            foreach (var a in Actors) { Arm(a); a.Hud("PVP\nA: your ability. One in the head is enough!", 5f); }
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
            foreach (var b in Bots)
            {
                // Somebody near, but not all of them on the same one, and they don't change their mind all the time.
                float best = float.MaxValue;
                Actor foe = null;
                foreach (var a in Actors)
                {
                    if (!a.Alive || a.InFilm || a == b.Actor) continue;
                    float d = (a.Body - b.transform.position).magnitude + 9f * Bots.Count(o => o != b && o.Foe == a) - (a == b.Foe ? 5f : 0f) - (a == b.Actor.LastHitBy ? 6f : 0f);
                    if (d < best) { best = d; foe = a; }
                }
                b.Foe = foe;
            }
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
        static readonly WeaponId[] Guns = { WeaponId.Pistol, WeaponId.Shotgun, WeaponId.Smg, WeaponId.Rifle, WeaponId.Launcher, WeaponId.Minigun };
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
            Hurt(null, a, m.Kind == MonsterKind.Hollow || m.Kind == MonsterKind.OreGolem || m.Kind == MonsterKind.Cinder || m.Kind == MonsterKind.Warden || m.Kind == MonsterKind.Wyrm ? 40 : m.Kind == MonsterKind.Swarm ? 14 : 25);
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
    /// Russian Roulette: stools round one table, one revolver, one bullet in six chambers. On your turn you pick the gun up
    /// (<see cref="RouletteTable"/>) and shoot yourself, or somebody else. A blank on yourself and you still have the gun: again, or at
    /// somebody. After a shot at somebody else, bang or not, it's the next one's turn. Last one sitting wins. The rules: RouletteGame.
    /// </summary>
    public class RouletteMode : ModeController
    {
        const float Patience = 25f;
        protected override int Needs => 2;
        protected override int Fill => 6;
        protected override bool JoinMidRound => false;
        protected override float Length => 900f;
        RouletteGame _game;
        int _target = -1, _aimed = -1;
        bool _asking;
        Vector3 _muzzle;

        /// <summary>Hands off each other, and nobody gets shoved off their stool.</summary>
        protected override bool CanRip(Actor by, Actor target) => false;
        public override void Punch(Actor by, int targetId, float power, int limb = -1) { }

        protected override void Setup()
        {
            var sit = Shuffled(Actors);
            for (int i = 0; i < sit.Count; i++)
            {
                var seat = Map.Seats[i * Map.Seats.Count / Mathf.Max(sit.Count, 1) % Map.Seats.Count];
                sit[i].Teleport(seat.position, seat.rotation.eulerAngles.y);
                var bot = sit[i] as BotActor;
                if (bot == null) { sit[i].Freeze(true); continue; }
                bot.Bot.HopTo(seat.position, 0.1f);
                bot.Bot.transform.rotation = seat.rotation;
                bot.Bot.Act = Gesture.Sit;
            }
            _game = new RouletteGame(Rng, sit.Select(a => a.Id));
            // A person starts: nobody wants to watch five bots first.
            var first = sit.FirstOrDefault(a => !(a is BotActor));
            if (first != null) _game.Begin(first.Id);
            Info.Extra = -1;
            Info.Hazard = _game.Left;
            Info.Goal = "One gun, one bullet. Last one sitting wins.";
        }

        protected override void OnStart() => StartCoroutine(Play());

        Actor Who(int id) => Actors.Find(a => a.Id == id && a.Alive);
        /// <summary>Only bots left? Get on with it.</summary>
        float Slow => People.Any(a => a.Alive) ? 1f : 0.45f;

        IEnumerator Play()
        {
            yield return new WaitForSeconds(0.8f);
            int was = -1;
            while (Playing && _game.Alive.Count > 1)
            {
                int id = _game.Turn;
                var now = Who(id);
                if (now == null) { _game.Leave(id); continue; }
                foreach (var a in Actors) a.Set(ActorFlags.Turn, a == now);
                Info.Extra = id;
                Info.Spot = Num.N(now.Body);
                Say();
                if (id != was) Aim(-1); // after a blank on yourself it's still at your head
                was = id;
                Look(now.Head, now);
                _target = -1;
                var bot = now as BotActor;
                yield return StartCoroutine(bot != null ? Bot(bot.Bot) : Person(now));
                if (!Playing) yield break;
                if (_game.Turn != id || Who(id) == null) continue; // walked out in the middle of it
                yield return StartCoroutine(Fire(now, Who(_target) ?? now));
            }
            Aim(-1);
            var last = _game.Alive.Count > 0 ? Who(_game.Alive[0]) : null;
            if (Playing) Finish(last == null ? "NOBODY'S LEFT!" : $"{last.Name} WINS!", a => a == last, 80, 12);
            var happy = last as BotActor;
            if (happy != null) { happy.Give(WeaponId.None); happy.Bot.Act = Gesture.Cheer; }
        }

        void Say()
        {
            var now = Who(_game.Turn);
            Info.Hazard = _game.Left;
            if (now != null) Info.Goal = $"{now.Name} has the gun\n1 in {_game.Left}";
            Dirty();
        }

        /// <summary>Somebody new is looking down the barrel.</summary>
        void Aim(int at)
        {
            if (at == _aimed) return;
            _aimed = at;
            foreach (var a in Actors) a.Set(ActorFlags.Aimed, a.Id == at && a.Alive);
            foreach (var b in Bots)
                if (b.Thing.Id != _game.Turn) b.Act = b.Thing.Id == at ? Gesture.Scared : Gesture.Sit;
            Dirty();
        }

        /// <summary>Every bot that's waiting turns to look.</summary>
        void Look(Vector3 at, Actor but) { foreach (var b in Bots) if (b.Actor != but) b.Watch = at; }

        IEnumerator Person(Actor a)
        {
            _asking = true;
            float left = Patience;
            int tick = 5;
            while (Playing && !a.Gone && a.Alive && _target < 0 && left > 0f)
            {
                left -= Time.deltaTime;
                if (left < tick) { tick--; G.Emit(new NetAct { Kind = ActKind.Sound, A = 0, P = Num.N(a.Head) }); }
                yield return null;
            }
            _asking = false;
            if (_target >= 0 || a.Gone) yield break;
            // It won't wait for ever.
            _target = a.Id;
            _muzzle = a.Head + a.HeadRot * new Vector3(0.2f, 0, 0);
        }

        IEnumerator Bot(RunnerBot b)
        {
            int me = b.Thing.Id;
            float slow = Slow;
            b.Watch = Map.Centre;
            if (b.Weapon == WeaponId.None)
            {
                b.Act = Gesture.Sit;
                yield return new WaitForSeconds(0.75f * slow);
                b.Act = Gesture.Reach;
                yield return new WaitForSeconds(0.4f);
                b.Weapon = WeaponId.Revolver;
                G.Emit(new NetAct { Kind = ActKind.Sound, A = 26, P = Num.N(b.transform.position + Vector3.up * 0.5f) });
            }
            b.Act = Gesture.GunDown;
            yield return new WaitForSeconds(Random.Range(0.7f, 1.5f) * slow);
            if (b == null) yield break;
            int at = RouletteGame.BotPicks(Rng, me, _game.Alive, _game.Left);
            var other = at == me ? null : Who(at);
            if (other == null) { at = me; b.Act = Gesture.GunToHead; }
            else { b.Act = Gesture.None; b.Watch = other.Head; }
            yield return new WaitForSeconds(0.3f);
            Aim(at);
            // The fewer chambers are left, the longer it takes.
            yield return new WaitForSeconds((Random.Range(0.7f, 1.2f) + (RouletteGame.Chambers - _game.Left) * 0.16f) * slow);
            if (b == null) yield break;
            _target = at;
            var hand = b.Thing.Avatar.RightHand;
            _muzzle = at == me ? hand.position : hand.position + b.transform.forward * 0.28f + Vector3.up * 0.06f;
        }

        IEnumerator Fire(Actor by, Actor target)
        {
            bool self = by == target;
            var bot = by as BotActor;
            Aim(target.Id);
            Vector3 head = target.Head;
            if (!_game.Shoot(target.Id))
            {
                G.Emit(new NetAct { Kind = ActKind.Sound, A = 10, P = Num.N(_muzzle) });
                Say();
                if (self && bot != null) bot.Bot.Act = Gesture.Cheer;
                yield return new WaitForSeconds((self ? 0.9f : 1.2f) * Slow);
                if (!self && bot != null) PutDown(bot);
                yield break;
            }
            Vector3 way = head - _muzzle;
            way = way.sqrMagnitude > 0.001f ? way.normalized : by.Forward;
            G.Emit(new NetAct { Kind = ActKind.Shot, A = (int)WeaponId.Revolver, B = by.Id, P = Num.N(_muzzle), Q = Num.N(head + way * (self ? 0.3f : 0.1f)) });
            G.Emit(new NetAct { Kind = ActKind.Ripped, A = target.Id, B = (int)BodyPart.Head });
            target.Push(way * 2.5f + Vector3.up);
            Kill(self ? null : by, target);
            target.Freeze(false);
            Aim(-1);
            foreach (var b in Bots) if (b.Actor != by && b.Actor.Alive) b.Act = Gesture.Scared;
            Dirty();
            yield return new WaitForSeconds(0.9f);
            if (bot != null) PutDown(bot);
            yield return new WaitForSeconds(1.5f * Slow);
            foreach (var b in Bots) if (b.Actor.Alive) b.Act = Gesture.Sit;
        }

        void PutDown(BotActor b)
        {
            if (b.Gone) return;
            b.Give(WeaponId.None);
            b.Bot.Act = b.Alive ? Gesture.Sit : Gesture.None;
        }

        public override void Request(Actor who, NetAct a)
        {
            if (!Playing || _game == null || who.Id != _game.Turn) return;
            if (a.Kind == ActKind.RouletteAim) Aim(a.A);
            else if (a.Kind == ActKind.RoulettePull && _asking && _target < 0 && Who(a.A) != null)
            {
                _target = a.A;
                _muzzle = Num.U(a.P);
                if ((_muzzle - who.Head).sqrMagnitude > 4f) _muzzle = who.Head + who.Forward * 0.3f;
            }
        }

        protected override void OnLeave(Actor a) { if (_game != null) _game.Leave(a.Id); }
        protected override void TimeUp() => Finish("The saloon is closing!", a => a.Alive, 30);
    }
}
