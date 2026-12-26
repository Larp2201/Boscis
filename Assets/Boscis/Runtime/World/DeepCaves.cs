using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace Boscis
{
    /// <summary>
    /// Digs the four deep caves (<see cref="CaveZone"/>) while you're already playing: the lab would take far too long to load otherwise.
    /// On a headset other processor cores do it and it's done before you've walked there; a browser has only one, so there it digs a piece at a
    /// time once you go down the mine. Then it works out where a monster can walk, and only draws the rock around you.
    /// </summary>
    public class DeepCaves : MonoBehaviour
    {
        const float Cell = 0.9f;
        const int Chunk = 16;
#if UNITY_WEBGL && !UNITY_EDITOR
        const bool Helpers = false;
#else
        const bool Helpers = true;
#endif
        enum Step { Waiting, Digging, Paths, Ready }

        sealed class Cooking { public Task Task; public GameObject Go; public Mesh Mesh; }

        sealed class Dig
        {
            public CaveZone Zone;
            public Transform Root;
            public Step At;
            public GameObject Shut;
            public readonly List<CaveMesh.Part> Parts = new List<CaveMesh.Part>();
            public readonly List<Cooking> Pots = new List<Cooking>();
            public readonly List<Renderer> Looks = new List<Renderer>();
            public volatile bool Dug;
            public Task Digger;
            public int Next, Took, Verts;
            public float Began;
            public NavMeshData Paths;
            public NavMeshDataInstance On;
            public AsyncOperation Thinking;
        }

        readonly List<Dig> _digs = new List<Dig>();
        float _look, _ask;
        int _hurry = -1;

        public static DeepCaves Create(Transform parent)
        {
            var d = new GameObject("DeepCaves").AddComponent<DeepCaves>();
            d.transform.SetParent(parent, false);
            return d;
        }

        /// <summary>One more cave; its decoration is under <paramref name="root"/> already, and <paramref name="shut"/> keeps you out until it's dug.</summary>
        public void Add(CaveZone zone, Transform root, GameObject shut)
        {
            var d = new Dig { Zone = zone, Root = root, Shut = shut };
            foreach (var r in root.GetComponentsInChildren<Renderer>()) if (r.enabled) { d.Looks.Add(r); r.enabled = false; }
            _digs.Add(d);
        }

        /// <summary>Is there a floor to stand on? (1 to 4; the mine, 0, always is.)</summary>
        public bool Ready(int depth) => depth <= 0 || depth > _digs.Count || _digs[depth - 1].At == Step.Ready;
        /// <summary>Somebody's on their way there.</summary>
        public void Hurry(int depth) => _hurry = depth;

        void Update()
        {
            var g = Game.Instance;
            if (g == null || g.Player == null || g.Map == null) return;
            Vector3 me = g.Player.HeadPosition;
            _look -= Time.deltaTime;
            if (_look <= 0f) { _look = 0.25f; Look(me); }
            Air(me);
            _ask -= Time.deltaTime;
            if (_ask <= 0f) { _ask = 0.5f; Ask(g); }
            foreach (var d in _digs)
            {
                if (d.At == Step.Waiting || d.At == Step.Ready) continue;
                Work(d, _hurry == d.Zone.Depth ? 0.03f : 0.004f);
                return;
            }
        }

        float _air;

        /// <summary>What floats round you: spores, snow, sparks.</summary>
        void Air(Vector3 me)
        {
            _air -= Time.deltaTime;
            if (_air > 0f) return;
            _air = 0.12f;
            var z = CaveZone.At(me);
            if (z == null || z.Depth == 1) return;
            Vector3 at = me + new Vector3(Random.Range(-6f, 6f), Random.Range(-1f, 3f), Random.Range(-6f, 6f));
            if (z.Plan.Distance(at) > -0.2f) return;
            if (z.Depth == 2) Gore.Spore(at, Random.insideUnitSphere * 0.15f, 5f);
            else if (z.Depth == 3) Gore.Flake(at, Vector3.down * 0.25f + Random.insideUnitSphere * 0.12f, 5f);
            else Gore.Flame(at + Vector3.down, Vector3.up * Random.Range(0.3f, 0.9f) + Random.insideUnitSphere * 0.2f, 2.6f, Random.Range(0.015f, 0.035f));
        }

        /// <summary>Which one is next?</summary>
        void Ask(Game g)
        {
            foreach (var d in _digs) if (d.At == Step.Digging || d.At == Step.Paths) return;
            Dig next = null;
            foreach (var d in _digs)
            {
                if (d.At != Step.Waiting) continue;
                if (Helpers || _hurry == d.Zone.Depth || Close(g, d.Zone)) { next = d; if (_hurry == d.Zone.Depth) break; if (_hurry < 0) break; }
            }
            if (next == null) return;
            next.At = Step.Digging;
            next.Began = Time.realtimeSinceStartup;
            if (Helpers) { var d = next; d.Digger = Task.Run(() => DigAll(d)); }
        }

        /// <summary>Somebody's in the cave before this one, or in this one.</summary>
        static bool Close(Game g, CaveZone z)
        {
            System.Func<Vector3, bool> near = p =>
            {
                if (p.z > -60f) return false;
                var at = CaveZone.At(p);
                return (at == null ? p.z > -120f ? 0 : z.Depth : at.Depth) >= z.Depth - 1;
            };
            if (near(g.Player.HeadPosition)) return true;
            if (g.IsHost && g.Mode != null) foreach (var a in g.Mode.Actors) if (!a.IsBot && near(a.Body)) return true;
            return false;
        }

        static int Wide(CaveZone z) => Mathf.CeilToInt((z.Max.x - z.Min.x) / Cell);
        static int Deep(CaveZone z) => Mathf.CeilToInt((z.Max.z - z.Min.z) / Cell);
        static int Across(CaveZone z) => (Wide(z) + Chunk - 1) / Chunk;
        static int Pieces(CaveZone z) => Across(z) * ((Deep(z) + Chunk - 1) / Chunk);

        static void DigOne(CaveZone z, int piece, List<CaveMesh.Part> into)
        {
            if (piece == Pieces(z)) into.Add(z.Plan.Spikes());
            else z.Plan.DigPiece(z.Min, z.Max, Cell, piece % Across(z) * Chunk, piece / Across(z) * Chunk, Chunk, into);
        }

        /// <summary>On another core.</summary>
        static void DigAll(Dig d)
        {
            var some = new List<CaveMesh.Part>();
            for (int i = 0; i <= Pieces(d.Zone); i++)
            {
                some.Clear();
                DigOne(d.Zone, i, some);
                lock (d.Parts) d.Parts.AddRange(some);
            }
            d.Dug = true;
        }

        void Work(Dig d, float budget)
        {
            if (d.At == Step.Paths) { Think(d); return; }
            float began = Time.realtimeSinceStartup;
            if (d.Digger != null && d.Digger.IsFaulted) { Debug.LogException(d.Digger.Exception); d.Digger = null; d.Dug = true; }
            do
            {
                if (!Helpers && !d.Dug)
                {
                    DigOne(d.Zone, d.Next++, d.Parts);
                    d.Dug = d.Next > Pieces(d.Zone);
                }
                CaveMesh.Part part = null;
                lock (d.Parts) if (d.Took < d.Parts.Count) { part = d.Parts[d.Took]; d.Parts[d.Took++] = null; }
                if (part == null) break;
                if (part.Points.Count == 0) continue;
                d.Verts += part.Points.Count;
                var mesh = CaveMesh.Pour(part);
                var go = CaveMesh.Show(part, mesh, d.Root, d.Zone.Rock, d.Zone.Ground, !Helpers);
                var r = go.GetComponent<MeshRenderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.enabled = false;
                d.Looks.Add(r);
                if (Helpers)
                {
                    int id = mesh.GetInstanceID();
                    d.Pots.Add(new Cooking { Go = go, Mesh = mesh, Task = Task.Run(() => Physics.BakeMesh(id, false)) });
                }
            }
            while (Time.realtimeSinceStartup - began < budget);
            for (int i = d.Pots.Count - 1; i >= 0; i--)
            {
                var pot = d.Pots[i];
                if (!pot.Task.IsCompleted) continue;
                pot.Go.AddComponent<MeshCollider>().sharedMesh = pot.Mesh;
                d.Pots.RemoveAt(i);
                if (Time.realtimeSinceStartup - began > budget) break;
            }
            bool all;
            lock (d.Parts) all = d.Dug && d.Took >= d.Parts.Count;
            if (!all || d.Pots.Count > 0) return;
            d.Parts.Clear();
            d.At = Step.Paths;
            _look = 0f;
            Paths(d);
        }

        /// <summary>Where its monster can go. Coarser than in the lab: there's a lot of it, and nothing fiddly.</summary>
        void Paths(Dig d)
        {
            Physics.SyncTransforms();
            var marks = new List<NavMeshBuildMarkup>();
            foreach (var m in d.Root.GetComponentsInChildren<NavMeshModifier>())
                marks.Add(new NavMeshBuildMarkup { root = m.transform, overrideArea = m.overrideArea, area = m.area, ignoreFromBuild = m.ignoreFromBuild });
            var from = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(d.Root, Layers.WorldMask, NavMeshCollectGeometry.PhysicsColliders, 0, marks, from);
            var s = Walkable.Settings(0.25f);
            var box = new Bounds();
            box.SetMinMax(d.Zone.Min - Vector3.one, d.Zone.Max + Vector3.one);
            d.Paths = new NavMeshData(s.agentTypeID);
            d.On = NavMesh.AddNavMeshData(d.Paths);
            d.Thinking = NavMeshBuilder.UpdateNavMeshDataAsync(d.Paths, s, from, box);
        }

        void Think(Dig d)
        {
            if (d.Thinking != null && !d.Thinking.isDone) return;
            d.Thinking = null;
            d.At = Step.Ready;
            if (d.Shut != null) Destroy(d.Shut);
            if (_hurry == d.Zone.Depth) _hurry = -1;
            Debug.Log("[Boscis] " + d.Zone.Name + " dug: " + d.Looks.Count + " pieces, " + d.Verts + " points, " + (Time.realtimeSinceStartup - d.Began).ToString("F1") + " s");
            // Everything that matters has to be on one path.
            var spots = new List<Vector3>(d.Zone.Walk) { d.Zone.Station + (d.Zone.Faces - d.Zone.Station).normalized * 3f };
            foreach (var p in spots) if (!Walkable.Joined(d.Zone.Nest, p)) Debug.LogWarning("[Boscis] CUTOFF " + d.Zone.Name + " " + p.ToString("F1") + " can't be walked to from the nest");
        }

        /// <summary>Only what's round you is drawn.</summary>
        void Look(Vector3 me)
        {
            foreach (var d in _digs)
            {
                bool here = me.z < -60f && me.x > d.Zone.Min.x - 60f && me.x < d.Zone.Max.x + 60f && me.z > d.Zone.Min.z - 60f && me.z < d.Zone.Max.z + 60f;
                float far = Game.Instance.Map.Lights.See + 6f;
                for (int i = d.Looks.Count - 1; i >= 0; i--)
                {
                    var r = d.Looks[i];
                    if (r == null) { d.Looks.RemoveAt(i); continue; }
                    bool on = here && r.bounds.SqrDistance(me) < far * far;
                    if (r.enabled != on) r.enabled = on;
                }
            }
        }

        void OnDisable() { foreach (var d in _digs) d.On.Remove(); }
        void OnDestroy() { foreach (var d in _digs) if (d.Paths != null) Destroy(d.Paths); }
    }

    /// <summary>Don't touch it. (The one that sleeps in it doesn't mind.)</summary>
    public class LavaPool : MonoBehaviour
    {
        Vector3 _at;
        float _wide, _pop, _burnt;
        System.Func<Pose> _back;
        AudioSource _hum;

        public static void Create(Transform parent, Vector3 at, float wide, System.Func<Pose> back)
        {
            var l = new GameObject("LavaPool").AddComponent<LavaPool>();
            l.transform.SetParent(parent, false);
            l.transform.localPosition = at;
            l._at = at;
            l._wide = wide;
            l._back = back;
            l._hum = Sfx.Looped(l.gameObject, Sfx.JetLoop, 0f, true);
        }

        void Update()
        {
            var g = Game.Instance;
            if (g == null || g.Player == null) return;
            Vector3 me = g.Player.HeadPosition;
            float away = new Vector2(me.x - _at.x, me.z - _at.z).magnitude;
            if (_hum != null) _hum.volume = Mathf.Abs(me.y - _at.y) < 20f ? 0.35f * Mathf.Clamp01((_wide + 14f - away) / 14f) : 0f;
            if (Mathf.Abs(me.y - _at.y) > 25f || away > 60f) return;
            _pop -= Time.deltaTime;
            if (_pop <= 0f)
            {
                _pop = Random.Range(0.05f, 0.3f);
                Vector3 p = _at + Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward * _wide * Mathf.Sqrt(Random.value) * 0.95f;
                Gore.Flame(p, Vector3.up * Random.Range(0.5f, 2.2f) + Random.insideUnitSphere * 0.4f, Random.Range(0.5f, 1.1f), Random.Range(0.06f, 0.16f));
            }
            if (away > _wide || g.Player.Dead || g.Player.AsMonster == Core.MonsterKind.Cinder || Time.time - _burnt < 1f) return;
            float low = me.y - 0.55f - _at.y;
            if (low > 0.05f || low < -3f) return;
            _burnt = Time.time;
            for (int i = 0; i < 24; i++) Gore.Flame(me + Vector3.down * 0.4f, Random.insideUnitSphere * 2f + Vector3.up * 2.5f, Random.Range(0.4f, 1f), Random.Range(0.1f, 0.25f));
            Sfx.Play(Sfx.Hiss, me);
            Sfx.Play(Sfx.Scream, me, 0.5f);
            g.Player.Buzz(1f, 0.5f);
            var to = _back();
            g.Player.Teleport(to.position, to.rotation.eulerAngles.y);
        }
    }

    /// <summary>A mushroom like a trampoline: land on it and up you go.</summary>
    public class Bouncy : MonoBehaviour
    {
        float _high, _wide, _wait, _squash;
        Vector3 _size;
        static readonly List<Bouncy> All = new List<Bouncy>();

        public static void Add(GameObject go, float high, float wide)
        {
            var b = go.AddComponent<Bouncy>();
            b._high = high;
            b._wide = wide;
            b._size = go.transform.localScale;
        }
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Update()
        {
            _wait -= Time.deltaTime;
            if (_squash > 0f)
            {
                _squash -= Time.deltaTime;
                float k = Mathf.Max(0f, _squash) / 0.6f, s = Mathf.Sin(k * 18f) * k * 0.22f;
                transform.localScale = new Vector3(_size.x * (1f + s * 0.6f), _size.y * (1f - s), _size.z * (1f + s * 0.6f));
            }
            var g = Game.Instance;
            if (_wait > 0f || g == null || g.Player == null || g.Player.Dead) return;
            Vector3 feet = g.Player.HeadPosition + Vector3.down * 0.55f, d = feet - transform.position;
            if (d.y < _high - 0.5f || d.y > _high + 0.5f || d.x * d.x + d.z * d.z > _wide * _wide) return;
            if (g.Player.Body.linearVelocity.y > 1f || g.Player.Body.isKinematic) return;
            _wait = 0.5f;
            _squash = 0.6f;
            Vector3 v = g.Player.Body.linearVelocity;
            g.Player.Push(Vector3.up * (9.5f - v.y));
            g.Player.Buzz(0.5f, 0.12f);
            Sfx.Play(Sfx.Squeak, transform.position, 0.8f);
            Sfx.Play(Sfx.Whoosh2, transform.position, 0.35f);
            for (int i = 0; i < 14; i++) Gore.Spore(transform.position + Vector3.up * _high, Random.onUnitSphere * 1.6f + Vector3.up, 1.6f);
        }
    }
}
