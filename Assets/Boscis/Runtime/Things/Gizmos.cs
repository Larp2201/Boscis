using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// What the sandbox's gadgets do: the trampoline, the fan, the booster, portals and so on. One of these sits on every gadget.
    /// Loose things only move on the host's machine, so the host pushes those; everybody pushes themselves.
    /// </summary>
    public class Gizmo : MonoBehaviour
    {
        public SpawnItem Kind;
        /// <summary>For the automatic playtest: how often something did its thing.</summary>
        public static int Worked;

        static readonly List<Gizmo> All = new List<Gizmo>();
        static readonly Collider[] Hits = new Collider[48];
        readonly List<Rigidbody> _near = new List<Rigidbody>();
        readonly Dictionary<Rigidbody, float> _rest = new Dictionary<Rigidbody, float>();
        Rigidbody _body;
        NetThing _thing;
        Transform _part;
        Vector3 _was;
        float _born, _next, _mine, _speed, _wobble;
        int _shots;
        bool _held, _done;
        Transform[] _spots;
        Transform _flame;
        Renderer _pane;
        MaterialPropertyBlock _block;

        /// <summary>Everything that does something gets one.</summary>
        public static bool Does(SpawnItem i) => i >= SpawnItem.Trampoline && i <= SpawnItem.SmokeMachine && i != SpawnItem.BeachBall && i != SpawnItem.Domino || i == SpawnItem.GlassPane || i >= SpawnItem.BigDuck && i <= SpawnItem.Dynamite;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Start()
        {
            _body = GetComponent<Rigidbody>();
            _thing = GetComponent<NetThing>();
            _born = Time.time;
            _was = transform.position;
            if (Kind == SpawnItem.BigFan) foreach (var t in GetComponentsInChildren<Transform>()) if (t.name.EndsWith("_Blades")) _part = t;
            if (Kind == SpawnItem.DiscoBall) { Lights(); if (_body != null) { _body.useGravity = false; _body.linearDamping = 3f; } }
            if (Kind == SpawnItem.Booster) _flame = Flame();
            if (Kind == SpawnItem.Doorway) Pane();
        }

        void OnDestroy() { if (_spots != null) foreach (var s in _spots) if (s != null) Destroy(s.gameObject); }

        bool Host => _body != null && !_body.isKinematic && (_thing == null || !_thing.Puppet) || Kind != SpawnItem.Booster && _thing != null && !_thing.Puppet;
        PlayerRig Me => Game.Instance != null ? Game.Instance.Player : null;
        bool Carried => _thing != null && _thing.HeldBy >= 0;

        /// <summary>Loose things around a spot that can be pushed. Only the host has any.</summary>
        void Look(Vector3 at, float radius)
        {
            _near.Clear();
            int n = Physics.OverlapSphereNonAlloc(at, radius, Hits, ~0, QueryTriggerInteraction.Ignore);
            var me = Me;
            for (int i = 0; i < n; i++)
            {
                var b = Hits[i].attachedRigidbody;
                if (b == null || b == _body || b.isKinematic || me != null && b == me.Body || _near.Contains(b)) continue;
                _near.Add(b);
            }
        }

        bool Rested(Rigidbody b, float seconds)
        {
            float t;
            if (_rest.TryGetValue(b, out t) && Time.time < t) return false;
            if (_rest.Count > 40) _rest.Clear();
            _rest[b] = Time.time + seconds;
            return true;
        }

        /// <summary>Where your feet would be, seen from here.</summary>
        bool OnTop(float half, float length, float low, float high)
        {
            var me = Me;
            if (me == null || Time.time < _mine || me.Car != null || transform.up.y < 0.5f) return false;
            Vector3 at = transform.InverseTransformPoint(me.HeadPosition);
            return Mathf.Abs(at.x) < half && Mathf.Abs(at.z) < length && at.y > low && at.y < high;
        }

        void FixedUpdate()
        {
            if (Game.Instance == null || _done) return;
            var me = Me;
            switch (Kind)
            {
                case SpawnItem.Trampoline:
                {
                    if (OnTop(1f, 1f, 0.2f, 1.35f) && me.Body.linearVelocity.y < 0.6f)
                    {
                        // The harder you land the higher you go, but never into the clouds.
                        float up = Mathf.Clamp(-me.Body.linearVelocity.y * 1.08f + 2.5f, 7f, 15f);
                        me.Push(Vector3.up * (up - me.Body.linearVelocity.y));
                        Bounce(up); _mine = Time.time + 0.35f;
                    }
                    if (!Host) break;
                    Look(transform.position + transform.up * 0.6f, 0.95f);
                    foreach (var b in _near)
                    {
                        float v = Vector3.Dot(b.linearVelocity, transform.up);
                        if (v > 0.3f || !Rested(b, 0.25f)) continue;
                        float up = Mathf.Clamp(-v * 1.0f + 1.2f, 4f, 13f);
                        b.linearVelocity += transform.up * (up - v);
                        Bounce(up);
                    }
                    break;
                }
                case SpawnItem.SpeedPad:
                {
                    if (OnTop(0.7f, 0.9f, 0f, 1.25f))
                    {
                        me.Push(transform.forward * 13f + Vector3.up * 2.5f); me.Buzz(0.6f, 0.2f);
                        Sfx.Play(Sfx.Whoosh2, transform.position, 0.8f); Worked++; _mine = Time.time + 0.7f;
                    }
                    if (!Host) break;
                    Look(transform.position + transform.up * 0.35f, 0.75f);
                    foreach (var b in _near)
                    {
                        if (!Rested(b, 0.6f)) continue;
                        b.linearVelocity += transform.forward * 14f + Vector3.up * 1.2f;
                        Worked++; Sfx.Play(Sfx.Whoosh2, transform.position, 0.6f);
                    }
                    break;
                }
                case SpawnItem.BigFan:
                {
                    Vector3 from = transform.TransformPoint(0, 0.82f, 0), way = transform.forward;
                    if (me != null && me.Car == null) { float w = Wind(me.HeadPosition + Vector3.down * 0.3f, from, way); if (w > 0f && !me.Body.isKinematic) me.Body.AddForce(way * 34f * w, ForceMode.Acceleration); }
                    if (!Host) break;
                    if (Time.time >= _next) { _next = Time.time + 0.15f; Look(from + way * 3.6f, 3.6f); }
                    foreach (var b in _near)
                    {
                        if (b == null || b.isKinematic) continue;
                        float w = Wind(b.worldCenterOfMass, from, way);
                        if (w > 0f) { b.AddForce(way * w * Mathf.Min(38f * b.mass, 420f)); Worked++; }
                    }
                    break;
                }
                case SpawnItem.MagnetBall:
                {
                    if (!Host) break;
                    Vector3 at = transform.TransformPoint(0, 0.32f, 0);
                    if (Time.time >= _next) { _next = Time.time + 0.2f; Look(at, 6.5f); }
                    foreach (var b in _near)
                    {
                        if (b == null || b.isKinematic) continue;
                        Vector3 to = at - b.worldCenterOfMass;
                        float d = to.magnitude;
                        if (d < 0.35f || d > 6.5f) continue;
                        b.AddForce(to / d * Mathf.Min(b.mass, 25f) * 26f * (1f - d / 7f) - b.linearVelocity * Mathf.Min(b.mass, 25f) * (d < 1.2f ? 3f : 0.4f));
                        Worked++;
                    }
                    break;
                }
                case SpawnItem.Booster:
                {
                    if (_body == null || _body.isKinematic || Carried || !Burning()) break;
                    // Alone it's a firework; stuck to something heavy it pushes that along.
                    var joint = GetComponent<FixedJoint>();
                    float mass = _body.mass + (joint != null && joint.connectedBody != null ? joint.connectedBody.mass : 0f);
                    float high = Mathf.Clamp01((60f - transform.position.y) / 10f);
                    _body.AddForce(transform.up * Mathf.Min(mass * 24f, 900f) * (0.35f + 0.65f * high));
                    if (joint == null) _body.AddTorque(new Vector3(Mathf.PerlinNoise(Time.time, 3f) - 0.5f, 0, Mathf.PerlinNoise(7f, Time.time) - 0.5f) * mass * 1.5f);
                    break;
                }
                case SpawnItem.Doorway: Through(); break;
                case SpawnItem.GlassPane:
                case SpawnItem.Dynamite: _speed = _body != null ? _body.linearVelocity.magnitude : 0f; break;
            }
        }

        static float Wind(Vector3 at, Vector3 from, Vector3 way)
        {
            Vector3 to = at - from;
            float along = Vector3.Dot(to, way);
            if (along < 0.1f || along > 7.5f || (to - way * along).magnitude > 0.8f + along * 0.18f) return 0f;
            return 1f - along / 8f;
        }

        void Bounce(float how) { _wobble = 1f; Worked++; Sfx.Play(Sfx.Twang, transform.position, Mathf.Clamp01(how / 11f)); }

        /// <summary>A booster burns for five seconds, then gets its breath back for four.</summary>
        bool Burning() => (Time.time - _born) % 9f > 2f && (Time.time - _born) % 9f < 7f;

        // ---------------------------------------------------------------- portals

        /// <summary>Portals go in pairs, in the order they were made.</summary>
        Gizmo Other()
        {
            int mine = -1, n = 0;
            var doors = new List<Gizmo>();
            foreach (var g in All) if (g.Kind == SpawnItem.Doorway && g._thing != null) doors.Add(g);
            doors.Sort((a, b) => a._thing.Id.CompareTo(b._thing.Id));
            foreach (var g in doors) { if (g == this) mine = n; n++; }
            int to = mine ^ 1;
            return mine >= 0 && to < n ? doors[to] : null;
        }

        Gizmo _other;
        float _asked;

        void Through()
        {
            if (Time.time >= _asked) { _asked = Time.time + 0.5f; _other = Other(); }
            if (_other == null) return;
            var me = Me;
            if (me != null && me.Car == null && Time.time >= _mine)
            {
                Vector3 at = transform.InverseTransformPoint(me.HeadPosition);
                if (Mathf.Abs(at.x) < 0.62f && at.y > 0.15f && at.y < 1.9f && Mathf.Abs(at.z) < 0.24f)
                {
                    Vector3 v = me.Body.linearVelocity;
                    float turn = _other.transform.eulerAngles.y - transform.eulerAngles.y + (at.z > 0f ? 180f : 0f);
                    _mine = _other._mine = Time.time + 1.1f;
                    float yaw = me.Camera.transform.eulerAngles.y + turn;
                    me.Teleport(_other.transform.TransformPoint(0, 0.1f, 0.62f), yaw, true);
                    v = Quaternion.Euler(0, turn, 0) * v;
                    me.Push(v + _other.transform.forward * 1.6f);
                    me.Buzz(0.7f, 0.25f);
                    Sfx.Play(Sfx.Whirr, me.HeadPosition, 0.8f);
                    Worked++;
                }
            }
            if (!Host) return;
            Look(transform.TransformPoint(0, 1f, 0), 0.75f);
            foreach (var b in _near)
            {
                Vector3 at = transform.InverseTransformPoint(b.worldCenterOfMass);
                if (Mathf.Abs(at.z) > 0.4f || Mathf.Abs(at.x) > 0.7f || !Rested(b, 1.1f)) continue;
                if (b.GetComponent<Gizmo>() != null && b.GetComponent<Gizmo>().Kind == SpawnItem.Doorway) continue;
                _other._rest[b] = Time.time + 1.1f;
                Quaternion turn = _other.transform.rotation * Quaternion.Euler(0, at.z > 0f ? 180f : 0f, 0) * Quaternion.Inverse(transform.rotation);
                Vector3 mid = b.worldCenterOfMass - b.position;
                b.position = _other.transform.TransformPoint(-at.x, Mathf.Max(at.y, 0.35f), 0.75f) - mid;
                b.linearVelocity = turn * b.linearVelocity + _other.transform.forward * 1.2f;
                Sfx.Play(Sfx.Whirr, transform.position, 0.6f);
                Worked++;
            }
        }

        void Pane()
        {
            var disc = Make.Shape(PrimitiveType.Sphere, transform, "Pane", new Vector3(0, 1f, 0), new Vector3(1.22f, 1.68f, 0.05f), "NeonBlue");
            _pane = disc.GetComponent<Renderer>();
            _block = new MaterialPropertyBlock();
            Layers.SetRecursive(disc, Layers.Small);
        }

        // ---------------------------------------------------------------- things you see

        void Update()
        {
            if (Game.Instance == null) return;
            float dt = Time.deltaTime, age = Time.time - _born;
            switch (Kind)
            {
                case SpawnItem.BigFan: if (_part != null) _part.Rotate(0, 0, 900f * dt * Mathf.Clamp01(age), Space.Self); break;
                case SpawnItem.Trampoline: _wobble = Mathf.MoveTowards(_wobble, 0f, dt * 2.4f); transform.localScale = new Vector3(1f, 1f - 0.16f * _wobble * Mathf.Abs(Mathf.Sin(_wobble * 9f)), 1f); break;
                case SpawnItem.JellyCube: _wobble = Mathf.MoveTowards(_wobble, 0f, dt * 1.3f); { float w = Mathf.Sin(Time.time * 26f) * 0.16f * _wobble; transform.localScale = new Vector3(1f + w, 1f - w, 1f + w); } break;
                case SpawnItem.Booster:
                {
                    if (_flame == null) break;
                    float moved = (transform.position - _was).magnitude / Mathf.Max(0.001f, dt);
                    _was = transform.position;
                    _speed = Mathf.Lerp(_speed, moved, dt * 6f);
                    bool on = _body != null && !_body.isKinematic ? Burning() && !Carried : _speed > 2f;
                    if (on != _flame.gameObject.activeSelf) { _flame.gameObject.SetActive(on); if (on) { Sfx.Play(Sfx.Launch, transform.position, 0.7f); Worked++; } }
                    if (on) _flame.localScale = new Vector3(1f, 0.8f + 0.4f * Mathf.PerlinNoise(Time.time * 14f, 0f), 1f);
                    break;
                }
                case SpawnItem.Doorway:
                {
                    if (_pane == null) break;
                    bool open = _other != null;
                    bool orange = open && _thing != null && _other._thing != null && _thing.Id > _other._thing.Id;
                    float glow = 0.75f + 0.25f * Mathf.Sin(Time.time * 3f);
                    Color c = !open ? new Color(0.1f, 0.12f, 0.16f) : orange ? new Color(1f, 0.5f, 0.12f) * glow : new Color(0.2f, 0.6f, 1f) * glow;
                    _block.SetColor("_BaseColor", c); _block.SetColor("_Color", c);
                    _pane.SetPropertyBlock(_block);
                    break;
                }
                case SpawnItem.DiscoBall: Shine(dt); break;
                case SpawnItem.SmokeMachine:
                    if (Carried || Time.time < _next) break;
                    _next = Time.time + 1.6f; Worked++;
                    if (Me != null && (Me.HeadPosition - transform.position).sqrMagnitude < 900f) Vapour.Blow(-1, transform.TransformPoint(0, 0.24f, 0.45f), transform.forward, 3f, false);
                    break;
                case SpawnItem.Fireworks:
                    if (_shots >= 9 || age < 3f + _shots * 0.65f) break;
                    if (_shots == 0) Sfx.Play(Sfx.Torch, transform.position, 0.8f);
                    Starburst.Send(transform.TransformPoint((_shots % 3 - 1) * 0.13f, 0.4f, (_shots / 3 - 1) * 0.13f), transform.up, _shots + (_thing != null ? _thing.Id : 0));
                    _shots++; Worked++;
                    if (_body != null && !_body.isKinematic) _body.AddForce(-transform.up * 0.6f, ForceMode.Impulse);
                    break;
            }
        }

        static Transform Box(string name, string material, Vector3 size)
        {
            var b = Make.Box(null, name, Vector3.zero, size, material);
            foreach (var c in b.GetComponentsInChildren<Collider>()) Destroy(c);
            return b.transform;
        }

        Transform Flame()
        {
            var f = new GameObject("Flame").transform;
            f.SetParent(transform, false);
            f.localPosition = new Vector3(0, 0.05f, 0);
            Make.Shape(PrimitiveType.Sphere, f, "Out", new Vector3(0, -0.24f, 0), new Vector3(0.2f, 0.62f, 0.2f), "NeonOrange");
            Make.Shape(PrimitiveType.Sphere, f, "In", new Vector3(0, -0.16f, 0), new Vector3(0.12f, 0.4f, 0.12f), "Yellow");
            f.gameObject.SetActive(false);
            return f;
        }

        // ---------------------------------------------------------------- the disco

        static readonly string[] Colours = { "NeonPink", "NeonBlue", "NeonGreen", "Yellow", "NeonPurple", "NeonOrange" };
        const int Beams = 18;

        /// <summary>Real lamps don't reach the melted map, so these are little patches of colour that slide over whatever they hit.</summary>
        void Lights()
        {
            _spots = new Transform[Beams];
            for (int i = 0; i < Beams; i++)
            {
                _spots[i] = Box("Spot", Colours[i % Colours.Length], new Vector3(0.34f, 0.34f, 0.006f));
                _spots[i].gameObject.layer = Layers.Small;
                _spots[i].gameObject.SetActive(false);
            }
        }

        void Shine(float dt)
        {
            if (Carried == false) transform.Rotate(0, 40f * dt, 0, Space.World);
            if (_spots == null || Me == null) return;
            Vector3 at = transform.TransformPoint(0, 0.34f, 0);
            bool near = (Me.HeadPosition - at).sqrMagnitude < 700f;
            // A few every frame: that's plenty for something that slides.
            for (int k = 0; k < 6; k++)
            {
                int i = (Time.frameCount * 6 + k) % Beams;
                float a = i * 137.5f + Time.time * 34f, down = 12f + i * 37 % 60;
                RaycastHit hit;
                Vector3 way = Quaternion.Euler(down * (i % 5 == 0 ? -1f : 1f), a, 0) * Vector3.forward;
                bool on = near && Physics.Raycast(at + way * 0.45f, way, out hit, 14f, 1 << Layers.World, QueryTriggerInteraction.Ignore) && Put(_spots[i], hit);
                if (_spots[i].gameObject.activeSelf != on) _spots[i].gameObject.SetActive(on);
            }
        }

        static bool Put(Transform t, RaycastHit hit)
        {
            t.SetPositionAndRotation(hit.point + hit.normal * 0.012f, Quaternion.LookRotation(hit.normal));
            t.localScale = new Vector3(0.24f + hit.distance * 0.03f, 0.24f + hit.distance * 0.03f, 0.006f);
            return true;
        }

        // ---------------------------------------------------------------- bumps

        float _bumped;
        void OnCollisionEnter(Collision hit)
        {
            float v = hit.relativeVelocity.magnitude;
            if (v < 0.9f || Time.time - _bumped < 0.12f || Time.time - _born < 0.4f) return;
            _bumped = Time.time;
            float loud = Mathf.Clamp01(v / 7f);
            switch (Kind)
            {
                case SpawnItem.BigDuck: Sfx.Play(Sfx.Squeak, transform.position, 0.4f + 0.6f * loud); Worked++; break;
                case SpawnItem.JellyCube: _wobble = Mathf.Max(_wobble, loud); Sfx.Play(Sfx.Twang, transform.position, 0.5f * loud); Worked++; break;
                case SpawnItem.Piano: for (int i = 0; i < 3; i++) Sfx.Note(Sfx.PianoKey(1 + i), transform.position, 0.4f + 0.6f * loud, Random.Range(0.7f, 1.4f)); Worked++; break;
                case SpawnItem.Pin: Sfx.Play(Sfx.Knock, transform.position, loud); Worked++; break;
                case SpawnItem.BowlingBall: Sfx.Play(Sfx.Thud, transform.position, loud); break;
                case SpawnItem.GlassPane: if (v > 4.2f) Break(); break;
                case SpawnItem.Dynamite: if (v > 6f) Break(); break;
            }
        }

        /// <summary>Somebody shot it, or it hit something hard.</summary>
        public void Break()
        {
            if (_done || _thing == null || _thing.Puppet || Kind != SpawnItem.GlassPane && Kind != SpawnItem.Dynamite) return;
            _done = true;
            Worked++;
            var g = Game.Instance;
            Vector3 at = transform.TransformPoint(0, Kind == SpawnItem.GlassPane ? 1f : 0.2f, 0);
            if (Kind == SpawnItem.GlassPane) g.Emit(new NetAct { Kind = ActKind.Fx, A = 42, P = Num.N(at), Q = Num.N(transform.right) });
            else if (g.Mode != null) g.Mode.Blast(at, 90, 4.5f);
            Destroy(gameObject);
        }

        /// <summary>Host: a bullet or a blast went through here.</summary>
        public static void Hit(Vector3 at)
        {
            if (All.Count == 0) return;
            int n = Physics.OverlapSphereNonAlloc(at, 0.08f, Hits, 1 << Layers.World, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) { var g = Hits[i].GetComponentInParent<Gizmo>(); if (g != null) g.Break(); }
        }
        public static void Blown(Vector3 at, float radius)
        {
            foreach (var g in All.ToArray()) if (g != null && (g.transform.position - at).sqrMagnitude < radius * radius) g.Invoke(nameof(Break), 0.12f);
        }

        /// <summary>A pane of glass falls to bits.</summary>
        public static void Shatter(Vector3 at, Vector3 right)
        {
            Sfx.Play(Sfx.Ice, at);
            for (int i = 0; i < 26; i++)
            {
                Vector3 p = at + right * Random.Range(-0.7f, 0.7f) + Vector3.up * Random.Range(-0.9f, 0.9f);
                Gore.Flake(p, Random.onUnitSphere * 1.4f, Random.Range(0.6f, 1.4f));
            }
        }
    }

    /// <summary>A rocket from the box: up it goes, and then a ball of coloured sparks.</summary>
    public class Starburst : MonoBehaviour
    {
        static readonly string[] Colours = { "NeonPink", "NeonBlue", "NeonGreen", "Yellow", "NeonPurple", "NeonOrange", "NeonRed" };
        Transform[] _bits;
        Vector3[] _v;
        Vector3 _way;
        float _t, _up;
        bool _open;
        string _colour;

        public static void Send(Vector3 at, Vector3 up, int which)
        {
            var s = new GameObject("Starburst").AddComponent<Starburst>();
            s.transform.position = at;
            var r = new System.Random(which * 7919);
            s._way = (up * 3f + new Vector3((float)r.NextDouble() - 0.5f, 0, (float)r.NextDouble() - 0.5f)).normalized * (15f + 4f * (float)r.NextDouble());
            s._up = 0.95f + 0.35f * (float)r.NextDouble();
            s._colour = Colours[which % Colours.Length];
            s._bits = new Transform[34];
            s._v = new Vector3[s._bits.Length];
            for (int i = 0; i < s._bits.Length; i++)
            {
                var b = Make.Box(s.transform, "Bit", Vector3.zero, Vector3.one * 0.09f, i % 4 == 3 ? "White" : s._colour);
                foreach (var c in b.GetComponentsInChildren<Collider>()) Destroy(c);
                b.SetActive(i == 0);
                s._bits[i] = b.transform;
                float y = 1f - 2f * (i + 0.5f) / s._bits.Length, a = i * 2.39996f, q = Mathf.Sqrt(1f - y * y);
                s._v[i] = new Vector3(Mathf.Cos(a) * q, y, Mathf.Sin(a) * q) * (which % 3 == 2 && i % 2 == 0 ? 4.5f : 8f);
            }
            Sfx.Play(Sfx.Launch, at, 0.6f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _t += dt;
            if (!_open)
            {
                _way += Physics.gravity * 0.45f * dt;
                transform.position += _way * dt;
                if (_t < _up) return;
                _open = true;
                _t = 0f;
                foreach (var b in _bits) b.gameObject.SetActive(true);
                Sfx.Play(Sfx.Boom, transform.position, 0.55f);
                Flash.Show(transform.position, 0.8f);
                return;
            }
            float left = 1f - _t / 1.7f;
            if (left <= 0f) { Destroy(gameObject); return; }
            for (int i = 0; i < _bits.Length; i++)
            {
                _v[i] = _v[i] * Mathf.Exp(-1.5f * dt) + Vector3.down * 2.6f * dt;
                _bits[i].localPosition += _v[i] * dt;
                _bits[i].localScale = Vector3.one * 0.13f * Mathf.Sqrt(left) * (left < 0.5f && (Time.frameCount + i) % 3 == 0 ? 0.3f : 1f);
            }
        }
    }
}
