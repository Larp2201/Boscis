using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Text;

namespace Boscis.Core
{
    /// <summary>What each player sends ~15 times a second: where their head and hands are and how they look.</summary>
    public struct PlayerState
    {
        public byte Id;
        public byte World;            // which load of the world this position belongs to
        public Vector3 Head;
        public Quaternion HeadRot;
        public Vector3 Left, Right;
        public Quaternion LeftRot, RightRot;
        public byte Flags;            // PlayerFlags
        public byte Fingers;          // Core.Fingers
        public ushort Doing;          // Core.Doing
        public byte Weapon;           // WeaponId, or 100 + tool
        public byte R, G, B;
        public bool Vip;
        public string Name;
        public string Hat;
        public string Face;
        public string Jacket;
    }

    [Flags]
    public enum PlayerFlags : byte { None = 0, LeftFist = 1, RightFist = 2, InVR = 4, Parry = 8, Speed = 16, Strength = 32, Talking = 64, MimicVoiceOk = 128 }

    /// <summary>Three fingers a hand. In VR the trigger, the grip and the A (or X) button each curl one.</summary>
    [Flags]
    public enum Fingers : byte { None = 0, LeftTrigger = 1, LeftGrip = 2, LeftButton = 4, RightTrigger = 8, RightGrip = 16, RightButton = 32, ToolInLeft = 64 }

    /// <summary>What everybody should see you doing.</summary>
    [Flags]
    public enum Doing : ushort
    {
        None = 0, Torch = 1, Jet = 2, Iron = 4, Ghost = 8, Laser = 16, Chute = 32,
        Giant = 64, Tiny = 128, Wings = 256, Bubble = 512, BigHead = 1024, Rainbow = 2048, Trail = 4096, Disco = 8192, UpsideDown = 16384, Hush = 32768,
    }

    /// <summary>A bot, monster, prop or item the host is looking after.</summary>
    public struct ThingState
    {
        public ushort Id;
        public byte Kind;
        public ushort Variant;        // which prop, monster or look; for ripped parts: which part and its colour
        public byte Anim;
        public byte Speed;            // metres per second * 20
        public byte More;             // a bot: what it's doing with its hands (the game's Gesture)
        public byte Gun;              // a bot: the weapon in its hand (7 bits), and 128 = it's on a horse
        public Vector3 Pos;
        public Quaternion Rot;
    }

    /// <summary>Which map and mode everyone should be in. Serial goes up on every load.</summary>
    public struct WorldInfo
    {
        public byte Serial;
        public string Map;
        public int Mode;              // GameMode, or -1 for walking around
        public int Level;             // story level
        public int Seed;
        public ushort Rules;           // Core.LobbyRules
    }

    [Flags]
    public enum ActorFlags : byte { None = 0, Dead = 1, Infected = 2, Monster = 4, Seeker = 8, Frozen = 16, Bot = 32, Aimed = 64, Turn = 128 }

    /// <summary>One line of the scoreboard; also tells everyone how to draw that monkey.</summary>
    public struct ActorInfo
    {
        public int Id;
        public string Name;
        public byte Team;             // 0 none, 1 white, 2 black
        public ActorFlags Flags;
        public short Hp, MaxHp, Score;
        public byte Look;             // 0 monkey, 1 + MonsterKind, 50 + prop disguise, 100 + chess piece hat
    }

    public enum RoundPhase : byte { None, Countdown, Playing, Over, Vote }

    /// <summary>Everything the HUD needs about the running round.</summary>
    public sealed class RoundInfo
    {
        public RoundPhase Phase;
        public float Time;
        public string Goal = "";
        public float Hazard;          // water height etc.
        public Vector3 Spot;          // hill / exit / the stool of whoever has the gun
        public int Extra;
        public ushort Rules;           // the lobby: what's switched on right now
        public float Clock;           // what time it is on maps where it gets dark (seconds)
        public byte Stage;            // the lobby: 0 waiting, 1 voting for a map, 2 for a mode
        public bool OnlyBots;         // everybody's out: stop it here? (Votes: yes,no)
        public string Votes = "";     // the lobby: "bots yes,bots no,torch yes,..."; elsewhere what people voted so far
        public List<ActorInfo> Actors = new List<ActorInfo>();
        public List<string> Options = new List<string>(); // map vote: "id=votes"
    }

