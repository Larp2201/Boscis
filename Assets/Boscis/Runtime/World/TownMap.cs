using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// Sandbox: an open-world town. Streets in a 3x3 grid of blocks with houses with gardens, shops, a park with a pond,
    /// a skate plaza with quarter pipes, a town hall with a clock tower to climb and parked cars. You spawn in the middle plaza.
    /// </summary>
    public class TownMap : CityMap
    {
        const float Block = 30f, Road = 10f;

        public override bool Nights => true;

        /// <summary>Crossroads 0..3 both ways.</summary>
        static Vector3 Cross(Vector2Int c)
        {
            const float half = (3 * Block + 4 * Road) / 2f;
            return new Vector3(-half + Road / 2 + c.x * (Block + Road), -0.2f, -half + Road / 2 + c.y * (Block + Road));
        }

        protected override void AfterBuild()
        {
            var spots = new System.Collections.Generic.List<Vector3>();
            foreach (int x in new[] { -1, 0, 1 })
                foreach (int z in new[] { -1, 0, 1 })
                    foreach (int s in new[] { -1, 1 }) spots.Add(new Vector3(x * (Block + Road) + s * 13.4f, 0.05f, z * (Block + Road) + s * 13.4f));
            Dynamic.gameObject.AddComponent<Nightlife>().Init(spots.ToArray(), Cross, 4);
        }

        /// <summary>A street light, and the light it gives when it's dark.</summary>
        void Post(Vector3 at, float yaw)
        {
            Prop("LampPost", at, yaw, true);
            Lamp(at + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 3.7f, 0.75f), new Color(1f, 0.8f, 0.5f), 11f, 1.25f);
        }

        protected override void BuildGeometry()
        {
            Id = "town";
            Sky = new Color(0.52f, 0.76f, 0.98f);
            Fog = true;
            FogColor = new Color(0.72f, 0.84f, 0.95f);
            FogStart = 60f;
            FogEnd = 180f;

            float span = 3 * Block + 4 * Road, half = span / 2f;
            Land(Hills, -190, 190, -190, 190, 5f, "Grass", (x, z) => 0.86f + 0.14f * Mathf.PerlinNoise(x * 0.06f + 9f, z * 0.06f + 4f));
            Fence(-148, 148, -148, 148, -1, 70);
            Box("Roads", new Vector3(-half, -0.4f, -half), new Vector3(half, -0.2f, half), "Asphalt");
            var rng = new System.Random(77);
            Color[] paints = { new Color(0.7f, 0.1f, 0.1f), new Color(0.1f, 0.25f, 0.7f), new Color(0.9f, 0.9f, 0.9f), new Color(0.15f, 0.15f, 0.15f), new Color(0.95f, 0.75f, 0.1f) };

            for (int bx = 0; bx < 3; bx++)
            for (int bz = 0; bz < 3; bz++)
            {
                float x0 = -half + Road + bx * (Block + Road), z0 = -half + Road + bz * (Block + Road);
                var c = new Vector3(x0 + Block / 2, 0, z0 + Block / 2);
                // Sidewalk slab around each block
                Box("Sidewalk", new Vector3(x0, -0.2f, z0), new Vector3(x0 + Block, 0f, z0 + Block), "Sidewalk");
                if (bx == 1 && bz == 1) { Plaza(c); PlazaExtras(c); }
                else if (bx == 0 && bz == 2) Park(c);
                else if (bx == 2 && bz == 0) TownHall(c);
                else if (bx == 2 && bz == 1) SkatePark(c);
                else Houses(x0, z0, rng, bx * 3 + bz);
                // Lamp posts at block corners
                Post(new Vector3(x0 + 1, 0, z0 + 1), 225);
                Post(new Vector3(x0 + Block - 1, 0, z0 + Block - 1), 45);
            }

            // Road markings and parked cars
            for (int i = 0; i < 4; i++)
            {
                float k = -half + Road / 2 + i * (Block + Road);
                for (int j = 0; j < 3; j++)
                {
                    if (rng.NextDouble() < 0.5)
                        ParkedCar(new Vector3(k + 3f, -0.2f, -half + Road + j * (Block + Road) + 8f), 0, paints[rng.Next(paints.Length)]);
                    if (rng.NextDouble() < 0.5)
                        ParkedCar(new Vector3(-half + Road + j * (Block + Road) + 18f, -0.2f, k - 3f), 90, paints[rng.Next(paints.Length)]);
                }
            }

            Streets(half, span);
            Country(rng);
            Airfield();
            PlaneRoom = 62f;
            Spawn = new Pose(new Vector3(0, 0, -4f), Quaternion.identity);
            for (int i = 0; i < 8; i++) RunnerSpawns.Add(new Vector3(-10 + i * 3, 0.05f, 10.6f));
            MonsterSpawns.Add(new Vector3(40, 0, 40));
        }

        static readonly Color[] Fronts =
        {
            new Color(0.91f, 0.79f, 0.63f), new Color(0.62f, 0.76f, 0.86f), new Color(0.86f, 0.62f, 0.58f), new Color(0.68f, 0.78f, 0.62f),
            new Color(0.93f, 0.85f, 0.55f), new Color(0.9f, 0.89f, 0.85f), new Color(0.76f, 0.68f, 0.82f),
        };

        /// <summary>Four plots, two on each street. A house has a garden with a fence round it; a shop stands right at the pavement.</summary>
        void Houses(float x0, float z0, System.Random rng, int seed)
        {
            for (int i = 0; i < 4; i++)
            {
                bool north = i >= 2;
                float yaw = north ? 0f : 180f;
                var q = Quaternion.Euler(0, yaw, 0);
                // The middle of the plot's edge on the street, and from there: x along it, -z into the plot.
                var gate = new Vector3(x0 + 7.6f + i % 2 * 14.8f, 0, north ? z0 + Block : z0);
                System.Func<float, float, float, Vector3> at = (x, y, deep) => gate + q * new Vector3(x, y, -deep);
                bool shop = (seed * 5 + i * 3) % 8 == 1;
                if (shop)
                {
                    Prop("Store", at(0, 0, 7.4f), yaw);
                    Sign(Shops[(seed + i) % Shops.Length], at(0, 3.72f, 7.4f - 4.5f - 0.13f), yaw, 0.62f, new Color(0.55f, 0.08f, 0.06f));
                    Hang(at(2.4f, 3.8f, 7f)); Hang(at(-2.4f, 3.8f, 8f));
                    Prop("Vending", at(-4.1f, 0, 2.35f), yaw);
                    Prop("Bench", at(3.4f, 0, 2.2f), yaw);
                    Prop("Tree", at(-7f, 0, 9f + i), seed * 50);
                    continue;
                }
                // The garden, and the way to the door.
                Vector3 a = at(-7.1f, -0.01f, 1.9f), b = at(7.1f, 0.035f, 14.6f);
                Box("Lawn", Vector3.Min(a, b), Vector3.Max(a, b), "Grass");
                a = at(-0.75f, -0.01f, 1.2f); b = at(0.75f, 0.05f, 4f);
                Box("Path", Vector3.Min(a, b), Vector3.Max(a, b), "Concrete");
                bool tall = (seed + i) % 2 == 0;
                float back = tall ? 9.4f : 9.5f;
                var paint = Fronts[(seed * 2 + i * 3) % Fronts.Length];
                Prop(tall ? "Townhouse" : "Cottage", at(0, 0, back), yaw, true, null, "HouseA", paint);
                foreach (float x in new[] { -5.7f, -3.3f, 3.3f, 5.7f }) Prop("PicketFence", at(x * 0.98f, 0.03f, 1.95f), yaw);
                foreach (int s in new[] { -1, 1 })
                    for (int k = 0; k < 3; k++) Prop("PicketFence", at(s * 7.05f, 0.03f, 3.2f + k * 2.4f), yaw + 90f);
                Prop("Mailbox", at(1.35f, 0, 1.35f), yaw + 90f);
                foreach (int s in new[] { -1, 1 }) Prop("Bush", at(s * 4.0f, 0.02f, 4.55f), i * 80 + s * 40).transform.localScale = Vector3.one * (0.8f + (float)rng.NextDouble() * 0.35f);
                Prop("Tree", at(i % 2 == 0 ? -5.9f : 5.9f, 0.03f, 3.5f), seed * 40 + i * 17);
                Rooms(at, yaw, back, tall, seed + i);
            }
            Prop("Hydrant", new Vector3(x0 + 15f, 0, z0 + 0.7f), 180f);
        }

        static readonly string[] Shops = { "BANANAS", "HAIR & FUR", "NOSE JOBS", "HARDWARE", "PIZZA" };

        /// <summary>Somebody lives there.</summary>
        void Rooms(System.Func<float, float, float, Vector3> at, float yaw, float back, bool tall, int seed)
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
            Furnish(backs[(seed / 2) % backs.Length], right, seed + 1);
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
        void Hang(Vector3 p)
        {
            Make.Shape(PrimitiveType.Sphere, Geo, "Bulb", p - Vector3.up * 0.12f, new Vector3(0.34f, 0.22f, 0.34f), "Light");
            Lamp(p - Vector3.up * 0.35f, new Color(1f, 0.86f, 0.64f), 7.5f, 1.15f);
        }

        void Plaza(Vector3 c)
        {
            Box("PlazaTiles", c + new Vector3(-14, 0f, -14), c + new Vector3(14, 0.05f, 14), "HubFloor");
            // Quarter pipes facing each other, a box in between.
            foreach (int s in new[] { -1, 1 })
                for (int i = 0; i < 2; i++) Prop("QuarterPipe", c + new Vector3(s * 10f, 0.04f, 4.2f + i * 3.6f), s * -90f);
            Box("FunBox", c + new Vector3(-1.6f, 0, 4), c + new Vector3(1.6f, 0.8f, 8), "Concrete");
            foreach (int s in new[] { -1, 1 }) Ramp(c + new Vector3(s * 4.1f, 0.03f, 6), c + new Vector3(s * 1.6f, 0.8f, 6), 4f, "Concrete");
            Grind(c + new Vector3(-6, 0.55f, -6f), c + new Vector3(6, 0.55f, -6f), 0.5f);
            Leave(SpawnItem.Skateboard, c + new Vector3(3f, 0.06f, -2.4f), 60f);
            Leave(SpawnItem.Escooter, c + new Vector3(-3.4f, 0.06f, -2.2f), 20f);
            Leave(SpawnItem.Ebike, c + new Vector3(-5.4f, 0.06f, -1.8f), 15f);
            Leave(SpawnItem.GoKart, c + new Vector3(5.6f, 0.06f, -1.8f), -10f);
            Prop("Bench", c + new Vector3(-10, 0.05f, -10), 45, true);
            Prop("Bench", c + new Vector3(10, 0.05f, -10), -45, true);
            Prop("Fountain", c + new Vector3(0, 0.05f, -10.4f), 0);
            Spring.Create(Dynamic, c + new Vector3(0, 1.98f, -10.4f));
            foreach (int s in new[] { -1, 1 })
            {
                foreach (float z in new[] { -12.6f, 12.6f }) { Round("Planter", c + new Vector3(s * 12.4f, 0.3f, z), 0.95f, 0.6f, "Planter", true, true); Prop("Tree", c + new Vector3(s * 12.4f, 0.55f, z), z * 9f); }
                Prop("Bush", c + new Vector3(s * 4.2f, 0.04f, -12.2f), s * 50f);
            }
        }

        /// <summary>Thirty metres of concrete: big quarters at both ends, a pyramid with a rail over it, steps, ledges, a spine and a small half pipe.</summary>
        void SkatePark(Vector3 c)
        {
            System.Func<float, float, float, Vector3> v = (x, y, z) => c + new Vector3(x, y, z);
            Box("SkateFloor", v(-14.6f, 0f, -14.6f), v(14.6f, 0.04f, 14.6f), "Concrete");
            // Both ends
            Quarter(v(-1.5f, 0.04f, 9.9f), -90f, 25f, 1.7f, 2.1f, 2.2f, "Concrete");
            Quarter(v(4f, 0.04f, -9.9f), 90f, 16f, 1.3f, 1.8f, 2.6f, "Concrete");
            // The pyramid in the middle: four slopes, a flat top, a rail and a ledge
            Extrude("Pyramid", new[] { new Vector2(-4.6f, -0.1f), new Vector2(-4.6f, 0f), new Vector2(-1.7f, 0.85f), new Vector2(1.7f, 0.85f), new Vector2(4.6f, 0f), new Vector2(4.6f, -0.1f) }, v(-3f, 0.04f, 1.2f), 90f, 3.4f, "Concrete");
            Extrude("PyramidSide", new[] { new Vector2(-4.4f, -0.1f), new Vector2(-4.4f, 0f), new Vector2(-1.7f, 0.85f), new Vector2(1.7f, 0.85f), new Vector2(4.4f, 0f), new Vector2(4.4f, -0.1f) }, v(-3f, 0.045f, 1.2f), 0f, 3.4f, "Concrete");
            Grind(v(-3f, 1.32f, -0.4f), v(-3f, 1.32f, 2.8f), 0.45f);
            // Steps with a handrail and a wide ledge next to them
            Box("Deck", v(8f, 0f, 1.5f), v(14.4f, 1.04f, 7.2f), "Concrete");
            for (int i = 0; i < 5; i++) Box("Step", v(9.6f, 0f, 1.5f - (i + 1) * 0.42f), v(13f, 1.04f - (i + 1) * 0.2f, 1.5f - i * 0.42f), "Concrete");
            Grind(v(11.3f, 1.62f, 2.0f), v(11.3f, 0.62f, -1.0f), 0.55f);
            Extrude("Hubba", new[] { new Vector2(0.6f, 0f), new Vector2(0.6f, 1.5f), new Vector2(0f, 1.5f), new Vector2(-2.4f, 0.45f), new Vector2(-2.4f, 0f) }, v(8.9f, 0.04f, 1.5f), -90f, 1.0f, "Red");
            Grind(v(8.4f, 1.55f, 1.5f), v(8.4f, 0.5f, -0.9f));
            Extrude("Bank", new[] { new Vector2(-3.4f, -0.1f), new Vector2(-3.4f, 0f), new Vector2(0f, 1.0f), new Vector2(0f, -0.1f) }, v(8f, 0.04f, 4.4f), 0f, 5.6f, "Concrete");
            // Ledges and a flat bar
            foreach (float x in new[] { -11.5f, -8.9f })
            {
                Box("Ledge", v(x - 0.4f, 0f, -5f), v(x + 0.4f, 0.46f, 0.2f), x < -10f ? "Blue" : "Yellow");
                foreach (int s in new[] { -1, 1 }) Grind(v(x + s * 0.4f, 0.46f, -5f), v(x + s * 0.4f, 0.46f, 0.2f), 0f, 0.04f);
            }
            Grind(v(-1f, 0.42f, -6.2f), v(-7f, 0.42f, -6.2f), 0.38f);
            // A spine: two quarters back to back
            Quarter(v(2.6f, 0.04f, -5.3f), 0f, 4.4f, 0.95f, 1.5f, 0.06f, "Concrete");
            Quarter(v(5.25f, 0.04f, -5.3f), 180f, 4.4f, 0.95f, 1.5f, 0.06f, "Concrete");
            // Somebody has been here with spray cans
            Box("Wall", v(-14.6f, 0f, 3.6f), v(-14.2f, 2.6f, 9f), "Brick", false);
            string[] spray = { "NeonPink", "NeonBlue", "NeonGreen", "NeonOrange", "Yellow" };
            for (int i = 0; i < 12; i++) Deco("Paint", v(-14.19f, 0.6f + i * 0.61f % 1.5f, 4.1f + i * 0.39f), new Vector3(0.012f, 0.24f + i % 3 * 0.2f, 0.5f + i % 4 * 0.16f), spray[i % 5]);
            Sign("SKATE", v(-14.17f, 1.6f, 6.3f), 90f, 0.95f, Color.white);
            foreach (float z in new[] { -12f, 12.9f }) foreach (float x in new[] { -13.4f, 13.4f }) Prop("LampPost", v(x, 0.04f, z), x > 0 ? 225f : 45f);
            Prop("Bench", v(-12.6f, 0.04f, -8.6f), 90f);
            Prop("Vending", v(-13.7f, 0.04f, 4.3f), 90f);
            Leave(SpawnItem.Skateboard, v(-6f, 0.05f, -9f), 10f);
            Leave(SpawnItem.Skateboard, v(-7.2f, 0.05f, -9.4f), -20f);
            Leave(SpawnItem.Skateboard, v(-8.4f, 0.05f, -9f), 5f);
            Leave(SpawnItem.Escooter, v(-10f, 0.05f, -9.4f), 90f);
            Leave(SpawnItem.Ebike, v(-10.6f, 0.05f, -11f), 90f);
        }

        /// <summary>South of the town: a strip of tarmac, a shed and two planes.</summary>
        void Airfield()
        {
            const float z = -98f;
            Box("Runway", new Vector3(-78f, -0.44f, z - 7f), new Vector3(78f, -0.36f, z + 7f), "Asphalt");
            for (int i = -9; i <= 9; i++) Deco("RunwayLine", new Vector3(i * 7.6f, -0.355f, z), new Vector3(3.6f, 0.01f, 0.35f), "White");
            foreach (int s in new[] { -1, 1 }) for (int k = -3; k <= 3; k++) Deco("Threshold", new Vector3(s * 74f, -0.355f, z + k * 1.7f), new Vector3(5f, 0.01f, 0.7f), "White");
            foreach (int s in new[] { -1, 1 }) for (int i = -7; i <= 7; i++) Make.Shape(PrimitiveType.Sphere, Geo, "RunwayLight", new Vector3(i * 10.4f, -0.3f, z + s * 7.4f), Vector3.one * 0.22f, "NightGlow");
            Box("Apron", new Vector3(-24f, -0.43f, z + 7f), new Vector3(24f, -0.365f, z + 24f), "Concrete");
            Box("Taxi", new Vector3(-3.5f, -0.42f, z + 24f), new Vector3(3.5f, -0.35f, -65f), "Asphalt");
            // The shed: a round roof on two walls, open in front
            var roof = new System.Collections.Generic.List<Vector2>();
            for (int i = 0; i <= 14; i++) { float a = Mathf.PI * i / 14f; roof.Add(new Vector2(-Mathf.Cos(a) * 7.2f, Mathf.Sin(a) * 4.6f)); }
            for (int i = 14; i >= 0; i--) { float a = Mathf.PI * i / 14f; roof.Add(new Vector2(-Mathf.Cos(a) * 6.95f, Mathf.Sin(a) * 4.38f)); }
            Extrude("Hangar", roof.ToArray(), new Vector3(-14f, -0.4f, z + 19f), 0f, 10f, "Metal");
            Box("HangarBack", new Vector3(-21f, -0.4f, z + 23.8f), new Vector3(-7f, 2.4f, z + 24f), "Metal", false);
            Prop("LampPost", new Vector3(8f, -0.36f, z + 22f), 180f);
            Prop("Barrel", new Vector3(-8.6f, -0.36f, z + 20f), 0f);
            Prop("Barrel", new Vector3(-8.7f, -0.36f, z + 21f), 40f);
            // A windsock
            Make.Shape(PrimitiveType.Cylinder, Geo, "Pole", new Vector3(19f, 1.6f, z + 12f), new Vector3(0.1f, 2f, 0.1f), "White", true);
            Deco("Sock", new Vector3(18.1f, 3.3f, z + 12f), new Vector3(1.8f, 0.4f, 0.4f), "Orange", 0f);
            Leave(SpawnItem.Plane, new Vector3(-14f, -0.36f, z + 18f), 180f);
            Leave(SpawnItem.Plane, new Vector3(4f, -0.36f, z + 15f), 200f);
            Leave(SpawnItem.Bomber, new Vector3(20f, -0.36f, z + 17f), 190f);
            Leave(SpawnItem.Ebike, new Vector3(12f, -0.36f, z + 20f), 180f);
        }

        void Park(Vector3 c)
        {
            Box("ParkGrass", c + new Vector3(-14.5f, 0f, -14.5f), c + new Vector3(14.5f, 0.06f, 14.5f), "Grass");
            Round("Pond", c + new Vector3(3, 0.07f, 4), 4.8f, 0.02f, "Water", false);
            for (int i = 0; i < 22; i++)
            {
                float a = i * Mathf.PI * 2f / 22f;
                Prop("Boulder", c + new Vector3(3 + Mathf.Cos(a) * 4.9f, 0.02f, 4 + Mathf.Sin(a) * 4.9f), i * 77f).transform.localScale = Vector3.one * (0.24f + i % 3 * 0.07f);
            }
            for (int i = 0; i < 9; i++)
                Prop("Tree", c + new Vector3(-11.5f + (i % 3) * 4.2f + i % 2, 0.06f, -11 + (i / 3) * 5.5f + i % 3), i * 33, true);
            for (int i = 0; i < 6; i++) Prop("Bush", c + new Vector3(-12.6f, 0.05f, 1f + i * 2.1f), i * 65f);
            Prop("Bench", c + new Vector3(3, 0.06f, -3), 0, true);
            Prop("Slide", c + new Vector3(9.5f, 0.06f, -10f), 0f);
        }

        /// <summary>Outside the town: trees, and hills all round.</summary>
        void Country(System.Random rng)
        {
            for (int i = 0; i < 54; i++)
            {
                float a = i * 2.39996f, r = 78f + (float)rng.NextDouble() * 52f;
                var p = new Vector3(Mathf.Cos(a) * r, -0.42f, Mathf.Sin(a) * r);
                if (Mathf.Abs(p.x) < 72f && Mathf.Abs(p.z) < 72f || p.z < -76f && Mathf.Abs(p.x) < 104f) continue;
                p.y = Hills(p.x, p.z) - 0.02f;
                Prop(i % 4 == 3 ? "Bush" : "Tree", p, i * 41f).transform.localScale = Vector3.one * (1f + (float)rng.NextDouble() * 0.7f);
            }
        }

        /// <summary>The ground outside the streets: flat as far as the airfield, then real hills.</summary>
        static float Hills(float x, float z)
        {
            float far = Mathf.Max(Mathf.Abs(x) - 100f, Mathf.Max(z - 78f, -z - 114f)), h = -0.41f;
            if (far > 0f) h += far * far * 0.0045f + Mathf.PerlinNoise(x * 0.026f + 8f, z * 0.026f + 3f) * Mathf.Min(20f, far * 0.45f);
            return h;
        }

        /// <summary>The town hall: steps, pillars, a council room, and a clock tower with balconies all the way up to the bell.</summary>
        void TownHall(Vector3 c)
        {
            Box("HallLawn", c + V(-13.6f, 0, -13.6f), c + V(13.6f, 0.03f, 13.6f), "Grass");
            Box("HallPath", c + V(-3.2f, 0, 3f), c + V(3.2f, 0.05f, 15f), "Limestone");
            var m = new Mason(Geo, "Town hall", c + V(0, 0, 3.5f), 180f) { Grime = 1f };
            const float W = 10.5f, D = 11f, F = 0.9f, H = 6.4f, R = F + H; // half as wide, deep, floor, high, roof
            const string Wall = "Brick", Stone = "Limestone";
            m.Box(Stone, -W - 0.3f, 0, -0.3f, W + 0.3f, F, D + 0.3f);
            for (int i = 0; i < 5; i++) m.Box(Stone, -4.6f, 0, -3.3f - (5 - i) * 0.36f, 4.6f, F * (i + 1) / 5f - (i == 4 ? 0.001f : 0f), i == 4 ? -0.3f : -3.3f - (4 - i) * 0.36f);
            // Walls with a doorway in front, and tall windows between stone strips
            m.Box(Wall, -W, F, 0, -1.3f, R, 0.35f); m.Box(Wall, 1.3f, F, 0, W, R, 0.35f); m.Box(Wall, -1.3f, F + 3.1f, 0, 1.3f, R, 0.35f, true, Mason.Side.None);
            m.Box(Wall, -W, F, D - 0.35f, W, R, D); foreach (int s in new[] { -1, 1 }) m.Box(Wall, s < 0 ? -W : W - 0.35f, F, 0.35f, s < 0 ? -W + 0.35f : W, R, D - 0.35f);
            foreach (int s in new[] { -1, 1 }) m.Box(Stone, s * 1.45f - 0.2f, F, -0.1f, s * 1.45f + 0.2f, F + 3.3f, 0.1f);
            m.Box(Stone, -1.8f, F + 3.1f, -0.16f, 1.8f, F + 3.5f, 0.1f, true, Mason.Side.None);
            for (int side = 0; side < 4; side++)
            {
                m.At = side == 0 ? Vector3.zero : side == 1 ? V(-W, 0, D / 2) : side == 2 ? V(0, 0, D) : V(W, 0, D / 2); m.Turn = Quaternion.Euler(0, side * 90f, 0);
                foreach (float x in side % 2 == 0 ? new[] { -8.8f, -6.3f, -3.8f, 3.8f, 6.3f, 8.8f } : new[] { -3.6f, 0f, 3.6f })
                {
                    m.Flat("Window", x - 0.6f, F + 1f, x + 0.6f, F + 4.4f, -0.02f); m.Box(Stone, x - 0.8f, F + 0.8f, -0.14f, x + 0.8f, F + 1f, 0.02f); m.Box(Stone, x - 0.8f, F + 4.4f, -0.12f, x + 0.8f, F + 4.75f, 0.02f, true, Mason.Side.None);
                    foreach (int e in new[] { -1, 1 }) m.Box(Stone, x + e * 0.7f - 0.1f, F + 1f, -0.1f, x + e * 0.7f + 0.1f, F + 4.4f, 0.02f, false);
                    // The same window from inside
                    if (side != 2 || Mathf.Abs(x) > 5f) { m.Quad("White", V(x + 0.72f, F + 0.9f, 0.4f), V(x + 0.72f, F + 4.5f, 0.4f), V(x - 0.72f, F + 4.5f, 0.4f), V(x - 0.72f, F + 0.9f, 0.4f), false); m.Quad("Window", V(x + 0.6f, F + 1f, 0.42f), V(x + 0.6f, F + 4.4f, 0.42f), V(x - 0.6f, F + 4.4f, 0.42f), V(x - 0.6f, F + 1f, 0.42f), false); }
                    m.Flat("White", x - 0.03f, F + 1f, x + 0.03f, F + 4.4f, -0.04f); for (int k = 1; k < 4; k++) m.Flat("White", x - 0.6f, F + 1f + k * 0.85f - 0.03f, x + 0.6f, F + 1f + k * 0.85f + 0.03f, -0.04f);
                }
            }
            m.At = Vector3.zero; m.Turn = Quaternion.identity;
            // Plaster and wood panels inside, and a white ceiling
            m.Box("Wall", -W + 0.35f, F, D - 0.38f, W - 0.35f, R, D - 0.35f, false); foreach (int s in new[] { -1, 1 }) { m.Box("Wall", s < 0 ? -W + 0.35f : W - 0.38f, F, 0.35f, s < 0 ? -W + 0.38f : W - 0.35f, R, D - 0.35f, false); m.Box("Wall", s < 0 ? -W + 0.35f : 1.3f, F, 0.35f, s < 0 ? -1.3f : W - 0.35f, R, 0.38f, false); m.Box("Wood", s < 0 ? -W + 0.38f : W - 0.41f, F, 0.38f, s < 0 ? -W + 0.41f : W - 0.38f, F + 0.8f, D - 0.38f, false); }
            m.Quad("White", V(-W + 0.35f, R - 0.02f, 0.35f), V(W - 0.35f, R - 0.02f, 0.35f), V(W - 0.35f, R - 0.02f, D - 0.35f), V(-W + 0.35f, R - 0.02f, D - 0.35f));
            // Roof with an edge you can sit on
            m.Box(Stone, -W - 0.45f, R, -0.45f, W + 0.45f, R + 0.35f, D + 0.45f, true, Mason.Side.None);
            foreach (int s in new[] { -1, 1 }) m.Box(Stone, s < 0 ? -W - 0.45f : W + 0.15f, R + 0.35f, -0.45f, s < 0 ? -W - 0.15f : W + 0.45f, R + 1f, D + 0.45f);
            m.Box(Stone, -W - 0.15f, R + 0.35f, -0.45f, W + 0.15f, R + 1f, -0.15f); m.Box(Stone, -W - 0.15f, R + 0.35f, D + 0.15f, W - 1.9f, R + 1f, D + 0.45f);
            // The porch: six pillars and a pointed gable
            for (int i = 0; i < 6; i++) { float x = -4.1f + i * 1.64f; m.Box(Stone, x - 0.36f, F, -3f, x + 0.36f, F + 0.25f, -2.28f); m.Round(Stone, V(x, F + 0.25f, -2.64f), 0.3f, 0.25f, 4.1f, 12); m.Box(Stone, x - 0.36f, F + 4.35f, -3f, x + 0.36f, F + 4.6f, -2.28f, true, Mason.Side.None); }
            m.Box(Stone, -4.8f, F + 4.6f, -3.2f, 4.8f, F + 5.3f, 0f, true, Mason.Side.None);
            m.Quad(Stone, V(-5f, F + 5.3f, -3.3f), V(0, F + 7.1f, -3.3f), V(0, F + 7.1f, -3.3f), V(5f, F + 5.3f, -3.3f));
            m.Hexa("Zinc", V(-5.2f, F + 5.3f, -3.45f), V(0, F + 7.2f, -3.45f), V(0, F + 7.36f, -3.45f), V(-5.2f, F + 5.46f, -3.45f), V(-5.2f, F + 5.3f, 0.2f), V(0, F + 7.2f, 0.2f), V(0, F + 7.36f, 0.2f), V(-5.2f, F + 5.46f, 0.2f));
            m.Hexa("Zinc", V(0, F + 7.2f, -3.45f), V(5.2f, F + 5.3f, -3.45f), V(5.2f, F + 5.46f, -3.45f), V(0, F + 7.36f, -3.45f), V(0, F + 7.2f, 0.2f), V(5.2f, F + 5.3f, 0.2f), V(5.2f, F + 5.46f, 0.2f), V(0, F + 7.36f, 0.2f));
            SignOn(m, "TOWN HALL", V(0, F + 4.95f, -3.23f), 0.6f, new Color(0.3f, 0.2f, 0.12f));
            // Inside: benches, a long desk, a carpet, and a very proud portrait
            m.Box("Plank", -W + 0.35f, F, 0.35f, W - 0.35f, F + 0.02f, D - 0.35f, true, Mason.Side.Bottom); m.Box("RoyalRed", -1.1f, F + 0.02f, -0.2f, 1.1f, F + 0.035f, D - 3.2f, false);
            m.Box("Wood", -4f, F, D - 2.8f, 4f, F + 1.05f, D - 2.1f); m.Box("Gold", -4.1f, F + 1.05f, D - 2.9f, 4.1f, F + 1.12f, D - 2f, true, Mason.Side.None);
            m.Flat("Gold", -1.1f, F + 2f, 1.1f, F + 4.6f, D - 0.42f); m.Flat("Purple", -0.95f, F + 2.15f, 0.95f, F + 4.45f, D - 0.43f); m.Flat("Fur", -0.5f, F + 2.5f, 0.5f, F + 3.9f, D - 0.44f); m.Flat("Belly", -0.36f, F + 2.8f, 0.36f, F + 3.5f, D - 0.46f); m.Flat("Nose", -0.14f, F + 2.55f, 0.14f, F + 3.25f, D - 0.48f); foreach (int s in new[] { -1, 1 }) m.Flat("Black", s * 0.2f - 0.05f, F + 3.28f, s * 0.2f + 0.05f, F + 3.4f, D - 0.48f);
            for (int r = 0; r < 3; r++) foreach (int s in new[] { -1, 1 }) { float z = 2.2f + r * 1.7f, x = s * 4.4f; m.Box("Wood", x - 2.6f, F + 0.42f, z, x + 2.6f, F + 0.5f, z + 0.5f, true, Mason.Side.None); m.Box("Wood", x - 2.6f, F, z + 0.02f, x - 2.45f, F + 0.42f, z + 0.48f); m.Box("Wood", x + 2.45f, F, z + 0.02f, x + 2.6f, F + 0.42f, z + 0.48f); m.Box("Wood", x - 2.6f, F + 0.6f, z - 0.05f, x + 2.6f, F + 1f, z + 0.02f, true, Mason.Side.None); }
            // Stairs up the back wall to the roof
            const int N = 24; for (int i = 0; i < N; i++) { float x = -W + 1.6f + i * (W * 2 - 3.6f) / N, x2 = x + (W * 2 - 3.6f) / N, y = (R + 0.35f) * (i + 1) / N; m.Box("Concrete", x, 0, D + 0.45f, x2, y, D + 1.95f); }
            m.Box("Concrete", W - 2f, 0, D + 0.45f, W + 0.45f, R + 0.35f, D + 1.95f);
            m.Done();
            foreach (float x in new[] { -5f, 5f }) { LightPanel(On(m, V(x, F + 5f, 5f)), V(1.6f, 0.08f, 1.6f), new Color(1f, 0.94f, 0.82f)); Lamp(On(m, V(x, F + 4.4f, 5f)), new Color(1f, 0.9f, 0.74f), 12f, 1.7f); }

            // The tower, standing on the roof
            const float A = 2.3f, T0 = R + 0.35f, Top = 21f;
            var t = new Mason(Geo, "Clock tower", On(m, V(0, 0, 5.8f)), 180f) { Grime = 0.8f };
            t.Box(Wall, -A, T0, -A, A, Top, A, true, Mason.Side.Bottom);
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) t.Box(Stone, a * A - 0.28f, T0, b * A - 0.28f, a * A + 0.28f, Top, b * A + 0.28f);
            // Balconies, a quarter turn further each time
            for (int i = 0; i < 5; i++)
            {
                float y = T0 + 2.1f + i * 2.1f;
                t.Turn = Quaternion.Euler(0, i * 90f + 90f, 0);
                t.Box(Stone, -A - 0.3f, y - 0.25f, -A - 1.5f, A + 0.3f, y, -A, true, Mason.Side.None);
                foreach (float x in new[] { -1.8f, 0f, 1.8f }) t.Hexa(Stone, V(x - 0.16f, y - 0.95f, -A - 0.1f), V(x + 0.16f, y - 0.95f, -A - 0.1f), V(x + 0.16f, y - 0.25f, -A - 1.3f), V(x - 0.16f, y - 0.25f, -A - 1.3f), V(x - 0.16f, y - 0.95f, -A), V(x + 0.16f, y - 0.95f, -A), V(x + 0.16f, y - 0.25f, -A), V(x - 0.16f, y - 0.25f, -A));
                Railing(t, "Iron", V(-A - 0.25f, y, -A - 1.45f), V(A - 0.9f, y, -A - 1.45f), 0.85f, 0.5f);
            }
            for (int side = 0; side < 4; side++)
            {
                // Four clocks that all think it's a different time
                t.Turn = Quaternion.Euler(0, side * 90f, 0);
                float cy = Top - 1.9f; const int K = 20;
                for (int k = 0; k < K; k++)
                {
                    float a0 = Mathf.PI * 2 * k / K, a1 = Mathf.PI * 2 * (k + 1) / K; Vector3 o = V(0, cy, -A - 0.1f), p = V(-Mathf.Cos(a0), Mathf.Sin(a0), 0), q = V(-Mathf.Cos(a1), Mathf.Sin(a1), 0);
                    t.Tri("Sail", o + V(0, 0, -0.02f), o + p * 1.45f + V(0, 0, -0.02f), o + q * 1.45f + V(0, 0, -0.02f), false);
                    t.Hexa("Gold", o + p * 1.45f, o + p * 1.7f, o + q * 1.7f, o + q * 1.45f, o + p * 1.45f + V(0, 0, 0.1f), o + p * 1.7f + V(0, 0, 0.1f), o + q * 1.7f + V(0, 0, 0.1f), o + q * 1.45f + V(0, 0, 0.1f), false);
                }
                for (int k = 0; k < 12; k++) { float a = Mathf.PI * k / 6f; Vector3 p = V(Mathf.Sin(a), Mathf.Cos(a), 0), o = V(0, cy, -A - 0.14f); t.Beam("Black", o + p * 1.12f, o + p * 1.34f, k % 3 == 0 ? 0.11f : 0.06f, false); }
                float h = side * 1.7f + 0.6f, mi = side * 2.3f + 1.1f; Vector3 mid = V(0, cy, -A - 0.17f);
                t.Beam("Black", mid, mid + V(Mathf.Sin(h), Mathf.Cos(h), 0) * 0.75f, 0.11f, false); t.Beam("Black", mid, mid + V(Mathf.Sin(mi), Mathf.Cos(mi), 0) * 1.15f, 0.07f, false);
            }
            t.Turn = Quaternion.identity;
            // The lookout with the bell in it, and a copper roof that has gone green
            t.Box(Stone, -A - 1.5f, Top, -A - 1.5f, A + 1.5f, Top + 0.3f, A + 1.5f, true, Mason.Side.None);
            for (int side = 0; side < 4; side++) { t.Turn = Quaternion.Euler(0, side * 90f, 0); Railing(t, "Iron", V(-A - 1.4f, Top + 0.3f, -A - 1.4f), V(side == 0 ? A - 0.6f : A + 1.4f, Top + 0.3f, -A - 1.4f), 0.95f, 0.5f); }
            t.Turn = Quaternion.identity;
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) t.Box(Stone, a * 1.9f - 0.25f, Top + 0.3f, b * 1.9f - 0.25f, a * 1.9f + 0.25f, Top + 3.4f, b * 1.9f + 0.25f);
            t.Box(Stone, -2.5f, Top + 3.4f, -2.5f, 2.5f, Top + 3.75f, 2.5f, true, Mason.Side.None);
            t.Turn = Quaternion.Euler(0, 45f, 0); t.Round("Copper", V(0, Top + 3.75f, 0), 3.4f, 1.5f, 1.4f, 4); t.Round("Copper", V(0, Top + 5.15f, 0), 1.5f, 0f, 3.6f, 4); t.Turn = Quaternion.identity;
            t.Beam("Iron", V(0, Top + 8.6f, 0), V(0, Top + 10.4f, 0), 0.08f, false); t.Beam("Gold", V(-0.7f, Top + 9.8f, 0), V(0.8f, Top + 9.8f, 0), 0.07f, false);
            t.Beam("Bark", V(-1.9f, Top + 3.2f, 0), V(1.9f, Top + 3.2f, 0), 0.2f); t.Round("Gold", V(0, Top + 1.75f, 0), 0.75f, 0.42f, 0.8f, 14); t.Round("Gold", V(0, Top + 2.55f, 0), 0.42f, 0.2f, 0.4f, 14); t.Round("Iron", V(0, Top + 1.5f, 0), 0.13f, 0.13f, 0.3f, 8, false);
            t.Done();
            LightPanel(c + V(0, Top + 10.6f, 3.5f - 5.8f), new Vector3(0.3f, 0.3f, 0.3f), Color.red);
            foreach (int s in new[] { -1, 1 })
            {
                Prop("Tree", c + V(s * 11.6f, 0.03f, 12f), s * 50f); Prop("Bench", c + V(s * 5f, 0.03f, 12.4f), 0f);
                var f = new Mason(Geo, "Flagpole", c + V(s * 7.6f, 0, 11.4f), 0f) { Grime = 0f };
                f.Round(Stone, Vector3.zero, 0.5f, 0.4f, 0.4f, 8); f.Beam("White", V(0, 0.4f, 0), V(0, 8f, 0), 0.1f); f.Round("Gold", V(0, 8f, 0), 0.13f, 0.05f, 0.2f, 8, false);
                for (int k = 0; k < 4; k++)
                {
                    float xa = k * 0.55f, xb = xa + 0.55f, za = Mathf.Sin(k * 1.3f) * 0.16f, zb = Mathf.Sin((k + 1) * 1.3f) * 0.16f; string p = k % 2 == 0 ? "Banana" : "Leaf";
                    f.Quad(p, V(xa, 6.5f, za), V(xa, 7.8f, za), V(xb, 7.8f, zb), V(xb, 6.5f, zb), false); f.Quad(p, V(xb, 6.5f, zb + 0.02f), V(xb, 7.8f, zb + 0.02f), V(xa, 7.8f, za + 0.02f), V(xa, 6.5f, za + 0.02f), false);
                }
                f.Done();
            }
        }

        /// <summary>Kerbs, dashes down the middle, crossings, manholes, and telegraph wires along the edge of the town.</summary>
        void Streets(float half, float span)
        {
            var m = new Mason(Geo, "Streets", Vector3.zero, 0f) { Grime = 0f };
            const float Y = -0.188f;
            for (int i = 0; i < 4; i++)
            {
                float k = -half + Road / 2 + i * (Block + Road);
                for (float u = -half + 1f; u < half - 2f; u += 3.6f)
                {
                    // Nothing on the crossings, and nothing under the stripes
                    float n = Mathf.Repeat(u + 1f + half - Road / 2 + 20f, Block + Road) - 20f;
                    if (Mathf.Abs(n) < 9f) continue;
                    m.Quad("LineYellow", V(u, Y, k - 0.08f), V(u, Y, k + 0.08f), V(u + 2f, Y, k + 0.08f), V(u + 2f, Y, k - 0.08f), false);
                    m.Quad("LineYellow", V(k - 0.08f, Y, u), V(k - 0.08f, Y, u + 2f), V(k + 0.08f, Y, u + 2f), V(k + 0.08f, Y, u), false);
                }
                for (int j = 0; j < 3; j++) { Vector3 p = V(k + (j % 2 == 0 ? 2.4f : -2.2f), -0.198f, -34f + j * 33f + i * 2f); m.Round("Iron", p, 0.5f, 0.5f, 0.012f, 14, false); m.Round("Gunmetal", p + V(0, 0.008f, 0), 0.38f, 0.38f, 0.01f, 14, false); }
            }
            for (int bx = 0; bx < 3; bx++) for (int bz = 0; bz < 3; bz++)
            {
                float x0 = -half + Road + bx * (Block + Road), z0 = -half + Road + bz * (Block + Road), x1 = x0 + Block, z1 = z0 + Block; const float E = 0.3f, U = 0.012f;
                m.Box("Kerb", x0 - 0.02f, -0.2f, z0 - 0.02f, x1 + 0.02f, U, z0 + E, false); m.Box("Kerb", x0 - 0.02f, -0.2f, z1 - E, x1 + 0.02f, U, z1 + 0.02f, false);
                m.Box("Kerb", x0 - 0.02f, -0.2f, z0 + E, x0 + E, U, z1 - E, false); m.Box("Kerb", x1 - E, -0.2f, z0 + E, x1 + 0.02f, U, z1 - E, false);
            }
            foreach (int s in new[] { -1, 1 })
            {
                float z = s * (half + 2.6f); Vector3 last = Vector3.zero;
                for (int i = -4; i <= 4; i++)
                {
                    if (i == 0) continue;
                    float x = i * 17f - Mathf.Sign(i) * 6f; Vector3 top = V(x, 6.6f, z);
                    var pole = new Mason(Geo, "Telegraph pole", V(x, 0, z), 0f) { Grime = 0f };
                    pole.Beam("Bark", V(0, -0.5f, 0), V(0, 7.4f, 0), 0.24f); foreach (float y in new[] { 6.6f, 5.9f }) pole.Beam("Bark", V(0, y, -0.9f), V(0, y, 0.9f), 0.12f, false);
                    foreach (float o in new[] { -0.8f, 0.8f }) foreach (float y in new[] { 6.6f, 5.9f }) pole.Round("White", V(0, y + 0.05f, o), 0.05f, 0.04f, 0.14f, 6, false);
                    pole.Done();
                    if (i > -4) foreach (float o in new[] { -0.8f, 0.8f }) foreach (float y in new[] { 0f, -0.7f })
                        for (int k = 0; k < 6; k++)
                        {
                            float a = k / 6f, b = (k + 1) / 6f; Vector3 w = V(0, y + 0.18f, o);
                            m.Beam("Black", Vector3.Lerp(last, top, a) + w - Vector3.up * 4f * a * (1 - a) * 0.9f, Vector3.Lerp(last, top, b) + w - Vector3.up * 4f * b * (1 - b) * 0.9f, 0.035f, false);
                        }
                    last = top;
                }
            }
            m.Done();
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 })
            {
                float x = a * 20f, z = b * 20f;
                Zebra(V(x, Y, z + e * 6.5f), 2.4f, 9.4f, true); Zebra(V(x + e * 6.5f, Y, z), 2.4f, 9.4f, false);
            }
        }

        /// <summary>A star in the tiles, strings of lights between the trees, beds full of flowers.</summary>
        void PlazaExtras(Vector3 c)
        {
            var m = new Mason(Geo, "Plaza star", c + V(0, 0.056f, 0), 0f) { Grime = 0f };
            for (int k = 0; k < 28; k++) { float a = Mathf.PI * 2 * k / 28f, b = Mathf.PI * 2 * (k + 1) / 28f; m.Quad("Planter", V(Mathf.Sin(a), 0, Mathf.Cos(a)) * 3.3f, V(Mathf.Sin(a), 0, Mathf.Cos(a)) * 3.6f, V(Mathf.Sin(b), 0, Mathf.Cos(b)) * 3.6f, V(Mathf.Sin(b), 0, Mathf.Cos(b)) * 3.3f, false); }
            for (int k = 0; k < 8; k++)
            {
                float a = Mathf.PI * k / 4f, r = k % 2 == 0 ? 3.1f : 2.1f; Vector3 p = V(Mathf.Sin(a), 0, Mathf.Cos(a)) * r + V(0, k % 2 == 0 ? 0.003f : 0f, 0), l = V(Mathf.Sin(a - 0.39f), 0, Mathf.Cos(a - 0.39f)) * 0.8f, q = V(Mathf.Sin(a + 0.39f), 0, Mathf.Cos(a + 0.39f)) * 0.8f, o = V(0, k % 2 == 0 ? 0.003f : 0f, 0);
                m.Tri(k % 2 == 0 ? "Trim" : "Planter", o, l + o, p, false); m.Tri(k % 2 == 0 ? "HouseB" : "HouseC", o, p, q + o, false);
            }
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 a = V(s * 12.4f, 3.3f, -12.6f), b = V(s * 12.4f, 3.3f, 12.6f);
                m.Beam("Gunmetal", V(s * 13.4f, 0, 0), V(s * 12.4f, 3.6f, 0), 0.09f);
                foreach (var e in new[] { a, b })
                    for (int k = 0; k < 10; k++)
                    {
                        float u = k / 10f, v = (k + 1) / 10f; Vector3 mid = V(s * 12.4f, 3.6f, 0);
                        Vector3 p = Vector3.Lerp(mid, e, u) - V(0, 4f * u * (1 - u) * 0.8f, 0), q = Vector3.Lerp(mid, e, v) - V(0, 4f * v * (1 - v) * 0.8f, 0);
                        m.Beam("Black", p, q, 0.025f, false); m.Round(k % 2 == 0 ? "NightGlow" : "NeonOrange", q - V(0, 0.15f, 0), 0.07f, 0.05f, 0.13f, 6, false);
                    }
                // Flowers along the south edge, either side of the fountain
                m.Box("Planter", s * 8.6f - 1.7f, 0, -13.6f, s * 8.6f + 1.7f, 0.42f, -12.7f); m.Box("Dirt", s * 8.6f - 1.6f, 0.38f, -13.5f, s * 8.6f + 1.6f, 0.44f, -12.8f, false);
                for (int i = 0; i < 20; i++)
                {
                    Vector3 p = V(s * 8.6f - 1.5f + i * 0.155f, 0.42f, -13.15f + (i * 7 % 5 - 2) * 0.13f); float h = 0.2f + i * 3 % 4 * 0.05f;
                    m.Beam("Leaf", p, p + V(0, h, 0), 0.03f, false); m.Round(new[] { "NeonPink", "Yellow", "White", "Red", "Purple" }[i % 5], p + V(0, h, 0), 0.03f, 0.1f, 0.08f, 6, false);
                }
            }
            m.Done();
        }
    }
}
