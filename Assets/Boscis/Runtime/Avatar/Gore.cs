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
            Part(root, PrimitiveType.Sphere, Vector3.zero, new Vector3(1.1f, 1.1f, 0.55f) * size * 2f, "Flesh");
            Part(root, PrimitiveType.Sphere, new Vector3(0, 0, size * 0.25f), new Vector3(0.9f, 0.9f, 0.4f) * size * 2f, "BloodFresh");
            Part(root, PrimitiveType.Cylinder, new Vector3(size * 0.15f, size * 0.1f, size * 0.45f), new Vector3(0.35f, 0.35f, 0.35f) * size, "Bone")
                .transform.localRotation = Quaternion.Euler(90, 0, 0);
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

    /// <summary>Drips blood for a while (under stumps and ripped-off parts).</summary>
    public class Dripper : MonoBehaviour
    {
        float _left = 6f, _next;
        void Update()
        {
            if (!Save.Gore) { Destroy(this); return; }
            _left -= Time.deltaTime;
            if (_left <= 0f) { Destroy(this); return; }
            _next -= Time.deltaTime;
            if (_next > 0f) return;
            _next = Random.Range(0.35f, 0.8f);
            RaycastHit hit;
            if (Physics.Raycast(transform.position, Vector3.down, out hit, 4f, Layers.WorldMask, QueryTriggerInteraction.Ignore))
                Gore.Splat(hit.point, hit.normal, Random.Range(0.04f, 0.09f));
        }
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
