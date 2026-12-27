using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// The one tenement on Duke Street you can go into: through the close, up the stairs at the back, and on the second floor the door on the right is open.
    /// Along the hall: a wee toilet, the kitchen, a bedroom, and at the end the living room over the street. Everything measured from the building's Mason.
    /// </summary>
    public partial class GlasgowMap
    {
        /// <summary>The stairwell: from x = -Shaft to 1, behind z = ShaftZ. Inner = where the walls at the back start.</summary>
        const float Shaft = 3.4f, MidX = 2.2f, ShaftZ = 5.1f, Inner = 9.75f, Up2 = G + Floor;

        /// <summary>A wall with holes in it. Along x (it's t0 to t1 deep) or along z. Holes: from, to, bottom, top.</summary>
        static void Pierce(Mason m, string mat, bool alongX, float a0, float a1, float y0, float y1, float t0, float t1, params float[] holes)
        {
            var cuts = new List<float> { a0, a1 };
            for (int i = 0; i < holes.Length; i += 4) { cuts.Add(holes[i]); cuts.Add(holes[i + 1]); }
            cuts.Sort();
            for (int i = 1; i < cuts.Count; i++)
            {
                float p = cuts[i - 1], q = cuts[i], mid = (p + q) * 0.5f, y = y0;
                if (q - p < 0.005f || mid < a0 || mid > a1) continue;
                var here = new List<Vector2>();
                for (int h = 0; h < holes.Length; h += 4) if (mid > holes[h] && mid < holes[h + 1]) here.Add(new Vector2(holes[h + 2], holes[h + 3]));
                here.Sort((u, v) => u.x.CompareTo(v.x));
                here.Add(new Vector2(y1, y1));
                foreach (var h in here)
                {
                    if (h.x - y > 0.005f) { if (alongX) m.Box(mat, p, y, t0, q, h.x, t1, true, Mason.Side.None); else m.Box(mat, t0, y, p, t1, h.x, q, true, Mason.Side.None); }
                    y = h.y;
                }
            }
        }

        /// <summary>Instead of a block of stone: walls, floors and stairs.</summary>
        void Hollow(Mason m, string stone, float top)
        {
            float d3 = G + Floor * 3f, up3 = Up2 + Floor;
            Cornered(m, stone, -Shaft, -1, G, top, 0.3f);
            m.Box(stone, -Shaft, 0, 0, -1f, G, ShaftZ);
            m.Box(stone, -Shaft, G, 0.3f, 1f, top, ShaftZ);
            m.Box(stone, 1f, G, 0.3f, 7f, Up2 - 0.16f, Deep, true, Mason.Side.Bottom);
            m.Box(stone, 1f, up3, 0.3f, 7f, top, Deep, true, Mason.Side.None);
            m.Box(stone, -Shaft, d3 + 0.05f, ShaftZ, 1f, top, Deep, true, Mason.Side.None);
            // The back wall of the stairs: the back door, and a window with rippled glass on every landing (another house stands right behind it).
            m.Box("Wall", -Shaft, 0, Inner, 1f, d3 + 0.05f, Deep);
            m.At = V(0, 0, Inner); m.Turn = Quaternion.identity;
            m.Windows(-1f, 1f, G, Floor, 1, 3, 0f, new Mason.Win { Wide = 1f, High = 1.9f, Sill = 0.8f, Frame = "PaintWhite", Glass = "Limestone", Bars = true }, 3);
            m.Box("Door", -0.5f, 0.03f, -0.05f, 0.5f, 2.1f, 0f, false); m.Box("Metal", -0.4f, 0.95f, -0.1f, 0.4f, 1f, -0.05f, false);
            m.At = Vector3.zero;
            // Flat 2/2: outside walls. The windows are where the model of the front has them.
            const float K = 11.4f / 11.2f, Two = -4.4f + 7.2f * K, One = 7f - 1.2f * K;
            Pierce(m, "Wall", true, 1f, 7f, Up2 - 0.16f, up3, 0.3f, 0.42f, Two - 0.99f * K, Two - 0.13f * K, Up2 + 0.82f, Up2 + 2.78f, Two + 0.13f * K, Two + 0.99f * K, Up2 + 0.82f, Up2 + 2.78f, One - 0.525f * K, One + 0.525f * K, Up2 + 0.82f, Up2 + 2.78f);
            Pierce(m, "Wall", true, 1f, 7f, Up2 - 0.16f, up3, Inner, Deep, 2.45f, 3.18f, Up2 + 0.8f, Up2 + 2.7f, 4.86f, 5.86f, Up2 + 0.8f, Up2 + 2.7f);
            Pierce(m, stone, false, 0.42f, Inner, Up2 - 0.16f, up3, 6.85f, 7f, 4.9f, 6.2f, Up2 + 0.85f, Up2 + 2.4f);
            Pierce(m, "Wall", false, 0.42f, Inner, Up2 - 0.16f, up3, 6.75f, 6.85f, 4.9f, 6.2f, Up2 + 0.85f, Up2 + 2.4f);
            Stairwell(m, d3);
            Rooms22(m, up3);
        }

        void Stairwell(Mason m, float d3)
        {
            // Plaster on the walls, and green paint up to your chest on every floor, like in every close.
            m.Box("Wall", -Shaft, 0, ShaftZ, -Shaft + 0.06f, d3 + 0.05f, Inner);
            m.Box("Wall", -Shaft, 0, ShaftZ, -1f, d3 + 0.05f, ShaftZ + 0.05f);
            m.Box("Wall", -1f, G - 0.16f, ShaftZ, 1f, d3 + 0.05f, ShaftZ + 0.05f);
            Pierce(m, "Wall", false, ShaftZ, Inner, G - 0.16f, d3 + 0.05f, 0.95f, 1f, 7.04f, 8.26f, Up2, Up2 + 2.05f);
            m.Box("Sidewalk", -Shaft, -0.15f, ShaftZ, 1f, 0.03f, Deep);
            m.Quad("White", V(-Shaft, d3 + 0.04f, ShaftZ), V(1f, d3 + 0.04f, ShaftZ), V(1f, d3 + 0.04f, Inner), V(-Shaft, d3 + 0.04f, Inner), false);
            for (int f = 0; f <= 3; f++)
            {
                float y = f == 0 ? 0.03f : G + (f - 1) * Floor, high = (f == 0 ? G : G + f * Floor) - y, half = y + high * 0.5f;
                if (f > 0)
                {
                    m.Box("Sidewalk", -1f, y - 0.16f, ShaftZ, 1f, y, Inner, true, Mason.Side.None);
                    m.Box("Sidewalk", -Shaft, y - 0.16f, ShaftZ, -1f, y, 6.25f, true, Mason.Side.None);
                    Railing(m, "Iron", V(-1f, y, 8.6f), V(-1f, y, Inner), 0.85f, 0.2f, 0.03f);
                    m.Box("Dado", 0.93f, y, ShaftZ, 0.95f, y + 1.35f, f == 2 ? 7.04f : Inner, false); if (f == 2) m.Box("Dado", 0.93f, y, 8.26f, 0.95f, y + 1.35f, Inner, false);
                    m.Box("Black", 0.925f, y + 1.35f, ShaftZ, 0.95f, y + 1.4f, f == 2 ? 7.04f : Inner, false);
                    m.Box("Dado", -1f, y, ShaftZ + 0.05f, 1f, y + 1.35f, ShaftZ + 0.07f, false);
                }
                m.Box("Dado", -Shaft + 0.06f, y, ShaftZ, -Shaft + 0.08f, y + 1.35f, Inner, false);
                if (f == 3) { Railing(m, "Iron", V(-1f, y, 6.25f), V(-1f, y, 8.6f), 0.85f, 0.2f, 0.03f); Railing(m, "Iron", V(-MidX, y, 6.25f), V(-1f, y, 6.25f), 0.85f, 0.2f, 0.03f); break; }
                m.Stairs("Concrete", -MidX, -1f, V(0, y, 6.25f), 2.35f, high * 0.5f, 13);
                m.Box("Sidewalk", -Shaft, half - 0.16f, 8.6f, -1f, half, Inner, true, Mason.Side.None);
                m.At = V(-Shaft - MidX, 0, 14.85f); m.Turn = Quaternion.Euler(0, 180f, 0);
                m.Stairs("Concrete", -Shaft, -MidX, V(0, half, 6.25f), 2.35f, high * 0.5f, 13);
                m.At = Vector3.zero; m.Turn = Quaternion.identity;
                m.Beam("Wood", V(-1f, y + 0.85f, 6.25f), V(-1f, half + 0.85f, 8.6f), 0.06f);
                for (int i = 0; i <= 10; i++) m.Beam("Iron", V(-1f, y + high * 0.05f * i, 6.25f + i * 0.235f), V(-1f, y + 0.85f + high * 0.05f * i, 6.25f + i * 0.235f), 0.025f, false);
                // The neighbours keep their doors shut.
                if (f > 0) Neighbour(m, V(0, y, ShaftZ + 0.05f), 0f, f - 1);
            }
            foreach (float y in new[] { G, G + Floor * 2f }) Neighbour(m, V(0.95f, y, 7.65f), 270f, y < G + 0.1f ? 3 : 4);
        }

        static readonly Color[] DoorPaints = { new Color(0.42f, 0.05f, 0.07f), new Color(0.05f, 0.16f, 0.32f), new Color(0.06f, 0.24f, 0.13f), new Color(0.07f, 0.07f, 0.08f), new Color(0.36f, 0.2f, 0.1f), new Color(0.11f, 0.33f, 0.36f) };

        /// <summary>A neighbour's front door, shut. at = the middle of it on the floor, against the wall; looks = which way it looks (0 = to the yard).</summary>
        void Neighbour(Mason m, Vector3 at, float looks, int paint)
        {
            var q = Quaternion.Euler(0, looks, 0);
            Set("DoorFrame", On(m, at), m.Root.localEulerAngles.y + looks, null, null, false);
            var door = SwingDoor.Hang(Geo, "FlatDoor", On(m, at + q * V(0.45f, 0, 0.045f)), m.Root.localEulerAngles.y + looks - 90f, 0f, 1f, 1f, "Paint", DoorPaints[paint % DoorPaints.Length]);
            if (door != null) Deco("Mat", On(m, at + q * V(0, 0.008f, 0.42f)), V(0.72f, 0.016f, 0.42f), "Carpet", m.Root.localEulerAngles.y + looks);
        }

        /// <summary>The two leaves and the fan window at the street end of a close. They swing in by themselves.</summary>
        void CloseDoors(Mason m, int seed)
        {
            float turn = m.Root.localEulerAngles.y;
            const float z = 1.25f;
            var paint = DoorPaints[(seed & 0xffff) % DoorPaints.Length];
            Set("CloseTop", On(m, V(0, 0, z)), turn, "Paint", paint, false);
            foreach (int s in new[] { -1, 1 }) SwingDoor.Hang(Dynamic, "CloseLeaf", On(m, V(s * 0.95f, 0.012f, z)), turn - s * 90f, s * 86f, 0.975f, 1f, "Paint", paint);
        }

        // ---------------------------------------------------------------- 2/2

        /// <summary>The walls inside.</summary>
        void Rooms22(Mason m, float up3)
        {
            const float y = Up2, D = Up2 + 2.05f;
            float t = up3;
            m.Box("Laminate", 1f, y - 0.16f, 0.3f, 7f, y, Deep, true, Mason.Side.None);
            m.Quad("White", V(1f, t - 0.01f, 0.3f), V(7f, t - 0.01f, 0.3f), V(7f, t - 0.01f, Deep), V(1f, t - 0.01f, Deep), false);
            Pierce(m, "White", false, 0.42f, Inner, y, t, 1f, 1.08f, 7.04f, 8.26f, y, D);                   // to the stairs
            Pierce(m, "White", false, 3.9f, Inner, y, t, 2.3f, 2.4f, 3.94f, 4.96f, y, D, 7.44f, 8.46f, y, D);  // hall: bedroom and kitchen
            m.Box("White", 2.4f, y, 4.96f, 2.95f, t, 7f, true, Mason.Side.None);                             // the bedroom's door is at the end of a short strip
            Pierce(m, "White", true, 1.08f, 6.75f, y, t, 3.8f, 3.9f, 1.14f, 2.29f, y, D);                   // the living room
            Pierce(m, "White", true, 2.4f, 6.75f, y, t, 7f, 7.1f);
            Pierce(m, "White", true, 1.08f, 2.3f, y, t, 8.55f, 8.65f, 1.3f, 2.05f, y, D);                 // the wee toilet
            // Frames round the doors
            foreach (var d in new[] { V(2.35f, 4.0f, 1), V(2.35f, 4.88f, 1), V(2.35f, 7.44f, 1), V(2.35f, 8.46f, 1), V(1.04f, 7.04f, 1), V(1.04f, 8.26f, 1), V(1.14f, 3.85f, 0), V(2.29f, 3.85f, 0), V(1.3f, 8.6f, 0), V(2.05f, 8.6f, 0) })
            {
                float a = d.z > 0.5f ? 0.08f : 0.035f, b = d.z > 0.5f ? 0.035f : 0.08f;
                m.Box("PaintWhite", d.x - a, y, d.y - b, d.x + a, D + 0.04f, d.y + b, false);
            }
            // Skirting in the hall and the two big rooms
            m.Box("PaintWhite", 2.95f, y, 4.93f, 2.98f, y + 0.12f, 7f, false); m.Box("PaintWhite", 2.4f, y, 4.93f, 2.98f, y + 0.12f, 4.96f, false); m.Box("PaintWhite", 2.95f, y, 6.97f, 6.75f, y + 0.12f, 7f, false); m.Box("PaintWhite", 2.12f, y, 3.77f, 6.75f, y + 0.12f, 3.8f, false); m.Box("PaintWhite", 1.08f, y, 0.42f, 6.75f, y + 0.12f, 0.45f, false);
            // The bedroom's door fills the end of its strip: a wide flat frame from the slats to the corner.
            m.Box("PaintWhite", 2.4f, y, 3.945f, 2.425f, D + 0.09f, 4.0f, false); m.Box("PaintWhite", 2.4f, y, 4.88f, 2.425f, D + 0.09f, 4.958f, false); m.Box("PaintWhite", 2.4f, D, 4.0f, 2.425f, D + 0.09f, 4.88f, false);
            // The long wall of the bedroom: slats on a dark board.
            m.Box("Black", 2.41f, y, 3.9f, 6.74f, t - 0.02f, 3.915f, false);
            for (float x = 2.43f; x < 6.7f; x += 0.066f) m.Box("Slat", x, y + 0.02f, 3.915f, x + 0.042f, t - 0.04f, 3.945f, false, Mason.Side.Back | Mason.Side.Bottom | Mason.Side.Top);
            // The other windows from inside: the ones on the street are models with only an outside.
            const float K = 11.4f / 11.2f, Two = -4.4f + 7.2f * K, One = 7f - 1.2f * K;
            foreach (var w in new[] { V(Two - 0.99f * K, Two - 0.13f * K, 0.4f), V(Two + 0.13f * K, Two + 0.99f * K, 0.4f), V(One - 0.525f * K, One + 0.525f * K, 0.4f), V(2.45f, 3.18f, 9.77f), V(4.86f, 5.86f, 9.77f) })
            {
                float a = w.x, b = w.y, z0 = w.z - 0.03f, z1 = w.z + 0.03f, low = y + (w.z < 1f ? 0.82f : 0.8f), hi = y + (w.z < 1f ? 2.78f : 2.7f), mid = (low + hi) * 0.5f;
                foreach (float x in new[] { a, b - 0.06f }) m.Box("PaintWhite", x, low, z0, x + 0.06f, hi, z1, false, Mason.Side.None);
                foreach (float h in new[] { low, mid - 0.03f, hi - 0.06f }) m.Box("PaintWhite", a, h, z0, b, h + 0.06f, z1, false, Mason.Side.None);
                float sill = w.z < 1f ? 0.42f : 9.6f;
                m.Box("PaintWhite", a - 0.08f, low - 0.06f, sill, b + 0.08f, low, sill + 0.15f, true, Mason.Side.None);
            }
            // The bedroom's, in the side of the building.
            foreach (float z in new[] { 4.9f, 5.52f, 6.14f }) m.Box("PaintWhite", 6.88f, y + 0.85f, z, 6.94f, y + 2.4f, z + 0.06f, false, Mason.Side.None);
            foreach (float h in new[] { 0.85f, 1.6f, 2.34f }) m.Box("PaintWhite", 6.88f, y + h, 4.9f, 6.94f, y + h + 0.06f, 6.2f, false, Mason.Side.None);
            m.Quad("Glass", V(6.91f, y + 0.85f, 4.9f), V(6.91f, y + 2.4f, 4.9f), V(6.91f, y + 2.4f, 6.2f), V(6.91f, y + 0.85f, 6.2f), true);
            m.Quad("Glass", V(6.915f, y + 0.85f, 6.2f), V(6.915f, y + 2.4f, 6.2f), V(6.915f, y + 2.4f, 4.9f), V(6.915f, y + 0.85f, 4.9f), true);
        }

        /// <summary>What's in it.</summary>
        void Flat22(Mason m)
        {
            const float y = Up2;
            float turn = m.Root.localEulerAngles.y;
            const float toStreet = 180f, toYard = 0f, toEnd = 90f, toHall = 270f; // which way something looks
            System.Func<string, float, float, float, float, GameObject> put = (model, x, h, z, yaw) => Set(model, On(m, V(x, y + h, z)), turn + yaw);
            System.Func<string, float, float, float, float, string, Color, GameObject> dye = (model, x, h, z, yaw, mat, c) => Set(model, On(m, V(x, y + h, z)), turn + yaw, mat, c);
            Color black = new Color(0.075f, 0.075f, 0.085f), white = new Color(0.94f, 0.94f, 0.93f);
            foreach (var w in new[] { V(1f, 0, 9.85f), V(6f, 0, 9.85f), V(4f, 0, 0.36f) }) // panes hold you in
            { Vector3 a = On(m, V(w.x == 4f ? 1.1f : w.x == 1f ? -0.6f : 2.4f, w.x == 1f ? G : y + 0.7f, w.z - 0.03f)), b = On(m, V(w.x == 4f ? 6.8f : w.x == 1f ? 0.6f : 6f, y + (w.x == 1f ? 6.2f : 2.9f), w.z + 0.03f)); Barrier(Vector3.Min(a, b), Vector3.Max(a, b)); }
            System.Action<float, float, float> light = (x, z, r) =>
            {
                Make.Shape(PrimitiveType.Cylinder, Geo, "CeilingLight", On(m, V(x, y + Floor - 0.05f, z)), V(0.36f, 0.035f, 0.36f), "Light").layer = Layers.Small;
                Lamp(On(m, V(x, y + Floor - 0.5f, z)), new Color(1f, 0.94f, 0.84f), r, 1.15f);
            };
            light(1.7f, 6f, 5f); light(4.5f, 5.5f, 6f); light(4.5f, 8.4f, 6f); light(3.9f, 2.1f, 7f); light(1.7f, 9.2f, 3f);
            Lamp(On(m, V(0, G + 2.6f, 7.2f)), new Color(1f, 0.92f, 0.75f), 6f, 1f); Lamp(On(m, V(0, y + 2.6f, 7.2f)), new Color(1f, 0.92f, 0.75f), 6f, 1f); Lamp(On(m, V(0, y + Floor + 2.6f, 7.2f)), new Color(1f, 0.92f, 0.75f), 6f, 1f);
            for (int f = 0; f < 3; f++) LightPanel(On(m, V(0, G + f * Floor + 3.1f, 7.2f)), V(0.3f, 0.05f, 0.6f), Color.white);
            // The doors. They open by themselves when somebody comes: the front door, the kitchen, the living room and the toilet (the bedroom's is further down).
            System.Action<string, float, float, float, float, float, string> hang = (model, x, z, to, open, wide, dye2) => SwingDoor.Hang(Dynamic, model, On(m, V(x, y + 0.004f, z)), turn + to, open, wide, 1f, dye2, dye2 != null ? DoorPaints[1] : (Color?)null);
            hang("FlatDoor", 1.04f, 8.222f, 180f, -80f, 1.272f, "Paint");
            hang("InnerDoor", 2.35f, 8.422f, 180f, -80f, 0.975f, null);
            hang("InnerDoor", 1.178f, 3.85f, 90f, 82f, 1.108f, null);
            hang("NarrowDoor", 1.338f, 8.6f, 90f, -84f, 0.938f, null);
            Sign("2/2", On(m, V(0.93f, y + 2.25f, 7.65f)), turn + toHall, 0.12f, new Color(0.15f, 0.15f, 0.17f));

            // ---- the hall and the toilet
            put("Radiator", 2.3f, 0, 6.6f, toHall).transform.localScale = V(0.7f, 1f, 1f);
            put("ShoeBox", 1.3f, 0, 5.2f, toEnd);
            Deco("Rug", On(m, V(1.7f, y + 0.008f, 7.65f)), V(0.6f, 0.014f, 0.85f), "Carpet", turn);
            Picture(On(m, V(1.09f, y + 1.55f, 5.6f)), turn + toEnd, 21, 0.8f);
            put("Toilet", 1.7f, 0, 9.36f, toStreet);
            Deco("PaperRoll", On(m, V(1.13f, y + 0.75f, 9.2f)), V(0.1f, 0.1f, 0.1f), "White", turn);

            // ---- the kitchen
            put("KitchenUnits", 6.75f, 0, 8.43f, toHall);
            put("Fridge", 5.55f, 0, 7.1f, toYard);
            put("KitchenTable", 3.75f, 0, 8.75f, 90f);
            put("KitchenChair", 3.2f, 0, 8.9f, -90f); put("KitchenChair", 3.8f, 0, 7.85f, 185f); put("KitchenChair", 4.35f, 0, 8.7f, 95f);
            put("Washer", 4.75f, 0, 7.1f, toYard);

            // ---- the bedroom
            foreach (float z in new[] { 4.98f, 6.08f }) dye("Curtain", 6.72f, 2.66f, z, toHall, "Drape", black).transform.localScale = V(1f, 1.13f, 1f);
            put("Closet", 6.54f, 0, 6.45f, toHall); put("ShoeBox", 6.3f, 1.89f, 6.2f, toHall + 6f);
            dye("GamerDesk", 5.86f, 0, 3.95f, toYard, "Desk", new Color(0.47f, 0.28f, 0.17f));
            put("CurvedMonitor", 5.8f, 0.74f, 4.2f, toYard); put("GlowKeyboard", 5.85f, 0.745f, 4.44f, toYard);
            put("Tumbler", 6.4f, 0.74f, 4.3f, 0f); put("SmallPlant", 6.48f, 0.74f, 4.1f, 0f); put("TableLamp", 5.25f, 0.74f, 4.12f, 0f);
            put("OfficeChair", 5.75f, 0, 5.08f, toStreet + 16f);
            // The computer lies along the wall under the desk, its glass to the room. It shines on the floor, on the slats and on the desk's leg.
            put("PcTower", 6.03f, 0.01f, 4.02f, toYard + 4f);
            System.Func<float, float, float, Vector3> flat = (x, h, z) => m.Root.rotation * V(x, h, z);
            RgbGlow.On(Dynamic, new[] { On(m, V(5.98f, y + 0.012f, 4.62f)), On(m, V(5.56f, y + 0.013f, 4.2f)), On(m, V(5.62f, y + 0.3f, 3.952f)) }, new[] { Vector3.up, Vector3.up, flat(0, 0, 1f) }, new[] { 0.62f, 0.4f, 0.42f });
            BoxAt("PowerStrip", On(m, V(5.32f, y + 0.025f, 4.06f)), V(0.3f, 0.04f, 0.06f), turn + 5f, "PaintWhite", false);
            foreach (var c in new[] { V(5.62f, 0.006f, 4.1f), V(5.5f, 0.006f, 4.17f), V(5.68f, 0.006f, 4.05f) }) BoxAt("Cable", On(m, V(c.x, y + c.y, c.z)), V(0.42f, 0.01f, 0.01f), turn + (c.z - 4.1f) * 260f, "Black", false, false);
            put("VrHeadset", 4.74f, 0, 4.08f, toYard + 25f);
            put("MountainBike", 4.13f, 0, 4.36f, toEnd);
            BoxAt("Telly", On(m, V(3.9f, y + 1.62f, 3.97f)), V(1.1f, 0.63f, 0.04f), turn, "Black"); Deco("Telly", On(m, V(3.9f, y + 1.62f, 3.993f)), V(1.06f, 0.59f, 0.006f), "TvScreen", turn);
            // The door, with a coat and a scarf on it.
            var door = Make.Model("RoomDoor", Dynamic);
            if (door != null) { Unseen(door); door.transform.localPosition = On(m, V(2.4f, y, 4.005f)); door.transform.localRotation = Quaternion.Euler(0, turn + toEnd, 0); Layers.SetRecursive(door, Layers.Small); SwingDoor.Add(door, 74f); }
            // The double bed in the corner, then everything that piles up between it and the wardrobe.
            dye("BedBlack", 2.97f, 0, 6.27f, toEnd, "Bedding", black);
            put("BoxPile", 5.44f, 0, 6.985f, toStreet);
            put("SprayTray", 5.83f, 0, 6.42f, toEnd); put("GymMat", 5.84f, 0, 6.08f, toHall); put("PixelCarton", 6.02f, 0, 5.74f, toHall + 8f);
            put("StandBase", 5.58f, 0, 6.24f, 0f); put("SweetTub", 5.63f, 0, 5.93f, toHall + 20f);
            BoxAt("Socket", On(m, V(5.93f, y + 0.36f, 6.992f)), V(0.147f, 0.087f, 0.012f), turn, "PaintWhite", false, false);
            // Black and white, over the bed: swirls, and a dog made of balloons.
            for (int i = 0; i < 3; i++)
            {
                float x = 3.45f + i * 0.62f;
                dye("WallPicture", x, 1.72f, 6.985f, toStreet, "Canvas", white);
                System.Action<float, float, float, float, float> blob = (px, py, w, h, roll) =>
                {
                    var b = Make.Shape(PrimitiveType.Sphere, Geo, "Ink", On(m, V(x + px, y + 1.72f + py, 6.965f)), V(w, h, 0.004f), "Black");
                    b.transform.localRotation = Quaternion.Euler(0, turn, roll);
                    b.layer = Layers.Small;
                };
                if (i == 1)
                {
                    blob(-0.02f, -0.02f, 0.15f, 0.07f, 0f); blob(-0.08f, -0.11f, 0.05f, 0.12f, 0f); blob(0.05f, -0.11f, 0.05f, 0.12f, 0f); blob(0.075f, 0.06f, 0.05f, 0.12f, -12f);
                    blob(0.12f, 0.12f, 0.1f, 0.055f, -8f); blob(0.065f, 0.165f, 0.04f, 0.09f, 14f); blob(-0.12f, 0.05f, 0.035f, 0.11f, 20f);
                }
                else for (int k = 0; k < 9; k++) { float a = k * (i == 0 ? 0.62f : 0.9f); blob(Mathf.Sin(a) * (0.03f + k * 0.012f), Mathf.Cos(a) * (0.04f + k * 0.021f), 0.07f + k * 0.008f, 0.034f, -a * 57.3f + 20f); }
            }

            // ---- the living room, over the street
            put("TvStand", 4.6f, 0, 3.78f, toStreet);
            dye("HomeSofa", 4.6f, 0, 0.5f, toYard, "Couch", new Color(0.33f, 0.36f, 0.4f));
            put("CoffeeTable", 4.6f, 0, 2.0f, 0f);
            dye("Armchair", 6.6f, 0, 1.75f, toHall, "Couch", new Color(0.62f, 0.44f, 0.2f));
            put("Bookcase", 1.32f, 0, 1.9f, toEnd);
            put("FloorLamp", 6.4f, 0, 0.75f, 0f); put("HousePlant", 6.4f, 0, 3.4f, 30f);
            Deco("Rug", On(m, V(4.6f, y + 0.008f, 2.05f)), V(2.5f, 0.014f, 1.5f), "Carpet", turn).GetComponent<Renderer>().sharedMaterial = Palette.Tinted("Carpet", new Color(0.55f, 0.24f, 0.2f));
            Picture(On(m, V(3.1f, y + 1.6f, 3.785f)), turn + toStreet, 8);
            foreach (float x in new[] { 1.55f, 4.32f }) dye("Curtain", x, 2.95f, 0.43f, toYard, "Drape", new Color(0.42f, 0.44f, 0.47f)).transform.localScale = V(0.6f, 1.22f, 1f);
            HillSpots.Add(On(m, V(3.05f, y + 0.1f, 2.75f))); // not right behind the door: with the bookcase there that spot was cut off
        }
    }
}
