using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>How a monkey feels, as far as you can see on its face.</summary>
    public enum Feeling : byte { Calm, Happy, Sad, Scared, Angry, Pain, Asleep, Dead, Bored, Shocked }

    /// <summary>
    /// A monkey's face. The eyes, lids, brows, jaw and mouth come out of the model as loose parts; here they're melted into one piece (one
    /// thing to draw) with a joint for each. It blinks, looks at whoever is interesting, talks, and shows how it feels.
    /// </summary>
    public sealed class Face : MonoBehaviour
    {
        const string Live = "Eye_Live";
        static readonly string[] Parts = { "Face_Jaw", "Mouth_", "Tooth_", "EyeWhite_", "Iris_", "Eye_", "Face_Lid", "Brow_" };

        enum Joint { Still, Jaw, Mouth, Iris, Pupil, Lid, Brow }
        sealed class Bone { public Joint Joint; public float Side; public Vector3 At; public int From, To; }
        sealed class Shape { public Mesh Rest; public Vector3[] V, N; public readonly List<Bone> Bones = new List<Bone>(); }
        static Shape _shape;

        /// <summary>One look: lids (0 open, 1 shut), brows (up in mm, tilt: + angry, - sad), jaw (degrees), size of the pupils.</summary>
        struct Pose
        {
            public float Lid, Up, Tilt, Jaw, Pupil;
            public Pose(float lid, float up, float tilt, float jaw, float pupil) { Lid = lid; Up = up; Tilt = tilt; Jaw = jaw; Pupil = pupil; }
            public static Pose Lerp(Pose a, Pose b, float k) => new Pose(Mathf.Lerp(a.Lid, b.Lid, k), Mathf.Lerp(a.Up, b.Up, k), Mathf.Lerp(a.Tilt, b.Tilt, k), Mathf.Lerp(a.Jaw, b.Jaw, k), Mathf.Lerp(a.Pupil, b.Pupil, k));
        }

        static Pose Of(Feeling f)
        {
            switch (f)
            {
                case Feeling.Happy: return new Pose(0.32f, 5f, -4f, 13f, 1.15f);
                case Feeling.Sad: return new Pose(0.44f, 4f, -24f, 3f, 1.15f);
                case Feeling.Scared: return new Pose(-0.12f, 9f, -16f, 20f, 0.6f);
                case Feeling.Angry: return new Pose(0.34f, -4f, 24f, 9f, 0.8f);
                case Feeling.Pain: return new Pose(0.82f, -3f, -14f, 26f, 0.8f);
                case Feeling.Asleep: return new Pose(1f, 0f, -4f, 4f, 1f);
                case Feeling.Dead: return new Pose(0.55f, 0f, -4f, 15f, 1.6f);
                case Feeling.Bored: return new Pose(0.55f, 1f, 2f, 0f, 1f);
                case Feeling.Shocked: return new Pose(-0.15f, 11f, -4f, 27f, 0.75f);
                default: return new Pose(0.22f, 0f, 0f, 0f, 1f);
            }
        }

        static readonly List<Face> All = new List<Face>();

        MonkeyAvatar _who;
        MeshFilter _filter;
        Renderer _renderer;
        Mesh _mine;
        Vector3[] _v, _n;
        Pose _now;
        Feeling _feeling, _shown = (Feeling)255;
        float _pain, _talk, _blink = 2f, _lookAgain, _phase;
        Vector2 _gaze, _want;
        Transform _at;
        bool _on = true, _rest = true;

        // ---------------------------------------------------------------- putting it together

        /// <summary>Melts the loose parts of this model into one piece. Without somebody to look at things it keeps the face it has in the model.</summary>
        public static Face Build(GameObject model, MonkeyAvatar who, Feeling still = Feeling.Calm)
        {
            var loose = new List<MeshFilter>();
            foreach (var f in model.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && Mine(f.name)) loose.Add(f);
            if (loose.Count == 0) return null;
            if (_shape == null || _shape.Rest == null) _shape = Melt(model.transform, loose);
            foreach (var f in loose) DestroyImmediate(f.gameObject);
            var go = new GameObject(Live) { layer = model.layer };
            go.transform.SetParent(model.transform, false);
            var face = go.AddComponent<Face>();
            face._filter = go.AddComponent<MeshFilter>();
            face._filter.sharedMesh = _shape.Rest;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Palette.Mat("Features");
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            face._renderer = r;
            face._who = who;
            face._now = Of(still);
            face._feeling = still;
            face._phase = Random.value * 10f;
            if (who == null) { face.enabled = false; if (still != Feeling.Calm) face.Bend(); }
            return face;
        }

        static bool Mine(string n) { foreach (var p in Parts) if (n.StartsWith(p)) return true; return false; }
        public static bool Is(string n) => n == Live;

        static Shape Melt(Transform root, List<MeshFilter> loose)
        {
            var s = new Shape();
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var c = new List<Color32>();
            var tri = new List<int>();
            foreach (var f in loose)
            {
                var mesh = f.sharedMesh;
                Palette.Entry e;
                Color paint = Palette.Entries.TryGetValue(f.name.Split('_')[0], out e) ? e.Color.linear : Color.white;
                var to = root.worldToLocalMatrix * f.transform.localToWorldMatrix;
                bool flip = to.determinant < 0f;
                var mv = mesh.vertices;
                var mn = mesh.normals;
                var mc = mesh.colors32;
                Vector3 at = root.InverseTransformPoint(f.transform.position);
                string name = f.name;
                var bone = new Bone
                {
                    At = at, Side = at.x < 0f ? -1f : 1f, From = v.Count, To = v.Count + mv.Length,
                    Joint = name.StartsWith("Face_Jaw") ? Joint.Jaw : name.StartsWith("Mouth") ? Joint.Mouth : name.StartsWith("Iris") || name.StartsWith("EyeWhite_Glint") ? Joint.Iris
                        : name.StartsWith("Eye_") ? Joint.Pupil : name.StartsWith("Face_Lid") ? Joint.Lid : name.StartsWith("Brow") ? Joint.Brow : Joint.Still,
                };
                s.Bones.Add(bone);
                for (int i = 0; i < mv.Length; i++)
                {
                    v.Add(to.MultiplyPoint3x4(mv[i]));
                    n.Add(i < mn.Length ? to.MultiplyVector(mn[i]).normalized : Vector3.forward);
                    Color own = i < mc.Length ? ((Color)mc[i]).linear : Color.white;
                    c.Add(new Color(own.r * paint.r, own.g * paint.g, own.b * paint.b, 1f).gamma);
                }
                var t = mesh.triangles;
                for (int i = 0; i < t.Length; i += 3) { tri.Add(bone.From + t[i]); tri.Add(bone.From + t[flip ? i + 2 : i + 1]); tri.Add(bone.From + t[flip ? i + 1 : i + 2]); }
            }
            s.V = v.ToArray();
            s.N = n.ToArray();
            s.Rest = new Mesh { name = "Face" };
            s.Rest.SetVertices(v);
            s.Rest.SetNormals(n);
            s.Rest.SetColors(c);
            s.Rest.SetTriangles(tri, 0);
            s.Rest.RecalculateBounds();
            return s;
        }

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }
        void OnDestroy() { if (_mine != null) Destroy(_mine); }

        // ---------------------------------------------------------------- what others tell it

        public void Show(bool on) { _on = on; _renderer.enabled = on; }

        int _half;
        static Mesh _dead;
        /// <summary>Only the left (-1) or right (1) half of it is left, and that's not looking at anything any more.</summary>
        public void Half(int side)
        {
            if (side == _half) return;
            _half = side;
            if (side == 0) { _filter.sharedMesh = _mine != null ? _mine : _shape.Rest; _shown = (Feeling)255; return; }
            if (_dead == null)
            {
                var was = _filter.sharedMesh;
                var pose = _now;
                _now = Of(Feeling.Dead);
                _gaze = new Vector2(0f, 14f);
                Bend();
                _dead = Instantiate(_mine);
                _dead.name = "FaceDead";
                _now = pose;
                _filter.sharedMesh = was;
            }
            _filter.sharedMesh = Slicer.Cut(_dead, "face" + side, Matrix4x4.identity, Vector3.zero, Vector3.right * side);
        }
        public void Feel(Feeling f) => _feeling = f;
        /// <summary>That hurt.</summary>
        public void Wince(float seconds = 0.5f) => _pain = Mathf.Max(_pain, seconds);
        /// <summary>The mouth moves for this long.</summary>
        public void Talk(float seconds) => _talk = Mathf.Max(_talk, seconds);
        /// <summary>Whoever it's looking at right now.</summary>
        public Transform Watching => _at;

        // ---------------------------------------------------------------- every frame

        void LateUpdate()
        {
            if (!_on || _half != 0 || _who == null || Game.Instance == null || Game.Instance.Player == null) return;
            float dt = Time.deltaTime;
            _pain -= dt;
            _talk -= dt;
            Vector3 cam = Game.Instance.Player.HeadPosition;
            var self = transform;
            float far = (cam - self.position).sqrMagnitude;
            var f = _pain > 0f && _feeling != Feeling.Dead ? Feeling.Pain : _feeling;
            // Too far away to see it move, or not on the screen: only the big changes.
            if (far > 100f || !_renderer.isVisible)
            {
                if (f == _shown || far > 900f) return;
                _shown = f;
                _now = Of(f);
                _gaze = Vector2.zero;
                Bend();
                return;
            }
            _shown = f;
            bool awake = f != Feeling.Dead && f != Feeling.Asleep;
            _phase += dt;
            var want = Of(f);
            if (f == Feeling.Scared || f == Feeling.Pain) { want.Jaw += Mathf.Sin(_phase * 23f) * 2.5f; want.Up += Mathf.Sin(_phase * 31f); }
            _now = Pose.Lerp(_now, want, 1f - Mathf.Exp(-13f * dt));
            var show = _now;
            if (_talk > 0f && awake) show.Jaw = Mathf.Max(show.Jaw * 0.5f, 3f + 22f * Mathf.Abs(Mathf.Sin(_phase * 11f) * Mathf.Sin(_phase * 4.7f + 1f)));
            if (awake)
            {
                _blink -= dt;
                if (_blink < 0f) show.Lid = Mathf.Lerp(show.Lid, 1.02f, Mathf.Sin(Mathf.Clamp01(-_blink / 0.15f) * Mathf.PI));
                if (_blink < -0.15f) _blink = Random.value < 0.15f ? 0.12f : Random.Range(1.6f, 5.5f);
                Look(dt, far, cam);
            }
            else _want = f == Feeling.Dead ? new Vector2(0f, 14f) : Vector2.zero;
            _gaze = Vector2.Lerp(_gaze, _want, 1f - Mathf.Exp(-(awake ? 26f : 4f) * dt)); // eyes jump, they don't drift
            var was = _now;
            _now = show;
            Bend();
            _now = was;
        }

        /// <summary>Eyes go to a face nearby (yours most of all), away for a moment, and back.</summary>
        void Look(float dt, float far, Vector3 cam)
        {
            _lookAgain -= dt;
            if (_lookAgain <= 0f)
            {
                _lookAgain = Random.Range(0.9f, 3.2f);
                _at = null;
                if (Random.value < 0.8f)
                {
                    float best = 0f;
                    var me = Game.Instance.Player.Camera.transform;
                    Weigh(me, far < 0.01f ? 0f : 2.2f, ref best);
                    foreach (var o in All) if (o != this && o._on) Weigh(o.transform, 1f, ref best);
                }
                if (_at == null) _want = new Vector2(Random.Range(-24f, 24f), Random.Range(-9f, 11f));
            }
            if (_at == null) return;
            Vector3 d = transform.InverseTransformPoint(_at.position);
            float yaw = Mathf.Atan2(d.x, Mathf.Max(0.05f, d.z)) * Mathf.Rad2Deg, pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            if (d.z < 0f || Mathf.Abs(yaw) > 62f) { _at = null; _want = Vector2.zero; return; }
            // They never stare quite still.
            _want = new Vector2(Mathf.Clamp(yaw, -34f, 34f) + Mathf.Sin(_phase * 1.9f) * 1.2f, Mathf.Clamp(pitch, -22f, 22f));
        }

        void Weigh(Transform t, float worth, ref float best)
        {
            if (t == null || worth <= 0f) return;
            Vector3 d = transform.InverseTransformPoint(t.position);
            float len = d.magnitude;
            if (len < 0.15f || len > 9f || d.z < len * 0.45f) return;
            float s = worth * Random.Range(0.6f, 1.2f) / (1f + len * 0.4f);
            if (s > best) { best = s; _at = t; }
        }

        /// <summary>Puts every part where the pose says.</summary>
        void Bend()
        {
            if (_mine == null)
            {
                _mine = Instantiate(_shape.Rest);
                _mine.MarkDynamic();
                _v = (Vector3[])_shape.V.Clone();
                _n = (Vector3[])_shape.N.Clone();
                _filter.sharedMesh = _mine;
            }
            Quaternion eyes = Quaternion.Euler(_gaze.y, _gaze.x, 0f);
            foreach (var b in _shape.Bones)
            {
                Quaternion q;
                Vector3 move = Vector3.zero, size = Vector3.one;
                switch (b.Joint)
                {
                    case Joint.Jaw: q = Quaternion.Euler(Mathf.Max(0f, _now.Jaw), 0f, 0f); break;
                    case Joint.Mouth: q = Quaternion.identity; size.y = 1f + Mathf.Max(0f, _now.Jaw) * 0.09f; break;
                    case Joint.Iris: q = eyes; break;
                    case Joint.Pupil: q = eyes; size.x = size.y = _now.Pupil; break;
                    case Joint.Lid: q = Quaternion.Euler(-10f + 100f * _now.Lid, 0f, 0f); break;
                    case Joint.Brow: q = Quaternion.Euler(0f, 0f, _now.Tilt * b.Side); move.y = _now.Up * 0.001f; break;
                    default: continue;
                }
                for (int i = b.From; i < b.To; i++)
                {
                    _v[i] = b.At + move + q * Vector3.Scale(_shape.V[i] - b.At, size);
                    _n[i] = q * _shape.N[i];
                }
            }
            _mine.vertices = _v;
            _mine.normals = _n;
        }
    }
}
