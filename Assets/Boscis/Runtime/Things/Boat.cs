using UnityEngine;

namespace Boscis
{
    /// <summary>The boats' side of Car: floating, sailing, and the white water behind them. Their models float at height 0; Hubs are the spots that push up.</summary>
    public partial class Car
    {
        /// <summary>How high the sea is there now; far below everything on a map without one.</summary>
        static float SeaAt(Vector3 p, bool still)
        {
            float? sea = G.Map != null ? G.Map.OpenSea : null;
            if (!sea.HasValue) return -999f;
            return still ? sea.Value : sea.Value + Mathf.Sin(p.x * 0.31f + Time.time * 1.3f) * 0.035f + Mathf.Sin(p.z * 0.23f - Time.time * 1.05f) * 0.045f;
        }

        float _calm;

        void Sail(Rigidbody rb, bool driver, float dt)
        {
            if (rb.IsSleeping() && !driver) return;
            Vector3 vel = rb.linearVelocity;
            int n = Spec.Hubs.Length;
            float wet = 0f, load = rb.mass / n;
            for (int i = 0; i < n; i++)
            {
                Vector3 p = transform.TransformPoint(Spec.Hubs[i]);
                float deep = SeaAt(p, !driver) - p.y;
                if (deep <= 0f) continue;
                wet += 1f / n;
                // At rest it lies Sink deep.
                float push = 9.81f * Mathf.Min(deep / Spec.Sink, 3.2f) - rb.GetPointVelocity(p).y * 3.4f;
                rb.AddForceAtPosition(Vector3.up * (push * load), p);
            }
            _was = vel;
            _ground = wet > 0f ? n : 0;
            Vector3 fwd = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized, side = Vector3.Cross(Vector3.up, fwd);
            float along = Vector3.Dot(vel, fwd), across = Vector3.Dot(vel, side);
            bool aground = wet < 0.6f && Physics.Raycast(transform.position + Vector3.up * 0.5f, Vector3.down, 1.3f, Layers.WorldMask, QueryTriggerInteraction.Ignore);
            if (wet > 0f)
            {
                float go = _gas > 0.05f ? Spec.Pull * _gas * Mathf.Clamp01(1.08f - along / Spec.Fast) : 0f;
                if (_brake > 0.05f) go -= along > 0.6f ? Spec.Stop * _brake : Spec.Pull * 0.45f * _brake * Mathf.Clamp01(1f + along / (Spec.Fast * 0.25f));
                go -= along * (_gas > 0.05f ? 0.06f : driver ? Spec.Drag : 1.6f);
                rb.AddForce((fwd * go - side * Mathf.Clamp(across * Spec.Grip * 0.25f, -Spec.Grip, Spec.Grip)) * wet, ForceMode.Acceleration);
            }
            else if (aground)
            {
                // On the beach it slides like a stranded boat does: slowly, but you can get it off again.
                float want = driver ? (_gas - _brake) * 2.2f : 0f;
                Vector3 slide = fwd * Mathf.Clamp((want - along) * 5f, -9f, 9f) - side * Mathf.Clamp(across * 6f, -9f, 9f);
                rb.AddForce(slide, ForceMode.Acceleration);
            }
            // It turns with the water its engine throws: a bit when you stand still, most when you're moving.
            float grip = Mathf.Max(wet, aground ? 0.5f : 0f), quick = Mathf.Clamp01(Mathf.Abs(along) / (Spec.Fast * 0.3f) + _gas * 0.35f);
            float round = driver ? _steer * Spec.Wide1 * Mathf.Deg2Rad * quick * Mathf.Lerp(1f, 0.62f, Mathf.Clamp01(along / Spec.Fast)) * (along < -0.4f ? -1f : 1f) : 0f;
            rb.AddTorque(Vector3.up * ((round - rb.angularVelocity.y) * 5f * grip), ForceMode.Acceleration);
            // Its nose comes up when it goes, it leans into a corner, and it never stays upside down.
            float fast = Mathf.Clamp01(along / Spec.Fast), nose = driver ? _gas * (1f - fast) * 7f + fast * 3.5f : 0f, lean = -_steer * fast * Spec.Wide2;
            if (wet == 0f && !aground) { nose = -6f; lean = 0f; }
            var level = Quaternion.LookRotation(fwd, Vector3.up) * Quaternion.Euler(-nose, 0, lean);
            Vector3 fix = Vector3.Cross(transform.up, level * Vector3.up) + transform.right * Vector3.Dot(Vector3.Cross(transform.forward, level * Vector3.forward), transform.right) * 0.5f;
            Vector3 spin = rb.angularVelocity - Vector3.up * rb.angularVelocity.y;
            float firm = aground ? 0.35f : wet > 0f ? 1f : 0.3f;
            rb.AddTorque((fix * 34f - spin * 7f) * firm, ForceMode.Acceleration);
            // Nobody in it and nothing moves: let it sleep.
            _calm = driver || vel.sqrMagnitude > 0.004f || rb.angularVelocity.sqrMagnitude > 0.004f ? 0f : _calm + dt;
            if (_calm > 1.5f) { _calm = 0f; rb.Sleep(); }
            if (vel.sqrMagnitude > 9f && G.Mode != null) G.Mode.RunOver(_in[0], this, vel);
        }

        // ---------------------------------------------------------------- what you see of it

        static Material _foam;
        TrailRenderer _wake;
        float _spray;

        void Wake(float speed)
        {
            float sea = SeaAt(transform.position, true), fast = Mathf.Abs(speed);
            bool on = fast > 1.2f && Mathf.Abs(transform.position.y - sea) < 0.7f;
            if (_wake == null)
            {
                if (!on) return;
                var go = new GameObject("Wake") { layer = Layers.Actor };
                go.transform.SetParent(transform, false);
                _wake = go.AddComponent<TrailRenderer>();
                _wake.sharedMaterial = _foam != null ? _foam : _foam = new Material(Resources.Load<Shader>("Shaders/Wake"));
                _wake.alignment = LineAlignment.TransformZ;
                _wake.textureMode = LineTextureMode.Tile;
                _wake.time = 2.6f;
                _wake.minVertexDistance = 0.45f;
                _wake.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _wake.receiveShadows = false;
                float w = Spec.Box.x;
                _wake.widthCurve = new AnimationCurve(new Keyframe(0f, w * 1.1f), new Keyframe(0.25f, w * 1.9f), new Keyframe(1f, w * 3.2f));
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0.75f, 0f), new GradientAlphaKey(0.4f, 0.3f), new GradientAlphaKey(0f, 1f) });
                _wake.colorGradient = g;
            }
            Vector3 at = transform.TransformPoint(new Vector3(0, 0, -Spec.Box.z * 0.8f));
            _wake.transform.SetPositionAndRotation(new Vector3(at.x, sea + 0.035f, at.z), Quaternion.LookRotation(Vector3.down, transform.forward));
            _wake.emitting = on;
            _spray -= Time.deltaTime * fast;
            if (!on || fast < Spec.Fast * 0.35f || _spray > 0f || Pace.Level > 2) return;
            _spray = Pace.Level > 1 ? 1.5f : 0.7f;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 from = transform.TransformPoint(new Vector3(s * Spec.Box.x * 0.75f, 0, Spec.Box.z * 0.3f));
                from.y = sea + 0.05f;
                Gore.Water(from, transform.right * (s * Random.Range(1.5f, 3.2f)) + transform.forward * (speed * 0.4f) + Vector3.up * Random.Range(1.2f, 2.6f), 0.7f);
            }
        }
    }
}
