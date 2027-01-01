using System.Collections.Generic;
using UnityEngine;
using Rng = System.Random;

namespace Boscis
{
    /// <summary>
    /// Where you live between rounds: an old submarine, hanging over the edge of a trench. In front the glass nose, behind it the control room (the big screen, the settings,
    /// the computer), then the bunks, and at the back the bay with the hole in the floor: that's the way out into the water.
    /// The deck is y = 0, the bow is +Z. All of it is modelled in tools/blender/make_sub.py.
    /// </summary>
    public class SubMap : LevelMap
    {
        /// <summary>The hull: how wide, how high its middle is, where it ends.</summary>
        public const float Wide_ = 3.8f, Mid = 1.3f, Bow = 14f, Stern = -16f, PoolTop = -0.3f;
        /// <summary>How far out the current lets you go, and how high up.</summary>
        public const float Far_ = 95f, Top = 16f;
        /// <summary>Under the hole in the floor.</summary>
        public static readonly Vector3 Hatch = new Vector3(0, -3.4f, -11.5f);

        /// <summary>Where the computer, the screens and the locker are.</summary>
        public readonly Dictionary<string, Pose> BoardSpots = new Dictionary<string, Pose>();

        /// <summary>Air, not water.</summary>
        public bool Dry(Vector3 p)
        {
            float x = p.x, y = p.y - Mid;
            if (p.y < PoolTop) return false; // below the deck there's only the pool
            if (p.z > Bow) return x * x + y * y + (p.z - Bow) * (p.z - Bow) < Wide_ * Wide_;
            return p.z > Stern && x * x + y * y < Wide_ * Wide_;
        }

        /// <summary>How deep the bottom is: a shelf under the submarine, and then it goes down.</summary>
        public static float Bed(float x, float z)
        {
            float d = Mathf.Sqrt(x * x + z * z), k = Mathf.Clamp01((d - 22f) / 70f);
            return -11.5f - k * k * (3f - 2f * k) * 34f + (Mathf.PerlinNoise(x * 0.045f + 11f, z * 0.045f + 5f) - 0.5f) * (4f + k * 9f);
        }

        protected override void BuildGeometry()
        {
            Air("hub", new Color(0.004f, 0.012f, 0.020f), new Color(0.20f, 0.24f, 0.27f), new Color(0.006f, 0.020f, 0.032f), 12f, 48f, 0.05f);
            Horizon = new Color(0.006f, 0.020f, 0.032f); Below = new Color(0.002f, 0.006f, 0.010f);
            SunColor = new Color(0.4f, 0.65f, 0.8f); Blades = 0f; Far = 110f; FallY = -70f; Drop = -90f;

            Land(Bed, -110, 110, -110, 110, 5.5f, "Sand", (x, z) => Mathf.Lerp(0.5f, 0.24f, Mathf.InverseLerp(-12f, -45f, Bed(x, z))));
            Hull();
            Control();
            Quarters();
            Bay();
            Outside();

            Spawn = new Pose(V(0, 0, 2.6f), Quaternion.identity);
            Exit = new Pose(V(0, 0, -8f), Quaternion.identity);
            for (int k = 0; k < 8; k++) RunnerSpawns.Add(V(-0.9f + k % 2 * 1.8f, 0, -5f + k * 1.9f));
            Roam = new Bounds(V(0, 1.2f, -1f), V(7.2f, 2.8f, 29f));
            RoamDetail = 0.12f;
        }

        void Hull()
        {
            NoNav(Prop("SubHull", Vector3.zero, 0f));
            Prop("SubDeck", Vector3.zero, 0f);
            NoNav(Prop("SubBow", V(0, Mid, Bow), 0f));
            foreach (float z in new[] { 2f, -6f }) { NoNav(Prop("SubBulkhead", V(0, 0, z), 0f)); NoNav(Prop("SubHatch", V(0.78f, 0.32f, z - 0.1f), 104f)); }
        }

        void Control()
        {
            NoNav(Prop("SubConsole", V(0, 0, 12.6f), 0f));
            NoNav(Prop("SubPeriscope", V(0, 0, 9.4f), 0f));
            NoNav(Prop("SubValves", V(-3.35f, 1.1f, 11.2f), 90f));
            NoNav(Prop("SubRadio", V(3.05f, 0f, 12.0f), -90f));
            BoardSpots["lobby"] = new Pose(V(2.55f, 1.62f, 6.6f), Quaternion.Euler(0, -90f, 0));
            BoardSpots["rules"] = new Pose(V(-2.75f, 1.62f, 4.7f), Quaternion.Euler(0, 90f, 0));
            BoardSpots["computer"] = new Pose(V(-2.45f, 0.78f, 8.1f), Quaternion.Euler(0, 90f, 0));
            NoNav(Prop("SubDesk", V(-2.75f, 0, 8.1f), 90f));
            foreach (float z in new[] { 4.2f, 7.6f, 11f }) Cage(z, z > 10f ? new Color(1f, 0.25f, 0.16f) : new Color(1f, 0.82f, 0.58f), z > 10f ? 0.9f : 1.5f);
        }

