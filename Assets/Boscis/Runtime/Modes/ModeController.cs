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
    public abstract partial class ModeController : MonoBehaviour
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
        /// <summary>Voted for: nobody comes back. (Not where a match is made of rounds, or where you can't really lose.)</summary>
        bool OneLife
        {
            get
            {
                if (!G.Voted(LobbyRules.OneLife)) return false;
                switch ((GameMode)World.Mode)
                {
                    case GameMode.Sandbox: case GameMode.Duel: case GameMode.Sumo: case GameMode.Siege: case GameMode.OpenWorld: case GameMode.Skiing: case GameMode.Football: case GameMode.Race: return false;
                    default: return true;
                }
            }
        }
        public bool WithBots => World.Mode < 0 || (World.Rules & (ushort)LobbyRules.Bots) != 0;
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
                case GameMode.BeTheMonster: m = w.Map == "backrooms_pipes" ? go.AddComponent<StalkerMode>() : go.AddComponent<BeMonsterMode>(); break;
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
                case GameMode.Football: m = go.AddComponent<FootballMode>(); break;
                case GameMode.Skiing: m = go.AddComponent<SkiMode>(); break;
                case GameMode.Siege: m = go.AddComponent<SiegeMode>(); break;
                case GameMode.Agent: m = go.AddComponent<AgentMode>(); break;
                case GameMode.General: m = go.AddComponent<GeneralMode>(); break;
                case GameMode.War: m = go.AddComponent<WarMode>(); break;
                case GameMode.Helper: m = go.AddComponent<HelperMode>(); break;
                case GameMode.Race: m = go.AddComponent<RaceMode>(); break;
                case GameMode.OpenWorld: m = go.AddComponent<IslandMode>(); break;
                case GameMode.Duel: m = go.AddComponent<DuelMode>(); break;
                case GameMode.GunGame: m = go.AddComponent<GunGameMode>(); break;
                case GameMode.Juggernaut: m = go.AddComponent<JuggernautMode>(); break;
                case GameMode.Band: m = go.AddComponent<BandMode>(); break;
                case GameMode.Wilds: m = go.AddComponent<WildsMode>(); break;
                case GameMode.Royale: m = go.AddComponent<RoyaleMode>(); break;
                case GameMode.Cabin: m = go.AddComponent<CabinMode>(); break;
                case GameMode.Police: m = go.AddComponent<PoliceMode>(); break;
                case GameMode.Pirates: m = go.AddComponent<PirateMode>(); break;
                case GameMode.Ultras: m = go.AddComponent<UltrasMode>(); break;
                case GameMode.CaptureBanana: m = go.AddComponent<CaptureMode>(); break;
                case GameMode.HotPotato: m = go.AddComponent<PotatoMode>(); break;
                case GameMode.Talent: m = go.AddComponent<TalentMode>(); break;
                case GameMode.Snowball: m = go.AddComponent<SnowballMode>(); break;
                case GameMode.Heist: m = go.AddComponent<HeistMode>(); break;
                case GameMode.Sumo: m = go.AddComponent<SumoMode>(); break;
                case GameMode.Parkour: m = go.AddComponent<ParkourMode>(); break;
                case GameMode.BossFight: m = go.AddComponent<BossMode>(); break;
                case GameMode.LastMonkey: m = go.AddComponent<LastMode>(); break;
                case GameMode.Cheated: m = go.AddComponent<CheatedMode>(); break;
                case GameMode.Backrooms: m = go.AddComponent<BackroomsMode>(); break;
                case GameMode.PipeDreams: m = go.AddComponent<PipeMode>(); break;
                case GameMode.Derby: m = go.AddComponent<DerbyMode>(); break;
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
            Fists();
            Films();
            if (Map.Deadly) Fallen();
            if (Map.Tube != null) Zaps(dt);
            Fires();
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
                OnlyBots(dt);
                foreach (var a in Actors) if (a.Mend(dt)) Dirty();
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
            Info.Clock = Map.Lights.Clock;
            G.HearRound(Info);
            G.Net.SendRound(Info);
        }

        /// <summary>The round is over. Winners get more bananas than losers.</summary>
        protected void Finish(string text, System.Predicate<Actor> won, int winner = 40, int loser = 10)
        {
            if (Info.Phase == RoundPhase.Over) return;
            Info.Phase = RoundPhase.Over;
            Info.Time = 8f;
            Info.OnlyBots = false;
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
            // What was broken before they came.
            if (Wrecks.Now != null && !(a is LocalActor)) foreach (var w in Wrecks.Now.Log) G.Net.SendAct(a.Id, w);
            if (!(a is LocalActor)) foreach (var w in WoodWall.Log) G.Net.SendAct(a.Id, w);
            Dirty();
        }
        protected virtual void OnJoin(Actor a) { }

        public virtual void Leave(Actor a)
        {
            Actors.Remove(a);
            _enough.Forget(a.Id.ToString());
            foreach (var t in NetThing.All.Values) if (t != null && t.HeldBy == a.Id) t.LetGo(Vector3.zero);
            OnLeave(a);
            Dirty();
        }
        protected virtual void OnLeave(Actor a) { }

        /// <summary>A request only this mode knows about.</summary>
        public virtual void Request(Actor who, NetAct a) { }

        /// <summary>Everything somebody asks for comes in here first.</summary>
        public void Ask(Actor who, NetAct a)
        {
            if (a.Kind == ActKind.Vote && Info.OnlyBots)
            {
                if (who.IsBot || who.Alive) return;
                _enough.Cast(who.Id.ToString(), a.S == "end");
                Info.Votes = _enough.Text;
                Dirty();
                if (_enough.Passed(People.Count())) Finish("Enough of that!", null, 0, 10);
                return;
            }
            if (a.Kind == ActKind.Smash)
            {
                if (a.B == 2) { var siege = this as SiegeMode; if (siege != null) siege.Nail(who, a.A, (int)a.F); return; }
                var gun = Weapons.Get((WeaponId)a.A);
                if (a.B == 1) { if (gun != null && this is SiegeMode) WoodWall.Hit(Num.U(a.P), 0.14f + gun.Damage * gun.Pellets * 0.004f); return; }
                if (gun != null && Wrecks.Now != null) Wrecks.Now.Hit(Num.U(a.P), Num.U(a.Q), Mathf.Clamp(0.24f + gun.Damage * gun.Pellets * 0.006f, 0.3f, 0.85f));
                return;
            }
            Request(who, a);
        }

        /// <summary>When everybody who's really here is out, may they vote to stop? (Not when the next round's about to start anyway.)</summary>
        protected virtual bool AskEnd => true;
        readonly EndVote _enough = new EndVote();
        float _onlyBots;

        /// <summary>Everybody who's really here is out: do they want to watch the bots, or stop?</summary>
        void OnlyBots(float dt)
        {
            bool dull = AskEnd && Playing && World.Mode >= 0 && Actors.Any(a => a.IsBot && a.Alive) && People.Any() && !People.Any(p => p.Alive);
            _onlyBots = dull ? _onlyBots + dt : 0f;
            bool ask = _onlyBots > 5f; // longer than it takes to come back in the fights where you do
            if (ask == Info.OnlyBots) return;
            Info.OnlyBots = ask;
            _enough.Clear();
            Info.Votes = ask ? _enough.Text : "";
            Dirty();
        }

        // ---------------------------------------------------------------- fighting

        protected virtual bool CanHurt(Actor by, Actor target) => Combat && Playing && by != target;

        /// <param name="slice">A sword at speed: 1 = across, 2 = from top to bottom. It goes through whatever is there.</param>
        /// <summary>Somebody shot somebody (or a monster).</summary>
        public void Hit(Actor by, int targetId, int damage, Vector3 at, WeaponId with, int limb = -1, string holes = null, int slice = 0)
        {
            if (damage <= 0) return;
            var thing = NetThing.Get(targetId);
            var monster = thing != null ? thing.GetComponent<MonsterBot>() : null;
            Vector3 way = by != null ? (at - by.Head).normalized : Vector3.up;
            if (with == WeaponId.Taser) { Zap(by, monster, G.FindActor(targetId)); return; }
            if ((with == WeaponId.IceCream || with == WeaponId.Snowball) && Messed(by, thing, G.FindActor(targetId), at, way, with)) return;
            if (monster != null)
            {
                if (Wet(with)) Bleed(thing, at, -way);
                After(with, by, monster, null, way);
                if (limb == (int)Limb.Head && Bullet(with)) damage = Mathf.RoundToInt(damage * 2.5f);
                if (slice > 0 && Breakable && monster.Sliced(limb, damage, by, way * 2.5f)) { Cuts++; return; }
                monster.Hurt(damage, by, limb, way * Mathf.Min(6f, 1.5f + damage * 0.05f));
                return;
            }
            if (thing != null && (thing.Kind == NetThing.Monster || thing.Kind == NetThing.Corpse))
            {
                if (!Pierce(targetId, with, holes)) Bleed(thing, at, -way);
                var body = thing.GetComponent<Carcass>();
                if (slice > 0 && Breakable && thing.Avatar != null)
                {
                    var cut = Under(thing.Avatar, at, slice);
                    if (thing.Avatar.Has(cut)) { RipBody(by, thing, cut, at); return; }
                }
                if (body != null) body.Shot(slice > 0 ? 9999 : damage, limb, at, way);
                return;
            }
            var target = G.FindActor(targetId);
            if (target == null || target.InFilm) return;
            if (!target.Alive)
            {
                // A dead bot lies there like any other body: it bleeds, it gets holes, and it moves when it's hit.
                var lying = target.IsBot ? ((BotActor)target).Bot.Thing.Body : null;
                if (lying == null) return;
                if (!Pierce(targetId, with, holes)) Blood(at, way);
                if (!lying.isKinematic) lying.AddForceAtPosition(way.normalized * Mathf.Min(12f, damage * 0.25f) * Mathf.Sqrt(lying.mass), at, ForceMode.Impulse);
                return;
            }
            if (!Combat && Playing && by != null && by != target && Perks.IsMonster(target))
            {
                // You can't kill the monster you're running from, but enough hits stop it for a moment.
                Blood(at, at - by.Head);
                target.Pain += damage;
                if (target.Pain >= 60f) { target.Pain = 0f; Perks.StunActor(target, 3f); by.Hud("You stopped it! RUN!", 1.2f); }
                return;
            }
            if (by != null && !CanHurt(by, target)) return;
            if (by != null && by != target && Blocks(target, at, way, with)) { G.Emit(new NetAct { Kind = ActKind.Sound, A = 28, P = Num.N(at) }); damage = Mathf.Max(1, damage / 5); holes = null; }
            bool head = Bullet(with) && by != null && !by.IsBot && !Perks.IsMonster(target) && target.InHead(at);
            if (target.Is(PlayerFlags.Parry))
            {
                // Parry: whatever it was goes straight back.
                G.Emit(new NetAct { Kind = ActKind.Sound, A = 9, P = Num.N(target.Body) });
                target.Hud("PARRY!", 0.8f);
                if (by != null && by != target && !by.Is(PlayerFlags.Parry)) Hurt(target, by, damage);
                return;
            }
            if (!Pierce(targetId, with, holes) && Wet(with)) Blood(at, by != null ? at - by.Head : Vector3.up);
            if (head)
            {
                // One in the head is enough. The big guns don't leave much of it.
                var w = Weapons.Get(with);
                damage = Mathf.Max(damage, target.Hp);
                by.Hud("HEADSHOT", 0.9f);
                if (Filmable(by, target, by.Finisher) == Finisher.None) G.Emit(new NetAct { Kind = ActKind.Fx, A = 12, B = target.Id, F = w != null && (w.Pellets > 1 || w.Damage >= 45) ? 1f : 0f, P = Num.N(target.Head), Q = Num.N(way) });
            }
            bool was = target.Alive;
            BodyPart? off = null;
            if (slice > 0 && by != target && target.Avatar != null && !Perks.IsMonster(target))
            {
                off = Under(target.Avatar, at, slice);
                bool deep = off == BodyPart.Head || off == BodyPart.Half || off == BodyPart.Side;
                // In the Sandbox a sword goes through anybody. In a fight you have to weaken them first; an arm always comes off.
                if (!target.Avatar.Has(off.Value) || deep && !Breakable && target.Hp > damage * 1.6f) off = null;
                else if (deep) damage = Mathf.Max(damage, target.Hp);
            }
            Hurt(by, target, damage);
            After(with, by, null, target, way);
            if (was && off.HasValue && !target.InFilm)
            {
                Cuts++;
                if (target.Avatar.Has(off.Value)) TearOff(target, off.Value, at, way * 1.6f + Vector3.up * 1.6f + Random.insideUnitSphere * 0.5f);
                Blood(at, Vector3.up);
                if (target.IsBot && target.Alive) ((BotActor)target).Bot.Agony();
            }
            else if (was && !target.InFilm && Weapons.Get(with) != null && Weapons.Get(with).Sharp && target.Avatar != null && !Perks.IsMonster(target)) Cut(target, with, at, way);
            var bot = target as BotActor;
            if (bot != null && by != null && !by.IsBot) bot.Bot.Provoke(by, with != WeaponId.None);
        }

        /// <summary>An arrow (or a star) that's on its way gets there a bit later, if they're still about there.</summary>
        public void Lands(Actor by, Actor target, Weapon w, Vector3 at, float seconds)
        {
            Vector3 off = at - target.Body;
            StartCoroutine(Later(seconds, () => { if (!target.Gone && target.Alive && (target.Body + off - at).sqrMagnitude < 0.5f) Hit(by, target.Id, w.Damage, target.Body + off, w.Id); }));
        }

        /// <summary>Something they hold stops it.</summary>
        protected virtual bool Blocks(Actor target, Vector3 at, Vector3 way, WeaponId with) => false;

        /// <summary>For the automatic playtest: how often somebody got ice cream or snow on them.</summary>
        public static int Messes;
        /// <summary>Ice cream or snow: everybody sees it on them. True: that was all it did.</summary>
        protected virtual bool Messed(Actor by, NetThing thing, Actor target, Vector3 at, Vector3 way, WeaponId with)
        {
            if (target != null ? target.InFilm || !target.Alive && !target.IsBot : thing == null) return true;
            Messes++;
            G.Emit(new NetAct { Kind = ActKind.Fx, A = 104, B = target != null ? target.Id : thing.Id, P = Num.N(at), Q = Num.N(way), F = (int)with });
            var bot = target as BotActor;
            if (bot != null && target.Alive) bot.Bot.Say(Line.Ouch, true);
            return false;
        }

        /// <summary>Two wires and a lot of volts: for a few seconds they can only stand there and shake.</summary>
        void Zap(Actor by, MonsterBot beast, Actor target)
        {
            if (by == null || !by.Alive) return;
            if (beast != null) { beast.Stun(2.5f); return; }
            if (target == null || !target.Alive || target.InFilm || !CanZap(by, target) || Time.time < target.StunAt) return;
            Perks.StunActor(target, 3.5f);
            var bot = target as BotActor;
            if (bot != null) bot.Bot.Say(Line.Ouch, true);
            Zapped(by, target);
        }
        protected virtual bool CanZap(Actor by, Actor target) => World.Mode < 0 || Breakable || CanHurt(by, target);
        protected virtual void Zapped(Actor by, Actor target) { }

        /// <summary>A katana takes off whatever it went through; a knife only does that when it finishes somebody.</summary>
        void Cut(Actor who, WeaponId with, Vector3 at, Vector3 way)
        {
            if (with != WeaponId.Katana && who.Alive && (with != WeaponId.Chainsaw || Random.value > 0.35f)) return;
            var part = BodyPart.LeftArm;
            float best = float.MaxValue;
            foreach (var p in who.Alive ? Arms : Pieces)
            {
                if (!who.Avatar.Has(p)) continue;
                float d = (who.Avatar.PartPosition(p) - at).sqrMagnitude;
                if (d < best) { best = d; part = p; }
            }
            if (best > (who.Alive ? 0.09f : 0.6f)) return;
            TearOff(who, part, at, way * 2f + Vector3.up * 2f);
        }
        /// <summary>What the sword is going through: an arm if it's there, otherwise the neck, the waist, or all of them from top to bottom.</summary>
        static BodyPart Under(MonkeyAvatar av, Vector3 at, int slice)
        {
            Vector3 p = av.Body.InverseTransformPoint(at);
            foreach (bool left in new[] { true, false })
            {
                var arm = left ? BodyPart.LeftArm : BodyPart.RightArm;
                var hand = left ? BodyPart.LeftHand : BodyPart.RightHand;
                if (!av.Has(arm)) continue;
                Vector3 a = av.PartPosition(arm), h = av.PartPosition(hand), d = h - a;
                float t = Mathf.Clamp01(Vector3.Dot(at - a, d) / Mathf.Max(0.0001f, d.sqrMagnitude));
                if ((a + d * t - at).magnitude > 0.1f || t < 0.3f && Mathf.Abs(p.x) < 0.17f) continue;
                return t > 0.82f && av.Has(hand) ? hand : arm;
            }
            if (slice == 2 && av.Has(BodyPart.Side)) return BodyPart.Side;
            return p.y > BodySlicer.Neck - 0.05f ? BodyPart.Head : BodyPart.Half;
        }
        static readonly BodyPart[] Arms = { BodyPart.LeftHand, BodyPart.RightHand, BodyPart.LeftArm, BodyPart.RightArm }, Pieces = { BodyPart.LeftArm, BodyPart.RightArm, BodyPart.Head, BodyPart.Half };

        static bool Bullet(WeaponId w) { var x = Weapons.Get(w); return x != null && x.Bullet; }
        static bool Melee(WeaponId w) { var x = Weapons.Get(w); return x != null && x.Melee; }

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
            else if (CanHurt(by, target)) Hurt(by, target, 5);
        }

        /// <summary>The Shockwave ability, or a missile that found its target.</summary>
        public void Slam(Actor by, Vector3 at, bool missile)
        {
            if (!by.Alive || Time.time < by.PerkAt || (at - by.Body).sqrMagnitude > 25f) return;
            by.PerkAt = Time.time + 1f;
            if (missile) G.Emit(new NetAct { Kind = ActKind.Explosion, P = Num.N(at), F = 2.2f });
            Perks.Slam(this, Perks.User.Of(by), at, missile ? 3.2f : 5.5f, missile ? 9f : 11f, !Combat ? 0 : missile ? 55 : 15, missile ? 3f : 2f);
        }

        /// <summary>The Getaway ability: something on two wheels right under you, and it's gone again when the time's up.</summary>
        public void Wheels(Actor who, bool scooter)
        {
            if (!who.Alive || Time.time < who.PerkAt) return;
            float wait = Abilities.Duration(Ability.Getaway);
            who.PerkAt = Time.time + wait;
            var item = scooter ? SpawnItem.Escooter : SpawnItem.Ebike;
            var go = Props.Build(item, who.Feet + Vector3.up * 0.12f, who.HeadRot.eulerAngles.y);
            go.transform.SetParent(GameMap.Loose, true);
            NetThing.Host(go, NetThing.Prop, (byte)item).Body = go.GetComponent<Rigidbody>();
            var car = go.GetComponent<Car>();
            car.Sit(who, true, who.Body);
            G.Emit(new NetAct { Kind = ActKind.Fx, A = 5, P = Num.N(who.Body) });
            StartCoroutine(Later(wait, () =>
            {
                if (car == null) return;
                G.Emit(new NetAct { Kind = ActKind.Fx, A = 5, P = Num.N(car.transform.position + Vector3.up * 0.5f) });
                car.Empty();
                StartCoroutine(Later(0.15f, () => { if (car != null) Destroy(car.gameObject); }));
            }));
        }

        /// <summary>The ability button of somebody who's a monster.</summary>
        protected void UsePerk(Actor who, MonsterKind kind, Vector3 aim, bool held = false)
        {
            if (!who.Alive) return;
            var info = Core.Monsters.Get(kind);
            if (kind == MonsterKind.Statue) { who.Hud("You're faster while nobody looks at you", 1.5f); return; }
            if (Time.time < who.PerkAt) { who.Hud($"{info.Perk} ready in {Mathf.CeilToInt(who.PerkAt - Time.time)}s", 1f); return; }
            if (kind == MonsterKind.BunBun) { Hatch(who); return; }
            if (held && kind == MonsterKind.Hollow && FoldUp(who)) return;
            if (Perks.Use(this, Perks.User.Of(who), kind, aim)) who.PerkAt = Time.time + info.PerkWait;
        }

        /// <summary>Bun-Bun's perk: something else comes out.</summary>
        protected virtual void Hatch(Actor who) { }
        /// <summary>The Hollow becomes a harmless little bunny again. False: not in this mode.</summary>
        protected virtual bool FoldUp(Actor who) => false;
        protected void Burst(Actor who)
        {
            G.Emit(new NetAct { Kind = ActKind.Fx, A = 3, P = Num.N(who.Body) });
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 12, P = Num.N(who.Body) });
        }

        /// <summary>A monster got you: it's the last thing you see.</summary>
        protected void Scare(Actor victim, MonsterKind kind) => G.Emit(new NetAct { Kind = ActKind.Scare, A = 0, B = victim.Id, F = (int)kind });

        /// <summary>The bullet went right through (Holes.Aim says where).</summary>
        bool Pierce(int id, WeaponId with, string holes)
        {
            if (string.IsNullOrEmpty(holes)) return false;
            G.Emit(new NetAct { Kind = ActKind.Fx, A = 10, B = id, F = (int)with, S = holes });
            return true;
        }

        protected void Blood(Vector3 at, Vector3 dir) => G.Emit(new NetAct { Kind = ActKind.Fx, A = 1, P = Num.N(at), Q = Num.N(dir.normalized) });

        protected void Hurt(Actor by, Actor target, int damage)
        {
            if (!target.Alive || target.InFilm || (Mods.Invincible && target is LocalActor)) return;
            if ((target.Does & Doing.Bubble) != 0)
            {
                if (Time.time > target.Pain) { target.Pain = Time.time + 0.15f; G.Emit(new NetAct { Kind = ActKind.Fx, A = 40, P = Num.N(target.Body) }); }
                return;
            }
            target.Hp -= damage;
            target.HurtAt = Time.time;
            if (by != null) target.LastHitBy = by;
            target.Ouch();
            if (target.IsBot && target.Avatar != null) target.Avatar.Flash();
            Dirty();
            if (target.Hp <= 0 && !StartFilm(by, target)) Kill(by, target);
        }

        // ---------------------------------------------------------------- finishers

        /// <summary>Do kills get a film here? (Whoever bought one, and sometimes a bot.)</summary>
        protected virtual bool Finishes => false;
        sealed class Showing { public Actor By, Target; public float Until; }
        readonly List<Showing> _films = new List<Showing>();

        /// <summary>Which film it's going to be when this one kills that one with <paramref name="f"/>; None if there isn't one.</summary>
        Finisher Filmable(Actor by, Actor target, Finisher f)
        {
            if (!Finishes || !Playing || by == null || by == target || !by.Alive || !target.Alive || by.Avatar == null || target.Avatar == null) return Finisher.None;
            if (Perks.IsMonster(by) || Perks.IsMonster(target) || by.IsBot && target.IsBot) return Finisher.None;
            return Finishers.Allowed(f, Time.time, by.FilmRest, by.InFilm, target.InFilm) ? f : Finisher.None;
        }

        /// <summary>That was the last hit: both of them stop where they are, and what happens next is a film.</summary>
        bool StartFilm(Actor by, Actor target)
        {
            var f = by == null ? Finisher.None : by.IsBot ? Random.value < Finishers.BotChance ? Finishers.All[Random.Range(0, Finishers.All.Count)].Id : Finisher.None : by.Finisher;
            f = Filmable(by, target, f);
            if (f == Finisher.None) return false;
            float long_ = Finishers.Get(f).Seconds;
            target.Hp = 1;
            by.InFilm = target.InFilm = true;
            by.FilmRest = Time.time + long_ + Finishers.Rest;
            by.Freeze(true);
            target.Freeze(true);
            _films.Add(new Showing { By = by, Target = target, Until = Time.time + long_ + 0.25f });
            G.Emit(new NetAct { Kind = ActKind.Fx, A = 27, B = (int)f, S = by.Id + "," + target.Id });
            return true;
        }

        void Films()
        {
            for (int i = _films.Count - 1; i >= 0; i--)
            {
                var s = _films[i];
                if (Time.time < s.Until && !s.By.Gone && !s.Target.Gone) continue;
                _films.RemoveAt(i);
                foreach (var a in new[] { s.By, s.Target }) { a.InFilm = false; if (!a.Gone) a.Freeze(false); }
                if (s.Target.Gone || !s.Target.Alive) continue;
                if (s.By.Gone || !Playing) { s.Target.Hp = Mathf.Max(s.Target.Hp, 30); Dirty(); continue; }
                Kill(s.By, s.Target);
            }
        }

        protected void Kill(Actor by, Actor target)
        {
            if (!target.Alive || target.InFilm) return;
            target.Hp = 0;
            Kills++;
            G.Emit(new NetAct { Kind = ActKind.Kill, A = target.Id, B = by != null ? by.Id : -1, P = Num.N(target.Body) });
            target.LastHitBy = by;
            if (!target.IsBot) Carcass.Leave(target, by != null && by != target ? (target.Body - by.Body).normalized * 2.5f : Vector3.up);
            target.Die();
            if (OneLife && Playing) target.Over = true;
            OnKill(by, target);
            if (OneLife && Playing && (People.All(p => p.Over) || Actors.Count > 1 && Actors.Count(p => !p.Over) < 2 && Monsters.Count == 0)) TimeUp();
            Dirty();
        }
        protected virtual void OnKill(Actor by, Actor target) { }

        /// <summary>A fist landed. Without combat it's just a shove.</summary>
        public virtual void Punch(Actor by, int targetId, float power, int limb = -1)
        {
            var thing = NetThing.Get(targetId);
            var monster = thing != null ? thing.GetComponent<MonsterBot>() : null;
            bool strong = by.Is(PlayerFlags.Strength);
            if (monster != null) { monster.Hurt(Mathf.RoundToInt(power * (strong ? 14f : 4f)), by, limb, (monster.transform.position - by.Body).normalized * (strong ? 6f : 2f)); return; }
            var target = G.FindActor(targetId);
            if (target == null || !target.Alive || target.InFilm || target == by || !CanShove(by, target)) return;
            if ((target.Body - by.Body).sqrMagnitude > 9f) return;
            Vector3 dir = target.Body - by.Body;
            dir.y = 0;
            target.Push(dir.normalized * power * (strong ? 2.2f : 0.8f) + Vector3.up * (strong ? 5f : 1.6f));
            // A bot that hits back means it, also where nobody's supposed to fight.
            if (Combat || by.IsBot && CanHurt(by, target)) Hit(by, targetId, Mathf.RoundToInt(power * (strong ? 12f : 4f)), target.Body, WeaponId.None);
            else if (target.IsBot) { ((BotActor)target).Bot.Scare(); ((BotActor)target).Bot.Threat = by.Body; ((BotActor)target).Bot.Provoke(by, false); }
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
                if (m != null && !m.Dead && car.Hits(m.Thing.Id, m.transform.position + Vector3.up * 0.7f, vel)) { Bleed(m.Thing, m.transform.position + Vector3.up, vel); m.Hurt(Mathf.RoundToInt(speed * 8f), by, Any(m.Thing), vel * 0.6f + Vector3.up * 2f); }
        }

        /// <summary>A plane that hit something: fire and a bang for whoever stands there. Buildings don't care about planes, ever.</summary>
        public void Fireball(Vector3 at) => Boom(null, at, 70, 4f);
        /// <summary>A building came down (Wrecks): whoever was in it, or right under the wall, is hurt.</summary>
        public void Buried(Bounds house)
        {
            house.Expand(new Vector3(1.6f, 0f, 1.6f));
            foreach (var a in Actors.ToList())
                if (a.Alive && Time.time > a.ClearUntil && house.Contains(a.Body) && a.Body.y < house.min.y + 5f) Hit(null, a.Id, 70, a.Body, WeaponId.Launcher);
        }

        /// <summary>A big one, out of a bomber.</summary>
        public void Bombed(Actor by, Vector3 at) => Boom(by, at, 110, 7f);
        /// <summary>For the automatic playtest: how many explosions there were.</summary>
        public static int Booms, Kills, Cuts;

        static readonly Collider[] Near = new Collider[64];
        public void Explode(Actor by, Vector3 at, Weapon w, float delay) { if (w != null && w.Splash > 0f) StartCoroutine(ExplodeSoon(by, at, w.Damage, w.Splash, delay)); }

        IEnumerator ExplodeSoon(Actor by, Vector3 at, int damage, float radius, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            Boom(by, at, damage, radius);
        }

        /// <summary>Something on the map blew up by itself.</summary>
        public void Blast(Vector3 at, int damage, float radius) => Boom(null, at, damage, radius);

        protected void Boom(Actor by, Vector3 at, int damage, float radius)
        {
            G.Emit(new NetAct { Kind = ActKind.Explosion, P = Num.N(at), F = radius });
            Booms++;
            Gizmo.Blown(at, radius);
            if (WoodWall.All.Count > 0) WoodWall.Hit(at, radius);
            if (Wrecks.Now != null) Wrecks.Now.Hit(at, Vector3.zero, Mathf.Clamp(radius * 0.62f, 1.2f, 4.5f));
            foreach (var a in Actors.ToList())
            {
                float d = Vector3.Distance(a.Body, at);
                if (!a.Alive || d > radius || Time.time < a.ClearUntil || Physics.Linecast(at + Vector3.up * 0.2f, a.Body, Layers.WorldMask, QueryTriggerInteraction.Ignore) && d > 1f) continue;
                a.Push((a.Body - at).normalized * 7f * (1f - d / radius) + Vector3.up * 4f);
                Hit(by, a.Id, Mathf.RoundToInt(damage * (1f - 0.75f * d / radius)), a.Body, WeaponId.Launcher);
                // Right on top of it: they're all over the place.
                if (!a.Alive && d < radius * 0.62f) Apart(a, (a.Body - at).normalized * 6f, d < radius * 0.35f ? 4 : 2);
            }
            foreach (var m in Monsters.ToList())
                if (m != null && !m.Dead && Vector3.Distance(m.transform.position + Vector3.up, at) < radius + 0.6f)
                {
                    var t = m.Thing;
                    float near = Mathf.Clamp01(1.3f - Vector3.Distance(m.transform.position + Vector3.up, at) / (radius + 0.6f));
                    m.Hurt(damage, by, Any(t), (t.Centre - at).normalized * 6f * near + Vector3.up * 3f);
                    if (m.Dead && !Limbs.Stony(t.Beast)) Carcass.Blast(t, at, near * 0.7f);
                }
            foreach (var t in NetThing.All.Values.ToList()) // bodies that were lying there already
                if (t != null && !t.Puppet && t.Kind == NetThing.Monster && t.Limp && t.Body != null && Vector3.Distance(t.Centre, at) < radius) Carcass.Blast(t, at, 0.6f * (1f - Vector3.Distance(t.Centre, at) / radius));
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
            if (LimbPart.Is(part)) { RipBeast(by, NetThing.Get(targetId), LimbPart.LimbOf(part), at); return; }
            var dead = NetThing.Get(targetId);
            if (dead != null && dead.Kind == NetThing.Corpse) { RipBody(by, dead, part, at); return; }
            var target = G.FindActor(targetId);
            if (target == null || target.InFilm || by.InFilm || !by.Alive || !target.Alive && !target.IsBot || target.Avatar == null || !target.Avatar.Has(part)) return;
            bool beast = Hunts(by);
            if ((by.Body - target.Body).sqrMagnitude > 16f || !CanRip(by, target)) return;
            if (part == BodyPart.Half && Random.value < 0.5f && by.IsBot && target.Avatar.Has(BodyPart.Side)) part = BodyPart.Side;
            bool big = part == BodyPart.Head || part == BodyPart.Half || part == BodyPart.Side;
            bool deadly = Combat || Mortal || beast;
            if (big)
            {
                if (by == target) return;
                if (!deadly && World.Mode >= 0) { by.Hud("Only noses, hands and arms come off in this mode", 1.5f); return; }
                if (Combat && !beast && target.Alive && (!CanHurt(by, target) || target.Hp > target.MaxHp * 0.4f)) { by.Hud(CanHurt(by, target) ? "Too strong! Hurt them first" : "They're on your side!", 1.2f); return; }
            }
            if ((at - target.Body).sqrMagnitude > 9f) at = target.Body;
            if (by != target) target.LastHitBy = by;
            TearOff(target, part, at, (by.Body - target.Body).normalized * 1.5f + Vector3.up * 1.5f);
            if (target.IsBot && !big) ((BotActor)target).Bot.Agony();
            if (target.IsBot) { ((BotActor)target).Bot.Scare(); ((BotActor)target).Bot.Threat = by.Body; if (!big) ((BotActor)target).Bot.Provoke(by, true); }
            else G.Emit(new NetAct { Kind = ActKind.Sound, A = 11, P = Num.N(target.Head) });
            if (part == BodyPart.Nose && by != target) by.Quest(QuestKind.RipNoses);
            if (!big || !target.Alive) return;
            target.Hp = 0;
            Kill(by, target);
        }

        /// <summary>Somebody hit a wall (or the floor) at speed. Fast enough and there isn't much left of them.</summary>
        public void Splat(NetThing t, Vector3 at, Vector3 normal, float speed, bool thrown)
        {
            bool much = thrown && speed > 8.5f;
            G.Emit(new NetAct { Kind = ActKind.Fx, A = 14, P = Num.N(at), Q = Num.N(normal), F = much ? speed : speed * 0.5f });
            var bot = t.GetComponent<RunnerBot>();
            if (bot == null || !bot.Actor.Alive || !Mortal && !Combat) return;
            if (!much) { bot.Say(Line.Ouch); return; }
            Apart(bot.Actor, normal * 2.5f, speed > 13f ? 3 : speed > 10.5f ? 2 : 1);
            Kill(bot.Actor.LastHitBy, bot.Actor);
        }

        /// <summary>This many pieces fly off somebody.</summary>
        void Apart(Actor who, Vector3 fling, int pieces)
        {
            if (who.Avatar == null || who.InFilm || Perks.IsMonster(who)) return;
            var parts = new List<BodyPart> { BodyPart.LeftArm, BodyPart.RightArm, BodyPart.Head, BodyPart.Half, BodyPart.Nose };
            for (; pieces > 0 && parts.Count > 0; pieces--)
            {
                var p = parts[Random.Range(0, parts.Count)];
                parts.Remove(p);
                if (who.Avatar.Has(p)) TearOff(who, p, who.Avatar.PartPosition(p), fling + Random.insideUnitSphere * 3f + Vector3.up * Random.Range(1f, 4f));
            }
        }

        void TearOff(Actor target, BodyPart part, Vector3 hand, Vector3 fling)
        {
            var avatar = target.Avatar;
            var colour = avatar.Fur.GetColor("_BaseColor");
            bool handless = part == BodyPart.LeftArm && !avatar.Has(BodyPart.LeftHand) || part == BodyPart.RightArm && !avatar.Has(BodyPart.RightHand);
            Vector3 where = avatar.PartPosition(part);
            var turn = avatar.Body.rotation;
            G.Emit(new NetAct { Kind = ActKind.Ripped, A = target.Id, B = (int)part });
            Off(part, handless, colour, hand, where, turn, fling);
        }

        // ---------------------------------------------------------------- people in a monster's hands

        /// <summary>A player who's a monster that catches people. (A bunny doesn't, until it hatches.)</summary>
        static bool Hunts(Actor a) => Perks.IsMonster(a) && a.Alive && a.Look != 1 + (int)MonsterKind.BunBun;

        /// <summary>A monster closes its fist around somebody. They can't get away any more; what happens next is up to its other hand.</summary>
        public virtual void Seize(Actor by, Actor target, bool left, Vector3 at)
        {
            if (target == null || target.InFilm || target == by || !(Hunts(by) || target.IsBot && !by.IsBot && (World.Mode < 0 || Breakable)) || !target.Alive || target.Unseen || Perks.IsMonster(target) || Info.Phase == RoundPhase.Countdown || Info.Phase == RoundPhase.Over) return;
            if (Time.time < by.StunAt - 2.5f || (at - target.Body).sqrMagnitude > 9f || (at - by.Body).sqrMagnitude > 12f) return;
            var bot = target as BotActor;
            if (bot != null)
            {
                if (bot.Bot.Thing.HeldBy >= 0) return;
                bot.LastHitBy = by;
                bot.Bot.Seized();
                bot.Bot.Thing.PickUp(by.Id, left, at, left ? by.LeftRot : by.RightRot);
            }
            else
            {
                if (target.Seizer != null) return;
                target.Seizer = by;
                target.SeizedAt = Time.time;
                target.Seize(by, left, Vector3.zero);
                Scare(target, (MonsterKind)(by.Look - 1));
            }
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 12, P = Num.N(target.Head) });
            if (by.Look == 1 + (int)MonsterKind.Bacteria) G.Emit(new NetAct { Kind = ActKind.Fx, A = 2, P = Num.N(target.Body) }); // right through
        }

        /// <summary>It opens its hand again.</summary>
        public void Free(Actor by, Actor target, Vector3 push)
        {
            if (target == null || target.Seizer == null || by != null && target.Seizer != by) return;
            target.Seizer = null;
            target.Seize(null, false, Vector3.ClampMagnitude(push, 14f));
        }

        const float Slippery = 14f;
        void Fists()
        {
            foreach (var a in Actors)
            {
                var by = a.Seizer;
                if (by == null) continue;
                if (by.Gone || !Hunts(by) || !a.Alive || Time.time < by.StunAt - 2.5f || Info.Phase == RoundPhase.Over) Free(null, a, Vector3.up * 2f);
                else if (Time.time - a.SeizedAt > Slippery) { Free(null, a, (a.Body - by.Body).normalized * 7f + Vector3.up * 3f); a.Hud("You wriggled loose! RUN!", 1.5f); }
            }
        }

        /// <summary>A map high up: whoever comes down is dead. In a mode where nobody dies they're back on top after a moment.</summary>
        void Fallen()
        {
            for (int i = Actors.Count - 1; i >= 0; i--)
            {
                var a = Actors[i];
                if (!a.Alive || a.Gone || a.InFilm || a.Body.y > Map.FallY + 0.4f || Info.Phase == RoundPhase.Over) continue;
                Kill(a.LastHitBy != null && Time.time < a.HurtAt + 6f ? a.LastHitBy : null, a);
                if (Combat || Mortal) continue;
                Returns(a, 4f);
            }
            foreach (var m in Monsters.ToArray())
                if (m.transform.position.y < Map.FallY && !m.Dead) m.Place(Map.MonsterSpawns[Random.Range(0, Map.MonsterSpawns.Count)]);
        }

        /// <summary>No arms left, and nobody to help.</summary>
        public void BledOut(Actor who) { if (who.Alive) Kill(who.LastHitBy, who); }

        /// <summary>A monster with nobody playing it got its hands on somebody: it does the same as you would, only faster.</summary>
        protected void Maul(MonsterBot m, Actor target)
        {
            var av = target.Avatar;
            if (av == null || !target.Alive) return;
            var parts = Random.value < 0.35f ? new[] { BodyPart.Side } : Random.value < 0.3f ? new[] { BodyPart.Half, BodyPart.LeftArm } : Random.value < 0.6f ? new[] { BodyPart.Head, BodyPart.RightArm } : new[] { BodyPart.LeftArm, BodyPart.RightArm, BodyPart.Head };
            Vector3 way = (target.Body - m.transform.position).normalized;
            foreach (var p in parts)
                if (av.Has(p)) TearOff(target, p, av.PartPosition(p), way * Random.Range(1f, 3.5f) + Vector3.up * Random.Range(2f, 3.5f) + Random.insideUnitSphere * 1.5f);
            Kill(null, target);
        }

        /// <summary>The part that came off a monkey, as a thing of its own.</summary>
        void Off(BodyPart part, bool handless, Color colour, Vector3 hand, Vector3 where, Quaternion turn, Vector3 fling)
        {
            switch (part)
            {
                case BodyPart.Nose: Shed(Props.Piece.Nose, colour, hand, Random.rotation, fling); break;
                case BodyPart.Head: Shed(Props.Piece.Head, colour, where + turn * Vector3.up * 0.17f, turn, fling + Vector3.up); break;
                case BodyPart.Half: Shed(Props.Piece.Bottom, colour, where + turn * Vector3.down * 0.12f, turn, fling); break;
                case BodyPart.Side: Shed(Props.Piece.Side, colour, where + turn * Vector3.right * 0.06f, turn, fling + turn * Vector3.right * 2f); break;
                case BodyPart.LeftHand:
                case BodyPart.RightHand: Shed(Props.Piece.Hand, colour, hand, Random.rotation, fling); break;
                case BodyPart.LeftArm:
                case BodyPart.RightArm: Shed(handless ? Props.Piece.Stump : Props.Piece.Arm, colour, hand, Random.rotation, fling); break;
                default: Shed(Props.FingerVariant(colour), hand, Random.rotation, fling); break;
            }
        }

        // ---------------------------------------------------------------- taking monsters apart

        /// <summary>Somebody pulls on a monster. Arms and legs come off a living one too, the head and the belly only when it's had enough.</summary>
        void RipBeast(Actor by, NetThing t, Limb l, Vector3 at)
        {
            if (t == null || t.Kind != NetThing.Monster || t.Look == null || !by.Alive || (at - by.Body).sqrMagnitude > 12f || (at - t.Centre).sqrMagnitude > 25f) return;
            if (!Breakable) return;
            var m = t.GetComponent<MonsterBot>();
            bool alive = m != null && !m.Dead;
            Vector3 pull = (by.Body - at).normalized * 1.2f + Vector3.up * 1.2f;
            if (t.Beast == MonsterKind.Swarm)
            {
                if (!alive) return;
                m.Hurt(Mathf.CeilToInt(m.FullHp / (float)Limbs.Bugs), by);
                Shed(Limbs.Piece(MonsterKind.Swarm, Limb.Body), at, Random.rotation, pull);
                return;
            }
            if (!t.Look.Has(l)) return;
            if (!alive) { Sever(t, l, at, pull); return; }
            if (Limbs.Deadly(t.Beast, l) && !m.Weak) { by.Hud("Too strong! Take its arms and legs first", 1.4f); return; }
            m.Torn(l, by, at, pull);
        }

        /// <summary>A dead monkey comes apart like a living one.</summary>
        void RipBody(Actor by, NetThing t, BodyPart part, Vector3 at)
        {
            var av = t.Avatar;
            if (av == null || !av.Has(part) || !by.Alive || (at - by.Body).sqrMagnitude > 12f) return;
            bool handless = part == BodyPart.LeftArm && !av.Has(BodyPart.LeftHand) || part == BodyPart.RightArm && !av.Has(BodyPart.RightHand);
            Vector3 where = av.PartPosition(part);
            var turn = av.Body.rotation;
            G.Emit(new NetAct { Kind = ActKind.Ripped, A = t.Id, B = (int)part });
            if (!FingerPart.Is(part)) t.Missing |= (byte)(1 << (int)part);
            t.Hurry();
            Off(part, handless, av.Fur.GetColor("_BaseColor"), at, where, turn, (by.Body - at).normalized * 1.5f + Vector3.up * 1.5f);
        }

        /// <summary>
        /// This limb comes off that monster, dead or alive: everybody sees it, and the limb is a thing of its own from now on.
        /// <paramref name="hand"/>: whose hand it ends up in; otherwise it starts where it was.
        /// </summary>
        public void Sever(NetThing t, Limb l, Vector3? hand, Vector3 push, bool show = true)
        {
            var kind = t.Beast;
            Vector3 at, way;
            Quaternion turn;
            if (kind == MonsterKind.Mimic) t.Look.Where(l, out at, out way, out turn); else MonsterPiece.Place(kind, l, t.Look, out at, out turn);
            if (show)
            {
                t.Change(Limbs.Pack(kind, Limbs.LostOf(t.Variant) | Limbs.Bit(l)));
                G.Emit(new NetAct { Kind = ActKind.Ripped, A = t.Id, B = (int)LimbPart.Of(l) });
            }
            if (hand.HasValue && MonsterPiece.Big(kind, l) == false) at = hand.Value;
            if (kind != MonsterKind.Mimic) { Shed(Limbs.Piece(kind, l), at, turn, push); return; }
            Shed(l == Limb.Head ? Props.Piece.Head : l == Limb.Body ? Props.Piece.Bottom : Props.Piece.Arm, t.Look.Monkey.Fur.GetColor("_BaseColor"), at, turn, push);
        }

        /// <summary>Blood, or whatever else comes out of this one.</summary>
        void Bleed(NetThing t, Vector3 at, Vector3 dir) => G.Emit(new NetAct { Kind = ActKind.Fx, A = 9, B = t.Id, P = Num.N(at), Q = Num.N(dir.normalized) });

        /// <summary>One of the limbs it still has.</summary>
        static int Any(NetThing t)
        {
            var left = Limbs.Has(t.Beast).Where(l => l != Limb.Body && l != Limb.Head && t.Look.Has(l)).ToList();
            return left.Count == 0 ? -1 : (int)left[Random.Range(0, left.Count)];
        }

        /// <summary>That one's dead. Another one comes out of wherever they come from.</summary>
        public void Again(MonsterBot dead)
        {
            var kind = dead.Kind;
            Vector3 from = Map.MonsterSpawns.Count > 0 ? Map.MonsterSpawns.OrderByDescending(s => (s - dead.transform.position).sqrMagnitude).First() : dead.transform.position;
            if (dead.Route != null) from = dead.Route[0];
            StartCoroutine(Later(Random.Range(25f, 35f), () =>
            {
                if (Info.Phase == RoundPhase.Over) return;
                var m = MonsterBot.Spawn(kind, from);
                m.TakeOver(dead);
                Monsters.Add(m);
                G.Emit(new NetAct { Kind = ActKind.Sound, A = 19, P = Num.N(from + Vector3.up) });
            }));
        }

        readonly Queue<NetThing> _shed = new Queue<NetThing>();
        const int MostParts = 26;

        void Shed(Props.Piece piece, Color colour, Vector3 at, Quaternion turn, Vector3 speed) => Shed(Props.PartVariant(piece, colour), at, turn, speed);

        void Shed(ushort variant, Vector3 at, Quaternion turn, Vector3 speed)
        {
            var go = Props.BuildPart(variant, at, turn);
            go.transform.SetParent(GameMap.Loose, true);
            var t = NetThing.Host(go, NetThing.Part, variant);
            t.Body = go.GetComponent<Rigidbody>();
            t.Body.linearVelocity = speed;
            t.Body.angularVelocity = Random.insideUnitSphere * 3f;
            t.Expires = Time.time + 90f;
            _shed.Enqueue(t);
            for (int i = _shed.Count - MostParts; i > 0; i--)
            {
                var old = _shed.Dequeue();
                if (old == null) continue;
                if (old.HeldBy >= 0) _shed.Enqueue(old); else Destroy(old.gameObject);
            }
        }
        /// <summary>Something loose comes out of somebody's slot, into their hand (Grabber.Expect).</summary>
        public void Unstow(Actor who, PocketKind kind, ushort variant, Vector3 at)
        {
            if ((at - who.Body).sqrMagnitude > 9f) at = who.Body;
            if (kind == PocketKind.Part && Props.FitsPart(variant)) { Shed(variant, at, Random.rotation, Vector3.zero); return; }
            if (kind != PocketKind.Prop || !System.Enum.IsDefined(typeof(SpawnItem), (byte)variant) || !Props.FitsProp((SpawnItem)variant)) return;
            var go = Props.Build((SpawnItem)variant, at, who.HeadRot.eulerAngles.y);
            go.transform.SetParent(GameMap.Loose, true);
            NetThing.Host(go, NetThing.Prop, variant).Body = go.GetComponent<Rigidbody>();
        }

        protected virtual bool CanRip(Actor by, Actor target) => true;
        protected virtual bool CanShove(Actor by, Actor target) => true;
        /// <summary>Do bots hit back here? (Voted for in the lobby. Where everybody's fighting already they do anyway.)</summary>
        public bool FightBack => !Combat && ((World.Mode < 0 ? Info.Rules : World.Rules) & (ushort)LobbyRules.FightBack) != 0;
        /// <summary>Is this a round where bots have something better to do than mind their own business?</summary>
        public virtual bool AtWar => Combat && World.Mode >= 0;
        /// <summary>Monsters come apart too: you can shoot and tear limbs off them. Only in the Sandbox.</summary>
        public virtual bool Breakable => false;
        /// <summary>Losing your head or your bottom half kills you here, even though it isn't a fight (Sandbox).</summary>
        protected virtual bool Mortal => false;

        // ---------------------------------------------------------------- helpers

        protected IEnumerable<Actor> People => Actors.Where(a => !a.IsBot);
        protected Vector3 Round(Vector3 at, float far)
        {
            Vector3 p;
            for (int i = 0; i < 8; i++)
                if (GameMap.NavPoint(at + Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward * Random.Range(far * 0.4f, far), 1.5f, out p) && Mathf.Abs(p.y - at.y) < 2f) return p;
            return at;
        }
        public IEnumerable<RunnerBot> BotsHere => Bots;
        public IEnumerable<RunnerBot> Bots => Actors.OfType<BotActor>().Where(b => !b.Gone).Select(b => b.Bot);
        protected List<T> Shuffled<T>(IEnumerable<T> list) => list.OrderBy(_ => Rng.Next()).ToList();

        protected BotActor SpawnBot(Vector3 at)
        {
            var b = RunnerBot.Spawn(at, _look++ % 200).Actor;
            Actors.Add(b);
            return b;
        }

        /// <summary>One in uniform: the number says what it wears (BotLook).</summary>
        protected RunnerBot SpawnAs(Vector3 at, int look, WeaponId gun)
        {
            var b = RunnerBot.Spawn(at, look);
            Actors.Add(b.Actor);
            b.Weapon = b.Actor.Weapon = gun;
            b.Tough = true;
            return b;
        }

        /// <summary>One more monkey who only wants to be somewhere (people at a bus stop), and taking one away again.</summary>
        public RunnerBot Extra(Vector3 at) => SpawnBot(at).Bot;
        public void Dismiss(RunnerBot b, float after) => StartCoroutine(Later(after, () => { if (b == null) return; Actors.Remove(b.Actor); Destroy(b.gameObject); }));
        /// <summary>Somebody drove a passenger to another stop: their n-th.</summary>
        public virtual void BroughtByBus(Actor who, int n) { }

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

        /// <summary>Voted for: two monsters. The other one is somebody else, and comes from somewhere else.</summary>
        protected void Second(MonsterBot first, System.Action<MonsterBot, Actor> touch, bool knowsAll = true)
        {
            if (!G.Voted(LobbyRules.Double)) return;
            var kind = first.Kind;
            for (int i = 0; i < 8 && kind == first.Kind; i++) kind = Core.Monsters.ForBlackout(Rng);
            Vector3 at = Map.MonsterSpawns[0];
            foreach (var s in Map.MonsterSpawns) if ((s - first.transform.position).sqrMagnitude > (at - first.transform.position).sqrMagnitude) at = s;
            var m = SpawnMonster(kind, at, touch, knowsAll);
            m.Frozen = m.Undying = true;
            m.Sight = first.Sight;
        }

        /// <summary>It's just not there any more.</summary>
        protected void Remove(MonsterBot m)
        {
            if (m == null) return;
            Monsters.Remove(m);
            Destroy(m.gameObject);
        }

        /// <summary>For the playtest: one that just stands there.</summary>
        public void DevBeast(MonsterKind kind, Vector3 at, float yaw)
        {
            var m = SpawnMonster(kind, at, (x, a) => { }, false);
            m.Frozen = true;
            m.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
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
        /// <summary>A player who's this monster. (How fast it is by itself, when a bot plays it, is in Core/Catalog.)</summary>
        public static float PaceOf(MonsterKind k) => LocomotionMath.Pace(MonsterBody.Of(k).Size);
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

        // No head, no monkey. Players can only do that to each other when most people want it.
        protected override bool Mortal => true;
        bool Friendly(Actor by, Actor target) => by != target && !by.IsBot && !target.IsBot && (G.Rules & LobbyRules.Pvp) == 0;
        protected override bool CanRip(Actor by, Actor target) { if (!Friendly(by, target)) return true; by.Hud("PvP is off in the lobby", 1.2f); return false; }
        protected override bool CanShove(Actor by, Actor target) => !Friendly(by, target);
        protected override bool CanHurt(Actor by, Actor target) => by != target && (by.IsBot || target.IsBot);

        protected override void OnKill(Actor by, Actor target) => StartCoroutine(Later(target.IsBot ? 12f : 3f, () =>
        {
            if (target.Gone || target.Alive) return;
            target.Revive();
            if (target.IsBot) return; // gets up where it was lying
            target.Teleport(Map.Spawn.position, Map.Spawn.rotation.eulerAngles.y);
        }));

        protected override void Setup()
        {
            Info.Phase = RoundPhase.None;
            Info.Rules = (ushort)G.Rules;
            if (World.Map != "hub") return;
            // Two of them are out shopping.
            for (int i = 0; i < 2; i++) SpawnBot(HubMap.Mall + new Vector3(i * 4f - 6f, 0, -4f));
            // Something lives in the mine, and it hears a pickaxe a long way off.
            var gnash = SpawnMonster(MonsterKind.Gnash, MineCave.Nest, Caught, false);
            gnash.Route = MineCave.Walk;
            gnash.Undying = true;
            gnash.Pace = 0.78f; // you've got your hands full of pickaxe
            gnash.Cares = a => a.Body.z < -32f && !a.IsBot;
        }

        static readonly Vector3[] BallHomes = { new Vector3(11.6f, 0.05f, 6.9f), new Vector3(-32.6f, 1.0f, -8.6f) };
        readonly NetThing[] _balls = new NetThing[BallHomes.Length];
        float _ballCheck;

        /// <summary>The balls by the hoops, in the hall and in the arcade. Gone down the mine or into the shop for good? Then there's another one.</summary>
        void Ball(float dt)
        {
            _ballCheck -= dt;
            if (_ballCheck > 0f) return;
            _ballCheck = 5f;
            for (int i = 0; i < BallHomes.Length; i++)
            {
                var b = _balls[i];
                if (b != null && (b.HeldBy >= 0 || b.transform.position.y > -2f && (b.transform.position - BallHomes[i]).sqrMagnitude < 22f * 22f)) continue;
                if (b != null) Object.Destroy(b.gameObject);
                var go = Props.Build(SpawnItem.Ball, BallHomes[i], 0f);
                go.transform.SetParent(GameMap.Loose, true);
                _balls[i] = b = NetThing.Host(go, NetThing.Prop, (ushort)SpawnItem.Ball);
                b.Body = go.GetComponent<Rigidbody>();
            }
        }

        void Caught(MonsterBot by, Actor who)
        {
            Scare(who, by.Kind);
            Blood(who.Body, Vector3.up);
            who.LoseOre(by.Kind);
            var cave = CaveZone.At(who.Body);
            if (cave == null) who.Teleport(new Vector3(Random.Range(-1.2f, 1.2f), 0, -21.5f), 0f);
            else { var door = HubMap.Before(cave); who.Teleport(door.position, door.rotation.eulerAngles.y); }
            by.Rest(14f);
        }

        bool _gone;
        readonly bool[] _awake = new bool[4];
        float _caves;

        /// <summary>What lives in the deep caves only comes out when somebody's there for the first time.</summary>
        void Wake(float dt)
        {
            _caves -= dt;
            if (_caves > 0f) return;
            _caves = 0.7f;
            var hub = Map as HubMap;
            if (hub == null || hub.Under == null) return;
            foreach (var z in CaveZone.All)
            {
                if (_awake[z.Depth - 1] || !hub.Under.Ready(z.Depth) || !Actors.Any(a => !a.IsBot && CaveZone.At(a.Body) == z)) continue;
                _awake[z.Depth - 1] = true;
                var cave = z;
                var m = SpawnMonster(z.Lives, z.Nest, Caught, false);
                m.Route = z.Walk;
                m.Undying = true;
                m.Pace = 0.8f;
                m.Cares = a => !a.IsBot && CaveZone.At(a.Body) == cave && (a.Body - HubMap.Before(cave).position).sqrMagnitude > 16f;
            }
        }

        protected override void OnLeave(Actor a) { _rules.Forget(a.Id.ToString()); if (G.Net.Public) Rules(); }

        void Rules()
        {
            if (G.Net.Public) G.Rules = _rules.Result;
            Info.Rules = (ushort)G.Rules;
            Info.Votes = G.Net.Public ? _rules.Text : "";
            Dirty();
        }

        protected override void Tick(float dt)
        {
            if (World.Map != "hub") return;
            Ball(dt);
            Wake(dt);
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
            if (_vote.Stage == 3) { if (!_gone) G.Travel(_vote.Mode, _vote.Map); _gone = true; return; }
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
