using System.Collections;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// How you die in the war: five seconds, three shots. You fall, the ground goes red, your eyes close, and one tear rolls down and lands.
    /// </summary>
    public partial class Film
    {
        public const float FallSeconds = 5.3f;
        /// <summary>The way of the tear over the monkey's cheek, on the skin of the model (tools: rays at ProboscisMonkey.fbx).</summary>
        static readonly Vector3[] Cheek =
        {
            new Vector3(-0.0591f, 0.012f, 0.1023f), new Vector3(-0.0634f, 0.0086f, 0.0849f), new Vector3(-0.0681f, 0.0055f, 0.0718f), new Vector3(-0.0731f, 0.0029f, 0.0608f), new Vector3(-0.0823f, 0.0011f, 0.0535f),
            new Vector3(-0.093f, 0.0001f, 0.0459f), new Vector3(-0.1028f, 0.0001f, 0.0364f), new Vector3(-0.1077f, 0.0011f, 0.0244f),
        };
        GameObject _veil;

        /// <summary>You fell on this map.</summary>
        public static void Fall(string map)
        {
            if (G == null || G.Player == null || G.Player.Avatar == null) return;
            var film = Roll("Fall", FallSeconds);
            film.StartCoroutine(film.Falling(map));
        }

        static Vector3 OnCheek(float k)
        {
            float f = Mathf.Clamp01(k) * (Cheek.Length - 1);
            int i = Mathf.Min(Cheek.Length - 2, (int)f);
            return Vector3.Lerp(Cheek[i], Cheek[i + 1], f - i);
        }

        IEnumerator Falling(string map)
        {
            bool snow = map != "war_trench" && map != "war_ancient", mud = map == "war_trench";
            Color air = snow ? new Color(0.70f, 0.76f, 0.85f) : mud ? new Color(0.36f, 0.35f, 0.33f) : new Color(0.86f, 0.62f, 0.42f);
            Stage(air, snow ? "Snow" : mud ? "Dirt" : "Sand", snow ? new Color(0.8f, 0.88f, 1f) : new Color(1f, 0.82f, 0.62f), snow ? new Color(0.55f, 0.7f, 1f) : new Color(1f, 0.6f, 0.35f), snow ? 0.72f : 0.6f);
            // What's left of the battle.
            if (snow)
            {
                var firs = new Bulk();
                for (int i = 0; i < 15; i++) { float w = i * 0.42f + 0.1f; firs.Fir(new Vector3(Mathf.Cos(w) * (8f + i % 4 * 2.2f), 0, Mathf.Sin(w) * (8f + i % 3 * 2.6f)), 0.8f + i % 3 * 0.25f, i); }
                firs.Done(_set, "Firs").transform.localPosition = Vector3.zero;
                Put("StoneLantern", new Vector3(1.9f, 0, 2.6f), 20f);
                Put("BackBanner", new Vector3(-1.5f, 0.5f, 1.7f), 30f, 1.6f).localRotation = Quaternion.Euler(8f, 30f, -14f);
            }
            else if (mud)
            {
                Put("BarbedWire", new Vector3(0.4f, 0, 2.6f), 6f);
                Put("DeadTree", new Vector3(-3.2f, 0, 5.5f), 40f);
                Put("DeadTree", new Vector3(4.6f, 0, 6.5f), 170f, 0.8f);
                Put("Sandbags", new Vector3(2.4f, 0, 1.9f), -20f);
            }
            else
            {
                Put("Shield", new Vector3(1.7f, 0.18f, 1.2f), 0f).localRotation = Quaternion.Euler(-68f, 30f, 0);
                Put("Spear", new Vector3(-1.6f, 0.75f, 1.8f), 0f).localRotation = Quaternion.Euler(0, 0, 190f);
                Put("BackBanner", new Vector3(3.2f, 0.6f, 3.6f), -20f, 1.7f).localRotation = Quaternion.Euler(-6f, -20f, 12f);
            }
            var w0 = Weapons.Get(War.Get(map, War.ClassOf(G.InfoOf(G.MyId).HasValue ? G.InfoOf(G.MyId).Value.Team : (byte)0)).First);
            if (w0 != null && w0.Id != WeaponId.Minigun)
            {
                // Its weapon stands (or lies) next to it.
                var arm = Put(w0.Model, w0.Melee ? new Vector3(-0.75f, 0.62f, 0.75f) : new Vector3(-0.5f, 0.06f, 0.62f));
                arm.localRotation = w0.Melee ? Quaternion.Euler(172f, 25f, 9f) : Quaternion.Euler(0, 65f, 88f);
            }
            _veil = Make.Shape(PrimitiveType.Quad, G.Player.Camera.transform, "Dark", new Vector3(0, 0, 0.13f), new Vector3(1.4f, 1.4f, 1f), "Ghost", false);
            _veil.layer = Layers.HudOnly;
            var dark = _veil.GetComponent<Renderer>();
            dark.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            dark.sharedMaterial = new Material(Palette.Mat("Ghost"));
            System.Action<float> veil = k => { dark.sharedMaterial.SetColor("_BaseColor", new Color(0, 0, 0, k)); dark.enabled = k > 0.004f; };
            veil(0f);

            var star = Hire(G.Player.Avatar, Vector3.zero, 180f, 4);
            var m = star.M;
            m.Looks.Feel(Feeling.Pain);
            // Kneeling, and lying: on its back, the head to the right, the face half to us.
            Quaternion kneel = Quaternion.Euler(14f, 180f, 0), lie = Quaternion.LookRotation(new Vector3(0.05f, 0.72f, -0.62f), new Vector3(1f, 0.02f, 0.08f));
            Vector3 kneelAt = new Vector3(-0.2f, 0.66f, 0.02f), lieAt = new Vector3(0.28f, 0.155f, 0f);
            System.Action<float> body = k =>
            {
                float s = k * k;
                Vector3 h = _set.TransformPoint(Vector3.Lerp(kneelAt, lieAt, s) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.06f);
                Quaternion q = Quaternion.Slerp(kneel, lie, s);
                m.PoseLimp(h, q, _set.TransformPoint(Vector3.Lerp(new Vector3(-0.42f, 0.2f, -0.2f), new Vector3(0.02f, 0.05f, -0.52f), s)), _set.TransformPoint(Vector3.Lerp(new Vector3(0.1f, 0.24f, -0.3f), new Vector3(0.1f, 0.05f, 0.5f), s)));
            };
            body(0f);

            // The red under it, from a few round spots that grow into each other.
            var spots = new Transform[7];
            var middle = new Vector3(-0.12f, 0.002f, -0.06f);
            for (int i = 0; i < spots.Length; i++)
            {
                float a = i * 2.4f, r = i == 0 ? 0f : 0.16f + 0.03f * (i % 3);
                spots[i] = Lump_(PrimitiveType.Cylinder, middle + new Vector3(Mathf.Cos(a) * r, 0.0006f * i, Mathf.Sin(a) * r), Vector3.zero, "Blood");
            }
            System.Action<float> bleed = k => { for (int i = 0; i < spots.Length; i++) { float g = Mathf.Clamp01(k * 1.35f - i * 0.05f), d = Mathf.Sqrt(g) * (i == 0 ? 0.55f : 0.36f + 0.05f * (i % 3)); spots[i].localScale = new Vector3(d, 0.0015f, d * 0.9f); } };

            float beat = 0f, gap = 0.42f;
            System.Action every = () =>
            {
                float dt = Time.deltaTime;
                if (Random.value < dt * 70f)
                {
                    Vector3 at = _eye + new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(0.3f, 1.4f), Random.Range(0.3f, 3f));
                    if (snow || mud) Gore.Flake(_set.TransformPoint(at), new Vector3(-0.25f, -0.6f, 0.05f), 2.4f); else Gore.Spore(_set.TransformPoint(at), new Vector3(0.4f, 0.05f, 0), 1.2f);
                }
                beat -= dt;
                if (beat <= 0f) { beat = gap; gap *= 1.24f; Play(Sfx.Heart, Low, 0.9f); if (G != null) G.Player.Buzz(0.35f, 0.08f); }
            };
            Play(Sfx.Wind, Low, 0.55f);

            // One: it goes down.
            bool down = false;
            yield return Shot(1.75f, new Vector3(-1.25f, 0.42f, -1.95f), new Vector3(-0.8f, 0.36f, -1.45f), new Vector3(0, 0.34f, 0), new Vector3(0.05f, 0.2f, 0), k =>
            {
                float t = k * 1.75f, f = Mathf.Clamp01((t - 0.12f) / 0.42f);
                body(f);
                if (f >= 1f && !down)
                {
                    down = true;
                    Bump(0.55f);
                    Play(Sfx.Thud, lieAt, 0.9f);
                    for (int i = 0; i < 26; i++) { Vector3 way = Quaternion.Euler(0, i * 14f, 0) * new Vector3(0, 0.75f, Random.Range(0.35f, 1f)); if (snow) Gore.Flake(_set.TransformPoint(new Vector3(-0.1f, 0.05f, 0) + way * 0.2f), way, 1.1f); }
                    if (!snow) Gore.Dust(_set.TransformPoint(new Vector3(0, 0.05f, 0)), Vector3.up, 9);
                    m.Looks.Feel(Feeling.Sad);
                }
                bleed(Mathf.Clamp01((t - 0.6f) / 3.2f));
                every();
            });

            // Two: the face. It looks up, the eyes close, and there it goes.
            body(1f);
            var tear = Lump_(PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.013f, "Drop");
            var trail = new Transform[10];
            for (int i = 0; i < trail.Length; i++) trail[i] = Lump_(PrimitiveType.Sphere, Vector3.zero, Vector3.zero, "Drop");
            foreach (var r in tear.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tear.localScale = Vector3.zero;
            System.Func<float, Vector3> cheek = k => _set.InverseTransformPoint(m.Body.TransformPoint(OnCheek(k)));
            Vector3 eye = _set.InverseTransformPoint(m.Body.TransformPoint(new Vector3(-0.045f, 0.015f, 0.1f))), face = lie * Vector3.forward;
            Vector3 near = eye + new Vector3(-0.02f, 0.1f, -0.36f);
            bool shut = false;
            yield return Shot(1.95f, near + new Vector3(-0.03f, 0.015f, -0.05f), near, eye + new Vector3(0.015f, 0, 0), k =>
            {
                if (k > 0.3f && !shut) { shut = true; m.Looks.Feel(Feeling.Asleep); }
                float g = Mathf.Clamp01((k - 0.16f) / 0.2f), go = Mathf.Clamp01((k - 0.36f) / 0.62f);
                go = go * go * (1.6f - 0.6f * go);
                Vector3 at = cheek(go);
                tear.localPosition = at;
                tear.localScale = new Vector3(0.0115f, 0.0115f + 0.006f * go, 0.0115f) * g;
                for (int i = 0; i < trail.Length; i++)
                {
                    float p = i / 9f;
                    trail[i].localPosition = cheek(p);
                    trail[i].localScale = Vector3.one * (p < go ? 0.0052f * (1f - 0.4f * p) : 0f);
                }
                bleed(0.55f + 0.2f * k);
                every();
            });

            // Three: it lands. The last thing there is.
            foreach (var t in trail) t.localScale = Vector3.zero;
            Vector3 from = cheek(1f), land = new Vector3(from.x + 0.01f, 0.004f, from.z - 0.035f);
            var ring = Lump_(PrimitiveType.Cylinder, land + Vector3.up * 0.001f, Vector3.zero, "Drop");
            bool hit = false;
            yield return Shot(FallSeconds - 1.75f - 1.95f - 0.05f, land + new Vector3(-0.05f, 0.075f, -0.27f), land + new Vector3(-0.045f, 0.06f, -0.22f), land + new Vector3(0, 0.035f, 0), land + new Vector3(0, 0.02f, 0), k =>
            {
                float f = Mathf.Clamp01(k / 0.38f), after = Mathf.Clamp01((k - 0.38f) / 0.5f);
                tear.localPosition = Vector3.Lerp(from, land, f * f);
                tear.localScale = f < 1f ? new Vector3(0.012f, 0.019f, 0.012f) : Vector3.zero;
                if (f >= 1f && !hit) { hit = true; Play(Sfx.Drip, land, 1f); for (int i = 0; i < 7; i++) if (snow) Gore.Flake(_set.TransformPoint(land), Quaternion.Euler(0, i * 51f, 0) * new Vector3(0, 0.28f, 0.12f), 0.5f); }
                ring.localScale = f < 1f ? Vector3.zero : new Vector3(0.02f + 0.06f * Mathf.Sqrt(after), 0.0008f, 0.02f + 0.06f * Mathf.Sqrt(after));
                veil(Mathf.Clamp01((k - 0.62f) / 0.34f));
                every();
            });
            while (true) { veil(1f); yield return null; }
        }
    }
}
