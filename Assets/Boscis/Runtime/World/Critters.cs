using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Boscis
{
    /// <summary>
    /// The small animals on a map: birds overhead, pigeons that take off when you come near, butterflies, moths round the lamps, bats, rats and fish.
    /// Only for the looks of it: every machine has its own. Each kind on a map is one mesh, moved here, so a whole flock costs as much as one box.
    /// Also what you hear out there: birds, crickets, monkeys far away.
    /// </summary>
    public sealed class Critters : MonoBehaviour
    {
        enum Way { Circle, Flutter, Pigeon, Rat, Fish }

        /// <summary>One animal standing still: its corners, and which of them belong to a wing (or a tail).</summary>
        sealed class Mould { public Vector3[] V, N; public Color32[] C; public byte[] Part; public int[] T; public float Hinge; }

        sealed class One
        {
            public Vector3 At, V, Goal, From;
            public Quaternion Turn = Quaternion.identity;
            public float Seed, Left, Flap, Fold, Nod, Fly = -1f, FlyTime, Size = 1f;
            public int Spot = -1;
        }

        sealed class Flock
        {
            public Way Way;
            public Mould Mould;
            public Mesh Mesh;
            public Renderer Shown;
            public Vector3[] V, N;
            public readonly List<One> All = new List<One>();
            public List<Vector3> Spots = new List<Vector3>();
            public Vector3 Centre;
            public float Wide, High, Speed, Beat, Range, Near = 60f;
            public Bounds Tank;
            public bool Blinks;
        }

        readonly List<Flock> _flocks = new List<Flock>();
        GameMap _map;
        AudioSource _bed;
        System.Func<AudioClip> _call, _far;
        float _callEvery, _callIn = 4f, _farIn = 20f, _callUp = 8f, _coo = 6f;
        static Material _coat, _glow;
        static readonly Dictionary<string, Mould> Moulds = new Dictionary<string, Mould>();

        static Game G => Game.Instance;

        public static Critters Fill(GameMap map)
        {
            var c = new GameObject("Critters").AddComponent<Critters>();
            c.transform.SetParent(map.transform, false);
            c._map = map;
            c.Settle(map.Id);
            return c;
        }

        void Settle(string id)
        {
            var spots = _map.RunnerSpawns;
            Vector3 mid = Vector3.zero;
            foreach (var s in spots) mid += s;
            if (spots.Count > 0) mid /= spots.Count;
            switch (id)
            {
                case "town":
                    Circling(7, mid + Vector3.up * 20f, 26f, 0.55f, 0.26f, "#3A3A44", "#2B2B33");
                    Pigeons(8); Butterflies(8, spots, 1.1f); Calls(() => Sfx.Chirp, 4.5f);
                    break;
                case "paris":
                    Pigeons(9); Circling(6, mid + Vector3.up * 50f, 24f, 0.55f, 0.3f, "#3A3A44", "#2B2B33"); Butterflies(6, spots, 1.1f); Calls(() => Sfx.Coo, 6f);
                    break;
                case "newyork":
                    Pigeons(10); Calls(() => Sfx.Coo, 8f);
                    break;
                case "glasgow":
                    Pigeons(9); Circling(6, mid + Vector3.up * 22f, 26f, 0.55f, 0.4f, "#F4F4F0", "#B9BEC6"); Calls(() => Sfx.Gull, 8f);
                    break;
                case "war_japan":
                    Circling(6, mid + Vector3.up * 34f, 34f, 0.4f, 0.4f, "#22222A", "#17171D"); Bed(Sfx.Wind, 0.12f);
                    break;
                case "war_trench":
                    Circling(5, mid + Vector3.up * 26f, 30f, 0.35f, 0.4f, "#17171B", "#0E0E12"); Rats(5); Bed(Sfx.Wind, 0.16f);
                    break;
                case "war_castle":
                    Circling(6, mid + Vector3.up * 30f, 30f, 0.45f, 0.45f, "#22222A", "#17171D"); Butterflies(10, spots, 1.1f); Calls(() => Sfx.Chirp, 6f);
                    break;
                case "war_beach":
                    Circling(8, mid + Vector3.up * 24f, 30f, 0.5f, 0.4f, "#F4F4F0", "#B9BEC6"); Calls(() => Sfx.Gull, 7f); Bed(Sfx.Wind, 0.14f);
                    break;
                case "war_desert":
                    Circling(4, mid + Vector3.up * 34f, 26f, 0.4f, 0.6f, "#4A3626", "#2E2018"); Bed(Sfx.Wind, 0.08f);
                    break;
                case "war_ancient":
                    Circling(7, mid + Vector3.up * 30f, 34f, 0.45f, 0.5f, "#4A3626", "#2E2018"); Butterflies(10, spots, 1.1f); Calls(() => Sfx.Chirp, 6f);
                    break;
                case "egypt":
                    Circling(5, mid + Vector3.up * 44f, 26f, 0.4f, 0.6f, "#4A3626", "#2E2018"); Butterflies(5, spots, 1.1f);
                    break;
                case "mountain":
                    Circling(5, mid + Vector3.up * 60f, 60f, 0.3f, 0.7f, "#3A3A44", "#2B2B33");
                    break;
                case "raceway":
                    Circling(8, mid + Vector3.up * 24f, 40f, 0.5f, 0.3f, "#3A3A44", "#2B2B33"); Butterflies(8, spots, 1.1f); Calls(() => Sfx.Chirp, 6f);
                    break;
                case "treehouse":
                    Circling(6, mid + Vector3.up * 13f, 17f, 0.9f, 0.34f, "#E5412E", "#2E7BE5");
                    Butterflies(14, spots, 1.3f); Calls(() => Sfx.Chirp, 2.6f); _far = () => Sfx.Monkey;
                    break;
                case "beach":
                    Circling(9, mid + Vector3.up * 15f, 24f, 0.6f, 0.5f, "#F4F4F0", "#B9BEC6"); Calls(() => Sfx.Gull, 6f, 14f);
                    break;
                case "pirateship":
                    Circling(8, mid + Vector3.up * 13f, 17f, 0.7f, 0.5f, "#F4F4F0", "#B9BEC6"); Calls(() => Sfx.Gull, 7f, 12f);
                    break;
                case "saloon":
                    Circling(4, mid + Vector3.up * 26f, 20f, 0.3f, 0.95f, "#2A2220", "#1C1716"); Rats(2); Bed(Sfx.Crickets, 0.05f);
                    break;
                case "chessboard":
                    Circling(6, mid + Vector3.up * 18f, 24f, 0.5f, 0.3f, "#E9E9F2", "#C9C9DA"); Butterflies(6, spots, 1.2f); Calls(() => Sfx.Chirp, 7f);
                    break;
                case "watertowers":
                    Pigeons(7); Circling(7, mid + Vector3.up * 9f, 34f, 0.5f, 0.34f, "#2A2A30", "#3A3840"); Bed(Sfx.Crickets, 0.05f);
                    break;
                case "rooftops":
                    Pigeons(9); Moths(); Bats(4, spots, 7f, 5f);
                    break;
                case "parkinglot":
                    Moths(); Rats(3); Bed(Sfx.Crickets, 0.12f);
                    break;
                case "mall":
                    Pigeons(5); Rats(2);
                    break;
                case "school":
                    Rats(3); Moths();
                    break;
                case "mineshaft":
                    Bats(8, spots, 2.4f, 2.5f); Rats(4);
                    break;
                case "hub":
                    Bats(5, CaveZone.All[0].Walk, 3f, 2.4f); Bats(4, CaveZone.All[3].Walk, 4f, 3f); Glows(16, CaveZone.All[1].Walk);
                    Bats(6, MineCave.Walk, 2.3f, 2.2f); Rats(3, MineCave.Walk);
                    break;
            }
        }

        // ---------------------------------------------------------------- who lives where

        /// <summary>Round and round up there: small birds, gulls, vultures, parrots.</summary>
        void Circling(int n, Vector3 centre, float wide, float speed, float size, string body, string wing)
        {
            var f = Add(Way.Circle, Wings(body, wing, 0.5f), n);
            f.Centre = centre; f.Wide = wide; f.Speed = speed; f.Near = 400f;
            foreach (var o in f.All) o.Size = size * Random.Range(1.6f, 2.1f);
        }

        void Butterflies(int n, IList<Vector3> around, float high)
        {
            string[] colours = { "#F2A93B", "#F4F1E4", "#5FA8F5", "#F06A8A" };
            for (int k = 0; k < 2; k++)
            {
                var f = Add(Way.Flutter, Wings("#2A2320", colours[(n + k * 2 + _map.Id.Length) % 4], 1.5f), n / 2);
                foreach (var p in around) f.Spots.Add(p + Vector3.up * high);
                f.Range = 2.2f; f.Speed = 1.1f; f.Beat = 11f; f.Near = 26f;
                foreach (var o in f.All) o.Size = Random.Range(0.1f, 0.14f);
                Scatter(f);
            }
        }

        /// <summary>They shine by themselves.</summary>
        void Glows(int n, IList<Vector3> around)
        {
            for (int k = 0; k < 2; k++)
            {
                var f = Add(Way.Flutter, Wings("#123A33", k == 0 ? "#7DFFD9" : "#C9FF6B", 1.4f), n / 2);
                foreach (var p in around) f.Spots.Add(p + Vector3.up * 1.6f);
                f.Range = 3f; f.Speed = 0.9f; f.Beat = 9f; f.Near = 34f;
                foreach (var o in f.All) o.Size = Random.Range(0.13f, 0.2f);
                Scatter(f);
            }
        }

        /// <summary>Round the lamps.</summary>
        void Moths()
        {
            var lamps = _map.Lights.Painted();
            if (lamps.Count == 0) return;
            var f = Add(Way.Flutter, Wings("#8A7C68", "#D8CBB2", 1.3f), Mathf.Min(14, lamps.Count * 2));
            for (int i = 0; i < Mathf.Min(8, lamps.Count); i++) f.Spots.Add(lamps[i * lamps.Count / Mathf.Min(8, lamps.Count)].At + Vector3.down * 0.25f);
            f.Range = 0.5f; f.Speed = 1.9f; f.Beat = 19f; f.Near = 20f;
            foreach (var o in f.All) o.Size = Random.Range(0.05f, 0.075f);
            Scatter(f);
        }

        void Bats(int n, IList<Vector3> around, float high, float range)
        {
            var f = Add(Way.Flutter, Wings("#17131A", "#231C26", 0.7f), n);
            foreach (var p in around) f.Spots.Add(p + Vector3.up * high);
            f.Range = range; f.Speed = 4.6f; f.Beat = 13f; f.Near = 45f;
            foreach (var o in f.All) o.Size = Random.Range(0.32f, 0.44f);
            Scatter(f);
            _batFlock = f;
        }
        Flock _batFlock;
        float _bat = 5f;

        void Pigeons(int n)
        {
            var f = Add(Way.Pigeon, Cast("Bird", c => c.r > 0.75f && c.b > 0.7f, new Color32(126, 132, 146, 255), new Color32(74, 80, 96, 255)), n);
            // On the ground round about where people walk, a few together.
            for (int i = 0; i < 40 && f.Spots.Count < 26; i++)
            {
                Vector3 p = _map.RunnerSpawns[i % _map.RunnerSpawns.Count] + new Vector3(Random.Range(-3.5f, 3.5f), 0.3f, Random.Range(-3.5f, 3.5f));
                RaycastHit hit;
                if (Physics.Raycast(p + Vector3.up * 0.8f, Vector3.down, out hit, 3f, Layers.WorldMask) && hit.normal.y > 0.9f) f.Spots.Add(hit.point);
            }
            if (f.Spots.Count < 4) { _flocks.Remove(f); Destroy(f.Shown.gameObject); return; }
            for (int i = 0; i < n; i++) { var o = f.All[i]; o.Spot = i % f.Spots.Count; o.At = f.Spots[o.Spot]; o.Turn = Quaternion.Euler(0, Random.Range(0, 360f), 0); o.Fold = 1f; o.Left = Random.Range(0f, 4f); o.Size = Random.Range(0.92f, 1.12f); }
            f.Near = 34f;
            _pigeons = f;
        }
        Flock _pigeons;

        void Rats(int n, IList<Vector3> around = null)
        {
            around = around ?? _map.RunnerSpawns;
            if (around.Count == 0) return;
            var f = Add(Way.Rat, Cast("Rat", null, default(Color32), default(Color32)), n);
            foreach (var p in around) f.Spots.Add(p);
            foreach (var o in f.All)
            {
                Vector3 p;
                GameMap.NavPoint(f.Spots[Random.Range(0, f.Spots.Count)] + new Vector3(Random.Range(-4f, 4f), 0, Random.Range(-4f, 4f)), 4f, out p);
                o.At = o.Goal = p;
                o.Left = Random.Range(0f, 5f);
            }
            f.Near = 28f;
        }

        /// <summary>Fish in a tank, in these colours.</summary>
        public void Fishes(Bounds tank, params string[] colours)
        {
            foreach (var c in colours)
            {
                Color a, b;
                ColorUtility.TryParseHtmlString(c, out a);
                b = Color.Lerp(a, Color.white, 0.5f);
                var f = Add(Way.Fish, Cast("Fish", k => k.r > 0.75f && k.b > 0.7f, a, b), 4);
                f.Tank = tank; f.Speed = 0.22f; f.Near = 22f;
                foreach (var o in f.All)
                {
                    o.Size = Random.Range(0.8f, 1.5f);
                    o.At = tank.center + Vector3.Scale(tank.extents, Random.insideUnitSphere);
                    o.V = new Vector3(0, 0, Random.value < 0.5f ? -0.2f : 0.2f);
                    o.Goal = o.At;
                }
            }
        }

        void Calls(System.Func<AudioClip> what, float every, float up = 7f) { _call = what; _callEvery = every; _callUp = up; }
        void Bed(AudioClip what, float loud) => _bed = Sfx.Looped(gameObject, what, loud, true);

        // ---------------------------------------------------------------- making them

        Flock Add(Way way, Mould m, int n)
        {
            var go = new GameObject(way.ToString());
            go.transform.SetParent(transform, false);
            go.layer = Layers.Actor;
            int each = m.V.Length;
            var f = new Flock { Way = way, Mould = m, V = new Vector3[each * n], N = new Vector3[each * n], Mesh = new Mesh { name = "Flock " + way } };
            var c = new Color32[each * n];
            var t = new int[m.T.Length * n];
            for (int i = 0; i < n; i++)
            {
                m.C.CopyTo(c, i * each);
                m.N.CopyTo(f.N, i * each);
                for (int k = 0; k < m.T.Length; k++) t[i * m.T.Length + k] = m.T[k] + i * each;
                f.All.Add(new One { Seed = Random.Range(0f, 100f) });
            }
            if (f.V.Length > 65000) f.Mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            f.Mesh.MarkDynamic();
            f.Mesh.vertices = f.V;
            f.Mesh.normals = f.N;
            f.Mesh.colors32 = c;
            f.Mesh.triangles = t;
            f.Mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 900f);
            go.AddComponent<MeshFilter>().sharedMesh = f.Mesh;
            var r = go.AddComponent<MeshRenderer>();
            if (_coat == null) _coat = new Material(Palette.Mat("White")) { name = "Coat" };
            r.sharedMaterial = _coat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            f.Shown = r;
            _flocks.Add(f);
            return f;
        }

        void OnDestroy() { foreach (var f in _flocks) if (f.Mesh != null) Destroy(f.Mesh); }

        static Color32 Hex(string s) { Color c; ColorUtility.TryParseHtmlString(s, out c); return c; }

        /// <summary>A body and two wings, one metre from tip to tip: for what's far away, tiny, or in the dark. <paramref name="deep"/>: how broad the wings are.</summary>
        static Mould Wings(string body, string wing, float deep)
        {
            Color32 b = Hex(body), w = Hex(wing);
            float d = 0.13f * deep;
            return new Mould
            {
                V = new[] { new Vector3(0, 0, 0.26f), new Vector3(0, 0, -0.26f), new Vector3(-0.05f, 0.01f, d), new Vector3(-0.05f, 0.01f, -d), new Vector3(-0.5f, 0.01f, -d * 0.7f), new Vector3(-0.42f, 0.01f, d * 0.6f),
                    new Vector3(0.05f, 0.01f, d), new Vector3(0.05f, 0.01f, -d), new Vector3(0.5f, 0.01f, -d * 0.7f), new Vector3(0.42f, 0.01f, d * 0.6f), new Vector3(0, -0.05f, 0) },
                N = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.down },
                C = new[] { b, b, w, w, w, w, w, w, w, w, b },
                Part = new byte[] { 0, 0, 1, 1, 1, 1, 2, 2, 2, 2, 0 },
                T = new[] { 0, 6, 2, 2, 6, 7, 2, 7, 3, 3, 7, 1, 0, 2, 10, 2, 3, 10, 3, 1, 10, 10, 6, 0, 10, 7, 6, 10, 1, 7,
                    2, 3, 4, 2, 4, 5, 4, 3, 2, 5, 4, 2, 6, 8, 7, 6, 9, 8, 7, 8, 6, 8, 9, 6 },
                Hinge = 0.05f,
            };
        }

        /// <summary>One of the real models, poured into a single shape. What's white in it gets these colours: the body, and the wings or the tail.</summary>
        static Mould Cast(string model, System.Predicate<Color> white, Color32 body, Color32 wing)
        {
            string key = model + body + wing;
            Mould m;
            if (Moulds.TryGetValue(key, out m)) return m;
            var holder = new GameObject("Mould");
            Make.Model(model, holder.transform);
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color32>(); var part = new List<byte>(); var t = new List<int>();
            foreach (var f in holder.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = f.sharedMesh;
                if (mesh == null || !mesh.isReadable) continue;
                byte what = (byte)(f.name.Contains("WingA") ? 1 : f.name.Contains("WingB") ? 2 : f.name.Contains("Tail") ? 3 : 0);
                Color paint = f.GetComponent<Renderer>().sharedMaterial.GetColor("_BaseColor");
                if (white != null && white(paint)) paint = what == 0 ? body : wing;
                var to = f.transform.localToWorldMatrix;
                bool flip = to.determinant < 0f;
                int first = v.Count;
                var mv = mesh.vertices; var mn = mesh.normals; var mc = mesh.colors32; var mt = mesh.triangles;
                for (int i = 0; i < mv.Length; i++)
                {
                    v.Add(to.MultiplyPoint3x4(mv[i]));
                    n.Add(to.MultiplyVector(mn[i]).normalized);
                    Color shade = mc.Length == mv.Length ? (Color)mc[i] : Color.white;
                    c.Add(new Color(shade.r * paint.r, shade.g * paint.g, shade.b * paint.b, 1f));
                    part.Add(what);
                }
                for (int i = 0; i < mt.Length; i += 3) { t.Add(first + mt[i]); t.Add(first + mt[flip ? i + 2 : i + 1]); t.Add(first + mt[flip ? i + 1 : i + 2]); }
            }
            DestroyImmediate(holder);
            // Which wing is which side is up to how the model came in.
            float a = 0f;
            for (int i = 0; i < v.Count; i++) if (part[i] == 1) a += v[i].x;
            if (a > 0f) for (int i = 0; i < part.Count; i++) if (part[i] == 1 || part[i] == 2) part[i] = (byte)(3 - part[i]);
            m = new Mould { V = v.ToArray(), N = n.ToArray(), C = c.ToArray(), Part = part.ToArray(), T = t.ToArray(), Hinge = 0.035f };
            Moulds[key] = m;
            return m;
        }

        static void Scatter(Flock f)
        {
            for (int i = 0; i < f.All.Count; i++)
            {
                var o = f.All[i];
                o.Spot = i % f.Spots.Count;
                o.At = o.Goal = f.Spots[o.Spot] + Random.insideUnitSphere * f.Range;
            }
        }

        // ---------------------------------------------------------------- every frame

        void Update()
        {
            if (G == null || G.Player == null) return;
            float dt = Mathf.Min(0.05f, Time.deltaTime);
            Vector3 me = G.Player.HeadPosition;
            foreach (var f in _flocks)
            {
                bool near = f.Way == Way.Circle || Closest(f, me) < f.Near;
                if (f.Shown.enabled != near) f.Shown.enabled = near;
                if (!near) continue;
                foreach (var o in f.All)
                    switch (f.Way)
                    {
                        case Way.Circle: Circle(f, o); break;
                        case Way.Flutter: Flutter(f, o, dt); break;
                        case Way.Pigeon: Pigeon(f, o, dt); break;
                        case Way.Rat: Rat(f, o, me, dt); break;
                        case Way.Fish: Swim(f, o, dt); break;
                    }
                Pour(f);
            }
            Listen(me, dt);
        }

        static float Closest(Flock f, Vector3 me)
        {
            float d = float.MaxValue;
            foreach (var o in f.All) d = Mathf.Min(d, (o.At - me).sqrMagnitude);
            return Mathf.Sqrt(d);
        }

        void Circle(Flock f, One o)
        {
            float t = Time.time * f.Speed * 0.35f * (0.85f + o.Seed % 1f * 0.3f), a = t + o.Seed, r = f.Wide * (0.55f + (o.Seed * 7f) % 1f * 0.45f);
            o.At = f.Centre + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a * 1.7f + o.Seed) * 1.6f + (o.Seed * 3f) % 1f * 4f, Mathf.Sin(a) * r);
            Vector3 way = new Vector3(-Mathf.Sin(a), Mathf.Cos(a * 1.7f + o.Seed) * 0.08f, Mathf.Cos(a));
            o.Turn = Quaternion.LookRotation(way) * Quaternion.Euler(0, 0, 16f);
            // A few beats, then it glides for a while.
            float beat = Mathf.Clamp01(Mathf.Sin(Time.time * 0.7f + o.Seed * 5f) * 3f);
            o.Flap = Mathf.Lerp(9f, Mathf.Sin(Time.time * (4f / Mathf.Max(0.3f, o.Size)) + o.Seed) * 42f, beat);
        }

        static void Flutter(Flock f, One o, float dt)
        {
            o.Left -= dt;
            if (o.Left <= 0f)
            {
                o.Left = Random.Range(0.25f, 1.1f);
                if (Random.value < 0.03f) o.Spot = Random.Range(0, f.Spots.Count);
                o.Goal = f.Spots[o.Spot] + Vector3.Scale(Random.insideUnitSphere, new Vector3(f.Range, f.Range * 0.45f, f.Range));
            }
            Vector3 to = o.Goal - o.At;
            if (to.sqrMagnitude > 900f) { o.At = o.Goal; o.V = Vector3.zero; return; }
            o.V = Vector3.ClampMagnitude(o.V + (to.normalized * f.Speed * 4f + Random.insideUnitSphere * f.Speed * 3f) * dt, f.Speed * (to.sqrMagnitude > 16f ? 2f : 1f));
            o.At += o.V * dt + Vector3.up * Mathf.Sin(Time.time * f.Beat * 0.5f + o.Seed) * 0.12f * dt;
            Vector3 way = new Vector3(o.V.x, o.V.y * 0.4f, o.V.z);
            if (way.sqrMagnitude > 0.01f) o.Turn = Quaternion.Slerp(o.Turn, Quaternion.LookRotation(way), 1f - Mathf.Exp(-7f * dt));
            o.Flap = Mathf.Sin(Time.time * f.Beat * 6.283f * 0.5f + o.Seed) * 58f + 8f;
        }

        void Pigeon(Flock f, One o, float dt)
        {
            if (o.Fly >= 0f)
            {
                o.Fly += dt / o.FlyTime;
                float k = Mathf.Clamp01(o.Fly), high = Mathf.Min(5f, 1.2f + (o.Goal - o.From).magnitude * 0.22f);
                Vector3 was = o.At;
                o.At = Vector3.Lerp(o.From, o.Goal, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * high;
                Vector3 way = o.At - was;
                if (way.sqrMagnitude > 0.00001f) o.Turn = Quaternion.Slerp(o.Turn, Quaternion.LookRotation(new Vector3(way.x, way.y * 0.5f, way.z)), 1f - Mathf.Exp(-10f * dt));
                o.Fold = Mathf.MoveTowards(o.Fold, k > 0.94f ? 1f : 0f, dt * 6f);
                o.Flap = Mathf.Sin(Time.time * 44f + o.Seed) * (k > 0.7f ? 34f : 55f) + 12f;
                o.Nod = 0f;
                if (k >= 1f) { o.Fly = -1f; o.Left = Random.Range(1f, 4f); o.Turn = Quaternion.Euler(0, o.Turn.eulerAngles.y, 0); }
                return;
            }
            o.Fold = 1f;
            o.Flap = 0f;
            float scare = 9f;
            bool off = false;
            foreach (var p in G.People) if (p.Alive && (p.Head - Vector3.up * 0.6f - o.At).sqrMagnitude < scare) off = true;
            foreach (var t in NetThing.All.Values) if (!off && t != null && t.Avatar != null && (t.transform.position - o.At).sqrMagnitude < 1.6f) off = true;
            if (off) { Off(f, o); return; }
            o.Left -= dt;
            // Peck, peck, look around, a few steps.
            float s = o.Seed + Time.time;
            o.Nod = Mathf.Sin(s * 0.9f) > 0.2f ? Mathf.Max(0f, Mathf.Sin(s * 9f)) * 48f : 0f;
            if (o.Left > 0f) { if (o.V.sqrMagnitude > 0f) { o.At += o.V * dt; o.Nod = Mathf.Sin(s * 18f) * 8f; } return; }
            o.Left = Random.Range(0.6f, 3f);
            o.V = Vector3.zero;
            float r = Random.value;
            if (r < 0.03f) { Off(f, o); return; }
            Vector3 home = f.Spots[o.Spot] - o.At;
            float yaw = r < 0.5f ? o.Turn.eulerAngles.y + Random.Range(-80f, 80f) : home.sqrMagnitude > 0.2f ? Quaternion.LookRotation(new Vector3(home.x, 0, home.z)).eulerAngles.y : Random.Range(0f, 360f);
            o.Turn = Quaternion.Euler(0, yaw, 0);
            if (r > 0.6f && home.sqrMagnitude < 0.5f) { o.V = o.Turn * Vector3.forward * 0.28f; o.Left = Random.Range(0.4f, 1.1f); }
        }

        /// <summary>Up, and down again somewhere quieter.</summary>
        void Off(Flock f, One o)
        {
            int best = -1;
            float score = float.MinValue;
            for (int i = 0; i < 8; i++)
            {
                int k = Random.Range(0, f.Spots.Count);
                float near = 99f;
                foreach (var p in G.People) near = Mathf.Min(near, (p.Head - f.Spots[k]).magnitude);
                float s = Mathf.Min(near, 16f) - (f.Spots[k] - o.At).magnitude * 0.15f - Mathf.Abs(f.Spots[k].y - o.At.y);
                if (k == o.Spot || Physics.Linecast(o.At + Vector3.up * 1.6f, f.Spots[k] + Vector3.up * 1.6f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) s -= 40f;
                if (s > score) { score = s; best = k; }
            }
            if (best < 0) return;
            o.Spot = best;
            o.From = o.At;
            o.Goal = f.Spots[best] + new Vector3(Random.Range(-0.5f, 0.5f), 0, Random.Range(-0.5f, 0.5f));
            o.Fly = 0f;
            o.V = Vector3.zero;
            o.FlyTime = Mathf.Max(1.1f, (o.Goal - o.From).magnitude / 6.5f) * Random.Range(0.9f, 1.15f);
            if (Time.time - _flapped > 0.12f) { _flapped = Time.time; Sfx.Play(Sfx.Flap, o.At + Vector3.up * 0.4f, 0.8f); }
        }
        float _flapped;

        static void Rat(Flock f, One o, Vector3 me, float dt)
        {
            Vector3 to = o.Goal - o.At, away = o.At - me;
            to.y = away.y = 0;
            bool scared = away.sqrMagnitude < 9f && Mathf.Abs(o.At.y - me.y) < 2.5f;
            o.Left -= dt;
            if (to.sqrMagnitude > 0.02f)
            {
                float speed = scared ? 4.2f : 2.1f;
                o.Turn = Quaternion.Slerp(o.Turn, Quaternion.LookRotation(to), 1f - Mathf.Exp(-14f * dt));
                o.At += Vector3.ClampMagnitude(o.Goal - o.At, speed * dt);
                o.Nod = Mathf.Sin(Time.time * 34f + o.Seed) * 7f;
                if (o.Left > -4f) return;
            }
            else o.Nod = Mathf.Sin(Time.time * 6f + o.Seed) > 0.6f ? -14f : 0f; // sniff
            if (o.Left > 0f && !scared) return;
            o.Left = Random.value < 0.6f ? Random.Range(0.1f, 0.6f) : Random.Range(1.5f, 6f);
            for (int i = 0; i < 6; i++)
            {
                Vector3 dir = scared ? Quaternion.Euler(0, Random.Range(-70f, 70f), 0) * away.normalized : Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward, p;
                NavMeshHit hit;
                if (!GameMap.NavPoint(o.At + dir * Random.Range(1.2f, scared ? 6f : 4f), 1f, out p) || NavMesh.Raycast(o.At, p, out hit, NavMesh.AllAreas)) continue;
                o.Goal = p;
                break;
            }
            if (scared && Random.value < 0.3f) Sfx.Play(Sfx.Rat, o.At, 0.5f);
        }

        static void Swim(Flock f, One o, float dt)
        {
            if ((o.Goal - o.At).sqrMagnitude < 0.02f || Random.value < dt * 0.12f)
                o.Goal = f.Tank.center + Vector3.Scale(f.Tank.extents, new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), Random.Range(-1f, 1f)));
            Vector3 to = (o.Goal - o.At).normalized * f.Speed * (0.6f + o.Seed % 1f);
            to.y *= 0.5f;
            o.V = Vector3.Lerp(o.V, to, 1f - Mathf.Exp(-1.6f * dt));
            o.At += o.V * dt;
            if (o.V.sqrMagnitude > 0.0004f) o.Turn = Quaternion.Slerp(o.Turn, Quaternion.LookRotation(o.V), 1f - Mathf.Exp(-4f * dt));
            o.Flap = Mathf.Sin(Time.time * (7f + o.V.magnitude * 30f) + o.Seed) * 24f;
        }

        /// <summary>Puts every corner of every one of them where it is now.</summary>
        static void Pour(Flock f)
        {
            var m = f.Mould;
            int each = m.V.Length, at = 0;
            bool fish = f.Way == Way.Fish, turned = f.Way == Way.Pigeon || f.Way == Way.Rat || fish;
            foreach (var o in f.All)
            {
                float a = o.Flap * Mathf.Deg2Rad, sin = Mathf.Sin(a), cos = Mathf.Cos(a);
                var q = o.Turn * Quaternion.Euler(o.Nod, 0, 0);
                Vector3 x = q * Vector3.right * o.Size, y = q * Vector3.up * o.Size, z = q * Vector3.forward * o.Size, p = o.At;
                float lift = f.Way == Way.Pigeon ? 0.077f : 0f;
                p.y += lift * o.Size;
                for (int i = 0; i < each; i++)
                {
                    Vector3 v = m.V[i];
                    byte part = m.Part[i];
                    if (part == 3)
                    {
                        // The tail goes from side to side.
                        float back = v.z + 0.055f;
                        v.x += back * sin;
                    }
                    else if (part != 0)
                    {
                        float side = part == 1 ? -1f : 1f, out_ = v.x * side - m.Hinge;
                        if (o.Fold > 0f)
                        {
                            // Folded: laid back along its sides.
                            float k = o.Fold;
                            v.z = Mathf.Lerp(v.z, v.z * 0.9f - out_ * 0.42f, k);
                            v.y = Mathf.Lerp(v.y, v.y - out_ * 0.10f + 0.012f, k);
                            out_ *= 1f - k * 0.93f;
                        }
                        v.x = side * (m.Hinge + out_ * cos + (o.Fold > 0f ? 0.012f * o.Fold : 0f));
                        v.y += out_ * sin;
                    }
                    f.V[at] = new Vector3(p.x + x.x * v.x + y.x * v.y + z.x * v.z, p.y + x.y * v.x + y.y * v.y + z.y * v.z, p.z + x.z * v.x + y.z * v.y + z.z * v.z);
                    if (turned) f.N[at] = q * m.N[i];
                    at++;
                }
            }
            f.Mesh.vertices = f.V;
            if (turned) f.Mesh.normals = f.N;
        }

        // ---------------------------------------------------------------- what you hear

        void Listen(Vector3 me, float dt)
        {
            bool haunted = _map.Lights.Haunted;
            if (_bed != null) _bed.volume = Mathf.MoveTowards(_bed.volume, haunted ? 0.03f : _map.Id == "saloon" ? 0.05f : 0.12f, dt * 0.05f);
            if (_batFlock != null)
            {
                _bat -= dt;
                if (_bat <= 0f)
                {
                    _bat = Random.Range(2.5f, 9f);
                    var o = _batFlock.All[Random.Range(0, _batFlock.All.Count)];
                    if ((o.At - me).sqrMagnitude < 18f * 18f) Sfx.Play(Sfx.Bat, o.At, 0.6f);
                }
            }
            if (haunted) return;
            if (_call != null)
            {
                _callIn -= dt;
                if (_callIn <= 0f)
                {
                    _callIn = _callEvery * Random.Range(0.4f, 1.8f);
                    Sfx.Play(_call(), me + Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward * Random.Range(6f, 14f) + Vector3.up * Random.Range(2f, _callUp), 0.85f);
                }
            }
            if (_far != null)
            {
                _farIn -= dt;
                if (_farIn <= 0f) { _farIn = Random.Range(14f, 40f); Sfx.Play(_far(), me + Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward * 16f + Vector3.up * 4f, 0.8f); }
            }
            if (_pigeons != null)
            {
                _coo -= dt;
                if (_coo <= 0f)
                {
                    _coo = Random.Range(5f, 14f);
                    var o = _pigeons.All[Random.Range(0, _pigeons.All.Count)];
                    if (o.Fly < 0f && (o.At - me).sqrMagnitude < 15f * 15f) Sfx.Play(Sfx.Coo, o.At, 0.7f);
                }
            }
        }
    }
}
