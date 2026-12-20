using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace Boscis
{
    /// <summary>Anything you can pick up and throw (ripped noses, props).</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Grabbable : MonoBehaviour
    {
        public Rigidbody Body { get; private set; }
        public HandGrab HeldBy { get; set; }
        public float despawnAfter = 90f;
        float _age;

        void Awake() => Body = GetComponent<Rigidbody>();

        void Update()
        {
            if (HeldBy != null) { _age = 0; return; }
            _age += Time.deltaTime;
            if (despawnAfter > 0 && _age > despawnAfter) Destroy(gameObject);
        }
    }

    /// <summary>A body part that comes off when grabbed (noses for now; arms later for Sandbox).</summary>
    public class Rippable : MonoBehaviour
    {
        public System.Action<Rippable> Ripped;
        public bool IsRipped { get; private set; }

        public Grabbable Rip()
        {
            if (IsRipped) return null;
            IsRipped = true;
            var t = transform;
            Vector3 attach = t.position;

            // Stump left behind.
            if (Settings.Gore)
            {
                var stump = Make.Shape(PrimitiveType.Sphere, t.parent, "Stump", Vector3.zero, Vector3.one, "MonsterEye");
                stump.transform.position = attach;
                stump.transform.rotation = t.rotation;
                stump.transform.localScale = Vector3.one;
                float s = 0.06f / Mathf.Max(0.0001f, stump.transform.lossyScale.x);
                stump.transform.localScale = Vector3.one * s;
            }
            Gore.Splat(attach, t.forward);

            t.SetParent(null, true);
            foreach (var c in GetComponents<Collider>()) Destroy(c);
            var col = gameObject.AddComponent<SphereCollider>();
            var r = GetComponent<Renderer>();
            if (r != null)
            {
                col.center = t.InverseTransformPoint(r.bounds.center);
                col.radius = Mathf.Max(0.03f, r.bounds.extents.magnitude * 0.5f / Mathf.Max(0.0001f, t.lossyScale.x));
            }
            Layers.SetRecursive(gameObject, Layers.Actor);
            var body = gameObject.AddComponent<Rigidbody>();
            body.mass = 0.2f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            var g = gameObject.AddComponent<Grabbable>();
            Ripped?.Invoke(this);
            return g;
        }
    }

    /// <summary>Grip to grab: rips off anything rippable in reach, otherwise picks up grabbables.</summary>
    public class HandGrab : MonoBehaviour
    {
        public XRNode Node { get; private set; }
        public Grabbable Held { get; private set; }
        public Vector3 Velocity { get; private set; }

        PlayerRig _rig;
        bool _wasGripping;
        Vector3 _lastPos;
        readonly Queue<Vector3> _vels = new Queue<Vector3>();
        static readonly Collider[] Hits = new Collider[16];

        public void Init(XRNode node, PlayerRig rig) { Node = node; _rig = rig; _lastPos = transform.position; }

        void LateUpdate()
        {
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            _vels.Enqueue((transform.position - _lastPos) / dt);
            if (_vels.Count > 5) _vels.Dequeue();
            Vector3 sum = Vector3.zero;
            foreach (var v in _vels) sum += v;
            Velocity = sum / _vels.Count;
            _lastPos = transform.position;

            bool gripping = XRInputs.Grip(Node) > 0.6f;
            if (gripping && !_wasGripping) TryGrab();
            if (!gripping && _wasGripping) Drop();
            _wasGripping = gripping;

            if (Held != null)
            {
                Held.transform.position = transform.position;
                Held.transform.rotation = transform.rotation;
            }
        }

        void TryGrab()
        {
            int n = Physics.OverlapSphereNonAlloc(transform.position, 0.14f, Hits, Layers.ActorMask, QueryTriggerInteraction.Collide);
            Grabbable best = null;
            float bestD = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var rip = Hits[i].GetComponentInParent<Rippable>();
                if (rip != null && !rip.IsRipped)
                {
                    var g = rip.Rip();
                    if (g != null) { Hold(g); XRInputs.Buzz(Node, 0.8f, 0.12f); return; }
                }
                var grab = Hits[i].GetComponentInParent<Grabbable>();
                if (grab == null || grab.HeldBy != null) continue;
                float d = (grab.transform.position - transform.position).sqrMagnitude;
                if (d < bestD) { bestD = d; best = grab; }
            }
            if (best != null) { Hold(best); XRInputs.Buzz(Node, 0.4f, 0.05f); }
        }

        void Hold(Grabbable g)
        {
            Held = g;
            g.HeldBy = this;
            g.Body.isKinematic = true;
        }

        public void Drop()
        {
            if (Held == null) return;
            var g = Held;
            Held = null;
            g.HeldBy = null;
            g.Body.isKinematic = false;
            g.Body.linearVelocity = Velocity * 1.2f;
        }
    }

    /// <summary>Cartoon gore: a quick red splat (or a dust puff with gore turned off).</summary>
    public static class Gore
    {
        static ParticleSystem _blood, _dust;

        public static void Splat(Vector3 pos, Vector3 dir, int amount = 24)
        {
            var ps = Settings.Gore ? (_blood != null ? _blood : (_blood = MakeSystem("Blood"))) : (_dust != null ? _dust : (_dust = MakeSystem("Dust")));
            ps.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(dir.sqrMagnitude > 0.001f ? dir : Vector3.up));
            ps.Emit(Settings.Gore ? amount : amount / 2);
        }

        static ParticleSystem MakeSystem(string mat)
        {
            var go = new GameObject("Fx_" + mat);
            Object.DontDestroyOnLoad(go);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.maxParticles = 300;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.06f);
            main.gravityModifier = mat == "Blood" ? 1.2f : 0.1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 40f;
            shape.radius = 0.02f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Palette.Mat(mat);
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            return ps;
        }
    }
}
