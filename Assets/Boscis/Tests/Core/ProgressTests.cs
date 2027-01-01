using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Boscis.Core;

namespace Boscis.Tests
{
    public class RoomCodeTests
    {
        [Test]
        public void CodesAreUppercaseLettersAndDigits()
        {
            Assert.AreEqual("BANANA7", RoomCodes.Normalize("banana 7!"));
            Assert.IsNull(RoomCodes.Normalize(" !! "));
            Assert.AreEqual(RoomCodes.MaxLength, RoomCodes.Normalize("ABCDEFGHIJKLMNOP").Length);
        }
    }

    public class NetProtocolTests
    {
        [Test]
        public void StateSurvivesARoundTrip()
        {
            var s = new PlayerState
            {
                Id = 3, Head = new Vector3(1, 2, 3), HeadRot = new Quaternion(0, 0.7f, 0, 0.7f),
                Left = new Vector3(-1, 1, 0), Right = new Vector3(1, 1, 0), R = 9, G = 2, B = 0,
                Name = "LARP", World = 7, Weapon = 4, Flags = (byte)PlayerFlags.LeftFist, Fingers = (byte)(Fingers.LeftGrip | Fingers.RightButton),
                LeftRot = new Quaternion(0.7071f, 0, 0, 0.7071f),
            };
            PlayerState back;
            Assert.IsTrue(NetProtocol.TryDecode(NetProtocol.Encode(s), out back));
            Assert.AreEqual(3, back.Id);
            Assert.AreEqual(2f, back.Head.Y);
            Assert.AreEqual(0.7071f, back.HeadRot.Y, 1e-3f); // rotations arrive normalised
            Assert.AreEqual(0.7071f, back.LeftRot.X, 1e-3f);
            Assert.AreEqual(1f, back.RightRot.W, 1e-3f);
            Assert.AreEqual("LARP", back.Name);
            Assert.AreEqual(7, back.World);
            Assert.AreEqual(4, back.Weapon);
            Assert.AreEqual((byte)(Fingers.LeftGrip | Fingers.RightButton), back.Fingers);
        }

        [Test]
        public void LongNamesAreCutAndGarbageIsRejected()
        {
            var s = new PlayerState { Name = "ABCDEFGHIJKLMNOPQRST" };
            PlayerState back;
            NetProtocol.TryDecode(NetProtocol.Encode(s), out back);
            Assert.AreEqual(12, back.Name.Length);
            Assert.IsFalse(NetProtocol.TryDecode(new byte[] { 1, 2 }, out back));
            Assert.IsFalse(NetProtocol.TryDecode(new byte[] { 9, 9, 9 }, out back));
        }
    }

}
