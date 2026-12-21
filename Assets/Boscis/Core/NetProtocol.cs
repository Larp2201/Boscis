using System;
using System.IO;
using System.Numerics;
using System.Text;

namespace Boscis.Core
{
    /// <summary>
    /// What each player sends ~20 times a second: where their head and hands are, how they look, and
    /// (from the host) which map everyone should be on.
    /// </summary>
    public struct PlayerState
    {
        public byte Id;
        public Vector3 Head;
        public Quaternion HeadRot;
        public Vector3 Left, Right;
        public byte R, G, B;
        public bool Vip;
        public string Name;
        public string Hat;
        public string Face;
        public string Map;     // only meaningful from the host
    }

    public static class NetProtocol
    {
        public const byte StateMessage = 1;
        public const byte WelcomeMessage = 2;  // host -> client: your id
        public const byte LeftMessage = 3;     // host -> clients: player id left

        public static byte[] Encode(PlayerState s)
        {
            using (var ms = new MemoryStream(128))
            using (var w = new BinaryWriter(ms, Encoding.UTF8))
            {
                w.Write(StateMessage);
                w.Write(s.Id);
                Write(w, s.Head);
                w.Write(s.HeadRot.X); w.Write(s.HeadRot.Y); w.Write(s.HeadRot.Z); w.Write(s.HeadRot.W);
                Write(w, s.Left);
                Write(w, s.Right);
                w.Write(s.R); w.Write(s.G); w.Write(s.B);
                w.Write(s.Vip);
                w.Write(Short(s.Name, 12));
                w.Write(Short(s.Hat, 16));
                w.Write(Short(s.Face, 16));
                w.Write(Short(s.Map, 16));
                return ms.ToArray();
            }
        }

        public static bool TryDecode(byte[] data, out PlayerState s)
        {
            s = default;
            try
            {
                using (var ms = new MemoryStream(data))
                using (var r = new BinaryReader(ms, Encoding.UTF8))
                {
                    if (r.ReadByte() != StateMessage) return false;
                    s.Id = r.ReadByte();
                    s.Head = Read(r);
                    s.HeadRot = new Quaternion(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    s.Left = Read(r);
                    s.Right = Read(r);
                    s.R = r.ReadByte(); s.G = r.ReadByte(); s.B = r.ReadByte();
                    s.Vip = r.ReadBoolean();
                    s.Name = r.ReadString();
                    s.Hat = r.ReadString();
                    s.Face = r.ReadString();
                    s.Map = r.ReadString();
                    return true;
                }
            }
            catch (Exception) { return false; }
        }

        public static byte[] Simple(byte type, byte id) => new[] { type, id };

        static string Short(string s, int max) => string.IsNullOrEmpty(s) ? "" : s.Length > max ? s.Substring(0, max) : s;
        static void Write(BinaryWriter w, Vector3 v) { w.Write(v.X); w.Write(v.Y); w.Write(v.Z); }
        static Vector3 Read(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
    }
}
