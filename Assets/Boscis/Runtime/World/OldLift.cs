using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// The lift in the mine: an old cage of boards that somebody nailed together a very long time ago. As big inside as every other lift
    /// (Lift.Half, Lift.High); what you can touch is smooth, the splinters are only for looking at.
    /// </summary>
    public static class OldLift
    {
        const float H = 1.6f, High = 2.7f, T = 0.12f, Attic = 0.95f;
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static float R(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);

        /// <summary>One board, a bit crooked: from (a, y0) to (a, y1) on a wall that lies at depth z. Broken: it ends in splinters.</summary>
        static void Board(Mason m, System.Random r, float a, float w, float y0, float y1, float z, float deep, bool broken, string mat = "Plank")
        {
            float lean = R(r, -0.025f, 0.025f);
            m.Tone = R(r, 0.42f, 0.85f);
            float x0 = a, x1 = a + w;
            m.Hexa(mat, V(x0, y0, z), V(x1, y0, z), V(x1, y0, z + deep), V(x0, y0, z + deep), V(x0 + lean, y1, z), V(x1 + lean, y1 - (broken ? 0.16f : 0f), z), V(x1 + lean, y1 - (broken ? 0.16f : 0f), z + deep), V(x0 + lean, y1, z + deep), false);
            if (!broken) return;
            for (int i = 0; i < 3; i++)
            {
                float p = Mathf.Lerp(x0, x1, i / 3f) + lean, q = Mathf.Lerp(x0, x1, (i + 1f) / 3f) + lean, b = y1 - 0.055f * i, top = b + R(r, 0.08f, 0.26f), c = Mathf.Lerp(p, q, R(r, 0.2f, 0.8f));
                m.Tri(mat, V(p, b, z), V(c, top, z + deep * 0.5f), V(q, b - 0.05f, z), false);
                m.Tri(mat, V(q, b - 0.05f, z + deep), V(c, top, z + deep * 0.5f), V(p, b, z + deep), false);
            }
        }

        /// <summary>A row of boards; every now and then one is missing, short or snapped.</summary>
        static void Row(Mason m, System.Random r, float from, float to, float y0, float y1, float z, float deep, float bad)
        {
            float x = from;
            while (x < to - 0.05f)
            {
                float w = Mathf.Min(R(r, 0.2f, 0.32f), to - x);
                double luck = r.NextDouble();
                if (luck > bad * 0.3f)
                {
                    bool snap = luck < bad;
                    float top = snap ? Mathf.Lerp(y0, y1, R(r, 0.45f, 0.9f)) : y1 + R(r, -0.03f, 0.02f);
                    Board(m, r, x, w - R(r, 0.012f, 0.045f), y0 + R(r, 0f, 0.03f), top, z + R(r, -0.012f, 0.012f), deep, snap);
                    if (snap && r.NextDouble() < 0.6) Board(m, r, x + 0.01f, w - 0.05f, top + R(r, 0.3f, 0.5f), y1, z, deep, false); // the other half still hangs there
                }
                x += w;
            }
        }

        static void Chain(Mason m, Vector3 a, Vector3 b, float size = 0.055f)
        {
            float len = (b - a).magnitude;
            int n = Mathf.Max(2, Mathf.RoundToInt(len / (size * 1.55f)));
            Vector3 d = (b - a) / len, x = Vector3.Cross(d, Mathf.Abs(d.y) > 0.8f ? Vector3.right : Vector3.up).normalized, y = Vector3.Cross(d, x);
            for (int i = 0; i < n; i++)
            {
                Vector3 c = Vector3.Lerp(a, b, (i + 0.5f) / n), s = i % 2 == 0 ? x : y;
                m.Tone = 0.7f + 0.3f * (i % 3) * 0.5f;
                foreach (int k in new[] { -1, 1 }) m.Beam("RustMetal", c + s * (k * size * 0.42f) - d * size, c + s * (k * size * 0.42f) + d * size, size * 0.26f, false);
            }
        }

        /// <summary>The cage. The door is at -Z.</summary>
        public static void Shell(Transform geo, Vector3 at, Quaternion turn, int seed)
        {
            var r = new System.Random(seed * 71 + 5);
            var m = new Mason(geo, "OldLift", at, 0f) { Grime = 0f, Turn = turn };
            const float Top = High + Attic;
            // Dark behind the gaps, and smooth to lean on.
            m.Box("Darkness", -H - T, 0, -H - T, -H - 0.05f, Top, H + T, true, Mason.Side.None);
            m.Box("Darkness", H + 0.05f, 0, -H - T, H + T, Top, H + T, true, Mason.Side.None);
            m.Box("Darkness", -H, 0, H + 0.05f, H, Top, H + T, true, Mason.Side.None);
            m.Box("Darkness", -H - T, Top - 0.05f, -H - T, H + T, Top, H + T, true, Mason.Side.None);
            m.Box("Darkness", -H - T, 2.42f, -H - T, H + T, Top, -H - 0.06f, true, Mason.Side.None);
            m.Box("Darkness", -H - T, -0.12f, -H - T, H + T, -0.012f, H + T, true, Mason.Side.None);
            // The floor: boards from left to right, worn, some of them patched with a sheet of rust.
            float z = -H - T + 0.01f;
            while (z < H - 0.03f)
            {
                float w = Mathf.Min(R(r, 0.2f, 0.3f), H - z), sag = R(r, -0.008f, 0.006f), end = R(r, 0f, 0.1f);
                m.Tone = R(r, 0.38f, 0.75f);
                m.Box("Plank", -H + (r.Next(5) == 0 ? end : 0f), -0.04f, z, H - (r.Next(4) == 0 ? end * 2f : 0f), 0.016f + sag, z + w - R(r, 0.014f, 0.04f), false, Mason.Side.Bottom);
                z += w;
            }
            m.Tone = 0.8f;
            var was = m.Turn;
            m.Turn = was * Quaternion.Euler(0, 9f, 0);
            m.Box("RustPaint", 0.35f, 0.012f, 0.25f, 1.05f, 0.03f, 0.95f, false);
            m.Turn = was;
            // Three walls of boards, inside and outside.
            for (int side = 0; side < 3; side++)
            {
                m.Turn = was * Quaternion.Euler(0, side * 90f - 90f, 0); // left, back, right
                Row(m, r, -H, H, 0.02f, High, H - 0.02f, 0.05f, 0.3f);
                Row(m, r, -H - T, H + T, 0f, Top - 0.05f, H + T, 0.045f, 0.16f);
                // Rails across, nailed on at an angle, and a brace.
                foreach (float y in new[] { 0.62f, 1.72f })
                {
                    float tilt = R(r, -0.07f, 0.07f);
                    m.Tone = R(r, 0.45f, 0.7f);
                    m.Beam("Bark", V(-H + 0.05f, y - tilt, H - 0.055f), V(H - 0.05f, y + tilt, H - 0.055f), 0.055f, false, 0.13f);
                    for (int k = 0; k < 6; k++) m.Round("RustMetal", V(Mathf.Lerp(-H + 0.2f, H - 0.2f, k / 5f), y - tilt + tilt * 2f * k / 5f - 0.015f, H - 0.092f), 0.018f, 0.018f, 0.03f, 5, false);
                }
                m.Tone = 0.55f;
                if (side == 1) m.Beam("Bark", V(-H + 0.12f, 0.66f, H - 0.09f), V(H - 0.12f, 1.66f, H - 0.09f), 0.05f, false, 0.11f);
            }
            m.Turn = was;
            // Four posts that aren't quite straight, with straps of rust.
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 })
            {
                float px = a * (H - 0.06f), pz = b * (H - 0.06f), lx = R(r, -0.03f, 0.03f), lz = R(r, -0.03f, 0.02f) * b;
                m.Tone = R(r, 0.5f, 0.75f);
                m.Beam("Bark", V(px, 0, pz), V(px + lx, High + 0.05f, pz + lz), 0.15f, false);
                foreach (float y in new[] { 0.16f, 1.2f, 2.45f }) m.Box("RustMetal", px + lx * y / High - 0.088f, y, pz + lz * y / High - 0.088f, px + lx * y / High + 0.088f, y + 0.075f, pz + lz * y / High + 0.088f, false);
            }
            // The roof has holes: you see the wheel and the chain it hangs on.
            m.Tone = 0.6f;
            foreach (float q in new[] { -1.05f, 0f, 1.05f }) m.Beam("Bark", V(-H, High + 0.05f, q + R(r, -0.05f, 0.05f)), V(H, High + 0.05f + R(r, -0.05f, 0.03f), q), 0.13f, false);
            float x0 = -H;
            while (x0 < H - 0.04f)
            {
                float w = Mathf.Min(R(r, 0.22f, 0.32f), H - x0);
                bool gone = Mathf.Abs(x0 + w * 0.5f - 0.25f) < 0.3f, half = r.Next(5) == 0;
                m.Tone = R(r, 0.4f, 0.75f);
                if (!gone) m.Box("Plank", x0, High + 0.11f, half ? -0.4f : -H, x0 + w - R(r, 0.015f, 0.05f), High + 0.15f, H, false, Mason.Side.None);
                else { m.Box("Plank", x0, High + 0.11f, -H, x0 + w - 0.03f, High + 0.15f, -0.75f + R(r, -0.2f, 0.1f), false, Mason.Side.None); m.Box("Plank", x0, High + 0.11f, 0.8f + R(r, -0.1f, 0.2f), x0 + w - 0.03f, High + 0.15f, H, false, Mason.Side.None); }
                x0 += w;
            }
            m.Tone = 1f;
            m.Turn = was * Quaternion.Euler(0, 0, 90f);
            m.Round("RustMetal", V(High + 0.62f, -0.31f, 0), 0.3f, 0.3f, 0.1f, 14, false);
            m.Turn = was;
            foreach (int s in new[] { -1, 1 }) Chain(m, V(0.26f, High + 0.12f, s * 0.3f), V(0.26f, High + 0.66f, s * 0.3f), 0.07f);
            Chain(m, V(-H + 0.14f, High - 0.02f, H - 0.2f), V(-H + 0.17f, 1.35f, H - 0.17f));       // one that snapped
            Chain(m, V(H - 0.2f, High - 0.04f, -H + 0.3f), V(H - 0.2f, High - 0.36f, 0.1f)); Chain(m, V(H - 0.2f, High - 0.36f, 0.1f), V(H - 0.2f, High - 0.05f, H - 0.3f));
            // The front: two boards left and right of the door, a beam over it that has come down on one side.
            foreach (int s in new[] { -1, 1 })
            {
                m.Box("Bark", s < 0 ? -H - T : 1.02f, 0, -H - T, s < 0 ? -1.02f : H + T, 2.45f, -H - 0.04f, true, Mason.Side.None);
                Row(m, r, s < 0 ? -H - T : 1.0f, s < 0 ? -1.0f : H + T, 0f, 2.55f, -H - T - 0.05f, 0.05f, 0.35f);
                m.Tone = 0.55f;
                m.Beam("Bark", V(s * 1.07f, 0, -H - T - 0.08f), V(s * (1.07f + 0.05f), 2.6f, -H - T - 0.08f), 0.16f, false);
            }
            Row(m, r, -H - T, H + T, 2.42f, Top - 0.05f, -H - T - 0.045f, 0.045f, 0.12f);
            m.Tone = 0.6f;
            m.Beam("Bark", V(-H - 0.25f, 2.52f, -H - T - 0.12f), V(H + 0.25f, 2.36f, -H - T - 0.12f), 0.19f, false);
            m.Tone = 1f;
            m.Done();
        }

        /// <summary>Half a gate: slats with a brace across. You can see through it while it goes down.</summary>
        public static Transform Gate(Transform on, int side)
        {
            var go = new GameObject("Door") { layer = Layers.World };
            go.transform.SetParent(on, false);
            var c = go.AddComponent<BoxCollider>();
            c.size = V(1.0f, 2.25f, 0.06f);
            var r = new System.Random(side * 13 + 3);
            var m = new Mason(go.transform, "Gate", Vector3.zero, 0f) { Grime = 0f };
            for (int i = 0; i < 6; i++) if (side != 1 || i != 3) Board(m, r, -0.49f + i * 0.166f, 0.115f, -1.12f, 1.1f - 0.1f * (float)r.NextDouble(), -0.02f, 0.035f, i == 1);
            m.Tone = 0.5f;
            foreach (float y in new[] { -0.85f, 0.75f }) m.Beam("Bark", V(-0.49f, y, -0.04f), V(0.49f, y + 0.03f * (side * 2 - 1), -0.04f), 0.05f, false, 0.12f);
            m.Beam("Bark", V(side == 0 ? -0.46f : 0.46f, -0.8f, -0.05f), V(side == 0 ? 0.46f : -0.46f, 0.7f, -0.05f), 0.04f, false, 0.1f);
            m.Tone = 1f;
            m.Box("RustMetal", side == 0 ? 0.38f : -0.48f, -0.1f, -0.075f, side == 0 ? 0.48f : -0.38f, 0.12f, -0.02f, false);
            m.Done(false);
            GameMap.NoNav(go);
            return go.transform;
        }
    }

    /// <summary>The oil lamp in the old lift: swings when the thing moves, and goes out for a moment when it jerks.</summary>
    public class SwingLamp : MonoBehaviour
    {
        Light _light;
        Vector2 _at, _v;
        float _out, _seed;
        public static SwingLamp Hang(Transform on, Vector3 at)
        {
            var go = new GameObject("SwingLamp");
            go.transform.SetParent(on, false);
            go.transform.localPosition = at;
            var s = go.AddComponent<SwingLamp>();
            var cord = Make.Box(go.transform, "Cord", new Vector3(0, -0.12f, 0), new Vector3(0.012f, 0.24f, 0.012f), "Rope", 0f, false);
            var body = new GameObject("Body").transform;
            body.SetParent(go.transform, false);
            body.localPosition = new Vector3(0, -0.24f, 0);
            Make.Model("MineLamp", body);
            var l = new GameObject("Light");
            l.transform.SetParent(go.transform, false);
            l.transform.localPosition = new Vector3(0, -0.42f, 0);
            s._light = l.AddComponent<Light>();
            s._light.type = LightType.Point;
            s._light.color = new Color(1f, 0.66f, 0.32f);
            s._light.range = 5.5f;
            s._light.shadows = LightShadows.None;
            s._seed = at.x + at.z + on.position.z;
            return s;
        }

        /// <summary>Something shook it.</summary>
        public void Jolt(float hard) { _v += Random.insideUnitCircle.normalized * (hard * 90f); if (hard > 0.6f) _out = Random.Range(0.15f, 0.5f); }

        void Update()
        {
            float dt = Mathf.Min(0.05f, Time.deltaTime);
            _v += (-_at * 22f - _v * 0.7f + new Vector2(Mathf.PerlinNoise(Time.time * 0.4f, _seed) - 0.5f, Mathf.PerlinNoise(_seed, Time.time * 0.4f) - 0.5f) * 26f) * dt;
            _at = Vector2.ClampMagnitude(_at + _v * dt, 32f);
            transform.localRotation = Quaternion.Euler(_at.x, 0, _at.y);
            _out -= dt;
            _light.intensity = _out > 0f ? 0.05f : 1.25f + 0.35f * (Mathf.PerlinNoise(Time.time * 7f, _seed) - 0.5f);
        }
    }
}
