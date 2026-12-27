using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// Gore: a spray of blood, splats that stick to floors and walls, torn ends with flesh, bone and shreds of skin, lumps of meat.
    /// The models are made by tools/blender/make_gore.py. With Gore OFF in settings you get a dust puff instead and nothing sticks around.
    /// </summary>
    public static class Gore
    {
        static ParticleSystem _blood, _dust, _sap;
        static readonly Queue<GameObject> Splats = new Queue<GameObject>();
        static readonly List<Mesh> SplatMeshes = new List<Mesh>();
        const int MaxSplats = 160;

        /// <summary>A spray from a wound, plus splats where it lands.</summary>
        public static void Burst(Vector3 pos, Vector3 dir, int amount = 40)
        {
            if (dir.sqrMagnitude < 1e-4f) dir = Vector3.up;
            var ps = Save.Gore ? Blood() : Dust();
            ps.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(dir));
            ps.Emit(Save.Gore ? amount : amount / 3);
            if (!Save.Gore) return;

            // Where the blood lands: a few rays in a cone around the spray, plus straight down.
            int rays = Mathf.Clamp(amount / 8, 3, 10);
            for (int i = 0; i < rays; i++)
            {
                Vector3 d = i == 0 ? Vector3.down : (dir + Random.insideUnitSphere * 0.9f + Vector3.down * 0.6f).normalized;
                RaycastHit hit;
                if (Physics.Raycast(pos, d, out hit, 3.5f, Layers.WorldMask, QueryTriggerInteraction.Ignore))
                    Splat(hit.point, hit.normal, Random.Range(0.12f, 0.35f) * (i == 0 ? 1.4f : 1f));
            }
        }

        /// <summary>What comes out of something when it's hurt: blood, sap or stone chips.</summary>
        public static void Spray(Vector3 pos, Vector3 dir, int amount, Inside inside)
        {
            if (inside == Inside.Flesh) { Burst(pos, dir, amount); return; }
            if (inside != Inside.Plant || !Save.Gore) { Dust(pos, dir, amount / 2); return; }
            var ps = _sap != null ? _sap : (_sap = MakeSystem("Sap", 1.1f, 1.8f, 4f, Drops(), true));
            ps.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(dir.sqrMagnitude > 1e-4f ? dir : Vector3.up));
            ps.Emit(amount * 2 / 3);
            RaycastHit hit;
            if (Physics.Raycast(pos, Vector3.down, out hit, 3.5f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) Splat(hit.point, hit.normal, Random.Range(0.15f, 0.35f), "Sap");
        }

        /// <summary>Rock dust / sparks (pickaxe hits). Never blood.</summary>
        public static void Dust(Vector3 pos, Vector3 dir, int amount)
        {
            var ps = Dust();
            ps.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(dir.sqrMagnitude > 1e-4f ? dir : Vector3.up));
            ps.Emit(amount);
        }

        /// <summary>A flat blood stain stuck to a surface.</summary>
        public static void Splat(Vector3 point, Vector3 normal, float size, string mat = null) { if (Save.Gore) Mark(point, normal, size, mat); }

        static void Mark(Vector3 point, Vector3 normal, float size, string mat)
        {
            if (SplatMeshes.Count == 0) for (int i = 0; i < 8; i++) SplatMeshes.Add(BuildSplatMesh(i));
            var go = new GameObject("BloodSplat");
            go.transform.SetParent(GameMap.Loose, false);
            go.transform.position = point + normal * 0.004f;
            go.transform.rotation = Quaternion.FromToRotation(Vector3.up, normal) * Quaternion.Euler(0, Random.Range(0f, 360f), 0);
            go.transform.localScale = Vector3.one * size;
            go.AddComponent<MeshFilter>().sharedMesh = SplatMeshes[Random.Range(0, SplatMeshes.Count)];
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Palette.Mat(mat ?? (Random.value < 0.6f ? "Blood" : "BloodFresh"));
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Fit(go.transform);
            Splats.Enqueue(go);
            _lastSplat = go.transform;
            while (Splats.Count > MaxSplats)
            {
                var old = Splats.Dequeue();
                if (old != null) Object.Destroy(old);
            }
        }

        /// <summary>The wall it was on is gone: no blood or soot left hanging in the air.</summary>
        public static void Wipe(Bounds where)
        {
            foreach (var go in Splats) if (go != null && where.Contains(go.transform.position)) Object.Destroy(go);
        }

        const int Ways = 12;
        static readonly float[] Room = new float[Ways];
        static readonly float[] Tries = { 1.05f, 0.75f, 0.5f, 0.3f, 0.15f };

        /// <summary>Blood doesn't hang in the air over the edge of a kerb, a table or a roof: a splat ends where the ground under it does.</summary>
        static void Fit(Transform splat)
        {
            float size = splat.localScale.x;
            Vector3 up = splat.up;
            bool whole = true;
            for (int i = 0; i < Ways; i++)
            {
                float a = i * Mathf.PI * 2f / Ways;
                Vector3 way = splat.rotation * new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * size;
                Room[i] = 0.05f;
                for (int k = 0; k < Tries.Length; k++)
                {
                    if (!Physics.Raycast(splat.position + way * Tries[k] + up * 0.05f, -up, 0.1f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) { whole = false; continue; }
                    Room[i] = k == 0 ? 9f : Tries[k];
                    break;
                }
            }
            var own = splat.GetComponent<OwnMesh>();
            if (whole && own == null) return;
            var filter = splat.GetComponent<MeshFilter>();
            if (own == null)
            {
                own = splat.gameObject.AddComponent<OwnMesh>();
                own.From = filter.sharedMesh;
                filter.sharedMesh = Object.Instantiate(own.From);
            }
            var v = own.From.vertices;
            for (int i = 0; i < v.Length; i++)
            {
                float far = Mathf.Sqrt(v[i].x * v[i].x + v[i].z * v[i].z);
                if (far < 0.05f) continue;
                float at = Mathf.Repeat(Mathf.Atan2(v[i].z, v[i].x) / (Mathf.PI * 2f), 1f) * Ways;
                float room = Mathf.Min(Room[(int)at % Ways], Room[((int)at + 1) % Ways]);
                if (far > room) v[i] *= room / far;
            }
            filter.sharedMesh.vertices = v;
            filter.sharedMesh.RecalculateBounds();
        }

        // ---------------------------------------------------------------- torn ends

        /// <summary>
        /// What's left where a part of a monkey was torn off, and on the part itself: raw flesh with the bone sticking out, the skin around it in
        /// shreds, nerves and veins hanging down from it, dripping. The size is in world metres.
        /// </summary>
        public static void Wound(Transform parent, Vector3 pos, Vector3 outward, Vector2 wide, BodyPart part = BodyPart.Nose, Material skin = null, string model = "Stump")
        {
            if (!Save.Gore || parent == null) return;
            var root = new GameObject("Wound").transform;
            root.SetParent(parent, true);
            root.position = pos;
            root.rotation = parent.rotation * Anatomy.Facing(Quaternion.Inverse(parent.rotation) * outward);
            root.gameObject.layer = parent.gameObject.layer;
            root.gameObject.AddComponent<WoundTag>().Part = part;
            Vector3 ls = root.lossyScale;
            root.localScale = Vector3.Scale(root.localScale, new Vector3(1f / Mathf.Max(ls.x, 1e-4f), 1f / Mathf.Max(ls.y, 1e-4f), 1f / Mathf.Max(ls.z, 1e-4f)));
            Torn(root, model, Vector3.zero, Quaternion.identity, wide, Inside.Flesh, skin != null ? skin : Palette.ModelMat("Fur"), part != BodyPart.Nose);
            Nerves(root, (wide.x + wide.y) * (FingerPart.Is(part) ? 0.9f : 0.5f), 3 + (int)part);
            root.gameObject.AddComponent<Dripper>();
        }

        /// <summary>
        /// A torn end. The models are made for a limb with a radius of 1 that looks along +Z; everything here is in the space of <paramref name="on"/>.
        /// Two materials: what's inside (its colours are in the mesh), and whatever its owner is covered in.
        /// </summary>
        public static GameObject Torn(Transform on, string model, Vector3 at, Quaternion turn, Vector2 wide, Inside inside, Material skin, bool bones = true)
        {
            GameObject go;
            if (inside == Inside.Stuffing)
            {
                // No gore: it closes up neatly.
                go = Make.Shape(PrimitiveType.Sphere, on, "Torn", at, new Vector3(wide.x * 2.03f, wide.y * 2.03f, (wide.x + wide.y) * 0.6f), "White");
                if (skin != null) go.GetComponent<Renderer>().sharedMaterial = skin;
            }
            else
            {
                go = new GameObject("Torn");
                go.transform.SetParent(on, false);
                go.transform.localPosition = at;
                go.transform.localScale = new Vector3(wide.x, wide.y, (wide.x + wide.y) * 0.5f);
                Show(go, Merged(inside == Inside.Crystal || inside == Inside.Stone ? "RockBreak" : model, inside, bones), inside, skin);
            }
            go.transform.localRotation = turn;
            go.layer = on.gameObject.layer;
            return go;
        }

        /// <summary>One of the other gore models: guts, a heart, a lump of meat.</summary>
        public static GameObject Bit(Transform on, string model, Vector3 at, Quaternion turn, float size, Inside inside, Material skin = null)
        {
            var go = new GameObject(model) { layer = on != null ? on.gameObject.layer : Layers.Actor };
            go.transform.SetParent(on, false);
            go.transform.localPosition = at;
            go.transform.localRotation = turn;
            go.transform.localScale = Vector3.one * size;
            Show(go, Merged(model, inside, true), inside, skin);
            return go;
        }

        static void Show(GameObject go, Mesh m, Inside inside, Material skin)
        {
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>();
            var wet = Palette.Mat(inside == Inside.Crystal ? "Crystal" : "Meat");
            r.sharedMaterials = m.subMeshCount > 1 ? new[] { wet, skin != null ? skin : Palette.ModelMat("Skin") } : new[] { wet };
        }

        static readonly Dictionary<string, Mesh> Models = new Dictionary<string, Mesh>();
        /// <summary>What a plant has where an animal has flesh, fat and bone.</summary>
        static readonly Dictionary<string, string> Green = new Dictionary<string, string>
        {
            { "Flesh", "Pulp" }, { "Fat", "Sap" }, { "Bone", "Vine" }, { "Marrow", "Sap" }, { "BloodFresh", "Sap" }, { "Guts", "Pulp" }, { "Organ", "Vine" }, { "Nerve", "Sap" }, { "Vein", "Vine" },
        };

        /// <summary>A gore model as one mesh: 0 = everything wet, painted into its corners; 1 = the owner's skin (if there's any on it).</summary>
        static Mesh Merged(string model, Inside inside, bool bones)
        {
            string key = model + (int)inside + (bones ? "" : "-");
            Mesh m;
            if (Models.TryGetValue(key, out m) && m != null) return m;
            m = new Mesh { name = model };
            Models[key] = m;
            var go = Make.Model(model, null);
            if (go == null) return m;
            go.SetActive(false);
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var c = new List<Color32>();
            var tri = new[] { new List<int>(), new List<int>() };
            foreach (var f in go.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = f.sharedMesh;
                if (mesh == null) continue;
                string part = f.name.IndexOf('_') > 0 ? f.name.Split('_')[0] : mesh.name.Split('_')[0], green;
                bool skin = part == "Skin" || part == "Rock";
                if (!bones && (part == "Bone" || part == "Marrow") || part == "Crystal" && inside == Inside.Stone) continue;
                if (inside == Inside.Plant && Green.TryGetValue(part, out green)) part = green;
                Color paint = !skin && Palette.Entries.ContainsKey(part) && inside != Inside.Crystal ? Palette.Hue(part).linear : Color.white;
                var to = go.transform.worldToLocalMatrix * f.transform.localToWorldMatrix;
                bool flip = to.determinant < 0f;
                int first = v.Count;
                var mv = mesh.vertices;
                var mn = mesh.normals;
                var mc = mesh.colors32;
                for (int i = 0; i < mv.Length; i++)
                {
                    v.Add(to.MultiplyPoint3x4(mv[i]));
                    n.Add(i < mn.Length ? to.MultiplyVector(mn[i]).normalized : Vector3.up);
                    Color own = i < mc.Length ? ((Color)mc[i]).linear : Color.white;
                    if (!skin && Save.Cheese) own = Color.white * Mathf.Lerp(0.55f, 1f, own.grayscale);
                    c.Add(new Color(own.r * paint.r, own.g * paint.g, own.b * paint.b, 1f).gamma);
                }
                var t = mesh.triangles;
                var into = tri[skin ? 1 : 0];
                for (int i = 0; i < t.Length; i += 3) { into.Add(first + t[i]); into.Add(first + t[flip ? i + 2 : i + 1]); into.Add(first + t[flip ? i + 1 : i + 2]); }
            }
            Object.Destroy(go);
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetColors(c);
            m.subMeshCount = tri[1].Count > 0 ? 2 : 1;
            m.SetTriangles(tri[0], 0);
            if (tri[1].Count > 0) m.SetTriangles(tri[1], 1);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>The colours changed (blood or cheese): make them again when they're needed.</summary>
        public static void Fresh()
        {
            Models.Clear();
            for (int i = 0; i < NerveMeshes.Length; i++) NerveMeshes[i] = null;
        }

        static readonly Mesh[] NerveMeshes = new Mesh[4];
        /// <summary>Nerves and veins hanging out of a wound (it looks along +Z), swinging. A size of 1 is for a limb with a radius of 1.</summary>
        public static void Nerves(Transform wound, float size, int seed)
        {
            int k = seed & 3;
            if (NerveMeshes[k] == null)
            {
                var v = new List<Vector3>();
                var n = new List<Vector3>();
                var c = new List<Color32>();
                var t = new List<int>();
                Strands(v, n, c, t, "Nerve", 7, 1.9f, 0.045f, 0.55f, 11 + k * 5);
                Strands(v, n, c, t, "Vein", 4, 1.5f, 0.07f, 0.5f, 23 + k * 7);
                var m = NerveMeshes[k] = new Mesh { name = "Nerves" };
                m.SetVertices(v);
                m.SetNormals(n);
                m.SetColors(c);
                m.SetTriangles(t, 0);
                m.RecalculateBounds();
            }
            var go = new GameObject("Nerves") { layer = wound.gameObject.layer };
            go.transform.SetParent(wound, false);
            go.transform.localScale = Vector3.one * size;
            go.AddComponent<MeshFilter>().sharedMesh = NerveMeshes[k];
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Palette.Mat("Meat");
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<Dangler>();
        }

        /// <summary>Tapering, wavy strings growing out of a wound along +Z. Sizes are in wound sizes.</summary>
        static void Strands(List<Vector3> v, List<Vector3> n, List<Color32> c, List<int> t, string mat, int count, float length, float thick, float spread, int seed)
        {
            var rng = new System.Random(seed);
            Color32 paint = Palette.Hue(mat);
            System.Func<float> R = () => (float)rng.NextDouble();
            const int rings = 7, sides = 4;
            for (int k = 0; k < count; k++)
            {
                float a = (k + R() * 0.7f) * Mathf.PI * 2f / count, d = spread * (0.35f + 0.65f * Mathf.Sqrt(R())), len = length * (0.55f + R() * 0.75f), w = thick * (0.7f + R() * 0.6f);
                Vector3 p = new Vector3(Mathf.Cos(a) * d, Mathf.Sin(a) * d, 0.12f), dir = (new Vector3(Mathf.Cos(a) * 0.45f, Mathf.Sin(a) * 0.45f, 1f)).normalized;
                float wob = 0.35f + R() * 0.5f, ph = R() * 6f;
                int start = v.Count;
                for (int i = 0; i < rings; i++)
                {
                    float f = i / (rings - 1f), r = w * (1f - f * 0.75f) * (i == rings - 1 ? 0.35f : 1f);
                    for (int s2 = 0; s2 < sides; s2++)
                    {
                        float b = s2 * Mathf.PI * 2f / sides;
                        Vector3 o = new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0);
                        v.Add(p + o * r);
                        n.Add(o);
                        c.Add(paint);
                    }
                    dir = (dir + new Vector3(Mathf.Sin(ph + f * 7f), Mathf.Cos(ph * 1.3f + f * 6f), 0) * wob * 0.35f).normalized;
                    p += dir * len / (rings - 1f);
                }
                for (int i = 0; i < rings - 1; i++)
                    for (int s2 = 0; s2 < sides; s2++)
                    {
                        int x = start + i * sides + s2, y = start + i * sides + (s2 + 1) % sides;
                        t.Add(x); t.Add(x + sides); t.Add(y); t.Add(y); t.Add(x + sides); t.Add(y + sides);
                        t.Add(x); t.Add(y); t.Add(x + sides); t.Add(y); t.Add(y + sides); t.Add(x + sides); // both sides, they're thin
                    }
            }
        }

        /// <summary>A few drops that fly off and leave nothing behind.</summary>
        public static void Spots(Vector3 from, int count)
        {
            if (!Save.Gore) return;
            for (int i = 0; i < count; i++) Blood().Emit(new ParticleSystem.EmitParams { position = from, velocity = Random.insideUnitSphere * 1.2f + Vector3.up * 0.6f, startSize = Random.Range(0.012f, 0.028f), startLifetime = 0.9f }, 1);
        }

        /// <summary>One drop falls from here. Where it lands it leaves a spot, and drops on the same place grow into a puddle.</summary>
        public static void Drop(Vector3 from, ref Transform puddle)
        {
            if (!Save.Gore) return;
            var e = new ParticleSystem.EmitParams { position = from, velocity = Vector3.down * 0.2f, startSize = Random.Range(0.014f, 0.03f), startLifetime = 1.2f };
            Blood().Emit(e, 1);
            RaycastHit hit;
            if (!Physics.Raycast(from, Vector3.down, out hit, 5f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return;
            if (puddle != null && (puddle.position - hit.point).sqrMagnitude < 0.05f && puddle.localScale.x < 0.75f) { puddle.localScale *= 1.06f; Fit(puddle); return; }
            Splat(hit.point, hit.normal, Random.Range(0.05f, 0.1f));
            puddle = _lastSplat;
        }
        static Transform _lastSplat;

        /// <summary>A blob with a wobbly outline and a few droplets around it (unit size, lies in XZ).</summary>
        static Mesh BuildSplatMesh(int seed)
        {
            var rng = new System.Random(seed * 7919 + 13);
            var verts = new List<Vector3>();
            var tris = new List<int>();
            Blob(verts, tris, rng, Vector3.zero, 0.5f, 44);
            int drops = 4 + rng.Next(5);
            for (int i = 0; i < drops; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, d = 0.55f + (float)rng.NextDouble() * 0.45f;
                Blob(verts, tris, rng, new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d), 0.04f + (float)rng.NextDouble() * 0.08f, 10);
            }
            var mesh = new Mesh { name = "Splat" + seed };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            var white = new Color32[verts.Count];
            for (int i = 0; i < white.Length; i++) white[i] = new Color32(255, 255, 255, 255);
            mesh.colors32 = white;
            var normals = new Vector3[verts.Count];
            for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.up;
            mesh.normals = normals;
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>A puddle with a soft, uneven edge and a few fingers where it splashed outwards.</summary>
        static void Blob(List<Vector3> verts, List<int> tris, System.Random rng, Vector3 c, float radius, int points)
        {
            int start = verts.Count;
            verts.Add(c);
            float p2 = (float)rng.NextDouble() * 6.28f, p3 = (float)rng.NextDouble() * 6.28f, p5 = (float)rng.NextDouble() * 6.28f;
            int fingers = points > 12 ? 3 + rng.Next(4) : 0;
            var at = new float[fingers];
            var far = new float[fingers];
            for (int i = 0; i < fingers; i++) { at[i] = (float)rng.NextDouble() * 6.28f; far[i] = 0.25f + (float)rng.NextDouble() * 0.6f; }
            for (int i = 0; i < points; i++)
            {
                float a = i / (float)points * Mathf.PI * 2f;
                float r = 0.82f + 0.10f * Mathf.Sin(a * 2f + p2) + 0.08f * Mathf.Sin(a * 3f + p3) + 0.05f * Mathf.Sin(a * 5f + p5);
                for (int k = 0; k < fingers; k++)
                {
                    float d = Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, at[k] * Mathf.Rad2Deg)) / 13f;
                    r += far[k] * Mathf.Exp(-d * d);
                }
                verts.Add(c + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r) * radius);
            }
            for (int i = 0; i < points; i++)
            {
                tris.Add(start);
                tris.Add(start + 1 + (i + 1) % points);
                tris.Add(start + 1 + i);
            }
        }

        /// <summary>A ball of fire that rolls up into smoke, a shock wave over the ground, sparks, bits, and a black mark. Never blood.</summary>
        public static void Boom(Vector3 pos, float radius)
        {
            var ps = _fire != null ? _fire : (_fire = MakeSystem("Blast", 0.8f, 5f, 15f, Chips(), false, 1.6f));
            ps.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(Vector3.up));
            ps.Emit(Mathf.RoundToInt(30 + radius * 10));
            Dust(pos, Vector3.up, 45);
            Blast.Show(pos, radius);
            RaycastHit hit;
            if (Physics.Raycast(pos + Vector3.up * 0.4f, Vector3.down, out hit, 2.5f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) Mark(hit.point, hit.normal, radius * 0.55f, "Scorch");
            Sfx.Play(Sfx.Boom, pos);
            Sfx.Play(Sfx.Slam, pos, 0.8f);
            var me = Game.Instance.Player;
            float d = (me.HeadPosition - pos).magnitude;
            if (d < radius * 4f) { me.Buzz(Mathf.Lerp(1f, 0.2f, d / (radius * 4f)), 0.35f); }
        }

        static ParticleSystem _fire, _water;

        static ParticleSystem Wet() => _water != null ? _water : (_water = MakeSystem("Glass", 1.2f, 2f, 5f, Drops(), true, 1.4f));

        /// <summary>One drop of water on its way.</summary>
        public static void Water(Vector3 from, Vector3 way, float seconds)
        {
            var e = new ParticleSystem.EmitParams { position = from, velocity = way, startSize = Random.Range(0.02f, 0.05f), startLifetime = seconds };
            Wet().Emit(e, 1);
        }

        /// <summary>Something fell in the water.</summary>
        public static void Splash(Vector3 pos)
        {
            var ps = Wet();
            ps.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(Vector3.up));
            ps.Emit(45);
        }

        static ParticleSystem _spores, _flames, _flakes;

        /// <summary>One flake of snow.</summary>
        public static void Flake(Vector3 from, Vector3 way, float seconds)
        {
            if (_flakes == null) { _flakes = MakeSystem("ShardGlow", 0.004f, 0.2f, 1f, Chips(), false, 1f); Calm(_flakes, 0.4f, false); }
            _flakes.Emit(new ParticleSystem.EmitParams { position = from, velocity = way, startSize = Random.Range(0.01f, 0.026f), startLifetime = seconds * Random.Range(0.6f, 1f) }, 1);
        }

        static ParticleSystem _melts;
        /// <summary>One drop of melting ice cream.</summary>
        public static void Melt(Vector3 from, Vector3 way)
        {
            if (_melts == null) _melts = MakeSystem("Vanilla", 1f, 0.2f, 1f, Drops(), true, 1f);
            _melts.Emit(new ParticleSystem.EmitParams { position = from, velocity = way, startSize = Random.Range(0.012f, 0.026f), startLifetime = Random.Range(0.6f, 1.1f) }, 1);
        }

        static ParticleSystem _bubbles;
        /// <summary>One bubble of air under water.</summary>
        public static void Bubble(Vector3 from, Vector3 way, float size, float seconds)
        {
            if (_bubbles == null) { _bubbles = MakeSystem("Bubble", -0.06f, 0.2f, 1f, Ball(), false, 1f); Calm(_bubbles, 0.5f, false); }
            _bubbles.Emit(new ParticleSystem.EmitParams { position = from, velocity = way, startSize = size * 2f, startLifetime = seconds }, 1);
        }

        static Mesh _ball;
        static Mesh Ball()
        {
            if (_ball != null) return _ball;
            const int up = 6, round = 10;
            var v = new List<Vector3>(); var t = new List<int>();
            for (int j = 0; j <= up; j++) for (int i = 0; i <= round; i++)
            {
                float a = j * Mathf.PI / up, b = i * 2f * Mathf.PI / round;
                v.Add(new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b)) * 0.5f);
                if (j == up || i == round) continue;
                int k = j * (round + 1) + i;
                t.AddRange(new[] { k, k + 1, k + round + 1, k + 1, k + round + 2, k + round + 1 });
            }
            _ball = new Mesh { name = "Ball" };
            _ball.SetVertices(v); _ball.SetTriangles(t, 0); _ball.RecalculateNormals();
            return _ball;
        }

        /// <summary>One glowing dot that hangs in the air.</summary>
        public static void Spore(Vector3 from, Vector3 way, float seconds)
        {
            if (_spores == null) { _spores = MakeSystem("SporeGlow", -0.01f, 0.2f, 1f, Chips(), false, 1.4f); Calm(_spores, 2.2f, false); }
            _spores.Emit(new ParticleSystem.EmitParams { position = from, velocity = way, startSize = Random.Range(0.02f, 0.055f), startLifetime = seconds * Random.Range(0.6f, 1f) }, 1);
        }

        /// <summary>One lick of fire: it grows and goes out.</summary>
        public static void Flame(Vector3 from, Vector3 way, float seconds, float size)
        {
            if (_flames == null) { _flames = MakeSystem("Blast", -0.12f, 1f, 2f, Lick(), false, 2f); Calm(_flames, 0.8f, true); }
            _flames.Emit(new ParticleSystem.EmitParams { position = from, velocity = way, startSize = size, startLifetime = seconds }, 1);
        }

        /// <summary>The air slows it down, and it shrinks (or grows first) instead of just going away.</summary>
        static void Calm(ParticleSystem ps, float drag, bool grow)
        {
            var col = ps.collision;
            col.enabled = false;
            var limit = ps.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 40f;
            limit.drag = drag;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, grow ? new AnimationCurve(new Keyframe(0f, 0.3f), new Keyframe(0.5f, 1f), new Keyframe(1f, 0f)) : new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.15f, 1f), new Keyframe(0.7f, 0.9f), new Keyframe(1f, 0f)));
        }

        static ParticleSystem Blood() => _blood != null ? _blood : (_blood = MakeSystem("BloodFresh", 1.4f, 2.5f, 5f, Drops(), true));
        static ParticleSystem Dust() => _dust != null ? _dust : (_dust = MakeSystem("Dust", 0.05f, 0.6f, 1.5f, Chips(), false));

        static Mesh _drops, _chips;

        /// <summary>A drop with a tail (it flies along +Z).</summary>
        static Mesh Drops()
        {
            if (_drops != null) return _drops;
            float[] z = { -1.7f, -0.9f, -0.25f, 0.2f, 0.48f, 0.6f }, r = { 0f, 0.13f, 0.38f, 0.5f, 0.32f, 0f };
            const int around = 6;
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<int>();
            for (int i = 0; i < z.Length; i++)
                for (int k = 0; k < around; k++)
                {
                    float a = k * Mathf.PI * 2f / around;
                    v.Add(new Vector3(Mathf.Cos(a) * r[i], Mathf.Sin(a) * r[i], z[i]));
                    n.Add(new Vector3(Mathf.Cos(a), Mathf.Sin(a), i < 3 ? -0.35f : (z[i] - 0.1f) * 2.5f).normalized);
                    if (i == 0) continue;
                    int x = v.Count - 1, y = (i * around) + (k + 1) % around;
                    t.Add(x); t.Add(x - around); t.Add(y);
                    t.Add(y); t.Add(x - around); t.Add(y - around);
                }
            return _drops = Bit("Drop", v, n, t);
        }

        /// <summary>A crumb of stone.</summary>
        /// <summary>A lick of fire: a round lump, never quite the same from two sides.</summary>
        static Mesh Lick()
        {
            if (_lick != null) return _lick;
            const int rings = 6, around = 9;
            var v = new Vector3[rings * around + 2];
            var n = new Vector3[v.Length];
            for (int i = 0; i < rings; i++)
                for (int k = 0; k < around; k++)
                {
                    float a = (i + 1f) / (rings + 1f) * Mathf.PI, b = k * Mathf.PI * 2f / around;
                    n[i * around + k] = new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b));
                    v[i * around + k] = n[i * around + k] * (0.36f + 0.06f * Mathf.Sin(b * 2f + a * 3f) + 0.05f * Mathf.Sin(b * 3f - a * 2f));
                }
            int top = rings * around, low = top + 1;
            n[top] = Vector3.up; n[low] = Vector3.down;
            v[top] = Vector3.up * 0.46f; v[low] = Vector3.down * 0.32f;
            var t = new List<int>();
            for (int k = 0; k < around; k++)
            {
                int j = (k + 1) % around;
                t.Add(top); t.Add(j); t.Add(k);
                for (int i = 0; i < rings - 1; i++)
                {
                    int a = i * around + k, b = i * around + j, c = a + around, d = b + around;
                    t.Add(a); t.Add(b); t.Add(c); t.Add(b); t.Add(d); t.Add(c);
                }
                t.Add(low); t.Add((rings - 1) * around + k); t.Add((rings - 1) * around + j);
            }
            _lick = new Mesh { name = "Lick", vertices = v, normals = n };
            var white = new Color32[v.Length];
            for (int i = 0; i < white.Length; i++) white[i] = new Color32(255, 255, 255, 255);
            _lick.colors32 = white;
            _lick.SetTriangles(t, 0);
            return _lick;
        }
        static Mesh _lick;

        static Mesh Chips()
        {
            if (_chips != null) return _chips;
            var rng = new System.Random(4);
            var corner = new List<Vector3>();
            foreach (var d in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back }) corner.Add(d * (0.38f + (float)rng.NextDouble() * 0.24f));
            int[] f = { 0, 4, 3, 0, 3, 5, 0, 5, 2, 0, 2, 4, 1, 3, 4, 1, 5, 3, 1, 2, 5, 1, 4, 2 };
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<int>();
            for (int i = 0; i < f.Length; i += 3)
            {
                Vector3 a = corner[f[i]], b = corner[f[i + 1]], c = corner[f[i + 2]], up = Vector3.Cross(b - a, c - a).normalized;
                for (int k = 0; k < 3; k++) { t.Add(v.Count); v.Add(corner[f[i + k]]); n.Add(up); }
            }
            return _chips = Bit("Chip", v, n, t);
        }

        static Mesh Bit(string name, List<Vector3> v, List<Vector3> n, List<int> t)
        {
            var m = new Mesh { name = name };
            m.SetVertices(v);
            m.SetNormals(n);
            var white = new Color32[v.Count];
            for (int i = 0; i < white.Length; i++) white[i] = new Color32(255, 255, 255, 255);
            m.colors32 = white;
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        static ParticleSystem MakeSystem(string mat, float gravity, float minSpeed, float maxSpeed, Mesh mesh, bool flies, float size = 1f)
        {
            var go = new GameObject("Fx_" + mat);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.maxParticles = 600;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(minSpeed, maxSpeed);
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f * size, 0.045f * size);
            if (!flies)
            {
                main.startRotation3D = true;
                main.startRotationX = main.startRotationY = main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            }
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 35f;
            shape.radius = 0.02f;
            var col = ps.collision;
            col.enabled = true;
            col.type = ParticleSystemCollisionType.World;
            col.mode = ParticleSystemCollisionMode.Collision3D;
            col.collidesWith = Layers.WorldMask;
            col.dampen = 0.9f;
            col.bounce = 0.05f;
            col.lifetimeLoss = 0.4f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Palette.Mat(mat);
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = mesh;
            if (flies) r.alignment = ParticleSystemRenderSpace.Velocity;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return ps;
        }
    }

    /// <summary>Drips blood for as long as the wound is open: a lot at first, then slower. Under stumps and ripped-off parts.</summary>
    public class Dripper : MonoBehaviour
    {
        float _age, _next;
        Transform _puddle;
        void Update()
        {
            if (!Save.Gore) { Destroy(this); return; }
            _age += Time.deltaTime;
            if (_age > 40f) { Destroy(this); return; }
            _next -= Time.deltaTime;
            if (_next > 0f) return;
            _next = Random.Range(0.05f, 0.14f) + Mathf.Min(0.6f, _age * 0.03f);
            Gore.Drop(transform.position + Random.insideUnitSphere * 0.02f, ref _puddle);
            if (Random.value < 0.3f) Sfx.Play(Sfx.BloodDrip, transform.position + Vector3.down * 0.5f, 0.35f);
        }
    }

    /// <summary>Nerves and veins hang down from the wound and swing when it moves.</summary>
    public class Dangler : MonoBehaviour
    {
        Vector3 _dir, _vel;
        void Start() => _dir = transform.parent.forward;
        void LateUpdate()
        {
            Vector3 want = (transform.parent.forward * 0.55f + Vector3.down * 0.9f + new Vector3(Mathf.Sin(Time.time * 2.1f), 0, Mathf.Cos(Time.time * 1.7f)) * 0.06f).normalized;
            float dt = Mathf.Min(0.05f, Time.deltaTime);
            _vel = (_vel + (want - _dir) * 90f * dt) * Mathf.Exp(-5f * dt);
            _dir = (_dir + _vel * dt).normalized;
            transform.rotation = Quaternion.LookRotation(_dir, Mathf.Abs(_dir.y) > 0.97f ? transform.parent.up : Vector3.up);
        }
    }

    /// <summary>A lump of meat (or a chip of stone) that flies off, lands and lies there for a while. Everybody sees their own.</summary>
    public class Lump : MonoBehaviour
    {
        const int Most = 24;
        static readonly Queue<Lump> All = new Queue<Lump>();
        Vector3 _v, _spin;
        float _age, _size;
        bool _down;
        Inside _inside;

        public static void Throw(Vector3 at, Vector3 way, int count, Inside inside, Material skin = null, float size = 1f)
        {
            if (inside == Inside.Stuffing || GameMap.Loose == null) return;
            bool rock = inside == Inside.Stone || inside == Inside.Crystal;
            for (int i = 0; i < count; i++)
            {
                float big = size * Random.Range(0.6f, 1.1f);
                var go = Gore.Bit(GameMap.Loose, rock ? "Boulder" : "Chunk" + Random.Range(1, 4), Vector3.zero, Random.rotation, rock ? big * 0.16f : big, inside, skin);
                go.transform.position = at + Random.insideUnitSphere * 0.08f;
                Toss(go, way * Random.Range(0.5f, 1.1f) + Random.insideUnitSphere * 1.9f + Vector3.up * Random.Range(0.6f, 2.2f), inside);
            }
        }

        /// <summary>Anything else that should fly off and lie there for a while.</summary>
        public static void Toss(GameObject go, Vector3 speed, Inside inside)
        {
            foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
            go.transform.SetParent(GameMap.Loose, true);
            Layers.SetRecursive(go, Layers.Actor);
            var l = go.AddComponent<Lump>();
            l._size = go.transform.localScale.x;
            l._inside = inside;
            l._v = speed;
            l._spin = Random.insideUnitSphere * 500f;
            All.Enqueue(l);
            while (All.Count > Most) { var old = All.Dequeue(); if (old != null) Destroy(old.gameObject); }
        }

        void Update()
        {
            float dt = Mathf.Min(0.05f, Time.deltaTime);
            _age += dt;
            if (_age > 22f)
            {
                float k = 1f - (_age - 22f) / 1.5f;
                if (k <= 0f) { Destroy(gameObject); return; }
                transform.localScale = Vector3.one * _size * k;
            }
            if (_down) return;
            _v += Physics.gravity * dt;
            Vector3 step = _v * dt;
            RaycastHit hit;
            if (!Physics.Raycast(transform.position, step, out hit, step.magnitude + 0.03f, Layers.WorldMask, QueryTriggerInteraction.Ignore))
            {
                transform.position += step;
                transform.Rotate(_spin * dt, Space.World);
                if (transform.position.y < -60f) Destroy(gameObject);
                return;
            }
            transform.position = hit.point + hit.normal * 0.03f;
            bool wet = _inside == Inside.Flesh || _inside == Inside.Plant;
            if (_v.magnitude > 1.2f)
            {
                if (wet) Gore.Splat(hit.point, hit.normal, Random.Range(0.1f, 0.24f), _inside == Inside.Plant ? "Sap" : null);
                Sfx.Play(wet ? Sfx.Splat : Sfx.Step, hit.point, 0.25f);
            }
            _v = Vector3.Reflect(_v, hit.normal) * (wet ? 0.16f : 0.35f);
            _spin *= 0.3f;
            if (_v.magnitude < 0.6f && hit.normal.y > 0.5f) _down = true;
        }
    }

    /// <summary>This mesh belongs to only this object: throw it away with it.</summary>
    public class OwnMesh : MonoBehaviour
    {
        /// <summary>What it was made from, if it's a changed copy.</summary>
        public Mesh From;
        void OnDestroy() { var f = GetComponent<MeshFilter>(); if (f != null && f.sharedMesh != null) Destroy(f.sharedMesh); }
    }

    /// <summary>A ball of light that pops and fades (explosions).</summary>
    public class Flash : MonoBehaviour
    {
        float _t, _size;
        public static void Show(Vector3 at, float size)
        {
            var go = Make.Shape(PrimitiveType.Sphere, GameMap.Loose, "Flash", Vector3.zero, Vector3.one * 0.1f, "NightGlow");
            go.transform.position = at;
            go.layer = Layers.Actor;
            go.AddComponent<Flash>()._size = size;
        }
        void Update()
        {
            _t += Time.deltaTime * 5f;
            transform.localScale = Vector3.one * _size * Mathf.Sin(Mathf.Clamp01(_t) * Mathf.PI) * 1.2f;
            if (_t >= 1f) Destroy(gameObject);
        }
    }

    /// <summary>What an explosion looks like (Gore.Boom).</summary>
    public class Blast : MonoBehaviour
    {
        struct Puff { public Transform T; public Renderer R; public Vector3 Way; public float Size, Born, Life; public int Look; }
        static readonly string[] Heat = { "BlastCore", "Blast", "Ember", "SmokeDark", "Smoke" };
        static Mesh _ring;
        Puff[] _puffs;
        Transform _shock;
        float _t, _radius;
        bool _dust;

        public static void Show(Vector3 at, float radius)
        {
            var go = new GameObject("Blast") { layer = Layers.Actor };
            go.transform.SetParent(GameMap.Loose, false);
            go.transform.position = at;
            var b = go.AddComponent<Blast>();
            b._radius = radius;
            b._puffs = new Puff[20];
            for (int i = 0; i < b._puffs.Length; i++)
            {
                bool column = i >= 13; // the last ones go up as a pillar of smoke
                var s = Make.Shape(PrimitiveType.Sphere, go.transform, "Puff", Vector3.zero, Vector3.zero, "BlastCore");
                s.layer = Layers.Actor;
                Vector3 way = Random.onUnitSphere;
                way.y = Mathf.Abs(way.y) * 0.8f + 0.1f;
                b._puffs[i] = new Puff
                {
                    T = s.transform, R = s.GetComponent<Renderer>(), Look = 0,
                    Way = column ? new Vector3(Random.Range(-0.12f, 0.12f), 0.35f + (i - 13) * 0.16f, Random.Range(-0.12f, 0.12f)) : way * Random.Range(0.25f, 0.62f),
                    Size = Random.Range(0.42f, 0.72f) * (column ? 0.75f : 1f), Born = column ? 0.06f * (i - 13) : Random.Range(0f, 0.07f), Life = column ? Random.Range(1.5f, 2.3f) : Random.Range(0.7f, 1.35f),
                };
                b._puffs[i].R.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var ring = new GameObject("Shock") { layer = Layers.Actor };
            ring.transform.SetParent(go.transform, false);
            ring.AddComponent<MeshFilter>().sharedMesh = Ring();
            ring.AddComponent<MeshRenderer>().sharedMaterial = Palette.Mat("Shock");
            b._shock = ring.transform;
            b.Update();
        }

        /// <summary>Only dust: something big came down.</summary>
        public static void Cloud(Vector3 at, float size)
        {
            var go = new GameObject("Cloud") { layer = Layers.Actor };
            go.transform.SetParent(GameMap.Loose, false);
            go.transform.position = at;
            var b = go.AddComponent<Blast>();
            b._radius = size;
            b._dust = true;
            b._puffs = new Puff[4];
            for (int i = 0; i < b._puffs.Length; i++)
            {
                var s = Make.Shape(PrimitiveType.Sphere, go.transform, "Puff", Vector3.zero, Vector3.zero, "Smoke");
                s.layer = Layers.Actor;
                Vector3 way = Random.onUnitSphere;
                way.y = Mathf.Abs(way.y) * 0.35f;
                b._puffs[i] = new Puff { T = s.transform, R = s.GetComponent<Renderer>(), Way = way, Size = Random.Range(0.8f, 1.3f), Born = i * 0.08f, Life = Random.Range(1.6f, 2.6f) };
                b._puffs[i].R.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            b.Update();
        }

        static Mesh Ring()
        {
            if (_ring != null) return _ring;
            const int n = 40;
            var v = new Vector3[n * 2];
            var t = new int[n * 12];
            var up = new Vector3[n * 2];
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                v[i * 2] = new Vector3(Mathf.Cos(a), 0.02f, Mathf.Sin(a)) * 0.82f;
                v[i * 2 + 1] = new Vector3(Mathf.Cos(a), 0.09f, Mathf.Sin(a));
                up[i * 2] = up[i * 2 + 1] = Vector3.up;
                int x = i * 2, y = (i + 1) % n * 2, k = i * 12;
                int[] one = { x, x + 1, y, y, x + 1, y + 1, x, y, x + 1, y, y + 1, x + 1 };
                for (int j = 0; j < 12; j++) t[k + j] = one[j];
            }
            _ring = new Mesh { name = "Ring", vertices = v, normals = up, triangles = t };
            _ring.RecalculateBounds();
            return _ring;
        }

        void Update()
        {
            _t += Time.deltaTime;
            float wave = _t / 0.38f;
            if (_shock != null)
            {
                if (wave >= 1f) { Destroy(_shock.gameObject); _shock = null; }
                else _shock.localScale = new Vector3(1f, 1f - wave, 1f) * (_radius * 1.7f * (1f - (1f - wave) * (1f - wave)) + 0.05f);
            }
            bool any = false;
            for (int i = 0; i < _puffs.Length; i++)
            {
                float t = _t - _puffs[i].Born;
                if (t < 0f) { any = true; continue; }
                float k = t / _puffs[i].Life;
                if (k >= 1f) { if (_puffs[i].T.gameObject.activeSelf) _puffs[i].T.gameObject.SetActive(false); continue; }
                any = true;
                // Out in a flash, then it slows down and rises; big at once, and it thins out by getting smaller.
                float outwards = 1f - Mathf.Exp(-t * 9f), grow = Mathf.Min(1f, 0.3f + t * 9f) * (k < 0.55f ? 1f + k * 0.35f : 1.19f * (1f - (k - 0.55f) / 0.45f));
                _puffs[i].T.localPosition = _puffs[i].Way * (_radius * outwards) + Vector3.up * (t * t * 0.5f + t * 0.5f);
                _puffs[i].T.localScale = Vector3.one * Mathf.Max(0.001f, _puffs[i].Size * _radius * 0.62f * grow);
                int look = _dust ? 4 : t < 0.05f ? 0 : t < 0.15f ? 1 : t < 0.27f + 0.02f * (i % 5) ? 2 : t < 0.55f ? 3 : 4;
                if (look != _puffs[i].Look) { _puffs[i].Look = look; _puffs[i].R.sharedMaterial = Palette.Mat(Heat[look]); }
            }
            if (!any) Destroy(gameObject);
        }
    }
}
