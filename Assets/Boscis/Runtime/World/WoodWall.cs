using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.AI;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// The only walls in Siege you can shoot down: boards nailed across doorways and put up around whatever the defenders are keeping.
    /// Windows get them too, and some doorways only have an empty frame. Every board is four pieces, and each piece that's hit is gone, for everybody.
    /// Defenders knock on a gap to nail a piece back in. The host puts them up and says what broke or came back (ActKind.Wreck, A 10 to 13).
    /// </summary>
    public class WoodWall : MonoBehaviour
    {
        const int Rows = 4, Most = 30, Halls = 12, Least = 16;
        public static readonly List<WoodWall> All = new List<WoodWall>();
        /// <summary>For the automatic playtest: how many pieces are gone.</summary>
        public static int Broken;
        /// <summary>Host: what to tell somebody who comes in later.</summary>
        public static readonly List<NetAct> Log = new List<NetAct>();

        /// <summary>Whole, one with a slit to look through, two-board fence with gaps; plus Frame: nothing in it yet.</summary>
        const int Whole = 0, Slit = 1, Slats = 2, Frame = 10;
        int _index, _columns, _style;
        uint _gone;
        float _wide, _high;
        Mesh _mesh;
        BoxCollider[] _solid;
        float[] _cut;
        public Vector3 Middle => transform.position + Vector3.up * _high * 0.5f;

        // ---------------------------------------------------------------- the host

        public static void Clear() { Log.Clear(); Send(new NetAct { Kind = ActKind.Wreck, A = 12 }); }

        /// <summary>Host: a wall here, facing along yaw, this wide and this high.</summary>
        public static void Raise(Vector3 at, float yaw, float wide, float high, int style = Whole)
            => Send(new NetAct { Kind = ActKind.Wreck, A = 10, P = Num.N(at), F = yaw, Q = new System.Numerics.Vector3(wide, high, style) });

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
                for (int i = 1; i < c.Length && up.Count < Halls; i++)
                {
                    Vector3 way = c[i] - c[i - 1];
                    float len = way.magnitude;
                    if (len < 0.4f || Mathf.Abs(way.y) > len * 0.2f) { walked += len; continue; } // not on the stairs
                    way /= len;
                    for (float s = 0.3f; s < len && up.Count < Halls; s += 0.5f)
                    {
                        if (walked + s < 7f || whole - walked - s < 2.5f) continue;
                        Vector3 p = c[i - 1] + way * s;
                        if (up.Exists(o => (o - p).sqrMagnitude < 20f)) continue;
                        Doorway(p, way, up, rng.Next(3));
                    }
                    walked += len;
                }
            }
            // Around the spot: three pieces of cover with gaps between them.
            Vector3 face = from - to;
            float turn = Mathf.Atan2(face.x, face.z) * Mathf.Rad2Deg;
            for (int i = -1; i <= 1; i++)
            {
                float yaw = turn + i * 72f;
                Vector3 p = to + Quaternion.Euler(0, yaw, 0) * Vector3.forward * 2.9f, q;
                if (!GameMap.NavPoint(p, 0.4f, out q) || Mathf.Abs(q.y - to.y) > 0.4f || up.Exists(o => (o - q).sqrMagnitude < 3f)) continue;
                NavMeshHit edge;
                if (NavMesh.FindClosestEdge(q, out edge, NavMesh.AllAreas) && edge.distance < 0.9f) continue;
                Raise(q, yaw, 1.9f, i == 0 ? 2.1f : 1.35f, i == 0 ? Slit : Whole);
                up.Add(q);
            }
        }

        /// <summary>Host: the rest of the place. Every doorway and window round about: most with boards, every third just a frame to fill in.</summary>
        public static void Around(Vector3 from, Vector3 to, System.Random rng)
        {
            var up = new List<Vector3>();
            foreach (var w in All) if (w != null) up.Add(w.transform.position);
            var path = new NavMeshPath();
            int n = 0;
            for (int tries = 0; tries < 40 && up.Count < Most; tries++)
            {
                float a = (float)rng.NextDouble() * 360f, d = 5f + (float)rng.NextDouble() * 20f;
                Vector3 q;
                if (!GameMap.NavPoint(to + Quaternion.Euler(0, a, 0) * Vector3.forward * d + Vector3.up * (rng.Next(3) - 1) * 3f, 2.5f, out q) || (q - from).sqrMagnitude < 64f) continue;
                if (NavMesh.CalculatePath(q, to, NavMesh.AllAreas, path))
                {
                    var c = path.corners;
                    for (int i = 1; i < c.Length && up.Count < Most; i++)
                    {
                        Vector3 way = c[i] - c[i - 1];
                        float len = way.magnitude;
                        if (len < 0.4f || Mathf.Abs(way.y) > len * 0.2f) continue;
                        way /= len;
                        for (float s = 0.3f; s < len && up.Count < Most; s += 0.6f)
                        {
                            Vector3 p = c[i - 1] + way * s;
                            if ((p - from).sqrMagnitude < 64f || (p - to).sqrMagnitude < 6f || up.Exists(o => (o - p).sqrMagnitude < 14f)) continue;
                            if (Doorway(p, way, up, n % 3 == 2 ? Frame + rng.Next(3) : rng.Next(3))) n++;
                        }
                    }
                }
                Windows(q + Vector3.up * 1.35f, rng, up);
            }
            // Out in the open there are hardly any doorways: barricades to run between, thicker the closer you get.
            for (int tries = 0; tries < 160 && up.Count < Least; tries++)
            {
                float a = (float)rng.NextDouble() * 360f, d = 3.5f + (float)rng.NextDouble() * (6f + tries * 0.06f);
                Vector3 q;
                NavMeshHit edge;
                if (!GameMap.NavPoint(to + Quaternion.Euler(0, a, 0) * Vector3.forward * d, 0.6f, out q) || Mathf.Abs(q.y - to.y) > 2.5f || (q - from).sqrMagnitude < 64f) continue;
                if (up.Exists(o => (o - q).sqrMagnitude < 9f) || NavMesh.FindClosestEdge(q, out edge, NavMesh.AllAreas) && edge.distance < 1.0f) continue;
                Vector3 look = q - to;
                float yaw = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg + rng.Next(-20, 21);
                bool tall = rng.Next(3) > 0;
                Raise(q, yaw, tall ? 2.4f : 1.8f, tall ? 2.1f : 1.3f, tall ? rng.Next(3) : Whole);
                up.Add(q);
            }
        }

        /// <summary>A hole in a wall you can see out of from here, with an edge on all four sides: that's a window.</summary>
        static void Windows(Vector3 eye, System.Random rng, List<Vector3> up)
        {
            const float Far = 7f;
            RaycastHit low, l, r, t, b;
            if (!Physics.Raycast(eye, Vector3.up, 6f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return; // you have to be inside
            for (int i = 0; i < 24 && up.Count < Most; i++)
            {
                Vector3 dir = Quaternion.Euler(0, i * 15f, 0) * Vector3.forward;
                if (!Physics.Raycast(eye + Vector3.down * 1.05f, dir, out low, Far, Layers.WorldMask, QueryTriggerInteraction.Ignore) || Mathf.Abs(low.normal.y) > 0.1f || Vector3.Dot(low.normal, -dir) < 0.75f) continue;
                if (Physics.Raycast(eye, dir, low.distance + 1.2f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                Vector3 p = eye + dir * low.distance - low.normal * 0.1f, side = Vector3.Cross(Vector3.up, -low.normal).normalized;
                if (!Physics.Raycast(p, side, out r, 2f, Layers.WorldMask, QueryTriggerInteraction.Ignore) || !Physics.Raycast(p, -side, out l, 2f, Layers.WorldMask, QueryTriggerInteraction.Ignore)
                    || !Physics.Raycast(p, Vector3.up, out t, 2f, Layers.WorldMask, QueryTriggerInteraction.Ignore) || !Physics.Raycast(p, Vector3.down, out b, 1.3f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                float wide = l.distance + r.distance, high = t.distance + b.distance;
                if (wide < 0.7f || wide > 3f || high < 0.6f || Mathf.Abs(Vector3.Dot(l.normal, side)) < 0.9f || Mathf.Abs(Vector3.Dot(r.normal, side)) < 0.9f) continue;
                Vector3 at = p + side * (r.distance - l.distance) * 0.5f + Vector3.down * b.distance;
                if (up.Exists(o => (o - at).sqrMagnitude < 5f)) continue;
                Raise(at, Quaternion.LookRotation(-low.normal).eulerAngles.y, wide, Mathf.Min(high, 3f), rng.Next(4) == 0 ? Frame : Slats - rng.Next(2));
                up.Add(at);
            }
        }

        /// <summary>Host: a defender knocks here. True if a board went back in.</summary>
        public static bool Nail(int wall, int piece, List<Actor> all)
        {
            if (wall < 0 || wall >= All.Count || All[wall] == null) return false;
            var w = All[wall];
            if (piece < 0 || piece >= w._solid.Length || (w._gone & 1u << piece) == 0) return false;
            Vector3 c, s;
            w.Piece(piece, out c, out s);
            Vector3 at = w.transform.TransformPoint(c);
            // Not through somebody.
            foreach (var a in all) if (a != null && a.Alive && (new Vector2(a.Body.x - at.x, a.Body.z - at.z).sqrMagnitude < 0.16f && Mathf.Abs(a.Body.y - 0.3f - at.y) < 0.75f)) return false;
            Send(new NetAct { Kind = ActKind.Wreck, A = 13, B = wall, S = (1u << piece).ToString(CultureInfo.InvariantCulture), P = Num.N(at) });
            return true;
        }

        /// <summary>The gap at this spot: which wall, which piece. A hand on it, or half a metre from a bot's nose.</summary>
        public static bool Gap(Vector3 at, float reach, out int wall, out int piece)
        {
            wall = piece = -1;
            for (int k = 0; k < All.Count; k++)
            {
                var w = All[k];
                if (w == null || w._gone == 0) continue;
                Vector3 p = w.transform.InverseTransformPoint(at), c, s;
                if (Mathf.Abs(p.z) > reach || Mathf.Abs(p.x) > w._wide * 0.5f + reach || p.y < -reach || p.y > w._high + reach) continue;
                float best = 9f;
                for (int i = 0; i < w._solid.Length; i++)
                {
                    if ((w._gone & 1u << i) == 0) continue;
                    w.Piece(i, out c, out s);
                    float d = new Vector2(Mathf.Max(0f, Mathf.Abs(p.x - c.x) - s.x * 0.5f), Mathf.Max(0f, Mathf.Abs(p.y - c.y) - s.y * 0.5f)).magnitude;
                    if (d < best && d < reach) { best = d; wall = k; piece = i; }
                }
                if (piece >= 0) return true;
            }
            return false;
        }

        static bool Doorway(Vector3 p, Vector3 way, List<Vector3> up, int style)
        {
            Vector3 mid = p + Vector3.up * 1.0f, side = Vector3.Cross(Vector3.up, way).normalized;
            RaycastHit l, r, top;
            const float Reach = 2.1f;
            if (!Physics.Raycast(mid, -side, out l, Reach, Layers.WorldMask, QueryTriggerInteraction.Ignore) || !Physics.Raycast(mid, side, out r, Reach, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return false;
            float wide = l.distance + r.distance;
            if (wide < 0.8f || wide > 3.2f || Mathf.Abs(Vector3.Dot(l.normal, side)) < 0.9f || Mathf.Abs(Vector3.Dot(r.normal, side)) < 0.9f) return false;
            float high = Physics.Raycast(mid, Vector3.up, out top, 2.2f, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? 1.0f + top.distance : 2.4f;
            if (high < 1.5f) return false;
            Vector3 at = p + side * (r.distance - l.distance) * 0.5f;
            Raise(at, Quaternion.LookRotation(way).eulerAngles.y, wide, Mathf.Min(high, 3f), style);
            up.Add(at);
            return true;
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
            if (Game.Instance.Playing != GameMode.Siege || GameMap.Loose == null) { if (a.A == 12) Waiting.Clear(); else if (Waiting.Count < 400) Waiting.Add(a); return; }
            if (a.A == 12)
            {
                foreach (var w in All) if (w != null) Destroy(w.gameObject);
                All.Clear();
                return;
            }
            if (a.A == 10) { Build(Num.U(a.P), a.F, a.Q.X, a.Q.Y, (int)a.Q.Z); return; }
            uint mask;
            if (a.B < 0 || a.B >= All.Count || All[a.B] == null || !uint.TryParse(a.S, NumberStyles.Integer, CultureInfo.InvariantCulture, out mask)) return;
            if (a.A == 13) All[a.B].Mend(mask, Num.U(a.P)); else All[a.B].Break(mask, Num.U(a.P));
        }

        static void Build(Vector3 at, float yaw, float wide, float high, int style)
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
            w._style = style % Frame;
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
                if (style >= Frame) { w._gone |= 1u << i; w._solid[i].enabled = false; }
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
            if (_style == Slats) size.x *= 0.72f;
            if (_style == Slit && r == 2) { float cut = (y1 - y0) * 0.42f; size.y -= cut; centre.y += cut * 0.5f; }
        }

        static readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>();
        static readonly List<Vector2> U = new List<Vector2>();
        static readonly List<Color> C = new List<Color>();
        static readonly List<int> T = new List<int>();

        void Redraw()
        {
            V.Clear(); N.Clear(); U.Clear(); C.Clear(); T.Clear();
            // The frame it's nailed to: that stays, so you see where boards can go.
            foreach (int k in new[] { -1, 1 }) Slab(new Vector3(k * (_wide * 0.5f - 0.03f), _high * 0.5f, 0), new Vector3(0.07f, _high, 0.11f), 0.6f, 0.2f);
            Slab(new Vector3(0, 0.03f, 0), new Vector3(_wide - 0.14f, 0.06f, 0.11f), 0.6f, 0.6f);
            Slab(new Vector3(0, _high - 0.035f, 0), new Vector3(_wide - 0.14f, 0.07f, 0.11f), 0.6f, 0.9f);
            for (int i = 0; i < _solid.Length; i++)
            {
                if ((_gone & 1u << i) != 0) continue;
                Vector3 c, s;
                Piece(i, out c, out s);
                float shade = (_style == Slats ? 0.66f : 0.78f) + (i / Rows * 37 % 5) * 0.055f;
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

        void Mend(uint mask, Vector3 at)
        {
            mask &= _gone;
            if (mask == 0) return;
            for (int i = 0; i < _solid.Length; i++) if ((mask & 1u << i) != 0) { _solid[i].enabled = true; Mended++; }
            _gone &= ~mask;
            Gore.Dust(at, transform.forward, 3);
            Sfx.Note(Sfx.Thud, at, 0.7f, Random.Range(1.3f, 1.6f));
            Sfx.Note(Sfx.Slam, at, 0.4f, Random.Range(1.5f, 1.8f));
            Redraw();
        }
        public static int Mended;

        void OnDestroy() { if (_mesh != null) Destroy(_mesh); }
    }
}