    /// <summary>
    /// One small message for everything that isn't a position: requests to the host (hit, grab, spawn, vote...), orders from
    /// the host to one player (teleport, die...) and things everybody should see or hear (shots, splats, sounds).
    /// </summary>
    public struct NetAct
    {
        public ActKind Kind;
        public int From;
        public int A, B;
        public float F;
        public Vector3 P, Q;
        public string S;
    }

    public enum ActKind : byte
    {
        None,
        // requests to the host
        Hit, Punch, Rip, Grab, Release, Spawn, Tool, StartGame, Vote, PickMap, UseAbility, RoulettePull, RouletteAim, Disguise, Perk, MinedNear, ThrowPart, Explode, Stow, Unstow, Sit, Steer, Deal, Rule, Gadget, Laser, Slam, Noise, Kick, Stunt, Getaway, Smash, Power,
        // orders to one player
        Teleport = 60, Freeze, Hud, Weapon, Die, Revive, Push, Buzz, Reward, QuestTick, Stowed, Seat, Cash,
        // shown to everybody
        Shot = 120, Fx, Sound, Ripped, Say, HudAll, Attach, Despawn, Kill, Explosion, MimicSpeak, LaserShow, LightsOut, Copy, Scare, Wreck,
    }

    public static class NetProtocol
    {
        public const byte StateMessage = 1, WelcomeMessage = 2, LeftMessage = 3, WorldMessage = 4, RoundMessage = 5,
                          ThingsMessage = 6, ActMessage = 7, VoiceMessage = 8;
        /// <summary>Things per packet, so an unreliable packet never needs splitting.</summary>
        public const int ThingsPerPacket = 34;
        /// <summary>Goes up whenever the messages change, so old and new versions don't mix.</summary>
        public const byte Version = 16;

        delegate void Writer(BinaryWriter w);
        static byte[] Pack(byte type, Writer f)
        {
            using (var ms = new MemoryStream(256))
            using (var w = new BinaryWriter(ms, Encoding.UTF8))
            {
                w.Write(type);
                f(w);
                w.Flush();
                return ms.ToArray();
            }
        }

        delegate T Reader<T>(BinaryReader r);
        static bool Unpack<T>(byte[] data, byte type, Reader<T> f, out T value)
        {
            value = default(T);
            if (data == null || data.Length == 0 || data[0] != type) return false;
            try
            {
                using (var ms = new MemoryStream(data, 1, data.Length - 1))
                using (var r = new BinaryReader(ms, Encoding.UTF8)) value = f(r);
                return true;
            }
            catch (Exception) { value = default(T); return false; }
        }

        // ---- player state

        public static byte[] Encode(PlayerState s) => Pack(StateMessage, w =>
        {
            w.Write(s.Id); w.Write(s.World);
            Write(w, s.Head); WriteRot(w, s.HeadRot);
            Write(w, s.Left); WriteRot(w, s.LeftRot);
            Write(w, s.Right); WriteRot(w, s.RightRot);
            w.Write(s.Flags); w.Write(s.Fingers); w.Write(s.Doing); w.Write(s.Weapon);
            w.Write(s.R); w.Write(s.G); w.Write(s.B); w.Write(s.Vip);
            w.Write(Short(s.Name, 12)); w.Write(Short(s.Hat, 16)); w.Write(Short(s.Face, 16)); w.Write(Short(s.Jacket, 16));
        });

