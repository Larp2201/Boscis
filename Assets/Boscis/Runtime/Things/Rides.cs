using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    public enum RideKind : byte { Car, Bike, Board, Plane }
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
