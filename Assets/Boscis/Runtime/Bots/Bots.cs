using UnityEngine;
using UnityEngine.AI;

namespace Boscis
{
    /// <summary>A bot proboscis monkey that wanders and runs from monsters. You can rip its nose off.</summary>
    public class RunnerBot : MonoBehaviour
    {
        public string Id { get; private set; }
        public bool Alive { get; private set; } = true;
        public Vector3 BodyCenter => transform.position + Vector3.up * 0.6f;

        NavMeshAgent _agent;
        Transform _visual;
        Vector3? _threat;
        float _repath, _bobPhase, _panic;
        static readonly string[] Names = { "Bongo", "Snoot", "Kevin", "Mango", "Honk", "Pickles", "Banana Joe", "Sir Nose", "Biscuit", "Tango" };

        public static RunnerBot Spawn(Vector3 at, int index)
        {
            var go = new GameObject("Runner");
            Vector3 p;
            GameMap.NavPoint(at, 4f, out p);
            go.transform.position = p;
            go.layer = Layers.Actor;
            var bot = go.AddComponent<RunnerBot>();
            bot.Id = Names[index % Names.Length] + (index >= Names.Length ? " " + index : "");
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
            var model = MonkeyAvatar.BuildModel(_visual, "BotFur");
            if (model != null)
            {
                Layers.SetRecursive(model, Layers.Actor);
                var nose = Make.Find(model.transform, "Nose");
                if (nose != null)
                {
                    var col = nose.gameObject.AddComponent<SphereCollider>();
                    col.isTrigger = true;
                    var r = nose.GetComponent<Renderer>();
                    if (r != null)
                    {
                        col.center = nose.InverseTransformPoint(r.bounds.center);
                        col.radius = 0.09f / Mathf.Max(0.0001f, nose.lossyScale.x);
                    }
                    var rip = nose.gameObject.AddComponent<Rippable>();
                    rip.Ripped += _ => _panic = 6f;
                }
            }
            // Floppy little arms.
            for (int i = 0; i < 2; i++)
            {
                var hand = MonkeyAvatar.BuildHand(_visual, i == 0);
                hand.transform.localPosition = new Vector3(i == 0 ? -0.3f : 0.3f, -0.45f, 0.1f);
                var arm = MonkeyAvatar.BuildArm(_visual);
                MonkeyAvatar.StretchArm(arm.transform,
                    _visual.TransformPoint(i == 0 ? MonkeyAvatar.ShoulderLeft : MonkeyAvatar.ShoulderRight), hand.transform.position);
            }
            _bobPhase = Random.value * 10f;
        }

        public void SetThreat(Vector3? threat) => _threat = threat;

        void Update()
        {
            if (!Alive || _agent == null || !_agent.isOnNavMesh) return;
            _panic -= Time.deltaTime;
            _agent.speed = _panic > 0 ? 4.6f : 3.4f;
            _repath -= Time.deltaTime;

            bool scared = _threat.HasValue && (_threat.Value - transform.position).sqrMagnitude < 11f * 11f;
            if (_repath <= 0f)
            {
                _repath = scared ? 0.4f : Random.Range(1.5f, 4f);
                Vector3 target;
                if (scared ? FleePoint(_threat.Value, out target) : Wander(out target))
                    _agent.SetDestination(target);
            }

            // Hop while moving.
            float speed = _agent.velocity.magnitude;
            _bobPhase += Time.deltaTime * (4f + speed * 2.5f);
            _visual.localPosition = new Vector3(0, 0.95f + Mathf.Abs(Mathf.Sin(_bobPhase)) * Mathf.Min(0.25f, speed * 0.06f), 0);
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

        /// <summary>Caught by a monster: goes floppy, splat, then disappears.</summary>
        public void Caught(Vector3 from)
        {
            if (!Alive) return;
            Alive = false;
            if (_agent != null) _agent.enabled = false;
            Gore.Splat(BodyCenter, (BodyCenter - from).normalized + Vector3.up, 40);
            if (Settings.Gore)
            {
                var rip = GetComponentInChildren<Rippable>();
                if (rip != null && !rip.IsRipped)
                {
                    var nose = rip.Rip();
                    if (nose != null) nose.Body.linearVelocity = Vector3.up * 3f + Random.insideUnitSphere * 2f;
                }
            }
            var body = _visual.gameObject.AddComponent<Rigidbody>();
            var col = _visual.gameObject.AddComponent<SphereCollider>();
            col.radius = 0.3f;
            col.center = new Vector3(0, -0.3f, 0);
            Vector3 push = (BodyCenter - from);
            push.y = 0;
            body.linearVelocity = push.normalized * 4f + Vector3.up * 3f;
            body.angularVelocity = Random.insideUnitSphere * 8f;
            Destroy(gameObject, 4f);
        }
    }

