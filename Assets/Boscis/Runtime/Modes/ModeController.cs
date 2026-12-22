using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// The rules of one round. Runs only on the host (which is you when you play alone); everyone else sees the result
    /// through <see cref="RoundInfo"/> and <see cref="ModeView"/>. A round goes: countdown, playing, over, back to the hub.
    /// </summary>
    public abstract class ModeController : MonoBehaviour
    {
        protected Game G => Game.Instance;
        protected GameMap Map => Game.Instance.Map;
        public WorldInfo World { get; private set; }
        public readonly RoundInfo Info = new RoundInfo();
        /// <summary>Everybody taking part: players first, then bots.</summary>
        public readonly List<Actor> Actors = new List<Actor>();
        public readonly List<MonsterBot> Monsters = new List<MonsterBot>();
        protected System.Random Rng;
        protected string Title => World.Mode < 0 ? "" : ModeCatalog.Get((GameMode)World.Mode).Name;
        protected bool Playing => Info.Phase == RoundPhase.Playing;

        /// <summary>Bots join until there are this many monkeys.</summary>
        protected virtual int Fill => 6;
        /// <summary>With bots switched off there still have to be this many to play at all.</summary>
        protected virtual int Needs => 1;
        public bool WithBots => World.Mode < 0 || (World.Rules & (byte)LobbyRules.Bots) != 0;
        protected virtual float CountdownTime => 6f;
        protected virtual float Length => 120f;
        /// <summary>Can somebody who joins halfway play along, or do they watch until the next round?</summary>
        protected virtual bool JoinMidRound => true;
        /// <summary>Do shots and punches cost health?</summary>
        protected virtual bool Combat => false;

        float _publish;
        int _look;
        bool _dirty;

        public static ModeController Create(WorldInfo w)
        {
            var go = new GameObject("Mode");
            ModeController m;
            switch (w.Mode < 0 ? (GameMode?)null : (GameMode)w.Mode)
            {
                case GameMode.BotIsMonster: m = go.AddComponent<MonsterMode>(); break;
                case GameMode.BeTheMonster: m = go.AddComponent<BeMonsterMode>(); break;
                case GameMode.Infection: m = go.AddComponent<InfectionMode>(); break;
                case GameMode.HideAndSeek: m = go.AddComponent<HideMode>(); break;
                case GameMode.KingOfTheHill: m = go.AddComponent<HillMode>(); break;
                case GameMode.DontSplash: m = go.AddComponent<SplashMode>(); break;
                case GameMode.PvP: m = go.AddComponent<PvPMode>(); break;
                case GameMode.PvE: m = go.AddComponent<WavesMode>(); break;
                case GameMode.ChessBattle: m = go.AddComponent<ChessMode>(); break;
                case GameMode.RussianRoulette: m = go.AddComponent<RouletteMode>(); break;
                case GameMode.Story: m = go.AddComponent<StoryMode>(); break;
                case GameMode.Sandbox: m = go.AddComponent<SandboxMode>(); break;
                case GameMode.Blackout: m = go.AddComponent<BlackoutMode>(); break;
                default: m = go.AddComponent<FreeRoam>(); break;
            }
            m.World = w;
            m.Rng = new System.Random(w.Seed);
            return m;
        }

        // ---------------------------------------------------------------- the round

        public void Begin()
        {
            _look = Rng.Next(100);
            foreach (var p in G.People) { p.Reset(); Actors.Add(p); }
            var spots = Shuffled(Map.RunnerSpawns);
            for (int i = 0; i < Actors.Count; i++) if (spots.Count > 0 && World.Mode >= 0) Put(Actors[i], spots[i % spots.Count]);
            int fill = WithBots ? Fill : Mathf.Min(Fill, Needs);
            for (int i = Actors.Count; i < fill; i++) SpawnBot(spots.Count > 0 ? spots[i % spots.Count] : Map.Spawn.position);
            Info.Phase = RoundPhase.Countdown;
            Info.Time = CountdownTime;
            Setup();
            Publish();
        }

        protected abstract void Setup();
        /// <summary>The countdown just hit zero.</summary>
        protected virtual void OnStart() { }
        protected virtual void Tick(float dt) { }
        /// <summary>Also runs during the countdown.</summary>
        protected virtual void Think() { }
        protected virtual void TimeUp() { }

        void Update()
        {
            for (int i = Actors.Count - 1; i >= 0; i--) if (Actors[i].Gone) Actors.RemoveAt(i);
            Monsters.RemoveAll(m => m == null || m.Dead);
            float dt = Time.deltaTime;
            if (Info.Phase != RoundPhase.None) Info.Time = Mathf.Max(0f, Info.Time - dt);
            if (Info.Phase == RoundPhase.Countdown)
            {
                Think();
                if (Info.Time <= 0f)
                {
                    Info.Phase = RoundPhase.Playing;
                    Info.Time = Length;
                    G.Emit(new NetAct { Kind = ActKind.Sound, A = 9, P = Num.N(G.Player.HeadPosition) });
                    OnStart();
                    Dirty();
                }
            }
            else if (Info.Phase == RoundPhase.Playing || Info.Phase == RoundPhase.None || Info.Phase == RoundPhase.Vote)
            {
                Think();
                Tick(dt);
                if (Playing && Info.Time <= 0f) TimeUp();
            }
            else if (Info.Phase == RoundPhase.Over && Info.Time <= 0f) { Info.Phase = RoundPhase.None; Afterwards(); return; }
            _publish -= dt;
            if (_dirty || _publish <= 0f) Publish();
        }

        protected virtual void Afterwards() => G.GoHub();
        protected void Dirty() => _dirty = true;
        public void SkipCountdown() { if (Info.Phase == RoundPhase.Countdown) Info.Time = 0.01f; }

        void Publish()
        {
            _dirty = false;
            _publish = 0.5f;
            Info.Actors.Clear();
            foreach (var a in Actors) Info.Actors.Add(a.Info());
            G.HearRound(Info);
            G.Net.SendRound(Info);
        }

        /// <summary>The round is over. Winners get more bananas than losers.</summary>
        protected void Finish(string text, System.Predicate<Actor> won, int winner = 40, int loser = 10)
        {
            if (Info.Phase == RoundPhase.Over) return;
            Info.Phase = RoundPhase.Over;
            Info.Time = 8f;
            Info.Goal = text;
            foreach (var m in Monsters) if (m != null) m.Frozen = true;
            foreach (var a in Actors)
            {
                if (a.IsBot) { ((BotActor)a).Bot.Foe = null; continue; }
                bool w = won != null && won(a);
                a.Reward(w ? winner : loser, text + (w ? "\nYOU WIN!" : ""));
                a.Quest(QuestKind.PlayModes);
                if (w) a.Quest(QuestKind.WinAnyMode);
            }
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 13, P = Num.N(G.Player.HeadPosition) });
            Dirty();
        }

        // ---------------------------------------------------------------- people coming and going

        public virtual void Join(Actor a)
        {
            a.Reset();
            Actors.Insert(0, a);
            Put(a, Map.Spawn.position);
            if (!JoinMidRound && World.Mode >= 0)
            {
                a.Die();
                a.Hud("You're watching this round.\nYou'll be in the next one!", 4f);
            }
            else OnJoin(a);
            Dirty();
        }
        protected virtual void OnJoin(Actor a) { }

        public virtual void Leave(Actor a)
        {
            Actors.Remove(a);
            foreach (var t in NetThing.All.Values) if (t != null && t.HeldBy == a.Id) t.LetGo(Vector3.zero);
            OnLeave(a);
            Dirty();
        }
        protected virtual void OnLeave(Actor a) { }

        /// <summary>A request only this mode knows about.</summary>
        public virtual void Request(Actor who, NetAct a) { }

        // ---------------------------------------------------------------- fighting

        protected virtual bool CanHurt(Actor by, Actor target) => Combat && Playing && by != target;

        /// <summary>Somebody shot somebody (or a monster).</summary>
        public void Hit(Actor by, int targetId, int damage, Vector3 at, WeaponId with)
        {
            if (damage <= 0) return;
            var thing = NetThing.Get(targetId);
            var monster = thing != null ? thing.GetComponent<MonsterBot>() : null;
            if (monster != null)
            {
                monster.Hurt(damage, by);
                Blood(at, by != null ? at - by.Head : Vector3.up);
                return;
            }
            var target = G.FindActor(targetId);
            if (target == null || !target.Alive) return;
            if (!Combat && Playing && by != null && by != target && Perks.IsMonster(target))
            {
                // You can't kill the monster you're running from, but enough hits stop it for a moment.
                Blood(at, at - by.Head);
                target.Pain += damage;
                if (target.Pain >= 60f) { target.Pain = 0f; Perks.StunActor(target, 3f); by.Hud("You stopped it! RUN!", 1.2f); }
                return;
            }
            if (by != null && !CanHurt(by, target)) return;
            if (target.Is(PlayerFlags.Parry))
            {
                // Parry: whatever it was goes straight back.
                G.Emit(new NetAct { Kind = ActKind.Sound, A = 9, P = Num.N(target.Body) });
                target.Hud("PARRY!", 0.8f);
                if (by != null && by != target && !by.Is(PlayerFlags.Parry)) Hurt(target, by, damage, Ability.Parry);
                return;
            }
            Blood(at, by != null ? at - by.Head : Vector3.up);
            Ability? style = with == WeaponId.BananaGun ? Ability.BananaGun : by != null && by.Is(PlayerFlags.Strength) ? Ability.SuperStrength : by != null && by.Is(PlayerFlags.Speed) ? Ability.SuperSpeed : (Ability?)null;
            Hurt(by, target, damage, style);
        }

        /// <summary>Iron Boscis' laser touched somebody. Monsters stand there twitching for five seconds.</summary>
        public void Laser(Actor by, int targetId, Vector3 at)
        {
            if (!by.Alive || !(by is LocalActor) && (by.Does & Doing.Iron) == 0) return;
            var thing = NetThing.Get(targetId);
            var monster = thing != null ? thing.GetComponent<MonsterBot>() : null;
            if (monster != null) { monster.Stun(Abilities.LaserStun); if (Combat) monster.Hurt(7, by); return; }
            var target = G.FindActor(targetId);
            if (target == null || !target.Alive || target == by) return;
            if (Perks.IsMonster(target)) Perks.StunActor(target, Abilities.LaserStun);
            else if (CanHurt(by, target)) Hurt(by, target, 5, Ability.IronBoscis);
        }

        /// <summary>The Shockwave ability, or a missile that found its target.</summary>
        public void Slam(Actor by, Vector3 at, bool missile)
        {
            if (!by.Alive || Time.time < by.PerkAt || (at - by.Body).sqrMagnitude > 25f) return;
            by.PerkAt = Time.time + 1f;
            if (missile) G.Emit(new NetAct { Kind = ActKind.Explosion, P = Num.N(at), F = 2.2f });
            Perks.Slam(this, Perks.User.Of(by), at, missile ? 3.2f : 5.5f, missile ? 9f : 11f, !Combat ? 0 : missile ? 55 : 15, missile ? 3f : 2f);
        }

        /// <summary>The ability button of somebody who's a monster.</summary>
        protected void UsePerk(Actor who, MonsterKind kind, Vector3 aim)
        {
            if (!who.Alive) return;
            var info = Core.Monsters.Get(kind);
            if (kind == MonsterKind.Statue) { who.Hud("You're faster while nobody looks at you", 1.5f); return; }
            if (Time.time < who.PerkAt) { who.Hud($"{info.Perk} ready in {Mathf.CeilToInt(who.PerkAt - Time.time)}s", 1f); return; }
            if (kind == MonsterKind.BunBun) { Hatch(who); return; }
            if (Perks.Use(this, Perks.User.Of(who), kind, aim)) who.PerkAt = Time.time + info.PerkWait;
        }

        /// <summary>Bun-Bun's perk: something else comes out.</summary>
        protected virtual void Hatch(Actor who) { }
        protected void Burst(Actor who)
        {
            G.Emit(new NetAct { Kind = ActKind.Fx, A = 3, P = Num.N(who.Body) });
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 12, P = Num.N(who.Body) });
        }

        /// <summary>A monster got you: it's the last thing you see.</summary>
        protected void Scare(Actor victim, MonsterKind kind) => G.Emit(new NetAct { Kind = ActKind.Scare, A = 0, B = victim.Id, F = (int)kind });

        protected void Blood(Vector3 at, Vector3 dir) => G.Emit(new NetAct { Kind = ActKind.Fx, A = 1, P = Num.N(at), Q = Num.N(dir.normalized) });

        protected void Hurt(Actor by, Actor target, int damage, Ability? style = null)
        {
            if (!target.Alive || (Mods.Invincible && target is LocalActor)) return;
            target.Hp -= damage;
            if (by != null) target.LastHitBy = by;
            target.Ouch();
            if (target.IsBot && target.Avatar != null) target.Avatar.Flash();
            Dirty();
            if (target.Hp <= 0) Kill(by, target, style);
        }

        protected void Kill(Actor by, Actor target, Ability? style = null)
        {
            if (!target.Alive) return;
            target.Hp = 0;
            G.Emit(new NetAct { Kind = ActKind.Kill, A = target.Id, B = by != null ? by.Id : -1, P = Num.N(target.Body) });
            target.LastHitBy = by;
            target.Die();
            if (style.HasValue && by != null && by != target && !by.IsBot) G.Emit(new NetAct { Kind = ActKind.Finisher, A = by.Id, B = target.Id, F = (int)style.Value });
            OnKill(by, target);
            Dirty();
        }
        protected virtual void OnKill(Actor by, Actor target) { }

        /// <summary>A fist landed. Without combat it's just a shove.</summary>
        public virtual void Punch(Actor by, int targetId, float power)
        {
            var thing = NetThing.Get(targetId);
            var monster = thing != null ? thing.GetComponent<MonsterBot>() : null;
            bool strong = by.Is(PlayerFlags.Strength);
            if (monster != null) { if (Combat) monster.Hurt(Mathf.RoundToInt(power * (strong ? 14f : 4f)), by); return; }
            var target = G.FindActor(targetId);
            if (target == null || !target.Alive || target == by) return;
            if ((target.Body - by.Body).sqrMagnitude > 9f) return;
            Vector3 dir = target.Body - by.Body;
            dir.y = 0;
            target.Push(dir.normalized * power * (strong ? 2.2f : 0.8f) + Vector3.up * (strong ? 5f : 1.6f));
            if (Combat) Hit(by, targetId, Mathf.RoundToInt(power * (strong ? 12f : 4f)), target.Body, WeaponId.None);
            else if (target.IsBot) { ((BotActor)target).Bot.Scare(); ((BotActor)target).Bot.Threat = by.Body; }
            OnPunch(by, target);
        }
        protected virtual void OnPunch(Actor by, Actor target) { }

        /// <summary>A car at speed: whoever's in front of it flies.</summary>
        public void RunOver(Actor by, Car car, Vector3 vel)
        {
            float speed = vel.magnitude;
            foreach (var a in Actors.ToList())
            {
                if (a == by || a.Gone || !a.Alive || car.Carries(a) || !car.Hits(a.Id, a.Body, vel)) continue;
                a.Push(vel * 0.8f + Vector3.up * Mathf.Min(6f, 1.5f + speed * 0.3f));
                G.Emit(new NetAct { Kind = ActKind.Sound, A = 1, P = Num.N(a.Body) });
                if (speed > 5f && (by == null || CanHurt(by, a))) { Blood(a.Body, vel); Hurt(by, a, Mathf.RoundToInt((speed - 4f) * 11f)); }
            }
            foreach (var m in Monsters.ToList())
                if (m != null && !m.Dead && car.Hits(m.Thing.Id, m.transform.position + Vector3.up * 0.7f, vel)) { Blood(m.transform.position + Vector3.up, vel); m.Hurt(Mathf.RoundToInt(speed * 8f), by); }
        }

        static readonly Collider[] Near = new Collider[64];
        public void Explode(Actor by, Vector3 at, Weapon w, float delay) { if (w != null && w.Splash > 0f) StartCoroutine(ExplodeSoon(by, at, w.Damage, w.Splash, delay)); }

        IEnumerator ExplodeSoon(Actor by, Vector3 at, int damage, float radius, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            Boom(by, at, damage, radius);
        }

        protected void Boom(Actor by, Vector3 at, int damage, float radius)
        {
            G.Emit(new NetAct { Kind = ActKind.Explosion, P = Num.N(at), F = radius });
            foreach (var a in Actors.ToList())
            {
                float d = Vector3.Distance(a.Body, at);
                if (!a.Alive || d > radius || Physics.Linecast(at + Vector3.up * 0.2f, a.Body, Layers.WorldMask, QueryTriggerInteraction.Ignore) && d > 1f) continue;
                a.Push((a.Body - at).normalized * 7f * (1f - d / radius) + Vector3.up * 4f);
                Hit(by, a.Id, Mathf.RoundToInt(damage * (1f - 0.75f * d / radius)), a.Body, WeaponId.Launcher);
            }
            foreach (var m in Monsters.ToList())
                if (m != null && Vector3.Distance(m.transform.position + Vector3.up, at) < radius + 0.6f) m.Hurt(damage, by);
            int n = Physics.OverlapSphereNonAlloc(at, radius * 1.3f, Near, Layers.AllButPlayer, QueryTriggerInteraction.Ignore);
            var done = new HashSet<Rigidbody>();
            for (int i = 0; i < n; i++)
            {
                var body = Near[i].attachedRigidbody;
                if (body == null || body.isKinematic || !done.Add(body)) continue;
                body.AddExplosionForce(9f, at, radius * 1.5f, 0.6f, ForceMode.VelocityChange);
                var t = body.GetComponent<NetThing>();
                if (t != null && t.Kind == NetThing.Prop && t.Variant == (byte)SpawnItem.Bomb && t.Fuse <= 0f) t.Fuse = Random.Range(0.1f, 0.35f);
            }
            for (int i = 0; i < n; i++) Near[i] = null;
        }

        void LateUpdate()
        {
            // Bombs with a lit fuse.
            NetThing lit = null;
            foreach (var t in NetThing.All.Values)
                if (t != null && t.Fuse > 0f) { t.Fuse -= Time.deltaTime; if (t.Fuse <= 0f) lit = t; }
            if (lit == null) return;
            Vector3 at = lit.transform.position;
            Destroy(lit.gameObject);
            Boom(null, at, 80, 4.5f);
        }

        /// <summary>Somebody tears a piece off somebody: a nose, a hand, an arm, their head, or everything from the waist down.</summary>
        public void Rip(Actor by, int targetId, BodyPart part, Vector3 at)
        {
            var target = G.FindActor(targetId);
            if (target == null || !by.Alive || !target.Alive && !target.IsBot || target.Avatar == null || !target.Avatar.Has(part)) return;
            if ((by.Body - target.Body).sqrMagnitude > 16f || !CanRip(by, target)) return;
            bool big = part == BodyPart.Head || part == BodyPart.Half;
            bool deadly = Combat || Mortal;
            if (big)
            {
                if (by == target) return;
                if (!deadly && World.Mode >= 0) { by.Hud("Only noses, hands and arms come off in this mode", 1.5f); return; }
                if (Combat && target.Alive && (!CanHurt(by, target) || target.Hp > target.MaxHp * 0.4f)) { by.Hud(CanHurt(by, target) ? "Too strong! Hurt them first" : "They're on your side!", 1.2f); return; }
            }
            if ((at - target.Body).sqrMagnitude > 9f) at = target.Body;
            var avatar = target.Avatar;
            var colour = avatar.Fur.GetColor("_BaseColor");
            bool handless = part == BodyPart.LeftArm && !avatar.Has(BodyPart.LeftHand) || part == BodyPart.RightArm && !avatar.Has(BodyPart.RightHand);
            Vector3 where = avatar.PartPosition(part);
            var turn = avatar.Body.rotation;
            G.Emit(new NetAct { Kind = ActKind.Ripped, A = targetId, B = (int)part });
            Vector3 fling = (by.Body - target.Body).normalized * 1.5f + Vector3.up * 1.5f;
            switch (part)
            {
                case BodyPart.Nose: Shed(Props.Piece.Nose, colour, at, Random.rotation, fling); break;
                case BodyPart.Head: Shed(Props.Piece.Head, colour, where + turn * Vector3.up * 0.17f, turn, fling + Vector3.up); break;
                case BodyPart.Half: Shed(Props.Piece.Bottom, colour, where + turn * Vector3.down * 0.12f, turn, fling); break;
                case BodyPart.LeftHand:
                case BodyPart.RightHand: Shed(Props.Piece.Hand, colour, at, Random.rotation, fling); break;
                default: Shed(handless ? Props.Piece.Stump : Props.Piece.Arm, colour, at, Random.rotation, fling); break;
            }
            if (target.IsBot) { ((BotActor)target).Bot.Scare(); ((BotActor)target).Bot.Threat = by.Body; }
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 11, P = Num.N(target.Head) });
            if (part == BodyPart.Nose && by != target) by.Quest(QuestKind.RipNoses);
            if (!big || !target.Alive) return;
            if (deadly)
            {
                // A player's body disappears when they die, so the other half has to be a thing too.
                if (!target.IsBot) Shed(part == BodyPart.Half ? Props.Piece.Top : Props.Piece.Bottom, colour, where + turn * Vector3.up * (part == BodyPart.Half ? 0.2f : -0.3f), turn, -fling * 0.6f);
                target.Hp = 0;
                Kill(by, target);
                return;
            }
            // Just hanging around: they lie there for a bit and grow back.
            var bot = target as BotActor;
            if (bot == null) return;
            bot.Bot.Fall(by.Body);
            int fall = bot.Bot.Falls; // floored again before then: that one has its own wait
            StartCoroutine(Later(18f, () => { if (!bot.Gone && bot.Alive && bot.Bot.Falls == fall) bot.Bot.GetUp(); }));
        }

        void Shed(Props.Piece piece, Color colour, Vector3 at, Quaternion turn, Vector3 speed) => Shed(piece, Props.PartVariant(piece, colour), at, turn, speed);

        void Shed(Props.Piece piece, ushort variant, Vector3 at, Quaternion turn, Vector3 speed)
        {
            var go = Props.BuildPart(variant, at, turn);
            go.transform.SetParent(GameMap.Loose, true);
            var t = NetThing.Host(go, NetThing.Part, variant);
            t.Body = go.GetComponent<Rigidbody>();
            t.Body.linearVelocity = speed;
            t.Body.angularVelocity = Random.insideUnitSphere * 3f;
            t.Expires = Time.time + 90f;
        }
        /// <summary>Something loose comes out of somebody's slot, into their hand (Grabber.Expect).</summary>
        public void Unstow(Actor who, PocketKind kind, ushort variant, Vector3 at)
        {
            if ((at - who.Body).sqrMagnitude > 9f) at = who.Body;
            if (kind == PocketKind.Part && Props.FitsPart(variant)) { Shed(Props.PieceOf(variant), variant, at, Random.rotation, Vector3.zero); return; }
            if (kind != PocketKind.Prop || !System.Enum.IsDefined(typeof(SpawnItem), (byte)variant) || !Props.FitsProp((SpawnItem)variant)) return;
            var go = Props.Build((SpawnItem)variant, at, who.HeadRot.eulerAngles.y);
            go.transform.SetParent(GameMap.Loose, true);
            NetThing.Host(go, NetThing.Prop, variant).Body = go.GetComponent<Rigidbody>();
        }

        protected virtual bool CanRip(Actor by, Actor target) => true;
        /// <summary>Losing your head or your bottom half kills you here, even though it isn't a fight (Sandbox).</summary>
        protected virtual bool Mortal => false;

        // ---------------------------------------------------------------- helpers

        protected IEnumerable<Actor> People => Actors.Where(a => !a.IsBot);
        protected IEnumerable<RunnerBot> Bots => Actors.OfType<BotActor>().Where(b => !b.Gone).Select(b => b.Bot);
        protected List<T> Shuffled<T>(IEnumerable<T> list) => list.OrderBy(_ => Rng.Next()).ToList();

        protected BotActor SpawnBot(Vector3 at)
        {
            var b = RunnerBot.Spawn(at, _look++ % 200).Actor;
            Actors.Add(b);
            return b;
        }

        protected MonsterBot SpawnMonster(MonsterKind kind, Vector3 at, System.Action<MonsterBot, Actor> touch, bool knowsAll = true)
        {
            var m = MonsterBot.Spawn(kind, at);
            m.KnowsAll = knowsAll;
            m.OnTouch = touch;
            m.Targets = Actors;
            m.Hatched = h => Monsters.Add(h);
            Monsters.Add(m);
            return m;
        }

        protected void Put(Actor a, Vector3 feet, Vector3? lookAt = null)
        {
            Vector3 d = (lookAt ?? Map.Centre) - feet;
            a.Teleport(feet, d.x * d.x + d.z * d.z > 0.01f ? Quaternion.LookRotation(new Vector3(d.x, 0, d.z)).eulerAngles.y : 0f);
        }

        /// <summary>The start point furthest from everyone who could shoot you there.</summary>
        protected Vector3 SafeSpot(Actor who)
        {
            Vector3 best = Map.Spawn.position;
            float bestD = -1f;
            foreach (var s in Map.RunnerSpawns)
            {
                float d = 1000f;
                foreach (var a in Actors) if (a != who && a.Alive) d = Mathf.Min(d, (a.Body - s).magnitude);
                d += Random.value * 5f;
                if (d > bestD) { bestD = d; best = s; }
            }
            return best;
        }

        protected Actor Nearest(Vector3 to, System.Predicate<Actor> which)
        {
            Actor best = null;
            float bestD = float.MaxValue;
            foreach (var a in Actors)
            {
                if (!a.Alive || !which(a)) continue;
                float d = (a.Body - to).sqrMagnitude;
                if (d < bestD) { bestD = d; best = a; }
            }
            return best;
        }

        /// <summary>A hunter's hand (or body) on somebody.</summary>
        protected static bool Touches(Actor hunter, Actor prey, float reach = 0.45f)
        {
            Vector3 p = prey.Body;
            Vector3 apart = hunter.Body - p;
            if (Perks.IsMonster(hunter) && Mathf.Abs(apart.y) < 1.7f) apart.y = 0f; // tall ones look down on you, low ones up
            if (apart.sqrMagnitude < 0.6f * 0.6f * (hunter.IsBot ? 2.2f : 1f)) return true;
            return (hunter.LeftHand - p).sqrMagnitude < reach * reach || (hunter.RightHand - p).sqrMagnitude < reach * reach
                || (hunter.LeftHand - prey.Head).sqrMagnitude < reach * reach * 0.7f || (hunter.RightHand - prey.Head).sqrMagnitude < reach * reach * 0.7f;
        }

        protected IEnumerator Later(float seconds, System.Action what) { yield return new WaitForSeconds(seconds); what(); }
        protected static string Clock(float t) => $"{Mathf.CeilToInt(t) / 60}:{Mathf.CeilToInt(t) % 60:00}";
        protected int AliveCount => Actors.Count(a => a.Alive);

        /// <summary>How fast a player is as this monster, compared to a monkey.</summary>
        public static float PaceOf(MonsterKind k) => Mathf.Clamp(Core.Monsters.Get(k).Speed / 3.6f, 0.75f, 1.8f);
    }

    /// <summary>
    /// Walking around: the hub, or any map with nothing going on. In a public room this also runs the votes: twenty seconds to pick
    /// one of four maps, twenty for one of four modes, and all the while the settings board (bots, flashlights): most votes win.
    /// </summary>
    public class FreeRoam : ModeController
    {
        const float Before = 12f; // time to look around first
        LobbyVote _vote;
        readonly RuleVote _rules = new RuleVote();
        float _wait = -1f;

        protected override int Fill => World.Map == "hub" ? G.People.Count + 3 : 0; // a few locals hanging around the hub
        protected override float CountdownTime => 0f;

        protected override void Setup()
        {
            Info.Phase = RoundPhase.None;
            Info.Rules = (byte)G.Rules;
            if (World.Map != "hub") return;
            // Something lives in the mine. It's blind, but it hears a pickaxe a long way off.
            var gnash = SpawnMonster(MonsterKind.Gnash, MineCave.Nest, Caught, false);
            gnash.Route = MineCave.Walk;
            gnash.Undying = true;
            gnash.Cares = a => a.Body.z < -32f && !a.IsBot;
        }

        void Caught(MonsterBot gnash, Actor who)
        {
            Scare(who, MonsterKind.Gnash);
            Blood(who.Body, Vector3.up);
            who.LoseOre();
            who.Teleport(new Vector3(Random.Range(-1.2f, 1.2f), 0, -21.5f), 0f);
            gnash.Rest(14f);
        }

        protected override void OnLeave(Actor a) { _rules.Forget(a.Id.ToString()); if (G.Net.Public) Rules(); }

        void Rules()
        {
            if (G.Net.Public) G.Rules = _rules.Result;
            Info.Rules = (byte)G.Rules;
            Info.Votes = G.Net.Public ? _rules.Text : "";
            Dirty();
        }

        protected override void Tick(float dt)
        {
            if (World.Map != "hub") return;
            if (!G.Net.Public)
            {
                if (_wait < 0f) return;
                // Not a public room any more.
                _wait = -1f;
                _vote = null;
                Info.Phase = RoundPhase.None;
                Info.Stage = 0;
                Info.Options.Clear();
                Info.Goal = "";
                Rules();
                return;
            }
            if (_vote == null)
            {
                if (_wait < 0f) { _wait = Before; Info.Phase = RoundPhase.Vote; Rules(); }
                _wait = Mathf.Max(0f, _wait - dt);
                Info.Time = _wait;
                Info.Goal = $"Public room: the vote starts in {Mathf.CeilToInt(_wait)}";
                if (_wait > 0f) return;
                _vote = new LobbyVote(Rng);
                Count();
                return;
            }
            bool next = _vote.Tick(dt);
            if (_vote.Stage == 3) { G.StartMode(_vote.Mode, _vote.Map); return; }
            Info.Time = _vote.Left;
            Info.Goal = $"VOTE for a {(_vote.Stage == 1 ? "map" : "mode")} on the big screen! {Mathf.CeilToInt(_vote.Left)}";
            if (next) Count();
        }

        void Count()
        {
            Info.Stage = (byte)_vote.Stage;
            Info.Options.Clear();
            foreach (var c in _vote.Vote.Candidates) Info.Options.Add(c + "=" + _vote.Vote.Count(c));
            Dirty();
        }

        public override void Request(Actor who, NetAct a)
        {
            if (a.Kind == ActKind.Vote && _vote != null && _vote.Cast(who.Id.ToString(), a.S)) Count();
            if (a.Kind == ActKind.Rule)
            {
                if (G.Net.Public) _rules.Cast(who.Id.ToString(), a.A, a.B == 1);
                else if (who is LocalActor && a.A >= 0 && a.A < RuleVote.Rules.Length) G.Rules = a.B == 1 ? G.Rules | RuleVote.Rules[a.A] : G.Rules & ~RuleVote.Rules[a.A];
                else who.Hud("The host decides this in their own room", 1.5f);
                Rules();
            }
            if (a.Kind == ActKind.Spawn && who is LocalActor && World.Map == "hub") // the secret room's button
                SpawnMonster(Core.Monsters.Clamp(a.A), Num.U(a.P), (m, t) => { t.Push((t.Body - m.transform.position).normalized * 6f + Vector3.up * 3f); t.Ouch(); });
        }
    }
}
