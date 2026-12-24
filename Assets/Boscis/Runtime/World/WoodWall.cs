using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.AI;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// The only walls in Siege you can shoot down: boards nailed across doorways and put up around whatever the defenders are keeping.
    /// Every board is four pieces, and each piece that's hit is gone, for everybody. The host puts them up and says what broke (ActKind.Wreck, A 10 to 12).
    /// </summary>
    public class WoodWall : MonoBehaviour
    {
        const int Rows = 4, Most = 8;
        public static readonly List<WoodWall> All = new List<WoodWall>();
        /// <summary>For the automatic playtest: how many pieces are gone.</summary>
        public static int Broken;
        /// <summary>Host: what to tell somebody who comes in later.</summary>
        public static readonly List<NetAct> Log = new List<NetAct>();

        int _index, _columns;
        uint _gone;
        float _wide, _high;
        Mesh _mesh;
        BoxCollider[] _solid;
        float[] _cut;
        public Vector3 Middle => transform.position + Vector3.up * _high * 0.5f;

        // ---------------------------------------------------------------- the host

        public static void Clear() { Log.Clear(); Send(new NetAct { Kind = ActKind.Wreck, A = 12 }); }

        /// <summary>Host: a wall here, facing along yaw, this wide and this high.</summary>
        public static void Raise(Vector3 at, float yaw, float wide, float high)
            => Send(new NetAct { Kind = ActKind.Wreck, A = 10, P = Num.N(at), F = yaw, Q = new System.Numerics.Vector3(wide, high, 0) });

        static void Send(NetAct a) { if (a.A != 12) Log.Add(a); Game.Instance.Emit(a); }

        /// <summary>Host: something goes through the boards here.</summary>
        public static void Hit(Vector3 at, float radius)
        {
            foreach (var w in All)
            {
                if (w == null || (w.Middle - at).sqrMagnitude > (w._wide + w._high + radius) * (w._wide + w._high + radius)) continue;
                uint mask = 0;
                int near = -1;
                float best = 0.16f;
                for (int i = 0; i < w._solid.Length; i++)
                {
                    if ((w._gone & 1u << i) != 0) continue;
                    float d = (w._solid[i].ClosestPoint(at) - at).magnitude;
                    if (d < radius * 0.75f) mask |= 1u << i;
                    if (d < best) { best = d; near = i; }
                }
                if (near >= 0) mask |= 1u << near;
                if (mask != 0) Send(new NetAct { Kind = ActKind.Wreck, A = 11, B = w._index, S = mask.ToString(CultureInfo.InvariantCulture), P = Num.N(at) });
            }
        }

        /// <summary>
        /// Host: boards in the narrow places on the way from here to there, and a few around the spot itself. Never in a wide open street.
        /// </summary>
        public static void Board(Vector3 from, Vector3 to, System.Random rng)
        {
            var path = new NavMeshPath();
            var up = new List<Vector3>();
            foreach (var w in All) if (w != null) up.Add(w.transform.position);
            if (NavMesh.CalculatePath(from, to, NavMesh.AllAreas, path))
            {
                var c = path.corners;
                float walked = 0f, whole = 0f;
                for (int i = 1; i < c.Length; i++) whole += (c[i] - c[i - 1]).magnitude;
                for (int i = 1; i < c.Length && up.Count < Most - 2; i++)
                {
                    Vector3 way = c[i] - c[i - 1];
                    float len = way.magnitude;
                    if (len < 0.4f || Mathf.Abs(way.y) > len * 0.2f) { walked += len; continue; } // not on the stairs
                    way /= len;
                    for (float s = 0.3f; s < len && up.Count < Most - 2; s += 0.5f)
                    {
                        if (walked + s < 7f || whole - walked - s < 2.5f) continue;
                        Vector3 p = c[i - 1] + way * s;
                        if (up.Exists(o => (o - p).sqrMagnitude < 20f)) continue;
                        Doorway(p, way, up);
                    }
                    walked += len;
                }
            }
            // Around the spot: three pieces of cover with gaps between them.
            Vector3 face = from - to;
            float turn = Mathf.Atan2(face.x, face.z) * Mathf.Rad2Deg;
            for (int i = -1; i <= 1 && up.Count < Most; i++)
            {
                float yaw = turn + i * 72f;
                Vector3 p = to + Quaternion.Euler(0, yaw, 0) * Vector3.forward * 2.9f, q;
                if (!GameMap.NavPoint(p, 0.4f, out q) || Mathf.Abs(q.y - to.y) > 0.4f || up.Exists(o => (o - q).sqrMagnitude < 3f)) continue;
                NavMeshHit edge;
                if (NavMesh.FindClosestEdge(q, out edge, NavMesh.AllAreas) && edge.distance < 0.9f) continue;
                Raise(q, yaw, 1.9f, i == 0 ? 2.1f : 1.35f);
                up.Add(q);
            }
        }

        static void Doorway(Vector3 p, Vector3 way, List<Vector3> up)
        {
            Vector3 mid = p + Vector3.up * 1.0f, side = Vector3.Cross(Vector3.up, way).normalized;
            RaycastHit l, r, top;
            const float Reach = 2.1f;
            if (!Physics.Raycast(mid, -side, out l, Reach, Layers.WorldMask, QueryTriggerInteraction.Ignore) || !Physics.Raycast(mid, side, out r, Reach, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return;
            float wide = l.distance + r.distance;
            if (wide < 0.8f || wide > 3.2f || Mathf.Abs(Vector3.Dot(l.normal, side)) < 0.9f || Mathf.Abs(Vector3.Dot(r.normal, side)) < 0.9f) return;
            float high = Physics.Raycast(mid, Vector3.up, out top, 2.2f, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? 1.0f + top.distance : 2.4f;
            if (high < 1.5f) return;
            Vector3 at = p + side * (r.distance - l.distance) * 0.5f;
            Raise(at, Quaternion.LookRotation(way).eulerAngles.y, wide, Mathf.Min(high, 3f));
            up.Add(at);
        }

        /// <summary>Host: a bot walks right through them, so that's what it does: with its shoulder.</summary>
        public static void Barge(Vector3 feet)
        {
            foreach (var w in All)
            {
                if (w == null || (w.transform.position - feet).sqrMagnitude > 9f) continue;
                Vector3 p = w.transform.InverseTransformPoint(feet);
                if (Mathf.Abs(p.z) < 0.55f && Mathf.Abs(p.x) < w._wide * 0.5f + 0.1f && Mathf.Abs(p.y) < 1f) { Hit(feet + Vector3.up * 0.45f, 0.62f); return; }
            }
        }

        // ---------------------------------------------------------------- everybody

        static readonly List<NetAct> Waiting = new List<NetAct>();
        /// <summary>A new map: whatever stood on the last one is gone with it.</summary>
        public static void Forget() { All.Clear(); Log.Clear(); }
        /// <summary>You just got here: what was already standing.</summary>
        public static void Arrive() { var list = Waiting.ToArray(); Waiting.Clear(); foreach (var a in list) Take(a); }

        public static void Take(NetAct a)
        {
            if (Game.Instance.Playing != GameMode.Siege || GameMap.Loose == null) { if (a.A == 12) Waiting.Clear(); else if (Waiting.Count < 200) Waiting.Add(a); return; }
            if (a.A == 12)
            {
                foreach (var w in All) if (w != null) Destroy(w.gameObject);
                All.Clear();
                return;
            }
            if (a.A == 10) { Build(Num.U(a.P), a.F, a.Q.X, a.Q.Y); return; }
            uint mask;
            if (a.B < 0 || a.B >= All.Count || All[a.B] == null || !uint.TryParse(a.S, NumberStyles.Integer, CultureInfo.InvariantCulture, out mask)) return;
            All[a.B].Break(mask, Num.U(a.P));
        }

        static void Build(Vector3 at, float yaw, float wide, float high)
        {
            if (All.Count >= Most * 2 || !(wide > 0.3f && wide < 6f && high > 0.5f && high < 5f)) return;
            var go = new GameObject("WoodWall") { layer = Layers.World };
            go.transform.SetParent(GameMap.Loose, false);
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            var w = go.AddComponent<WoodWall>();
            w._index = All.Count;
            All.Add(w);
            w._wide = wide;
            w._high = high;
            w._columns = Mathf.Clamp(Mathf.RoundToInt(wide / 0.28f), 3, 8);
            w._mesh = new Mesh { name = "WoodWall" };
            w._mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = w._mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = Palette.Mat("Plank");
            var rng = new System.Random(w._index * 131 + (int)(at.x * 10f));
            // No two boards break at the same height.
            w._cut = new float[w._columns * (Rows - 1)];
            for (int i = 0; i < w._cut.Length; i++) w._cut[i] = ((float)rng.NextDouble() - 0.5f) * high * 0.13f;
            w._solid = new BoxCollider[w._columns * Rows];
            for (int i = 0; i < w._solid.Length; i++)
            {
                Vector3 c, s;
                w.Piece(i, out c, out s);
                var one = new GameObject("Board") { layer = Layers.World };
                one.transform.SetParent(go.transform, false);
                one.transform.localPosition = c;
                w._solid[i] = one.AddComponent<BoxCollider>();
                w._solid[i].size = s;
            }
            w.Redraw();
        }

        float Edge(int column, int row) => row <= 0 ? 0f : row >= Rows ? _high : _high * row / Rows + _cut[column * (Rows - 1) + row - 1];

        void Piece(int i, out Vector3 centre, out Vector3 size)
        {
            int c = i / Rows, r = i % Rows;
            float w = _wide / _columns, y0 = Edge(c, r), y1 = Edge(c, r + 1);
            centre = new Vector3(-_wide * 0.5f + (c + 0.5f) * w, (y0 + y1) * 0.5f, c % 2 * 0.012f);
            size = new Vector3(w - 0.012f, y1 - y0, 0.05f);
        }

        static readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>();
        static readonly List<Vector2> U = new List<Vector2>();
        static readonly List<Color> C = new List<Color>();
        static readonly List<int> T = new List<int>();

        void Redraw()
        {
            V.Clear(); N.Clear(); U.Clear(); C.Clear(); T.Clear();
            for (int i = 0; i < _solid.Length; i++)
            {
                if ((_gone & 1u << i) != 0) continue;
                Vector3 c, s;
                Piece(i, out c, out s);
                float shade = 0.78f + (i / Rows * 37 % 5) * 0.055f;
                Slab(c, s, shade, i / Rows * 0.37f);
                // Two boards across, on both sides, holding it together.
                int r = i % Rows;
                if (r == 0 || r == 2) foreach (int z in new[] { -1, 1 }) Slab(new Vector3(c.x, _high * (r == 0 ? 0.17f : 0.68f), z * 0.045f), new Vector3(s.x + 0.012f, 0.13f, 0.035f), shade * 0.8f, 0.6f);
            }
            _mesh.Clear();
            _mesh.SetVertices(V);
            _mesh.SetNormals(N);
            _mesh.SetUVs(0, U);
            _mesh.SetColors(C);
            _mesh.SetTriangles(T, 0);
            _mesh.RecalculateBounds();
            _mesh.RecalculateTangents();
        }

        static readonly Vector3[] Sides = { Vector3.forward, Vector3.back, Vector3.left, Vector3.right, Vector3.up, Vector3.down };
        static void Slab(Vector3 c, Vector3 s, float shade, float off)
        {
            foreach (var n in Sides)
            {
                Vector3 up = Mathf.Abs(n.y) > 0.5f ? Vector3.forward : Vector3.up, side = Vector3.Cross(up, n);
                int b = V.Count;
                Vector3 h = s * 0.5f;
                float w = Mathf.Abs(Vector3.Dot(side, h)), t = Mathf.Abs(Vector3.Dot(up, h));
                Vector3 m = c + Vector3.Scale(n, h);
                for (int k = 0; k < 4; k++)
                {
                    float x = k == 0 || k == 3 ? -w : w, y = k < 2 ? -t : t;
                    V.Add(m + side * x + up * y);
                    N.Add(n);
                    U.Add(new Vector2(x + off, y + m.y));
                    C.Add(new Color(shade, shade, shade, 1f));
                }
                T.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
            }
        }

        void Break(uint mask, Vector3 at)
        {
            mask &= ~_gone;
            if (mask == 0) return;
            int thrown = 0;
            for (int i = 0; i < _solid.Length; i++)
            {
                if ((mask & 1u << i) == 0) continue;
                Broken++;
                Vector3 c, s;
                Piece(i, out c, out s);
                _solid[i].enabled = false;
                if (thrown++ > 5 || GameMap.Loose == null) continue;
                Vector3 p = transform.TransformPoint(c);
                foreach (int half in new[] { -1, 1 })
                {
                    var bit = Make.Box(GameMap.Loose, "Splinter", Vector3.zero, Random.value < 0.5f ? new Vector3(0.2f, 0.3f, 0.04f) : new Vector3(0.1f, 0.26f, 0.04f), "Plank", 0f, false);
                    bit.layer = Layers.Actor;
                    bit.transform.SetPositionAndRotation(p + Vector3.up * half * s.y * 0.25f, transform.rotation * Quaternion.Euler(0, 0, Random.Range(-9f, 9f)));
                    Lump.Toss(bit, (p - at) * 3f + transform.forward * Random.Range(-1.6f, 1.6f) + Vector3.up * Random.Range(0.3f, 1.8f), Inside.Stone);
                }
            }
            _gone |= mask;
            Gore.Dust(at, transform.forward, 8);
            Sfx.Play(Sfx.Rip, at, 0.55f);
            Sfx.Play(Sfx.Thud, at, 0.5f);
            Redraw();
        }

        void OnDestroy() { if (_mesh != null) Destroy(_mesh); }
    }
}
