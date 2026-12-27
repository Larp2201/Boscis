using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// The shopping centre under the lab: take the lift. Three shops down each side with real windows, one at the end, a gallery with
    /// stairs up to it, and in the middle, turning round under the spotlights, this season's bundle (Hub/Bundle.cs).
    /// It stands a long way off beside the lab, where nobody can see it from.
    /// </summary>
    public partial class HubMap
    {
        /// <summary>The middle of the floor of the shopping centre.</summary>
        public static readonly Vector3 Mall = new Vector3(230f, 0, 0);
        const float MallX = 8f, MallZ0 = -14.4f, MallZ1 = 14.4f, Up = 4.2f, MallH = 8.6f, Deep = 7f, Wide = 9f;

        /// <summary>Where the shopkeepers stand (feet, which way they look) and what for.</summary>
        public readonly List<KeyValuePair<string, Pose>> Keepers = new List<KeyValuePair<string, Pose>>();
        public Pose Stage { get; private set; }

        static Vector3 M(float x, float y, float z) => Mall + new Vector3(x, y, z);

        void LiftLobby()
        {
            const float x0 = X, x1 = 21f, z0 = -9.8f, z1 = -0.2f, h = 4.4f;
            Box("LobbyFloor", new Vector3(x0, -0.2f, z0), new Vector3(x1, 0f, z1), "MallFloor");
            WallZ("LobbyBack", x1, z0, z1, h, "MallWall", new Vector3(-5f, 3.46f, 2.82f));
            WallX("LobbyS", z0, x0, x1, h, "MallWall");
            WallX("LobbyN", z1, x0, x1, h, "MallWall");
            NoNav(Box("LobbyRoof", new Vector3(x0, h, z0 - 0.2f), new Vector3(x1 + 0.2f, h + 0.3f, z1 + 0.2f), "Ceiling"));
            // The front: a yellow frame and a sign you can't miss.
            Box("ShopFrame", new Vector3(x0 - 0.32f, 3.55f, -9.5f), new Vector3(x0 + 0.2f, 3.85f, -0.5f), "Yellow", false);
            foreach (float z in new[] { -9.35f, -0.65f }) Box("ShopFrame", new Vector3(x0 - 0.32f, 0, z - 0.15f), new Vector3(x0 + 0.2f, 3.6f, z + 0.15f), "Yellow", false);
            Deco("ShopSign", new Vector3(x0 - 0.24f, 5.1f, -5f), new Vector3(0.12f, 1.9f, 8.6f), "Black");
            foreach (float y in new[] { 4.2f, 6f }) Deco("ShopSignEdge", new Vector3(x0 - 0.3f, y, -5f), new Vector3(0.1f, 0.07f, 8.6f), "NeonPink");
            Sign("SHOPPING CENTRE", new Vector3(x0 - 0.34f, 5.12f, -5f), -90f, 0.82f, new Color(1f, 0.85f, 0.3f));
            LightPanel(new Vector3(18.5f, h - 0.04f, -5f), new Vector3(0.5f, 0.07f, 7f), new Color(1f, 0.95f, 0.85f), true, 10f, 1.1f);
            foreach (float z in new[] { -8.7f, -1.3f }) { Round("Planter", new Vector3(20.1f, 0.3f, z), 0.42f, 0.6f, "Planter"); Prop("Fern", new Vector3(20.1f, 0.55f, z), z * 40f, false); }
            // What's down there.
            Deco("Poster", new Vector3(x1 - 0.19f, 1.75f, -8.0f), new Vector3(0.05f, 2.5f, 1.7f), "Black");
            Deco("PosterEdge", new Vector3(x1 - 0.18f, 1.75f, -8.0f), new Vector3(0.03f, 2.6f, 1.8f), "NeonPink");
            Sign("NEW\nROADMAN\nBUNDLE", new Vector3(x1 - 0.23f, 2.1f, -8.0f), -90f, 0.27f, Color.white);
            Sign("FREE!", new Vector3(x1 - 0.23f, 1.1f, -8.0f), -90f, 0.42f, new Color(1f, 0.35f, 0.65f));
            Lift.Create(transform, Geo, new KeyValuePair<string, Pose>("THE LAB", new Pose(new Vector3(x1 + 1.77f, 0.02f, -5f), Quaternion.Euler(0, 90f, 0))),
                new KeyValuePair<string, Pose>("THE SHOPS", new Pose(M(0, 0.02f, MallZ0 - 1.77f), Quaternion.Euler(0, 180f, 0))));
        }

        // ---------------------------------------------------------------- the building

        void ShoppingCentre()
        {
            var m = new Mason(Geo, "Centre", Mall, 0f) { Grime = 0.6f };
            m.Box("MallFloor", -MallX, -0.2f, MallZ0, MallX, 0f, MallZ1, true, Mason.Side.None);
            // Dark bands in the floor, round the stage and along the shops.
            foreach (int s in new[] { -1, 1 })
            {
                m.Box("ShopTile", s * 7.1f - 0.35f, 0f, MallZ0, s * 7.1f + 0.35f, 0.012f, MallZ1, false);
                foreach (float z in new[] { -4.6f, 6.6f }) m.Box("ShopTile", -6.7f, 0f, z - 0.2f, 6.7f, 0.012f, z + 0.2f, false);
            }
            // The end with the lift.
            foreach (int s in new[] { -1, 1 }) m.Box("MallWall", s < 0 ? -MallX - 0.3f : 1.73f, 0, MallZ0 - 0.3f, s < 0 ? -1.73f : MallX + 0.3f, MallH, MallZ0);
            m.Box("MallWall", -1.73f, 2.82f, MallZ0 - 0.3f, 1.73f, MallH, MallZ0, true, Mason.Side.None);
            // The gallery, both sides, and the terrace over the shop at the far end.
            foreach (int s in new[] { -1, 1 })
            {
                m.Box("MallWall", Mathf.Min(s * 5.4f, s * MallX), Up - 0.35f, MallZ0, Mathf.Max(s * 5.4f, s * MallX), Up - 0.02f, MallZ1, true, Mason.Side.None);
                m.Box("MallFloor", Mathf.Min(s * 5.4f, s * MallX), Up - 0.02f, MallZ0, Mathf.Max(s * 5.4f, s * MallX), Up, MallZ1, true, Mason.Side.Bottom);
                m.Box("NeonBlue", s * 5.4f - 0.02f, Up - 0.2f, MallZ0, s * 5.4f + 0.02f, Up - 0.14f, MallZ1, false, Mason.Side.None);
                Rail(m, new Vector3(s * 5.4f, Up, MallZ0), new Vector3(s * 5.4f, Up, MallZ1));
                // Shut, for now: the shops upstairs.
                float from = MallZ0 - 0.3f;
                for (int i = 0; i < 3; i++)
                {
                    if (!IsOpen(s, i)) continue;
                    float mid = -9f + i * 9.3f;
                    m.Box("MallWall", s < 0 ? -MallX - 0.3f : MallX, Up, from, s < 0 ? -MallX : MallX + 0.3f, MallH, mid - Wide * 0.5f - 0.1f);
                    m.Box("MallWall", s < 0 ? -MallX - 0.3f : MallX, Up + 3.8f, mid - Wide * 0.5f - 0.1f, s < 0 ? -MallX : MallX + 0.3f, MallH, mid + Wide * 0.5f + 0.1f);
                    from = mid + Wide * 0.5f + 0.1f;
                }
                m.Box("MallWall", s < 0 ? -MallX - 0.3f : MallX, Up, from, s < 0 ? -MallX : MallX + 0.3f, MallH, MallZ1 + Deep + 0.3f);
                Wing(m, s);
                Steps(m, s);
                // Before the first shop and after the last one.
                foreach (var e in new[] { new Vector2(MallZ0 - 0.3f, -9f - Wide * 0.5f - 0.1f), new Vector2(9.6f + Wide * 0.5f + 0.1f, MallZ1 + 0.3f) })
                    m.Box("MallWall", s < 0 ? -MallX - 0.3f : MallX, 0, e.x, s < 0 ? -MallX : MallX + 0.3f, Up, e.y);
                // Beside the shop at the end: a wall with a poster.
                m.Box("MallWall", s < 0 ? -MallX : 4.5f, 0, MallZ1, s < 0 ? -4.5f : MallX, Up - 0.35f, MallZ1 + 0.3f);
            }
            m.Box("MallWall", -MallX, Up - 0.35f, MallZ1, MallX, Up - 0.02f, MallZ1 + Deep, true, Mason.Side.None);
            m.Box("MallFloor", -MallX, Up - 0.02f, MallZ1, MallX, Up, MallZ1 + Deep, true, Mason.Side.Bottom);
            Rail(m, new Vector3(-3.5f, Up, MallZ1), new Vector3(3.5f, Up, MallZ1));
            m.Box("MallWall", -MallX - 0.3f, Up, MallZ1 + Deep, MallX + 0.3f, MallH, MallZ1 + Deep + 0.3f);
            // A glass roof on steel.
            for (int i = 0; i <= 9; i++)
            {
                float z = Mathf.Lerp(MallZ0, MallZ1 + Deep, i / 9f);
                m.Beam("HullDark", new Vector3(-MallX, MallH - 0.1f, z), new Vector3(0, MallH + 1.3f, z), 0.16f, true, 0.26f);
                m.Beam("HullDark", new Vector3(MallX, MallH - 0.1f, z), new Vector3(0, MallH + 1.3f, z), 0.16f, true, 0.26f);
            }
            foreach (float k in new[] { 0f, 0.5f, 1f })
                foreach (int s in new[] { -1, 1 }) m.Beam("HullDark", new Vector3(s * MallX * k, MallH + 1.3f * (1f - k), MallZ0), new Vector3(s * MallX * k, MallH + 1.3f * (1f - k), MallZ1 + Deep), 0.12f);
            foreach (float z in new[] { MallZ0 - 0.1f, MallZ1 + Deep + 0.1f }) { m.Tri("MallWall", new Vector3(-MallX, MallH, z), new Vector3(0, MallH + 1.35f, z), new Vector3(MallX, MallH, z)); m.Tri("MallWall", new Vector3(MallX, MallH, z), new Vector3(0, MallH + 1.35f, z), new Vector3(-MallX, MallH, z)); }
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 a = new Vector3(s * MallX, MallH + 0.05f, MallZ0), b = new Vector3(0, MallH + 1.36f, MallZ0), c = new Vector3(0, MallH + 1.36f, MallZ1 + Deep), d = new Vector3(s * MallX, MallH + 0.05f, MallZ1 + Deep);
                if (s < 0) m.Quad("Glass", a, d, c, b); else m.Quad("Glass", a, b, c, d);
            }
            m.Done();
            Barrier(M(-MallX - 1f, MallH + 1.4f, MallZ0 - 1f), M(MallX + 1f, MallH + 2.4f, MallZ1 + Deep + 1f));
            foreach (int s in new[] { -1, 1 }) Barrier(M(s < 0 ? -MallX - 2f : MallX + 0.3f, MallH - 0.4f, MallZ0 - 1f), M(s < 0 ? -MallX - 0.3f : MallX + 2f, MallH + 2.4f, MallZ1 + Deep + 1f));

            // Which shop is where. West side, east side, and the one at the end.
            Unit("BANANA HATS", -1, 0, "Plank", "Orange", new Color(1f, 0.62f, 0.2f), "hats", 8);
            Unit("ABOUT FACE", -1, 1, "HullDark", "NeonPurple", new Color(0.8f, 0.55f, 1f), "masks", 7);
            Unit("MONKEREX", -1, 2, "Hull", "White", Color.white, "jackets", 8);
            Unit("BARREL & SON", 1, 0, "Gunmetal", "NeonRed", new Color(1f, 0.36f, 0.3f), "guns", 8);
            Unit("POWER UP", 1, 1, "Wallpaper", "NeonGreen", new Color(0.5f, 1f, 0.5f), "abilityshop", 8);
            Unit("PET MONSTERS", 1, 2, "Brick", "NeonPink", new Color(1f, 0.5f, 0.8f), "monstershop", 8);
            Unit("DIG DEEP", 0, 0, "Slate", "NeonOrange", new Color(1f, 0.65f, 0.25f), "pickaxes", 6);

            Unit("A CUT ABOVE", -1, 2, "White", "NeonRed", new Color(1f, 0.92f, 0.86f), "barber", 8, Up);
            Unit("THE LAST WORD", -1, 1, "Banner", "NeonRed", new Color(1f, 0.25f, 0.2f), "finishers", 8, Up);

            Unit("ODDS & ENDS", 1, 0, "HullDark", "NeonBlue", new Color(0.45f, 0.8f, 1f), "odd", 8, Up);
            Unit("THE FULL SET", 1, 2, "Banner", "NeonPink", new Color(1f, 0.55f, 0.85f), "bundles", 6, Up);
            Unit("HEAVY HANDED", 1, 1, "Brick", "NeonOrange", new Color(1f, 0.6f, 0.2f), "heavy", 8, Up);

            // The information desk, right in front of you when the doors open: your coins and your level.
            Box("Desk", M(-5.4f, 0, -9.9f), M(-2.4f, 0.75f, -9.0f), "HullDark");
            Deco("DeskTop", M(-3.9f, 0.77f, -9.45f), new Vector3(3.2f, 0.06f, 1.05f), "Yellow");
            BoardSpots["desk"] = new Pose(M(-3.9f, 1.68f, -9.4f), Quaternion.Euler(0, 180f, 0));

            // The stage in the middle.
            Round("Stage", M(0, 0.17f, 1f), 3.1f, 0.34f, "Black", true, true);
            Round("StageGlow", M(0, 0.3f, 1f), 3.16f, 0.05f, "NeonPink", false);
            Round("StageStep", M(0, 0.07f, 1f), 3.6f, 0.14f, "HullDark", true, true);
            Stage = new Pose(M(0, 0.34f, 1f), Quaternion.Euler(0, 180f, 0));
            BoardSpots["bundle"] = new Pose(M(3.5f, 1.45f, -4.2f), Quaternion.Euler(0, 200f, 0));
            BoardSpots["bundlesign"] = new Pose(M(0, 5.6f, 1f), Quaternion.Euler(0, 180f, 0));
            foreach (int s in new[] { -1, 1 }) Pipe(M(s * 2.2f, 6.2f, 1f), M(s * 2.2f, MallH + 0.9f, 1f), 0.02f, "Metal");

            // Somewhere to sit, and something green.
            foreach (float z in new[] { -6.6f, 9.0f })
                foreach (int s in new[] { -1, 1 })
                {
                    if (z < 0f && s < 0) continue;
                    if (z > 0f) continue;
                    Prop("Bench", M(s * 4.2f, 0, z), 0f, true);
                }
            Prop("PlanterBench", M(-4.5f, 0, -5.4f), 0);
            Prop("Palm", M(-4.5f, 0.64f, -5.4f), 40f, false).transform.localScale = Vector3.one * 0.72f;
            Prop("Fern", M(-4.1f, 0.66f, -5.1f), 10f, false).transform.localScale = Vector3.one * 0.5f;
            foreach (var p in new[] { new Vector3(6.9f, 0, -13.5f), new Vector3(-6.4f, 0, -13.2f), new Vector3(2.6f, 0, 12.9f), new Vector3(-2.6f, 0, 12.9f) })
            {
                Round("Planter", Mall + p + Vector3.up * 0.3f, 0.62f, 0.6f, "Planter");
                Prop("Palm", Mall + p + Vector3.up * 0.5f, p.x * 50f).transform.localScale = Vector3.one * 0.62f;
            }
            Prop("Vending", M(6.9f, Up, 15.6f), -90f);
            Dress();
            // Upstairs: tables on the terrace.
            for (int i = 0; i < 3; i++)
            {
                Vector3 p = M(-4.6f + i * 4.6f, Up, 17.4f + i % 2 * 1.4f);
                Prop("Table", p, i * 20f);
                for (int k = 0; k < 3; k++) Prop("Stool", p + Quaternion.Euler(0, k * 120f + i * 30f, 0) * new Vector3(0, 0, 1.05f), k * 40f);
            }
            Counter();

            foreach (float z in new[] { -9.5f, 1f, 11f }) Lamp(M(0, 6.6f, z), new Color(1f, 0.96f, 0.9f), 14f, 1.0f);
            Lamp(M(0, 6.8f, 18f), new Color(1f, 0.85f, 0.65f), 11f, 1.0f);
            var lazy = new[] { Gesture.Eat, Gesture.Nose, Gesture.Scratch, Gesture.Think };
            Spot(M(-6.7f, 0, -8.0f), M(-9f, 0.8f, -8.0f), lazy);
            Spot(M(6.8f, 0, -5.2f), M(9f, 0.8f, -5.2f), lazy);
            Spot(M(-2f, 0, -3.2f), M(0, 1f, 1f), Gesture.Think, Gesture.Clap, Gesture.Reach);
            Spot(M(1.4f, 0, -3.4f), M(0, 1f, 1f), Gesture.Think, Gesture.Wave, Gesture.Laugh);
            Pastimes.Add(new Pastime { Stand = M(4.2f, 0, -7.6f), Seat = M(4.2f, 0.44f, -6.7f), Face = M(4.2f, 0, -12f), Does = new[] { Gesture.Sit, Gesture.Eat, Gesture.Sleep } });
        }

        /// <summary>What makes it a shopping centre instead of a hall: columns, a snack kiosk, flags under the roof, plants upstairs.</summary>
        void Dress()
        {
            // The galleries stand on something.
            foreach (int s in new[] { -1, 1 })
            {
                foreach (float z in new[] { -4.35f, 4.95f }) { var c = Prop("MallColumn", M(s * 6f, 0, z), 0f); c.transform.localScale = new Vector3(0.62f, (Up - 0.35f) / 4.2f, 0.62f); NoNav(c); }
                // A warm line under the gallery, along the shops.
                for (int i = 0; i < 3; i++) Deco("Line", M(s * 6.7f, Up - 0.37f, -9f + i * 9.3f), new Vector3(0.14f, 0.04f, 7.4f), "Light");
                // Gold round the dark bands in the floor.
                foreach (float x in new[] { 6.72f, 7.48f }) Deco("Inlay", M(s * x, 0.008f, 0), new Vector3(0.035f, 0.016f, MallZ1 - MallZ0), "OldGold");
                // Flags from the roof, one colour per shop below.
                for (int i = 0; i < 3; i++)
                {
                    float z = -9.6f + i * 6.4f;
                    string mat = s < 0 ? new[] { "Orange", "Purple", "White" }[i] : new[] { "Red", "Green", "NeonPink" }[i];
                    Deco("FlagBar", M(s * 3.4f, 7.55f, z), new Vector3(1.3f, 0.05f, 0.05f), "Metal");
                    foreach (int e in new[] { -1, 1 }) Deco("FlagWire", M(s * 3.4f + e * 0.55f, 8.05f, z), new Vector3(0.015f, 1f, 0.015f), "Black");
                    Deco("Flag", M(s * 3.4f, 6.45f, z), new Vector3(1.15f, 2.15f, 0.03f), "Black");
                    Deco("Flag", M(s * 3.4f, 6.55f, z), new Vector3(0.95f, 1.75f, 0.045f), mat);
                    var b = Prop("Banana", M(s * 3.4f, 6.35f, z - 0.06f), 0f, false); b.transform.localScale = Vector3.one * 3.4f; b.transform.localRotation = Quaternion.Euler(-90f, 0, s * 25f);
                }
                // Something green along the glass upstairs, and somewhere to sit.
                for (int i = 0; i < 6; i++) { var f = Prop("Fern", M(s * 5.75f, Up + 0.02f, -13f + i * 4.6f), i * 70f, false); f.transform.localScale = Vector3.one * (0.55f + i % 3 * 0.12f); }
                foreach (float z in new[] { -4.4f, 4.9f }) Prop("Bench", M(s * 7.4f, Up, z), -s * 90f);
            }
            // Bananas, right by the way in.
            NoNav(Prop("MallKiosk", M(4.1f, 0, -10.3f), 200f));
            Lamp(M(4.1f, 2.2f, -10.3f), new Color(1f, 0.85f, 0.55f), 6f, 0.9f);
            // Over the lift, for when you turn round: where you are.
            Deco("Name", M(0, 5.5f, MallZ0 + 0.05f), new Vector3(9.4f, 1.7f, 0.1f), "Black");
            foreach (float y in new[] { 4.66f, 6.34f }) Deco("NameEdge", M(0, y, MallZ0 + 0.1f), new Vector3(9.4f, 0.06f, 0.08f), "NeonPink");
            Sign("BOSCIS CENTRE", M(0, 5.5f, MallZ0 + 0.13f), 0f, 0.95f, new Color(1f, 0.85f, 0.3f));
        }

        /// <summary>What a shop has in its windows and on its walls. <paramref name="at"/> = a place in the shop (x along the front, y up, z in).</summary>
        void Stock(string spot, float yaw, System.Func<float, float, float, Vector3> at, string neon)
        {
            const float top = 0.46f;
            System.Action<string, float, float, float, float, float> put = (model, x, y, d, turn, size) =>
            {
                var go = Prop(model, at(x, y, d), yaw + turn, false);
                go.transform.localScale = Vector3.one * size;
            };
            // A block to put things on, as high as you like.
            System.Action<float, float, float, float> block = (x, d, w, h) => Deco("Block", at(x, top + h * 0.5f, d), new Vector3(w, h, w), "White", yaw);
            switch (spot)
            {
                case "hats":
                    string[] hats = { "HatCowboy", "HatWizard", "HatTop", "HatViking", "HatCrown", "HatParty" };
                    for (int i = 0; i < 6; i++)
                    {
                        float x = (i < 3 ? -3.85f : 2.0f) + i % 3 * 0.92f, h = 0.35f + i * 5 % 3 * 0.28f;
                        block(x, 0.62f, 0.3f, h); put(hats[i], x, top + h, 0.62f, 180f + i * 23 % 40 - 20, 1.25f);
                    }
                    break;
                case "barber":
                    foreach (int s in new[] { -1, 1 })
                    {
                        // Two chairs in front of a round mirror, and the pole by the door
                        float x = s * 2.9f - 0.2f;
                        Deco("ChairFoot", at(x, 0.05f, 3.1f), new Vector3(0.62f, 0.1f, 0.62f), "Metal", yaw); Deco("ChairPost", at(x, 0.26f, 3.1f), new Vector3(0.12f, 0.34f, 0.12f), "Metal", yaw);
                        Deco("ChairSeat", at(x, 0.48f, 3.1f), new Vector3(0.62f, 0.13f, 0.6f), "Red", yaw); Deco("ChairBack", at(x, 0.88f, 3.38f), new Vector3(0.56f, 0.7f, 0.12f), "Red", yaw); Deco("ChairHead", at(x, 1.34f, 3.42f), new Vector3(0.3f, 0.18f, 0.1f), "Red", yaw);
                        foreach (int e in new[] { -1, 1 }) { Deco("ChairArm", at(x + e * 0.36f, 0.72f, 3.06f), new Vector3(0.08f, 0.06f, 0.52f), "Black", yaw); Deco("ChairArmPost", at(x + e * 0.36f, 0.6f, 2.9f), new Vector3(0.05f, 0.22f, 0.05f), "Metal", yaw); }
                        Deco("Step", at(x, 0.2f, 2.62f), new Vector3(0.4f, 0.04f, 0.24f), "Metal", yaw);
                        for (int i = 0; i < 9; i++) Deco("Pole", at(s * 1.6f, 1.12f + i * 0.14f, -0.32f), new Vector3(0.17f, 0.14f, 0.17f), i % 3 == 0 ? "Red" : i % 3 == 1 ? "White" : "Blue", yaw + i * 12f);
                        foreach (float y in new[] { 1.02f, 2.36f }) Deco("PoleCap", at(s * 1.6f, y, -0.32f), new Vector3(0.24f, 0.08f, 0.24f), "Metal", yaw);
                    }
                    string[] cut = { "HairMohawk", "HairAfro", "HairQuiff", "HairMullet", "HairDreads", "HairSpikes" };
                    for (int i = 0; i < 6; i++) { float x = (i < 3 ? -3.85f : 2.0f) + i % 3 * 0.92f, h = 0.3f + i * 5 % 3 * 0.22f; block(x, 0.62f, 0.3f, h); put(cut[i], x, top + h + 0.05f, 0.62f, 180f, 1.25f); }
                    break;
                case "odd":
                    string[] odd = { "Flamer", "BlackHole", "Harpoon", "PlungerGun", "Firework", "Chainsaw" };
                    for (int i = 0; i < 6; i++) { float x = (i < 3 ? -3.75f : 2.0f) + i % 3 * 0.86f, h = 0.2f + i * 5 % 3 * 0.22f; block(x, 0.6f, 0.34f, h); put(odd[i], x, top + h + 0.2f, 0.6f, 90f + i * 31 % 50 - 25, 1.3f); }
                    break;
                case "bundles":
                    string[,] sets = { { "Kabuto", "SamuraiArmour" }, { "HatPirate", "PirateCoat" }, { "SpaceHelmet", "SpaceSuit" }, { "HatFedora", "Suit" } };
                    for (int i = 0; i < 4; i++)
                    {
                        float x = (i < 2 ? -3.6f : 2.2f) + i % 2 * 1.3f;
                        var paint = i == 3 ? new Color(0.1f, 0.1f, 0.13f) : new Color(0.55f, 0.08f, 0.08f);
                        Prop("ProboscisMonkey", at(x, top + 0.62f, 0.62f), yaw + 180f + i * 37 % 50 - 25, false, null, "Fur", new Color(0.55f, 0.34f, 0.2f));
                        Prop(sets[i, 1], at(x, top + 0.62f, 0.62f), yaw + 180f + i * 37 % 50 - 25, false, null, "Paint", paint);
                        Prop(sets[i, 0], at(x, top + 0.732f, 0.62f), yaw + 180f + i * 37 % 50 - 25, false, null, "Paint", paint);
                    }
                    break;
                case "heavy":
                    string[] heavy = { "FryingPan", "BigFish", "WarHammer", "RubberChicken", "Sword", "Shuriken" };
                    for (int i = 0; i < 6; i++) { float x = (i < 3 ? -3.75f : 2.0f) + i % 3 * 0.86f, h = 0.2f + i * 5 % 3 * 0.22f; block(x, 0.6f, 0.34f, h); put(heavy[i], x, top + h + 0.15f, 0.6f, 180f + i * 31 % 50 - 25, 1.2f); }
                    break;
                case "masks":
                    string[] masks = { "MaskTiki", "MaskSkull", "MaskHockey", "MaskRobot", "MaskTiki", "MaskSkull" };
                    for (int i = 0; i < 6; i++)
                    {
                        float x = (i < 3 ? -3.85f : 2.0f) + i % 3 * 0.92f, h = 0.45f + i * 5 % 3 * 0.25f;
                        block(x, 0.66f, 0.26f, h); put(masks[i], x, top + h + 0.18f, 0.6f, 180f + i * 23 % 40 - 20, 1.3f);
                    }
                    break;
                case "jackets":
                    Color[] cloth = { new Color(0.08f, 0.08f, 0.09f), new Color(0.7f, 0.1f, 0.12f), new Color(0.12f, 0.25f, 0.62f), new Color(0.85f, 0.7f, 0.1f) };
                    for (int i = 0; i < 4; i++) Prop("Mannequin", at((i < 2 ? -3.6f : 2.2f) + i % 2 * 1.3f, top, 0.62f), yaw + 180f + i * 37 % 50 - 25, false, null, "Paint", cloth[i]);
                    Prop("ClothesRack", at(-1.9f, 0, 1.9f), yaw + 12f);
                    break;
                case "guns":
                    string[] guns = { "Rifle", "Shotgun", "Sniper", "Crossbow", "Smg", "Launcher" };
                    for (int i = 0; i < 6; i++)
                    {
                        float x = i < 3 ? -2.95f : 2.9f, y = 0.98f + i % 3 * 0.5f;
                        foreach (int e in new[] { -1, 1 }) Deco("Peg", at(x + e * 0.25f, y - 0.06f, 0.62f), new Vector3(0.03f, 0.03f, 0.2f), "Metal", yaw);
                        put(guns[i], x + 0.2f, y, 0.56f, i % 2 == 0 ? 90f : -90f, 1.5f);
                    }
                    foreach (float x in new[] { -2.95f, 2.9f }) { Deco("GunWall", at(x, 1.5f, 0.74f), new Vector3(2.7f, 1.9f, 0.05f), "White", yaw); Deco("GunWallEdge", at(x, 2.47f, 0.72f), new Vector3(2.7f, 0.04f, 0.06f), neon, yaw); }
                    break;
                case "abilityshop":
                    string[] glow = { "NeonGreen", "NeonBlue", "NeonPink", "NeonOrange", "NeonPurple", "NeonRed" };
                    for (int i = 0; i < 6; i++)
                    {
                        float x = (i < 3 ? -3.85f : 2.0f) + i % 3 * 0.92f, h = 0.3f + i * 5 % 3 * 0.35f;
                        block(x, 0.6f, 0.34f, h);
                        Make.Shape(PrimitiveType.Sphere, Geo, "Power", at(x, top + h + 0.24f, 0.6f), Vector3.one * 0.34f, glow[i]);
                        Round("PowerRing", at(x, top + h + 0.03f, 0.6f), 0.15f, 0.06f, "Metal", false);
                    }
                    break;
                case "monstershop":
                    // Small ones, in cages. They're only dolls. Probably.
                    string[] pets = { "BunBun", "Wilt", "Statue", "Brute" };
                    float[] big = { 0.42f, 0.4f, 0.42f, 0.36f };
                    for (int i = 0; i < 4; i++)
                    {
                        float x = (i < 2 ? -3.6f : 2.2f) + i % 2 * 1.35f;
                        put(pets[i], x, top + 0.04f, 0.58f, 180f + i * 37 % 40 - 20, big[i]);
                        for (int k = 0; k < 14; k++) { float a = k / 14f * 6.283f; Deco("Bar", at(x + Mathf.Cos(a) * 0.46f, top + 0.72f, 0.58f + Mathf.Sin(a) * 0.36f), new Vector3(0.022f, 1.44f, 0.022f), "OldGold", yaw); }
                        foreach (float y in new[] { 0.02f, 1.44f }) Deco("CageLid", at(x, top + y, 0.58f), new Vector3(1.0f, 0.04f, 0.8f), "OldGold", yaw);
                    }
                    break;
                case "finishers":
                    // Their best work.
                    put("Shark", -3.4f, top, 0.6f, 180f, 0.62f); put("Piano", -2.2f, top + 0.02f, 0.62f, 172f, 0.62f);
                    put("Chipper", 2.3f, top, 0.6f, 160f, 0.4f); block(3.6f, 0.62f, 0.34f, 0.5f); put("MaskSkull", 3.6f, top + 0.5f, 0.62f, 180f, 1.4f);
                    Prop("Brazier", at(-3.9f, 0, 1.7f), yaw);
                    break;
                case "pickaxes":
                    put("OreRock", -3.7f, top, 0.6f, 40f, 0.62f); put("OreRock", 3.7f, top, 0.6f, 160f, 0.55f);
                    for (int i = 0; i < 4; i++) { float x = i < 2 ? -2.9f + i * 0.9f : 2.0f + (i - 2) * 0.9f; block(x, 0.62f, 0.3f, 0.5f); put(i % 2 == 0 ? "HatMiner" : "OreBag", x, top + 0.5f, 0.62f, 160f, 1.2f); }
                    Prop("MineCart", at(-3.1f, 0, 2.3f), yaw + 70f);
                    break;
            }
        }

        /// <summary>Glass with a metal bar on top.</summary>
        static void Rail(Mason m, Vector3 a, Vector3 b)
        {
            Vector3 up = Vector3.up;
            m.Beam("Metal", a + up * 0.95f, b + up * 0.95f, 0.07f);
            m.Beam("Metal", a + up * 0.06f, b + up * 0.06f, 0.05f, false);
            int n = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / 2.4f));
            for (int i = 0; i <= n; i++) { Vector3 p = Vector3.Lerp(a, b, i / (float)n); m.Beam("Metal", p, p + up * 0.95f, 0.05f, false); }
            m.Quad("Glass", a + up * 0.1f, a + up * 0.9f, b + up * 0.9f, b + up * 0.1f);
            m.Quad("Glass", b + up * 0.1f, b + up * 0.9f, a + up * 0.9f, a + up * 0.1f);
        }

        /// <summary>The stairs up to the terrace, looking like an escalator that's having a day off.</summary>
        static void Steps(Mason m, int side)
        {
            float x0 = side < 0 ? -5.3f : 3.7f, x1 = x0 + 1.6f, z0 = 7.4f, z1 = MallZ1;
            m.Stairs("Gunmetal", x0, x1, new Vector3(0, 0, z0), z1 - z0, Up, 18);
            foreach (float x in new[] { x0 - 0.07f, x1 + 0.07f })
            {
                Vector3 a = new Vector3(x, 0.05f, z0 - 0.3f), b = new Vector3(x, Up + 0.05f, z1);
                m.Beam("Iron", a, b, 0.12f, true, 0.35f);
                m.Quad("Glass", a, a + Vector3.up * 0.85f, b + Vector3.up * 0.85f, b);
                m.Quad("Glass", b, b + Vector3.up * 0.85f, a + Vector3.up * 0.85f, a);
                m.Beam("Rubber", a + Vector3.up * 0.88f, b + Vector3.up * 0.88f, 0.09f);
                m.Beam("NeonBlue", a + Vector3.up * 0.2f, b + Vector3.up * 0.2f, 0.03f, false);
            }
        }

        /// <summary>Which shops upstairs have their shutters up.</summary>
        static bool IsOpen(int side, int place) => side > 0 || place >= 1;

        static readonly string[] Shut = { "COMING SOON", "NOSE & CO", "TAIL SPIN", "KNUCKLES", "GRIP TAPE", "PEEL" };

        /// <summary>Three shops with their shutters down, on the gallery.</summary>
        void Wing(Mason m, int s)
        {
            for (int i = 0; i < 3; i++)
            {
                if (IsOpen(s, i)) continue;
                float z = -9f + i * 9.3f, x = s * MallX;
                System.Func<float, float, float, Vector3> at = (along, y, o) => new Vector3(x - s * o, y, z + along);
                System.Action<string, float, float, float, float, float> slab = (mat, a0, a1, y0, y1, o) =>
                {
                    Vector3 p = at(a0, y0, 0), q = at(a1, y1, o);
                    m.Box(mat, Mathf.Min(p.x, q.x), y0, z + a0, Mathf.Max(p.x, q.x), y1, z + a1, false, Mason.Side.None);
                };
                slab("HullDark", -3.7f, 3.7f, Up, Up + 3.6f, 0.04f);
                for (int k = 0; k < 11; k++) slab(k % 2 == 0 ? "Metal" : "Iron", -3.4f, 3.4f, Up + 0.05f + k * 0.23f, Up + 0.27f + k * 0.23f, 0.09f - k % 2 * 0.015f);
                slab("Black", -3.5f, 3.5f, Up + 2.75f, Up + 3.45f, 0.14f);
                Sign(Shut[(i + (s > 0 ? 3 : 0)) % Shut.Length], Mall + at(0, Up + 3.08f, 0.16f), s < 0 ? 90f : -90f, 0.42f, new Color(0.75f, 0.76f, 0.8f));
            }
        }

        /// <summary>One shop. Side -1 = west, 1 = east, 0 = at the end. Its own front is towards -Z, seen from inside the unit.</summary>
        void Unit(string name, int side, int place, string wall, string neon, Color letters, string spot, int cells, float level = 0f)
        {
            float z = -9f + place * 9.3f, yaw = side < 0 ? -90f : side > 0 ? 90f : 0f;
            Vector3 front = side == 0 ? new Vector3(0, level, MallZ1) : new Vector3(side * MallX, level, z);
            var q = Quaternion.Euler(0, yaw, 0);
            var m = new Mason(Geo, "Unit " + name, Mall, 0f) { Grime = 0.5f, At = front, Turn = q };
            const float w = Wide * 0.5f, h = 3.8f, t = 0.15f;
            m.Box("ShopTile", -w, -0.2f, 0, w, 0.0f, Deep, true, Mason.Side.None);
            m.Box(wall, -w - t, 0, 0, -w, h, Deep); m.Box(wall, w, 0, 0, w + t, h, Deep);
            m.Box(wall, -w - t, 0, Deep, w + t, h, Deep + t);
            m.Box("Ceiling", -w - t, h, 0, w + t, h + 0.05f, Deep + t, true, Mason.Side.Top);
            // The front: a low wall with big windows on it, posts, and the name over the whole width.
            foreach (int s in new[] { -1, 1 })
            {
                float a = s < 0 ? -w : 1.35f, b = s < 0 ? -1.35f : w;
                m.Box("Black", a, 0, -0.12f, b, 0.32f, 0.12f);
                m.Box("Black", a, 2.72f, -0.08f, b, 2.8f, 0.08f, true, Mason.Side.None);
                foreach (float x in new[] { a, (a + b) * 0.5f, b }) m.Box("Black", x - 0.05f, 0.3f, -0.07f, x + 0.05f, 2.75f, 0.07f);
                m.Quad("Glass", new Vector3(a, 0.32f, 0), new Vector3(a, 2.72f, 0), new Vector3(b, 2.72f, 0), new Vector3(b, 0.32f, 0));
                m.Quad("Glass", new Vector3(b, 0.32f, 0.01f), new Vector3(b, 2.72f, 0.01f), new Vector3(a, 2.72f, 0.01f), new Vector3(a, 0.32f, 0.01f));
                m.Box(neon, s * w - 0.06f, 0, -0.2f, s * w + 0.06f, 2.8f, -0.12f, false, Mason.Side.None);
            }
            m.Box("Black", -w - t, 2.8f, -0.22f, w + t, 3.8f, 0.1f, true, Mason.Side.None);
            foreach (float y in new[] { 2.84f, 3.74f }) m.Box(neon, -w, y - 0.025f, -0.26f, w, y + 0.025f, -0.22f, false, Mason.Side.None);
            m.Box("Light", -3.2f, h - 0.05f, 2.6f, 3.2f, h - 0.01f, 2.8f, false, Mason.Side.Top);
            m.Box("Light", -3.2f, h - 0.05f, 4.9f, 3.2f, h - 0.01f, 5.1f, false, Mason.Side.Top);
            // A low stage in both windows with a line of light, a rug, neon along the ceiling and dark skirting.
            foreach (int s in new[] { -1, 1 })
            {
                float a = s < 0 ? -w + 0.02f : 1.45f, b = s < 0 ? -1.45f : w - 0.02f;
                m.Box("HullDark", a, 0, 0.14f, b, 0.42f, 1.0f); m.Box("White", a, 0.42f, 0.14f, b, 0.46f, 1.03f);
                m.Box(neon, a, 0.34f, 1.0f, b, 0.37f, 1.02f, false, Mason.Side.None);
                m.Box(neon, s < 0 ? -w : w - 0.05f, h - 0.16f, 0.2f, s < 0 ? -w + 0.05f : w, h - 0.1f, Deep, false, Mason.Side.None);
                m.Box("Light", a + 0.3f, 2.86f, 0.3f, b - 0.3f, 2.9f, 0.42f, false, Mason.Side.Top); m.Box("Black", a, 2.9f, 0.1f, b, 2.98f, 0.6f, false);
                m.Box("Black", s < 0 ? -w : w - 0.04f, 0, 1.03f, s < 0 ? -w + 0.04f : w, 0.16f, Deep, false, Mason.Side.None);
            }
            m.Box(neon, -w, h - 0.16f, Deep - 0.05f, w, h - 0.1f, Deep, false, Mason.Side.None);
            m.Box("Black", -w, 0, Deep - 0.04f, w, 0.16f, Deep, false, Mason.Side.None);
            m.Box("Black", -2.3f, 0, 2.2f, 1.9f, 0.012f, 5.9f, false); m.Box("Belly", -2.2f, 0, 2.3f, 1.8f, 0.018f, 5.8f, false); m.Box("Banner", -2.05f, 0, 2.45f, 1.65f, 0.022f, 5.65f, false);
            // The counter, just inside on the right.
            m.Box("HullDark", 2.3f, 0, 1.3f, 4.2f, 0.62f, 1.85f);
            m.Box(neon, 2.3f, 0.58f, 1.27f, 4.2f, 0.62f, 1.3f, false, Mason.Side.None);
            m.Box("Hull", 2.25f, 0.62f, 1.25f, 4.25f, 0.68f, 1.9f);
            m.Done();
            System.Func<float, float, float, Vector3> at = (x, y, d) => Mall + front + q * new Vector3(x, y, d);
            Stock(spot, yaw, at, neon);
            foreach (float x in new[] { -2.95f, 2.95f }) Lamp(at(x, 2.6f, 0.45f), new Color(1f, 0.96f, 0.88f), 3.4f, 1.3f);
            Sign(name, at(0, 3.27f, -0.24f), yaw + 180f, 0.62f, letters);
            Lamp(at(0, 3.3f, 3.6f), new Color(1f, 0.95f, 0.86f), 8.5f, 1.15f);
            BoardSpots[spot] = new Pose(at(0, 1.75f, Deep - 0.12f), q * Quaternion.Euler(0, 180f, 0));
            BoardSpots[spot + "2"] = new Pose(at(-w + 0.12f, 1.75f, 4.4f), q * Quaternion.Euler(0, 90f, 0));
            Keepers.Add(new KeyValuePair<string, Pose>(spot, new Pose(at(3.3f, 0, 2.5f), q * Quaternion.Euler(0, 200f, 0))));
            if (spot == "jackets" || spot == "hats") Mirror.Create(Dynamic, at(w - 0.06f, 1.5f, 4.7f), new Vector2(2.6f, 2.4f), yaw - 90f);
        }

        /// <summary>The snack bar on the terrace.</summary>
        void Counter()
        {
            Box("SnackBar", M(-5.8f, Up, 19.9f), M(-1.2f, Up + 0.8f, 20.5f), "Red");
            Deco("SnackTop", M(-3.5f, Up + 0.83f, 20.2f), new Vector3(4.8f, 0.06f, 0.8f), "Hull");
            Deco("SnackSign", M(-3.5f, Up + 2.7f, 21.25f), new Vector3(4.6f, 0.9f, 0.08f), "Yellow");
            Sign("THE SPLIT", M(-3.5f, Up + 2.7f, 21.2f), 180f, 0.6f, new Color(0.45f, 0.12f, 0.05f));
            for (int i = 0; i < 4; i++) Prop("BarStool", M(-5.2f + i * 1.15f, Up, 19.3f), i * 30f);
            for (int i = 0; i < 5; i++) Prop("Banana", M(-5.2f + i * 0.8f, Up + 0.88f, 20.2f), i * 65f, false);
        }
    }
}
