using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// Sandbox, when the lobby voted for it: buildings break. A shot takes an uneven bite out of a wall, and a house that lost too much
    /// of its ground floor comes down in pieces. The host says where and with which number (<see cref="ActKind.Wreck"/>); everybody works out the same thing from that.
    /// Made for Quest 2: only what was hit is looked at, and falling pieces are one mesh per material, moved by the graphics chip (_FALL in Surface.shader).
    /// </summary>
    public sealed class Wrecks : MonoBehaviour
    {
        /// <summary>A corner of a triangle with everything the picture needs.</summary>
        public struct Corner { public Vector3 P, N; public Color32 C; public Vector2 U; public Vector4 L; }

        /// <summary>A flat piece with up to a dozen corners. Cut[i]: the edge from corner i to the next is a break.</summary>
        sealed class Poly { public Corner[] V; public bool[] Cut; public int Mat; }

        /// <summary>Something you see: first a stretch of one of the big meshes (Stills), and a mesh of its own once it's damaged.</summary>
        sealed class Part
        {
            public Stills.Piece From;
            public Transform Owner;
            public Bounds Box;
            public Material Mat;
            public List<Corner> T;
            public GameObject Go;
            public int Layer;
            public bool Shadow, Gone, Inner;
        }

        /// <summary>Something you can touch, in pieces of 8 metres once it's damaged: a new hole only asks for the pieces next to it.</summary>
        sealed class Body
        {
            public int Id;
            public Collider Col;
            public Transform T;
            public Bounds Box;
            public bool Gone, Open;
            public int Fixed = -1;
            public float Thick, Lost;
            public readonly List<Cell> Cells = new List<Cell>();
        }

        sealed class Cell { public List<Corner> T = new List<Corner>(); public MeshCollider Col; public Bounds Box; }

        /// <summary>Everything of one material that falls together.</summary>
        sealed class Heap
        {
            public Material Mat;
            public readonly List<Corner> C = new List<Corner>();
            public readonly List<Vector4> A = new List<Vector4>(), B = new List<Vector4>(), S = new List<Vector4>();
        }

        public static Wrecks Now;
        /// <summary>What the host said before our map was there.</summary>
        static readonly List<NetAct> Waiting = new List<NetAct>();
        /// <summary>For the automatic playtest: bites taken, houses down, and the longest it took in one picture (ms).</summary>
        public static int Bites, Downs;
        public static float Worst;

        const float CellSize = 8f;
        /// <summary>Bites this big come from the bomber.</summary>
        const float BombSize = 4.2f;
        readonly List<Part> _parts = new List<Part>();
        readonly List<Body> _bodies = new List<Body>();
        readonly List<Renderer> _loose = new List<Renderer>();
        readonly Dictionary<Collider, Body> _byCollider = new Dictionary<Collider, Body>();
        readonly Queue<NetAct> _todo = new Queue<NetAct>();
        /// <summary>Host: everything so far, for whoever comes in later.</summary>
        public readonly List<NetAct> Log = new List<NetAct>();
        readonly HashSet<int> _told = new HashSet<int>();
        GameMap _map;
        Transform _root, _geo;
        bool _busy;
        int _rubble;
        readonly Queue<GameObject> _piles = new Queue<GameObject>();
        static Material _inside;

        // ------------------------------------------------------------ setting up

        /// <summary>After the map was poured together (with Stills.Keep on).</summary>
        public static void Create(GameMap map, Transform geo)
        {
            var w = map.gameObject.AddComponent<Wrecks>();
            w._map = map;
            w._geo = geo;
            w._root = new GameObject("Wrecks").transform;
            w._root.SetParent(map.transform, false);
            w._root.position = Vector3.zero;
            w._root.rotation = Quaternion.identity;
            Bites = Downs = 0;
            Worst = 0f;
            var seen = new HashSet<Renderer>();
            var with = new HashSet<Transform>();
            foreach (var p in Stills.Kept)
            {
                w._parts.Add(new Part { From = p, Owner = p.Source.transform, Box = p.Box, Mat = p.Look, Layer = p.Layer, Shadow = p.Shadow });
                seen.Add(p.Source);
                for (var t = p.Source.transform; t != null && t != geo; t = t.parent) with.Add(t);
            }
            foreach (var c in geo.GetComponentsInChildren<Collider>())
            {
                if (c.isTrigger || !c.enabled || c.gameObject.layer != Layers.World || !with.Contains(c.transform)) continue;
                var b = new Body { Id = w._bodies.Count, Col = c, T = c.transform, Box = c.bounds };
                w._bodies.Add(b);
                w._byCollider[c] = b;
            }
            foreach (var r in geo.GetComponentsInChildren<Renderer>()) if (r.enabled && !seen.Contains(r) && r.bounds.size.magnitude < 14f) w._loose.Add(r);
            Now = w;
            foreach (var a in Waiting) w._todo.Enqueue(a);
            Waiting.Clear();
        }

        void OnDestroy() { if (Now == this) Now = null; }

        /// <summary>A new map: what the last one looked like doesn't matter any more.</summary>
        public static void Forget() { Waiting.Clear(); }

        /// <summary>Everybody: the host says something broke.</summary>
        public static void Take(NetAct a)
        {
            if (Now == null) { if (Waiting.Count < 600) Waiting.Add(a); return; }
            Now._todo.Enqueue(a);
        }

        // ------------------------------------------------------------ the host

        float _next;
        int _seed;

        /// <summary>For the automatic playtest: the nearest thing that looks like a house.</summary>
        public Bounds? House(Vector3 from)
        {
            Bounds? best = null;
            foreach (var b in _bodies)
            {
                float area = b.Box.size.x * b.Box.size.z;
                if (b.Gone || area < 30f || area > 260f || b.Box.size.y < 3f || IsGround(b)) continue;
                if (!best.HasValue || (b.Box.center - from).sqrMagnitude < (best.Value.center - from).sqrMagnitude) best = b.Box;
            }
            return best;
        }

        /// <summary>Host: something hits the map here. Small bites can't come faster than the headset can chew.</summary>
        public void Hit(Vector3 at, Vector3 way, float radius)
        {
            bool big = radius > 1f;
            if (!big && (Time.time < _next || _todo.Count > 6 || Log.Count > 420) || Log.Count > 520) return;
            if (!big) _next = Time.time + 0.09f;
            Send(new NetAct { Kind = ActKind.Wreck, A = 0, B = ++_seed * 7919 % 30011, P = Num.N(at), Q = Num.N(way), F = radius });
        }

        void Send(NetAct a)
        {
            var old = a;
            old.A += 2; // for whoever comes later: how it ended, not how it fell
            Log.Add(old);
            Game.Instance.Emit(a);
        }

        // ------------------------------------------------------------ work

        void Update()
        {
            if (_busy || _todo.Count == 0) return;
            StartCoroutine(Work(_todo.Dequeue()));
        }

        IEnumerator Work(NetAct a)
        {
            _busy = true;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            IEnumerator job = (a.A & 1) == 0 ? Bite(Num.U(a.P), Num.U(a.Q), a.F, a.B, (a.A & 2) != 0) : Down(a.B, Num.U(a.P), (a.A & 2) != 0);
            while (true)
            {
                clock.Reset();
                clock.Start();
                bool more = job.MoveNext();
                Worst = Mathf.Max(Worst, (float)clock.Elapsed.TotalMilliseconds);
                if (!more) break;
                yield return null;
            }
            _busy = false;
        }

        /// <summary>Takes an uneven bite out of everything round this point.</summary>
        IEnumerator Bite(Vector3 at, Vector3 way, float r, int seed, bool old)
        {
            var dice = new System.Random(seed);
            if (way.sqrMagnitude > 0.01f) at += way.normalized * r * 0.25f;
            var planes = Rock(at, r, dice);
            var fell = new List<Poly>();
            var mats = new List<Material>();
            var clumps = new List<Body>();
            var hit = new List<Body>();
            foreach (var b in _bodies)
            {
                if (b.Gone || b.Box.SqrDistance(at) > r * r || IsGround(b) || !Touches(b, at, r)) continue;
                hit.Add(b);
            }
            if (hit.Count == 0) yield break;
            foreach (var b in hit)
            {
                if (b.Gone) continue;
                if (Largest(b.Box) < 2.4f) { clumps.Add(b); continue; }
                Open(b);
                foreach (var c in b.Cells)
                {
                    if (c.T.Count == 0 || c.Box.SqrDistance(at) > r * r) continue;
                    var gone = new List<Poly>();
                    var keep = new List<Corner>(c.T.Count);
                    Carve(c.T, at, r, planes, keep, gone, 0);
                    if (gone.Count == 0) continue;
                    c.T = keep;
                    Solid(b, c);
                    var rim = new List<Corner>();
                    foreach (var p in gone)
                    {
                        if (Mathf.Abs(p.V[0].N.y) < 0.5f && p.V[0].P.y < b.Box.min.y + 6f) b.Lost += Area(p);
                        Rim(p, b.Thick, at, rim, 150);
                    }
                    if (rim.Count > 0) Show(new Part { Owner = b.T, Mat = Inside, T = rim, Layer = Layers.Still, Inner = true });
                }
            }
            yield return null;
            int count = _parts.Count;
            for (int i = 0; i < count; i++)
            {
                var p = _parts[i];
                if (p.Gone || p.Box.SqrDistance(at) > r * r || !Belongs(p, hit)) continue;
                Own(p);
                var keep = new List<Corner>(p.T.Count);
                var gone = new List<Poly>();
                Carve(p.T, at, r, planes, keep, gone, mats.Count);
                if (gone.Count == 0) continue;
                p.T = keep;
                Show(p);
                if (p.Inner) continue;
                mats.Add(p.Mat);
                fell.AddRange(gone);
            }
            foreach (var l in _loose) if (l != null && l.enabled && (l.bounds.center - at).sqrMagnitude < r * r) l.enabled = false;
            Gore.Wipe(new Bounds(at, Vector3.one * r * 2f));
            Bites++;
            if (!old)
            {
                Gore.Dust(at, way.sqrMagnitude > 0.01f ? -way : Vector3.up, r > 1f ? 40 : 12);
                Sfx.Play(r > 1f ? Sfx.Rumble : Sfx.RockBreak, at, r > 1f ? 1f : 0.6f);
                if (r > 1f) Sfx.Play(Sfx.RockBreak, at);
                yield return null;
                var pieces = new List<List<Poly>>();
                Shatter(fell, Mathf.Clamp(r * 0.62f, 0.22f, 1.7f), dice, pieces, 0);
                Drop(pieces, mats, at, way, r, 0.12f + r * 0.05f, dice, false, null, false);
            }
            foreach (var b in clumps)
            {
                if (b.Gone) continue;
                var job = Collapse(b, at, old, dice);
                while (job.MoveNext()) yield return null;
            }
            // Too much of the ground floor gone? The host decides, so it comes down for everybody.
            if (Game.Instance != null && Game.Instance.IsHost && !old && !_map.Stands)
                foreach (var b in hit)
                {
                    if (b.Gone || !b.Open || _told.Contains(b.Id)) continue;
                    float around = 2f * (b.Box.size.x + b.Box.size.z) * Mathf.Min(3.4f, b.Box.size.y);
                    // A bomb shakes the whole house, wherever it lands (from a plane that's the roof): a normal house goes at once, a big block takes a few.
                    if (r >= BombSize) b.Lost += around * 0.24f * Mathf.Min(1f, 170f / Mathf.Max(1f, b.Box.size.x * b.Box.size.z));
                    if (b.Lost < around * 0.24f - 0.001f) continue;
                    _told.Add(b.Id);
                    Send(new NetAct { Kind = ActKind.Wreck, A = 1, B = b.Id, P = Num.N(at) });
                }
        }

        IEnumerator Down(int id, Vector3 at, bool old)
        {
            if (id < 0 || id >= _bodies.Count || _bodies[id].Gone) yield break;
            var b = _bodies[id];
            if (!old)
            {
                // It creaks before it goes.
                Sfx.Play(Sfx.Rumble, b.Box.center, 1f);
                for (int i = 0; i < 5; i++) Gore.Dust(On(b.Box, i), Vector3.up, 14);
            }
            Downs++;
            var job = Collapse(b, at, old, new System.Random(id * 31 + 5));
            while (job.MoveNext()) yield return null;
        }

        static Vector3 On(Bounds b, int i) => new Vector3(i % 2 == 0 ? b.min.x : b.max.x, b.min.y + 0.5f + b.size.y * 0.15f * i, Mathf.Lerp(b.min.z, b.max.z, i * 0.23f));

        /// <summary>All of it comes down, with whatever stood or hung on it.</summary>
        IEnumerator Collapse(Body first, Vector3 at, bool old, System.Random dice)
        {
            var clump = Clump(first);
            Bounds box = first.Box;
            bool small = Largest(box) < 2.4f;
            var all = new List<Body>();
            foreach (var b in _bodies)
            {
                if (b.Gone) continue;
                bool own = b == first || b.T.IsChildOf(clump);
                // On the roof, however high: chimneys, tanks, signs, a clock tower.
                bool on = !small && b != first && b.Box.min.y > first.Box.min.y + 1.5f && b.Box.size.x * b.Box.size.z < first.Box.size.x * first.Box.size.z && Within(first.Box, new Vector3(b.Box.center.x, b.Box.min.y, b.Box.center.z), 0.3f, 5f) && !IsGround(b);
                if (!own && !on) continue;
                all.Add(b);
                if (own) box.Encapsulate(b.Box);
            }
            var fell = new List<Poly>();
            var mats = new List<Material>();
            foreach (var p in _parts)
            {
                if (p.Gone) continue;
                bool mine = Belongs(p, all);
                if (!mine && p.From != null && !small && Within(box, p.Box.center, 0.35f, 0.6f) && Largest(p.Box) < Largest(box) && !Held(p)) mine = true;
                if (!mine) continue;
                Own(p);
                if (!p.Inner)
                {
                    for (int i = 0; i + 2 < p.T.Count; i += 3) fell.Add(new Poly { V = new[] { p.T[i], p.T[i + 1], p.T[i + 2] }, Cut = new bool[3], Mat = mats.Count });
                    mats.Add(p.Mat);
                }
                p.Gone = true;
                p.T = null;
                if (p.Go != null) Destroy(p.Go);
            }
            foreach (var b in all)
            {
                b.Gone = true;
                if (b.Col != null) b.Col.enabled = false;
                foreach (var c in b.Cells) if (c.Col != null) Destroy(c.Col.gameObject);
                b.Cells.Clear();
            }
            foreach (var l in _loose) if (l != null && l.enabled && Within(box, l.bounds.center, 0.6f, 1f)) l.enabled = false;
            // What was on its walls and its roof (not on the ground under it).
            var marks = new Bounds(box.center + Vector3.up * 0.7f, box.size + new Vector3(1f, 0.6f, 1f));
            Gore.Wipe(marks);
            yield return null;
            float area = 0f;
            foreach (var p in fell) area += Area(p);
            var pieces = new List<List<Poly>>();
            float size = small ? Mathf.Max(0.25f, Largest(box) * 0.36f) : Mathf.Clamp(Mathf.Sqrt(area / 260f) * 1.35f, 1.3f, 3.6f);
            // Big ones take a few pictures to break up: nobody sees that, it only starts falling when it's done.
            var open = new Stack<List<Poly>>();
            open.Push(fell);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            while (open.Count > 0)
            {
                var next = open.Pop();
                List<Poly> a, b;
                if (!Halve(next, size, dice, out a, out b)) { if (next.Count > 0) pieces.Add(next); continue; }
                open.Push(a);
                open.Push(b);
                if (clock.ElapsedMilliseconds > 5) { yield return null; clock.Reset(); clock.Start(); }
            }
            yield return null;
            float last = Drop(pieces, mats, at, Vector3.zero, small ? 1f : 3f, small ? 0.05f : 0.24f, dice, !small, box, old);
            if (old) yield break;
            Sfx.Play(small ? Sfx.RockBreak : Sfx.Boom, box.center, small ? 0.7f : 0.8f);
            if (!small) StartCoroutine(Thunder(box, last));
        }

        /// <summary>Dust and noise while it falls.</summary>
        IEnumerator Thunder(Bounds box, float last)
        {
            Fx.Quake(box.center, 6f);
            bool hurt = false;
            for (int i = 0; i < 9; i++)
            {
                Vector3 p = new Vector3(Random.Range(box.min.x, box.max.x), box.min.y + 0.4f, Random.Range(box.min.z, box.max.z));
                Gore.Dust(p, Vector3.up, 26);
                Blast.Cloud(p, Mathf.Clamp(Largest(box) * 0.16f, 1.2f, 3.4f));
                if (i % 2 == 0) Sfx.Play(i % 4 == 0 ? Sfx.Slam : Sfx.RockBreak, p, 0.9f);
                yield return new WaitForSeconds(last / 9f);
                if (hurt || i < 3 || Game.Instance == null || Game.Instance.Mode == null) continue;
                hurt = true;
                Game.Instance.Mode.Buried(box);
            }
        }

        // ------------------------------------------------------------ what belongs to what

        static float Largest(Bounds b) => Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
        static bool Within(Bounds b, Vector3 p, float side, float up) => p.x > b.min.x - side && p.x < b.max.x + side && p.z > b.min.z - side && p.z < b.max.z + side && p.y > b.min.y - 0.1f && p.y < b.max.y + up;

        bool Belongs(Part p, List<Body> to)
        {
            foreach (var b in to) if (p.Owner == b.T || p.Owner.IsChildOf(b.T)) return true;
            if (p.Inner) return false;
            // A trim without a hitbox of its own goes with what it's stuck to.
            return !Held(p) && NearAny(p, to);
        }

        static bool NearAny(Part p, List<Body> to) { foreach (var b in to) if (Largest(p.Box) <= Largest(b.Box) + 0.5f && Within(b.Box, p.Box.center, 0.35f, 0.4f)) return true; return false; }

        /// <summary>Does it have a hitbox of its own, or hang on something that has?</summary>
        bool Held(Part p)
        {
            for (var t = p.Owner; t != null && t != _map.transform; t = t.parent) { var c = t.GetComponent<Collider>(); if (c != null && !c.isTrigger) return true; }
            return false;
        }

        /// <summary>A bench is several parts: as much of its family as still makes one small thing.</summary>
        Transform Clump(Body b)
        {
            if (Largest(b.Box) >= 2.4f) return b.T;
            var t = b.T;
            while (t.parent != null && t.parent != _geo && t.parent != _map.transform)
            {
                Bounds box = b.Box;
                foreach (var p in _parts) if (!p.Gone && p.Owner.IsChildOf(t.parent)) box.Encapsulate(p.Box);
                if (Largest(box) > 3.2f) break;
                t = t.parent;
            }
            return t;
        }

        /// <summary>Roads, lawns and floors stay: you need something to stand on.</summary>
        bool IsGround(Body b)
        {
            if (b.Fixed >= 0) return b.Fixed == 1;
            b.Fixed = 0;
            if (b.T.name == "Land") b.Fixed = 1;
            else if (_map.Loops) return false;
            else if (b.Box.size.x * b.Box.size.z > 25f)
            {
                if (b.Box.size.y < 0.9f)
                {
                    RaycastHit hit;
                    if (!Physics.Raycast(new Vector3(b.Box.center.x, b.Box.min.y - 0.03f, b.Box.center.z), Vector3.down, out hit, 40f, Layers.WorldMask, QueryTriggerInteraction.Ignore) || hit.distance < 1f) b.Fixed = 1;
                }
                else if (b.Col is MeshCollider)
                {
                    float up = 0f, sum = 0f;
                    var t = Triangles(b);
                    for (int i = 0; i + 2 < t.Count; i += 3) { Vector3 n = Vector3.Cross(t[i + 1].P - t[i].P, t[i + 2].P - t[i].P); sum += n.magnitude; if (n.y > n.magnitude * 0.75f) up += n.magnitude; }
                    if (sum <= 0f || up > sum * 0.8f) b.Fixed = 1;
                }
            }
            return b.Fixed == 1;
        }

        static readonly Collider[] Round = new Collider[96];
        readonly HashSet<Collider> _round = new HashSet<Collider>();

        bool Touches(Body b, Vector3 at, float r)
        {
            if (b.Open) return true;
            if (b.Col == null || !b.Col.enabled) return false;
            _round.Clear();
            int n = Physics.OverlapSphereNonAlloc(at, r, Round, Layers.WorldMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (Round[i] == b.Col) return true;
            return false;
        }

        // ------------------------------------------------------------ taking things over

        /// <summary>From now on this has a mesh of its own instead of a stretch of the big one.</summary>
        void Own(Part p)
        {
            if (p.T != null) return;
            p.T = new List<Corner>(p.From.Count);
            p.From.Copy(p.T);
            p.From.Blank();
        }

        static List<Corner> Triangles(Body b)
        {
            var o = new List<Corner>();
            var m = b.T.localToWorldMatrix;
            var box = b.Col as BoxCollider;
            var mc = b.Col as MeshCollider;
            if (mc != null && mc.sharedMesh != null && mc.sharedMesh.isReadable)
            {
                var v = mc.sharedMesh.vertices;
                var t = mc.sharedMesh.triangles;
                bool flip = m.determinant < 0f;
                for (int i = 0; i + 2 < t.Length; i += 3) Tri(o, m.MultiplyPoint3x4(v[t[i]]), m.MultiplyPoint3x4(v[t[flip ? i + 2 : i + 1]]), m.MultiplyPoint3x4(v[t[flip ? i + 1 : i + 2]]));
                return o;
            }
            Vector3 c = box != null ? box.center : b.T.InverseTransformPoint(b.Box.center), s = (box != null ? box.size : Vector3.zero) * 0.5f;
            if (box == null) { m = Matrix4x4.identity; c = b.Box.center; s = b.Box.extents; }
            for (int axis = 0; axis < 3; axis++)
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 n = Vector3.zero, u = Vector3.zero, w;
                    n[axis] = side;
                    u[(axis + 1) % 3] = 1f;
                    w = Vector3.Cross(n, u);
                    Vector3 mid = c + Vector3.Scale(n, s), a = Vector3.Scale(u, s), d = Vector3.Scale(w, s);
                    Vector3 p0 = m.MultiplyPoint3x4(mid - a - d), p1 = m.MultiplyPoint3x4(mid + a - d), p2 = m.MultiplyPoint3x4(mid + a + d), p3 = m.MultiplyPoint3x4(mid - a + d);
                    // Outside is where the normal points, whichever way the box is mirrored.
                    if (Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), m.MultiplyVector(n)) > 0f) { Tri(o, p0, p1, p2); Tri(o, p0, p2, p3); }
                    else { Tri(o, p0, p2, p1); Tri(o, p0, p3, p2); }
                }
            return o;
        }

        static void Tri(List<Corner> o, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-10f) return;
            n.Normalize();
            var k = new Corner { P = a, N = n };
            o.Add(k);
            k.P = b;
            o.Add(k);
            k.P = c;
            o.Add(k);
        }

        void Open(Body b)
        {
            if (b.Open) return;
            b.Open = true;
            var t = Triangles(b);
            float thin = Mathf.Min(b.Box.size.x, Mathf.Min(b.Box.size.y, b.Box.size.z));
            var box = b.Col as BoxCollider;
            if (box != null) { Vector3 s = Vector3.Scale(box.size, b.T.lossyScale); thin = Mathf.Min(Mathf.Abs(s.x), Mathf.Min(Mathf.Abs(s.y), Mathf.Abs(s.z))); }
            b.Thick = Mathf.Min(0.24f, thin * 0.5f);
            var cells = new Dictionary<Vector3Int, Cell>();
            for (int i = 0; i + 2 < t.Count; i += 3)
            {
                Vector3 c = (t[i].P + t[i + 1].P + t[i + 2].P) / 3f;
                var at = new Vector3Int(Mathf.FloorToInt(c.x / CellSize), Mathf.FloorToInt(c.y / CellSize), Mathf.FloorToInt(c.z / CellSize));
                Cell cell;
                if (!cells.TryGetValue(at, out cell)) { cells[at] = cell = new Cell(); b.Cells.Add(cell); }
                cell.T.Add(t[i]);
                cell.T.Add(t[i + 1]);
                cell.T.Add(t[i + 2]);
            }
            foreach (var c in b.Cells)
            {
                Solid(b, c);
                if (thin < 0.7f) continue;
                // It was only ever meant to be seen from outside: give it an inside.
                var dark = new List<Corner>(c.T.Count);
                for (int i = 0; i + 2 < c.T.Count; i += 3) { dark.Add(Dark(c.T[i], 105)); dark.Add(Dark(c.T[i + 2], 105)); dark.Add(Dark(c.T[i + 1], 105)); }
                Show(new Part { Owner = b.T, Mat = Inside, T = dark, Layer = Layers.Still, Inner = true });
            }
            b.Col.enabled = false;
        }

        static Corner Dark(Corner k, byte tone) => new Corner { P = k.P, N = -k.N, C = new Color32(tone, tone, tone, 255), U = Flat(k.P, k.N) };
        static Vector2 Flat(Vector3 p, Vector3 n) => Mathf.Abs(n.y) > 0.6f ? new Vector2(p.x, p.z) : Mathf.Abs(n.x) > Mathf.Abs(n.z) ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y);
        static Material Inside => _inside != null ? _inside : (_inside = Palette.Still(Palette.Mat("Concrete")));

        void Solid(Body b, Cell c)
        {
            if (c.Col == null)
            {
                var go = new GameObject("Broken " + b.T.name) { layer = Layers.World };
                go.transform.SetParent(_root, false);
                c.Col = go.AddComponent<MeshCollider>();
                c.Col.cookingOptions = MeshColliderCookingOptions.UseFastMidphase;
            }
            if (c.Col.sharedMesh != null) Destroy(c.Col.sharedMesh);
            if (c.T.Count < 3) { c.Col.sharedMesh = null; c.Col.enabled = false; return; }
            var m = Raw(c.T);
            c.Box = m.bounds;
            c.Col.sharedMesh = m;
        }

        static readonly List<Vector3> Vs = new List<Vector3>(), Ns = new List<Vector3>();
        static readonly List<Color32> Cs = new List<Color32>();
        static readonly List<Vector2> Us = new List<Vector2>();
        static readonly List<Vector4> Ls = new List<Vector4>();
        static readonly List<int> Ts = new List<int>();

        static Mesh Raw(List<Corner> t)
        {
            Vs.Clear();
            Ts.Clear();
            for (int i = 0; i < t.Count; i++) { Vs.Add(t[i].P); Ts.Add(i); }
            var m = new Mesh { name = "Broken", indexFormat = t.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            m.SetVertices(Vs);
            m.SetTriangles(Ts, 0);
            m.RecalculateBounds();
            return m;
        }

        static Mesh Picture(List<Corner> t)
        {
            var m = Raw(t);
            Ns.Clear(); Cs.Clear(); Us.Clear(); Ls.Clear();
            foreach (var k in t) { Ns.Add(k.N); Cs.Add(k.C); Us.Add(k.U); Ls.Add(k.L); }
            m.SetNormals(Ns);
            m.SetColors(Cs);
            m.SetUVs(0, Us);
            m.SetUVs(1, Ls);
            return m;
        }

        void Show(Part p)
        {
            if (p.Go == null)
            {
                p.Go = new GameObject("Broken " + p.Mat.name) { layer = p.Layer };
                p.Go.transform.SetParent(_root, false);
                p.Go.AddComponent<MeshFilter>();
                p.Go.AddComponent<OwnMesh>();
                Look(p.Go.AddComponent<MeshRenderer>(), p.Mat, p.Shadow);
                if (p.From == null) _parts.Add(p);
            }
            var f = p.Go.GetComponent<MeshFilter>();
            if (f.sharedMesh != null) Destroy(f.sharedMesh);
            f.sharedMesh = null;
            if (p.T.Count == 0) { p.Gone = true; Destroy(p.Go); return; }
            var m = Picture(p.T);
            p.Box = m.bounds;
            m.UploadMeshData(true);
            f.sharedMesh = m;
        }

        static void Look(MeshRenderer r, Material mat, bool shadow)
        {
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadow ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }

        // ------------------------------------------------------------ cutting

        /// <summary>The shape of a bite: a lump with a dozen uneven sides. Inside is where every plane is negative.</summary>
        static Plane[] Rock(Vector3 at, float r, System.Random dice)
        {
            var p = new Plane[11];
            for (int i = 0; i < p.Length; i++)
            {
                float y = 1f - 2f * (i + 0.5f) / p.Length, a = i * 2.39996f + (float)dice.NextDouble() * 0.9f, s = Mathf.Sqrt(1f - y * y);
                var n = (new Vector3(Mathf.Cos(a) * s, y, Mathf.Sin(a) * s) + new Vector3(Half(dice), Half(dice), Half(dice)) * 0.5f).normalized;
                p[i] = new Plane(n, at + n * r * (0.58f + 0.34f * (float)dice.NextDouble()));
            }
            return p;
        }

        static float Half(System.Random d) => (float)d.NextDouble() - 0.5f;

        static void Carve(List<Corner> t, Vector3 at, float r, Plane[] planes, List<Corner> keep, List<Poly> gone, int mat)
        {
            for (int i = 0; i + 2 < t.Count; i += 3)
            {
                Vector3 a = t[i].P, b = t[i + 1].P, c = t[i + 2].P, lo = Vector3.Min(a, Vector3.Min(b, c)), hi = Vector3.Max(a, Vector3.Max(b, c));
                float dx = Mathf.Max(0f, Mathf.Max(lo.x - at.x, at.x - hi.x)), dy = Mathf.Max(0f, Mathf.Max(lo.y - at.y, at.y - hi.y)), dz = Mathf.Max(0f, Mathf.Max(lo.z - at.z, at.z - hi.z));
                bool far = dx * dx + dy * dy + dz * dz > r * r;
                // Completely on the outside of one side: it stays as it is.
                for (int k = 0; k < planes.Length && !far; k++) far = planes[k].GetDistanceToPoint(a) >= -1e-4f && planes[k].GetDistanceToPoint(b) >= -1e-4f && planes[k].GetDistanceToPoint(c) >= -1e-4f;
                if (far) { keep.Add(t[i]); keep.Add(t[i + 1]); keep.Add(t[i + 2]); continue; }
                var p = new Poly { V = new[] { t[i], t[i + 1], t[i + 2] }, Cut = new bool[3], Mat = mat };
                int from = keep.Count;
                for (int k = 0; k < planes.Length && p != null; k++)
                {
                    Poly outside, inside;
                    Split(p, planes[k], out outside, out inside);
                    if (outside != null) Fan(outside, keep);
                    p = inside;
                }
                if (p != null) { gone.Add(p); continue; }
                // It only passed by a corner: no need to have cut it up.
                keep.RemoveRange(from, keep.Count - from);
                keep.Add(t[i]);
                keep.Add(t[i + 1]);
                keep.Add(t[i + 2]);
            }
        }

        static void Fan(Poly p, List<Corner> to)
        {
            for (int i = 1; i + 1 < p.V.Length; i++)
            {
                if (Vector3.Cross(p.V[i].P - p.V[0].P, p.V[i + 1].P - p.V[0].P).sqrMagnitude < 1e-9f) continue;
                to.Add(p.V[0]);
                to.Add(p.V[i]);
                to.Add(p.V[i + 1]);
            }
        }

        static float Area(Poly p)
        {
            Vector3 s = Vector3.zero;
            for (int i = 1; i + 1 < p.V.Length; i++) s += Vector3.Cross(p.V[i].P - p.V[0].P, p.V[i + 1].P - p.V[0].P);
            return s.magnitude * 0.5f;
        }

        static readonly float[] Far = new float[64];
        static readonly List<Corner> FrontV = new List<Corner>(), BackV = new List<Corner>();
        static readonly List<bool> FrontC = new List<bool>(), BackC = new List<bool>();

        /// <summary>Front: the side the plane's normal points to.</summary>
        static void Split(Poly p, Plane k, out Poly front, out Poly back)
        {
            int n = p.V.Length;
            bool f = false, b = false;
            for (int i = 0; i < n; i++)
            {
                Far[i] = k.GetDistanceToPoint(p.V[i].P);
                if (Far[i] > 1e-4f) f = true;
                else if (Far[i] < -1e-4f) b = true;
                else Far[i] = 0f;
            }
            front = back = null;
            if (!b) { front = p; return; }
            if (!f || n > 60) { back = p; return; }
            FrontV.Clear(); FrontC.Clear(); BackV.Clear(); BackC.Clear();
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                float x = Far[i], y = Far[j];
                if (x >= 0f) { FrontV.Add(p.V[i]); FrontC.Add(x == 0f && y < 0f || p.Cut[i]); }
                if (x <= 0f) { BackV.Add(p.V[i]); BackC.Add(x == 0f && y > 0f || p.Cut[i]); }
                if (x > 0f && y < 0f || x < 0f && y > 0f)
                {
                    var m = Between(p.V[i], p.V[j], x / (x - y));
                    FrontV.Add(m);
                    BackV.Add(m);
                    // The way out runs along the plane; the way back in goes on along the old edge.
                    FrontC.Add(x > 0f || p.Cut[i]);
                    BackC.Add(x < 0f || p.Cut[i]);
                }
            }
            if (FrontV.Count > 2) front = new Poly { V = FrontV.ToArray(), Cut = FrontC.ToArray(), Mat = p.Mat };
            if (BackV.Count > 2) back = new Poly { V = BackV.ToArray(), Cut = BackC.ToArray(), Mat = p.Mat };
        }

        static Corner Between(Corner a, Corner b, float t) => new Corner { P = Vector3.LerpUnclamped(a.P, b.P, t), N = Vector3.LerpUnclamped(a.N, b.N, t), C = Color32.LerpUnclamped(a.C, b.C, t), U = Vector2.LerpUnclamped(a.U, b.U, t), L = Vector4.LerpUnclamped(a.L, b.L, t) };

        /// <summary>Walls are thick: along every break there's a strip going in.</summary>
        static void Rim(Poly p, float thick, Vector3 towards, List<Corner> to, byte tone)
        {
            Vector3 n = p.V[0].N;
            for (int i = 0; i < p.V.Length; i++)
            {
                if (!p.Cut[i]) continue;
                Vector3 a = p.V[i].P, b = p.V[(i + 1) % p.V.Length].P, c = b - n * thick, d = a - n * thick, face = Vector3.Cross(b - a, c - a);
                if (face.sqrMagnitude < 1e-9f) continue;
                face.Normalize();
                bool turn = Vector3.Dot(face, towards - a) < 0f;
                Strip(a, turn ? d : b, c, turn ? b : d, turn ? -face : face, tone, to);
            }
        }

        static void Strip(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, byte tone, List<Corner> to)
        {
            var col = new Color32(tone, tone, tone, 255);
            Corner x = new Corner { P = a, N = n, C = col, U = Flat(a, n) }, y = new Corner { P = b, N = n, C = col, U = Flat(b, n) }, z = new Corner { P = c, N = n, C = col, U = Flat(c, n) }, w = new Corner { P = d, N = n, C = col, U = Flat(d, n) };
            to.Add(x); to.Add(y); to.Add(z);
            to.Add(x); to.Add(z); to.Add(w);
        }

        // ------------------------------------------------------------ pieces

        static void Shatter(List<Poly> all, float size, System.Random dice, List<List<Poly>> to, int depth)
        {
            List<Poly> a, b;
            if (depth > 9 || !Halve(all, size, dice, out a, out b)) { if (all.Count > 0) to.Add(all); return; }
            Shatter(a, size, dice, to, depth + 1);
            Shatter(b, size, dice, to, depth + 1);
        }

        /// <summary>Breaks it in two across its longest side, a bit skew. False when it's small enough.</summary>
        static bool Halve(List<Poly> all, float size, System.Random dice, out List<Poly> a, out List<Poly> b)
        {
            a = b = null;
            if (all.Count == 0) return false;
            Bounds box = Box(all);
            float most = Largest(box);
            if (most < size * (0.85f + 0.6f * (float)dice.NextDouble())) return false;
            Vector3 n = most == box.size.x ? Vector3.right : most == box.size.y ? Vector3.up : Vector3.forward;
            Vector3 mid = box.center + n * Half(dice) * most * 0.35f;
            n = (n + new Vector3(Half(dice), Half(dice), Half(dice)) * 0.95f).normalized;
            var k = new Plane(n, mid);
            a = new List<Poly>(all.Count / 2 + 4);
            b = new List<Poly>(all.Count / 2 + 4);
            foreach (var p in all)
            {
                Poly f, g;
                Split(p, k, out f, out g);
                if (f != null) a.Add(f);
                if (g != null) b.Add(g);
            }
            return true;
        }

        static Bounds Box(List<Poly> all)
        {
            var box = new Bounds(all[0].V[0].P, Vector3.zero);
            foreach (var p in all) foreach (var v in p.V) box.Encapsulate(v.P);
            return box;
        }

        /// <summary>
        /// Lets the pieces go. Where each one lands is worked out now; the graphics chip moves them there. Returns how long it takes.
        /// </summary>
        float Drop(List<List<Poly>> pieces, List<Material> mats, Vector3 from, Vector3 way, float power, float thick, System.Random dice, bool stay, Bounds? house, bool old)
        {
            var heaps = new Dictionary<Material, Heap>();
            var solid = new List<Corner>();
            float g = Mathf.Max(1.2f, -Physics.gravity.y), last = 0f, floor = house.HasValue ? house.Value.min.y : from.y - 30f;
            Bounds reach = new Bounds(from, Vector3.one);
            foreach (var piece in pieces)
            {
                Bounds box = Box(piece);
                Vector3 c = box.center, n = Vector3.zero;
                foreach (var p in piece) { float area = Area(p); Vector3 q = p.V[0].N * area; n += Vector3.Dot(q, n) < 0f ? -q : q; }
                n = n.sqrMagnitude > 1e-8f ? n.normalized : Vector3.up;
                Vector3 off = c - from;
                Vector3 v = off.normalized * power * (0.5f + (float)dice.NextDouble()) * (stay ? 0.5f : 1.1f) + new Vector3(Half(dice), 0, Half(dice)) * 1.6f;
                if (!stay) v += Vector3.up * (0.8f + power * 1.2f * (float)dice.NextDouble()) - (way.sqrMagnitude > 0.01f ? way.normalized * power * 1.6f : Vector3.zero);
                else v.y = 0f;
                float wait = stay ? Mathf.Clamp((c.y - floor) * 0.045f, 0f, 1.1f) + 0.22f * (float)dice.NextDouble() : 0f;
                // How long until it's down: guess, look what's under it there, and work it out properly.
                float guess = 0.4f + 0.25f * Mathf.Sqrt(Mathf.Max(0f, c.y - floor));
                Vector3 there = c + new Vector3(v.x, 0, v.z) * guess;
                RaycastHit hit;
                float ground = Physics.Raycast(there + Vector3.up * 0.3f, Vector3.down, out hit, 200f, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? hit.point.y : house.HasValue ? floor : c.y - 25f;
                float flat = Mathf.Min(box.size.x, Mathf.Min(box.size.y, box.size.z)) * 0.25f + thick * 0.5f;
                float land = ground + flat;
                if (stay)
                {
                    // A heap: highest in the middle.
                    Bounds h = house.Value;
                    float out1 = Mathf.Max(Mathf.Abs(there.x - h.center.x) / Mathf.Max(1f, h.extents.x), Mathf.Abs(there.z - h.center.z) / Mathf.Max(1f, h.extents.z));
                    land += Mathf.Min(2.6f, h.size.y * 0.17f) * Mathf.Clamp01(1.15f - out1) * (float)dice.NextDouble();
                }
                float fall = Mathf.Max(0.05f, (v.y + Mathf.Sqrt(Mathf.Max(0f, v.y * v.y + 2f * g * Mathf.Max(0f, c.y - land)))) / g);
                // It ends up lying on its side, not quite flat.
                Vector3 up = (n.y < 0f ? Vector3.down : Vector3.up);
                Quaternion turn = Quaternion.AngleAxis(Half(dice) * 30f, new Vector3(Half(dice), 0.2f, Half(dice)).normalized) * Quaternion.FromToRotation(n, up);
                float angle;
                Vector3 axis;
                turn.ToAngleAxis(out angle, out axis);
                if (angle > 180f) angle -= 360f;
                if (float.IsNaN(axis.x) || float.IsInfinity(axis.x)) axis = Vector3.up;
                Vector3 spin = axis * angle * Mathf.Deg2Rad;
                Vector3 end = c + v * fall + Vector3.down * 0.5f * g * fall * fall;
                last = Mathf.Max(last, wait + fall);
                reach.Encapsulate(new Bounds(end, box.size * 1.5f));
                reach.Encapsulate(new Bounds(c + Vector3.up * power, box.size * 1.5f));
                Vector4 a4 = new Vector4(c.x, c.y, c.z, wait), b4 = new Vector4(v.x, v.y, v.z, fall), s4 = new Vector4(spin.x, spin.y, spin.z, stay ? 0f : 6f + 3f * (float)dice.NextDouble());
                foreach (var p in piece)
                {
                    int was = Of(heaps, mats[p.Mat]).C.Count;
                    var heap = Of(heaps, mats[p.Mat]);
                    Fan(p, heap.C);
                    Fill(heap, was, a4, b4, s4);
                    if (Area(p) < 0.012f) continue;
                    var inner = Of(heaps, Inside);
                    was = inner.C.Count;
                    // Its back, and the broken edges in between. A thin wall has its other side already: a made-up back would stick out through that.
                    float other = OtherSide(p, piece, thick * 1.7f);
                    if (other < 0f) for (int i = 1; i + 1 < p.V.Length; i++) { inner.C.Add(Back(p.V[0], thick)); inner.C.Add(Back(p.V[i + 1], thick)); inner.C.Add(Back(p.V[i], thick)); }
                    if (other < 0f || other > 0.01f) Edge(p, other < 0f ? thick : other, inner.C);
                    Fill(inner, was, a4, b4, s4);
                }
                if (stay) Lump(solid, end, turn, box.size * 0.8f);
            }
            if (old && !stay) return 0f;
            var pile = new GameObject("Rubble") { layer = Layers.Still };
            pile.transform.SetParent(_root, false);
            var looks = new List<MeshRenderer>();
            foreach (var h in heaps.Values)
            {
                if (h.C.Count == 0) continue;
                var go = new GameObject("Falling " + h.Mat.name) { layer = Layers.Still };
                go.transform.SetParent(pile.transform, false);
                Mesh m;
                if (old) m = Picture(Rest(h, g));
                else
                {
                    m = Picture(h.C);
                    m.SetUVs(2, h.A);
                    m.SetUVs(3, h.B);
                    m.SetUVs(4, h.S);
                    m.bounds = reach;
                }
                _rubble += h.C.Count;
                go.AddComponent<MeshFilter>().sharedMesh = m;
                go.AddComponent<OwnMesh>();
                var r = go.AddComponent<MeshRenderer>();
                Look(r, old ? h.Mat : Falling(h.Mat), false);
                if (!old)
                {
                    var set = new MaterialPropertyBlock();
                    set.SetFloat("_Fall", Time.timeSinceLevelLoad);
                    set.SetFloat("_Pull", g);
                    r.SetPropertyBlock(set);
                }
            }
            if (stay) { _piles.Enqueue(pile); StartCoroutine(Settle(pile, heaps, solid, g, old ? 0f : last + 0.1f, house.Value, old)); }
            else Destroy(pile, 10f);
            // Old rubble goes when there's too much of it.
            while (_piles.Count > 14) { var o = _piles.Dequeue(); if (o != null) Destroy(o); }
            return last;
        }

        /// <summary>How far behind it, in the same piece, there's something that looks the other way. -1 = nothing.</summary>
        static float OtherSide(Poly p, List<Poly> piece, float most)
        {
            Vector3 n = p.V[0].N, at = p.V[0].P;
            float best = -1f;
            int step = 1 + piece.Count / 200;
            for (int i = 0; i < piece.Count; i += step)
            {
                var q = piece[i].V[0];
                if (Vector3.Dot(q.N, n) > -0.85f) continue;
                float d = Vector3.Dot(at - q.P, n);
                if (d > -0.02f && d < most && (best < 0f || d < best)) best = Mathf.Max(0f, d);
            }
            return best;
        }

        static Heap Of(Dictionary<Material, Heap> all, Material m)
        {
            Heap h;
            if (!all.TryGetValue(m, out h)) all[m] = h = new Heap { Mat = m };
            return h;
        }

        static void Fill(Heap h, int from, Vector4 a, Vector4 b, Vector4 s) { for (int i = from; i < h.C.Count; i++) { h.A.Add(a); h.B.Add(b); h.S.Add(s); } }
        static Corner Back(Corner k, float thick) => new Corner { P = k.P - k.N * thick, N = -k.N, C = new Color32(170, 170, 170, 255), U = Flat(k.P, k.N) };

        static void Edge(Poly p, float thick, List<Corner> to)
        {
            Vector3 mid = Vector3.zero;
            foreach (var v in p.V) mid += v.P;
            mid /= p.V.Length;
            for (int i = 0; i < p.V.Length; i++)
            {
                if (!p.Cut[i]) continue;
                Vector3 a = p.V[i].P, b = p.V[(i + 1) % p.V.Length].P, c = b - p.V[i].N * thick, d = a - p.V[i].N * thick, face = Vector3.Cross(b - a, c - a);
                if (face.sqrMagnitude < 1e-9f) continue;
                face.Normalize();
                bool turn = Vector3.Dot(face, a - mid) < 0f;
                Strip(a, turn ? d : b, c, turn ? b : d, turn ? -face : face, 200, to);
            }
        }

        static void Lump(List<Corner> to, Vector3 at, Quaternion turn, Vector3 size)
        {
            Vector3 h = size * 0.5f;
            for (int axis = 0; axis < 3; axis++)
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 n = Vector3.zero, u = Vector3.zero;
                    n[axis] = side;
                    u[(axis + 1) % 3] = 1f;
                    Vector3 w = Vector3.Cross(n, u), mid = Vector3.Scale(n, h), a = Vector3.Scale(u, h), d = Vector3.Scale(w, h);
                    Vector3 p0 = at + turn * (mid - a - d), p1 = at + turn * (mid + a - d), p2 = at + turn * (mid + a + d), p3 = at + turn * (mid - a + d);
                    Tri(to, p0, p1, p2);
                    Tri(to, p0, p2, p3);
                }
        }

        static readonly Dictionary<Material, Material> Falls = new Dictionary<Material, Material>();
        static Material Falling(Material m)
        {
            Material f;
            if (Falls.TryGetValue(m, out f) && f != null) return f;
            f = new Material(m);
            f.EnableKeyword("_FALL");
            return Falls[m] = f;
        }

        /// <summary>Where everything lies in the end: the same sum the shader does.</summary>
        static List<Corner> Rest(Heap h, float g)
        {
            var o = new List<Corner>(h.C.Count);
            for (int i = 0; i < h.C.Count; i++)
            {
                var k = h.C[i];
                Vector3 c = h.A[i], v = h.B[i], s = h.S[i];
                float t = h.B[i].w, a = s.magnitude;
                Quaternion q = a > 1e-4f ? Quaternion.AngleAxis(a * Mathf.Rad2Deg, s / a) : Quaternion.identity;
                k.P = c + v * t + Vector3.down * 0.5f * g * t * t + q * (k.P - c);
                k.N = q * k.N;
                o.Add(k);
            }
            return o;
        }

        /// <summary>When it has come down it's just another part of the map you can climb on.</summary>
        IEnumerator Settle(GameObject pile, Dictionary<Material, Heap> heaps, List<Corner> solid, float g, float after, Bounds house, bool old)
        {
            if (after > 0f) yield return new WaitForSeconds(after);
            if (pile == null) yield break;
            if (!old)
                foreach (Transform t in pile.transform)
                {
                    var r = t.GetComponent<MeshRenderer>();
                    foreach (var h in heaps.Values)
                    {
                        if (r == null || Falling(h.Mat) != r.sharedMaterial) continue;
                        var f = t.GetComponent<MeshFilter>();
                        Destroy(f.sharedMesh);
                        var m = Picture(Rest(h, g));
                        m.UploadMeshData(true);
                        f.sharedMesh = m;
                        r.SetPropertyBlock(null);
                        r.sharedMaterial = h.Mat;
                        break;
                    }
                    yield return null;
                }
            if (pile == null || solid.Count < 3) yield break;
            var go = new GameObject("Rubble solid") { layer = Layers.World };
            go.transform.SetParent(pile.transform, false);
            var c = go.AddComponent<MeshCollider>();
            c.cookingOptions = MeshColliderCookingOptions.UseFastMidphase;
            c.sharedMesh = Raw(solid);
            if (!old) Sfx.Play(Sfx.Slam, house.center, 1f);
            // Nobody stays stuck under it.
            var me = Game.Instance != null ? Game.Instance.Player : null;
            if (me != null && Within(house, me.HeadPosition, 0.5f, 0f) && me.HeadPosition.y < house.min.y + 3.6f && me.Car == null)
            {
                RaycastHit hit;
                Physics.SyncTransforms();
                if (Physics.Raycast(me.HeadPosition + Vector3.up * 6f, Vector3.down, out hit, 7f, Layers.WorldMask, QueryTriggerInteraction.Ignore) && hit.point.y > me.HeadPosition.y - 1.1f)
                    me.Teleport(hit.point + Vector3.up * 0.1f, me.Camera.transform.eulerAngles.y);
            }
        }
    }
}
