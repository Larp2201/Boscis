using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace Boscis
{
    /// <summary>Base for maps built from code: spawn points, story spots, lighting mood and the bot NavMesh.</summary>
    public abstract class GameMap : MonoBehaviour
    {
        public string Id { get; protected set; }
        public Pose Spawn { get; protected set; }
        public readonly List<Vector3> RunnerSpawns = new List<Vector3>();
        public readonly List<Vector3> MonsterSpawns = new List<Vector3>();
        /// <summary>Places for story items (pages, keys, bottles...).</summary>
        public readonly List<Vector3> ItemSpots = new List<Vector3>();
        /// <summary>The story exit (a door/car/sign you reach at the end).</summary>
        public Pose Exit { get; protected set; }
        public readonly Dictionary<string, Pose> BoardSpots = new Dictionary<string, Pose>();
        public bool AllowPickaxe { get; protected set; }
        public bool AllowGun { get; protected set; }

        // Mood
        protected Color Sky = new Color(0.55f, 0.78f, 0.95f);
        protected Color Ambient = new Color(0.62f, 0.62f, 0.68f);
        protected float SunIntensity = 1.05f;
        protected Color SunColor = new Color(1f, 0.96f, 0.88f);
        protected Vector3 SunAngles = new Vector3(55f, -35f, 0f);
        protected bool Fog;
        protected Color FogColor = Color.gray;
        protected float FogStart = 10f, FogEnd = 60f;

        protected Transform Geo;
        public Transform Dynamic { get; private set; }   // things that move or get interacted with (not static-batched)
        NavMeshSurface _surface;

        public void Build()
        {
            Geo = new GameObject("Geometry").transform;
            Geo.SetParent(transform, false);
            Dynamic = new GameObject("Dynamic").transform;
            Dynamic.SetParent(transform, false);
            BuildGeometry();
            _surface = gameObject.AddComponent<NavMeshSurface>();
            _surface.collectObjects = CollectObjects.Children;
            _surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            _surface.layerMask = Layers.WorldMask;
            _surface.BuildNavMesh();
            StaticBatchingUtility.Combine(Geo.gameObject);
            AfterBuild();
        }

        protected abstract void BuildGeometry();
        protected virtual void AfterBuild() { }

        public void ApplyMood(Camera cam, Light sun)
        {
            if (cam != null) cam.backgroundColor = Sky;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Ambient;
            // Changing ambientLight from code doesn't refresh the lighting probe URP reads, which left every face
            // that's away from the sun pitch black. Set the probe directly: soft light from the sky, a bit less from below.
            var sh = new UnityEngine.Rendering.SphericalHarmonicsL2();
            Color amb = Ambient.linear;
            sh.AddAmbientLight(amb * 1.5f);
            sh.AddDirectionalLight(Vector3.down, amb * 0.6f, 1f);    // light coming down from the sky (lights tops)
            RenderSettings.ambientProbe = sh;
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.fog = Fog;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = FogColor;
            RenderSettings.fogStartDistance = FogStart;
            RenderSettings.fogEndDistance = FogEnd;
            if (sun != null)
            {
                sun.intensity = SunIntensity;
                sun.color = SunColor;
                sun.transform.rotation = Quaternion.Euler(SunAngles);
            }
        }

        // ------------------------------------------------------------ building helpers

        /// <summary>Static rounded box from min to max corners.</summary>
        protected GameObject Box(string name, Vector3 min, Vector3 max, string mat, bool walkable = true, bool collider = true)
        {
            var go = Make.Box(Geo, name, (min + max) * 0.5f, max - min, mat, 0f, collider);
            if (!walkable) NoNav(go);
            return go;
        }

        /// <summary>Rotated box by centre/size/yaw.</summary>
        protected GameObject BoxAt(string name, Vector3 center, Vector3 size, float yaw, string mat, bool walkable = true, bool collider = true)
        {
            var go = Make.Box(Geo, name, center, size, mat, yaw, collider);
            if (!walkable) NoNav(go);
            return go;
        }

        protected GameObject Deco(string name, Vector3 center, Vector3 size, string mat, float yaw = 0f)
            => Make.Box(Geo, name, center, size, mat, yaw, collider: false, round: 0.01f);

        /// <summary>A model from Resources/Models placed in the map, with a box collider around it.</summary>
        protected GameObject Prop(string model, Vector3 pos, float yaw, bool collider = true, Transform parent = null, string recolor = null, Color? color = null)
        {
            var holder = new GameObject(model);
            holder.transform.SetParent(parent != null ? parent : Geo, false);
            holder.transform.localPosition = pos;
            holder.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            Dictionary<string, Material> ov = null;
            if (recolor != null && color.HasValue) ov = new Dictionary<string, Material> { { recolor, Palette.Tinted(recolor, color.Value) } };
            var m = Make.Model(model, holder.transform, ov);
            if (m == null) return holder;
            Orient.UprightOnly(m);
            if (collider)
            {
                var b = Make.RenderBounds(holder.transform);
                var box = holder.AddComponent<BoxCollider>();
                box.center = holder.transform.InverseTransformPoint(b.center);
                Vector3 s = holder.transform.InverseTransformVector(b.size);
                box.size = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
            }
            return holder;
        }

        /// <summary>Glowing light panel; with <paramref name="realLight"/> it also lights the area (use sparingly on Quest).</summary>
        protected void LightPanel(Vector3 pos, Vector3 size, Color color, bool realLight = false, float range = 8f, float intensity = 1.2f)
        {
            Deco("LightPanel", pos, size, "Light");
            if (!realLight) return;
            var l = new GameObject("PointLight").AddComponent<Light>();
            l.transform.SetParent(transform, false);
            l.transform.localPosition = pos + Vector3.down * 0.3f;
            l.type = LightType.Point;
            l.range = range;
            l.intensity = intensity;
            l.color = color;
            l.shadows = LightShadows.None;
        }

        protected static void NoNav(GameObject go)
        {
            // Still blocks bots, but they never walk on top of it (wall tops, ceilings, roofs).
            var mod = go.AddComponent<NavMeshModifier>();
            mod.overrideArea = true;
            mod.area = 1; // built-in "Not Walkable"
        }

        /// <summary>Wall along X (at fixed z) with door holes given as (centre x, width, height).</summary>
        protected void WallX(string name, float z, float x0, float x1, float h, string mat, params Vector3[] doors)
        {
            var cuts = new List<Vector3>(doors);
            cuts.Sort((a, b) => a.x.CompareTo(b.x));
            float t = 0.3f, cur = x0;
            foreach (var d in cuts)
            {
                float a = d.x - d.y / 2, b = d.x + d.y / 2;
                if (a > cur) Box(name, new Vector3(cur, 0, z - t / 2), new Vector3(a, h, z + t / 2), mat, false);
                if (d.z < h) Box(name + "_Lintel", new Vector3(a, d.z, z - t / 2), new Vector3(b, h, z + t / 2), mat, false);
                cur = b;
            }
            if (x1 > cur) Box(name, new Vector3(cur, 0, z - t / 2), new Vector3(x1, h, z + t / 2), mat, false);
        }

        /// <summary>Wall along Z (at fixed x) with door holes given as (centre z, width, height).</summary>
        protected void WallZ(string name, float x, float z0, float z1, float h, string mat, params Vector3[] doors)
        {
            var cuts = new List<Vector3>(doors);
            cuts.Sort((a, b) => a.x.CompareTo(b.x));
            float t = 0.3f, cur = z0;
            foreach (var d in cuts)
            {
                float a = d.x - d.y / 2, b = d.x + d.y / 2;
                if (a > cur) Box(name, new Vector3(x - t / 2, 0, cur), new Vector3(x + t / 2, h, a), mat, false);
                if (d.z < h) Box(name + "_Lintel", new Vector3(x - t / 2, d.z, a), new Vector3(x + t / 2, h, b), mat, false);
                cur = b;
            }
            if (z1 > cur) Box(name, new Vector3(x - t / 2, 0, cur), new Vector3(x + t / 2, h, z1), mat, false);
        }

        /// <summary>A random point on the bot NavMesh near <paramref name="around"/>.</summary>
        public static bool NavPoint(Vector3 around, float radius, out Vector3 result)
        {
            NavMeshHit hit;
            if (NavMesh.SamplePosition(around, out hit, radius, NavMesh.AllAreas))
            {
                result = hit.position;
                return true;
            }
            result = around;
            return false;
        }

        /// <summary>Where loose things (blood, ripped-off parts, ore) go so they're cleared with the map.</summary>
        public static Transform Loose => Game.Instance != null && Game.Instance.Map != null ? Game.Instance.Map.Dynamic : null;

        public static GameMap Create(string id)
        {
            var go = new GameObject("Map_" + id);
            GameMap map;
            switch (id)
            {
                case "school": map = go.AddComponent<SchoolMap>(); break;
                case "parkinglot": map = go.AddComponent<ParkingLotMap>(); break;
                case "backrooms": map = go.AddComponent<BackroomsMap>(); break;
                case "town": map = go.AddComponent<TownMap>(); break;
                default: map = go.AddComponent<HubMap>(); break;
            }
            map.Build();
            return map;
        }
    }
}
