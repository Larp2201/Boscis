using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// Gore: a spray of blood, splats that stick to floors and walls, flesh-and-bone stumps, dripping parts.
    /// With Gore OFF in settings you get a dust puff instead and nothing sticks around.
    /// </summary>
    public static class Gore
    {
        static ParticleSystem _blood, _dust;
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

        /// <summary>Rock dust / sparks (pickaxe hits). Never blood.</summary>
        public static void Dust(Vector3 pos, Vector3 dir, int amount)
        {
            var ps = Dust();
            ps.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(dir.sqrMagnitude > 1e-4f ? dir : Vector3.up));
            ps.Emit(amount);
        }

        /// <summary>A flat blood stain stuck to a surface.</summary>
        public static void Splat(Vector3 point, Vector3 normal, float size)
        {
            if (!Save.Gore) return;
            if (SplatMeshes.Count == 0) for (int i = 0; i < 8; i++) SplatMeshes.Add(BuildSplatMesh(i));
            var go = new GameObject("BloodSplat");
            go.transform.SetParent(GameMap.Loose, false);
            go.transform.position = point + normal * 0.004f;
            go.transform.rotation = Quaternion.FromToRotation(Vector3.up, normal) * Quaternion.Euler(0, Random.Range(0f, 360f), 0);
            go.transform.localScale = Vector3.one * size;
            go.AddComponent<MeshFilter>().sharedMesh = SplatMeshes[Random.Range(0, SplatMeshes.Count)];
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Palette.Mat(Random.value < 0.6f ? "Blood" : "BloodFresh");
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Splats.Enqueue(go);
            _lastSplat = go.transform;
            while (Splats.Count > MaxSplats)
            {
                var old = Splats.Dequeue();
                if (old != null) Object.Destroy(old);
            }
        }

        /// <summary>The stump left where a part was torn off: torn flesh, a bit of bone, wet blood.</summary>
        public static void Wound(Transform parent, Vector3 pos, Vector3 outward, float size, BodyPart part = BodyPart.Nose)
        {
            if (!Save.Gore || parent == null) return;
            var root = new GameObject("Wound").transform;
            root.SetParent(parent, true);
            root.position = pos;
            root.rotation = Quaternion.LookRotation(outward);
            root.gameObject.layer = parent.gameObject.layer;
            root.gameObject.AddComponent<WoundTag>().Part = part;
            // Torn muscle with a ragged edge, the bone sticking out of the middle, and loose nerves and veins hanging from it.
            Part(root, PrimitiveType.Sphere, Vector3.zero, new Vector3(1f, 1f, 0.5f) * size * 2f, "Flesh");
            Part(root, PrimitiveType.Sphere, new Vector3(0, 0, size * 0.22f), new Vector3(0.82f, 0.82f, 0.36f) * size * 2f, "BloodFresh");
            var bone = Part(root, PrimitiveType.Cylinder, new Vector3(size * 0.1f, size * 0.08f, size * 0.5f), new Vector3(0.42f, 0.42f, 0.42f) * size, "Bone");
            bone.transform.localRotation = Quaternion.Euler(84, 12, 0);
            var marrow = Part(root, PrimitiveType.Cylinder, new Vector3(size * 0.13f, size * 0.12f, size * 0.93f), new Vector3(0.26f, 0.02f, 0.26f) * size, "Marrow");
            marrow.transform.localRotation = bone.transform.localRotation;
            Strands(root, "Flesh", size, 13, 0.55f, 0.16f, 0.95f, 3 + (int)part);
            var hang = new GameObject("Nerves").transform;
            hang.SetParent(root, false);
            hang.gameObject.layer = root.gameObject.layer;
            Strands(hang, "Nerve", size, 7, 1.9f, 0.045f, 0.55f, 11 + (int)part);
            Strands(hang, "Vein", size, 4, 1.5f, 0.07f, 0.5f, 23 + (int)part);
            hang.gameObject.AddComponent<Dangler>();
            root.gameObject.AddComponent<Dripper>();
        }

        static GameObject Part(Transform root, PrimitiveType type, Vector3 pos, Vector3 scale, string mat)
        {
            var p = Make.Shape(type, root, "WoundPart", pos, Vector3.one, mat);
            p.layer = root.gameObject.layer;
            p.transform.localPosition = pos;
            // Scale is given in world metres: undo the parent's scale.
            Vector3 ls = root.lossyScale;
            p.transform.localScale = new Vector3(scale.x / Mathf.Max(ls.x, 1e-4f), scale.y / Mathf.Max(ls.y, 1e-4f), scale.z / Mathf.Max(ls.z, 1e-4f));
            return p;
        }

        /// <summary>Tapering, wavy strings growing out of a wound along +Z: shreds of muscle, nerves, veins. Sizes are in wound sizes.</summary>
        static void Strands(Transform on, string mat, float size, int count, float length, float thick, float spread, int seed)
        {
            var rng = new System.Random(seed);
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<int>();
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
                        v.Add((p + o * r) * size);
                        n.Add(o);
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
            var m = new Mesh { name = "Strands" };
            m.SetVertices(v);
            m.SetNormals(n);
            var white = new Color32[v.Count];
            for (int i = 0; i < white.Length; i++) white[i] = new Color32(255, 255, 255, 255);
            m.colors32 = white;
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            var go = new GameObject("Strands") { layer = on.gameObject.layer };
            go.transform.SetParent(on, false);
            Vector3 ls = on.lossyScale;
            go.transform.localScale = new Vector3(1f / Mathf.Max(ls.x, 1e-4f), 1f / Mathf.Max(ls.y, 1e-4f), 1f / Mathf.Max(ls.z, 1e-4f));
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Palette.ModelMat(mat);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<OwnMesh>();
        }

        /// <summary>One drop falls from here. Where it lands it leaves a spot, and drops on the same place grow into a puddle.</summary>
        public static void Drop(Vector3 from, ref Transform puddle)
        {
            if (!Save.Gore) return;
            var e = new ParticleSystem.EmitParams { position = from, velocity = Vector3.down * 0.2f, startSize = Random.Range(0.014f, 0.03f), startLifetime = 1.2f };
            Blood().Emit(e, 1);
            RaycastHit hit;
            if (!Physics.Raycast(from, Vector3.down, out hit, 5f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return;
            if (puddle != null && (puddle.position - hit.point).sqrMagnitude < 0.05f && puddle.localScale.x < 0.75f) { puddle.localScale *= 1.06f; return; }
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
            Blob(verts, tris, rng, Vector3.zero, 0.5f, 18);
            int drops = 4 + rng.Next(5);
            for (int i = 0; i < drops; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, d = 0.55f + (float)rng.NextDouble() * 0.45f;
                Blob(verts, tris, rng, new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d), 0.04f + (float)rng.NextDouble() * 0.08f, 8);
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

        static void Blob(List<Vector3> verts, List<int> tris, System.Random rng, Vector3 c, float radius, int points)
        {
            int start = verts.Count;
            verts.Add(c);
            for (int i = 0; i < points; i++)
            {
                float a = i / (float)points * Mathf.PI * 2f;
                float r = radius * (0.65f + (float)rng.NextDouble() * 0.5f);
                verts.Add(c + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r));
            }
            for (int i = 0; i < points; i++)
            {
                tris.Add(start);
                tris.Add(start + 1 + (i + 1) % points);
                tris.Add(start + 1 + i);
            }
        }

        /// <summary>Fire, smoke and bits. Never blood.</summary>
        public static void Boom(Vector3 pos, float radius)
        {
            var ps = _fire != null ? _fire : (_fire = MakeSystem("NightGlow", 0.4f, 3f, 9f));
            ps.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(Vector3.up));
            ps.Emit(Mathf.RoundToInt(24 + radius * 10));
            Dust(pos, Vector3.up, 30);
            Flash.Show(pos, radius);
            Sfx.Play(Sfx.Boom, pos);
        }
        static ParticleSystem _fire, _water;

        /// <summary>Something fell in the water.</summary>
        public static void Splash(Vector3 pos)
        {
            var ps = _water != null ? _water : (_water = MakeSystem("Glass", 1.2f, 2f, 5f));
            ps.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(Vector3.up));
            ps.Emit(45);
        }

        static ParticleSystem Blood() => _blood != null ? _blood : (_blood = MakeSystem("BloodFresh", 1.4f, 2.5f, 5f));
        static ParticleSystem Dust() => _dust != null ? _dust : (_dust = MakeSystem("Dust", 0.05f, 0.6f, 1.5f));

        static ParticleSystem MakeSystem(string mat, float gravity, float minSpeed, float maxSpeed)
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
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.045f);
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
            r.mesh = MeshGen.Primitive(PrimitiveType.Cube);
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

    /// <summary>This mesh belongs to only this object: throw it away with it.</summary>
    public class OwnMesh : MonoBehaviour
    {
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
}
