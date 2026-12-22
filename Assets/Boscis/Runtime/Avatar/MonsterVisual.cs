using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>What a monster looks like and how it walks. No thinking in here: bots, players and network copies all use it.</summary>
    public class MonsterVisual : MonoBehaviour
    {
        public MonsterKind Kind { get; private set; }
        public Transform Head { get; private set; }

        Transform _model;
        readonly List<Transform> _legs = new List<Transform>(), _arms = new List<Transform>();
        readonly Dictionary<Transform, Quaternion> _rest = new Dictionary<Transform, Quaternion>();
        readonly List<Transform> _bugs = new List<Transform>();
        MonkeyAvatar _monkey;
        FogBody _fog;
        /// <summary>The Mimic's monkey.</summary>
        public MonkeyAvatar Monkey => _monkey;
        LineRenderer _vine;
        Vector3 _vineTo;
        float _phase, _vineLeft, _wake = 1f;

        public static MonsterVisual Create(Transform parent, MonsterKind kind, int seed = 0)
        {
            var go = new GameObject("Look_" + kind);
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<MonsterVisual>();
            v.Build(kind, seed);
            return v;
        }

        void Build(MonsterKind kind, int seed)
        {
            Kind = kind;
            _phase = seed * 1.7f;
            switch (kind)
            {
                case MonsterKind.Mimic:
                    // Looks exactly like a player... until it's close.
                    _monkey = MonkeyAvatar.Create(transform, false, Layers.Actor);
                    var rng = new System.Random(seed + 5);
                    string[] hats = { "", "HatParty", "HatBeanie", "HatCowboy" };
                    _monkey.SetLook(Color.HSVToRGB((float)rng.NextDouble(), 0.6f, 0.75f), hats[rng.Next(hats.Length)], "", false);
                    _monkey.SetName(BotNames.Pick(rng.Next(100)), Color.white);
                    break;
                case MonsterKind.Umbra:
                    _fog = FogBody.Create(transform, seed);
                    break;
                case MonsterKind.Swarm:
                    for (int i = 0; i < 12; i++)
                    {
                        var b = Make.Model("SwarmBug", transform);
                        if (b == null) break;
                        b.transform.localScale = Vector3.one * (0.8f + (i % 4) * 0.12f);
                        _bugs.Add(b.transform);
                    }
                    break;
                default:
                    var m = Make.Model(kind.ToString(), transform);
                    if (m == null) return;
                    _model = m.transform;
                    foreach (Transform c in m.GetComponentsInChildren<Transform>())
                    {
                        if (c.name.Contains("_Leg")) _legs.Add(c);
                        else if (c.name.Contains("_Arm")) _arms.Add(c);
                        else if (c.name == kind + "_Head" || c.name == "Rock_Head" || c.name == "Petal_Head") Head = c;
                    }
                    if (Head != null)
                    {
                        // Eyes, teeth and jaws ride on the head; claws ride on the arms.
                        foreach (Transform c in m.GetComponentsInChildren<Transform>())
                        {
                            if (c == Head || c.parent == Head) continue;
                            if (c.name.EndsWith("_Head") || c.name.EndsWith("_Jaw") || c.name.EndsWith("Mouth") || c.name.EndsWith("_HeadHoles") || c.name.EndsWith("_HeadEyes") || c.name.EndsWith("_Maw"))
                                c.SetParent(Head, true);
                        }
                        _rest[Head] = Head.localRotation;
                    }
                    foreach (var side in new[] { "L", "R" })
                    {
                        var arm = _arms.Find(a => a.name.EndsWith("_Arm" + side));
                        if (arm == null) continue;
                        for (int i = _arms.Count - 1; i >= 0; i--)
                        {
                            var x = _arms[i];
                            if (x == arm || !x.name.EndsWith(side)) continue;
                            x.SetParent(arm, true);
                            _arms.RemoveAt(i);
                        }
                    }
                    foreach (var t in _legs) _rest[t] = t.localRotation;
                    foreach (var t in _arms) _rest[t] = t.localRotation;
                    break;
            }
            Layers.SetRecursive(gameObject, Layers.Actor);
            if (kind != MonsterKind.Mimic && kind != MonsterKind.Umbra) Make.Shadow(transform, kind == MonsterKind.BunBun ? 0.22f : kind == MonsterKind.Crawler ? 0.8f : 0.6f);
        }

        float _stun, _spark;
        /// <summary>It's a player's costume, so somebody else decides which way it stands every frame.</summary>
        public bool Worn;
        public void Stun(float seconds) => _stun = Mathf.Max(_stun, seconds);

        /// <summary>0 = curled up asleep, 1 = awake (Ore Golem looks like a rock pile while it sleeps).</summary>
        public void SetAwake(bool awake) => _wake = Mathf.MoveTowards(_wake, awake ? 1f : 0f, Time.deltaTime * 1.4f);

        /// <summary>Wilt: throw the vine at something for a moment.</summary>
        public void ThrowVine(Vector3 to, float seconds)
        {
            if (_vine == null)
            {
                var go = new GameObject("Vine") { layer = gameObject.layer };
                go.transform.SetParent(transform, false);
                _vine = go.AddComponent<LineRenderer>();
                _vine.sharedMaterial = Palette.Mat("Vine");
                _vine.widthMultiplier = 0.07f;
                _vine.positionCount = 8;
                _vine.numCapVertices = 2;
                _vine.startColor = _vine.endColor = Color.white;
            }
            _vineTo = to;
            _vineLeft = seconds;
        }

        /// <summary>A real one, not a doll in a menu: it makes noise.</summary>
        public bool Loud;
        float _voice = -1f;
        bool _hunting;

        /// <summary>It roars when it's after you, and grumbles to itself when it isn't. Bun Bun and the statue keep quiet until they chase.</summary>
        void Speak(bool chasing, float dt)
        {
            if (_voice < 0f) _voice = Random.Range(3f, 9f);
            bool now = chasing && !_hunting;
            _hunting = chasing;
            _voice -= dt;
            if (now ? _voice > 6f && _roared : _voice > 0f) return;
            _roared = chasing;
            _voice = chasing ? Random.Range(3.5f, 7f) : Random.Range(9f, 20f);
            if (!chasing && (Kind == MonsterKind.BunBun || Kind == MonsterKind.Statue || Kind == MonsterKind.Mimic)) return;
            Sfx.Play(Sfx.Voice(Kind), transform.position + Vector3.up * 1.2f, chasing ? 1f : 0.45f);
        }
        bool _roared;

        public void Animate(float speed, bool chasing)
        {
            float dt = Time.deltaTime;
            if (Loud) Speak(chasing, dt);
            var info = Monsters.Get(Kind);
            float amp = Mathf.Clamp01(speed / Mathf.Max(0.5f, info.Speed));
            _phase += dt * (1.5f + speed * (Kind == MonsterKind.Crawler ? 3.2f : 2.1f));
            if (_stun > 0f)
            {
                // Hit by a laser: stuck, shaking.
                _stun -= dt;
                var shake = _stun > 0f ? Quaternion.Euler(Random.Range(-4f, 4f), Random.Range(-5f, 5f), Random.Range(-4f, 4f)) : Quaternion.identity;
                if (Worn) transform.rotation *= shake; else transform.localRotation = shake;
                speed = 0f;
                chasing = false;
                _spark -= dt;
                if (_spark <= 0f) { _spark = 0.35f; Gore.Dust(transform.position + Vector3.up * Random.Range(0.4f, 1.6f), Random.onUnitSphere, 3); }
            }

            if (_vine != null)
            {
                _vineLeft -= dt;
                _vine.enabled = _vineLeft > 0f;
                Vector3 a = transform.position + Vector3.up * 1.2f + transform.forward * 0.3f;
                for (int i = 0; i < 8; i++)
                {
                    float t = i / 7f;
                    _vine.SetPosition(i, Vector3.Lerp(a, _vineTo, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.25f + transform.right * Mathf.Sin(t * 9f + _phase * 3f) * 0.06f);
                }
            }

            switch (Kind)
            {
                case MonsterKind.Mimic:
                    PoseWalker(_monkey, transform, _phase, speed, chasing);
                    _monkey.ShowMaw(chasing);
                    return;
                case MonsterKind.Umbra: _fog.Animate(speed, chasing); return;
                case MonsterKind.Swarm:
                    for (int i = 0; i < _bugs.Count; i++)
                    {
                        float a = _phase * 0.9f + i * 2.4f, r = 0.32f + 0.22f * Mathf.Sin(i * 3.1f + _phase * 0.5f);
                        var p = new Vector3(Mathf.Cos(a) * r, 1.05f + Mathf.Sin(a * 1.3f + i) * 0.32f, Mathf.Sin(a * 1.1f) * r);
                        Vector3 d = p - _bugs[i].localPosition;
                        _bugs[i].localPosition = p;
                        Quaternion look = d.sqrMagnitude > 1e-7f ? Quaternion.Slerp(Quaternion.LookRotation(d.normalized), Quaternion.identity, amp * 0.7f) : Quaternion.identity;
                        _bugs[i].localRotation = Quaternion.Slerp(_bugs[i].localRotation, look, dt * 8f);
                    }
                    return;
                case MonsterKind.BunBun:
                    if (_model == null) return;
                    float hop = speed > 0.2f ? Mathf.Abs(Mathf.Sin(_phase * 1.2f)) : 0f;
                    _model.localPosition = Vector3.up * hop * 0.22f;
                    _model.localRotation = Quaternion.Euler(hop > 0.02f ? Mathf.Cos(_phase * 1.2f) * 12f : Mathf.Sin(_phase) * 2f, 0, 0);
                    return;
                case MonsterKind.Statue:
                    // It never moves while you watch, so it just slides. A tiny lean when it's hunting.
                    if (_model != null) _model.localRotation = Quaternion.Euler(chasing ? 7f : 0f, 0, 0);
                    return;
            }
            if (_model == null) return;

            for (int i = 0; i < _legs.Count; i++)
            {
                var leg = _legs[i];
                if (Kind == MonsterKind.Crawler)
                {
                    // Tripod walk: legs 0 and 2 on one side move with leg 1 on the other.
                    bool left = leg.name[leg.name.Length - 2] == 'L';
                    int idx = leg.name[leg.name.Length - 1] - '0';
                    float s = Mathf.Sin(_phase * 2f + ((idx % 2 == 0) == left ? 0f : Mathf.PI));
                    leg.localRotation = Turn(leg, new Vector3(0, s * 20f * amp, (left ? -1 : 1) * Mathf.Max(0, Mathf.Cos(_phase * 2f + ((idx % 2 == 0) == left ? 0f : Mathf.PI))) * 20f * amp));
                }
                else
                {
                    bool left = leg.name.EndsWith("L");
                    leg.localRotation = Turn(leg, new Vector3(Mathf.Sin(_phase + (left ? 0 : Mathf.PI)) * 30f * amp, 0, 0));
                }
            }
            for (int i = 0; i < _arms.Count; i++)
            {
                bool left = _arms[i].name.EndsWith("L");
                float s = Mathf.Sin(_phase + (left ? Mathf.PI : 0));
                float reach = chasing ? (Kind == MonsterKind.Hollow ? -62f : Kind == MonsterKind.Gnash ? -52f : -38f) : 0f;
                float sway = Kind == MonsterKind.Wilt ? Mathf.Sin(_phase * 1.3f + i * 2f) * 12f : 0f;
                _arms[i].localRotation = Turn(_arms[i], new Vector3(s * 24f * Mathf.Max(amp, 0.12f) + reach, 0, sway));
            }
            if (Head != null) Head.localRotation = Turn(Head, new Vector3(Mathf.Sin(_phase * 2f) * 4f * amp + (chasing ? Random.Range(-1f, 1f) * (Kind == MonsterKind.Hollow ? 5f : 1.5f) : 0f), Mathf.Sin(_phase * 0.7f) * 10f, 0));
            float squash = Kind == MonsterKind.OreGolem ? Mathf.Lerp(0.42f, 1f, _wake) : 1f;
            _model.localScale = new Vector3(1f + (1f - squash) * 0.25f, squash, 1f + (1f - squash) * 0.25f);
            _model.localPosition = Vector3.up * Mathf.Abs(Mathf.Sin(_phase)) * 0.05f * amp;
        }

        /// <summary>Rotate a joint around the monster's own axes, however the part itself is turned.</summary>
        Quaternion Turn(Transform joint, Vector3 euler)
        {
            Quaternion space = Quaternion.Inverse(joint.parent.rotation) * _model.rotation;
            return space * Quaternion.Euler(euler) * Quaternion.Inverse(space) * _rest[joint];
        }

        /// <summary>A monkey running along on its knuckles (bots and the Mimic). <paramref name="feet"/> is on the floor, facing forward.</summary>
        public static void PoseWalker(MonkeyAvatar m, Transform feet, float phase, float speed, bool reach, bool holding = false, Vector3? aim = null)
        {
            float amp = Mathf.Clamp01(speed / 3f);
            float bounce = Mathf.Abs(Mathf.Sin(phase));
            Vector3 head = feet.TransformPoint(new Vector3(Mathf.Sin(phase) * 0.03f * amp, 0.72f + bounce * 0.16f * amp + Mathf.Sin(phase * 0.6f) * 0.012f, 0.03f * amp));
            var look = feet.rotation;
            var hands = new Vector3[2];
            var rots = new Quaternion[2];
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                float p = phase + (i == 0 ? 0f : Mathf.PI);
                // Idle: knuckles on the floor either side. Running: each hand plants, pulls back, swings forward.
                float swing = Mathf.Sin(p) * 0.34f * amp, lift = Mathf.Max(0f, Mathf.Cos(p)) * 0.22f * amp;
                Vector3 local = new Vector3(s * 0.27f, 0.05f + lift, 0.16f + swing);
                Quaternion rot = Quaternion.Euler(0, s * -8f, 0);
                if (reach) { local = new Vector3(s * 0.16f, 0.62f + Mathf.Sin(phase * 2f + i) * 0.05f, 0.5f); rot = Quaternion.Euler(-12f, 0, 0); }
                hands[i] = feet.TransformPoint(local);
                rots[i] = feet.rotation * rot;
            }
            if (holding)
            {
                Vector3 to = aim.HasValue ? (aim.Value - head).normalized : feet.forward;
                look = Quaternion.LookRotation(to);
                hands[1] = head + look * new Vector3(0.17f, -0.16f, 0.36f);
                rots[1] = Fist.HandFor(look, false);
            }
            if (m.Arms == 0)
            {
                // Nothing left to walk on: down on its belly, wriggling.
                head = feet.TransformPoint(new Vector3(Mathf.Sin(phase * 1.7f) * 0.05f, 0.5f + Mathf.Abs(Mathf.Sin(phase * 2.3f)) * 0.05f, 0.18f));
                look = feet.rotation * Quaternion.Euler(28f + Mathf.Sin(phase * 2.1f) * 16f, Mathf.Sin(phase * 1.3f) * 22f, Mathf.Sin(phase * 1.9f) * 12f);
            }
            m.Pose(head, look, hands[0], rots[0], hands[1], rots[1], !reach && amp < 0.05f, holding ? Curl.OnGun(0f) : (Curl)(!reach && amp < 0.05f));
        }
    }

    public static class BotNames
    {
        static readonly string[] Names = { "BONGO", "SNOOT", "KEVIN", "MANGO", "HONK", "PICKLES", "BANANA JOE", "SIR NOSE", "BISCUIT", "TANGO", "NUGGET", "BEANS", "GERALD", "WAFFLES", "DOUG" };
        public static string Pick(int i) => Names[Mathf.Abs(i) % Names.Length];
    }
}
