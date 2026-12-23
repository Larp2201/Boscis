using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// The sound of where you are, and everything that's meant to make you nervous in the scary rounds: your heart when something
    /// is near, steps behind you, lamps that flicker, somebody standing at the end of the corridor... and the jump scare when it gets you.
    /// Only on your own machine: everybody gets their own frights.
    /// </summary>
    public class Dread : MonoBehaviour
    {
        /// <summary>How close the nearest monster is: 1 = nowhere near, 0 = right on top of you.</summary>
        public static float Near { get; private set; } = 1f;
        /// <summary>Frights so far, for the automatic playtest.</summary>
        public static int Frights { get; private set; }

        AudioSource _bed, _fear;
        float _beat, _next = 15f, _sting, _look, _drip;
        Vector3? _step;
        float _stepLeft, _stepNext;
        GameObject _figure;
        float _figureLeft, _seen;
        Jumpscare _scare;

        static Game G => Game.Instance;

        string _goal;
        float _chase;

        /// <summary>Hands, in something red, along a wall near you. They weren't there before, and the last ones slide down.</summary>
        bool Prints(Vector3 me)
        {
            if (!Save.Gore) return false;
            RaycastHit hit;
            Vector3 f = Flat(G.Player.Camera.transform.forward);
            for (int i = 0; i < 24; i++)
            {
                Vector3 way = Quaternion.Euler(Random.Range(-6f, 4f), Random.Range(-75f, 75f), 0) * f;
                if (!Physics.Raycast(me, way, out hit, 9f, Layers.WorldMask, QueryTriggerInteraction.Ignore) || hit.distance < 1.4f || Mathf.Abs(hit.normal.y) > 0.1f) continue;
                Vector3 side = Vector3.Cross(Vector3.up, hit.normal).normalized * (Random.value < 0.5f ? 1f : -1f);
                int made = 0, want = Random.Range(3, 6);
                for (int k = 0; k < want; k++)
                {
                    RaycastHit on;
                    Vector3 at = hit.point + hit.normal * 0.3f + side * (k * 0.3f - 0.4f) + Vector3.up * (Random.Range(-0.12f, 0.12f) - k * 0.05f);
                    if (!Physics.Raycast(at, -hit.normal, out on, 0.36f, Layers.WorldMask, QueryTriggerInteraction.Ignore) || Vector3.Dot(on.normal, hit.normal) < 0.98f) continue;
                    Handprint.Leave(on.point, on.normal, k % 2 == 0, k >= want - 2 ? Random.Range(0.5f, 1.2f) : 0f);
                    made++;
                }
                if (made > 0) return true;
            }
            return false;
        }

        /// <summary>Something runs across in front of you, from one side to the other.</summary>
        bool Dart(Vector3 me)
        {
            if (!Stand(me)) return false;
            Vector3 side = Vector3.Cross(Vector3.up, Flat(_figure.transform.position - me)) * (Random.value < 0.5f ? 1f : -1f);
            _run = side * 7.5f;
            _figure.transform.position -= side * 1.5f;
            _figure.transform.rotation = Quaternion.LookRotation(-side) * Quaternion.Euler(-24f, 0, 0);
            _figureLeft = 1.3f;
            for (int i = 0; i < 4; i++) StartCoroutine(Patter(i * 0.13f));
            return true;
        }
        Vector3 _run;
        System.Collections.IEnumerator Patter(float wait)
        {
            yield return new WaitForSeconds(wait);
            if (_figure != null) Sfx.Play(Sfx.Step, _figure.transform.position, 1f);
        }

        /// <summary>Story: whatever lives here notices when you take something, and when you're about to get away.</summary>
        void Notice(Vector3 me, float dt)
        {
            string goal = G.Round.Goal ?? "";
            if (_goal != null && goal != _goal && _goal.Length > 0 && goal.Length > 0)
            {
                Frights++;
                G.Map.Lights.Flicker(0.8f);
                G.Map.Lights.Dim(3f, 0.06f);
                Sfx.Play(Random.value < 0.5f ? Sfx.Laugh : Sfx.Scream, me - Flat(G.Player.Camera.transform.forward) * 14f, 1f);
                Prints(me);
                _next = Random.Range(7f, 12f);
            }
            _goal = goal;
            if (G.Round.Extra != 1) return;
            // The way out is open: the lamps give up and it knows.
            _chase -= dt;
            if (_chase > 0f) return;
            _chase = Random.Range(2f, 4.5f);
            G.Map.Lights.Flicker(Random.Range(0.5f, 1.4f));
            if (Random.value < 0.35f) Sfx.Play(Sfx.Bang, me + Random.onUnitSphere * 12f, 0.8f);
        }

        void Start()
        {
            _bed = Sfx.Looped(gameObject, Sfx.Wind, 0f, true);
            _fear = Sfx.Looped(gameObject, Sfx.Drone, 0f, true);
        }

        public void NewWorld()
        {
            Near = 1f;
            _next = Random.Range(9f, 16f);
            _step = null;
            if (_figure != null) Destroy(_figure);
            EndJump();
        }

        void Update()
        {
            if (G == null || G.Map == null || G.Player == null) return;
            float dt = Time.deltaTime;
            AudioListener.volume = Sfx.Loudness * (_scare != null && _scare.Quiet ? 0.45f : 1f);
            Vector3 me = G.Player.HeadPosition;
            bool haunted = G.Map.Lights.Haunted && G.Round.Phase == RoundPhase.Playing && !G.Player.Dead && !G.Player.AsMonster.HasValue, cave = G.Map.InCave(me);
            Bed(cave, haunted, dt);
            Measure(me, haunted || cave);
            Heart(haunted || cave, me, dt);
            if (cave) { _drip -= dt; if (_drip <= 0f) { _drip = Random.Range(1.2f, 5f); Sfx.Play(Sfx.Drip, me + Random.insideUnitSphere * 7f, 0.5f); } }
            if (haunted) { Frighten(me, dt); if (G.Playing == GameMode.Story) Notice(me, dt); }
            else _goal = null;
            Steps(me, dt);
            Figure(me, dt);
        }

        void Bed(bool cave, bool haunted, float dt)
        {
            var want = cave ? Sfx.Cave : G.Map.Indoors || G.World.Map == "hub" || G.World.Map == "school" || G.World.Map == "mall" ? Sfx.Hum : Sfx.Wind;
            bool space = G.World.Map == "moonbase";
            float loud = space ? 0f : want == Sfx.Hum ? 0.1f : cave ? 0.5f : 0.16f;
            if (_bed.clip != want)
            {
                _bed.volume = Mathf.MoveTowards(_bed.volume, 0f, dt * 0.8f);
                if (_bed.volume <= 0.01f) { _bed.clip = want; _bed.Play(); }
            }
            else _bed.volume = Mathf.MoveTowards(_bed.volume, loud, dt * 0.3f);
            _fear.volume = Mathf.MoveTowards(_fear.volume, haunted ? Mathf.Lerp(0.85f, 0.3f, Near) : cave ? 0.12f : 0f, dt * 0.35f);
        }

        void Measure(Vector3 me, bool on)
        {
            float best = 99f;
            Vector3 where = me;
            if (on)
            {
                foreach (var t in NetThing.All.Values)
                {
                    if (t == null || t.Kind != NetThing.Monster || t.Limp || t.Beast == MonsterKind.BunBun || (t.Anim & NetThing.Mood.Asleep) != 0
                        || t.Beast == MonsterKind.Mimic && (t.Anim & NetThing.Mood.Angry) == 0) continue;
                    float d = (t.transform.position - me).magnitude;
                    if (d < best) { best = d; where = t.transform.position + Vector3.up; }
                }
                foreach (var a in G.Round.Actors)
                {
                    if (a.Id == G.MyId || a.Look < 1 || a.Look >= 50 || a.Look == 1 + (int)MonsterKind.BunBun || a.Look == 1 + (int)MonsterKind.Mimic) continue;
                    var av = G.AvatarOf(a.Id);
                    if (av == null) continue;
                    float d = (av.Body.position - me).magnitude;
                    if (d < best) { best = d; where = av.Body.position; }
                }
            }
            Near = Mathf.Clamp01((best - 1.5f) / 13f);
            // You just saw it.
            _sting -= Time.deltaTime;
            _look -= Time.deltaTime;
            if (_look > 0f || _sting > 0f || best > 12f) return;
            _look = 0.25f;
            if (Vector3.Dot(G.Player.Camera.transform.forward, (where - me).normalized) < 0.75f || Physics.Linecast(me, where, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return;
            _sting = 30f;
            Frights++;
            Sfx.Play(Sfx.Sting, me, 0.9f);
        }

        void Heart(bool on, Vector3 me, float dt)
        {
            if (!on || Near > 0.9f) { _beat = 0.2f; return; }
            _beat -= dt;
            if (_beat > 0f) return;
            _beat = Mathf.Lerp(0.42f, 1.25f, Near);
            Sfx.Play(Sfx.Heart, me, Mathf.Lerp(1f, 0.35f, Near));
            G.Player.Buzz(Mathf.Lerp(0.4f, 0.08f, Near), 0.05f);
        }

        /// <summary>Every now and then something happens. Usually nothing's there.</summary>
        void Frighten(Vector3 me, float dt)
        {
            _next -= dt;
            if (_next > 0f) return;
            _next = Random.Range(11f, 26f);
            Happen(Random.Range(0, 10), me);
        }

        public void Happen(int what, Vector3 me)
        {
            Frights++;
            Vector3 back = -Flat(G.Player.Camera.transform.forward);
            switch (what)
            {
                case 0: Sfx.Play(Sfx.Creak, me + Quaternion.Euler(0, Random.Range(-60f, 60f), 0) * back * 6f, 0.9f); break;
                case 1: Sfx.Play(Sfx.Bang, me + Quaternion.Euler(0, Random.Range(-80f, 80f), 0) * back * 11f, 1f); G.Map.Lights.Flicker(0.4f); break;
                case 2: Sfx.Play(Sfx.Whisper, me + back * 0.7f + Vector3.up * 0.1f, 1f); break;
                case 3: G.Map.Lights.Flicker(1.6f); Sfx.Play(Sfx.Hum, me + Vector3.up * 2f, 1f); break;
                case 4: _step = me + back * 7f; _stepLeft = 7; _stepNext = 0f; break;
                case 5: G.Map.Lights.Flicker(0.5f); G.Map.Lights.Dim(3.5f, 0.12f); Sfx.Play(Sfx.Bang, me, 0.5f); break;
                case 6: Sfx.Play(Sfx.Laugh, me + Quaternion.Euler(0, Random.Range(-70f, 70f), 0) * back * 13f, 0.9f); break;
                case 7: if (!Prints(me)) goto default; Sfx.Play(Sfx.Whisper, me + back * 0.8f, 0.9f); G.Map.Lights.Flicker(0.5f); break;
                case 8: if (!Dart(me)) goto default; break;
                default: if (!Stand(me)) { _step = me + back * 6f; _stepLeft = 5; _stepNext = 0f; } break;
            }
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v.sqrMagnitude < 0.01f ? Vector3.forward : v.normalized; }

        /// <summary>Footsteps that come up behind you... and stop.</summary>
        void Steps(Vector3 me, float dt)
        {
            if (!_step.HasValue) return;
            _stepNext -= dt;
            if (_stepNext > 0f) return;
            if (--_stepLeft < 0) { _step = null; return; }
            _stepNext = 0.42f;
            _step = Vector3.MoveTowards(_step.Value, me, 0.9f);
            Sfx.Play(Sfx.Step, _step.Value + Vector3.down * 0.6f, 1f);
        }

        /// <summary>Somebody's standing over there. Look again and they're gone.</summary>
        bool Stand(Vector3 me)
        {
            Vector3 f = Flat(G.Player.Camera.transform.forward), at;
            for (int i = 0; i < 8; i++)
            {
                Vector3 want = me + Quaternion.Euler(0, Random.Range(-32f, 32f), 0) * f * Random.Range(9f, 17f);
                if (!GameMap.NavPoint(want, 3f, out at) || Mathf.Abs(at.y - me.y) > 3f || Physics.Linecast(me, at + Vector3.up * 1.6f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                _figure = new GameObject("Figure");
                _figure.transform.SetParent(GameMap.Loose, false);
                _figure.transform.position = at;
                Make.Shape(PrimitiveType.Capsule, _figure.transform, "Body", new Vector3(0, 0.85f, 0), new Vector3(0.42f, 0.85f, 0.28f), "Shadow");
                Make.Shape(PrimitiveType.Sphere, _figure.transform, "Head", new Vector3(0, 1.82f, 0), new Vector3(0.27f, 0.36f, 0.27f), "Shadow");
                foreach (float x in new[] { -0.27f, 0.27f }) Make.Shape(PrimitiveType.Capsule, _figure.transform, "Arm", new Vector3(x, 0.8f, 0), new Vector3(0.1f, 0.62f, 0.1f), "Shadow");
                foreach (float x in new[] { -0.055f, 0.055f }) Make.Shape(PrimitiveType.Sphere, _figure.transform, "Eye", new Vector3(x, 1.86f, -0.13f), Vector3.one * 0.035f, "FogEye");
                _figure.transform.rotation = Quaternion.LookRotation(Flat(at - me));
                Layers.SetRecursive(_figure, Layers.Actor);
                _figureLeft = 9f;
                _run = Vector3.zero;
                _seen = 0f;
                return true;
            }
            return false;
        }

        void Figure(Vector3 me, float dt)
        {
            if (_figure == null) return;
            _figureLeft -= dt;
            if (_run.sqrMagnitude > 0f)
            {
                _figure.transform.position += _run * dt;
                if (_figureLeft <= 0f) { Destroy(_figure); _figure = null; }
                return;
            }
            Vector3 d = _figure.transform.position + Vector3.up * 1.4f - me;
            if (Vector3.Dot(G.Player.Camera.transform.forward, d.normalized) > 0.9f) _seen += dt;
            if (_seen < 1.1f && _figureLeft > 0f && d.magnitude > 5f) return;
            if (_seen > 0f) { G.Map.Lights.Flicker(0.7f); Sfx.Play(Sfx.Sting, me, 0.8f); }
            Destroy(_figure);
            _figure = null;
        }

        // ---------------------------------------------------------------- jump scare

        /// <summary>It got you.</summary>
        public void Jump(MonsterKind kind)
        {
            EndJump();
            Frights++;
            _scare = Jumpscare.Play(G.Player.Camera.transform, kind);
        }

        void EndJump() { if (_scare != null) Destroy(_scare.gameObject); _scare = null; }
    }
}
