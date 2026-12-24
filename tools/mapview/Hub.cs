using UnityEngine;
namespace Boscis
{
    /// <summary>Only the shopping centre of the lab map: the lab itself needs the mine, and that needs all of Unity.</summary>
    public partial class HubMap : GameMap
    {
        const float X = 16f;
        protected override void BuildGeometry()
        {
            Id = "hub"; Indoors = true; Sky = new Color(0.36f, 0.62f, 0.9f); Ambient = new Color(0.56f, 0.6f, 0.68f); SunColor = new Color(0.9f, 0.96f, 1f); SunIntensity = 0.5f; SunAngles = new Vector3(62f, -28f, 0f);
            LiftLobby(); ShoppingCentre(); Far = 140f;
        }
        readonly System.Collections.Generic.List<Pastime> Pastimes = new System.Collections.Generic.List<Pastime>();
        void Pipe(Vector3 a, Vector3 b, float r, string mat) { }
        void Spot(Vector3 at, Vector3 face, params Gesture[] does) { }
    }
    public sealed class Pastime { public Vector3 Stand, Face; public Vector3? Seat; public Gesture[] Does; }
    public enum Gesture : byte { None, Sit, Scared, Reach, GunToHead, GunDown, Cheer, Wave, Eat, Drum, Dance, ChestBeat, Scratch, Sleep, Nose, Clap, Juggle, Beg, Punch, Pushup, Flip, Trip, Laugh, Think }
}