    public enum MonsterKind { Brute, Crawler }

    /// <summary>A bot monster that chases the nearest runner.</summary>
    public class MonsterBot : MonoBehaviour
    {
        public MonsterKind Kind { get; private set; }
        public float ReachRadius { get; private set; }
        public Vector3 ReachPoint => transform.position + Vector3.up * _reachHeight;
        public bool Frozen { get; set; }

        NavMeshAgent _agent;
        Transform _visual;
        float _reachHeight, _repath, _phase;
        Vector3? _target;

        public static MonsterBot Spawn(MonsterKind kind, Vector3 at)
        {
            var go = new GameObject("Monster_" + kind);
            Vector3 p;
            GameMap.NavPoint(at, 4f, out p);
            go.transform.position = p;
            go.layer = Layers.Actor;
            var m = go.AddComponent<MonsterBot>();
            m.Kind = kind;
            m.Build();
            return m;
        }

        void Build()
        {
            bool brute = Kind == MonsterKind.Brute;
            _agent = gameObject.AddComponent<NavMeshAgent>();
            _agent.radius = brute ? 0.6f : 0.5f;
            _agent.height = brute ? 2.3f : 0.9f;
            _agent.speed = brute ? 3.3f : 4.5f;
            _agent.acceleration = brute ? 10f : 20f;
            _agent.angularSpeed = 540f;
            _agent.stoppingDistance = 0.2f;
            _reachHeight = brute ? 1.4f : 0.6f;
            ReachRadius = brute ? 1.3f : 1.0f;

            _visual = new GameObject("Visual").transform;
            _visual.SetParent(transform, false);
            var model = Make.Model(brute ? "Brute" : "Crawler", _visual);
            if (model != null)
            {
                Make.FaceForward(model, brute ? "Tail_Teeth" : "MonsterEye_Body", "MonsterEye_Body", brute ? "Brute_Body" : "Crawler_Body");
                Layers.SetRecursive(model, Layers.Actor);
            }
            else
            {
                Make.Shape(PrimitiveType.Capsule, _visual, "Body", Vector3.up * (brute ? 1.15f : 0.45f),
                           brute ? new Vector3(1.1f, 1.15f, 0.9f) : new Vector3(0.7f, 0.45f, 1.4f), brute ? "Brute" : "Crawler");
            }
        }

        public void Chase(Vector3? target) => _target = target;

        void Update()
        {
            if (_agent == null || !_agent.isOnNavMesh) return;
            _agent.isStopped = Frozen;
            _phase += Time.deltaTime * (2f + _agent.velocity.magnitude * 2f);
            // Stompy sway for the Brute, skittery shake for the Crawler.
            _visual.localRotation = Kind == MonsterKind.Brute
                ? Quaternion.Euler(0, 0, Mathf.Sin(_phase) * 4f)
                : Quaternion.Euler(Mathf.Sin(_phase * 3f) * 3f, 0, 0);
            if (Frozen || !_target.HasValue) return;
            _repath -= Time.deltaTime;
            if (_repath > 0f) return;
            _repath = 0.2f;
            Vector3 ground = _target.Value;
            ground.y = transform.position.y;
            Vector3 p;
            // Look for floor under the target (they might be up on a desk or swinging from a rope).
            if (GameMap.NavPoint(ground, 2.5f, out p) || GameMap.NavPoint(_target.Value, 6f, out p))
                _agent.SetDestination(p);
        }
    }
}
