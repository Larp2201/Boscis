using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// Sandbox: an open-world town. Streets in a 3x3 grid of blocks with houses with gardens, shops, a park with a pond,
    /// a skate plaza with quarter pipes, a tall climbing tower and parked cars. You spawn in the middle plaza.
    /// </summary>
    public class TownMap : GameMap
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
            Box("Grass", new Vector3(-150, -0.6f, -150), new Vector3(150, -0.41f, 150), "Grass");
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
                if (bx == 1 && bz == 1) Plaza(c);
                else if (bx == 0 && bz == 2) Park(c);
                else if (bx == 2 && bz == 0) Tower(c);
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
                Deco("LineX", new Vector3(0, -0.19f, k), new Vector3(span - 2, 0.01f, 0.18f), "LineYellow");
                Deco("LineZ", new Vector3(k, -0.19f, 0), new Vector3(0.18f, 0.01f, span - 2), "LineYellow");
                for (int j = 0; j < 3; j++)
                {
                    if (rng.NextDouble() < 0.5)
                        ParkedCar(new Vector3(k + 3f, -0.2f, -half + Road + j * (Block + Road) + 8f), 0, paints[rng.Next(paints.Length)]);
                    if (rng.NextDouble() < 0.5)
                        ParkedCar(new Vector3(-half + Road + j * (Block + Road) + 18f, -0.2f, k - 3f), 90, paints[rng.Next(paints.Length)]);
                }
            }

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
            string[] cloth = { "Blue", "Red", "Trim", "Orange" };
            string sofa = cloth[seed % 4];
            var q = Quaternion.Euler(0, yaw, 0);
            // A sofa along the side wall, looking at the room; the rest along the back.
            Vector3 s = at(-3.2f, 0.06f, back + 1.9f);
            BoxAt("Sofa", s + new Vector3(0, 0.2f, 0), new Vector3(0.95f, 0.36f, 2.1f), yaw, sofa);
            BoxAt("Sofa", s + q * new Vector3(-0.4f, 0.52f, 0), new Vector3(0.24f, 0.6f, 2.1f), yaw, sofa);
            foreach (int e in new[] { -1, 1 }) BoxAt("Sofa", s + q * new Vector3(0, 0.34f, e * 1.02f), new Vector3(0.95f, 0.5f, 0.22f), yaw, sofa);
            Deco("Rug", at(-1.5f, 0.067f, back + 1.7f), new Vector3(2.0f, 0.012f, 2.6f), cloth[(seed + 1) % 4], yaw);
            string[] big = { "LunchTable", "Piano", "Table" };
            int which = seed % 3;
            Prop(big[which], which == 1 ? at(3.0f, 0.06f, back + 0.2f) : at(1.9f, 0.06f, back - 1.2f), which == 1 ? yaw - 90f : yaw + 20f);
            Hang(at(0, tall ? 2.62f : 2.78f, back - 0.4f));
            Prop("Bookcase", at(0.4f, 0.06f, back + 3.55f), yaw);
            if (tall)
            {
                Prop("OldDesk", at(-2.6f, 2.8f, back + 3.2f), yaw);
                Prop("Toilet", at(-3.3f, 2.8f, back - 2.9f), yaw + 90f);
                Hang(at(0, 5.4f, back));
            }
            else Prop("Crate", at(-2.8f, 3.0f, back + 2.6f), 30f);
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
            Prop("Vending", v(-13.8f, 0.04f, -11f), 90f);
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
                Prop(i % 4 == 3 ? "Bush" : "Tree", p, i * 41f).transform.localScale = Vector3.one * (1f + (float)rng.NextDouble() * 0.7f);
            }
            for (int i = 0; i < 14; i++)
            {
                float a = (i + 0.5f) * Mathf.PI * 2f / 14f, wide = 58f + (float)rng.NextDouble() * 34f, high = 16f + (float)rng.NextDouble() * 22f;
                Make.Shape(PrimitiveType.Sphere, Geo, "Hill", new Vector3(Mathf.Cos(a) * 172f, -3f, Mathf.Sin(a) * 172f), new Vector3(wide, high, wide * 0.8f), i % 2 == 0 ? "Grass" : "Jungle");
            }
        }

        void Tower(Vector3 c)
        {
            // A stack of offset platforms to climb, with a lookout on top.
            for (int i = 0; i < 9; i++)
            {
                float y = 1.4f + i * 2.2f;
                var off = Quaternion.Euler(0, i * 90f, 0) * new Vector3(2.5f, 0, 0);
                Box("TowerStep", c + off + new Vector3(-2, y - 0.25f, -2), c + off + new Vector3(2, y, 2), i % 2 == 0 ? "Concrete" : "Wood");
            }
            Box("TowerCore", c + new Vector3(-1, 0, -1), c + new Vector3(1, 20.5f, 1), "Brick", false);
            Box("Lookout", c + new Vector3(-4, 20.5f, -4), c + new Vector3(4, 20.8f, 4), "Wood");
            Box("LookoutRail", c + new Vector3(-4, 20.8f, -4), c + new Vector3(4, 21.6f, -3.85f), "Metal", false);
            LightPanel(c + new Vector3(0, 21.6f, 0), new Vector3(0.6f, 0.6f, 0.6f), Color.red);
        }
    }
}