        void Quarters()
        {
            foreach (float z in new[] { 0.1f, -3.6f }) NoNav(Prop("SubBunks", V(-3.1f, 0, z), 90f));
            NoNav(Prop("SubTable", V(2.35f, 0, -1.7f), 90f));
            NoNav(Small(Prop("SubLockers", V(3.0f, 0, -4.7f), -90f)));
            NoNav(Small(Prop("SubValves", V(3.35f, 1.1f, 0.9f), -90f)));
            BoardSpots["camera"] = new Pose(V(2.4f, 1.9f, 0.9f), Quaternion.Euler(0, 180f, 0));
            Cage(-0.3f, new Color(1f, 0.78f, 0.5f), 1.2f); Cage(-3.9f, new Color(1f, 0.78f, 0.5f), 0.7f);
        }

        void Bay()
        {
            NoNav(Prop("SubPool", V(0, 0, -11.5f), 0f));
            Deco("WaterPool", V(0, PoolTop - 0.02f, -11.5f), V(3.3f, 0.02f, 4.0f), "WaterStill");
            NoNav(Prop("SubWinch", V(0, 0, -14.6f), 0f));
            NoNav(Prop("SubRack", V(-3.15f, 0, -11.2f), 90f));
            NoNav(Small(Prop("PackageSmall", V(2.55f, 0.16f, -14.3f), 20f))); NoNav(Small(Prop("SubBasket", V(2.5f, 0, -14.2f), 0f)));
            BoardSpots["locker"] = new Pose(V(2.75f, 1.55f, -8.6f), Quaternion.Euler(0, -90f, 0));
            Cage(-8.2f, new Color(1f, 0.82f, 0.58f), 1.2f);
            Lamp(V(0, -1.6f, -11.5f), new Color(0.25f, 0.85f, 0.95f), 9f, 2.0f); // light in the water
            Lamp(V(0, 2.4f, -14.4f), new Color(1f, 0.22f, 0.14f), 7f, 1.1f);
        }

        /// <summary>A lamp in a cage on the ceiling.</summary>
        void Cage(float z, Color c, float power)
        {
            NoNav(Small(Prop("SubLamp", V(0, 4.72f, z), 0f, false)));
            Lamp(V(0, 3.6f, z), c, 8.5f, power);
        }

        void Outside()
        {
            // The floodlights: a pale cone to both sides, one down, and the nose.
            Lamp(V(0, -4.5f, -11.5f), new Color(0.45f, 0.85f, 0.95f), 15f, 2.2f);
            Lamp(V(0, 1.5f, 21f), new Color(0.55f, 0.85f, 0.95f), 20f, 1.9f);
            foreach (int s in new[] { -1, 1 }) Lamp(V(s * 8f, -3f, 0), new Color(0.5f, 0.85f, 0.95f), 15f, 1.5f);
            NoNav(Prop("SubAnchor", V(6.5f, Bed(6.5f, 13f), 13f), 30f));
            var rng = new Rng(77);
            System.Func<float, float, float> r = (a, b) => a + (float)rng.NextDouble() * (b - a);
            System.Func<float, float, Vector3> floor = (a, far) => { float x = Mathf.Cos(a) * far, z = Mathf.Sin(a) * far; return V(x, Bed(x, z), z); };
            // What went down here before you did.
            string[] wrecks = { "SubWreck", "JetWreck", "FishingBoat", "TankWreck", "SubWreck", "FishingBoat" };
            for (int i = 0; i < wrecks.Length; i++)
            {
                var p = floor(i * 1.05f + 0.4f, 34f + i * 9f);
                var w = Solid(wrecks[i], p + Vector3.down * 0.4f, r(0, 360), wrecks[i] == "SubWreck" ? 2.6f : 1.5f);
                w.transform.localRotation *= Quaternion.Euler(r(-14, 14), 0, r(-26, 26));
            }
            for (int i = 0; i < 46; i++)
            {
                var p = floor(r(0, 6.28f), r(11f, Far_));
                Solid("SeaRocks", p + Vector3.down * r(1.2f, 2.6f), r(0, 360), r(0.5f, 1.7f));
            }
            string[] plants = { "Kelp", "CoralFan", "CoralBrain", "CoralTubes", "Kelp", "Kelp" };
            for (int i = 0; i < 90; i++)
            {
                var p = floor(r(0, 6.28f), r(9f, 62f));
                var g = Small(Prop(plants[i % plants.Length], p + Vector3.down * 0.1f, r(0, 360), false));
                g.transform.localScale = Vector3.one * (i % 6 == 0 || i % 6 > 3 ? r(1.6f, 3.4f) : r(1f, 2.2f));
            }
            // Ribs of something very big.
            for (int i = 0; i < 7; i++) { var p = floor(2.3f, 30f) + V(0, 0, i * 2.6f - 8f); p.y = Bed(p.x, p.z) - 0.4f; NoNav(Prop("SeaRib", p, 0f)); }
        }

        protected override void AfterBuild()
        {
            Sea.Fill(this);
            Life.Fishes(new Bounds(V(0, -5f, 24f), V(22f, 6f, 14f)), "#8FA3A8", "#5E7680");
            Life.Fishes(new Bounds(V(-18f, -7f, -6f), V(14f, 5f, 18f)), "#7C8C90");
        }
    }
}
