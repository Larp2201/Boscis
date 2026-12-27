using UnityEngine;
namespace Boscis
{
    /// <summary>The hall, the west wing and the shopping centre of the lab map: the rest needs the mine, and that needs all of Unity.</summary>
    public partial class HubMap : GameMap
    {
        const float X = 16f, Z0 = -20f, Z1 = 16f, H = 6.4f;
        protected override void BuildGeometry()
        {
            Id = "hub"; Indoors = true; Sky = new Color(0.36f, 0.62f, 0.9f); Ambient = new Color(0.56f, 0.6f, 0.68f); SunColor = new Color(0.9f, 0.96f, 1f); SunIntensity = 0.5f; SunAngles = new Vector3(62f, -28f, 0f);
            Hall(); Wing(); Nowhere(); Boards(); Reactor(); LiftLobby(); ShoppingCentre(); Far = 140f;
        }
        readonly System.Collections.Generic.List<Pastime> Pastimes = new System.Collections.Generic.List<Pastime>();
        readonly System.Collections.Generic.Dictionary<string, Pose> BoardSpots = new System.Collections.Generic.Dictionary<string, Pose>();
    }
    public sealed class Pastime { public Vector3 Stand, Face; public Vector3? Seat; public Gesture[] Does; }
    public enum Gesture : byte { None, Sit, Scared, Reach, GunToHead, GunDown, Cheer, Wave, Eat, Drum, Dance, ChestBeat, Scratch, Sleep, Nose, Clap, Juggle, Beg, Punch, Pushup, Flip, Trip, Laugh, Think }
}