        public static bool TryDecode(byte[] data, out PlayerState s) => Unpack(data, StateMessage, r => new PlayerState
        {
            Id = r.ReadByte(), World = r.ReadByte(),
            Head = Read(r), HeadRot = ReadRot(r),
            Left = Read(r), LeftRot = ReadRot(r),
            Right = Read(r), RightRot = ReadRot(r),
            Flags = r.ReadByte(), Fingers = r.ReadByte(), Doing = r.ReadUInt16(), Weapon = r.ReadByte(),
            R = r.ReadByte(), G = r.ReadByte(), B = r.ReadByte(), Vip = r.ReadBoolean(),
            Name = r.ReadString(), Hat = r.ReadString(), Face = r.ReadString(), Jacket = r.ReadString(),
        }, out s) && Finite(s.Head) && Finite(s.Left) && Finite(s.Right);

        // ---- things

        public static byte[] EncodeThings(byte world, IList<ThingState> list, int start, int count) => Pack(ThingsMessage, w =>
        {
            w.Write(world);
            w.Write((byte)count);
            for (int i = start; i < start + count; i++)
            {
                var t = list[i];
                w.Write(t.Id); w.Write(t.Kind); w.Write(t.Variant); w.Write(t.Anim); w.Write(t.Speed); w.Write(t.More); w.Write(t.Gun);
                Write(w, t.Pos); WriteRot(w, t.Rot);
            }
        });

        public static bool TryDecodeThings(byte[] data, out byte world, out List<ThingState> things)
        {
            byte wd = 0;
            bool ok = Unpack(data, ThingsMessage, r =>
            {
                wd = r.ReadByte();
                int n = r.ReadByte();
                var l = new List<ThingState>(n);
                for (int i = 0; i < n; i++)
                    l.Add(new ThingState
                    {
                        Id = r.ReadUInt16(), Kind = r.ReadByte(), Variant = r.ReadUInt16(), Anim = r.ReadByte(), Speed = r.ReadByte(), More = r.ReadByte(), Gun = r.ReadByte(),
                        Pos = Read(r), Rot = ReadRot(r),
                    });
                return l;
            }, out things);
            world = wd;
            return ok;
        }

        // ---- world / round

        public static byte[] Encode(WorldInfo i) => Pack(WorldMessage, w =>
        { w.Write(i.Serial); w.Write(i.Map ?? ""); w.Write(i.Mode); w.Write(i.Level); w.Write(i.Seed); w.Write(i.Rules); });

        public static bool TryDecode(byte[] data, out WorldInfo i) => Unpack(data, WorldMessage, r => new WorldInfo
        { Serial = r.ReadByte(), Map = r.ReadString(), Mode = r.ReadInt32(), Level = r.ReadInt32(), Seed = r.ReadInt32(), Rules = r.ReadUInt16() }, out i);

        public static byte[] Encode(RoundInfo i) => Pack(RoundMessage, w =>
        {
            w.Write((byte)i.Phase); w.Write(i.Time); w.Write(i.Goal ?? ""); w.Write(i.Hazard); Write(w, i.Spot); w.Write(i.Extra); w.Write(i.Rules); w.Write(i.Clock); w.Write(i.Stage); w.Write(i.OnlyBots); w.Write(i.Votes ?? "");
            w.Write((byte)Math.Min(255, i.Actors.Count));
            for (int k = 0; k < Math.Min(255, i.Actors.Count); k++)
            {
                var a = i.Actors[k];
                w.Write(a.Id); w.Write(Short(a.Name, 16)); w.Write(a.Team); w.Write((byte)a.Flags);
                w.Write(a.Hp); w.Write(a.MaxHp); w.Write(a.Score); w.Write(a.Look);
            }
            w.Write((byte)i.Options.Count);
            foreach (var o in i.Options) w.Write(o ?? "");
        });

