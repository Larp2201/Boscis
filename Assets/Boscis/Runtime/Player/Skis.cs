using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// Getting about with boots or skis where your hands were (Modes/FootballMode, Modes/SkiMode). Hands don't push you any more:
    /// in boots the left stick runs, on skis a trigger goes and you steer by turning both skis.
    /// </summary>
    public partial class PlayerRig
    {
        public Footwear Shoes => Avatar.Shoes;
        /// <summary>Your hands are something else right now: nothing to hold on or push off with.</summary>
        public bool Shod => Avatar.Shoes != Footwear.None && !Dead;
        /// <summary>The bottom of a boot or a ski is this far under your palm.</summary>
        const float Sole = 0.052f;

        const float Thrusting = 16f, Air = 0.0072f, Grip = 5.5f, Hover = 0.05f;
        /// <summary>How fast you're going down the mountain, and how long you've been in the air.</summary>
        public float SkiSpeed { get; private set; }
        public float Airborne { get; private set; }
        Vector3 _skiV, _skiN = Vector3.up;
        float _lostSnow, _skiYaw, _tumble, _whoosh;
        bool _onSnow, _hopDown;
        AudioSource _rush;
        readonly ButtonEdge _topButton = new ButtonEdge(), _leap = new ButtonEdge();

        /// <summary>Where a boot really is: flat on the ground when it touches that, otherwise wherever your hand is.</summary>
        void Shoe(ref Vector3 at, ref Quaternion rot)
        {
            float top = Mathf.Max(_head.position.y, at.y + 0.05f);
            RaycastHit hit;
            if (!Physics.Raycast(new Vector3(at.x, top, at.z), Vector3.down, out hit, top - at.y + Sole + 0.12f, Layers.WorldMask, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.35f) return;
            float over = at.y - Sole - hit.point.y;
            Vector3 f = Vector3.ProjectOnPlane(Toes(rot), hit.normal);
            if (f.sqrMagnitude < 1e-4f) return;
            var flat = Quaternion.LookRotation(f, hit.normal);
            // It turns flat on the last bit down, so it never jumps.
            rot = Quaternion.Slerp(flat, rot, Mathf.Clamp01(over / 0.12f));
            if (over < 0f) at.y -= over;
        }

        /// <summary>Which way the toes point, also when your arm hangs straight down.</summary>
        static Vector3 Toes(Quaternion rot)
        {
            Vector3 f = rot * Vector3.forward, u = rot * Vector3.up;
            return Vector3.Lerp(f, f.y < 0f ? u : -u, Mathf.Clamp01((Mathf.Abs(f.y) - 0.6f) / 0.3f));
        }

        /// <summary>PC (only for tests): feet on the ground under you, and a kick instead of a punch.</summary>
        void ShoePose(ref Vector3 l, ref Vector3 r, ref Quaternion lr, ref Quaternion rr, float jab, float swing)
        {
            var yaw = Quaternion.Euler(0, _head.eulerAngles.y, 0);
            Vector3 low = _head.position + Vector3.down * (Eye - 0.06f);
            float step = Shoes == Footwear.Boots ? swing * 0.2f : 0f;
            l = low + yaw * new Vector3(-0.17f, Mathf.Max(0f, step) * 0.5f, 0.3f + step);
            r = low + yaw * new Vector3(0.17f, Mathf.Max(0f, -step) * 0.5f + jab * 0.25f, 0.3f - step + jab * 1.6f);
            lr = rr = yaw;
        }

        // ---------------------------------------------------------------- skis

        float YawOf(Transform hand)
        {
            Vector3 f = Toes(hand.rotation);
            return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
        }

        void SkiButtons()
        {
            if (InVR && _topButton.Pressed(XRInputs.Secondary(XRNode.RightHand)) && !WristMenu.IsOpen) ToTop();
        }

        /// <summary>Back to the top (or, on the run that never ends, back on the run).</summary>
        public void ToTop()
        {
            if (Dead || Shoes == Footwear.None && Game.Instance.Playing.HasValue) return;
            bool far = HeadPosition.x > Endless.X - 1200f && MountainMap.Forever != null;
            if (far) BackOnRun();
            else { Teleport(MountainMap.Top + new Vector3(Random.Range(-5f, 5f), 0.2f, 0), 0f); Still(); }
            Sfx.Play(Sfx.Unfold, HeadPosition, 0.8f);
            Edges.Blink();
        }

        float _hopFor, _hopped;
        void Still() { _skiV = Vector3.zero; SkiSpeed = 0f; _lostSnow = 0f; Airborne = 0f; _onSnow = true; }

        void BackOnRun()
        {
            var run = MountainMap.Forever;
            float s = Mathf.Max(6f, HeadPosition.z);
            run.Ready(s);
            Vector3 way = run.Way(s);
            Teleport(run.At(s, 0f) + Vector3.up * 0.2f, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg);
            Still();
        }

        bool Snow(Vector3 from, float reach, out RaycastHit hit) => Physics.Raycast(from, Vector3.down, out hit, reach, Layers.WorldMask, QueryTriggerInteraction.Ignore);

        /// <summary>One step of going downhill far too fast.</summary>
        void Ski()
        {
            float dt = Time.fixedDeltaTime;
            Body.useGravity = false;
            if (Frozen || Driving || Captive) { _skiV = Vector3.zero; SkiSpeed = 0f; Body.linearVelocity = _held || Driving || Captive ? Vector3.zero : new Vector3(0, Body.linearVelocity.y - 11.5f * dt, 0); return; }
            // Something stopped you that wasn't snow.
            Vector3 real = Body.linearVelocity;
            _tumble -= dt;
            if (_tumble <= 0f && new Vector2(_skiV.x, _skiV.z).magnitude - new Vector2(real.x, real.z).magnitude > 7f) Tumble(real);
            Vector3 v = real;

            float yl = InVR ? YawOf(_left) : _head.eulerAngles.y, yr = InVR ? YawOf(_right) : yl, wedge = Mathf.DeltaAngle(yr, yl); // toes together: more than 0
            _skiYaw = yl + Mathf.DeltaAngle(yl, yr) * 0.5f;
            float go = InVR ? Mathf.Max(Tools.HandBusy(XRNode.RightHand) ? 0f : XRInputs.Trigger(XRNode.RightHand), Tools.HandBusy(XRNode.LeftHand) ? 0f : XRInputs.Trigger(XRNode.LeftHand)) : Mathf.Clamp01(Controls.Move.y);
            float brake = InVR ? Mathf.Clamp01((wedge - 28f) / 30f) : Mathf.Clamp01(-Controls.Move.y);
            if (InVR && XRInputs.Grip(XRNode.LeftHand) > 0.6f && XRInputs.Grip(XRNode.RightHand) > 0.6f) brake = 1f;
            bool hop = InVR ? _leap.Pressed(XRInputs.Primary(XRNode.RightHand)) : Controls.JumpHeld && !_hopDown;
            _hopDown = Controls.JumpHeld;
            // Going fast you're a hand off the snow half of the time: a jump pressed just then waits until you touch it.
            _hopFor = hop ? 0.35f : _hopFor - dt;
            hop = _hopFor > 0f;

            Vector3 head = HeadPosition, way = Quaternion.Euler(0, _skiYaw, 0) * Vector3.forward, n = Vector3.up;
            float stand = (InVR ? Belly : Eye) + Hover;
            Vector3 feet = head + Vector3.down * stand;
            PickUp(feet, ref v);
            if (Grind(feet, hop, ref v, dt)) { Body.linearVelocity = _skiV = v; SkiSpeed = v.magnitude; return; }
            RaycastHit hit, a, b;
            bool under = Snow(head + Vector3.up * 0.6f, 80f, out hit);
            float high = under ? hit.distance - 0.6f - stand : 99f;
            if (under)
            {
                n = hit.normal;
                // The slope of a ski's length, not of the one lump you're on.
                float k = 0.7f + v.magnitude * 0.02f;
                if (Snow(head + way * k + Vector3.up * 1.5f, 6f, out a) && Snow(head - way * k + Vector3.up * 1.5f, 6f, out b) && Mathf.Abs(a.point.y - b.point.y) < k * 2.4f)
                {
                    Vector3 along = a.point - b.point, side = Vector3.Cross(Vector3.up, way);
                    side = Vector3.ProjectOnPlane(side, hit.normal).normalized;
                    n = Vector3.Cross(along, side).normalized;
                    if (n.y < 0f) n = -n;
                }
            }
            float away = Vector3.Dot(v, n);
            bool was = _onSnow;
            _onSnow = under && (high < 0.03f || high < 0.22f && was && away < 2.2f);
            // Just jumped, and the hill comes up under you as fast as you do? Then you go up with it, and off it.
            _hopped -= dt;
            if (_onSnow && _hopped > 0f)
            {
                _onSnow = false;
                v = Vector3.ProjectOnPlane(v, n) + n * Mathf.Max(0f, -high * 11f) + Vector3.up * 5.4f;
            }
            if (_onSnow)
            {
                if (!was && Airborne > 0.25f) Land(away);
                Airborne = 0f;
                _skiN = Vector3.Slerp(_skiN, n, 1f - Mathf.Exp(-16f * dt)).normalized;
                Vector3 f = Vector3.ProjectOnPlane(way, n).normalized, flat = Vector3.ProjectOnPlane(v, n);
                Vector3 pull = Vector3.ProjectOnPlane(Physics.gravity, n);
                flat += (pull * 1.25f + f * (Thrusting * go * SpeedScale * Pace)) * dt;
                // The edges: sideways speed turns into speed the way your skis point.
                float forward = Vector3.Dot(flat, f);
                Vector3 across = flat - f * forward, kept = across * Mathf.Exp(-Grip * dt);
                forward += (forward < 0f ? -1f : 1f) * (across.magnitude - kept.magnitude) * 0.62f;
                flat = f * forward + kept;
                float speed = flat.magnitude;
                float slow = Air * speed * speed + (go < 0.1f ? 0.5f : 0.1f) + brake * 17f;
                if (go < 0.1f && speed < 0.6f && pull.magnitude < 1.6f) flat = Vector3.zero; else flat *= Mathf.Max(0f, speed - slow * dt) / Mathf.Max(0.01f, speed);
                // Up or down onto the snow, softly.
                v = flat + n * Mathf.Clamp(-high * 11f, -3f, 7f);
                if (hop) { v += Vector3.up * 5.4f; _onSnow = false; _hopFor = 0f; _hopped = 0.25f; Sfx.Play(Sfx.Step, HeadPosition, 0.5f); }
                if (speed > 6f && (brake > 0.3f || across.magnitude > 3f || Random.value < speed * 0.012f)) Gore.Dust(hit.point + Vector3.up * 0.05f - way * 0.4f, Vector3.up - way * 0.6f, across.magnitude > 3f ? 3 : 1);
                if (speed > 4f && Time.time > _whoosh) { _whoosh = Time.time + 0.09f; Buzz(Mathf.Clamp01(speed * 0.004f + across.magnitude * 0.03f), 0.03f); }
            }
            else
            {
                if (Airborne <= 0f) { _offAt = head; _tricks.Clear(); _spun = 0f; }
                Airborne += dt;
                Tricks(dt);
                Vector3 flat = new Vector3(v.x, 0, v.z);
                flat = Vector3.RotateTowards(flat, way * flat.magnitude, 0.55f * dt, 0f);
                v = new Vector3(flat.x, v.y - 11.5f * dt, flat.z);
                v *= 1f - Mathf.Min(0.5f, Air * 0.35f * v.magnitude * dt);
                _skiN = Vector3.Slerp(_skiN, Vector3.up, 1f - Mathf.Exp(-2f * dt));
                // Straight through the snow in one slow frame? Then up again.
                if (!under) { RaycastHit up; if (Snow(head + Vector3.up * 40f, 40f, out up)) { Body.position += Vector3.up * (up.point.y + stand - head.y); transform.position = Body.position; v.y = 0f; } }
            }
            _lostSnow = under ? 0f : _lostSnow + dt;
            if (_lostSnow > 1.5f) { Still(); ToTop(); return; }
            Body.linearVelocity = _skiV = v;
            SkiSpeed = v.magnitude;
        }

        void Land(float into)
        {
            Buzz(Mathf.Clamp01(Airborne * 0.5f), 0.12f);
            Sfx.Play(Sfx.Thud, HeadPosition, Mathf.Clamp(Airborne * 0.35f, 0.2f, 0.8f));
            Gore.Dust(BodyPosition + Vector3.down * 0.3f, Vector3.up, 14);
            string did = "";
            int points = 0;
            foreach (var t in _tricks) { did += (did == "" ? "" : " + ") + t.Key; points += t.Value; }
            points *= Mathf.Max(1, _tricks.Count);
            if (points > 0) { did += (_tricks.Count > 1 ? "  x" + _tricks.Count : "") + "   +" + points; Game.Instance.Do(new NetAct { Kind = ActKind.Stunt, A = 2, F = points }); Sfx.Play(Sfx.Coin, HeadPosition, 0.7f); Stunts++; }
            _tricks.Clear();
            if (Airborne < 0.9f) { if (points > 0) Game.Instance.ShowHud(did, 1.6f); return; }
            float far = new Vector2(HeadPosition.x - _offAt.x, HeadPosition.z - _offAt.z).magnitude;
            Farthest = Mathf.Max(Farthest, far);
            Game.Instance.ShowHud((Airborne > 2.4f ? "UNREAL AIR " : Airborne > 1.6f ? "HUGE AIR " : "BIG AIR ") + Mathf.RoundToInt(far) + " m" + (points > 0 ? "\n" + did : ""), 1.8f);
            Game.Instance.Do(new NetAct { Kind = ActKind.Stunt, F = Mathf.Min(Airborne, 8f) });
        }

        // ---------------------------------------------------------------- tricks, rails and what lies about

        readonly Dictionary<string, int> _tricks = new Dictionary<string, int>();
        readonly Dictionary<string, float> _pose = new Dictionary<string, float>();
        Vector3 _offAt, _feetWas;
        float _spun, _yawWas, _railed, _railRest;
        /// <summary>For the automatic playtest.</summary>
        public static int Stunts;
        public static float Farthest;

        /// <summary>What your arms do while you're in the air. Hold it for a moment and it counts.</summary>
        void Tricks(float dt)
        {
            float yaw = _head.eulerAngles.y;
            _spun = Airborne < 0.05f ? 0f : _spun + Mathf.DeltaAngle(_yawWas, yaw);
            _yawWas = yaw;
            if (!InVR || Airborne < 0.25f) { _pose.Clear(); return; }
            var facing = Quaternion.Inverse(Quaternion.Euler(0, yaw, 0));
            Vector3 l = facing * (_left.position - _head.position), r = facing * (_right.position - _head.position);
            float apart = (l - r).magnitude;
            Pose("X", 50, l.x > r.x + 0.06f, dt);
            Pose("STAR", 40, l.x < r.x && apart > 1.05f, dt);
            Pose("GRAB", 60, l.x <= r.x + 0.06f && apart < 0.17f, dt);
            Pose("NO HANDS", 60, l.y > 0.12f && r.y > 0.12f, dt);
            Pose("TAIL", 70, l.z < -0.16f && r.z < -0.16f, dt);
            float turns = Mathf.Abs(_spun);
            if (turns > 660f) { _tricks.Remove("360"); _tricks["720"] = 400; } else if (turns > 320f) _tricks["360"] = 150;
        }

        void Pose(string name, int points, bool on, float dt)
        {
            float t;
            _pose.TryGetValue(name, out t);
            _pose[name] = t = on ? t + dt : 0f;
            if (t < 0.16f || _tricks.ContainsKey(name)) return;
            _tricks[name] = points;
            Buzz(0.5f, 0.06f);
            Sfx.Play(Sfx.Click, HeadPosition, 0.6f);
        }

        /// <summary>On a rail: it carries you to its end, A hops off.</summary>
        bool Grind(Vector3 feet, bool hop, ref Vector3 v, float dt)
        {
            _railRest -= dt;
            Vector3 at, way;
            bool on = _railRest <= 0f && _tumble <= 0f && v.y < 2.5f && SlopeBit.OnRail(feet, _railed > 0f ? 0.9f : 0.55f, out at, out way);
            if (!on) { if (_railed > 0f) OffRail(); return false; }
            SlopeBit.OnRail(feet, 0.9f, out at, out way);
            float along = Vector3.Dot(v, way);
            if (_railed <= 0f && Mathf.Abs(along) < 3f) return false;
            if (along < 0f) { way = -way; along = -along; }
            along = Mathf.Max(7f, along + (-way.y * 14f - 0.6f) * dt);
            v = way * along + Vector3.ClampMagnitude(at - feet, 0.5f) * 12f;
            _railed += dt;
            Airborne = 0f;
            _onSnow = false;
            _lostSnow = 0f;
            Buzz(0.35f, 0.03f);
            if (Random.value < 0.5f) Gore.Flake(at, -way * 3f + Random.insideUnitSphere * 1.6f + Vector3.up, 0.35f);
            if (!hop) return true;
            v += Vector3.up * 5.4f;
            _hopFor = 0f; _hopped = 0.25f; _railRest = 0.35f;
            OffRail();
            return true;
        }

        void OffRail()
        {
            int points = Mathf.Clamp(Mathf.RoundToInt(_railed * 90f), 0, 200);
            _railed = 0f;
            if (points < 20) return;
            Stunts++;
            Game.Instance.ShowHud("GRIND  +" + points, 1.1f);
            Sfx.Play(Sfx.Coin, HeadPosition, 0.6f);
            Game.Instance.Do(new NetAct { Kind = ActKind.Stunt, A = 2, F = points });
        }

        void PickUp(Vector3 feet, ref Vector3 v)
        {
            var bit = (feet - _feetWas).sqrMagnitude < 25f ? SlopeBit.Under(_feetWas, feet) : null;
            _feetWas = feet;
            if (bit == null) return;
            if (bit.Kind == SlopeBit.Sort.Banana)
            {
                Sfx.Play(Sfx.Coin, HeadPosition, 0.6f);
                Buzz(0.3f, 0.05f);
                Game.Instance.Do(new NetAct { Kind = ActKind.Stunt, A = 3 });
                return;
            }
            Vector3 way = (bit.B - bit.A).normalized;
            v += way * 13f;
            Sfx.Play(Sfx.Whoosh2, HeadPosition, 0.9f);
            Buzz(0.8f, 0.2f);
            Stunts++;
        }

        /// <summary>The avalanche got you.</summary>
        public void Buried()
        {
            Tumble(Body.linearVelocity);
            Game.Instance.ShowHud("BURIED!", 1.8f);
            Edges.Blink();
        }

        void Tumble(Vector3 left)
        {
            float speed = _skiV.magnitude;
            _tricks.Clear();
            _railed = 0f;
            _tumble = 1.5f;
            _stun = Mathf.Max(_stun, 0.9f);
            Buzz(1f, 0.5f);
            Sfx.Play(Sfx.Thud, HeadPosition, 1f);
            Gore.Dust(HeadPosition + _skiV.normalized * 0.4f, Vector3.up, 26);
            Game.Instance.ShowHud(speed > 28f ? "WIPEOUT!\n" + Mathf.RoundToInt(speed * 2.237f) + " mph into that" : "WIPEOUT!", 1.4f);
            Game.Instance.Do(new NetAct { Kind = ActKind.Stunt, A = 1, F = speed });
            // Not stuck behind the same tree: a step back and to the side.
            Vector3 back = -_skiV.normalized;
            back.y = 0f;
            transform.position += back * 0.8f + Vector3.up * 0.15f;
            Body.position = transform.position;
            _skiV = Vector3.zero;
        }

        /// <summary>Wind in your ears, and darker edges.</summary>
        void Rush()
        {
            bool ski = Shoes == Footwear.Skis && !Dead;
            float speed = ski ? SkiSpeed : Using(Core.Ability.Jet) || Driving ? Speeding : 0f;
            Edges.Fast(Camera, Save.Data.Comfort && InVR ? Mathf.Max(Woozy.Dim, Mathf.Clamp01((speed - 9f) / 26f)) : Woozy.Dim);
            if (!ski) { if (_rush != null) _rush.volume = 0f; return; }
            if (_rush == null) _rush = Sfx.Looped(_head.gameObject, Sfx.Wind, 0f, true);
            _rush.volume = Mathf.Lerp(_rush.volume, Mathf.Clamp01(SkiSpeed / 40f) * 0.85f, 1f - Mathf.Exp(-4f * Time.deltaTime));
            _rush.pitch = 0.8f + Mathf.Clamp01(SkiSpeed / 50f) * 0.9f;
        }
        float Speeding => Driving && Car != null && Car.Kind != RideKind.Board ? Car.Thing.Speed : Driving ? 0f : Body.linearVelocity.magnitude;
    }

    /// <summary>A dark ring round what you see while you go fast (a setting on the watch): much less dizzy in VR.</summary>
    public class Edges : MonoBehaviour
    {
        static Edges _me;
        Material _mat;
        Renderer _r;
        float _now, _blink;
        const float Away = 0.3f;

        public static void Fast(Camera cam, float amount)
        {
            if (_me == null) { if (amount <= 0f) return; _me = Build(cam); if (_me == null) return; }
            _me.Set(amount);
        }
        /// <summary>A short dark moment (put somewhere else).</summary>
        public static void Blink() { if (_me != null) _me._blink = 1f; }

        static Edges Build(Camera cam)
        {
            var shader = Resources.Load<Shader>("Shaders/Edges");
            if (shader == null || !shader.isSupported) return null;
            var go = new GameObject("Edges") { layer = Layers.HudOnly };
            go.transform.SetParent(cam.transform, false);
            go.transform.localPosition = new Vector3(0, 0, Away);
            const int N = 40;
            float[] ring = { Mathf.Tan(24f * Mathf.Deg2Rad) * Away, Mathf.Tan(34f * Mathf.Deg2Rad) * Away, Mathf.Tan(43f * Mathf.Deg2Rad) * Away, 1.6f };
            byte[] dark = { 0, 120, 235, 255 };
            var v = new Vector3[N * 4]; var c = new Color32[N * 4]; var t = new int[N * 18];
            for (int i = 0; i < N; i++)
                for (int k = 0; k < 4; k++)
                {
                    float a = i * Mathf.PI * 2f / N;
                    v[i * 4 + k] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * ring[k];
                    c[i * 4 + k] = new Color32(0, 0, 0, dark[k]);
                    if (k == 3) continue;
                    int j = (i * 3 + k) * 6, p = i * 4 + k, q = (i + 1) % N * 4 + k;
                    t[j] = p; t[j + 1] = p + 1; t[j + 2] = q + 1; t[j + 3] = p; t[j + 4] = q + 1; t[j + 5] = q;
                }
            var m = new Mesh { name = "Edges", vertices = v, colors32 = c, triangles = t, bounds = new Bounds(Vector3.zero, Vector3.one * 4f) };
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var e = go.AddComponent<Edges>();
            e._r = go.AddComponent<MeshRenderer>();
            e._r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            e._r.sharedMaterial = e._mat = new Material(shader) { name = "Edges", renderQueue = 4000 };
            return e;
        }

        void Set(float want)
        {
            _blink = Mathf.MoveTowards(_blink, 0f, Time.deltaTime * 2.5f);
            _now = Mathf.Lerp(_now, want, 1f - Mathf.Exp(-5f * Time.deltaTime));
            float a = Mathf.Max(_now * 0.94f, _blink);
            _r.enabled = a > 0.02f;
            if (_r.enabled) _mat.SetFloat("_Amount", a);
        }
    }
}
