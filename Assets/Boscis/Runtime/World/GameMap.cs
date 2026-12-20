using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace Boscis
{
    /// <summary>Base for maps that are built from code. Holds spawn points and the bot NavMesh.</summary>
    public abstract class GameMap : MonoBehaviour
    {
        public string Id { get; protected set; }
        public Pose LobbySpawn { get; protected set; }
        public readonly List<Vector3> RunnerSpawns = new List<Vector3>();
        public readonly List<Vector3> MonsterSpawns = new List<Vector3>();
        /// <summary>Where lobby boards go: position on the wall, facing direction = rotation forward.</summary>
        public readonly Dictionary<string, Pose> BoardSpots = new Dictionary<string, Pose>();

        protected Transform Geo;
        NavMeshSurface _surface;

        public void Build()
        {
            Geo = new GameObject("Geometry").transform;
            Geo.SetParent(transform, false);
            BuildGeometry();
            _surface = gameObject.AddComponent<NavMeshSurface>();
            _surface.collectObjects = CollectObjects.Children;
            _surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            _surface.layerMask = Layers.WorldMask;
            _surface.BuildNavMesh();
            StaticBatchingUtility.Combine(Geo.gameObject);
        }

        protected abstract void BuildGeometry();

        // ------------------------------------------------------------ building helpers

        protected GameObject Box(string name, Vector3 min, Vector3 max, string mat, bool walkable = true)
        {
            var go = Make.Box(Geo, name, (min + max) * 0.5f, max - min, mat);
            if (!walkable) NoNav(go);
            return go;
        }

        protected GameObject Deco(string name, Vector3 center, Vector3 size, string mat)
            => Make.Box(Geo, name, center, size, mat, 0f, collider: false);

        protected static void NoNav(GameObject go)
        {
            // Still blocks bots, but they never walk on top of it (wall tops, ceilings, roofs).
            var mod = go.AddComponent<NavMeshModifier>();
            mod.overrideArea = true;
            mod.area = 1; // built-in "Not Walkable"
        }

        /// <summary>Wall along X (at fixed z) or along Z (at fixed x) with rectangular door holes.</summary>
        protected void WallX(string name, float z, float x0, float x1, float h, string mat, params Vector3[] doors)
        {
            // doors: (centre x, width, height)
            var cuts = new List<Vector3>(doors);
            cuts.Sort((a, b) => a.x.CompareTo(b.x));
            float t = 0.3f, cur = x0;
            foreach (var d in cuts)
            {
                float a = d.x - d.y / 2, b = d.x + d.y / 2;
                if (a > cur) Box(name, new Vector3(cur, 0, z - t / 2), new Vector3(a, h, z + t / 2), mat, false);
                Box(name + "_Lintel", new Vector3(a, d.z, z - t / 2), new Vector3(b, h, z + t / 2), mat, false);
                cur = b;
            }
            if (x1 > cur) Box(name, new Vector3(cur, 0, z - t / 2), new Vector3(x1, h, z + t / 2), mat, false);
        }

        protected void WallZ(string name, float x, float z0, float z1, float h, string mat, params Vector3[] doors)
        {
            var cuts = new List<Vector3>(doors);
            cuts.Sort((a, b) => a.x.CompareTo(b.x));
            float t = 0.3f, cur = z0;
            foreach (var d in cuts)
            {
                float a = d.x - d.y / 2, b = d.x + d.y / 2;
                if (a > cur) Box(name, new Vector3(x - t / 2, 0, cur), new Vector3(x + t / 2, h, a), mat, false);
                Box(name + "_Lintel", new Vector3(x - t / 2, d.z, a), new Vector3(x + t / 2, h, b), mat, false);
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
    }
}
