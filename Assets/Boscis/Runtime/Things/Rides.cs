using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    public enum RideKind : byte { Car, Bike, Board, Plane, Saucer, Boat }
    public enum Trick : byte { None, Ollie, Kickflip, Heelflip, Shove, Backflip, Grind }

    /// <summary>One kind of vehicle: where its wheels, seats and handles are (measured on the models in make_props.py) and how it goes.</summary>
    public sealed class RideSpec
    {
        public string Model, Name, Tip;
        public RideKind Kind;
        /// <summary>Where your eyes are in each seat; the first one drives.</summary>
        public Vector3[] Eyes;
        public Vector3[] Hubs;
        public string[] Wheels;             // the names at the end of the wheels' parts
        public int Front;                   // how many of them, from the first, turn when you steer
        public float[] Radius;
        public float Wide = 0.14f;          // half a tyre's width, for hands
        public float Top = 0.75f, Sink = 0.1f, Shift = 0.12f; // where the springs start, how far they give standing still, and how far the wheels move
        // The wheel, the handlebars or the stick
        public Vector3 SteerAt, SteerAxis = Vector3.up, SteerPivot;
        public string[] SteerParts = { "Black_Steer" };
        public float Lock = 75f, Rim = 0.165f, Reach = 0.36f;
        public float Fast = 17f, Pull = 9f, Stop = 16f, Drag = 0.7f, Grip = 15f, Base = 2.6f, Wide1 = 36f, Wide2 = 15f; // Wide1/2: how far the front wheels turn when it's slow and when it's fast
        public float Mass = 120f, Throw = 99f; // Throw: hit something harder than this and you fly off
        public Vector3 Spin, Centre = new Vector3(0, 0.3f, 0);
        public Vector3 DoorAt, DoorSize, Box;  // Box: what runs people over (half its size)
        public float Beside = 1.45f;
        public float PitchLow = 0.7f, PitchHigh = 2.2f, Loud = 0.46f;
        public bool Electric, Bombs;
        public bool Remote;                 // nobody sits in it: Player/Pilot.cs
        public bool Tracks, Gun, Beam;      // turns on the spot; a turret that shoots; a beam that pulls things up
        public Vector3 Turret, Breech;      // what the turret turns round, and where the gun sits on it
        public bool Auto;                   // it flies itself: the first seat stays empty (Shuttle.cs)
        public string[] Props = { "Wood_Prop", "Yellow_PropTips" };
        public bool Alive;                  // it has legs (Steed.cs), not wheels
        public Color? Paint;                // always this colour (none: every one gets another)
        public Vector3? Hinge;              // it has doors: the left one's hinge
        public float Damping => 1.4f * Mathf.Sqrt(9.81f / Sink) * Mass / Hubs.Length;
        public float Spring => 9.81f * Mass / Hubs.Length / Sink;
    }

    public static class Rides
    {
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Vector3[] Four(float x, float y, float front, float back) => new[] { V(-x, y, front), V(x, y, front), V(-x, y, back), V(x, y, back) };
        static readonly string[] Corners = { "FL", "FR", "BL", "BR" };

        static readonly Dictionary<SpawnItem, RideSpec> All = new Dictionary<SpawnItem, RideSpec>
        {
            { SpawnItem.Car, new RideSpec {
                Model = "Buggy", Name = "Buggy", Paint = new Color(0.78f, 0.06f, 0.07f), Tip = "Drive it! Grab the wheel to get in.",
                Eyes = new[] { V(-0.39f, 1.2f, -0.06f), V(0.39f, 1.2f, -0.06f), V(-0.39f, 1.2f, -0.96f), V(0.39f, 1.2f, -0.96f) },
                Hubs = Four(0.78f, 0.36f, 1.3f, -1.3f), Wheels = Corners, Front = 2, Radius = new[] { 0.36f, 0.36f, 0.36f, 0.36f },
                SteerAt = V(-0.38f, 0.965f, 0.42f), SteerAxis = V(0, 0.469f, -0.883f),
                Spin = V(170f, 190f, 24.8f), DoorAt = V(0, 1.2f, -0.35f), DoorSize = V(1.7f, 0.85f, 2.3f), Box = V(1.1f, 1.5f, 2.4f) } },
            { SpawnItem.Supercar, new RideSpec {
                Model = "Supercar", Name = "Supercar", Paint = new Color(1f, 0.74f, 0.02f), Tip = "Low, wide and a bit faster. Keep it on the road!",
                Eyes = new[] { V(-0.36f, 0.95f, -0.14f), V(0.36f, 0.95f, -0.14f) },
                Hubs = Four(0.83f, 0.345f, 1.3f, -1.3f), Wheels = Corners, Front = 2, Radius = new[] { 0.345f, 0.345f, 0.345f, 0.345f },
                Sink = 0.05f, Shift = 0.05f, SteerAt = V(-0.36f, 0.7f, 0.34f), SteerAxis = V(0, 0.407f, -0.914f), Rim = 0.15f,
                Fast = 20.5f, Pull = 11f, Stop = 19f, Grip = 18f, Wide1 = 33f, Wide2 = 11f, Spin = V(170f, 190f, 34f), Centre = V(0, 0.2f, 0),
                DoorAt = V(0, 0.95f, -0.1f), DoorSize = V(1.7f, 0.7f, 1.7f), Box = V(1.1f, 1.2f, 2.4f), Beside = 1.5f, PitchLow = 0.85f, PitchHigh = 2.7f, Loud = 0.52f } },
            { SpawnItem.Jeep, new RideSpec {
                Model = "Jeep", Name = "Jeep", Paint = new Color(0.035f, 0.035f, 0.04f), Hinge = V(-0.782f, 1f, 0.545f), Tip = "Goes anywhere, room for four. Open a door to get in.",
                Eyes = new[] { V(-0.38f, 1.4f, -0.02f), V(0.38f, 1.4f, -0.02f), V(-0.38f, 1.4f, -0.94f), V(0.38f, 1.4f, -0.94f) },
                Hubs = Four(0.82f, 0.42f, 1.28f, -1.28f), Wheels = Corners, Front = 2, Radius = new[] { 0.42f, 0.42f, 0.42f, 0.42f },
                Top = 0.9f, Sink = 0.12f, Shift = 0.15f, SteerAt = V(-0.38f, 1.12f, 0.38f), SteerAxis = V(0, 0.469f, -0.883f), Base = 2.56f,
                Mass = 150f, Spin = V(230f, 240f, 40f), DoorAt = V(0, 1.4f, -0.4f), DoorSize = V(1.7f, 0.95f, 2.3f), Box = V(1.1f, 1.7f, 2.4f), Beside = 1.5f, PitchLow = 0.55f, PitchHigh = 1.7f, Loud = 0.5f } },
            { SpawnItem.GoKart, new RideSpec {
                Model = "GoKart", Name = "Go-kart", Tip = "Tiny, loud and much too fast.",
                Eyes = new[] { V(0, 0.83f, -0.16f) },
                Hubs = new[] { V(-0.5f, 0.14f, 0.5f), V(0.5f, 0.14f, 0.5f), V(-0.52f, 0.14f, -0.56f), V(0.52f, 0.14f, -0.56f) }, Wheels = Corners, Front = 2, Radius = new[] { 0.14f, 0.14f, 0.14f, 0.14f }, Wide = 0.08f,
                Top = 0.5f, Sink = 0.03f, Shift = 0.03f,
                SteerAt = V(0, 0.45f, 0.25f), SteerAxis = V(0, 0.616f, -0.788f), Rim = 0.12f, Lock = 80f,
                Fast = 23f, Pull = 13f, Stop = 20f, Grip = 21f, Base = 1.06f, Wide1 = 26f, Wide2 = 6.5f, Mass = 90f, Spin = V(28f, 36f, 14f), Centre = V(0, 0.12f, -0.05f),
                DoorAt = V(0, 0.6f, -0.15f), DoorSize = V(0.8f, 0.7f, 1f), Box = V(0.75f, 0.9f, 1.2f), Beside = 1.0f, PitchLow = 1.1f, PitchHigh = 2.9f, Loud = 0.36f } },
            { SpawnItem.Skateboard, new RideSpec {
                Model = "Skateboard", Name = "Skateboard", Tip = "Lean to steer, trigger pushes, A jumps. Stick in the air: tricks!", Kind = RideKind.Board,
                Eyes = new[] { V(0, 1.03f, 0) },
                Hubs = Four(0.105f, 0.034f, 0.29f, -0.29f), Wheels = Corners, Front = 0, Radius = new[] { 0.034f, 0.034f, 0.034f, 0.034f }, Wide = 0.02f,
                Top = 0.32f, Sink = 0.012f, Shift = 0f, SteerAt = V(0, 0.9f, 0), Reach = 0f,
                Fast = 13f, Pull = 5.5f, Stop = 9f, Drag = 0.06f, Grip = 18f, Base = 0.58f, Wide1 = 17f, Wide2 = 5f, Mass = 22f, Throw = 6.5f, Spin = V(2.4f, 2.4f, 1.2f), Centre = V(0, 0.05f, 0),
                DoorAt = V(0, 0.16f, 0), DoorSize = V(0.4f, 0.26f, 1.1f), Box = V(0.35f, 1f, 0.7f), Beside = 0.6f, PitchLow = 0.7f, PitchHigh = 1.6f, Loud = 0.3f } },
            { SpawnItem.Ebike, new RideSpec {
                Model = "Ebike", Name = "E-bike", Tip = "Electric dirt bike. Pull the handlebars up (or hold A) for a wheelie!", Kind = RideKind.Bike, Electric = true,
                Eyes = new[] { V(0, 1.47f, -0.12f), V(0, 1.55f, -0.56f) },
                Hubs = new[] { V(0, 0.335f, 0.7f), V(0, 0.335f, -0.56f) }, Wheels = new[] { "F", "B" }, Front = 1, Radius = new[] { 0.335f, 0.335f }, Wide = 0.05f,
                Top = 0.7f, Sink = 0.05f, Shift = 0.06f,
                SteerAt = V(0, 1.1f, 0.4025f), SteerPivot = V(0, 0.98f, 0.45f), SteerAxis = V(0, 0.93f, -0.368f), Rim = 0.325f, Reach = 0.55f, Lock = 38f,
                SteerParts = new[] { "Black_Steer", "Metal_Fork", "White_Plate", "Light_Head", "Black_LampRim", "Paint_Fender", "NeonBlue_Screen" },
                Fast = 22f, Pull = 12f, Stop = 15f, Drag = 0.4f, Grip = 18f, Base = 1.26f, Wide1 = 30f, Wide2 = 5f, Mass = 70f, Throw = 11f, Spin = V(16f, 16f, 5f), Centre = V(0, 0.42f, -0.02f),
                DoorAt = V(0, 0.85f, -0.05f), DoorSize = V(0.75f, 0.7f, 1.2f), Box = V(0.5f, 1.4f, 1.2f), Beside = 0.95f, PitchLow = 0.6f, PitchHigh = 2.1f, Loud = 0.34f } },
            { SpawnItem.Escooter, new RideSpec {
                Model = "Escooter", Name = "E-scooter", Tip = "Hold the handlebars. Pull them up (or hold A) for a wheelie!", Kind = RideKind.Bike, Electric = true,
                Eyes = new[] { V(0, 1.13f, -0.12f) },
                Hubs = new[] { V(0, 0.105f, 0.46f), V(0, 0.105f, -0.42f) }, Wheels = new[] { "F", "B" }, Front = 1, Radius = new[] { 0.105f, 0.105f }, Wide = 0.03f,
                Top = 0.4f, Sink = 0.02f, Shift = 0.015f,
                SteerAt = V(0, 0.8f, 0.25f), SteerPivot = V(0, 0.42f, 0.34f), SteerAxis = V(0, 0.973f, -0.229f), Rim = 0.225f, Reach = 0.45f, Lock = 45f, SteerParts = new[] { "Black_Steer", "Light_Head" },
                Fast = 13f, Pull = 7f, Stop = 11f, Drag = 0.35f, Grip = 17f, Base = 0.88f, Wide1 = 32f, Wide2 = 7f, Mass = 35f, Throw = 9f, Spin = V(5f, 5f, 2f), Centre = V(0, 0.2f, 0),
                DoorAt = V(0, 0.45f, 0.05f), DoorSize = V(0.6f, 0.9f, 1f), Box = V(0.4f, 1.2f, 0.7f), Beside = 0.7f, PitchLow = 0.8f, PitchHigh = 1.7f, Loud = 0.22f } },
            { SpawnItem.Horse, new RideSpec {
                Model = "Horse", Name = "Horse", Tip = "Hold the reins. Right trigger: faster. A: rear up!", Kind = RideKind.Bike, Alive = true,
                Eyes = new[] { V(0, 2.0f, -0.1f) },
                Hubs = new[] { V(0, 0.35f, 0.5f), V(0, 0.35f, -0.56f) }, Wheels = new[] { "F", "B" }, Front = 1, Radius = new[] { 0.35f, 0.35f }, Wide = 0.12f,
                Top = 0.95f, Sink = 0.07f, Shift = 0f, SteerAt = V(0, 1.62f, 0.3f), SteerPivot = V(0, 1.5f, 0.45f), Rim = 0.16f, Reach = 0.5f, Lock = 40f, SteerParts = new string[0],
                Fast = 13.5f, Pull = 8f, Stop = 12f, Drag = 1.1f, Grip = 17f, Base = 1.06f, Wide1 = 40f, Wide2 = 8f, Mass = 140f, Throw = 13f, Spin = V(42f, 42f, 14f), Centre = V(0, 0.6f, 0),
                DoorAt = V(0, 1.35f, -0.02f), DoorSize = V(0.8f, 0.9f, 1.5f), Box = V(0.6f, 1.8f, 1.5f), Beside = 0.95f, Loud = 0f } },
            { SpawnItem.Plane, new RideSpec {
                Model = "Plane", Name = "Plane", Tip = "Right trigger: more power. Grab the stick and pull back to take off. Don't crash.", Kind = RideKind.Plane,
                Eyes = new[] { V(0, 1.66f, -0.03f), V(0, 1.64f, -0.87f) },
                Hubs = new[] { V(-0.74f, 0.28f, 0.98f), V(0.74f, 0.28f, 0.98f), V(0, 0.58f, -2.82f) }, Wheels = new[] { "FL", "FR", "B" }, Front = 0, Radius = new[] { 0.28f, 0.28f, 0.09f },
                Top = 1.1f, Sink = 0.06f, Shift = 0.06f, SteerAt = V(0, 1.21f, 0.1f), SteerPivot = V(0, 0.86f, 0.14f), Reach = 0.3f, Lock = 22f, SteerParts = new[] { "Black_Stick" },
                Fast = 28f, Pull = 8f, Stop = 8f, Drag = 0.12f, Grip = 12f, Base = 3.8f, Wide1 = 26f, Wide2 = 4f, Mass = 220f, Spin = V(420f, 560f, 260f), Centre = V(0, 0.9f, 0.35f),
                DoorAt = V(0, 1.5f, -0.45f), DoorSize = V(1.2f, 1f, 1.9f), Box = V(2.6f, 2.2f, 2.3f), Beside = 1.5f, PitchLow = 0.55f, PitchHigh = 1.5f, Loud = 0.5f } },
            { SpawnItem.Bomber, new RideSpec {
                Model = "Bomber", Name = "Bomber", Tip = "One big black wing full of bombs. Flies like the plane, A drops one.", Kind = RideKind.Plane, Bombs = true,
                Eyes = new[] { V(0, 1.66f, 0.62f) },
                Hubs = new[] { V(-1.18f, 0.22f, 0.05f), V(1.18f, 0.22f, 0.05f), V(0, 0.17f, 1.8f) }, Wheels = new[] { "FL", "FR", "B" }, Front = 0, Radius = new[] { 0.22f, 0.22f, 0.17f },
                Top = 0.85f, Sink = 0.06f, Shift = 0.05f, SteerAt = V(0, 1.19f, 0.82f), SteerPivot = V(0, 0.8f, 0.86f), Reach = 0.32f, Lock = 22f, SteerParts = new[] { "Black_Stick" },
                Fast = 32f, Pull = 9f, Stop = 9f, Drag = 0.12f, Grip = 12f, Base = 1.75f, Wide1 = 26f, Wide2 = 4f, Mass = 320f, Spin = V(520f, 1100f, 720f), Centre = V(0, 0.7f, 0.45f),
                DoorAt = V(0, 1.3f, 0.7f), DoorSize = V(1.4f, 1.1f, 1.7f), Box = V(3.4f, 1.9f, 2.6f), Beside = 3.3f, PitchLow = 0.35f, PitchHigh = 0.8f, Loud = 0.62f } },
            { SpawnItem.Tank, new RideSpec {
                Model = "Tank", Name = "Tank", Paint = new Color(0.16f, 0.2f, 0.1f), Tip = "The turret turns where you look. A: fire!", Tracks = true, Gun = true,
                Turret = V(0, 1.24f, -0.25f), Breech = V(0, 0.28f, 1.23f),
                Eyes = new[] { V(0, 2.32f, -0.25f), V(-0.5f, 2.15f, -1.62f), V(0.5f, 2.15f, -1.62f) },
                Hubs = new[] { V(-1.06f, 0.33f, 1.62f), V(1.06f, 0.33f, 1.62f), V(-1.06f, 0.33f, 0.81f), V(1.06f, 0.33f, 0.81f), V(-1.06f, 0.33f, 0f), V(1.06f, 0.33f, 0f), V(-1.06f, 0.33f, -0.81f), V(1.06f, 0.33f, -0.81f), V(-1.06f, 0.33f, -1.62f), V(1.06f, 0.33f, -1.62f) },
                Wheels = new[] { "L0", "R0", "L1", "R1", "L2", "R2", "L3", "R3", "L4", "R4" }, Front = 0, Radius = new[] { 0.33f, 0.33f, 0.33f, 0.33f, 0.33f, 0.33f, 0.33f, 0.33f, 0.33f, 0.33f }, Wide = 0.23f,
                Top = 1f, Sink = 0.08f, Shift = 0.05f, SteerAt = V(0, 2.02f, 0.02f), SteerAxis = V(0, 0.6f, -0.8f), Rim = 0.24f, Reach = 0.4f, Lock = 45f,
                Fast = 9.5f, Pull = 7f, Stop = 12f, Drag = 2.5f, Grip = 16f, Base = 3.2f, Mass = 650f, Spin = V(1500f, 1700f, 700f), Centre = V(0, 0.45f, 0),
                DoorAt = V(0, 1.7f, -0.3f), DoorSize = V(2.8f, 1.3f, 4.6f), Box = V(1.7f, 2.2f, 3f), Beside = 2.1f, PitchLow = 0.32f, PitchHigh = 0.75f, Loud = 0.62f } },
            { SpawnItem.MonsterTruck, new RideSpec {
                Model = "MonsterTruck", Name = "Monster truck", Paint = new Color(0.35f, 0.02f, 0.5f), Tip = "Tyres as tall as you. Drive over things!",
                Eyes = new[] { V(-0.36f, 2.38f, -0.06f), V(0.36f, 2.38f, -0.06f) },
                Hubs = Four(1.12f, 0.78f, 1.32f, -1.32f), Wheels = Corners, Front = 2, Radius = new[] { 0.78f, 0.78f, 0.78f, 0.78f }, Wide = 0.3f,
                Top = 1.7f, Sink = 0.2f, Shift = 0.3f, SteerAt = V(-0.36f, 2.07f, 0.32f), SteerAxis = V(0, 0.469f, -0.883f), Base = 2.64f,
                Fast = 17f, Pull = 11f, Mass = 230f, Spin = V(480f, 480f, 210f), Centre = V(0, 0.55f, 0),
                DoorAt = V(0, 2.1f, -0.1f), DoorSize = V(1.9f, 1.2f, 2f), Box = V(1.5f, 2.6f, 2.4f), Beside = 1.9f, PitchLow = 0.45f, PitchHigh = 1.5f, Loud = 0.62f } },
            { SpawnItem.Quad, new RideSpec {
                Model = "Quad", Name = "Quad bike", Tip = "Four fat tyres and no brains needed.",
                Eyes = new[] { V(0, 1.42f, -0.2f), V(0, 1.5f, -0.66f) },
                Hubs = new[] { V(-0.5f, 0.3f, 0.62f), V(0.5f, 0.3f, 0.62f), V(-0.5f, 0.3f, -0.6f), V(0.5f, 0.3f, -0.6f) }, Wheels = Corners, Front = 2, Radius = new[] { 0.3f, 0.3f, 0.3f, 0.3f }, Wide = 0.12f,
                Top = 0.65f, Sink = 0.08f, Shift = 0.11f, SteerAt = V(0, 1.06f, 0.16f), SteerPivot = V(0, 0.92f, 0.3f), SteerAxis = V(0, 0.93f, -0.368f), Rim = 0.33f, Reach = 0.5f, Lock = 38f,
                Fast = 19f, Pull = 12f, Stop = 16f, Grip = 17f, Base = 1.22f, Wide1 = 32f, Wide2 = 7f, Mass = 85f, Throw = 14f, Spin = V(26f, 32f, 13f), Centre = V(0, 0.2f, 0),
                DoorAt = V(0, 0.85f, -0.1f), DoorSize = V(0.95f, 0.7f, 1.6f), Box = V(0.8f, 1.4f, 1.4f), Beside = 1.05f, PitchLow = 0.75f, PitchHigh = 2.3f, Loud = 0.4f } },
            { SpawnItem.Bus, new RideSpec {
                Model = "Bus", Name = "Double-decker bus", Tip = "Ten seats, two floors. The driver sits on the right!",
                Eyes = new[] { V(0.66f, 1.95f, 4.2f), V(-0.62f, 3.55f, 4.0f), V(0.62f, 3.55f, 4.0f), V(-0.62f, 1.92f, 1.3f), V(0.62f, 1.92f, 1.3f), V(-0.62f, 1.92f, -0.9f), V(0.62f, 1.92f, -0.9f), V(-0.62f, 3.55f, 1.6f), V(0.62f, 3.55f, 1.6f), V(0f, 3.55f, -4.2f) },
                Hubs = Four(1.05f, 0.48f, 2.9f, -2.7f), Wheels = Corners, Front = 2, Radius = new[] { 0.48f, 0.48f, 0.48f, 0.48f }, Wide = 0.15f,
                Top = 1f, Sink = 0.1f, Shift = 0.08f, SteerAt = V(0.66f, 1.56f, 4.62f), SteerAxis = V(0, 0.77f, -0.64f), Rim = 0.21f, Reach = 0.42f, Lock = 150f,
                Fast = 14f, Pull = 5f, Stop = 11f, Drag = 0.5f, Grip = 14f, Base = 5.6f, Wide1 = 40f, Wide2 = 12f, Mass = 520f, Spin = V(6200f, 6200f, 1300f), Centre = V(0, 0.45f, 0),
                DoorAt = V(0, 1.7f, 0f), DoorSize = V(2.9f, 2.8f, 10.9f), Box = V(1.55f, 4.4f, 5.6f), Beside = 1.95f, PitchLow = 0.4f, PitchHigh = 1.05f, Loud = 0.55f } },
            { SpawnItem.Airliner, new RideSpec {
                Model = "Airliner", Name = "Banana Air", Tip = "It leaves by itself. Get in!", Kind = RideKind.Plane, Auto = true, Props = new[] { "Black_PropL", "Black_PropR" },
                Eyes = new[] { V(0, 2.1f, 6.1f), V(-0.72f, 1.98f, 1.95f), V(0.72f, 1.98f, 1.95f), V(-0.72f, 1.98f, 0.6f), V(0.72f, 1.98f, 0.6f), V(-0.72f, 1.98f, -0.75f), V(0.72f, 1.98f, -0.75f), V(-0.72f, 1.98f, -2.1f), V(0.72f, 1.98f, -2.1f) },
                // (nobody flies it until somebody hijacks it: Car.Hijack)
                Hubs = new[] { V(-1.3f, 0.32f, -0.6f), V(1.3f, 0.32f, -0.6f), V(0, 0.32f, 5.4f) }, Wheels = new[] { "FL", "FR", "N" }, Front = 0, Radius = new[] { 0.32f, 0.32f, 0.32f },
                Top = 1.2f, Sink = 0.08f, Shift = 0f, SteerAt = V(0, 1.7f, 6.36f), SteerPivot = V(0, 1.2f, 6.42f), SteerParts = new[] { "Black_Stick" }, Reach = 0.36f, Lock = 22f,
                Fast = 30f, Pull = 7f, Stop = 9f, Drag = 0.12f, Grip = 12f, Base = 6f, Wide1 = 26f, Wide2 = 4f, Mass = 2000f, Spin = V(9000f, 9000f, 9000f), Centre = V(0, 1f, 1.4f),
                DoorAt = V(0, 1.9f, 1f), DoorSize = V(2.9f, 2f, 7f), Box = V(1.4f, 2f, 7f), Beside = 2.6f, PitchLow = 0.45f, PitchHigh = 1.05f, Loud = 0.6f } },
            { SpawnItem.Drone, new RideSpec {
                Model = "Drone", Name = "Drone", Tip = "Left stick: fly. Triggers: up and down. A: BOOM!", Kind = RideKind.Saucer, Remote = true, Electric = true, Props = new[] { "Black_Prop1", "Black_Prop2", "Black_Prop3", "Black_Prop4" },
                Eyes = new[] { V(0, 0.3f, 0) }, Hubs = new[] { V(-0.11f, 0.05f, -0.11f), V(0.11f, 0.05f, -0.11f), V(0, 0.05f, 0.13f) }, Wheels = new[] { "A", "B", "C" }, Front = 0, Radius = new[] { 0.05f, 0.05f, 0.05f },
                Top = 0.14f, Sink = 0.02f, Shift = 0f, SteerParts = new string[0], Fast = 12f, Pull = 0f, Stop = 0f, Drag = 1f, Grip = 9f, Mass = 4f, Spin = V(0.12f, 0.16f, 0.12f), Centre = V(0, 0.11f, 0),
                DoorAt = V(0, 0.1f, 0), DoorSize = V(0.02f, 0.02f, 0.02f), Box = V(0.35f, 0.2f, 0.35f), Beside = 0.5f, PitchLow = 2.0f, PitchHigh = 2.9f, Loud = 0.34f } },
            { SpawnItem.Ufo, new RideSpec {
                Model = "Ufo", Name = "Flying saucer", Tip = "Left stick: go. Triggers: up and down. A: the beam!", Kind = RideKind.Saucer, Beam = true, Electric = true,
                Eyes = new[] { V(0, 1.6f, -0.08f) },
                Hubs = new[] { V(-1.04f, 0.05f, -0.57f), V(1.02f, 0.05f, -0.6f), V(0.03f, 0.05f, 1.18f) }, Wheels = new[] { "A", "B", "C" }, Front = 0, Radius = new[] { 0.05f, 0.05f, 0.05f },
                Top = 0.7f, Sink = 0.05f, Shift = 0f, SteerAt = V(0, 1.06f, 0.3f), SteerPivot = V(0, 0.72f, 0.3f), SteerParts = new[] { "Black_Stick" }, Reach = 0.32f, Lock = 25f,
                Fast = 21f, Pull = 0f, Stop = 0f, Drag = 1f, Grip = 9f, Mass = 160f, Spin = V(170f, 300f, 170f), Centre = V(0, 0.6f, 0),
                DoorAt = V(0, 1.3f, 0), DoorSize = V(2f, 1.5f, 2f), Box = V(1.9f, 1.6f, 1.9f), Beside = 2.35f, PitchLow = 1.4f, PitchHigh = 2.6f, Loud = 0.3f } },
            { SpawnItem.Speedboat, new RideSpec {
                Model = "Speedboat", Name = "Speedboat", Kind = RideKind.Boat, Paint = new Color(0.78f, 0.05f, 0.06f), Tip = "Only on the sea. Room for four, and a lot of engine.",
                Eyes = new[] { V(-0.39f, 1.0f, -0.14f), V(0.39f, 1.0f, -0.14f), V(-0.39f, 1.0f, -1.42f), V(0.39f, 1.0f, -1.42f) },
                Hubs = new[] { V(-0.75f, -0.14f, 1.7f), V(0.75f, -0.14f, 1.7f), V(-0.85f, -0.14f, -1.9f), V(0.85f, -0.14f, -1.9f) }, Wheels = Corners, Front = 0, Radius = new[] { 0f, 0f, 0f, 0f }, Sink = 0.14f,
                SteerAt = V(-0.39f, 0.80f, 0.36f), SteerAxis = V(0, 0.469f, -0.883f), Rim = 0.155f,
                Fast = 21f, Pull = 7.5f, Stop = 6f, Drag = 0.5f, Grip = 12f, Wide1 = 62f, Wide2 = 17f, Mass = 260f, Spin = V(420f, 520f, 160f), Centre = V(0, 0.1f, -0.2f),
                DoorAt = V(0, 0.8f, -0.4f), DoorSize = V(1.9f, 1f, 3f), Box = V(1.1f, 1.3f, 2.9f), Beside = 1.6f, PitchLow = 0.6f, PitchHigh = 1.9f, Loud = 0.5f } },
            { SpawnItem.Jetski, new RideSpec {
                Model = "Jetski", Name = "Jet ski", Kind = RideKind.Boat, Tip = "A motorbike for the sea. Hold the handlebars!",
                Eyes = new[] { V(0, 1.42f, -0.16f), V(0, 1.5f, -0.72f) },
                Hubs = new[] { V(-0.42f, -0.1f, 0.85f), V(0.42f, -0.1f, 0.85f), V(-0.45f, -0.1f, -1.0f), V(0.45f, -0.1f, -1.0f) }, Wheels = Corners, Front = 0, Radius = new[] { 0f, 0f, 0f, 0f }, Sink = 0.1f,
                SteerAt = V(0, 1.04f, 0.33f), SteerPivot = V(0, 0.92f, 0.44f), SteerAxis = V(0, 0.94f, -0.34f), Rim = 0.31f, Reach = 0.55f, Lock = 32f,
                Fast = 24f, Pull = 11f, Stop = 8f, Drag = 0.6f, Grip = 13f, Wide1 = 96f, Wide2 = 30f, Mass = 95f, Throw = 10f, Spin = V(48f, 52f, 16f), Centre = V(0, 0.1f, -0.1f),
                DoorAt = V(0, 0.8f, -0.1f), DoorSize = V(1f, 0.9f, 2f), Box = V(0.6f, 1.4f, 1.5f), Beside = 1.0f, PitchLow = 1.0f, PitchHigh = 2.8f, Loud = 0.4f } },
            { SpawnItem.Dinghy, new RideSpec {
                Model = "Dinghy", Name = "Dinghy", Kind = RideKind.Boat, Paint = new Color(0.85f, 0.42f, 0.03f), Tip = "Rubber, cheap and hard to sink.",
                Eyes = new[] { V(0, 1.02f, -0.52f), V(0, 1.0f, 0.58f), V(0.42f, 0.98f, -1.1f) },
                Hubs = new[] { V(-0.62f, -0.04f, 0.8f), V(0.62f, -0.04f, 0.8f), V(-0.62f, -0.04f, -1.3f), V(0.62f, -0.04f, -1.3f) }, Wheels = Corners, Front = 0, Radius = new[] { 0f, 0f, 0f, 0f }, Sink = 0.08f,
                SteerAt = V(0, 0.72f, -0.04f), SteerAxis = V(0, 0.53f, -0.848f), Rim = 0.135f,
                Fast = 12.5f, Pull = 5f, Stop = 4f, Drag = 0.7f, Grip = 9f, Wide1 = 70f, Wide2 = 10f, Mass = 80f, Spin = V(52f, 64f, 30f), Centre = V(0, 0.08f, -0.2f),
                DoorAt = V(0, 0.6f, -0.2f), DoorSize = V(1.6f, 0.9f, 2.6f), Box = V(0.9f, 1.2f, 1.7f), Beside = 1.35f, PitchLow = 0.9f, PitchHigh = 1.8f, Loud = 0.34f } },
            { SpawnItem.Swan, new RideSpec {
                Model = "SwanBoat", Name = "Swan", Kind = RideKind.Boat, Electric = true, Tip = "You pedal. It's a swan. That's all.",
                Eyes = new[] { V(-0.27f, 1.0f, -0.42f), V(0.27f, 1.0f, -0.42f) },
                Hubs = new[] { V(-0.5f, -0.04f, 0.7f), V(0.5f, -0.04f, 0.7f), V(-0.5f, -0.04f, -0.8f), V(0.5f, -0.04f, -0.8f) }, Wheels = Corners, Front = 0, Radius = new[] { 0f, 0f, 0f, 0f }, Sink = 0.08f,
                SteerAt = V(-0.27f, 0.70f, 0.0f), SteerAxis = V(0, 0.77f, -0.64f), Rim = 0.12f,
                Fast = 5.5f, Pull = 2.6f, Stop = 3f, Drag = 0.8f, Grip = 8f, Wide1 = 64f, Wide2 = 5f, Mass = 90f, Spin = V(60f, 60f, 34f), Centre = V(0, 0.08f, 0f),
                DoorAt = V(0, 0.8f, -0.4f), DoorSize = V(1.4f, 0.9f, 1.3f), Box = V(0.8f, 1.2f, 1.3f), Beside = 1.3f, PitchLow = 0.6f, PitchHigh = 0.9f, Loud = 0.12f } },
        };

        public static bool Is(SpawnItem i) => All.ContainsKey(i);
        public static RideSpec Get(SpawnItem i) { RideSpec s; return All.TryGetValue(i, out s) ? s : null; }
    }

    /// <summary>Host: a bomb on its way down. It points where it goes, and goes off at the first thing it meets.</summary>
    public class Falling : MonoBehaviour
    {
        public Actor By;
        float _until;
        bool _off;
        void Start() => _until = Time.time + 20f;

        void FixedUpdate()
        {
            var rb = GetComponent<Rigidbody>();
            if (rb == null) return;
            if (rb.linearVelocity.sqrMagnitude > 4f) rb.MoveRotation(Quaternion.Slerp(rb.rotation, Quaternion.LookRotation(rb.linearVelocity), 0.08f));
            if (Time.time > _until) Destroy(gameObject);
        }

        void OnCollisionEnter(Collision c)
        {
            if (_off || c.contactCount == 0 || Game.Instance.Mode == null) return;
            _off = true;
            Game.Instance.Mode.Bombed(By, c.GetContact(0).point + c.GetContact(0).normal * 0.3f);
            Destroy(gameObject);
        }
    }

    /// <summary>A metal edge or pipe you can slide along on a skateboard.</summary>
    public class Rail : MonoBehaviour
    {
        public static readonly List<Rail> All = new List<Rail>();
        public Vector3 A, B;
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        /// <summary>The nearest spot on any of them.</summary>
        public static Rail Near(Vector3 p, float reach, out Vector3 at)
        {
            Rail best = null;
            at = p;
            foreach (var r in All)
            {
                Vector3 ab = r.B - r.A, q = r.A + ab * Mathf.Clamp01(Vector3.Dot(p - r.A, ab) / Mathf.Max(0.01f, ab.sqrMagnitude));
                float d = (q - p).magnitude;
                if (d > reach) continue;
                reach = d;
                best = r;
                at = q;
            }
            return best;
        }
    }
}