        public static bool TryDecode(byte[] data, out RoundInfo info) => Unpack(data, RoundMessage, r =>
        {
            var i = new RoundInfo { Phase = (RoundPhase)r.ReadByte(), Time = r.ReadSingle(), Goal = r.ReadString(), Hazard = r.ReadSingle(), Spot = Read(r), Extra = r.ReadInt32(), Rules = r.ReadUInt16(), Clock = r.ReadSingle(), Stage = r.ReadByte(), OnlyBots = r.ReadBoolean(), Votes = r.ReadString() };
            int n = r.ReadByte();
            for (int k = 0; k < n; k++)
                i.Actors.Add(new ActorInfo
                {
                    Id = r.ReadInt32(), Name = r.ReadString(), Team = r.ReadByte(), Flags = (ActorFlags)r.ReadByte(),
                    Hp = r.ReadInt16(), MaxHp = r.ReadInt16(), Score = r.ReadInt16(), Look = r.ReadByte(),
                });
            n = r.ReadByte();
            for (int k = 0; k < n; k++) i.Options.Add(r.ReadString());
            return i;
        }, out info);

        // ---- acts

        public static byte[] Encode(NetAct a) => Pack(ActMessage, w =>
        {
            w.Write((byte)a.Kind); w.Write(a.From); w.Write(a.A); w.Write(a.B); w.Write(a.F); Write(w, a.P); Write(w, a.Q); w.Write(a.S ?? "");
        });

        public static bool TryDecode(byte[] data, out NetAct a) => Unpack(data, ActMessage, r => new NetAct
        {
            Kind = (ActKind)r.ReadByte(), From = r.ReadInt32(), A = r.ReadInt32(), B = r.ReadInt32(), F = r.ReadSingle(), P = Read(r), Q = Read(r), S = r.ReadString(),
        }, out a) && Finite(a.P) && Finite(a.Q) && !float.IsNaN(a.F) && !float.IsInfinity(a.F);

        // ---- voice: 8 kHz, 8-bit mu-law

        public static byte[] EncodeVoice(byte id, byte[] mulaw)
        {
            var d = new byte[mulaw.Length + 2];
            d[0] = VoiceMessage; d[1] = id;
            Buffer.BlockCopy(mulaw, 0, d, 2, mulaw.Length);
            return d;
        }

        public static byte ToMuLaw(float sample)
        {
            float s = Math.Max(-1f, Math.Min(1f, sample));
            float m = (float)(Math.Log(1 + 255 * Math.Abs(s)) / Math.Log(256));
            int v = (int)Math.Round(m * 127);
            return (byte)(s < 0 ? 127 - v : 128 + v);
        }

        public static float FromMuLaw(byte b)
        {
            bool neg = b < 128;
            float m = (neg ? 127 - b : b - 128) / 127f;
            float s = (float)((Math.Pow(256, m) - 1) / 255);
            return neg ? -s : s;
        }

        public static byte[] Simple(byte type, byte id) => new[] { type, id };
        public static byte[] Welcome(byte id) => new[] { WelcomeMessage, id, Version };

        static bool Finite(Vector3 v) => Math.Abs(v.X) < 1e5f && Math.Abs(v.Y) < 1e5f && Math.Abs(v.Z) < 1e5f;
        static string Short(string s, int max) => string.IsNullOrEmpty(s) ? "" : s.Length > max ? s.Substring(0, max) : s;
        static void Write(BinaryWriter w, Vector3 v) { w.Write(v.X); w.Write(v.Y); w.Write(v.Z); }
        static Vector3 Read(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        static void WriteRot(BinaryWriter w, Quaternion q)
        {
            if (q.X == 0 && q.Y == 0 && q.Z == 0 && q.W == 0) q.W = 1f;
            w.Write((short)(Clamp(q.X) * 32000)); w.Write((short)(Clamp(q.Y) * 32000)); w.Write((short)(Clamp(q.Z) * 32000)); w.Write((short)(Clamp(q.W) * 32000));
        }
        static float Clamp(float f) => float.IsNaN(f) ? 0f : Math.Max(-1f, Math.Min(1f, f));
        static Quaternion ReadRot(BinaryReader r)
        {
            var q = new Quaternion(r.ReadInt16() / 32000f, r.ReadInt16() / 32000f, r.ReadInt16() / 32000f, r.ReadInt16() / 32000f);
            float l = q.Length();
            return l < 1e-3f ? Quaternion.Identity : Quaternion.Normalize(q);
        }
    }
}
