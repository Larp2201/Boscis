using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.XR;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// The FLOOD vote: the whole map is under water. You swim with your arms (PlayerRig.Swim), bots and monsters rise off the floor, there are reefs and fish about,
    /// and every two seconds bubbles come out of everybody's mouth, which is how they find you. Both hands on your mouth stops that, for twenty seconds.
    /// </summary>
    public sealed class Flood : MonoBehaviour
    {
        public static Flood Now { get; private set; }
        public static bool On => Now != null;
        /// <summary>The map that's being built right now is going to be under water.</summary>
        public static bool Coming { get; private set; }

        public const float Every = 2f, Longest = 20f;
        public static readonly Color Deep = new Color(0.05f, 0.34f, 0.50f), Bright = new Color(0.30f, 0.74f, 0.86f);
        static readonly int FloodId = Shader.PropertyToID("_BoscisFlood");
        const float Weight = 0.22f; // things fall slowly down here

        /// <summary>Not where you drive, ski or play ball, and not where falling is the whole point.</summary>
        public static bool Suits(int mode)
        {
            if (mode < 0) return false;
            switch ((GameMode)mode)
            {
                case GameMode.Skiing: case GameMode.Football: case GameMode.Race: case GameMode.Derby: case GameMode.DontSplash:
                case GameMode.Sumo: case GameMode.Talent: case GameMode.Parkour: case GameMode.RussianRoulette: case GameMode.ChessBattle: case GameMode.Cheated: case GameMode.Backrooms: case GameMode.Story: case GameMode.Band: case GameMode.Pirates: case GameMode.Cabin: case GameMode.Police: case GameMode.Royale: case GameMode.Wilds: return false;
                default: return true;
            }
        }

        /// <summary>Before a map is built.</summary>
        public static void Expect(bool yes)
        {
            Coming = yes;
            if (Now != null) { Destroy(Now.gameObject); Now = null; }
            Physics.gravity = new Vector3(0, yes ? -9.81f * Weight : -9.81f, 0);
            Shader.SetGlobalFloat(FloodId, yes ? 1f : 0f);
        }

        /// <summary>And after.</summary>
        public static void Fill(GameMap map)
        {
            if (!Coming) return;
            Now = new GameObject("Flood").AddComponent<Flood>();
            Now.transform.SetParent(map.transform, false);
            Now.Measure();
            foreach (var r in map.Reefs) Now.Shoal(map, r);
        }

        // ---------------------------------------------------------------- where you can swim

        Bounds _room;

        void Measure()
        {
            var t = NavMesh.CalculateTriangulation();
            if (t.vertices.Length == 0) { _room = new Bounds(Vector3.zero, Vector3.one * 400f); return; }
            _room = new Bounds(t.vertices[0], Vector3.zero);
            foreach (var v in t.vertices) _room.Encapsulate(v);
            _room.max += new Vector3(4f, 13f, 4f);
            _room.min -= new Vector3(4f, 3f, 4f);
        }

        /// <summary>The current that brings you back when you swim off the edge of the map, or out of the water.</summary>
        public Vector3 Back(Vector3 at)
        {
            Vector3 c = _room.ClosestPoint(at) - at;
            return Vector3.ClampMagnitude(c * 1.6f, 9f);
        }

        /// <summary>How high off the floor something should be that wants to be there. (Bots and monsters: NavMeshAgent.baseOffset.)</summary>
        public static float Rise(Vector3 floor, float now, float want, float tall, float dt)
        {
            RaycastHit hit;
            // Never through the ceiling.
            float room = Physics.Raycast(floor + Vector3.up * 0.6f, Vector3.up, out hit, 14f, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? hit.distance + 0.6f : 14f;
            return Mathf.MoveTowards(now, Mathf.Clamp(want, 0f, Mathf.Max(0f, room - tall - 0.1f)), dt * 2.4f);
        }

        // ---------------------------------------------------------------- fish

        static readonly string[][] Colours = { new[] { "#FF8A2A", "#FFD23A" }, new[] { "#3AA8FF", "#E8F4FF" }, new[] { "#FF5C8A", "#9A6BFF" }, new[] { "#5BE08A", "#FFE066" } };
        int _shoals;

        void Shoal(GameMap map, Vector3 at)
        {
            if (_shoals >= 9 || map.Life == null) return;
            // As wide as there's room.
            Vector3 c = at + Vector3.up * 1.5f, lo = Vector3.zero, hi = Vector3.zero;
            float[] far = new float[5];
            Vector3[] ways = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back, Vector3.up };
            for (int i = 0; i < 5; i++) { RaycastHit hit; far[i] = Physics.Raycast(c, ways[i], out hit, 6f, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? Mathf.Max(0.2f, hit.distance - 0.25f) : 6f; }
            hi = new Vector3(far[0], Mathf.Min(far[4], 2.2f), far[2]); lo = new Vector3(-far[1], -0.9f, -far[3]);
            var tank = new Bounds();
            tank.SetMinMax(c + lo, c + hi);
            if (tank.size.x < 1.5f || tank.size.z < 1.5f) return;
            map.Life.Fishes(tank, Colours[_shoals % Colours.Length]);
            _shoals++;
        }

        // ---------------------------------------------------------------- bubbles

        /// <summary>Your own breath, in seconds.</summary>
        public static float Breath { get; private set; } = Longest;
        /// <summary>You've got your hands over your mouth, and it works.</summary>
        public static bool Holding { get; private set; }
        /// <summary>For the playtest: how many times you've blown bubbles.</summary>
        public static int Blown { get; private set; }

        float _wait;
        int _told;
        readonly Dictionary<int, float> _next = new Dictionary<int, float>();
        static Game G => Game.Instance;

        void Start()
        {
            Breath = Longest;
            Holding = false;
            _wait = 0f;
            #if !UNITY_WEBGL
            // Everything sounds a long way off with water in your ears.
            var ears = FindFirstObjectByType<AudioListener>();
            if (ears != null) { _deaf = ears.gameObject.AddComponent<AudioLowPassFilter>(); _deaf.cutoffFrequency = 1500f; }
            #endif
        }

        AudioLowPassFilter _deaf;

        void OnDestroy()
        {
            if (_deaf != null) Destroy(_deaf);
            Holding = false;
            if (Now == this) Now = null;
        }

        void Update()
        {
            if (G == null || G.Player == null || Film.On) return;
            Mine(Time.deltaTime);
            foreach (var a in G.Round.Actors)
            {
                if (a.Id == G.MyId || (a.Flags & ActorFlags.Dead) != 0) continue;
                float at;
                if (!_next.TryGetValue(a.Id, out at)) { _next[a.Id] = Time.time + Random.value * Every; continue; }
                if (Time.time < at) continue;
                _next[a.Id] = Time.time + Every;
                var av = G.AvatarOf(a.Id);
                if (av == null || G.Net.Hushed(a.Id)) continue;
                Blow(av.Body.position + av.Body.rotation * new Vector3(0, -0.08f, 0.2f), av.Body.forward, 7, 0.75f);
            }
        }

        void Mine(float dt)
        {
            var p = G.Player;
            if (p.Dead || p.AsMonster.HasValue) { Holding = false; Breath = Longest; return; }
            var head = p.Camera.transform;
            Vector3 mouth = head.position + head.forward * 0.07f - head.up * 0.09f;
            bool hands = (p.LeftHandVisual.position - mouth).sqrMagnitude < 0.24f * 0.24f && (p.RightHandVisual.position - mouth).sqrMagnitude < 0.24f * 0.24f;
            _wait -= dt;
            if (hands && Breath > 0f && (Holding || Breath > 3f))
            {
                if (!Holding) Sfx.Play(Sfx.Gulp, mouth, 0.5f);
                Holding = true;
                Breath -= dt;
                int left = Mathf.CeilToInt(Breath);
                if (left <= 5 && left != _told && left > 0) { _told = left; G.ShowHud(left.ToString(), 0.9f); XRInputs.Buzz(XRNode.LeftHand, 0.4f, 0.06f); XRInputs.Buzz(XRNode.RightHand, 0.4f, 0.06f); }
                if (Breath > 0f) return;
                // That's all there was. It all comes out at once, and everybody hears it.
                Holding = false;
                Breath = 0f;
                Blow(mouth, head.forward, 34, 1f);
                _wait = Every;
                return;
            }
            Holding = false;
            _told = 0;
            Breath = Mathf.Min(Longest, Breath + dt * 2f);
            if (_wait > 0f) return;
            _wait = Every;
            Blown++;
            Blow(mouth + head.forward * 0.1f - head.up * 0.05f, head.forward, 6, 0.4f);
        }

        /// <summary>Bubbles out of a mouth: forward a bit, then up.</summary>
        public static void Blow(Vector3 at, Vector3 way, int n, float loud)
        {
            for (int i = 0; i < n; i++)
                Gore.Bubble(at + Random.insideUnitSphere * 0.035f, way * Random.Range(0.1f, 0.5f) + Vector3.up * Random.Range(0.35f, 0.9f) + Random.insideUnitSphere * 0.12f, Random.Range(0.012f, n > 20 ? 0.07f : 0.042f), Random.Range(1.4f, 3.2f));
            Sfx.Play(Sfx.Bubbles, at, loud);
        }
    }
}
