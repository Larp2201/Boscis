using UnityEngine;
using UnityEngine.XR;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// Climbing a wall on a rope (attackers in Siege, and agents). Press the ability button right at a wall that goes up: a rope comes down from its
    /// edge. The left stick takes you up, down and along it, your hands stay free for a gun, and at the top you hop over. The button again lets go.
    /// </summary>
    public partial class PlayerRig
    {
        const float Climb = 4.2f, Off = 0.62f, Tallest = 34f;
        public bool Roping { get; private set; }
        public Vector3 RopeTop { get; private set; }
        Vector3 _wall, _wallAt;
        float _ropeFor;
        Rope _rope;

        /// <summary>Do you have a rope with you?</summary>
        bool MayRope
        {
            get
            {
                var g = Game.Instance;
                if (Dead || Frozen || Driving || Captive || AsMonster.HasValue || !g.Playing.HasValue || g.Round.Phase != RoundPhase.Playing) return false;
                if (g.Playing == GameMode.Agent) return true;
                var me = g.InfoOf(g.MyId);
                return g.Playing == GameMode.Siege && g.Round.Stage == SiegeMode.Attack && me.HasValue && me.Value.Team == SiegeMode.Attackers;
            }
        }

        /// <summary>The ability button. True: that was about the rope.</summary>
        bool RopeButton()
        {
            if (Roping) { LetGo(false); return true; }
            if (!MayRope) return false;
            RaycastHit hit;
            Vector3 f = _head.forward;
            f.y = 0f;
            Vector3 from = HeadPosition + Vector3.down * 0.15f;
            if (f.sqrMagnitude < 0.01f || !Physics.SphereCast(from, 0.12f, f.normalized, out hit, 1.9f, Layers.WorldMask, QueryTriggerInteraction.Ignore) || Mathf.Abs(hit.normal.y) > 0.35f)
            {
                Game.Instance.ShowHud("Stand right in front of a wall", 1.2f);
                return true;
            }
            Vector3 n = hit.normal;
            n.y = 0f;
            n.Normalize();
            // Up along the wall until there's no more wall.
            float top = -1f;
            int gaps = 0;
            for (float h = 0.5f; h < Tallest; h += 0.5f)
            {
                RaycastHit up;
                Vector3 p = hit.point + n * 0.35f;
                p.y = from.y + h;
                if (Physics.Raycast(new Vector3(p.x, from.y, p.z), Vector3.up, out up, h, Layers.WorldMask, QueryTriggerInteraction.Ignore)) break; // a roof over it
                if (Physics.Raycast(p, -n, 1.1f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) { top = h; gaps = 0; }
                else if (++gaps > 5) break; // a window isn't the end of the wall
            }
            if (top < 1.4f) { Game.Instance.ShowHud(top < 0f ? "Nothing to hang on to" : "That's low enough to climb", 1.2f); return true; }
            Roping = true;
            _ropeFor = 0f;
            _wall = n;
            _wallAt = hit.point;
            RopeTop = new Vector3(hit.point.x, from.y + top + 0.25f, hit.point.z) + n * 0.12f;
            Sfx.Play(Sfx.Whoosh2, HeadPosition, 0.7f);
            Buzz(0.8f, 0.15f);
            Show(true);
            return true;
        }

        void LetGo(bool over)
        {
            if (!Roping) return;
            Roping = false;
            Show(false);
            Body.useGravity = true;
            if (over) Body.linearVelocity = Vector3.up * 3.6f - _wall * 3.4f;
            Buzz(0.4f, 0.08f);
        }

        void Show(bool on)
        {
            if (_rope != null) Destroy(_rope.gameObject);
            _rope = on ? Rope.Hang(RopeTop, Avatar.Body) : null;
            Game.Instance.Emit(new NetAct { Kind = ActKind.Fx, A = 21, B = Game.Instance.MyId, P = Num.N(RopeTop), F = on ? 1f : 0f });
        }

        /// <summary>One step of hanging on it. False: you aren't.</summary>
        bool RopeStep()
        {
            if (!Roping) return false;
            if (!MayRope) { LetGo(false); return false; }
            float dt = Time.fixedDeltaTime;
            _ropeFor += dt;
            Vector2 st = InVR ? XRInputs.Stick(XRNode.LeftHand) : Controls.Move;
            if (st.magnitude < 0.15f) st = Vector2.zero;
            Vector3 along = Vector3.Cross(Vector3.up, -_wall), at = HeadPosition;
            RaycastHit hit;
            if (Physics.Raycast(at + Vector3.down * 0.25f, -_wall, out hit, 1.8f, Layers.WorldMask, QueryTriggerInteraction.Ignore) && Vector3.Dot(hit.normal, _wall) > 0.8f) _wallAt = hit.point;
            float out_ = Vector3.Dot(at - _wallAt, _wall), side = Vector3.Dot(at - RopeTop, along);
            // Over the edge.
            if (at.y > RopeTop.y - 0.1f && st.y > 0.3f) { LetGo(true); return true; }
            if (st.y < -0.3f && _ropeFor > 0.4f && Grounded()) { LetGo(false); return true; }
            float sway = side > 5f && st.x > 0f || side < -5f && st.x < 0f ? 0f : st.x;
            Vector3 v = Vector3.up * st.y * Climb * SpeedScale + along * sway * 2.6f + _wall * Mathf.Clamp((Off - out_) * 6f, -3f, 3f);
            if (at.y > RopeTop.y && v.y > 0f) v.y = 0f;
            Body.useGravity = false;
            Body.linearVelocity = Vector3.MoveTowards(Body.linearVelocity, v, 40f * dt);
            return true;
        }
    }

    /// <summary>The rope itself, from the edge of the roof to somebody's belt, and a bit hanging down under them.</summary>
    public class Rope : MonoBehaviour
    {
        static readonly System.Collections.Generic.Dictionary<int, Rope> Others = new System.Collections.Generic.Dictionary<int, Rope>();
        LineRenderer _line;
        Vector3 _top;
        Transform _on;

        public static Rope Hang(Vector3 top, Transform on)
        {
            var go = new GameObject("Rope") { layer = Layers.Actor };
            go.transform.SetParent(GameMap.Loose, false);
            var r = go.AddComponent<Rope>();
            r._top = top;
            r._on = on;
            r._line = go.AddComponent<LineRenderer>();
            r._line.sharedMaterial = Palette.Mat("Black");
            r._line.widthMultiplier = 0.028f;
            r._line.positionCount = 4;
            r._line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var hook = Make.Box(go.transform, "Hook", Vector3.zero, new Vector3(0.09f, 0.05f, 0.16f), "Metal", 0f, false);
            hook.transform.position = top;
            hook.layer = Layers.Actor;
            return r;
        }

        /// <summary>Somebody else's.</summary>
        public static void Take(int id, Vector3 top, bool on)
        {
            Rope old;
            if (Others.TryGetValue(id, out old) && old != null) Destroy(old.gameObject);
            Others.Remove(id);
            var av = on && id != Game.Instance.MyId ? Game.Instance.AvatarOf(id) : null;
            if (av != null) Others[id] = Hang(top, av.Body);
        }

        void LateUpdate()
        {
            if (_on == null) { Destroy(gameObject); return; }
            Vector3 belt = _on.position + Vector3.down * 0.3f;
            _line.SetPosition(0, _top);
            _line.SetPosition(1, belt + Vector3.up * 0.1f);
            _line.SetPosition(2, belt);
            _line.SetPosition(3, belt + Vector3.down * 1.1f + _on.right * Mathf.Sin(Time.time * 2f) * 0.06f);
        }
    }
}
