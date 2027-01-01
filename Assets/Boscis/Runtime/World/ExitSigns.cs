using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Boscis
{
    /// <summary>
    /// Old green EXIT signs along the real way from where you start to the door: at every corner one that points round it, and one every so often on a long stretch.
    /// Under a ceiling they hang, outside they stand on a post.
    /// </summary>
    public static class ExitSigns
    {
        const float Apart = 13f, Least = 4.5f;

        /// <summary>For the playtest.</summary>
        public static int Count { get; private set; }

        /// <summary>The corners of the way to walk, or null when you can't walk there (the sea).</summary>
        public static List<Vector3> Way(Vector3 from, Vector3 to)
        {
            Vector3 a, b;
            if (!GameMap.NavPoint(from, 2f, out a) || !GameMap.NavPoint(to, 3f, out b)) return null;
            var way = new List<Vector3> { a };
            var path = new NavMeshPath();
            // A very long way comes in pieces.
            for (int k = 0; k < 6; k++)
            {
                Vector3 last = way[way.Count - 1];
                if (!NavMesh.CalculatePath(last, b, NavMesh.AllAreas, path) || path.corners.Length < 2) break;
                for (int i = 1; i < path.corners.Length; i++) way.Add(path.corners[i]);
                if (path.status == NavMeshPathStatus.PathComplete) return way;
                if ((way[way.Count - 1] - last).sqrMagnitude < 4f) break;
            }
            return (way[way.Count - 1] - b).sqrMagnitude < 25f ? way : null;
        }

        public static void Put(Transform parent, List<Vector3> way)
        {
            Count = 0;
            if (way == null) return;
            var last = way[0];
            for (int i = 1; i < way.Count; i++)
            {
                Vector3 leg = way[i] - way[i - 1];
                float long_ = new Vector2(leg.x, leg.z).magnitude;
                if (long_ < 0.3f) continue;
                Vector3 dir = new Vector3(leg.x, 0, leg.z) / long_;
                for (float s = Apart; s < long_ - Least; s += Apart)
                {
                    Vector3 p = way[i - 1] + leg * (s / long_);
                    if ((p - last).sqrMagnitude < Least * Least) continue;
                    Hang(parent, p, dir, 0f);
                    last = p;
                }
                if (i == way.Count - 1) break;
                Vector3 on = way[i + 1] - way[i];
                on.y = 0f;
                float turn = Vector3.SignedAngle(dir, on, Vector3.up);
                if (on.sqrMagnitude < 0.25f || (way[i] - last).sqrMagnitude < Least * Least && Mathf.Abs(turn) < 50f || (way[i] - last).sqrMagnitude < 2.5f) continue;
                Hang(parent, way[i], dir, turn);
                last = way[i];
            }
        }

        static void Hang(Transform parent, Vector3 at, Vector3 dir, float turn)
        {
            string model = turn > 28f ? "ExitRight" : turn < -28f ? "ExitLeft" : "ExitAhead";
            RaycastHit hit;
            bool roof = Physics.Raycast(at + Vector3.up * 1.2f, Vector3.up, out hit, 5f, Layers.WorldMask, QueryTriggerInteraction.Ignore);
            var go = new GameObject("ExitSign").transform;
            go.SetParent(parent, false);
            go.rotation = Quaternion.LookRotation(-dir);
            if (roof)
            {
                // Under a high ceiling it hangs on a longer rod: you have to see it without looking up.
                float drop = Mathf.Max(0f, hit.point.y - at.y - 3.1f);
                go.position = hit.point + Vector3.down * drop;
                if (drop > 0.05f) Make.Shape(PrimitiveType.Cylinder, go, "Rod", new Vector3(0, drop * 0.5f, 0), new Vector3(0.025f, drop * 0.5f, 0.025f), "Gunmetal", false);
            }
            else
            {
                Vector3 side = Vector3.Cross(Vector3.up, dir) * (turn > 0f ? -1f : 1f);
                Vector3 p = at + side * 0.9f;
                if (Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out hit, 4f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) p = hit.point;
                go.position = p + Vector3.up * 2.15f;
                Make.Model("ExitPost", go);
            }
            Make.Model(model, go);
            Layers.SetRecursive(go.gameObject, Layers.Actor);
            Count++;
        }
    }
}
