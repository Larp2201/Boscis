using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// Somebody taking part: you, another player or a bot. Modes only ever talk to actors, so every mode is written once
    /// and works alone, with bots and online. Exists on the host (or your own machine when you play alone).
    /// </summary>
    public abstract class Actor
    {
        public int Id { get; protected set; }
        public virtual string Name { get; set; } = "";
        public byte Team;
        public ActorFlags Flags;
        public int Hp = 100, MaxHp = 100, Score;
        public byte Look;
        /// <summary>Whatever the mode wants to remember about them.</summary>
        public Piece Piece;
        public Square Square;
        public float Timer;
        /// <summary>When their monster's perk is ready again, and when a laser can stun them again.</summary>
        public float PerkAt, StunAt, Pain;
        /// <summary>When something last hurt them; after a few seconds of peace they get better by themselves.</summary>
        public float HurtAt;
        float _better;
        /// <summary>Returns true when there's a new number to show.</summary>
        public bool Mend(float dt)
        {
            if (!Alive || Hp >= MaxHp || Time.time < HurtAt + 3.5f) { _better = 0f; return false; }
            _better += dt * MaxHp * 0.16f;
            int n = (int)_better;
            if (n < 1) return false;
            _better -= n;
            Hp = Mathf.Min(MaxHp, Hp + n);
            return true;
        }
        public WeaponId Weapon;
        public Actor LastHitBy;
        /// <summary>The monster that has this player in its fist, and since when. (Bots are things: NetThing.HeldBy.)</summary>
        public Actor Seizer;
        public float SeizedAt;
        /// <summary>Just thrown clear of a crash: that fire isn't for them.</summary>
        public float ClearUntil;
        /// <summary>The PvP ability and the monster they picked in the hub.</summary>
        public virtual Ability Skill { get; set; }
        public virtual MonsterKind Monster { get; set; }
        /// <summary>The finisher they bought and picked.</summary>
        public virtual Finisher Finisher { get; set; }
        /// <summary>In a film: nobody can touch them, and they can't touch anybody. And when their next one may start.</summary>
        public bool InFilm;
        public float FilmRest;

        public abstract bool IsBot { get; }
        public virtual bool Gone => false;
        public bool Alive => (Flags & ActorFlags.Dead) == 0 && !Gone;
        public abstract Vector3 Head { get; }
        public abstract Quaternion HeadRot { get; }
        public abstract Vector3 LeftHand { get; }
        public abstract Vector3 RightHand { get; }
        public abstract Quaternion LeftRot { get; }
        public abstract Quaternion RightRot { get; }
        public abstract PlayerFlags State { get; }
        /// <summary>Head torch, jet, suit...</summary>
        public virtual Doing Does => Doing.None;
        /// <summary>Ghosts: monsters and bots look straight through them.</summary>
        public bool Unseen => (Does & Doing.Ghost) != 0 || Time.time < DecoyUntil;
        /// <summary>Everybody is running after their clone.</summary>
        public float DecoyUntil;
        public abstract MonkeyAvatar Avatar { get; }
        public Vector3 Forward => HeadRot * Vector3.forward;
        public Vector3 Body => Head + Vector3.down * 0.32f;
        /// <summary>The floor under them.</summary>
        public Vector3 Feet
        {
            get
            {
                RaycastHit hit;
                return Physics.Raycast(Head, Vector3.down, out hit, 3f, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? hit.point : Head + Vector3.down * 0.9f;
            }
        }
        public bool Has(ActorFlags f) => (Flags & f) != 0;
        public bool Is(PlayerFlags f) => (State & f) != 0;
        /// <summary>Is this spot on their head? (A monkey's: its body starts right under its chin.)</summary>
        public bool InHead(Vector3 at) { Vector3 d = at - Head; return d.y > -0.13f && d.y < 0.3f && d.x * d.x + d.z * d.z < 0.075f; }
        public void Set(ActorFlags f, bool on) { if (on) Flags |= f; else Flags &= ~f; }

        /// <summary>The host just loaded a map: until we hear better, they're standing at its spawn.</summary>
        public virtual void Arrive(Pose spawn) { }

        /// <summary>Tell this one player to do something.</summary>
        public abstract void Command(NetAct a);

        /// <summary>Voted for: dead is dead. Nothing brings them back this round.</summary>
        public bool Over { get; set; }
        public void Teleport(Vector3 feet, float yaw) { if (!Over) Command(new NetAct { Kind = ActKind.Teleport, P = Num.N(feet), F = yaw }); }
        public void Hud(string text, float seconds = 2.5f) => Command(new NetAct { Kind = ActKind.Hud, S = text, F = seconds });
        public void Freeze(bool on) => Command(new NetAct { Kind = ActKind.Freeze, A = on ? 1 : 0 });
        /// <summary>Hand them a gun (None takes it away). <paramref name="abilities"/>: may they use their ability?</summary>
        public void Give(WeaponId w, bool abilities = false) { if (Over) return; Weapon = w; Command(new NetAct { Kind = ActKind.Weapon, A = (int)w, B = abilities ? 1 : 0 }); }
        /// <summary>Money on the islands.</summary>
        public void Pay(int cash, string why) { if (!IsBot) Command(new NetAct { Kind = ActKind.Cash, A = cash, S = why }); }
        /// <summary>A second gun for the other slot (players only; bots stick to the one they have).</summary>
        public void Also(WeaponId w) { if (!IsBot) Command(new NetAct { Kind = ActKind.Weapon, A = (int)w, B = 3 }); }
        public void Push(Vector3 velocity) => Command(new NetAct { Kind = ActKind.Push, P = Num.N(velocity) });
        public void Speed(float scale) => Command(new NetAct { Kind = ActKind.Buzz, A = 1, F = scale });
        public void Fly(bool on) => Command(new NetAct { Kind = ActKind.Buzz, A = 2, F = on ? 1f : 0f });
        /// <summary>Gnash: see everybody through the walls for a moment.</summary>
        public void Echo(float seconds) => Command(new NetAct { Kind = ActKind.Buzz, A = 3, F = seconds });
        /// <summary>Only you see these ones, in blue, through the walls.</summary>
        public void Spot(string ids, float seconds) => Command(new NetAct { Kind = ActKind.Buzz, A = 8, S = ids, F = seconds });
        /// <summary>A gun or a blade in their hand, for everybody to see.</summary>
        public virtual bool Armed => false;
        /// <summary>Faster (or slower) for a while.</summary>
        public void Boost(float scale, float seconds) => Command(new NetAct { Kind = ActKind.Buzz, A = 4, F = scale, P = new System.Numerics.Vector3(seconds, 0, 0) });
        /// <summary>How the Stalker's eyes are: Sonar.Snow, Dusk, Hunt.</summary>
        public void Eyes(int state, float seconds = 0f) => Command(new NetAct { Kind = ActKind.Buzz, A = 9, B = state, F = seconds });
        /// <summary>Out of a plane: you start up there, and your parachute opens by itself.</summary>
        public void Drop(Vector3 from, Vector3 way) => Command(new NetAct { Kind = ActKind.Buzz, A = 10, P = Num.N(from), Q = Num.N(way) });
        /// <summary>The accelerator got them: they look and are different for a while.</summary>
        public void Mutate(Doing what, float seconds) => Command(new NetAct { Kind = ActKind.Buzz, A = 11, B = (int)what, F = seconds });
        public void Stun(float seconds) => Command(new NetAct { Kind = ActKind.Buzz, A = 5, F = seconds });
        /// <summary>You're in this one's fist now (null: free again, and off you fly).</summary>
        public void Seize(Actor by, bool left, Vector3 push) => Command(new NetAct { Kind = ActKind.Buzz, A = 7, B = by != null ? by.Id : -1, F = left ? 1f : 0f, P = Num.N(push) });
        /// <summary>Your ore bag's empty: something took it.</summary>
        public void LoseOre(MonsterKind to) => Command(new NetAct { Kind = ActKind.Buzz, A = 6, B = (int)to });
        /// <summary>Ouch: a flash of red and a buzz in the hands.</summary>
        public void Ouch() => Command(new NetAct { Kind = ActKind.Buzz });
        public void Quest(QuestKind k, int n = 1) => Command(new NetAct { Kind = ActKind.QuestTick, A = (int)k, B = n });
        public void Reward(int bananas, string why = "") { if (bananas > 0) Command(new NetAct { Kind = ActKind.Reward, A = bananas, S = why }); }

        public void Die() { if (!Alive) return; Flags |= ActorFlags.Dead; Command(new NetAct { Kind = ActKind.Die }); }
        public void Revive() { if (Over) return; Flags &= ~ActorFlags.Dead; Hp = MaxHp; LastHitBy = null; Command(new NetAct { Kind = ActKind.Revive }); }

        /// <summary>Back to an ordinary monkey for the next mode.</summary>
        public void Reset()
        {
            Over = false; Team = 0; Flags &= ActorFlags.Bot | ActorFlags.Dead; Score = 0; Look = 0; Timer = PerkAt = StunAt = Pain = FilmRest = 0; InFilm = false; MaxHp = Hp = 100; LastHitBy = null; Seizer = null;
            if (!Alive) Revive();
            Give(WeaponId.None);
            Freeze(false);
            Speed(1f);
            Fly(false);
        }

        public ActorInfo Info() => new ActorInfo
        { Id = Id, Name = Name, Team = Team, Flags = Flags, Hp = (short)Hp, MaxHp = (short)MaxHp, Score = (short)Score, Look = Look };
    }

    /// <summary>You.</summary>
    public sealed class LocalActor : Actor
    {
        readonly PlayerRig _rig;
        public LocalActor(PlayerRig rig, int id) { _rig = rig; Id = id; }
        public override string Name { get { return Save.Data.Name; } set { } }
        public override Ability Skill { get { return (Ability)Save.Data.Ability; } set { } }
        public override MonsterKind Monster { get { return (MonsterKind)Save.Data.Monster; } set { } }
        public override Finisher Finisher { get { return Finishers.Clamp(Save.Data.Finisher); } set { } }
        public override bool IsBot => false;
        public override Vector3 Head => _rig.Shown.Head;
        public override Quaternion HeadRot => _rig.Shown.HeadRot;
        public override Vector3 LeftHand => _rig.Shown.Left;
        public override Vector3 RightHand => _rig.Shown.Right;
        public override Quaternion LeftRot => _rig.Shown.LeftRot;
        public override Quaternion RightRot => _rig.Shown.RightRot;
        public override PlayerFlags State => FlagsOf(_rig);
        public override Doing Does => _rig.Doing;
        public override MonkeyAvatar Avatar => _rig.Avatar;
        public override void Command(NetAct a) => Game.Instance.Obey(a);
        public override bool Armed => _rig.Tools.Current == ToolKind.Weapon;

        public static PlayerFlags FlagsOf(PlayerRig r)
        {
            var f = PlayerFlags.None;
            if (r.LeftFist) f |= PlayerFlags.LeftFist;
            if (r.RightFist) f |= PlayerFlags.RightFist;
            if (r.InVR) f |= PlayerFlags.InVR;
            if (r.Using(Ability.Parry)) f |= PlayerFlags.Parry;
            if (r.Using(Ability.SuperSpeed)) f |= PlayerFlags.Speed;
            if (r.Using(Ability.SuperStrength) || r.Using(Ability.Giant) || Mods.Giant) f |= PlayerFlags.Strength;
            if (Save.Data.MimicVoice) f |= PlayerFlags.MimicVoiceOk;
            if (Voice.Talking) f |= PlayerFlags.Talking;
            return f;
        }
    }

    /// <summary>A player on another machine (only the host has these).</summary>
    public sealed class RemoteActor : Actor
    {
        readonly RemotePlayer _p;
        public RemoteActor(RemotePlayer p) { _p = p; Id = p.Id; }
        public override string Name { get { return _p != null ? _p.PlayerName : "?"; } set { } }
        public override bool IsBot => false;
        public override bool Gone => _p == null;
        public override Vector3 Head => Num.U(_p.State.Head);
        public override Quaternion HeadRot => Num.U(_p.State.HeadRot);
        public override Vector3 LeftHand => Num.U(_p.State.Left);
        public override Vector3 RightHand => Num.U(_p.State.Right);
        public override Quaternion LeftRot => Num.U(_p.State.LeftRot);
        public override Quaternion RightRot => Num.U(_p.State.RightRot);
        public override PlayerFlags State => (PlayerFlags)_p.State.Flags;
        public override Doing Does => (Doing)_p.State.Doing;
        public override MonkeyAvatar Avatar => _p != null ? _p.Avatar : null;
        public override bool Armed => _p.State.Weapon > 0 && _p.State.Weapon < 100;
        public override void Arrive(Pose spawn) => _p.PutAt(spawn.position + Vector3.up * 0.9f);
        public override void Command(NetAct a)
        {
            if (a.Kind == ActKind.Teleport) _p.PutAt(Num.U(a.P) + Vector3.up * 0.9f);
            Game.Instance.Net.SendAct(Id, a);
        }
    }

    public sealed class BotActor : Actor
    {
        public readonly RunnerBot Bot;
        public BotActor(RunnerBot bot) { Bot = bot; Id = bot.Thing.Id; Name = bot.BotName; Flags = ActorFlags.Bot; }
        public override bool IsBot => true;
        public override bool Gone => Bot == null;
        MonkeyAvatar A => Bot.Thing.Avatar;
        public override Vector3 Head => A.Body.position;
        public override Quaternion HeadRot => Bot.transform.rotation;
        public override Vector3 LeftHand => A.LeftHand.position;
        public override Vector3 RightHand => A.RightHand.position;
        public override Quaternion LeftRot => A.LeftHand.rotation;
        public override Quaternion RightRot => A.RightHand.rotation;
        public override PlayerFlags State => PlayerFlags.None;
        public override MonkeyAvatar Avatar => Bot != null ? A : null;
        public override bool Armed => Bot != null && Bot.Weapon != WeaponId.None;

        public override void Command(NetAct a)
        {
            if (Bot == null) return;
            switch (a.Kind)
            {
                case ActKind.Teleport: Bot.Warp(Num.U(a.P), a.F); break;
                case ActKind.Freeze: Bot.Frozen = a.A != 0; break;
                case ActKind.Weapon: Bot.Weapon = (WeaponId)a.A; break;
                case ActKind.Buzz:
                    if (a.A == 1) Bot.SpeedScale = a.F;
                    else if (a.A == 4) Bot.Boost(a.F, a.P.X);
                    else if (a.A == 5) Bot.Boost(0f, a.F);
                    else if (a.A == 11) { Game.Instance.Emit(new NetAct { Kind = ActKind.Fx, A = 106, B = Id, F = a.F, P = new System.Numerics.Vector3(a.B, 0, 0) }); if (((Doing)a.B & Doing.Trail) != 0) Bot.Boost(1.7f, a.F); }
                    break;
                case ActKind.Seat: if (a.B >= 0) Bot.Mount(Car.Of(NetThing.Get(a.A)), a.B); else Bot.Dismount(a.B == -2 ? Num.U(a.P) : Vector3.zero); break;
                case ActKind.Push: Bot.Knock(Num.U(a.P)); break;
                case ActKind.Die: Bot.Fall(LastHitBy != null ? LastHitBy.Body : Bot.transform.position); break;
                case ActKind.Revive: Bot.GetUp(); break;
            }
        }
    }
}
