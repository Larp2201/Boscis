using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Boscis
{
    /// <summary>A bot proboscis monkey: wanders, runs from monsters. Its nose and arms can be ripped off.</summary>
    public class RunnerBot : MonoBehaviour
    {
        public string Id { get; private set; }
        public bool Alive { get; private set; } = true;
        public Vector3 BodyCenter => _visual != null ? _visual.position + Vector3.down * 0.3f : transform.position + Vector3.up * 0.6f;

        NavMeshAgent _agent;
        Transform _visual;
        Vector3? _threat;
        float _repath, _bobPhase, _panic;
        bool _wander;
        Rigidbody _ragdoll;
        readonly List<Transform> _arms = new List<Transform>(), _hands = new List<Transform>();
        static readonly string[] Names = { "BONGO", "SNOOT", "KEVIN", "MANGO", "HONK", "PICKLES", "BANANA JOE", "SIR NOSE", "BISCUIT", "TANGO", "NUGGET", "BEANS" };

        public static RunnerBot Spawn(Vector3 at, int index, bool wander = false)
        {
            var go = new GameObject("Runner");
            Vector3 p;
            GameMap.NavPoint(at, 4f, out p);
            go.transform.position = p;
            go.layer = Layers.Actor;
            var bot = go.AddComponent<RunnerBot>();
            bot.Id = Names[index % Names.Length] + (index >= Names.Length ? " " + index : "");
            bot._wander = wander;
            bot.Build();
            return bot;
        }

        void Build()
        {
            _agent = gameObject.AddComponent<NavMeshAgent>();
            _agent.radius = 0.3f;
            _agent.height = 1.2f;
            _agent.speed = 3.4f;
            _agent.acceleration = 14f;
            _agent.angularSpeed = 720f;
            _agent.stoppingDistance = 0.3f;

            _visual = new GameObject("Visual").transform;
            _visual.SetParent(transform, false);
            _visual.localPosition = new Vector3(0, 0.95f, 0);
            var look = MonkeyLook.Build(_visual, false, "BotFur");
            var hue = Color.HSVToRGB(Random.Range(0.02f, 0.1f), Random.Range(0.5f, 0.8f), Random.Range(0.5f, 0.85f));
            string[] hats = { "", "", "HatParty", "HatBeanie", "HatCowboy", "HatPropeller" };
            look.Apply(hue, hats[Random.Range(0, hats.Length)], Random.value < 0.2f ? "Glasses" : "", false);
            Layers.SetRecursive(_visual.gameObject, Layers.Actor);

            if (look.Nose != null) MakeRippable(look.Nose.gameObject, 0.09f, false);

            // Arms (rippable) with hands at the end.
            for (int i = 0; i < 2; i++)
            {
                bool left = i == 0;
                var arm = MonkeyLook.BuildArm(_visual).transform;
                arm.GetComponent<Renderer>().sharedMaterial = look.FurMaterial;
                var shoulder = left ? MonkeyLook.ShoulderLeft : MonkeyLook.ShoulderRight;
                var handPos = shoulder + new Vector3(left ? -0.12f : 0.12f, -0.38f, 0.12f);
                arm.localPosition = (shoulder + handPos) * 0.5f;
                arm.localRotation = Quaternion.FromToRotation(Vector3.up, (handPos - shoulder).normalized);
                arm.localScale = new Vector3(0.075f, (handPos - shoulder).magnitude * 0.5f + 0.02f, 0.075f);
                var hand = MonkeyLook.BuildHand(arm, left).transform;
                hand.position = _visual.TransformPoint(handPos);
                hand.localScale = new Vector3((left ? -1f : 1f) / arm.localScale.x, 1f / arm.localScale.y, 1f / arm.localScale.z);
                Layers.SetRecursive(arm.gameObject, Layers.Actor);
                MakeRippable(arm.gameObject, 0.12f, true);
                _arms.Add(arm);
                _hands.Add(hand);
            }
            _bobPhase = Random.value * 10f;
        }

        void MakeRippable(GameObject part, float radius, bool limb)
        {
            var col = part.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = radius / Mathf.Max(0.0001f, part.transform.lossyScale.x);
            var rip = part.AddComponent<Rippable>();
            rip.IsLimb = limb;
            rip.Ripped += r =>
            {
                _panic = 8f;
                Sfx.Play(Sfx.Splat, r.transform.position);
                if (limb && _arms.Contains(r.transform)) _arms.Remove(r.transform);
            };
        }

        public void SetThreat(Vector3? threat) => _threat = threat;

        void Update()
        {
            if (!Alive || _ragdoll != null || _agent == null || !_agent.enabled || !_agent.isOnNavMesh) return;
            _panic -= Time.deltaTime;
            _agent.speed = _panic > 0 ? 4.8f : 3.4f;
            _repath -= Time.deltaTime;

            bool scared = _threat.HasValue && (_threat.Value - transform.position).sqrMagnitude < 12f * 12f;
            if (_repath <= 0f)
            {
                _repath = scared ? 0.4f : Random.Range(1.5f, 4f);
                Vector3 target;
                if (scared ? FleePoint(_threat.Value, out target) : Wander(out target))
                    _agent.SetDestination(target);
            }

            float speed = _agent.velocity.magnitude;
            _bobPhase += Time.deltaTime * (4f + speed * 2.5f);
            _visual.localPosition = new Vector3(0, 0.95f + Mathf.Abs(Mathf.Sin(_bobPhase)) * Mathf.Min(0.25f, speed * 0.06f), 0);
            // Arms swing while running.
            for (int i = 0; i < _arms.Count; i++)
                if (_arms[i] != null && _arms[i].parent == _visual)
                    _arms[i].localRotation = Quaternion.Euler(Mathf.Sin(_bobPhase + i * Mathf.PI) * Mathf.Min(40f, speed * 12f), 0, (i == 0 ? -1 : 1) * 15f);
        }

        bool Wander(out Vector3 target)
        {
            Vector3 random = transform.position + Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward * Random.Range(3f, 9f);
            return GameMap.NavPoint(random, 2f, out target);
        }

        bool FleePoint(Vector3 threat, out Vector3 best)
        {
            best = transform.position;
            float bestScore = float.MinValue;
            Vector3 away = transform.position - threat;
            away.y = 0;
            for (int i = 0; i < 10; i++)
            {
                Vector3 dir = Quaternion.Euler(0, i * 36f, 0) * Vector3.forward;
                Vector3 p;
                if (!GameMap.NavPoint(transform.position + dir * 7f, 1.5f, out p)) continue;
                if (Mathf.Abs(p.y - transform.position.y) > 1.5f) continue;
                float score = (p - threat).magnitude + Vector3.Dot(dir, away.normalized) * 3f + Random.value;
                if (score > bestScore) { bestScore = score; best = p; }
            }
            return bestScore > float.MinValue;
        }

        /// <summary>Turn into a floppy physics body (sandbox welding, getting caught).</summary>
        public Rigidbody MakeRagdoll()
        {
            if (_ragdoll != null) return _ragdoll;
            if (_agent != null) _agent.enabled = false;
            _ragdoll = gameObject.AddComponent<Rigidbody>();
            _ragdoll.mass = 25f;
            _ragdoll.interpolation = RigidbodyInterpolation.Interpolate;
            var col = gameObject.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, 0.75f, 0);
            col.height = 1.1f;
            col.radius = 0.25f;
            gameObject.layer = Layers.World;
            Grabbable.MakeProp(gameObject, 25f).despawnAfter = 0f;
            return _ragdoll;
        }

        /// <summary>Caught by a monster: blood, goes floppy, disappears after a while.</summary>
        public void Caught(Vector3 from)
        {
            if (!Alive) return;
            Alive = false;
            Vector3 dir = (BodyCenter - from).normalized + Vector3.up;
            Gore.Burst(BodyCenter, dir, 70);
            Sfx.Play(Sfx.Splat, BodyCenter);
            if (Save.Gore)
            {
                foreach (var rip in GetComponentsInChildren<Rippable>())
                {
                    if (rip.IsRipped || Random.value < 0.4f) continue;
                    var part = rip.Rip();
                    if (part != null) part.Body.linearVelocity = dir * 3f + Random.insideUnitSphere * 2f;
                }
            }
            var body = MakeRagdoll();
            Vector3 push = BodyCenter - from;
            push.y = 0;
            body.linearVelocity = push.normalized * 4f + Vector3.up * 3f;
            body.angularVelocity = Random.insideUnitSphere * 6f;
            Destroy(gameObject, 8f);
        }
    }

    public enum MonsterKind { Brute, Crawler, Statue }

    /// <summary>
    /// A monster: patrols, chases what it sees or hears, searches where it last saw you.
    /// Faces where it walks and animates its legs. The Statue only moves when you're not looking at it.
    /// </summary>
    public class MonsterBot : MonoBehaviour
    {
        public enum State { Patrol, Chase, Search }

        public MonsterKind Kind { get; private set; }
        public float ReachRadius { get; private set; }
        public Vector3 ReachPoint => transform.position + Vector3.up * _reachHeight + transform.forward * 0.3f;
        public bool Frozen { get; set; }
        public State Mode { get; private set; } = State.Patrol;

        NavMeshAgent _agent;
        Transform _visual, _model;
        float _reachHeight, _repath, _phase, _searchLeft, _growlCooldown, _baseSpeed;
        Vector3 _lastSeen, _home;
        Vector3? _forced;
        readonly List<Transform> _legs = new List<Transform>(), _arms = new List<Transform>();
        readonly Dictionary<Transform, Quaternion> _rest = new Dictionary<Transform, Quaternion>();
        Transform _head;
        bool _seenByPlayer;

        public static MonsterBot Spawn(MonsterKind kind, Vector3 at)
        {
            var go = new GameObject("Monster_" + kind);
            Vector3 p;
            GameMap.NavPoint(at, 5f, out p);
            go.transform.position = p;
            go.layer = Layers.Actor;
            var m = go.AddComponent<MonsterBot>();
            m.Kind = kind;
            m._home = p;
            m.Build();
            return m;
        }

        void Build()
        {
            _agent = gameObject.AddComponent<NavMeshAgent>();
            _agent.updateRotation = false; // we turn the body ourselves so it always faces where it's going
            switch (Kind)
            {
                case MonsterKind.Brute: _baseSpeed = 3.2f; _agent.radius = 0.6f; _agent.height = 2.3f; _reachHeight = 1.3f; ReachRadius = 1.35f; break;
                case MonsterKind.Crawler: _baseSpeed = 4.6f; _agent.radius = 0.5f; _agent.height = 0.9f; _reachHeight = 0.55f; ReachRadius = 1.05f; break;
                default: _baseSpeed = 7f; _agent.radius = 0.35f; _agent.height = 2.2f; _reachHeight = 1.3f; ReachRadius = 1.1f; break;
            }
            _agent.speed = _baseSpeed;
            _agent.acceleration = Kind == MonsterKind.Crawler ? 24f : 12f;
            _agent.angularSpeed = 0f;
            _agent.stoppingDistance = 0.3f;
            _agent.autoBraking = false;

            _visual = new GameObject("Visual").transform;
            _visual.SetParent(transform, false);
            string model = Kind == MonsterKind.Brute ? "Brute" : Kind == MonsterKind.Crawler ? "Crawler" : "Statue";
            var go = Make.Model(model, _visual);
            if (go != null)
            {
                _model = go.transform;
                string front = Kind == MonsterKind.Brute ? "Teeth_Head" : Kind == MonsterKind.Crawler ? "Teeth_Body" : "Statue_Body";
                string top = Kind == MonsterKind.Brute ? "MonsterEye_Head" : Kind == MonsterKind.Crawler ? "MonsterEye_Body" : "Statue_Body";
                string bottom = Kind == MonsterKind.Brute ? "Brute_LegL" : Kind == MonsterKind.Crawler ? "Crawler_LegL1" : "Statue_Body";
                Orient.FaceForward(go, front, top, bottom);
                foreach (Transform c in go.GetComponentsInChildren<Transform>())
                {
                    if (c.name.Contains("_Leg")) _legs.Add(c);
                    else if (c.name.Contains("_Arm")) _arms.Add(c);
                    else if (c.name == "Brute_Head") _head = c;
                }
                foreach (var t in _legs) _rest[t] = t.localRotation;
                foreach (var t in _arms) _rest[t] = t.localRotation;
                if (_head != null)
                {
                    _rest[_head] = _head.localRotation;
                    foreach (var n in new[] { "MonsterEye_Head", "Teeth_Head" })
                    {
                        var part = Make.Find(go.transform, n);
                        if (part != null) part.SetParent(_head, true);
                    }
                }
                Layers.SetRecursive(go, Layers.Actor);
            }
            else
            {
                Make.Shape(PrimitiveType.Capsule, _visual, "Body", Vector3.up * 1.1f, new Vector3(1.0f, 1.1f, 0.8f), "Brute");
            }
            var body = gameObject.AddComponent<CapsuleCollider>();
            body.isTrigger = true;
            body.center = Vector3.up * _agent.height * 0.5f;
            body.height = _agent.height;
            body.radius = _agent.radius;
        }

        /// <summary>Tell the monster exactly where to go (Bot is Monster mode).</summary>
        public void Chase(Vector3? target) => _forced = target;

        /// <summary>Story/backrooms: the monster picks its own target from these if it can see or hear them.</summary>
        public void Hunt(IList<Vector3> targets)
        {
            if (Frozen) return;
            Vector3 eye = transform.position + Vector3.up * Mathf.Max(0.6f, _reachHeight + 0.4f);
            float best = float.MaxValue;
            bool found = false;
            foreach (var t in targets)
            {
                float d = (t - transform.position).magnitude;
                bool hear = d < 5f;
                bool see = d < 22f && Vector3.Dot(transform.forward, (t - eye).normalized) > -0.2f
                           && !Physics.Linecast(eye, t, Layers.WorldMask, QueryTriggerInteraction.Ignore);
                if ((hear || see) && d < best) { best = d; _lastSeen = t; found = true; }
            }
            if (found)
            {
                if (Mode != State.Chase && _growlCooldown <= 0f) { Sfx.Play(Sfx.Growl, transform.position, 0.9f); _growlCooldown = 6f; }
                Mode = State.Chase;
                _searchLeft = 6f;
            }
            else if (Mode == State.Chase) Mode = State.Search;
        }

        void Update()
        {
            if (_agent == null || !_agent.isOnNavMesh) return;
            _growlCooldown -= Time.deltaTime;

            // The Statue freezes whenever the player is looking at it.
            if (Kind == MonsterKind.Statue)
            {
                var p = Game.Instance != null ? Game.Instance.Player : null;
                _seenByPlayer = false;
                if (p != null)
                {
                    Vector3 c = transform.position + Vector3.up * 1.4f;
                    Vector3 to = c - p.HeadPosition;
                    _seenByPlayer = Vector3.Dot(p.Camera.transform.forward, to.normalized) > 0.55f && to.magnitude < 30f
                                    && !Physics.Linecast(p.HeadPosition, c, Layers.WorldMask, QueryTriggerInteraction.Ignore);
                }
            }
            bool stopped = Frozen || _seenByPlayer;
            _agent.isStopped = stopped;
            if (stopped) { Animate(0f); return; }

            _repath -= Time.deltaTime;
            if (_repath <= 0f)
            {
                _repath = 0.25f;
                Vector3 goal;
                if (_forced.HasValue) { goal = _forced.Value; Mode = State.Chase; }
                else if (Mode == State.Chase) goal = _lastSeen;
                else if (Mode == State.Search)
                {
                    _searchLeft -= 0.25f;
                    goal = _lastSeen;
                    if (_searchLeft <= 0f || (transform.position - _lastSeen).sqrMagnitude < 1.5f) Mode = State.Patrol;
                }
                else
                {
                    if (!_agent.hasPath || _agent.remainingDistance < 1f)
                    {
                        Vector3 rnd = _home + Quaternion.Euler(0, Random.Range(0, 360f), 0) * Vector3.forward * Random.Range(4f, 20f);
                        Vector3 np;
                        if (GameMap.NavPoint(rnd, 3f, out np)) _agent.SetDestination(np);
                    }
                    goal = Vector3.zero;
                }
                if (Mode != State.Patrol || _forced.HasValue)
                {
                    Vector3 ground = goal;
                    ground.y = transform.position.y;
                    Vector3 np;
                    if (GameMap.NavPoint(ground, 2.5f, out np) || GameMap.NavPoint(goal, 6f, out np)) _agent.SetDestination(np);
                }
            }

            // Lunge when close.
            float dist = _agent.hasPath ? _agent.remainingDistance : 99f;
            float chaseBoost = Mode == State.Chase ? 1.25f : 0.6f;
            _agent.speed = _baseSpeed * chaseBoost * (Mode == State.Chase && dist < 3f ? 1.4f : 1f);

            // Face the way we're moving.
            Vector3 v = _agent.velocity;
            v.y = 0;
            if (v.sqrMagnitude > 0.05f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(v.normalized), Time.deltaTime * 8f);
            Animate(v.magnitude);
        }

        void Animate(float speed)
        {
            _phase += Time.deltaTime * (1.5f + speed * (Kind == MonsterKind.Crawler ? 3.2f : 2.2f));
            float amp = Mathf.Clamp01(speed / Mathf.Max(0.1f, _baseSpeed));
            for (int i = 0; i < _legs.Count; i++)
            {
                var leg = _legs[i];
                if (leg == null) continue;
                bool left = Kind == MonsterKind.Crawler ? leg.name[leg.name.Length - 2] == 'L' : leg.name.EndsWith("L");
                float s;
                if (Kind == MonsterKind.Crawler)
                {
                    // Tripod gait: legs 0 and 2 on one side move with leg 1 on the other.
                    int idx = leg.name[leg.name.Length - 1] - '0';
                    float off = ((idx % 2 == 0) == left) ? 0f : Mathf.PI;
                    s = Mathf.Sin(_phase * 2f + off);
                    leg.localRotation = _rest[leg] * Quaternion.Euler(0, 0, (left ? 1 : -1) * Mathf.Max(0, s) * 25f * amp) * Quaternion.Euler(s * 22f * amp, 0, 0);
                }
                else
                {
                    s = Mathf.Sin(_phase + (left ? 0 : Mathf.PI));
                    leg.localRotation = _rest[leg] * Quaternion.Euler(s * 32f * amp, 0, 0);
                }
            }
            for (int i = 0; i < _arms.Count; i++)
            {
                var arm = _arms[i];
                if (arm == null) continue;
                bool left = arm.name.EndsWith("L");
                float s = Mathf.Sin(_phase + (left ? Mathf.PI : 0));
                float reach = Mode == State.Chase ? -35f : 0f;
                arm.localRotation = _rest[arm] * Quaternion.Euler(s * 28f * amp + reach, 0, 0);
            }
            if (_head != null) _head.localRotation = _rest[_head] * Quaternion.Euler(Mathf.Sin(_phase * 2f) * 4f * amp, Mathf.Sin(_phase * 0.7f) * 10f, 0);
            _visual.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(_phase)) * 0.06f * amp, 0);
        }
    }
}
