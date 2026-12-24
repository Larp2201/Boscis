using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// The Parking Lot (story level 2), at night: a big lot with painted bays and parked cars, lamp posts,
    /// a two-level concrete parking garage with a ramp, a ticket booth, dumpsters and a fence all round.
    /// </summary>
    public class ParkingLotMap : GameMap
    {
        const float Half = 56f;

        protected override void BuildGeometry()
        {
            Id = "parkinglot";
            Stars = 0.6f;
            Clouds = 0.2f;
            Centre = new Vector3(0, 0, 8f);
            HillSpots.AddRange(new[] { new Vector3(18f, 3.9f, 25f), new Vector3(-10f, 0, 10f), new Vector3(8f, 0, -16f), new Vector3(20f, 0.05f, 25f), new Vector3(-24f, 0, 22f) });
            Sky = new Color(0.04f, 0.05f, 0.1f);
            Ambient = new Color(0.32f, 0.34f, 0.44f);
            SunIntensity = 0.35f;
            SunColor = new Color(0.6f, 0.7f, 1f);
            SunAngles = new Vector3(40f, 120f, 0f);
            Fog = true;
            FogColor = new Color(0.05f, 0.06f, 0.1f);
            FogStart = 12f;
            FogEnd = 70f;

            Fence(-118, 118, -118, 118, -1, 60);
            Box("Ground", new Vector3(-Half, -0.3f, -Half), new Vector3(Half, 0f, Half), "Asphalt");
            Box("Grass", new Vector3(-120, -0.5f, -120), new Vector3(120, -0.31f, 120), "Grass");

            // Fence
            for (int side = 0; side < 4; side++)
            {
                float a = side * 90f;
                var c = Quaternion.Euler(0, a, 0) * new Vector3(0, 1.25f, Half);
                BoxAt("Fence", c, new Vector3(Half * 2, 2.5f, 0.1f), a, "Metal", false).GetComponent<Renderer>().enabled = false;
                for (int k = 0; k < 28; k++) Prop("TinFence", Quaternion.Euler(0, a, 0) * new Vector3(-Half + 2f + k * 4f, 0, Half), a + 180f, false);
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
                        ParkedCar(new Vector3(x, 0, z), rng.NextDouble() < 0.5 ? 0 : 180, paints[rng.Next(paints.Length)]);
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
                    Lamp(p + new Vector3(-0.7f, 3.6f, 0), new Color(1f, 0.85f, 0.55f), 14f, 1.6f);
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
            for (float x = gx0 + 1; x < gx1 - 7f; x += 7f)
                for (float z = gz0 + 1; z < gz1; z += 7f)
                    for (int k = 0; k < 4; k++) Deco("PillarBand", new Vector3(x, 0.2f + k * 0.26f, z), new Vector3(0.63f, 0.26f, 0.63f), k % 2 == 0 ? "Yellow" : "Stealth");
            foreach (float z in new[] { gz0 + 3.4f, gz1 - 5.2f }) Deco("Pipe", new Vector3((gx0 + gx1 - 7f) / 2f, deck - 0.22f, z), new Vector3(gx1 - 7f - gx0 - 0.4f, 0.14f, 0.14f), z < 20f ? "Red" : "Copper");
            Box("Parapet", new Vector3(gx0, deck + 0.3f, gz0), new Vector3(gx1 - 7f, deck + 1.2f, gz0 + 0.3f), "Concrete", false);
            Box("Parapet", new Vector3(gx0, deck + 0.3f, gz1 - 0.3f), new Vector3(gx1 - 7f, deck + 1.2f, gz1), "Concrete", false);
            Box("Parapet", new Vector3(gx0, deck + 0.3f, gz0), new Vector3(gx0 + 0.3f, deck + 1.2f, gz1), "Concrete", false);
            for (int i = 0; i < 4; i++)
                ParkedCar(new Vector3(gx0 + 4 + i * 4.5f, deck + 0.3f, gz1 - 4f), 180, paints[(i + 2) % paints.Length]);
            for (int i = 0; i < 3; i++)
                LightPanel(new Vector3(gx0 + 6 + i * 8f, deck - 0.05f, (gz0 + gz1) / 2), new Vector3(1.2f, 0.05f, 0.3f), Color.white, i == 1, 12f, 1f);

            // Ticket booth, barrier, dumpsters, bins
            Box("BoothFloor", new Vector3(-6f, 0, 30f), new Vector3(-3f, 0.04f, 33f), "PaintWhite");
            WallX("Booth", 33f, -6f, -3f, 2.6f, "PaintWhite", new Vector3(-4.5f, 1.4f, 2.3f));
            WallZ("Booth", -6f, 30f, 33f, 2.6f, "PaintWhite");
            WallZ("Booth", -3f, 30f, 33f, 2.6f, "PaintWhite", new Vector3(31f, 1.3f, 2.1f));
            WallX("Booth", 30f, -6f, -3f, 2.6f, "PaintWhite", new Vector3(-4.5f, 2f, 2.1f));
            Box("BoothFront", new Vector3(-5.5f, 0, 29.85f), new Vector3(-3.5f, 1.1f, 30.15f), "PaintWhite", false);
            Box("BoothSide", new Vector3(-3.15f, 0, 30.35f), new Vector3(-2.85f, 1.1f, 31.65f), "PaintWhite", false);
            Box("BoothPane", new Vector3(-5.5f, 1.1f, 29.98f), new Vector3(-3.5f, 2.1f, 30.02f), "Glass", false);
            Box("BoothDesk", new Vector3(-5.8f, 0.78f, 30.15f), new Vector3(-3.2f, 0.86f, 30.9f), "Desk");
            Box("BoothRoof", new Vector3(-6.3f, 2.6f, 29.7f), new Vector3(-2.7f, 2.8f, 33.3f), "Red");
            Box("Barrier", new Vector3(-3f, 1f, 31.4f), new Vector3(2f, 1.12f, 31.6f), "Red", false);
            NoNav(Prop("Dumpster", new Vector3(-36f, 0, 1.75f), 0, true, null, "Paint", new Color(0.1f, 0.3f, 0.16f)));
            NoNav(Prop("Dumpster", new Vector3(-36f, 0, 6.75f), 180, true, null, "Paint", new Color(0.12f, 0.2f, 0.42f)));
            Prop("Barrel", new Vector3(-34f, 0, 9.5f), 0, true);
            Prop("Cone", new Vector3(0f, 0, 26f), 0, true);
            Prop("Cone", new Vector3(1.5f, 0, 26f), 0, true);
            Prop("Cone", new Vector3(3f, 0, 26f), 0, true);

            // The far end: the bays nobody parks in any more
            for (int i = 0; i < 18; i++)
            {
                float x = -27f + i * 3.2f;
                Deco("BayLine", new Vector3(x - 1.6f, 0.01f, 49f), new Vector3(0.1f, 0.01f, 5f), "LineWhite");
                if (rng.NextDouble() < 0.35) ParkedCar(new Vector3(x, 0, 49f), 180, paints[rng.Next(paints.Length)]);
            }
            foreach (float x in new[] { -20f, 4f, 28f }) { Prop("LampPost", new Vector3(x, 0, 43f), 90, true); Box("Planter", new Vector3(x - 3f, 0, 41f), new Vector3(x + 3f, 0.5f, 42.2f), "Concrete"); Prop("Fern", new Vector3(x + 1f, 0.8f, 41.6f), x, false); Prop("Fern", new Vector3(x - 1.4f, 0.8f, 41.6f), x + 90, false); }
            Lamp(new Vector3(3.3f, 3.6f, 43f), new Color(1f, 0.85f, 0.55f), 14f, 1.6f);
            Wear(rng);
            Motel();
            Diner();
            GasStation();
            for (int i = 0; i < 40; i++)
            {
                float a = i * 9f + (float)rng.NextDouble() * 5f, far = 64f + (float)rng.NextDouble() * 26f;
                var q = Quaternion.Euler(0, a, 0) * new Vector3(0, -0.3f, far * 1.1f);
                if (Mathf.Abs(q.x) < 59f && Mathf.Abs(q.z) < 59f) q *= 1.3f;
                Prop("Tree", q, a * 7f, false).transform.localScale = Vector3.one * (1.1f + (float)rng.NextDouble() * 0.7f);
            }

            // The getaway car (story exit)
            Prop("Car", new Vector3(-20f, 0, 30f), 90, true, null, "Paint", new Color(0.85f, 0.05f, 0.05f));
            Exit = new Pose(new Vector3(-20f, 0, 28.2f), Quaternion.identity);

            Spawn = new Pose(new Vector3(0, 0, -36f), Quaternion.identity);
            for (int i = 0; i < 10; i++) RunnerSpawns.Add(new Vector3(-30f + i * 6f, 0, i % 2 == 0 ? 1.6f : 5f));
            MonsterSpawns.Add(new Vector3(20f, 0, 25f));
            MonsterSpawns.Add(new Vector3(-25f, 0, 20f));
            ItemSpots.AddRange(new[]
            {
                new Vector3(-36f, 1.6f, 0.9f),             // on a dumpster
                new Vector3(gx0 + 10f, deck + 0.35f, gz0 + 4f), // up on the deck
                new Vector3(-4.6f, 0.95f, 30.6f),          // on the desk in the booth
                new Vector3(30f, 0.05f, 20f),              // under the garage
                new Vector3(20f, 0.05f, -30f),
                new Vector3(47f, 1.1f, -2.5f), new Vector3(33f, 0.1f, 4.6f),   // diner: kitchen, a booth
                new Vector3(43f, 0.1f, -47f), new Vector3(46.4f, 1.0f, -38f), // gas station
                new Vector3(-52f, 0.7f, -21f), new Vector3(-52f, 0.1f, 0.2f), new Vector3(-53.6f, 0.1f, 32f), // motel
            });
            RunnerSpawns.AddRange(new[] { new Vector3(36f, 0, 0), new Vector3(26f, 0, -34f), new Vector3(-43f, 0, -10f), new Vector3(-43f, 0, 20f), new Vector3(44f, 0, 40f) });
            HillSpots.AddRange(new[] { new Vector3(24f, 0, -27.6f), new Vector3(36f, 0, 1f) });
            MonsterSpawns.Add(new Vector3(48f, 0, -20f));
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>Nine rooms in a row, three of them open. Somebody checked in and never checked out.</summary>
        /// <summary>Years of cars: arrows, oil, skid marks, puddles, patches, weeds in the cracks; wires and a billboard over the fence.</summary>
        void Wear(System.Random rng)
        {
            System.Func<float, float, float> rnd = (a, b) => a + (float)rng.NextDouble() * (b - a);
            var m = new Mason(Geo, "Wear", Vector3.zero, 0f) { Grime = 0f };
            System.Action<string, Vector3, float, float, int> blot = (mat, at, w, d, seed) =>
            {
                const int K = 14;
                for (int k = 0; k < K; k++)
                {
                    float a = k * Mathf.PI * 2f / K, b = (k + 1) % K * Mathf.PI * 2f / K, ra = 1f + 0.22f * Mathf.Sin(a * 3f + seed) + 0.1f * Mathf.Sin(a * 5f + seed * 2f), rb = 1f + 0.22f * Mathf.Sin(b * 3f + seed) + 0.1f * Mathf.Sin(b * 5f + seed * 2f);
                    m.Tri(mat, at, at + new Vector3(Mathf.Cos(b) * w * rb, 0, Mathf.Sin(b) * d * rb), at + new Vector3(Mathf.Cos(a) * w * ra, 0, Mathf.Sin(a) * d * ra), false);
                }
            };
            for (int row = 0; row < 3; row++) for (int i = 0; i < 12; i += 2) blot("Stealth", new Vector3(-34f + i * 3.2f + rnd(-0.4f, 0.4f), 0.006f + i * 0.0002f, -28f + row * 12f + rnd(-1.4f, 1.4f)), rnd(0.25f, 0.6f), rnd(0.25f, 0.7f), i + row * 7);
            int n = 0;
            foreach (var p in new[] { new Vector4(-12f, 5f, 2.4f, 1.3f), new Vector4(4f, 9f, 1.6f, 2.2f), new Vector4(16f, -4f, 2.8f, 1.7f), new Vector4(-28f, 21f, 2f, 1.4f), new Vector4(2f, 20f, 1.5f, 1.1f), new Vector4(-14f, 38f, 2.6f, 1.5f), new Vector4(22f, 6f, 1.8f, 1.2f) }) blot("Pane", new Vector3(p.x, 0.012f, p.y), p.z, p.w, n++);
            foreach (var p in new[] { new Vector4(-20f, 14.5f, 1.8f, 1.2f), new Vector4(9f, 3f, 1.4f, 2.1f), new Vector4(-4f, 24f, 2.2f, 1.1f), new Vector4(-34f, 14f, 1.2f, 1.6f) })
            {
                m.Quad("Tarmac", new Vector3(p.x - p.z, 0.007f, p.y - p.w), new Vector3(p.x - p.z, 0.007f, p.y + p.w), new Vector3(p.x + p.z, 0.007f, p.y + p.w), new Vector3(p.x + p.z, 0.007f, p.y - p.w), false);
            }
            // Arrows that say where to drive
            foreach (var p in new[] { new Vector3(-28f, 90f, 7.6f), new Vector3(-10f, 90f, 7.6f), new Vector3(-22f, 270f, 12.4f), new Vector3(-4f, 270f, 12.4f), new Vector3(8f, 0f, -20f), new Vector3(8f, 0f, 0f), new Vector3(12f, 180f, -10f) })
            {
                m.At = new Vector3(p.x, 0.011f, p.z); m.Turn = Quaternion.Euler(0, p.y, 0);
                m.Quad("LineWhite", new Vector3(-0.1f, 0, -1.4f), new Vector3(-0.1f, 0, 0.5f), new Vector3(0.1f, 0, 0.5f), new Vector3(0.1f, 0, -1.4f), false); m.Tri("LineWhite", new Vector3(-0.42f, 0, 0.5f), new Vector3(0, 0, 1.4f), new Vector3(0.42f, 0, 0.5f), false);
            }
            m.At = Vector3.zero; m.Turn = Quaternion.identity;
            // Somebody left in a hurry
            foreach (var c in new[] { new Vector4(2f, 14f, 7f, 20f), new Vector4(14f, -14f, 9f, 200f) })
                foreach (float off in new[] { -0.75f, 0.75f })
                    for (int k = 0; k < 14; k++)
                    {
                        float a = (c.w + k * 6f) * Mathf.Deg2Rad, b = (c.w + (k + 1) * 6f) * Mathf.Deg2Rad, r0 = c.z + off - 0.11f, r1 = c.z + off + 0.11f;
                        m.Quad("Rubber", new Vector3(c.x + Mathf.Cos(a) * r0, 0.009f, c.y + Mathf.Sin(a) * r0), new Vector3(c.x + Mathf.Cos(b) * r0, 0.009f, c.y + Mathf.Sin(b) * r0), new Vector3(c.x + Mathf.Cos(b) * r1, 0.009f, c.y + Mathf.Sin(b) * r1), new Vector3(c.x + Mathf.Cos(a) * r1, 0.009f, c.y + Mathf.Sin(a) * r1), false);
                    }
            // Weeds along the fence and the kerbs
            for (int i = 0; i < 150; i++)
            {
                Vector3 p; if (i < 90) { float u = rnd(-54f, 54f); p = Quaternion.Euler(0, i % 4 * 90f, 0) * new Vector3(u, 0, 55.5f); } else p = new Vector3(rnd(-36f, 4f), 0, -28f + i % 3 * 12f + 3.65f);
                for (int k = 0; k < 4; k++) { float a = rnd(0f, 6.28f), h = rnd(0.15f, 0.5f); Vector3 s = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)) * 0.04f, t = p + new Vector3(Mathf.Cos(a) * h * 0.5f, h, Mathf.Sin(a) * h * 0.5f); m.Tri("Jungle", p - s, t, p + s, false); m.Tri("Jungle", p + s, t, p - s, false); }
            }
            // Shopping trolleys: one standing, one on its side
            foreach (var p in new[] { new Vector4(5.2f, 5.4f, 30f, 0f), new Vector4(-1.5f, -14f, 200f, 90f), new Vector4(6.3f, 5.8f, 50f, 0f) })
            {
                m.At = new Vector3(p.x, p.w > 0 ? 0.32f : 0f, p.y); m.Turn = Quaternion.Euler(0, p.z, p.w);
                for (int k = 0; k <= 5; k++) { float y = 0.45f + k * 0.09f, w = 0.24f + k * 0.012f; foreach (int s in new[] { -1, 1 }) m.Beam("Metal", new Vector3(s * w, y, -0.42f), new Vector3(s * w * 0.8f, y + 0.02f, 0.42f), 0.016f, false); m.Beam("Metal", new Vector3(-w * 0.8f, y + 0.02f, 0.42f), new Vector3(w * 0.8f, y + 0.02f, 0.42f), 0.016f, false); }
                for (int k = 0; k <= 6; k++) foreach (int s in new[] { -1, 1 }) m.Beam("Metal", new Vector3(s * 0.23f, 0.45f, -0.42f + k * 0.14f), new Vector3(s * 0.28f, 0.92f, -0.42f + k * 0.14f), 0.014f, false);
                foreach (int s in new[] { -1, 1 }) { m.Beam("Metal", new Vector3(s * 0.25f, 0.12f, -0.4f), new Vector3(s * 0.27f, 1f, -0.52f), 0.03f, false); m.Beam("Metal", new Vector3(s * 0.25f, 0.14f, -0.4f), new Vector3(s * 0.2f, 0.14f, 0.42f), 0.03f, false); foreach (float z in new[] { -0.38f, 0.4f }) m.Box("Rubber", s * 0.23f - 0.02f, 0f, z - 0.06f, s * 0.23f + 0.02f, 0.12f, z + 0.06f, false); }
                m.Beam("Red", new Vector3(-0.3f, 1f, -0.52f), new Vector3(0.3f, 1f, -0.52f), 0.045f, false); m.Box("Metal", -0.24f, 0.44f, -0.42f, 0.24f, 0.46f, 0.42f, false, Mason.Side.None);
            }
            m.At = Vector3.zero; m.Turn = Quaternion.identity;
            m.Done();
            // Wires along two sides, outside the fence
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 last = Vector3.zero;
                for (int i = -3; i <= 3; i++)
                {
                    var p = new Mason(Geo, "Telegraph pole", new Vector3(s * 59f, -0.3f, i * 18f), 0f) { Grime = 0f };
                    p.Beam("Bark", Vector3.zero, new Vector3(0, 8.4f, 0), 0.26f); p.Beam("Bark", new Vector3(-1f, 7.6f, 0), new Vector3(1f, 7.6f, 0), 0.13f, false);
                    if (i > -3) foreach (float o in new[] { -0.9f, 0f, 0.9f }) for (int k = 0; k < 6; k++) { float a = k / 6f, b = (k + 1) / 6f; p.Beam("Black", new Vector3(o, 7.7f - 4f * a * (1 - a) * 1.1f, -18f + a * 18f), new Vector3(o, 7.7f - 4f * b * (1 - b) * 1.1f, -18f + b * 18f), 0.04f, false); }
                    p.Done();
                }
            }
            // The billboard, lit from below. Half the bulbs work.
            var bb = new Mason(Geo, "Billboard", new Vector3(-8f, 0, 59f), 0f) { Grime = 0f };
            foreach (float x in new[] { -5f, 0f, 5f }) bb.Beam("Iron", new Vector3(x, -0.4f, 0.4f), new Vector3(x, 10.5f, 0.4f), 0.3f);
            bb.Box("Gunmetal", -8.2f, 4.8f, 0f, 8.2f, 11.2f, 0.25f, true, Mason.Side.None); bb.Flat("Red", -8f, 5f, 8f, 11f, -0.01f); bb.Flat("LineYellow", -8f, 5f, 8f, 5.9f, -0.02f);
            bb.Box("Iron", -8.4f, 4.4f, -1.1f, 8.4f, 4.5f, 0.2f, true, Mason.Side.None);
            foreach (float x in new[] { -6f, -2f, 2f, 6f }) { bb.Beam("Gunmetal", new Vector3(x, 4.5f, -1f), new Vector3(x, 5f, -1.4f), 0.06f, false); bb.Box(x > 3f ? "Gunmetal" : "NightGlow", x - 0.3f, 4.95f, -1.55f, x + 0.3f, 5.05f, -1.25f, false, Mason.Side.None); }
            bb.Done();
            Sign("LOST? KEEP DRIVING", new Vector3(-8f, 8.3f, 58.95f), 180f, 1.25f, Color.white); Sign("LAST MOTEL FOR 200 MILES", new Vector3(-8f, 5.45f, 58.95f), 180f, 0.6f, new Color(0.2f, 0.05f, 0.05f));
            Lamp(new Vector3(-10f, 7f, 55.5f), new Color(1f, 0.86f, 0.62f), 13f, 1.9f);
        }

        void Motel()
        {
            const float X0 = -55f, X1 = -46f, H = 3f;
            for (int i = 0; i < 9; i++)
            {
                float z = -34f + i * 7f;
                bool open = i % 3 == 1;
                WallX("RoomWall", z, X0, X1, H, "HouseB");
                if (open) WallZ("RoomFront", X1, z, z + 7f, H, "HouseB", new Vector3(z + 1.6f, 1.4f, 2.3f), new Vector3(z + 4.6f, 2.4f, 2.2f));
                else Box("RoomFront", V(X1 - 0.15f, 0, z), V(X1 + 0.15f, H, z + 7f), "HouseB", false);
                Deco("RoomDoor", open ? V(X1 - 0.75f, 1.12f, z + 0.95f) : V(X1 + 0.17f, 1.12f, z + 1.6f), open ? V(1.3f, 2.24f, 0.07f) : V(0.07f, 2.24f, 1.3f), "Red");
                Sign((i + 1).ToString(), V(X1 + 0.22f, 2.6f, z + 1.6f), 90f, 0.34f, new Color(1f, 0.85f, 0.4f));
                if (open) { Box("Sill", V(X1 - 0.2f, 0, z + 3.4f), V(X1 + 0.2f, 0.9f, z + 5.8f), "HouseB", false); Box("Pane", V(X1 - 0.03f, 0.9f, z + 3.4f), V(X1 + 0.03f, 2.2f, z + 5.8f), "Glass", false); }
                else Deco("DarkWindow", V(X1 + 0.17f, 1.5f, z + 4.6f), V(0.05f, 1.3f, 2.4f), i == 6 ? "NightGlow" : "Black");
                if (i == 6) { Deco("Someone", V(X1 + 0.2f, 1.45f, z + 4.9f), V(0.03f, 1.1f, 0.5f), "Shadow"); Make.Shape(PrimitiveType.Sphere, Geo, "Someone", V(X1 + 0.2f, 2.0f, z + 4.9f), V(0.04f, 0.36f, 0.32f), "Shadow"); }
                if (!open) continue;
                Deco("Carpet", V(-50.5f, 0.012f, z + 3.5f), V(8.7f, 0.02f, 6.7f), i == 4 ? "Banner" : "Olive");
                Prop("MotelBed", V(-53f, 0, z + 3.4f), 90f, true, null, "Paint", i == 1 ? new Color(0.14f, 0.24f, 0.42f) : new Color(0.42f, 0.08f, 0.1f));
                Box("Nightstand", V(-54.7f, 0, z + 4.9f), V(-54f, 0.6f, z + 5.6f), "Desk"); Deco("BedLamp", V(-54.35f, 0.8f, z + 5.25f), V(0.26f, 0.36f, 0.26f), "NightGlow");
                Prop("OldTv", V(-46.7f, 0.6f, z + 6.33f), -90f); Box("TVTable", V(-47.3f, 0, z + 5.8f), V(-46.2f, 0.6f, z + 6.85f), "Desk");
                if (i == 4) { for (int k = 0; k < 8; k++) Small(Deco("Blood", V(-50.8f + k * 0.6f, 0.03f, z + 3.2f - k * 0.17f), V(0.6f, 0.012f, 0.4f - k * 0.02f), "Blood", 16f)); }
                Lamp(V(-52f, 1.5f, z + 4.6f), i == 4 ? new Color(1f, 0.4f, 0.3f) : new Color(1f, 0.8f, 0.5f), 7f, 1.1f);
            }
            WallX("RoomWall", 29f, X0, X1, H, "HouseB");
            WallZ("RoomBack", X0, -34f, 29f, H, "HouseB");
            Box("MotelRoof", V(X0 - 0.3f, H, -34.4f), V(X1 + 2.8f, H + 0.3f, 29.4f), "Roof");
            Box("MotelWalk", V(X1, 0, -34f), V(X1 + 2.4f, 0.12f, 29f), "Concrete");
            for (int i = 0; i <= 9; i++) Box("MotelPost", V(X1 + 2.2f, 0, -34f + i * 7f - 0.08f), V(X1 + 2.36f, H, -34f + i * 7f + 0.08f), "PaintWhite", false);
            Round("SignPole", V(-43.4f, 3f, 33f), 0.16f, 6f, "Metal");
            NoNav(Prop("SignArrow", V(-43.4f, 6.4f, 33f), 90f, true, null, "Paint", new Color(0.5f, 0.07f, 0.12f)));
            Box("Vacancy", V(-43.52f, 4.0f, 31.4f), V(-43.28f, 4.8f, 34.6f), "HullDark", false);
            foreach (int s in new[] { -1, 1 })
            {
                Sign("MOTEL", V(-43.4f + s * 0.19f, 6.4f, 32.25f), s * 90f, 0.84f, new Color(1f, 0.5f, 0.78f));
                Sign("VACANCY", V(-43.4f + s * 0.14f, 4.4f, 33f), s * 90f, 0.55f, new Color(0.5f, 1f, 0.65f));
            }
            Lamp(V(-42f, 5f, 33f), new Color(1f, 0.6f, 0.7f), 10f, 1.4f);
            Prop("Vending", V(-45.4f, 0.12f, 30.4f), 90, true);
        }

        /// <summary>Open all night. The lights are on, the coffee is warm.</summary>
        void Diner()
        {
            const float X0 = 28f, X1 = 50f, Z0 = -8f, Z1 = 8f, H = 3.6f;
            Box("DinerFloor", V(X0, 0, Z0), V(X1, 0.06f, Z1), "PaintWhite");
            for (int i = 0; i < 11; i++) for (int k = 0; k < 8; k++) if ((i + k) % 2 == 0) Small(Deco("Checker", V(X0 + 1f + i * 2f, 0.065f, Z0 + 1f + k * 2f), V(1.98f, 0.012f, 1.98f), "Black"));
            WallZ("DinerFront", X0, Z0, Z1, H, "PaintWhite", new Vector3(-5f, 3.6f, 2.7f), new Vector3(0, 1.8f, 2.6f), new Vector3(5f, 3.6f, 2.7f));
            WallX("DinerSide", Z0, X0, X1, H, "PaintWhite", new Vector3(33f, 4f, 2.7f), new Vector3(39f, 4f, 2.7f));
            WallX("DinerSide", Z1, X0, X1, H, "PaintWhite", new Vector3(33f, 4f, 2.7f), new Vector3(47f, 1.5f, 2.4f));
            WallZ("DinerBack", X1, Z0, Z1, H, "PaintWhite");
            WallZ("KitchenWall", 43.6f, Z0, Z1, H, "PaintWhite", new Vector3(-5.6f, 1.6f, 2.5f), new Vector3(0.6f, 5f, 2.2f));
            Box("Hatch", V(43.4f, 0, -1.9f), V(43.8f, 1.1f, 3.1f), "Red", false);
            foreach (float z in new[] { -5f, 5f }) { Box("LowWall", V(X0 - 0.17f, 0, z - 1.8f), V(X0 + 0.17f, 0.9f, z + 1.8f), "Red", false); Box("Pane", V(X0 - 0.03f, 0.9f, z - 1.8f), V(X0 + 0.03f, 2.7f, z + 1.8f), "Glass", false); }
            foreach (var w in new[] { V(33f, 0, Z0), V(39f, 0, Z0), V(33f, 0, Z1) }) { Box("LowWall", V(w.x - 2f, 0, w.z - 0.17f), V(w.x + 2f, 0.9f, w.z + 0.17f), "Red", false); Box("Pane", V(w.x - 2f, 0.9f, w.z - 0.03f), V(w.x + 2f, 2.7f, w.z + 0.03f), "Glass", false); }
            NoNav(Box("DinerRoof", V(X0 - 0.8f, H, Z0 - 0.8f), V(X1 + 0.3f, H + 0.35f, Z1 + 0.8f), "Red"));
            Box("DinerSign", V(X0 - 0.5f, H + 0.35f, -4.4f), V(X0 - 0.2f, H + 2.5f, 4.4f), "HullDark", false);
            Sign("DINER", V(X0 - 0.56f, H + 1.45f, 0), 270f, 1.6f, new Color(0.5f, 0.85f, 1f)); Deco("NeonLine", V(X0 - 0.84f, H + 0.16f, 0), V(0.06f, 0.08f, 17f), "NeonBlue");
            foreach (float y in new[] { 3.02f, 3.16f, 3.3f }) Deco("Chrome", V(X0 - 0.17f, y, 0), V(0.06f, 0.07f, 16.2f), "Metal");
            Prop("Jukebox", V(36f, 0.06f, 7.45f), 180f); Lamp(V(36f, 1.3f, 6.6f), new Color(1f, 0.45f, 0.75f), 5f, 1.4f);
            Deco("DinerCeiling", V((X0 + X1) / 2f, H - 0.012f, 0), V(X1 - X0 - 0.4f, 0.02f, Z1 - Z0 - 0.4f), "PaintWhite");
            // Counter and stools
            Box("Counter", V(40f, 0, -5.6f), V(41f, 1.05f, 5.4f), "Red"); Box("CounterTop", V(39.8f, 1.05f, -5.7f), V(41.2f, 1.12f, 5.5f), "Metal");
            for (int i = 0; i < 6; i++) { { var st = Prop("BarStool", V(39f, 0.06f, -4.8f + i * 1.9f), 0, true, null, "Leather", new Color(0.78f, 0.1f, 0.1f)); st.transform.localScale = V(1.2f, 1.06f, 1.2f); NoNav(st); } if (i % 2 == 0) { Small(Make.Shape(PrimitiveType.Cylinder, Geo, "Cup", V(40.3f, 1.18f, -4.7f + i * 1.9f), V(0.14f, 0.06f, 0.14f), "White")); Small(Deco("Plate", V(40.35f, 1.13f, -4.3f + i * 1.9f), V(0.34f, 0.02f, 0.34f), "White")); } }
            // Booths
            foreach (float z in new[] { -6.2f, 6.2f }) for (int i = 0; i < 2; i++)
            {
                float x = 31.6f + i * 4.6f;
                Box("BoothTable", V(x - 0.5f, 0.72f, z - 1.3f), V(x + 0.5f, 0.8f, z + 1.3f), "PaintWhite"); Round("BoothLeg", V(x, 0.36f, z), 0.08f, 0.72f, "Metal");
                foreach (int s in new[] { -1, 1 }) Prop("DinerSeat", V(x + s * 1.24f, 0.06f, z), s * -90f);
            }
            // Kitchen: whatever is in the pot, don't look.
            Box("Stove", V(48.6f, 0, -5f), V(49.8f, 0.95f, -1f), "Metal"); Round("Pot", V(49.2f, 1.2f, -3.6f), 0.42f, 0.5f, "Gunmetal"); Round("Soup", V(49.2f, 1.44f, -3.6f), 0.38f, 0.03f, "Blood", false);
            Make.Shape(PrimitiveType.Sphere, Geo, "InTheSoup", V(49.1f, 1.46f, -3.5f), Vector3.one * 0.13f, "EyeWhite"); Make.Shape(PrimitiveType.Sphere, Geo, "InTheSoup", V(49.04f, 1.49f, -3.5f), Vector3.one * 0.06f, "Eye");
            Box("Freezer", V(48.2f, 0, 1.4f), V(49.8f, 2.4f, 4f), "PaintWhite"); Box("Bench", V(45f, 0, -1f), V(46.2f, 0.95f, 4f), "Metal");
            for (int i = 0; i < 4; i++) Small(Deco("Meat", V(45.6f, 1.02f, -0.4f + i), V(0.5f, 0.12f, 0.34f), i % 2 == 0 ? "Flesh" : "Marrow", i * 25f));
            for (int i = 0; i < 6; i++) Small(Deco("Blood", V(46.8f + i * 0.1f, 0.075f, 4.4f + i * 0.5f), V(0.4f, 0.012f, 0.6f), "Blood", 10f));
            Lamp(V(35f, 3f, 0), new Color(1f, 0.93f, 0.8f), 14f, 1.7f);
            Lamp(V(46.6f, 3f, 0), new Color(0.75f, 1f, 0.85f), 9f, 1.2f);
            foreach (float z in new[] { -4f, 0f, 4f }) Deco("LightPanel", V(35f, H - 0.04f, z), V(6f, 0.06f, 0.3f), "Light");
        }

        /// <summary>Two pumps, a roof on poles, a shop where the bell still rings.</summary>
        void GasStation()
        {
            foreach (float x in new[] { 17f, 31f }) foreach (float z in new[] { -39f, -28f }) Box("CanopyPost", V(x - 0.2f, 0, z - 0.2f), V(x + 0.2f, 4.8f, z + 0.2f), "PaintWhite", false);
            Box("Canopy", V(14f, 4.8f, -42f), V(34f, 5.6f, -25f), "PaintWhite");
            foreach (float z in new[] { -42.05f, -24.95f }) { Deco("CanopyStripe", V(24f, 5.2f, z), V(20.1f, 0.35f, 0.06f), "Red"); }
            Sign("GAS & GRAB", V(24f, 5.2f, -24.86f), 0f, 0.7f, Color.white);
            for (int i = 0; i < 2; i++)
            {
                float x = 20f + i * 8f;
                Box("PumpIsland", V(x - 0.8f, 0, -37f), V(x + 0.8f, 0.18f, -30f), "Concrete");
                foreach (float z in new[] { -35.4f, -31.6f })
                {
                    NoNav(Prop("GasPump", V(x, 0.18f, z), 0, true, null, "Paint", i == 0 ? new Color(0.6f, 0.07f, 0.06f) : new Color(0.1f, 0.24f, 0.5f)));
                }
            }
            for (int i = 0; i < 2; i++) Deco("LightPanel", V(20f + i * 8f, 4.77f, -33.5f), V(1.2f, 0.06f, 8f), "Light");
            Lamp(V(24f, 4.2f, -33.5f), new Color(0.9f, 1f, 1f), 17f, 1.9f);
            // Shop
            const float X0 = 38f, X1 = 50f, Z0 = -50f, Z1 = -34f, H = 3.4f;
            Box("ShopFloor", V(X0, 0, Z0), V(X1, 0.05f, Z1), "HubTile");
            WallZ("ShopFront", X0, Z0, Z1, H, "HouseA", new Vector3(-42f, 1.8f, 2.5f), new Vector3(-37.4f, 4f, 2.6f), new Vector3(-46.6f, 4f, 2.6f));
            foreach (float z in new[] { -37.4f, -46.6f }) { Box("LowWall", V(X0 - 0.17f, 0, z - 2f), V(X0 + 0.17f, 0.8f, z + 2f), "HouseA", false); Box("Pane", V(X0 - 0.03f, 0.8f, z - 2f), V(X0 + 0.03f, 2.6f, z + 2f), "Glass", false); }
            WallZ("ShopBack", X1, Z0, Z1, H, "HouseA"); WallX("ShopSide", Z0, X0, X1, H, "HouseA", new Vector3(47f, 1.5f, 2.4f)); WallX("ShopSide", Z1, X0, X1, H, "HouseA");
            NoNav(Box("ShopRoof", V(X0 - 0.5f, H, Z0 - 0.4f), V(X1 + 0.4f, H + 0.3f, Z1 + 0.4f), "Roof"));
            for (int i = 0; i < 2; i++) foreach (int s in new[] { -1, 1 }) Prop("Bookcase", V(43f + i * 3f, 0.05f, -46.4f + s * 0.0f + (s < 0 ? 0f : 2.2f)), i == 0 ? 90 : -90, true);
            for (int i = 0; i < 3; i++) Prop("Vending", V(49.4f, 0.05f, -47.6f + i * 1.2f), -90, true, null, "Red", i == 1 ? new Color(0.1f, 0.5f, 0.25f) : new Color(0.12f, 0.35f, 0.75f));
            Box("Till", V(45f, 0, -38.6f), V(48.4f, 1.0f, -37.4f), "Red"); Small(Deco("Register", V(46f, 1.16f, -38f), V(0.5f, 0.32f, 0.4f), "Gunmetal"));
            Lamp(V(44f, 2.8f, -42f), new Color(0.85f, 1f, 0.95f), 11f, 1.4f);
            Prop("Barrel", V(36.6f, 0, -47f), 0); Prop("Cone", V(18f, 0, -24f), 0); Prop("Cone", V(20f, 0, -23.4f), 0);
            Prop("Car", V(24f, 0, -33.5f), 0, true, null, "Paint", new Color(0.2f, 0.22f, 0.26f));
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

            foreach (int s in new[] { -1, 1 }) { Skirting(true, s * half, -half, half, 999f); Skirting(false, s * half, -half, half, 999f); }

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
                    Skirting(false, x + Cell, z, z + Cell, doorAt);
                }
                if (j < Cells - 1 && rng.NextDouble() < 0.55)
                {
                    float doorAt = x + Cell * (0.25f + (float)rng.NextDouble() * 0.5f);
                    WallX("Wall", z + Cell, x, x + Cell, H, "Wallpaper", new Vector3(doorAt, 1.6f, 2.3f));
                    Skirting(true, z + Cell, x, x + Cell, doorAt);
                }
                if (rng.NextDouble() < 0.25 && i + j > 0 && pillars.Add(i * Cells + j))
                    Box("Pillar", new Vector3(x + Cell / 2 - 0.35f, 0, z + Cell / 2 - 0.35f), new Vector3(x + Cell / 2 + 0.35f, H, z + Cell / 2 + 0.35f), "Wallpaper", false);
                // Fluorescent panels; some missing (dark patches)
                if (rng.NextDouble() < 0.75)
                    LightPanel(new Vector3(x + Cell / 2, H - 0.03f, z + Cell / 2), new Vector3(1.2f, 0.04f, 0.6f), new Color(1f, 0.97f, 0.8f));
                if (rng.NextDouble() < 0.08) Deco("Stain", new Vector3(x + (float)rng.NextDouble() * Cell, 0.012f, z + (float)rng.NextDouble() * Cell), new Vector3(1.2f, 0.01f, 0.8f), "Dirt");
            }
            // A couple of real lights for mood near the start
            Lamp(new Vector3(-half + Cell / 2, H - 0.4f, -half + Cell / 2), new Color(1f, 0.95f, 0.7f), 10f, 0.8f);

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
            // Things somebody left. The dummies always look your way when you come in.
            string[] left = { "Mannequin", "OldTv", "Couch", "Mannequin", "Bookcase", "OldTv", "ClothesRack", "Mannequin", "Vending", "Couch", "Mannequin", "OldTv" };
            for (int k = 0; k < left.Length && free.Count > 6; k++)
            {
                var p = Take(k * 13 + 5) + new Vector3(k % 2 == 0 ? 1.1f : -1.1f, 0, k % 3 == 0 ? 1.2f : -1.2f);
                bool cloth = left[k] == "Mannequin" || left[k] == "Couch";
                NoNav(Prop(left[k], p, Mathf.Atan2(Spawn.position.x - p.x, Spawn.position.z - p.z) * Mathf.Rad2Deg + (k % 4) * 9f, true, null, cloth ? "Paint" : null, cloth ? new Color(0.36f, 0.3f, 0.14f) : (Color?)null));
                if (left[k] == "OldTv") Lamp(p + new Vector3(0, 0.5f, 0), new Color(0.6f, 0.8f, 1f), 4f, 1.2f);
            }
        }

        /// <summary>Skirting along both sides of a wall, except where the door is.</summary>
        void Skirting(bool alongX, float at, float from, float to, float door)
        {
            float a = Mathf.Min(door - 0.8f, to), b = door + 0.8f;
            for (int part = 0; part < 2; part++)
            {
                float u = part == 0 ? from : b, w = part == 0 ? a : to;
                if (w - u < 0.05f || u > to) continue;
                Deco("Skirt", alongX ? new Vector3((u + w) / 2f, 0.07f, at) : new Vector3(at, 0.07f, (u + w) / 2f), alongX ? new Vector3(w - u, 0.14f, 0.34f) : new Vector3(0.34f, 0.14f, w - u), "Desk");
            }
        }
    }
}
