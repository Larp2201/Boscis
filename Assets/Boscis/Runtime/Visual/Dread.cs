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
        MonsterVisual _face;
        float _faceLeft;

        static Game G => Game.Instance;

        string _goal;
        float _chase;
        static readonly string[] Words = { "RUN", "IT SEES YOU", "BEHIND YOU", "NO WAY OUT", "DON'T LOOK BACK", "IT'S HERE", "HELP ME", "YOU'RE NEXT" };

        /// <summary>Written on a wall near you, in something red. It wasn't there before.</summary>
        bool Write(Vector3 me)
        {
            if (!Save.Gore) return false;
            RaycastHit hit;
            Vector3 f = Flat(G.Player.Camera.transform.forward);
            string words = Words[Random.Range(0, Words.Length)];
            float half = words.Length * 0.115f + 0.1f;
            for (int i = 0; i < 24; i++)
            {
                Vector3 way = Quaternion.Euler(Random.Range(-6f, 4f), Random.Range(-75f, 75f), 0) * f;
                if (!Physics.Raycast(me, way, out hit, 9f, Layers.WorldMask, QueryTriggerInteraction.Ignore) || hit.distance < 1.4f || Mathf.Abs(hit.normal.y) > 0.1f) continue;
                // Flat and wide enough for the words?
                Vector3 side = Vector3.Cross(Vector3.up, hit.normal).normalized;
                RaycastHit a, b;
                if (!Physics.Raycast(hit.point + side * half + hit.normal * 0.3f, -hit.normal, out a, 0.36f, Layers.WorldMask) || !Physics.Raycast(hit.point - side * half + hit.normal * 0.3f, -hit.normal, out b, 0.36f, Layers.WorldMask)
                    || Mathf.Abs(a.distance - b.distance) > 0.02f || Physics.CheckBox(hit.point + hit.normal * 0.3f, new Vector3(half, 0.2f, 0.2f), Quaternion.LookRotation(-hit.normal), Layers.WorldMask)) continue;
                var red = new Color(0.42f, 0.02f, 0.03f);
                var t = Make.Text(GameMap.Loose, words, Vector3.zero, 0.34f, red);
                t.fontStyle = FontStyle.Bold;
                t.transform.position = hit.point + hit.normal * 0.02f;
                t.transform.rotation = Quaternion.LookRotation(-hit.normal) * Quaternion.Euler(0, 0, Random.Range(-7f, 7f));
                for (int k = 0; k < 7; k++)
                {
                    // It's still running down.
                    float len = Random.Range(0.12f, 0.5f);
                    var run = Make.Box(t.transform, "Run", new Vector3(Random.Range(-half, half) * 0.85f, -0.1f - len * 0.5f, 0.005f), new Vector3(Random.Range(0.012f, 0.026f), len, 0.004f), "Blood", 0f, false, 0f);
                    run.transform.rotation = Quaternion.LookRotation(-hit.normal);
                }
                Destroy(t.gameObject, 45f);
                return true;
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
                Write(me);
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
            AudioListener.volume = Sfx.Loudness;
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
            Face(dt);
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
                    if (t == null || t.Kind != NetThing.Monster || t.Variant == (ushort)MonsterKind.BunBun || (t.Anim & NetThing.Mood.Asleep) != 0
                        || t.Variant == (ushort)MonsterKind.Mimic && (t.Anim & NetThing.Mood.Angry) == 0) continue;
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
                case 7: if (!Write(me)) goto default; Sfx.Play(Sfx.Whisper, me + back * 0.8f, 0.9f); G.Map.Lights.Flicker(0.5f); break;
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

        /// <summary>It got you. Right in your face.</summary>
        public void Jump(MonsterKind kind)
        {
            EndJump();
            Frights++;
            var cam = G.Player.Camera.transform;
            Sfx.Play(Sfx.Jump, cam.position, 1f);
            G.Player.Buzz(1f, 0.7f);
            _face = MonsterVisual.Create(cam, kind, 3);
            _face.Worn = true;
            Layers.SetRecursive(_face.gameObject, Layers.HudOnly);
            _faceLeft = 1.05f;
            Face(0f);
        }

        void EndJump() { if (_face != null) Destroy(_face.gameObject); _face = null; Torches.Fright = 0f; }

        void Face(float dt)
        {
            if (_face == null) return;
            _faceLeft -= dt;
            if (_faceLeft <= 0f) { EndJump(); return; }
            float k = Mathf.Clamp01((1.05f - _faceLeft) / 0.2f), eye;
            Torches.Fright = 1f;
            switch (_face.Kind)
            {
                case MonsterKind.Brute: eye = 1.95f; break;
                case MonsterKind.Hollow: eye = 2.65f; break;
                case MonsterKind.OreGolem: eye = 1.9f; break;
                case MonsterKind.Crawler: eye = 0.7f; break;
                case MonsterKind.Mimic: eye = 0.85f; break;
                case MonsterKind.Swarm: eye = 1f; break;
                case MonsterKind.BunBun: eye = 0.3f; break;
                default: eye = 1.75f; break;
            }
            float far = Mathf.Lerp(2.6f, _face.Kind == MonsterKind.BunBun ? 0.55f : 1.0f, k * k);
            var t = _face.transform;
            _face.Animate(6f, true);
            t.localPosition = new Vector3(Random.Range(-0.05f, 0.05f), -eye + Random.Range(-0.05f, 0.05f), far);
            t.localRotation = Quaternion.Euler(Random.Range(-3f, 3f), 180f + Random.Range(-4f, 4f), Random.Range(-7f, 7f));
        }
    }
}
