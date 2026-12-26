using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace Boscis
{
    /// <summary>
    /// Where bots and monsters can walk, worked out from a map's colliders when it's built. Made for somebody 66 cm wide and 1.3 m high,
    /// not for Unity's standard grown-up: that one didn't fit through half the tunnels, so monsters stood still or never reached you.
    /// </summary>
    public sealed class Walkable
    {
        const float Radius = 0.333f, Height = 1.3f, Climb = 0.42f, Slope = 46f, Voxel = 0.1667f;
        readonly NavMeshData _data;
        NavMeshDataInstance _on;

        public Walkable(Transform map, Bounds? only = null, float voxel = Voxel)
        {
            var marks = new List<NavMeshBuildMarkup>();
            foreach (var m in map.GetComponentsInChildren<NavMeshModifier>())
                marks.Add(new NavMeshBuildMarkup { root = m.transform, overrideArea = m.overrideArea, area = m.area, ignoreFromBuild = m.ignoreFromBuild });
            var from = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(map, Layers.WorldMask, NavMeshCollectGeometry.PhysicsColliders, 0, marks, from);

            var all = new Bounds();
            bool any = false;
            foreach (var c in map.GetComponentsInChildren<Collider>())
            {
                if (c.isTrigger || (Layers.WorldMask & 1 << c.gameObject.layer) == 0) continue;
                if (any) all.Encapsulate(c.bounds); else all = c.bounds;
                any = true;
            }
            all.Expand(0.2f);
            if (only.HasValue) all = only.Value;

            var s = Settings(voxel);
            _data = NavMeshBuilder.BuildNavMeshData(s, from, all, Vector3.zero, Quaternion.identity);
            if (_data != null) _on = NavMesh.AddNavMeshData(_data);
        }

        /// <summary>For somebody of our size, looked at this closely.</summary>
        public static NavMeshBuildSettings Settings(float voxel)
        {
            var s = NavMesh.GetSettingsByID(0);
            s.agentRadius = Radius;
            s.agentHeight = Height;
            s.agentClimb = Climb;
            s.agentSlope = Slope;
            s.overrideVoxelSize = true;
            s.voxelSize = voxel;
            return s;
        }

        public void Remove()
        {
            _on.Remove();
            if (_data != null) Object.Destroy(_data);
        }

        /// <summary>Can somebody walk from here to there, all the way?</summary>
        public static bool Joined(Vector3 from, Vector3 to)
        {
            NavMeshHit a, b;
            var way = new NavMeshPath();
            return NavMesh.SamplePosition(from, out a, 2f, NavMesh.AllAreas) && NavMesh.SamplePosition(to, out b, 2f, NavMesh.AllAreas)
                && NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, way) && way.status == NavMeshPathStatus.PathComplete;
        }
    }
}
