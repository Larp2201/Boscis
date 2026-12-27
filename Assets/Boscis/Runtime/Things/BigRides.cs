using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>What only some rides can do: the tank's turret and gun, and the saucer that floats and pulls things up in its beam.</summary>
    public partial class Car
    {
        /// <summary>What the driver's A button sends on a tank and on a saucer.</summary>
        public const int Shoot = 101, Suck = 102;
        public int AButton => Spec.Bombs ? Bomb : Spec.Gun ? Shoot : Spec.Beam ? Suck : 0;
        /// <summary>For the automatic playtest.</summary>
        public static int Shells, Lifted;
        public float Aim => _aimYaw;
        public bool Beaming => Spec.Beam && Thing != null && (int)Thing.Act == 1;

        Transform _mark, _turret, _breech;
        Quaternion _turretRest, _breechRest;
        float _aimYaw, _aimPitch, _fired = -9f, _kick;
        const float Low = -10f, High = 21f;

        void KnowBig()
        {
            if (!Spec.Gun) return;
            _turret = Make.Find(transform, "Paint_Turret");
            _breech = Make.Find(transform, "Paint_Barrel");
            if (_turret == null || _breech == null) { _turret = _breech = null; return; }
            foreach (var n in new[] { "Black_Turret", "Paint_Barrel" }) { var part = Make.Find(transform, n); if (part != null) part.SetParent(_turret, true); }
            // Army green, and a patch in the colour of whose tank it is.
            _mark = Make.Find(transform, "Yellow_Mark");
            var hole = Make.Find(transform, "Black_Barrel");
            if (hole != null) hole.SetParent(_breech, true);
            var inv = Quaternion.Inverse(transform.rotation);
            _turretRest = inv * _turret.rotation;
            _breechRest = inv * _breech.rotation;
        }

        /// <summary>The turret looks where the driver looks: yours at once, somebody else's as the host says.</summary>
        void TurnTurret(float dt)
        {
            if (_turret == null || Thing == null) return;
            if (_mark != null)
            {
                foreach (var r in _mark.GetComponentsInChildren<Renderer>()) r.sharedMaterial = Palette.ModelMat(Thing.Id % 2 == 0 ? "Red" : "Blue");
                _mark = null;
            }
            float yaw = 0f, pitch = 0f;
            bool mine = G.Player != null && G.Player.AtTheWheel(this);
            if (mine) Towards(G.Player.Camera.transform.forward, out yaw, out pitch);
            else if (!Thing.Puppet) { if (_in[0] != null) Towards(_in[0].Forward, out yaw, out pitch); }
            else { yaw = ((int)Thing.Gun & 127) / 127f * 360f - 180f; pitch = Mathf.Lerp(Low, High, ((int)Thing.Act & 31) / 31f); }
            if (!Thing.Puppet)
            {
                Thing.Gun = (WeaponId)Mathf.RoundToInt((Mathf.DeltaAngle(0f, yaw) + 180f) / 360f * 127f);
                Thing.Act = (Gesture)Mathf.RoundToInt(Mathf.InverseLerp(Low, High, pitch) * 31f);
            }
            // Heavy: it needs a moment to come round.
            _aimYaw = Mathf.MoveTowardsAngle(_aimYaw, yaw, 95f * dt);
            _aimPitch = Mathf.MoveTowards(_aimPitch, pitch, 60f * dt);
            _kick = Mathf.MoveTowards(_kick, 0f, dt * 1.1f);
            var round = Quaternion.AngleAxis(_aimYaw, Vector3.up);
            _turret.rotation = transform.rotation * round * _turretRest;
            _breech.rotation = transform.rotation * round * Quaternion.AngleAxis(-_aimPitch, Vector3.right) * _breechRest;
            _breech.position = transform.TransformPoint(BreechAt - round * Quaternion.AngleAxis(-_aimPitch, Vector3.right) * Vector3.forward * _kick);
        }

        void Towards(Vector3 look, out float yaw, out float pitch)
        {
            Vector3 l = transform.InverseTransformDirection(look);
            yaw = new Vector2(l.x, l.z).sqrMagnitude < 0.01f ? _aimYaw : Mathf.Atan2(l.x, l.z) * Mathf.Rad2Deg;
            pitch = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(l.y, -1f, 1f)) * Mathf.Rad2Deg + 3f, Low, High);
        }

        Vector3 BreechAt => Spec.Turret + Quaternion.AngleAxis(_aimYaw, Vector3.up) * Spec.Breech;
        Vector3 Barrel => transform.rotation * Quaternion.AngleAxis(_aimYaw, Vector3.up) * Quaternion.AngleAxis(-_aimPitch, Vector3.right) * Vector3.forward;

        static readonly RaycastHit[] Struck = new RaycastHit[24];
        /// <summary>Host: one round. It flies fast and nearly straight; whoever stands next to where it lands doesn't.</summary>
        void Fire(Actor who)
        {
            if (!Spec.Gun || Thing.Body == null) return;
            if (Time.time - _fired < 1.5f) return;
            _fired = Time.time;
            Vector3 way = Barrel, from = transform.TransformPoint(BreechAt) + way * 1.0f, muzzle = transform.TransformPoint(BreechAt) + way * 2.35f, to = from + way * 160f;
            float best = 161f;
            int n = Physics.SphereCastNonAlloc(from, 0.07f, way, Struck, 160f, Layers.WorldMask | 1 << Layers.Actor | 1 << Layers.Player, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var h = Struck[i];
                if (h.collider == null || h.distance <= 0f || h.collider.transform.IsChildOf(transform) || h.distance >= best) continue;
                best = h.distance; to = h.point + h.normal * 0.25f;
            }
            Thing.Body.AddForceAtPosition(-way * Spec.Mass * 2.6f, muzzle, ForceMode.Impulse);
            G.Emit(new NetAct { Kind = ActKind.Fx, A = 56, B = Thing.Id, P = Num.N(muzzle), Q = Num.N(to) });
            Shells++;
            if (best < 160.5f) StartCoroutine(Land(who, to, best / 95f));
        }

        System.Collections.IEnumerator Land(Actor who, Vector3 at, float after)
        {
            yield return new WaitForSeconds(after);
            if (G.Mode != null) G.Mode.Bombed(who, at);
        }

        /// <summary>Everybody: it goes off.</summary>
        public void Fired(Vector3 muzzle, Vector3 to)
        {
            _kick = 0.42f;
            Sfx.Play(Sfx.Boom, muzzle, 0.85f);
            Sfx.Play(Sfx.Slam, transform.position, 0.6f);
            Tracer.Show(muzzle, to, 0.09f, "Light");
            Gore.Dust(muzzle, (to - muzzle).normalized * 4f, 26);
            Gore.Dust(transform.position + Vector3.up * 0.1f, Vector3.up, 18);
            if (G.Player != null && G.Player.Car == this) G.Player.Buzz(1f, 0.25f);
        }

        // ---------------------------------------------------------------- the saucer

        bool _beam;
        float _spun, _look;
        GameObject _cone;
        readonly List<Rigidbody> _up = new List<Rigidbody>();
        static readonly List<Actor> Nobody = new List<Actor>();
        static readonly Collider[] Under = new Collider[96];
        const float Reach = 16f;

        /// <summary>Host: it hangs in the air by itself. Left stick: forward and round; the triggers: up and down.</summary>
        void Float(Rigidbody rb, bool driver, float dt)
        {
            float high = Mathf.Clamp01((60f - transform.position.y) / 10f);
            Vector3 v = rb.linearVelocity, flat = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            if (!driver)
            {
                // Nobody home: it comes down slowly and stands on its feet.
                if (_ground == 0) { rb.AddForce(Vector3.up * 9.81f, ForceMode.Acceleration); rb.AddForce((Vector3.down * 1.6f - v) * 2f, ForceMode.Acceleration); }
            }
            else
            {
                Vector3 want = flat * (_gas - _brake * 0.6f) * Spec.Fast + Vector3.up * (_lift > 0f ? _lift * 7f * high : _lift * 7f);
                if (_ground > 0 && _lift < 0.05f && _gas < 0.05f && _brake < 0.05f) want = Vector3.zero;
                else rb.AddForce(Vector3.up * 9.81f, ForceMode.Acceleration);
                rb.AddForce(Vector3.ClampMagnitude((want - v) * 2.2f, 15f), ForceMode.Acceleration);
            }
            _spun = Mathf.MoveTowards(_spun, driver ? _steer * 1.9f : 0f, dt * 5f);
            Vector3 up = (Vector3.up + (driver ? flat * (_gas - _brake) * 0.22f + transform.right * _spun * 0.05f : Vector3.zero)).normalized;
            Vector3 spin = rb.angularVelocity, fix = Vector3.Cross(transform.up, up);
            rb.AddTorque(fix * 34f - (spin - transform.up * Vector3.Dot(spin, transform.up)) * 8f + transform.up * (_spun - Vector3.Dot(spin, transform.up)) * 9f, ForceMode.Acceleration);
        }

        /// <summary>Host: everything loose under the hole comes up to it, whether it wants to or not.</summary>
        void Pull(float dt)
        {
            if (!_beam) return;
            Vector3 mouth = transform.TransformPoint(0, 0.3f, 0), down = Vector3.down;
            if (Time.time > _look)
            {
                _look = Time.time + 0.2f;
                _up.Clear();
                int n = Physics.OverlapCapsuleNonAlloc(mouth + down * 1.5f, mouth + down * Reach, 2.1f, Under, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                {
                    var b = Under[i].attachedRigidbody;
                    if (b == null || b == Thing.Body || b.isKinematic || b.mass > 200f || _up.Contains(b) || G.Player != null && b == G.Player.Body) continue;
                    _up.Add(b);
                }
                foreach (var a in G.Mode != null ? G.Mode.Actors : Nobody)
                {
                    if (!a.Alive || Carries(a)) continue;
                    Vector3 d = a.Body - mouth;
                    float side = new Vector2(d.x, d.z).magnitude;
                    if (d.y > -0.6f || d.y < -Reach || side > 2.3f) continue;
                    // People hang under it and kick.
                    a.Push(new Vector3(-d.x, 0, -d.z) * 1.6f + Vector3.up * (d.y < -1.9f ? 5.2f : 1.9f));
                    Lifted++;
                }
            }
            foreach (var b in _up)
            {
                if (b == null) continue;
                Vector3 d = mouth + down * (1.2f + b.mass * 0.004f) - b.worldCenterOfMass;
                Vector3 want = new Vector3(d.x * 2.4f, Mathf.Clamp(d.y * 2f, -3f, 5.5f), d.z * 2.4f) + Thing.Body.linearVelocity;
                b.AddForce((want - b.linearVelocity) * 6f + Vector3.up * 9.81f, ForceMode.Acceleration);
                b.AddTorque(new Vector3(0.6f, 1f, 0.3f) * 1.5f, ForceMode.Acceleration);
                Lifted++;
            }
        }

        void Glow(float dt)
        {
            if (!Spec.Beam) return;
            bool on = Beaming;
            if (on && _cone == null)
            {
                _cone = new GameObject("Beam") { layer = Layers.Actor };
                _cone.transform.SetParent(transform, false);
                _cone.AddComponent<MeshFilter>().sharedMesh = Cone();
                var r = _cone.AddComponent<MeshRenderer>();
                r.sharedMaterial = Holo.BeamMat();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Sfx.Play(Sfx.Power, transform.position, 0.9f);
            }
            if (_cone == null) return;
            if (!on) { Destroy(_cone); _cone = null; Sfx.Play(Sfx.Whirr, transform.position, 0.6f); return; }
            RaycastHit hit;
            Vector3 from = transform.TransformPoint(0, 0.3f, 0);
            float far = Physics.Raycast(from, Vector3.down, out hit, Reach, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? hit.distance : Reach;
            _cone.transform.SetPositionAndRotation(from, Quaternion.Euler(0, Time.time * 50f, 0));
            _cone.transform.localScale = new Vector3(1f, Mathf.Max(0.3f, far), 1f) * (0.97f + 0.03f * Mathf.Sin(Time.time * 17f));
        }

        static Mesh _coneMesh;
        static Mesh Cone()
        {
            if (_coneMesh != null) return _coneMesh;
            const int N = 24;
            var v = new List<Vector3>(); var c = new List<Color>(); var u = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i <= N; i++)
            {
                float a = i * Mathf.PI * 2f / N, x = Mathf.Cos(a), z = Mathf.Sin(a);
                v.Add(new Vector3(x * 0.42f, 0, z * 0.42f)); c.Add(new Color(0.35f, 1f, 0.5f, 0.85f)); u.Add(new Vector2((float)i / N, 1f));
                v.Add(new Vector3(x * 1.9f, -1f, z * 1.9f)); c.Add(new Color(0.35f, 1f, 0.5f, 0.12f)); u.Add(new Vector2((float)i / N, 0f));
                if (i < N) { int k = i * 2; t.AddRange(new[] { k, k + 1, k + 2, k + 2, k + 1, k + 3 }); }
            }
            _coneMesh = new Mesh { name = "BeamCone" };
            _coneMesh.SetVertices(v); _coneMesh.SetColors(c); _coneMesh.SetUVs(0, u); _coneMesh.SetTriangles(t, 0); _coneMesh.RecalculateNormals(); _coneMesh.RecalculateBounds();
            return _coneMesh;
        }
    }
}
