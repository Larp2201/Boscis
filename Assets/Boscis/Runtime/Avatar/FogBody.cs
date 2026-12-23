using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// Umbra: a cloud of black fog with hands reaching out of it, and a trail of darkness that stays for the rest of the round.
    /// Everybody's machine grows its own trail from where the fog has been.
    /// </summary>
    public class FogBody : MonoBehaviour
    {
        static readonly List<FogBody> All = new List<FogBody>();
        const int Puffs = 16, Hands = 9;
        readonly Transform[] _puffs = new Transform[Puffs];
        readonly Transform[] _hands = new Transform[Hands], _bones = new Transform[Hands], _palms = new Transform[Hands];
        readonly HandRig[] _fingers = new HandRig[Hands];
        Transform _eyes;
        DarkTrail _trail;
        float _t, _blink = 3f;
        bool _angry;

        public static FogBody Create(Transform parent, int seed)
        {
            var go = new GameObject("Fog");
            go.transform.SetParent(parent, false);
            var f = go.AddComponent<FogBody>();
            f._t = seed * 0.37f;
            f.Build();
            return f;
        }

        void Build()
        {
            for (int i = 0; i < Puffs; i++) _puffs[i] = Puff(transform, "Fog").transform;
            for (int i = 0; i < Hands; i++)
            {
                var arm = new GameObject("Reach").transform;
                arm.SetParent(transform, false);
                _bones[i] = new GameObject("Bone").transform;
                _bones[i].SetParent(arm, false);
                var seg = Make.Model("ArmSeg", _bones[i], Black);
                if (seg != null) seg.transform.localRotation = Quaternion.Euler(90f, 0, 0) * seg.transform.localRotation;
                var hand = new GameObject("Hand").transform;
                hand.SetParent(arm, false);
                hand.localRotation = Quaternion.Euler(0, 0, i * 77f);
                hand.localScale = Vector3.one * 1.25f;
                _fingers[i] = HandRig.Build(Make.Model("Hand", hand, Black));
                _hands[i] = arm;
                _palms[i] = hand;
            }
            _eyes = new GameObject("Eyes").transform;
            _eyes.SetParent(transform, false);
            foreach (float x in new[] { -0.13f, 0.13f }) Make.Shape(PrimitiveType.Sphere, _eyes, "Eye", new Vector3(x, 0, 0), new Vector3(0.075f, 0.11f, 0.05f), "FogEye");
        }

        static Dictionary<string, Material> _black;
        public static Dictionary<string, Material> Black
        {
            get
            {
                if (_black != null) return _black;
                var m = Palette.ModelMat("Shadow");
                return _black = new Dictionary<string, Material> { { "Fur", m }, { "Limb", m }, { "Eye", Palette.ModelMat("Claw") } };
            }
        }

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() => All.Remove(this);

        public void Animate(float speed, bool chasing)
        {
            _angry = chasing;
            float dt = Time.deltaTime;
            _t += dt * (0.6f + speed * 0.12f);
            var g = Game.Instance;
            if (g == null || g.Player == null) return;
            Vector3 eye = g.Player.HeadPosition;
            for (int i = 0; i < Puffs; i++)
            {
                float a = _t * (0.5f + (i % 5) * 0.13f) + i * 2.4f, h = (i + 0.5f) / Puffs;
                float r = Mathf.Lerp(0.55f, 0.2f, h) * (1f + 0.25f * Mathf.Sin(_t * 1.7f + i));
                var p = _puffs[i];
                p.localPosition = new Vector3(Mathf.Cos(a) * r, 0.2f + h * 1.75f + Mathf.Sin(_t * 1.3f + i * 1.9f) * 0.08f, Mathf.Sin(a) * r);
                p.localScale = Vector3.one * Mathf.Lerp(1.5f, 0.95f, h) * (1f + 0.12f * Mathf.Sin(_t * 2.3f + i * 0.7f));
                Vector3 d = p.position - eye;
                if (d.sqrMagnitude > 1e-3f) p.rotation = Quaternion.LookRotation(d);
            }
            for (int i = 0; i < Hands; i++)
            {
                // Hands grope around on their own; when it's hunting they all reach forward.
                float a = i * 360f / Hands + Mathf.Sin(_t * 0.7f + i * 1.3f) * 35f;
                float up = -14f + Mathf.Sin(_t * 1.1f + i * 2.1f) * 28f;
                var rot = Quaternion.Euler(up, a, 0);
                if (_angry) rot = Quaternion.Slerp(rot, Quaternion.Euler(-8f + (i % 3) * 9f, Mathf.Lerp(-42f, 42f, i / (float)(Hands - 1)), 0), 0.8f);
                var h = _hands[i];
                h.localPosition = new Vector3(0, 0.55f + (i % 4) * 0.33f, 0);
                h.localRotation = Quaternion.Slerp(h.localRotation, rot, 1f - Mathf.Exp(-5f * dt));
                float reach = 0.62f + 0.26f * Mathf.Sin(_t * 1.9f + i * 1.7f) + (_angry ? 0.3f : 0f);
                _bones[i].localScale = new Vector3(0.1f, 0.1f, reach);
                _palms[i].localPosition = new Vector3(0, 0, reach + 0.1f);
                if (_fingers[i] != null) { float c = 0.35f + 0.35f * Mathf.Sin(_t * 3f + i); _fingers[i].Set(new Curl(c, c, c * 0.7f)); }
            }
            _blink -= dt;
            if (_blink < -0.12f) _blink = Random.Range(1.5f, 5f);
            _eyes.localPosition = new Vector3(Mathf.Sin(_t * 0.8f) * 0.05f, 1.72f + Mathf.Sin(_t * 1.6f) * 0.05f, 0.52f);
            _eyes.localScale = new Vector3(1f, _blink < 0f ? 0.08f : _angry ? 1.5f : 1f, 1f);

            if (GameMap.Loose == null || !gameObject.activeInHierarchy) return;
            if (Tame) return;
            if (_trail == null) _trail = DarkTrail.Create(GameMap.Loose);
            _trail.Follow(transform.position);
        }

        /// <summary>Nothing holds the fog together any more: it spreads out and is gone.</summary>
        public void Fade()
        {
            _fade += Time.deltaTime / 1.8f;
            float k = Mathf.Clamp01(1f - _fade);
            for (int i = 0; i < Hands; i++) { _hands[i].localScale = Vector3.one * Mathf.Clamp01(k * 1.6f - 0.6f); _hands[i].localRotation *= Quaternion.Euler(0, 260f * Time.deltaTime, 0); }
            for (int i = 0; i < Puffs; i++)
            {
                var p = _puffs[i];
                p.localPosition += (new Vector3(p.localPosition.x, 0, p.localPosition.z).normalized * 1.6f + Vector3.up * 0.5f) * Time.deltaTime;
                p.localScale = Vector3.one * 1.4f * k;
            }
            _eyes.localScale = new Vector3(1f, k * k, 1f) * k;
            if (_trail != null) { Destroy(_trail.gameObject); _trail = null; }
        }
        float _fade;

        // ---------------------------------------------------------------- light

        /// <summary>You are the fog: it doesn't bother you.</summary>
        bool Mine => Tame || gameObject.layer == Layers.MirrorOnly;
        /// <summary>Only a picture of it, or safely behind glass: the light stays on.</summary>
        public bool Tame;

        /// <summary>1 = torches work, down to almost nothing right next to it or inside its trail.</summary>
        public static float LightLeft(Vector3 at)
        {
            float k = 1f;
            foreach (var f in All)
            {
                if (f.Mine) continue;
                k = Mathf.Min(k, Mathf.Lerp(0.12f, 1f, (Vector3.Distance(at, f.transform.position + Vector3.up) - 3f) / 9f));
                if (f._trail != null && f._trail.Touches(at)) k = Mathf.Min(k, 0.3f);
            }
            return k;
        }

        /// <summary>The nearest ball of darkness, for the shader.</summary>
        public static Vector4 Gloom(Vector3 eye)
        {
            FogBody best = null;
            float d = 900f;
            foreach (var f in All) { if (f.Mine) continue; float x = (f.transform.position - eye).sqrMagnitude; if (x < d) { d = x; best = f; } }
            if (best == null) return Vector4.zero;
            Vector3 p = best.transform.position + Vector3.up;
            return new Vector4(p.x, p.y, p.z, 5.5f);
        }

        // ---------------------------------------------------------------- one puff

        static Mesh _soft;
        /// <summary>A round patch that's black in the middle and nothing at the edge, facing -Z.</summary>
        public static Mesh Soft
        {
            get
            {
                if (_soft != null) return _soft;
                const int n = 18, rings = 4;
                var v = new List<Vector3> { Vector3.zero };
                var c = new List<Color> { new Color(1, 1, 1, 0.95f) };
                var t = new List<int>();
                for (int r = 1; r <= rings; r++)
                    for (int i = 0; i < n; i++)
                    {
                        float a = i * Mathf.PI * 2f / n, k = r / (float)rings;
                        v.Add(new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * 0.5f * k);
                        float f = 1f - k;
                        c.Add(new Color(1, 1, 1, 0.95f * f * f * (3f - 2f * f)));
                        int me = 1 + (r - 1) * n + i, next = 1 + (r - 1) * n + (i + 1) % n;
                        if (r == 1) { t.Add(0); t.Add(next); t.Add(me); }
                        else { t.Add(me - n); t.Add(next - n); t.Add(me); t.Add(next - n); t.Add(next); t.Add(me); }
                    }
                _soft = new Mesh { name = "SoftPuff" };
                _soft.SetVertices(v);
                _soft.SetColors(c);
                _soft.SetTriangles(t, 0);
                var nn = new Vector3[v.Count];
                for (int i = 0; i < nn.Length; i++) nn[i] = Vector3.back;
                _soft.normals = nn;
                _soft.uv = new Vector2[v.Count];
                _soft.RecalculateBounds();
                return _soft;
            }
        }

        public static GameObject Puff(Transform parent, string mat)
        {
            var go = new GameObject("Puff");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = Soft;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Palette.Mat(mat);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }
    }

    /// <summary>Darkness that stays where the fog has been: layers of soft black lying on the floor, all in one mesh.</summary>
    public class DarkTrail : MonoBehaviour
    {
        const int Most = 260, Layer = 3, Around = 10;
        const float Step = 0.7f;
        readonly List<Vector3> _spots = new List<Vector3>();
        int _next;
        Mesh _mesh;
        Vector3 _last = Vector3.one * 9999f;
        readonly List<Vector3> _v = new List<Vector3>();
        readonly List<Color> _c = new List<Color>();
        readonly List<Vector3> _n = new List<Vector3>();
        readonly List<int> _t = new List<int>();

        public static DarkTrail Create(Transform parent)
        {
            var go = new GameObject("DarkTrail") { layer = Layers.Actor };
            go.transform.SetParent(parent, false);
            var d = go.AddComponent<DarkTrail>();
            d._mesh = new Mesh { name = "DarkTrail" };
            d._mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = d._mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Palette.Mat("Fog");
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return d;
        }

        public void Follow(Vector3 at)
        {
            if ((at - _last).sqrMagnitude < Step * Step) return;
            _last = at;
            foreach (var s in _spots) if ((s - at).sqrMagnitude < Step * Step * 0.8f) return;
            RaycastHit hit;
            if (Physics.Raycast(at + Vector3.up * 0.4f, Vector3.down, out hit, 3f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) at = hit.point;
            if (_spots.Count < Most) _spots.Add(at);
            else { _spots[_next] = at; _next = (_next + 1) % Most; }
            Patch(_spots.Count < Most ? _spots.Count - 1 : (_next + Most - 1) % Most, at);
        }

        void Patch(int index, Vector3 at)
        {
            const int per = Layer * (Around + 1);
            var rng = new System.Random(index * 7 + 3);
            bool more = index * per >= _v.Count;
            for (int l = 0; l < Layer; l++)
            {
                float r = 1.35f - l * 0.2f, y = 0.03f + l * 0.22f, a0 = (float)rng.NextDouble() * 6f;
                Vector3 mid = at + new Vector3((float)rng.NextDouble() - 0.5f, 0, (float)rng.NextDouble() - 0.5f) * 0.5f + Vector3.up * y;
                Set(more, index * per + l * (Around + 1), mid, l == 0 ? 0.88f : 0.5f);
                for (int i = 0; i < Around; i++)
                {
                    float a = a0 + i * Mathf.PI * 2f / Around;
                    Set(more, index * per + l * (Around + 1) + 1 + i, mid + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r * (0.85f + (float)rng.NextDouble() * 0.3f), 0f);
                    if (!more) continue;
                    int s = index * per + l * (Around + 1);
                    _t.Add(s); _t.Add(s + 1 + (i + 1) % Around); _t.Add(s + 1 + i);
                }
            }
            _mesh.SetVertices(_v);
            _mesh.SetColors(_c);
            _mesh.SetNormals(_n);
            _mesh.SetTriangles(_t, 0);
            _mesh.RecalculateBounds();
        }

        void Set(bool add, int i, Vector3 p, float alpha)
        {
            var c = new Color(1, 1, 1, alpha);
            p = transform.InverseTransformPoint(p);
            if (add) { _v.Add(p); _c.Add(c); _n.Add(Vector3.up); }
            else { _v[i] = p; _c[i] = c; }
        }

        public bool Touches(Vector3 at)
        {
            foreach (var s in _spots) if (Mathf.Abs(s.y - at.y) < 2.2f && (s.x - at.x) * (s.x - at.x) + (s.z - at.z) * (s.z - at.z) < 1.4f) return true;
            return false;
        }

        void OnDestroy() { if (_mesh != null) Destroy(_mesh); }
    }
}
