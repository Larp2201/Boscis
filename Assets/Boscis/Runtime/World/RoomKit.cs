using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// Rooms somebody lives, works or trains in: ten kinds, to put in any house on any map (models: tools/blender/make_home.py).
    /// A room is a rectangle on the floor. You come in through its front; behind you're looking at the back wall.
    /// </summary>
    public abstract partial class GameMap
    {
        public enum RoomKind { Living, Kitchen, Bedroom, Kids, Bathroom, Office, Gym, Games, Utility, Studio }

        /// <summary>One room: where the middle of its front edge is, how it's turned, how wide and deep. Forward = out of the front.</summary>
        protected struct RoomSpace
        {
            public Vector3 At;
            public float Yaw, W, D;
            public RoomSpace(Vector3 at, float yaw, float w, float d) { At = at; Yaw = yaw; W = w; D = d; }
            /// <summary>x along the front, z into the room.</summary>
            public Vector3 P(float x, float y, float z) => At + Quaternion.Euler(0, Yaw, 0) * new Vector3(x, y, -z);
        }

        protected static readonly Color[] RoomPaints =
        {
            new Color(0.25f, 0.42f, 0.68f), new Color(0.70f, 0.29f, 0.24f), new Color(0.36f, 0.52f, 0.40f), new Color(0.80f, 0.62f, 0.25f),
            new Color(0.48f, 0.36f, 0.58f), new Color(0.82f, 0.80f, 0.74f), new Color(0.22f, 0.24f, 0.30f), new Color(0.78f, 0.47f, 0.52f),
        };

        /// <summary>Little things: they don't get drawn from the other side of the street.</summary>
        protected GameObject Set(string model, Vector3 at, float yaw, string recolor = null, Color? color = null, bool solid = true)
        {
            var go = Prop(model, at, yaw, solid, null, recolor, color);
            Layers.SetRecursive(go, Layers.Small);
            if (solid) go.layer = Layers.World;
            return go;
        }

        /// <summary>The next house with an office gets a computer that works.</summary>
        protected HomePc.Kind? _pc;

        /// <summary>A desk with a computer that works on it. At = the middle of its back edge on the floor; it looks the way you sit.</summary>
        protected void WorkPlace(Vector3 at, float yaw, HomePc.Kind kind, Color wood)
        {
            Set("GamerDesk", at, yaw, "Desk", wood);
            var q = Quaternion.Euler(0, yaw, 0);
            HomePc.Create(Dynamic, new Pose(Dynamic.TransformPoint(at + q * new Vector3(0, 0.741f, 0.35f)), Dynamic.rotation * q), kind);
        }

        /// <summary>Some models have their origin in the middle, not at the back.</summary>
        static float Deep(string model) => model == "Toilet" ? 0.36f : model == "ArcadeCab" ? 0.4f : model == "Bookcase" ? 0.22f : model == "KitCabinet" ? 0.43f : model == "Amp" ? 0.17f : model == "Basin" ? 0.26f : 0f;

        /// <summary>Against the back wall.</summary>
        protected GameObject AtBack(RoomSpace r, string model, float x, string recolor = null, Color? color = null, float y = 0f, bool solid = true) => Set(model, r.P(x, y, r.D - Deep(model)), r.Yaw, recolor, color, solid);
        /// <summary>Against the wall on x's minus side.</summary>
        protected GameObject AtLeft(RoomSpace r, string model, float z, string recolor = null, Color? color = null, float y = 0f, bool solid = true) => Set(model, r.P(-r.W * 0.5f + Deep(model), y, z), r.Yaw + 90f, recolor, color, solid);
        protected GameObject AtRight(RoomSpace r, string model, float z, string recolor = null, Color? color = null, float y = 0f, bool solid = true) => Set(model, r.P(r.W * 0.5f - Deep(model), y, z), r.Yaw - 90f, recolor, color, solid);
        /// <summary>Against the wall you came in through.</summary>
        protected GameObject AtFront(RoomSpace r, string model, float x, string recolor = null, Color? color = null, float y = 0f, bool solid = true) => Set(model, r.P(x, y, Deep(model)), r.Yaw + 180f, recolor, color, solid);

        /// <summary>A painting somebody made in five minutes: a few blots on a coloured canvas.</summary>
        protected void Picture(Vector3 at, float yaw, int seed, float size = 1f)
        {
            var rng = new System.Random(seed * 77 + 5);
            var ground = RoomPaints[rng.Next(RoomPaints.Length)];
            var f = Set("WallPicture", at, yaw, "Canvas", Color.Lerp(ground, Color.white, 0.45f), false);
            f.transform.localScale = Vector3.one * size;
            var q = Quaternion.Euler(0, yaw, 0);
            for (int i = 0; i < 4; i++)
            {
                float s = (0.05f + (float)rng.NextDouble() * 0.11f) * size;
                var b = Make.Shape(i % 2 == 0 ? PrimitiveType.Sphere : PrimitiveType.Cube, Geo, "Blot", at + q * new Vector3(((float)rng.NextDouble() - 0.5f) * 0.22f * size, ((float)rng.NextDouble() - 0.5f) * 0.36f * size, 0.02f + i * 0.0015f),
                    new Vector3(s, s * (0.5f + (float)rng.NextDouble()), 0.004f), "Canvas");
                b.transform.localRotation = Quaternion.Euler(0, yaw, (float)rng.NextDouble() * 180f);
                b.GetComponent<Renderer>().sharedMaterial = Shared("Canvas", RoomPaints[rng.Next(RoomPaints.Length)]);
                b.layer = Layers.Small;
            }
        }

        protected void Rug(RoomSpace r, float x, float z, float w, float d, Color c, float turn = 0f)
        {
            Deco("Rug", r.P(x, 0.008f, z), new Vector3(w, 0.014f, d), "Carpet", r.Yaw + turn).GetComponent<Renderer>().sharedMaterial = Shared("Carpet", c);
            Deco("Rug", r.P(x, 0.012f, z), new Vector3(w - 0.24f, 0.014f, d - 0.24f), "Carpet", r.Yaw + turn).GetComponent<Renderer>().sharedMaterial = Shared("Carpet", Color.Lerp(c, Color.white, 0.35f));
        }

        /// <summary>Somebody lives there.</summary>
        protected void Rooms(System.Func<float, float, float, Vector3> at, float yaw, float back, bool tall, int seed)
        {
            // The house seen from its own middle: x along the street, z into it.
            var h = new RoomSpace(at(0, 0.06f, back), yaw, 8f, 8f);
            float side = tall ? 3.98f : 4.38f, deep = tall ? 3.88f : 3.78f, up = tall ? 2.58f : 2.78f;
            string paint = new[] { "Wall", "HouseB", "Wall", "HouseC" }[seed % 4];
            // Downstairs: the living room and the kitchen at the front, two doors to the back.
            Inside(h, 0.9f, -side, 0.3f, up, paint, tall ? -1.45f : -0.95f, tall ? 0.3f : -0.05f);
            Inside(h, 0.9f, 0.3f, side, up, paint, 3.05f, 3.85f);
            Inside(new RoomSpace(at(0.3f, 0.06f, back), yaw - 90f, 8f, 8f), 0f, -deep, -0.9f, up, paint);
            Furnish(RoomKind.Living, new RoomSpace(h.P(-side * 0.5f - 0.35f, 0, -3.1f), yaw, side - 0.8f, 3.95f), seed);
            Furnish(RoomKind.Kitchen, new RoomSpace(h.P(1.72f, 0, -3.1f), yaw, 2.8f, 3.95f), seed + 2);
            Set("Fridge", h.P(side, 0, -3.1f), yaw - 90f);
            Hang(h.P(-side * 0.5f, up, -1.4f)); Hang(h.P(side * 0.5f, up, -1.4f));
            Picture(h.P(0.12f + 0.5f, 1.55f, 0.84f), yaw, seed, 0.7f);
            var backs = new[] { RoomKind.Gym, RoomKind.Bathroom, RoomKind.Games, RoomKind.Kids, RoomKind.Office, RoomKind.Studio };
            var right = new RoomSpace(h.P(0.35f + (side - 0.35f) * 0.5f, 0, 0.95f), yaw, side - 0.35f, deep - 0.95f);
            if (!tall)
            {
                // Its back door is in this one.
                Furnish(RoomKind.Utility, right, seed);
                Furnish(seed % 3 == 0 ? RoomKind.Bedroom : backs[seed % backs.Length], new RoomSpace(h.P((-side + 0.25f) * 0.5f, 0, 0.95f), yaw, side + 0.25f, deep - 0.95f), seed + 1);
                Hang(h.P(-2f, up, 2.4f)); Hang(h.P(2.3f, up, 2.4f));
                // The loft, under the roof.
                var loft = new RoomSpace(at(0, 3.0f, back + 0.5f), yaw, 7.4f, 3.2f);
                Set("BedSingle", loft.P(-1.6f, 0, 3.1f), yaw, "Bedding", RoomPaints[(seed + 4) % 8]);
                Rug(loft, 0.3f, 1.6f, 1.6f, 1.2f, RoomPaints[(seed + 1) % 8]);
                Set("CubeShelf", loft.P(1.2f, 0, 3.1f), yaw);
                Prop("Crate", loft.P(-0.2f, 0, 2.6f), 30f);
                return;
            }
            Furnish(_pc.HasValue ? RoomKind.Office : backs[(seed / 2) % backs.Length], right, seed + 1);
            Hang(h.P(2.1f, up, 2.4f));
            Hang(h.P(-2.2f, up, 2.4f));
            AtLeftOfHall(h, side);
            // Upstairs: the ladder comes up into an open room, two doors on the other side.
            var u = new RoomSpace(at(0, 2.8f, back), yaw, 8f, 8f);
            var hall = new RoomSpace(at(0.85f, 2.8f, back), yaw - 90f, 8f, side - 0.85f);
            Inside(hall, 0f, -deep, deep, 2.75f, paint, -1.2f, -0.4f, 2.6f, 3.4f);
            Inside(u, 0.2f, 0.85f, side, 2.75f, paint);
            Furnish(RoomKind.Bedroom, new RoomSpace(hall.P((deep - 0.25f) * 0.5f, 0, 0.05f), yaw - 90f, deep + 0.15f, side - 0.9f), seed + 3);
            Furnish(RoomKind.Bathroom, new RoomSpace(hall.P(-0.25f - (deep - 0.25f) * 0.5f, 0, 0.05f), yaw + 270f, deep - 0.25f, side - 0.9f), seed + 5);
            Furnish(seed % 4 < 2 ? RoomKind.Office : RoomKind.Games, new RoomSpace(at(-0.9f, 2.8f, back - 1.3f), yaw + 90f, 4.4f, side - 0.9f), seed + 4);
            Hang(at(-2f, 5.4f, back - 1f)); Hang(at(2.4f, 5.4f, back - 2f)); Hang(at(2.4f, 5.4f, back + 2f));
        }

        void AtLeftOfHall(RoomSpace h, float side)
        {
            Set("Radiator", h.P(-0.4f, 0, 3.86f), h.Yaw);
            Set("ShoeBox", h.P(-1.5f, 0, 3.6f), h.Yaw + 20f, null, null, false);
        }

        /// <summary>A round lamp under the ceiling.</summary>
        protected void Hang(Vector3 p)
        {
            Make.Shape(PrimitiveType.Sphere, Geo, "Bulb", p - Vector3.up * 0.12f, new Vector3(0.34f, 0.22f, 0.34f), "Light");
            Lamp(p - Vector3.up * 0.35f, new Color(1f, 0.86f, 0.64f), 7.5f, 1.15f);
        }

        void FloorOf(RoomSpace r, string mat) => Deco("RoomFloor", r.P(0, 0.003f, r.D * 0.5f), new Vector3(r.W, 0.008f, r.D), mat, r.Yaw);

        /// <summary>Keep the corner at the front on the plus side free: that's where the door is.</summary>
        protected void Furnish(RoomKind kind, RoomSpace r, int seed)
        {
            Color a = RoomPaints[seed % RoomPaints.Length], b = RoomPaints[(seed * 3 + 2) % RoomPaints.Length];
            float w = r.W * 0.5f, d = r.D;
            switch (kind)
            {
                case RoomKind.Living:
                    AtBack(r, "TvStand", -0.1f);
                    Set("HomeSofa", r.P(-0.1f, 0, Mathf.Max(0.55f, d - 3.3f)), r.Yaw + 180f, "Couch", a);
                    Rug(r, -0.1f, d - 1.45f, 2.2f, 1.5f, b);
                    Set("CoffeeTable", r.P(-0.1f, 0, d - 1.4f), r.Yaw);
                    if (w > 1.9f) Set("Armchair", r.P(-w + 0.55f, 0, d - 1.2f), r.Yaw + 115f, "Couch", b);
                    Set("FloorLamp", r.P(-w + 0.3f, 0, d - 0.3f), r.Yaw);
                    if (w > 1.7f) Set("HousePlant", r.P(w - 0.35f, 0, d - 0.35f), r.Yaw + seed * 40f);
                    break;
                case RoomKind.Kitchen:
                    AtBack(r, "KitchenUnits", 0f, "KitchenDoor", Color.Lerp(a, Color.white, 0.25f));
                    Set("KitchenTable", r.P(0.1f, 0, d - 2.2f), r.Yaw + 8f);
                    foreach (float s in new[] { -1f, 1f }) Set("KitchenChair", r.P(0.1f + s * 0.35f, 0, d - 2.2f - s * 0.62f), r.Yaw + (s > 0 ? 180f : 0f) + seed * 31 % 30 - 15f);
                    Set("KitchenChair", r.P(-0.85f, 0, d - 2.35f), r.Yaw - 70f);
                    break;
                case RoomKind.Bedroom:
                    AtBack(r, "Bed", -w + 1.35f, "Bedding", a);
                    AtBack(r, "Nightstand", -w + 0.28f);
                    Set("TableLamp", r.P(-w + 0.28f, 0.505f, d - 0.2f), r.Yaw, null, null, false);
                    if (w > 1.9f) AtRight(r, "Wardrobe", d - 0.6f); else AtFront(r, "Wardrobe", -w + 0.6f);
                    Rug(r, Mathf.Min(w - 0.7f, 0.9f), 1.1f, 1.1f, 1.5f, b);
                    Picture(r.P(-w + 1.35f, 1.62f, d - 0.012f), r.Yaw, seed);
                    if (w > 1.9f) AtFront(r, "Dresser", -w + 0.8f);
                    break;
                case RoomKind.Kids:
                    AtBack(r, "BunkBed", -w + 0.6f, "Bedding", a);
                    if (w > 1.8f) { AtBack(r, "GamerDesk", 0.55f); Set("OfficeChair", r.P(0.5f, 0, d - 1.05f), r.Yaw + 200f, "Limb", b); Set("SmallPlant", r.P(1.1f, 0.74f, d - 0.2f), r.Yaw, null, null, false); }
                    Rug(r, 0.2f, 1.0f, 1.5f, 1.2f, b, 12f);
                    for (int i = 0; i < 7; i++) Deco("Block", r.P(-0.3f + i * 37 % 11 * 0.09f, 0.055f + (i > 4 ? 0.1f : 0f), 0.7f + i * 23 % 7 * 0.09f), Vector3.one * 0.1f, new[] { "Red", "Blue", "Yellow", "Green" }[i % 4], i * 29f);
                    AtFront(r, "CubeShelf", -w + 0.7f);
                    Picture(r.P(0.5f, 1.5f, d - 0.012f), r.Yaw, seed + 3, 0.8f);
                    break;
                case RoomKind.Bathroom:
                    FloorOf(r, "Tile");
                    AtBack(r, "Bathtub", -w + 0.95f);
                    AtRight(r, "Basin", d - 1.3f);
                    AtLeft(r, "Toilet", 0.75f);
                    AtRight(r, "Washer", d - 0.45f);
                    Rug(r, -w + 1.0f, d - 1.15f, 0.9f, 0.55f, a);
                    break;
                case RoomKind.Office:
                    if (_pc.HasValue) { WorkPlace(r.P(-0.1f, 0f, r.D - 0.02f), r.Yaw, _pc.Value, new Color(0.2f, 0.2f, 0.22f)); _pc = null; } else AtBack(r, "OfficeDesk", -0.1f);
                    Set("OfficeChair", r.P(-0.2f, 0, d - 1.05f), r.Yaw + 190f);
                    AtLeft(r, "KitCabinet", d - 0.4f);
                    AtLeft(r, "KitCabinet", d - 0.9f);
                    AtLeft(r, "Bookcase", 1.0f);
                    Set("WaterCooler", r.P(w - 0.3f, 0, d), r.Yaw);
                    Picture(r.P(-0.1f, 1.72f, d - 0.012f), r.Yaw, seed);
                    break;
                case RoomKind.Gym:
                    Deco("GymMat", r.P(0, 0.012f, d * 0.5f), new Vector3(r.W - 0.5f, 0.02f, d - 0.6f), "Mat", r.Yaw).GetComponent<Renderer>().sharedMaterial = Shared("Mat", new Color(0.16f, 0.17f, 0.2f));
                    AtBack(r, "DumbbellRack", -w + 0.75f);
                    Set("WeightBench", r.P(-0.35f + (w > 1.9f ? 0.1f : 0.3f), 0.02f, d - 1.35f), r.Yaw - 90f);
                    if (w > 1.9f) Set("Treadmill", r.P(-w + 0.55f, 0.02f, 1.0f), r.Yaw + 180f);
                    Deco("Glass", r.P(w - 0.02f, 1.25f, d - 0.9f), new Vector3(0.02f, 1.5f, 1.3f), "BathMirror", r.Yaw);
                    break;
                case RoomKind.Games:
                    Set("PoolTable", r.P(-0.25f, 0, d - 1.2f), r.Yaw + 90f, "Felt", Color.Lerp(a, Color.black, 0.2f)).transform.localScale = Vector3.one * 0.86f;
                    AtFront(r, "ArcadeCab", -w + 0.5f);
                    if (w > 1.9f) Set("Jukebox", r.P(w - 0.5f, 0, d - 0.35f), r.Yaw);
                    Picture(r.P(-0.6f, 1.6f, d - 0.012f), r.Yaw, seed + 1);
                    break;
                case RoomKind.Utility:
                    FloorOf(r, "Tile");
                    AtLeft(r, "Washer", d - 0.4f);
                    AtLeft(r, "CubeShelf", d - 1.4f);
                    Set("ShoeBox", r.P(-w + 0.2f, 0.395f, d - 1.3f), r.Yaw + 80f, null, null, false);
                    Set("MountainBike", r.P(w - 0.32f, 0, d - 1.0f), r.Yaw + 184f);
                    AtFront(r, "Radiator", -w + 0.9f);
                    break;
                case RoomKind.Studio:
                    Rug(r, -0.2f, d * 0.5f, 2.2f, 1.7f, b);
                    Set("DrumKit", r.P(-w + 1.0f, 0, d - 0.95f), r.Yaw);
                    Set("GuitarStand", r.P(0.55f, 0, d - 0.6f), r.Yaw - 15f);
                    AtBack(r, "Amp", 1.15f);
                    Set("MicStand", r.P(0.2f, 0, 0.9f), r.Yaw + 180f);
                    Picture(r.P(0.4f, 1.6f, d - 0.012f), r.Yaw, seed + 6);
                    break;
            }
        }

        /// <summary>A wall inside a house, along its front, with a gap for a door from g0 to g1. x0 to x1 as seen from the front, at this depth.</summary>
        protected void Inside(RoomSpace r, float z, float x0, float x1, float high, string mat, params float[] gaps)
        {
            const float T = 0.05f, Door = 2.05f;
            float at = x0;
            for (int i = 0; i <= gaps.Length; i += 2)
            {
                float to = i < gaps.Length ? gaps[i] : x1;
                if (to - at > 0.03f) BoxAt("Inside", r.P((at + to) * 0.5f, high * 0.5f, z), new Vector3(to - at, high, T * 2f), r.Yaw, mat);
                if (i >= gaps.Length) break;
                if (high - Door > 0.05f) BoxAt("Inside", r.P((gaps[i] + gaps[i + 1]) * 0.5f, (Door + high) * 0.5f, z), new Vector3(gaps[i + 1] - gaps[i], high - Door, T * 2f), r.Yaw, mat);
                foreach (float e in new[] { gaps[i], gaps[i + 1] }) Deco("Jamb", r.P(e, Door * 0.5f, z), new Vector3(0.07f, Door, T * 2f + 0.05f), "PaintWhite", r.Yaw);
                Deco("Jamb", r.P((gaps[i] + gaps[i + 1]) * 0.5f, Door, z), new Vector3(gaps[i + 1] - gaps[i] + 0.07f, 0.07f, T * 2f + 0.05f), "PaintWhite", r.Yaw);
                // A real door in it, when it's as wide as a door.
                float gap = gaps[i + 1] - gaps[i];
                if (gap > 0.6f && gap < 1.2f) SwingDoor.Hang(Dynamic, "InnerDoor", r.P(gaps[i] + 0.035f, 0.004f, z), r.Yaw + 90f, 82f, (gap - 0.075f) / 0.97f, 1f);
                at = gaps[i + 1];
            }
        }
    }
}
