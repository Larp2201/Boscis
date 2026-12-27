using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// Bullets go right through a monkey. Where one went in and came out, the surface is cut away (Shaders/Surface, _HOLES) and a tunnel of
    /// flesh joins the two: you can look through it. The shooter works out which parts the bullet passes (<see cref="Aim"/>), everybody
    /// gets the same holes. They close after a while; on a body they stay.
    /// </summary>
    public sealed class Holes : MonoBehaviour
    {
        /// <summary>One part of the body with a bullet through it, in that part's own space.</summary>
        public struct Way { public int Part; public Vector3 In, Out; }

        const int Most = 6;          // per part, as many as the shader knows
        const float Exit = 1.4f;     // how much wider it comes out: the shader has the same number
        const float Heals = 45f;

        sealed class Hole { public int Part; public Vector3 In, Out; public float Age; public GameObject Tunnel; public readonly List<KeyValuePair<Skin, int>> Cuts = new List<KeyValuePair<Skin, int>>(); }
        sealed class Skin { public Renderer On; public Material[] Was, Mine; public int Next; public readonly bool[] Used = new bool[Most]; }

        readonly List<Hole> _all = new List<Hole>();
        readonly Dictionary<Renderer, Skin> _skins = new Dictionary<Renderer, Skin>();
        /// <summary>What was said about them, to tell it again about the body somebody leaves behind.</summary>
        public readonly List<KeyValuePair<WeaponId, string>> Told = new List<KeyValuePair<WeaponId, string>>();
        MonkeyAvatar _av;

        public int Count => _all.Count;

        public static Holes On(MonkeyAvatar av)
        {
            var h = av.gameObject.AddComponent<Holes>();
            h._av = av;
            return h;
        }

        /// <summary>How big a hole this gun makes, in metres from the middle.</summary>
        static float Size(WeaponId w)
        {
            switch (Weapons.Plain(w))
            {
                case WeaponId.Pistol: return 0.021f;
                case WeaponId.Revolver: return 0.030f;
                case WeaponId.Sniper: return 0.046f;
                case WeaponId.Shotgun: return 0.019f;
                case WeaponId.Minigun: return 0.018f;
                default: return 0f;
            }
        }

        static float Size(WeaponId w, int part) => part == 0 ? Size(w) : part == 3 || part == 6 ? Mathf.Min(0.013f, Size(w)) : Mathf.Min(0.020f, Size(w));

        // ---------------------------------------------------------------- where a bullet goes

        static readonly Dictionary<Mesh, KeyValuePair<Vector3[], int[]>> Shapes = new Dictionary<Mesh, KeyValuePair<Vector3[], int[]>>();
        static readonly List<Vector3> Tris = new List<Vector3>();
        static readonly List<Renderer> Skins = new List<Renderer>();
        static Vector3[] _world = new Vector3[2048];

        /// <summary>
        /// The bullet's way through somebody, as text for the network: "" = not somebody who gets holes. A shot that only touched the hit box
        /// (they're a bit bigger than the monkey) is moved over until it really hits.
        /// </summary>
        public static string Aim(int id, Vector3 from, Vector3 dir, WeaponId w)
        {
            var av = Size(w) > 0f ? Game.Instance.AvatarOf(id) : null;
            if (av == null || !av.Skinned || av.Body == null) return "";
            dir.Normalize();
            var ways = Through(av, from, dir);
            if (ways.Count == 0)
            {
                // The closest the shot comes to the line from the head down to the belly.
                Vector3 a = av.Body.TransformPoint(new Vector3(0, -0.02f, 0)), b = av.Body.TransformPoint(new Vector3(0, av.Has(BodyPart.Half) ? -0.44f : -0.28f, 0));
                float best = float.MaxValue;
                Vector3 shift = Vector3.zero;
                for (int i = 0; i <= 8; i++)
                {
                    Vector3 p = Vector3.Lerp(a, b, i / 8f), off = p - (from + dir * Vector3.Dot(p - from, dir));
                    if (off.magnitude < best) { best = off.magnitude; shift = off * (1f - Mathf.Min(1f, 0.06f / Mathf.Max(best, 0.001f))); }
                }
                if (best > 0.6f) return "";
                ways = Through(av, from + shift, dir);
            }
            var s = new StringBuilder();
            foreach (var x in ways) s.Append(x.Part).Append(N(x.In)).Append(N(x.Out)).Append(';');
            return s.ToString();
        }

        static string N(Vector3 v) => "," + v.x.ToString("0.###", CultureInfo.InvariantCulture) + "," + v.y.ToString("0.###", CultureInfo.InvariantCulture) + "," + v.z.ToString("0.###", CultureInfo.InvariantCulture);

        static List<Way> Read(string s)
        {
            var list = new List<Way>();
            if (string.IsNullOrEmpty(s) || s.Length > 900) return list;
            foreach (var one in s.Split(';'))
            {
                var p = one.Split(',');
                int part;
                if (p.Length != 7 || !int.TryParse(p[0], out part) || part < 0 || part > 6 || list.Count >= 12) continue;
                var f = new float[6];
                bool ok = true;
                for (int i = 0; i < 6; i++) ok &= float.TryParse(p[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out f[i]) && Mathf.Abs(f[i]) < 3f;
                if (ok) list.Add(new Way { Part = part, In = new Vector3(f[0], f[1], f[2]), Out = new Vector3(f[3], f[4], f[5]) });
            }
            return list;
        }

        static List<Way> Through(MonkeyAvatar av, Vector3 from, Vector3 dir)
        {
            var ways = new List<Way>();
            for (int part = 0; part < 7; part++)
            {
                var on = av.PartOf(part);
                if (on == null || !on.gameObject.activeInHierarchy) continue;
                Gather(on, from, dir, 0f, true);
                float a, b;
                if (Cross(from, dir, out a, out b) && b - a > 0.006f && a > -0.1f) ways.Add(new Way { Part = part, In = on.InverseTransformPoint(from + dir * a), Out = on.InverseTransformPoint(from + dir * b) });
            }
            return ways;
        }

        /// <summary>All triangles of this part within reach of the line, in the world.</summary>
        static void Gather(Transform on, Vector3 from, Vector3 dir, float reach, bool solid)
        {
            Tris.Clear();
            Skins.Clear();
            foreach (var mf in on.GetComponentsInChildren<MeshFilter>(false))
            {
                var r = mf.GetComponent<Renderer>();
                var mesh = mf.sharedMesh;
                if (r == null || !r.enabled || mesh == null || !Skinny(mf.name)) continue;
                // The nose sticks out: a bullet can go through it, but the tunnel starts at the face.
                if (solid && mf.name.StartsWith("Nose")) continue;
                var box = r.bounds;
                box.Expand(reach * 2f + 0.01f);
                float hit;
                if (!box.IntersectRay(new Ray(from - dir * 2f, dir), out hit)) continue;
                KeyValuePair<Vector3[], int[]> shape;
                if (!Shapes.TryGetValue(mesh, out shape)) Shapes[mesh] = shape = new KeyValuePair<Vector3[], int[]>(mesh.vertices, mesh.triangles);
                var v = shape.Key;
                var t = shape.Value;
                if (_world.Length < v.Length) _world = new Vector3[v.Length];
                var m = mf.transform.localToWorldMatrix;
                for (int i = 0; i < v.Length; i++) _world[i] = m.MultiplyPoint3x4(v[i]);
                int before = Tris.Count;
                for (int i = 0; i < t.Length; i += 3)
                {
                    Vector3 a = _world[t[i]], b = _world[t[i + 1]], c = _world[t[i + 2]], mid = (a + b + c) / 3f;
                    float wide = Mathf.Sqrt(Mathf.Max((a - mid).sqrMagnitude, Mathf.Max((b - mid).sqrMagnitude, (c - mid).sqrMagnitude))) + reach;
                    if (Vector3.Cross(mid - from, dir).sqrMagnitude > wide * wide) continue;
                    Tris.Add(a); Tris.Add(b); Tris.Add(c);
                }
                if (Tris.Count > before) Skins.Add(r);
            }
        }

        static bool Skinny(string n) => n.StartsWith("Fur") || n.StartsWith("Belly") || n.StartsWith("Face") || n.StartsWith("Eye") || n.StartsWith("Limb") || n.StartsWith("Nose");

        /// <summary>Where the line meets the gathered triangles first and last.</summary>
        static bool Cross(Vector3 o, Vector3 d, out float first, out float last)
        {
            first = float.MaxValue;
            last = float.MinValue;
            for (int i = 0; i < Tris.Count; i += 3)
            {
                Vector3 a = Tris[i], e1 = Tris[i + 1] - a, e2 = Tris[i + 2] - a, p = Vector3.Cross(d, e2);
                float det = Vector3.Dot(e1, p);
                if (Mathf.Abs(det) < 1e-12f) continue;
                Vector3 s = o - a;
                float u = Vector3.Dot(s, p) / det;
                if (u < 0f || u > 1f) continue;
                Vector3 q = Vector3.Cross(s, e1);
                float v = Vector3.Dot(d, q) / det;
                if (v < 0f || u + v > 1f) continue;
                float t = Vector3.Dot(e2, q) / det;
                if (t < first) first = t;
                if (t > last) last = t;
            }
            return last > float.MinValue;
        }

        // ---------------------------------------------------------------- everybody sees them

        struct Late { public int Id; public WeaponId With; public string S; public float Until; }
        static readonly List<Late> Waiting = new List<Late>();

        public static void Show(int id, WeaponId w, string s, bool quiet = false)
        {
            var av = Game.Instance.AvatarOf(id);
            // The body somebody leaves behind may not have arrived here yet.
            if (av == null) { if (quiet) { Waiting.RemoveAll(x => Time.time > x.Until); Waiting.Add(new Late { Id = id, With = w, S = s, Until = Time.time + 4f }); } return; }
            foreach (var way in Read(s)) av.Shot.Add(way, w, quiet);
            if (Save.Gore) av.Shot.Told.Add(new KeyValuePair<WeaponId, string>(w, s));
            if (av.Shot.Told.Count > 12) av.Shot.Told.RemoveAt(0);
        }

        /// <summary>Somebody new is here: were they shot before we knew them?</summary>
        public static void Catch(int id)
        {
            for (int i = Waiting.Count - 1; i >= 0; i--)
            {
                if (Waiting[i].Id != id) continue;
                var l = Waiting[i];
                Waiting.RemoveAt(i);
                Show(l.Id, l.With, l.S, true);
            }
        }

        void Add(Way way, WeaponId w, bool quiet)
        {
            var on = _av.PartOf(way.Part);
            float r = Size(w, way.Part);
            if (on == null || !on.gameObject.activeInHierarchy || r <= 0f || !_av.Skinned) return;
            Vector3 a = on.TransformPoint(way.In), b = on.TransformPoint(way.Out), dir = b - a;
            float len = dir.magnitude;
            if (len < 0.004f || len > 1.5f) return;
            dir /= len;
            if (!quiet)
            {
                int much = w == WeaponId.Sniper ? 34 : w == WeaponId.Revolver ? 22 : w == WeaponId.Pistol ? 14 : 8;
                Gore.Burst(b, dir, much);
                Gore.Burst(a, -dir, much / 3);
                if (Save.Gore)
                {
                    RaycastHit wall;
                    if (Physics.Raycast(b, dir, out wall, 5f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) Gore.Splat(wall.point, wall.normal, r * Random.Range(8f, 13f));
                    if (r > 0.028f) Lump.Throw(b, dir * 3.5f + Vector3.up, w == WeaponId.Sniper ? 3 : 1, Inside.Flesh, null, 0.55f);
                }
                Sfx.Play(Sfx.Splat, b, 0.6f);
            }
            if (!Save.Gore) return;

            // Right on top of another one? Then it's the same hole.
            foreach (var h in _all)
                if (h.Part == way.Part && (on.TransformPoint(h.In) - a).magnitude < r && (on.TransformPoint(h.Out) - b).magnitude < r * 1.5f) { h.Age = 0f; return; }
            int same = 0;
            Hole oldest = null;
            foreach (var h in _all) if (h.Part == way.Part) { same++; if (oldest == null || h.Age > oldest.Age) oldest = h; }
            if (same >= Most) Close(oldest);

            var hole = new Hole { Part = way.Part, In = way.In, Out = way.Out };
            float seed = (Mathf.Abs(way.In.x * 91.7f + way.In.y * 57.3f + way.Out.z * 33.1f) % 1f) * 6.28f;
            Gather(on, a, dir, r * Exit * 1.5f, false);
            foreach (var skin in Skins) Cut(hole, skin, a, b, r, seed);
            Gather(on, a, dir, r * Exit * 1.5f, true);
            hole.Tunnel = Tunnel(on, a, b, r, seed, way.Part == 0);
            if (_all.Count < 3) { var drip = new GameObject("Drip").transform; drip.SetParent(hole.Tunnel.transform, false); drip.position = b; drip.gameObject.AddComponent<Dripper>(); }
            _all.Add(hole);
        }

        void Cut(Hole hole, Renderer r, Vector3 a, Vector3 b, float radius, float seed)
        {
            Skin s;
            if (!_skins.TryGetValue(r, out s))
            {
                s = new Skin { On = r, Was = r.sharedMaterials };
                s.Mine = new Material[s.Was.Length];
                for (int i = 0; i < s.Was.Length; i++)
                {
                    s.Mine[i] = new Material(s.Was[i]) { name = s.Was[i].name };
                    s.Mine[i].EnableKeyword("_HOLES");
                }
                r.sharedMaterials = s.Mine;
                _skins[r] = s;
            }
            int slot = System.Array.IndexOf(s.Used, false);
            if (slot < 0) { slot = s.Next; s.Next = (s.Next + 1) % Most; }
            s.Used[slot] = true;
            Vector3 p = r.transform.InverseTransformPoint(a), d = r.transform.InverseTransformVector(b - a);
            foreach (var m in s.Mine) { m.SetVector("_HoleA" + slot, new Vector4(p.x, p.y, p.z, radius)); m.SetVector("_HoleB" + slot, new Vector4(d.x, d.y, d.z, seed)); }
            hole.Cuts.Add(new KeyValuePair<Skin, int>(s, slot));
        }

        void Close(Hole h)
        {
            _all.Remove(h);
            if (h.Tunnel != null) { Destroy(h.Tunnel.GetComponent<MeshFilter>().sharedMesh); Destroy(h.Tunnel); }
            foreach (var c in h.Cuts)
            {
                c.Key.Used[c.Value] = false;
                foreach (var m in c.Key.Mine) if (m != null) m.SetVector("_HoleA" + c.Value, Vector4.zero);
                if (System.Array.IndexOf(c.Key.Used, true) >= 0) continue;
                if (c.Key.On != null) c.Key.On.sharedMaterials = c.Key.Was;
                foreach (var m in c.Key.Mine) if (m != null) Destroy(m);
                _skins.Remove(c.Key.On);
            }
        }

        public void Clear() { for (int i = _all.Count - 1; i >= 0; i--) Close(_all[i]); Told.Clear(); }

        /// <summary>This part came off: its holes went with it.</summary>
        public void Lost(BodyPart p)
        {
            for (int i = _all.Count - 1; i >= 0; i--)
            {
                var h = _all[i];
                float y = (h.In.y + h.Out.y) * 0.5f;
                bool gone = p == BodyPart.LeftArm ? h.Part >= 1 && h.Part <= 3 : p == BodyPart.RightArm ? h.Part >= 4 : p == BodyPart.LeftHand ? h.Part == 3 : p == BodyPart.RightHand ? h.Part == 6
                    : p == BodyPart.Side ? h.Part >= 4 || h.Part == 0 && (h.In.x > 0f || h.Out.x > 0f) : h.Part == 0 && (p == BodyPart.Head ? y > BodySlicer.Neck : p == BodyPart.Half && y < BodySlicer.Waist);
                if (gone) Close(h);
            }
        }

        /// <summary>The fur changed colour.</summary>
        public void Paint(Material fur, Color c)
        {
            foreach (var s in _skins.Values)
                for (int i = 0; i < s.Was.Length; i++) if (s.Was[i] == fur) s.Mine[i].SetColor("_BaseColor", c);
        }

        NetThing _thing;
        void Update()
        {
            if (_all.Count == 0) return;
            if (_thing == null) _thing = GetComponentInParent<NetThing>();
            if (_thing != null && _thing.Limp) return; // lying there: nothing heals
            for (int i = _all.Count - 1; i >= 0; i--) if ((_all[i].Age += Time.deltaTime) > Heals) Close(_all[i]);
        }

        void OnDestroy() { Clear(); }

        // ---------------------------------------------------------------- the tunnel

        static Color32 Fat => Save.Cheese ? new Color32(255, 236, 160, 255) : new Color32(226, 178, 120, 255);
        static Color32 Flesh => Save.Cheese ? new Color32(246, 186, 52, 255) : new Color32(176, 44, 42, 255);
        static Color32 Deep => Save.Cheese ? new Color32(190, 120, 20, 255) : new Color32(74, 10, 14, 255);
        static Color32 Bone => Save.Cheese ? new Color32(222, 160, 92, 255) : new Color32(236, 226, 200, 255);

        /// <summary>A tube of flesh from one hole to the other, its ends lying against the inside of the skin, with torn bits sticking out of the back.</summary>
        static GameObject Tunnel(Transform on, Vector3 a, Vector3 b, float r, float seed, bool bones)
        {
            const int Around = 16, Rings = 7;
            Vector3 dir = b - a;
            float len = dir.magnitude;
            dir /= len;
            Vector3 x = Vector3.Cross(dir, Mathf.Abs(dir.y) > 0.9f ? Vector3.right : Vector3.up).normalized, y = Vector3.Cross(dir, x);
            var rng = new System.Random((int)(seed * 1000f));
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var c = new List<Color32>();
            var t = new List<int>();
            var goIn = new float[Around];
            var goOut = new float[Around];
            for (int i = 0; i < Around; i++)
            {
                float w = i * Mathf.PI * 2f / Around, first, last;
                Vector3 side = x * Mathf.Cos(w) + y * Mathf.Sin(w);
                goIn[i] = Cross(a + side * r * 1.14f - dir * 0.2f, dir, out first, out last) && first - 0.2f < len * 0.6f ? first - 0.2f : 0f;
                goOut[i] = Cross(a + side * r * Exit * 1.26f - dir * 0.2f, dir, out first, out last) && last - 0.2f > len * 0.4f ? last - 0.2f : len;
            }
            float inset = Mathf.Min(0.004f, len * 0.08f);
            for (int k = 0; k <= Rings; k++)
            {
                float f = k / (float)Rings, deep = Mathf.Sin(f * Mathf.PI);
                for (int i = 0; i < Around; i++)
                {
                    float w = i * Mathf.PI * 2f / Around;
                    Vector3 side = x * Mathf.Cos(w) + y * Mathf.Sin(w);
                    float wide = Mathf.Lerp(r * 1.14f, r * Exit * 1.26f, f) * (1f + ((float)rng.NextDouble() - 0.62f) * 0.34f * deep);
                    v.Add(a + side * wide + dir * Mathf.Lerp(goIn[i] + inset, goOut[i] - inset, f));
                    n.Add(-side);
                    float g = Mathf.Min(f, 1f - f) * Rings;
                    var col = g < 0.5f ? Color32.Lerp(Fat, Flesh, (float)rng.NextDouble() * 0.7f) : g < 1.6f ? Color32.Lerp(Flesh, Fat, (float)rng.NextDouble() * 0.3f) : Color32.Lerp(Deep, Flesh, (float)rng.NextDouble() * 0.5f);
                    c.Add(col);
                    if (k == Rings) continue;
                    int p = k * Around + i, q = k * Around + (i + 1) % Around;
                    t.Add(p); t.Add(p + Around); t.Add(q);
                    t.Add(q); t.Add(p + Around); t.Add(q + Around);
                }
            }
            // Torn outwards where it came out.
            for (int i = 0; i < Around; i += 2)
            {
                float w = (i + (float)rng.NextDouble()) * Mathf.PI * 2f / Around, half = Mathf.PI / Around * (0.7f + (float)rng.NextDouble() * 0.7f), long_ = r * (0.35f + (float)rng.NextDouble() * 0.85f);
                Vector3 l = x * Mathf.Cos(w - half) + y * Mathf.Sin(w - half), m = x * Mathf.Cos(w) + y * Mathf.Sin(w), h = x * Mathf.Cos(w + half) + y * Mathf.Sin(w + half);
                float at = goOut[i];
                Flap(v, n, c, t, a + l * r * Exit * 1.02f + dir * (at - inset), a + h * r * Exit * 1.02f + dir * (at - inset), a + m * (r * Exit * 1.05f + long_ * 0.6f) + dir * (at + long_ * 0.55f), Flesh, i % 4 == 0 ? Fat : Deep);
            }
            // Splinters of the spine and ribs, when there's room for them.
            if (bones && len > 0.12f)
                for (int i = 0; i < 4; i++)
                {
                    float w = (float)rng.NextDouble() * Mathf.PI * 2f, f = 0.35f + (float)rng.NextDouble() * 0.35f, wide = Mathf.Lerp(r * 1.14f, r * Exit * 1.26f, f);
                    Vector3 side = x * Mathf.Cos(w) + y * Mathf.Sin(w), cross = Vector3.Cross(side, dir) * r * 0.22f, foot = a + side * wide * 1.02f + dir * len * f, tip = a + side * wide * (0.35f + (float)rng.NextDouble() * 0.3f) + dir * (len * f + r * 0.9f);
                    Flap(v, n, c, t, foot - cross, foot + cross, tip, Bone, Bone);
                    Flap(v, n, c, t, foot - dir * r * 0.22f, foot + dir * r * 0.22f, tip, Bone, Bone);
                }
            var local = on.worldToLocalMatrix;
            var back = on.localToWorldMatrix.transpose;
            for (int i = 0; i < v.Count; i++) { v[i] = local.MultiplyPoint3x4(v[i]); n[i] = back.MultiplyVector(n[i]).normalized; }
            var mesh = new Mesh { name = "Hole" };
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetColors(c);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            var go = new GameObject("Hole") { layer = Skins.Count > 0 ? Skins[0].gameObject.layer : on.gameObject.layer };
            go.transform.SetParent(on, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var ren = go.AddComponent<MeshRenderer>();
            ren.sharedMaterial = Palette.Mat("Meat");
            ren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        /// <summary>A pointed shred, seen from both sides.</summary>
        static void Flap(List<Vector3> v, List<Vector3> n, List<Color32> c, List<int> t, Vector3 a, Vector3 b, Vector3 tip, Color32 root, Color32 end)
        {
            Vector3 up = Vector3.Cross(b - a, tip - a).normalized;
            for (int side = 0; side < 2; side++)
            {
                int s = v.Count;
                v.Add(a); v.Add(side == 0 ? b : tip); v.Add(side == 0 ? tip : b);
                c.Add(root); c.Add(side == 0 ? root : end); c.Add(side == 0 ? end : root);
                for (int i = 0; i < 3; i++) n.Add(side == 0 ? up : -up);
                t.Add(s); t.Add(s + 1); t.Add(s + 2);
            }
        }
    }
}
