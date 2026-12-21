using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// The Parking Lot (story level 2), at night: a big lot with painted bays and parked cars, lamp posts,
    /// a two-level concrete parking garage with a ramp, a ticket booth, dumpsters and a fence all round.
    /// </summary>
    public class ParkingLotMap : GameMap
    {
        const float Half = 40f;

        protected override void BuildGeometry()
        {
            Id = "parkinglot";
            Stars = 0.6f;
            Clouds = 0.2f;
            Centre = new Vector3(0, 0, 8f);
            HillSpots.AddRange(new[] { new Vector3(18f, 3.9f, 25f), new Vector3(-10f, 0, 10f), new Vector3(8f, 0, -16f), new Vector3(20f, 0.05f, 25f), new Vector3(-24f, 0, 22f) });
            Sky = new Color(0.04f, 0.05f, 0.1f);
            Ambient = new Color(0.22f, 0.24f, 0.32f);
            SunIntensity = 0.35f;
            SunColor = new Color(0.6f, 0.7f, 1f);
            SunAngles = new Vector3(40f, 120f, 0f);
            Fog = true;
            FogColor = new Color(0.05f, 0.06f, 0.1f);
            FogStart = 12f;
            FogEnd = 70f;

            Box("Ground", new Vector3(-Half, -0.3f, -Half), new Vector3(Half, 0f, Half), "Asphalt");
            Box("Grass", new Vector3(-90, -0.5f, -90), new Vector3(90, -0.31f, 90), "Grass");

            // Fence
            for (int side = 0; side < 4; side++)
            {
                float a = side * 90f;
                var c = Quaternion.Euler(0, a, 0) * new Vector3(0, 1.25f, Half);
                BoxAt("Fence", c, new Vector3(Half * 2, 2.5f, 0.1f), a, "Metal", false);
                for (float x = -Half; x <= Half; x += 4f)
                    BoxAt("FencePost", Quaternion.Euler(0, a, 0) * new Vector3(x, 1.4f, Half), new Vector3(0.12f, 2.8f, 0.12f), a, "Black", false);
            }

            // Open lot: rows of bays with cars
            var rng = new System.Random(22);
            Color[] paints = { new Color(0.7f, 0.1f, 0.1f), new Color(0.1f, 0.25f, 0.7f), new Color(0.85f, 0.85f, 0.85f), new Color(0.1f, 0.1f, 0.1f), new Color(0.2f, 0.5f, 0.2f), new Color(0.8f, 0.6f, 0.1f) };
            for (int row = 0; row < 3; row++)
            {
                float z = -28f + row * 12f;
                for (int i = 0; i < 12; i++)
                {
                    float x = -34f + i * 3.2f;
                    Deco("BayLine", new Vector3(x - 1.6f, 0.01f, z), new Vector3(0.1f, 0.01f, 5f), "LineWhite");
                    if (rng.NextDouble() < 0.6)
                        Prop("Car", new Vector3(x, 0, z), rng.NextDouble() < 0.5 ? 0 : 180, true, null, "Paint", paints[rng.Next(paints.Length)]);
                }
                Deco("BayLine", new Vector3(-34f + 12 * 3.2f - 1.6f, 0.01f, z), new Vector3(0.1f, 0.01f, 5f), "LineWhite");
                Box("Curb", new Vector3(-36f, 0, z + 3.2f), new Vector3(4f, 0.15f, z + 3.5f), "Concrete");
            }
            Deco("LaneLine", new Vector3(-16f, 0.01f, 10f), new Vector3(40f, 0.01f, 0.15f), "LineYellow");

            // Lamp posts with real lights (a few)
            for (int i = 0; i < 6; i++)
            {
                var p = new Vector3(-30f + i * 12f, 0, i % 2 == 0 ? -22f : -10f);
                Prop("LampPost", p, 90, true);
                if (i % 2 == 0)
                {
                    var l = new GameObject("LampLight").AddComponent<Light>();
                    l.transform.SetParent(transform, false);
                    l.transform.localPosition = p + new Vector3(-0.7f, 3.6f, 0);
                    l.type = LightType.Point;
                    l.range = 14f;
                    l.intensity = 1.6f;
                    l.color = new Color(1f, 0.85f, 0.55f);
                }
            }

            // Parking garage: two levels on the east side, ramp up on its north side
            float gx0 = 8f, gx1 = 36f, gz0 = 14f, gz1 = 36f, deck = 3.6f;
            Box("GarageFloor", new Vector3(gx0, 0f, gz0), new Vector3(gx1, 0.05f, gz1), "Concrete");
            Box("Deck", new Vector3(gx0, deck, gz0), new Vector3(gx1 - 7f, deck + 0.3f, gz1), "Concrete");
            Box("DeckEnd", new Vector3(gx1 - 7f, deck, gz0), new Vector3(gx1, deck + 0.3f, gz0 + 8f), "Concrete");
            Ramp(new Vector3(gx1 - 3.5f, 0, gz0 + 8f), 7f, gz1 - gz0 - 8f, deck);
            for (float x = gx0 + 1; x < gx1 - 7f; x += 7f)
                for (float z = gz0 + 1; z < gz1; z += 7f)
                    Box("Pillar", new Vector3(x - 0.3f, 0, z - 0.3f), new Vector3(x + 0.3f, deck, z + 0.3f), "Concrete", false);
            Box("Parapet", new Vector3(gx0, deck + 0.3f, gz0), new Vector3(gx1 - 7f, deck + 1.2f, gz0 + 0.3f), "Concrete", false);
            Box("Parapet", new Vector3(gx0, deck + 0.3f, gz1 - 0.3f), new Vector3(gx1 - 7f, deck + 1.2f, gz1), "Concrete", false);
            Box("Parapet", new Vector3(gx0, deck + 0.3f, gz0), new Vector3(gx0 + 0.3f, deck + 1.2f, gz1), "Concrete", false);
            for (int i = 0; i < 4; i++)
                Prop("Car", new Vector3(gx0 + 4 + i * 4.5f, deck + 0.3f, gz1 - 4f), 180, true, null, "Paint", paints[(i + 2) % paints.Length]);
            for (int i = 0; i < 3; i++)
                LightPanel(new Vector3(gx0 + 6 + i * 8f, deck - 0.05f, (gz0 + gz1) / 2), new Vector3(1.2f, 0.05f, 0.3f), Color.white, i == 1, 12f, 1f);

            // Ticket booth, barrier, dumpsters, bins
            Box("Booth", new Vector3(-6f, 0, 30f), new Vector3(-3f, 2.6f, 33f), "PaintWhite");
            Deco("BoothWindow", new Vector3(-4.5f, 1.6f, 29.98f), new Vector3(2f, 0.9f, 0.02f), "Window");
            Box("BoothRoof", new Vector3(-6.3f, 2.6f, 29.7f), new Vector3(-2.7f, 2.8f, 33.3f), "Red");
            Box("Barrier", new Vector3(-3f, 1f, 31.4f), new Vector3(2f, 1.12f, 31.6f), "Red", false);
            Box("DumpsterA", new Vector3(-37f, 0, 0f), new Vector3(-35f, 1.5f, 3.5f), "Green");
            Box("DumpsterB", new Vector3(-37f, 0, 5f), new Vector3(-35f, 1.5f, 8.5f), "PaintBlue");
            Prop("Barrel", new Vector3(-34f, 0, 9.5f), 0, true);
            Prop("Cone", new Vector3(0f, 0, 26f), 0, true);
            Prop("Cone", new Vector3(1.5f, 0, 26f), 0, true);
            Prop("Cone", new Vector3(3f, 0, 26f), 0, true);

            // The getaway car (story exit)
            Prop("Car", new Vector3(-20f, 0, 30f), 90, true, null, "Paint", new Color(0.85f, 0.05f, 0.05f));
            Exit = new Pose(new Vector3(-20f, 0, 28.2f), Quaternion.identity);

            Spawn = new Pose(new Vector3(0, 0, -36f), Quaternion.identity);
            for (int i = 0; i < 10; i++) RunnerSpawns.Add(new Vector3(-30f + i * 6f, 0, i % 2 == 0 ? -4f : 4f));
            MonsterSpawns.Add(new Vector3(20f, 0, 25f));
            MonsterSpawns.Add(new Vector3(-25f, 0, 20f));
            ItemSpots.AddRange(new[]
            {
                new Vector3(-36f, 1.6f, 1.7f),             // on a dumpster
                new Vector3(gx0 + 10f, deck + 0.35f, gz0 + 4f), // up on the deck
                new Vector3(-4.5f, 1.0f, 31.5f),           // in the booth
                new Vector3(30f, 0.05f, 20f),              // under the garage
                new Vector3(20f, 0.05f, -30f),
            });
        }

        void Ramp(Vector3 start, float width, float length, float height)
        {
            float angle = Mathf.Atan2(height, length) * Mathf.Rad2Deg;
            var ramp = Make.Box(Geo, "Ramp", start + new Vector3(0, height / 2f, length / 2f), new Vector3(width, 0.3f, Mathf.Sqrt(length * length + height * height)), "Concrete");
            ramp.transform.localRotation = Quaternion.Euler(angle, 0, 0); // low end at the far (+Z) side, high end meets the deck
        }
    }

    /// <summary>
    /// The Backrooms (story level 3): an endless-feeling maze of yellow rooms with damp carpet, buzzing
    /// ceiling lights and fog. Generated from a fixed seed so everyone gets the same maze.
    /// </summary>
    public class BackroomsMap : GameMap
    {
        const int Cells = 11;
        const float Cell = 6f, H = 3.2f;

        protected override void BuildGeometry()
        {
            Id = "backrooms";
            Indoors = true;
            Clouds = 0f;
            var pillars = new System.Collections.Generic.HashSet<int>();
            Sky = new Color(0.55f, 0.5f, 0.3f);
            Ambient = new Color(0.62f, 0.58f, 0.38f);
            SunIntensity = 0.25f;
            SunColor = new Color(1f, 0.95f, 0.7f);
            Fog = true;
            FogColor = new Color(0.62f, 0.57f, 0.33f);
            FogStart = 6f;
            FogEnd = 32f;

            float size = Cells * Cell, half = size / 2f;
            Box("Carpet", new Vector3(-half, -0.2f, -half), new Vector3(half, 0f, half), "Carpet");
            NoNav(Box("Ceiling", new Vector3(-half, H, -half), new Vector3(half, H + 0.2f, half), "BRCeiling"));
            WallX("OuterS", -half, -half, half, H, "Wallpaper");
            WallX("OuterN", half, -half, half, H, "Wallpaper");
            WallZ("OuterW", -half, -half, half, H, "Wallpaper");
            WallZ("OuterE", half, -half, half, H, "Wallpaper");

            // Maze: each cell may get a wall on its east and north side, with doorways so it stays connected.
            var rng = new System.Random(1337);
            for (int i = 0; i < Cells; i++)
            for (int j = 0; j < Cells; j++)
            {
                float x = -half + i * Cell, z = -half + j * Cell;
                if (i < Cells - 1 && rng.NextDouble() < 0.55)
                {
                    float doorAt = z + Cell * (0.25f + (float)rng.NextDouble() * 0.5f);
                    WallZ("Wall", x + Cell, z, z + Cell, H, "Wallpaper", new Vector3(doorAt, 1.6f, 2.3f));
                }
                if (j < Cells - 1 && rng.NextDouble() < 0.55)
                {
                    float doorAt = x + Cell * (0.25f + (float)rng.NextDouble() * 0.5f);
                    WallX("Wall", z + Cell, x, x + Cell, H, "Wallpaper", new Vector3(doorAt, 1.6f, 2.3f));
                }
                if (rng.NextDouble() < 0.25 && i + j > 0 && pillars.Add(i * Cells + j))
                    Box("Pillar", new Vector3(x + Cell / 2 - 0.35f, 0, z + Cell / 2 - 0.35f), new Vector3(x + Cell / 2 + 0.35f, H, z + Cell / 2 + 0.35f), "Wallpaper", false);
                // Fluorescent panels; some missing (dark patches)
                if (rng.NextDouble() < 0.75)
                    LightPanel(new Vector3(x + Cell / 2, H - 0.03f, z + Cell / 2), new Vector3(1.2f, 0.04f, 0.6f), new Color(1f, 0.97f, 0.8f));
                Deco("Skirt", new Vector3(x + Cell / 2, 0.05f, z + 0.02f), new Vector3(Cell, 0.1f, 0.01f), "Desk");
                if (rng.NextDouble() < 0.08) Deco("Stain", new Vector3(x + (float)rng.NextDouble() * Cell, 0.012f, z + (float)rng.NextDouble() * Cell), new Vector3(1.2f, 0.01f, 0.8f), "Dirt");
            }
            // A couple of real lights for mood near the start
            var l = new GameObject("BuzzLight").AddComponent<Light>();
            l.transform.SetParent(transform, false);
            l.transform.localPosition = new Vector3(-half + Cell / 2, H - 0.4f, -half + Cell / 2);
            l.type = LightType.Point;
            l.range = 10f;
            l.intensity = 0.8f;
            l.color = new Color(1f, 0.95f, 0.7f);
            l.gameObject.AddComponent<Flicker>();

            // The exit door in the far corner
            float ex = half - Cell / 2, ez = half - 0.17f;
            Deco("ExitDoor", new Vector3(ex, 1.1f, ez), new Vector3(1.2f, 2.2f, 0.06f), "Metal");
            Deco("ExitSign", new Vector3(ex, 2.55f, ez), new Vector3(0.8f, 0.28f, 0.05f), "ButtonOn");
            Exit = new Pose(new Vector3(ex, 0, ez - 0.6f), Quaternion.identity);

            Spawn = new Pose(new Vector3(-half + Cell / 2, 0, -half + Cell / 2), Quaternion.identity);
            // Rooms without a pillar in the middle, spread over the maze
            var free = new System.Collections.Generic.List<Vector3>();
            for (int i = 0; i < Cells; i++)
            for (int j = 0; j < Cells; j++)
                if (!pillars.Contains(i * Cells + j) && i + j > 1) free.Add(new Vector3(-half + Cell / 2 + i * Cell, 0f, -half + Cell / 2 + j * Cell));
            System.Func<int, Vector3> Take = k => { var p = free[k % free.Count]; free.RemoveAt(k % free.Count); return p; };
            for (int k = 0; k < 10; k++) RunnerSpawns.Add(Take(k * 9 + 3));
            for (int k = 0; k < 5; k++) HillSpots.Add(Take(k * 17 + 11));
            MonsterSpawns.Add(Take(free.Count / 2));
            MonsterSpawns.Add(Take(free.Count - 14));
            for (int k = 0; k < 8; k++) ItemSpots.Add(Take(rng.Next(free.Count)) + Vector3.up * 0.05f);
        }
    }

    /// <summary>Makes a light buzz and flicker.</summary>
    public class Flicker : MonoBehaviour
    {
        Light _l;
        float _base, _t;
        void Awake() { _l = GetComponent<Light>(); _base = _l != null ? _l.intensity : 1f; }
        void Update()
        {
            if (_l == null) return;
            _t -= Time.deltaTime;
            if (_t > 0f) return;
            _t = Random.Range(0.03f, 0.4f);
            _l.intensity = Random.value < 0.12f ? _base * 0.1f : _base * Random.Range(0.85f, 1.05f);
        }
    }
}
