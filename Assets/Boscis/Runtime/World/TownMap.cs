using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// Sandbox: an open-world town. Streets in a 3x3 grid of blocks with houses, shops, a park with a pond,
    /// a skate plaza with ramps, a tall climbing tower and parked cars. You spawn in the middle plaza.
    /// </summary>
    public class TownMap : GameMap
    {
        const float Block = 30f, Road = 10f;

        protected override void BuildGeometry()
        {
            Id = "town";
            AllowGun = true;
            Sky = new Color(0.52f, 0.76f, 0.98f);
            Fog = true;
            FogColor = new Color(0.72f, 0.84f, 0.95f);
            FogStart = 60f;
            FogEnd = 180f;

            float span = 3 * Block + 4 * Road, half = span / 2f;
            Box("Grass", new Vector3(-150, -0.6f, -150), new Vector3(150, -0.41f, 150), "Grass");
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
                else Houses(x0, z0, rng, bx * 3 + bz);
                // Lamp posts at block corners
                Prop("LampPost", new Vector3(x0 + 1, 0, z0 + 1), 225, true);
                Prop("LampPost", new Vector3(x0 + Block - 1, 0, z0 + Block - 1), 45, true);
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
                        Prop("Car", new Vector3(k + 3f, -0.2f, -half + Road + j * (Block + Road) + 8f), 0, true, null, "Paint", paints[rng.Next(paints.Length)]);
                    if (rng.NextDouble() < 0.5)
                        Prop("Car", new Vector3(-half + Road + j * (Block + Road) + 18f, -0.2f, k - 3f), 90, true, null, "Paint", paints[rng.Next(paints.Length)]);
                }
            }

            Spawn = new Pose(new Vector3(0, 0, -4f), Quaternion.identity);
            for (int i = 0; i < 8; i++) RunnerSpawns.Add(new Vector3(-10 + i * 3, 0, 8));
            MonsterSpawns.Add(new Vector3(40, 0, 40));
        }

        void Houses(float x0, float z0, System.Random rng, int seed)
        {
            string[] walls = { "HouseA", "HouseB", "HouseC", "Brick" };
            for (int i = 0; i < 4; i++)
            {
                float hx = x0 + 3f + (i % 2) * 15f, hz = z0 + 3f + (i / 2) * 15f;
                float w = 8f + (float)rng.NextDouble() * 3f, d = 8f + (float)rng.NextDouble() * 3f, h = 3.5f + (float)rng.NextDouble() * 3.5f;
                string wall = walls[(seed + i) % walls.Length];
                // Hollow house: 4 walls with a door, floor, roof slab you can climb onto
                float t = 0.25f;
                Box("HouseWallS", new Vector3(hx, 0, hz), new Vector3(hx + w / 2 - 0.7f, h, hz + t), wall, false);
                Box("HouseWallS2", new Vector3(hx + w / 2 + 0.7f, 0, hz), new Vector3(hx + w, h, hz + t), wall, false);
                Box("HouseLintel", new Vector3(hx + w / 2 - 0.7f, 2.3f, hz), new Vector3(hx + w / 2 + 0.7f, h, hz + t), wall, false);
                Box("HouseWallN", new Vector3(hx, 0, hz + d - t), new Vector3(hx + w, h, hz + d), wall, false);
                Box("HouseWallW", new Vector3(hx, 0, hz), new Vector3(hx + t, h, hz + d), wall, false);
                Box("HouseWallE", new Vector3(hx + w - t, 0, hz), new Vector3(hx + w, h, hz + d), wall, false);
                Box("HouseRoof", new Vector3(hx - 0.4f, h, hz - 0.4f), new Vector3(hx + w + 0.4f, h + 0.35f, hz + d + 0.4f), "Roof");
                Box("Chimney", new Vector3(hx + w - 2f, h + 0.35f, hz + d - 2f), new Vector3(hx + w - 1.2f, h + 1.6f, hz + d - 1.2f), "Brick", false);
                Deco("Door", new Vector3(hx + w / 2, 1.15f, hz - 0.01f), new Vector3(1.3f, 2.25f, 0.04f), "Door");
                for (int k = 0; k < 2; k++)
                    Deco("HouseWindow", new Vector3(hx + (k == 0 ? 1.6f : w - 1.6f), 1.8f, hz - 0.01f), new Vector3(1.3f, 1.1f, 0.03f), "Window");
                Box("HouseFloor", new Vector3(hx + t, 0f, hz + t), new Vector3(hx + w - t, 0.05f, hz + d - t), "Wood");
                Prop("Crate", new Vector3(hx + 1.5f, 0.05f, hz + d - 1.5f), 0, true);
                Prop("Tree", new Vector3(hx + w + 1.5f, 0, hz + d + 1.5f), seed * 40 + i * 17, true);
            }
        }

        void Plaza(Vector3 c)
        {
            Box("PlazaTiles", c + new Vector3(-14, 0f, -14), c + new Vector3(14, 0.05f, 14), "HubFloor");
            // Skate ramps and a half pipe
            Wedge(c + new Vector3(-8, 0, 6), 4f, 5f, 1.6f, 0f);
            Wedge(c + new Vector3(8, 0, 6), 4f, 5f, 1.6f, 180f);
            Box("FunBox", c + new Vector3(-2, 0, 4), c + new Vector3(2, 0.8f, 8), "Concrete");
            Box("Rail", c + new Vector3(-6, 0.9f, -6.05f), c + new Vector3(6, 1f, -5.95f), "Metal", false);
            for (int i = -6; i <= 6; i += 4) Box("RailPost", c + new Vector3(i - 0.05f, 0, -6.05f), c + new Vector3(i + 0.05f, 0.9f, -5.95f), "Metal", false);
            Prop("Bench", c + new Vector3(-10, 0.05f, -10), 45, true);
            Prop("Bench", c + new Vector3(10, 0.05f, -10), -45, true);
            Box("Fountain", c + new Vector3(-2, 0, -12), c + new Vector3(2, 0.6f, -8), "Concrete");
            Deco("FountainWater", c + new Vector3(0, 0.55f, -10), new Vector3(3.6f, 0.05f, 3.6f), "Water");
        }

        void Wedge(Vector3 at, float width, float length, float height, float yaw)
        {
            float angle = Mathf.Atan2(height, length) * Mathf.Rad2Deg;
            var go = Make.Box(Geo, "Ramp", at + Quaternion.Euler(0, yaw, 0) * new Vector3(0, height / 2, 0), new Vector3(width, 0.25f, Mathf.Sqrt(length * length + height * height)), "Wood");
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(-angle, 0, 0);
        }

        void Park(Vector3 c)
        {
            Box("ParkGrass", c + new Vector3(-14.5f, 0f, -14.5f), c + new Vector3(14.5f, 0.06f, 14.5f), "Grass");
            Deco("Pond", c + new Vector3(3, 0.07f, 3), new Vector3(10f, 0.02f, 8f), "Water");
            for (int i = 0; i < 9; i++)
                Prop("Tree", c + new Vector3(-11 + (i % 3) * 5f, 0.06f, -11 + (i / 3) * 4f), i * 33, true);
            Prop("Bench", c + new Vector3(3, 0.06f, -3), 0, true);
            // Playground slide
            Box("SlideTower", c + new Vector3(8, 0, -10), c + new Vector3(10, 2.2f, -8), "Red");
            var slide = Make.Box(Geo, "Slide", c + new Vector3(9, 1.1f, -5.5f), new Vector3(1.2f, 0.15f, 4.6f), "Yellow");
            slide.transform.localRotation = Quaternion.Euler(-28f, 0, 0) * Quaternion.Euler(0, 180f, 0);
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
