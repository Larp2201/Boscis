using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// Everything that's made of light: the menus' panels and buttons, the beam that projects them, the models that turn beside them.
    /// One shader (Resources/Shaders/Hologram), flat meshes that carry their own size and colour.
    /// </summary>
    public static class Holo
    {
        const float Panel = 0f, Button = 1f, Beam = 2f, Model = 3f, Picture = 4f;
        static Shader _shader;
        static readonly int Power = Shader.PropertyToID("_Power"), Glitch = Shader.PropertyToID("_Glitch");

        static Material New(string name, float kind, int queue, bool depth, bool twoSided)
        {
            if (_shader == null) _shader = Resources.Load<Shader>("Shaders/Hologram");
            var m = new Material(_shader) { name = name, renderQueue = queue };
            m.SetFloat("_Kind", kind);
            m.SetFloat("_ZWrite", depth ? 1f : 0f);
            m.SetFloat("_Cull", twoSided ? 0f : 2f);
            return m;
        }

        // The writing (WorldText) is at 3000: panel, buttons and models come before it.
        public static Material PanelMat() => New("HoloPanel", Panel, 2985, true, true);
        public static Material ButtonMat() => New("HoloButton", Button, 2988, true, true);
        public static Material BeamMat() => New("HoloBeam", Beam, 3010, false, true);
        public static Material PictureMat(Texture pic) { var m = New("HoloPicture", Picture, 2990, true, true); m.SetTexture("_MainTex", pic); return m; }
        /// <summary>A picture with its own shape (the map's icons).</summary>
        public static Material IconMat(Texture pic) { var m = New("HoloIcon", 6f, 2994, false, true); m.SetTexture("_MainTex", pic); m.SetFloat("_Power", 1f); return m; }
        /// <summary>A big dim picture behind everything else on a board.</summary>
        public static Material BackdropMat() => New("HoloBackdrop", 5f, 2986, false, true);
        public static void Set(Material m, float power, float glitch) { m.SetFloat(Power, power); m.SetFloat(Glitch, glitch); }
        public static bool Is(Material m) => m != null && _shader != null && m.shader == _shader;

        /// <summary>What a style from the layout code looks like as light: black and white, and how bright (alpha).</summary>
        public static Color Tint(string style)
        {
            switch (style)
            {
                case "Button": return new Color(0.8f, 0.8f, 0.8f, 0.32f);
                case "ButtonOn": return new Color(1f, 1f, 1f, 0.95f);
                case "ButtonOff": return new Color(0.6f, 0.6f, 0.6f, 0.1f);
                case "ButtonRed": return new Color(0.6f, 0.6f, 0.6f, 0.4f);
                case "Yellow": return new Color(0.95f, 0.95f, 0.95f, 0.6f);
            }
            var c = Palette.Entries.TryGetValue(style, out var e) ? e.Color : Color.white;
            c.a = 0.8f;
            return c;
        }

        public static readonly Color Light = new Color(0.78f, 0.78f, 0.78f, 1f);

        /// <summary>A flat plate with cut corners, looking at +Z. <paramref name="halo"/>: room around it for its glow.</summary>
        public static Mesh Plate(Vector2 size, float cut, float halo, Color tint)
        {
            float x = size.x * 0.5f, y = size.y * 0.5f, a = x + halo, b = y + halo;
            var mesh = new Mesh { name = "HoloPlate" };
            mesh.vertices = new[] { new Vector3(-a, -b), new Vector3(a, -b), new Vector3(a, b), new Vector3(-a, b) };
            mesh.normals = new[] { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward };
            mesh.uv = new[] { new Vector2(-a, -b), new Vector2(a, -b), new Vector2(a, b), new Vector2(-a, b) };
            var s = new Vector3(x, y, cut);
            mesh.SetUVs(1, new List<Vector3> { s, s, s, s });
            mesh.colors = new[] { tint, tint, tint, tint };
            mesh.triangles = new[] { 2, 3, 0, 0, 1, 2 };
            mesh.RecalculateBounds();
            return mesh;
        }

        public static MeshRenderer Show(Transform on, string name, Vector3 at, Mesh mesh, Material mat)
        {
            var go = new GameObject(name) { layer = Layers.Actor };
            go.transform.SetParent(on, false);
            go.transform.localPosition = at;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        static readonly Dictionary<string, Material> _models = new Dictionary<string, Material>();

        /// <summary>Turns a model into light, in its own colours.</summary>
        public static void Ghost(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.GetComponent<TextMesh>() != null) continue;
                var m = r.sharedMaterials;
                for (int i = 0; i < m.Length; i++)
                {
                    if (m[i] == null || Is(m[i]) || m[i].name.StartsWith("Fog")) continue; // the black fog stays black
                    var c = m[i].HasProperty("_BaseColor") ? m[i].GetColor("_BaseColor") : Color.white;
                    c = Color.Lerp(c, new Color(0.85f, 0.85f, 0.85f), 0.2f);
                    c.a = 1f;
                    string key = ColorUtility.ToHtmlStringRGB(c);
                    Material g;
                    if (!_models.TryGetValue(key, out g) || g == null)
                    {
                        g = New("HoloModel", Model, 2992, true, false);
                        g.SetColor("_BaseColor", c);
                        _models[key] = g;
                    }
                    m[i] = g;
                }
                r.sharedMaterials = m;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
    }

    /// <summary>A board made of light: it flickers on and unfolds, slices jump when you press something, and it folds up again when it closes.</summary>
    public class Hologram : MonoBehaviour
    {
        const float Opening = 0.42f, Closing = 0.16f;
        Material _panel, _buttons, _beamMat;
        Transform _body, _from;
        Mesh _beam;
        Vector2 _size;
        Vector3 _lens;
        float _t, _jolt, _close = -1f;
        bool _far;

        public Material Buttons => _buttons;

        /// <summary><paramref name="body"/>: what unfolds. <paramref name="wall"/>: it hangs on a wall, with its projector under it.</summary>
        public static Hologram Create(GameObject board, Transform body, Vector2 size, bool wall)
        {
            var h = board.AddComponent<Hologram>();
            h._size = size;
            h._body = body;
            h._panel = Holo.PanelMat();
            h._buttons = Holo.ButtonMat();
            Holo.Show(body, "HoloPanel", new Vector3(0, 0, 0.03f), Holo.Plate(size, Mathf.Min(0.12f, size.y * 0.1f), 0.07f, Holo.Light), h._panel);
            if (wall)
            {
                float w = Mathf.Clamp(size.x * 0.3f, 0.3f, 2.2f), y = -size.y * 0.5f - 0.17f;
                Make.Box(board.transform, "Projector", new Vector3(0, y, 0.02f), new Vector3(w, 0.07f, 0.12f), "HullDark", 0f, false, 0.02f);
                Make.Box(board.transform, "ProjectorLens", new Vector3(0, y + 0.036f, 0.03f), new Vector3(w * 0.86f, 0.012f, 0.05f), "Glow", 0f, false, 0f);
                h.Fan(w * 0.43f, y + 0.04f, size.x * 0.46f, -size.y * 0.5f);
            }
            h.Update();
            return h;
        }

        /// <summary>Between the projector and the board.</summary>
        void Fan(float w0, float y0, float w1, float y1)
        {
            var mesh = new Mesh { name = "HoloFan" };
            mesh.vertices = new[] { new Vector3(-w0, y0, 0.03f), new Vector3(w0, y0, 0.03f), new Vector3(w1, y1, 0.03f), new Vector3(-w1, y1, 0.03f) };
            mesh.uv = new[] { new Vector2(-1, 0), new Vector2(1, 0), new Vector2(1, 0.75f), new Vector2(-1, 0.75f) };
            mesh.colors = new[] { Holo.Light, Holo.Light, Holo.Light, Holo.Light };
            mesh.triangles = new[] { 0, 1, 2, 2, 3, 0 };
            mesh.RecalculateBounds();
            _beamMat = Holo.BeamMat();
            Holo.Show(transform, "HoloFan", Vector3.zero, mesh, _beamMat);
        }

        /// <summary>The light comes out of this (your watch, the spawn gun).</summary>
        public void From(Transform source, Vector3 lens)
        {
            _from = source;
            _lens = lens;
            if (_beam != null) return;
            _beam = new Mesh { name = "HoloBeam" };
            _beam.MarkDynamic();
            var c = new Color[12];
            var uv = new Vector2[12];
            var tri = new int[12];
            for (int i = 0; i < 4; i++)
            {
                c[i * 3] = c[i * 3 + 1] = c[i * 3 + 2] = Holo.Light;
                uv[i * 3] = new Vector2(0, 0);
                uv[i * 3 + 1] = new Vector2(-0.98f, 1f);
                uv[i * 3 + 2] = new Vector2(0.98f, 1f);
                for (int k = 0; k < 3; k++) tri[i * 3 + k] = i * 3 + k;
            }
            _beam.vertices = new Vector3[12];
            _beam.uv = uv;
            _beam.colors = c;
            _beam.triangles = tri;
            if (_beamMat == null) _beamMat = Holo.BeamMat();
            Holo.Show(transform, "HoloBeam", Vector3.zero, _beam, _beamMat);
            Aim();
        }

        static readonly Vector3[] Corner = new Vector3[4], Verts = new Vector3[12];
        void Aim()
        {
            if (_beam == null) return;
            if (_from == null) { _beamMat.SetFloat("_Power", 0f); return; }
            Vector3 from = transform.InverseTransformPoint(_from.TransformPoint(_lens));
            float x = _size.x * 0.5f, y = _size.y * 0.5f * _body.localScale.y;
            Corner[0] = new Vector3(-x, -y, 0.03f); Corner[1] = new Vector3(x, -y, 0.03f); Corner[2] = new Vector3(x, y, 0.03f); Corner[3] = new Vector3(-x, y, 0.03f);
            for (int i = 0; i < 4; i++) { Verts[i * 3] = from; Verts[i * 3 + 1] = Corner[i]; Verts[i * 3 + 2] = Corner[(i + 1) % 4]; }
            _beam.vertices = Verts;
            _beam.RecalculateBounds();
        }

        /// <summary>It's on already: no unfolding, only a jump.</summary>
        public void Now() { _t = Opening; _jolt = 1f; _body.localScale = Vector3.one; Update(); }

        /// <summary>Something was pressed: the picture jumps.</summary>
        public void Jolt() => _jolt = 1f;

        /// <summary>Folds up and is gone. Nothing on it can be pressed any more.</summary>
        public void Shut()
        {
            if (_close >= 0f) return;
            _close = 0f;
            foreach (var b in GetComponentsInChildren<PokeButton>()) { b.Interactable = false; b.enabled = false; }
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (_close >= 0f)
            {
                _close += dt;
                float k = Mathf.Clamp01(_close / Closing);
                _body.localScale = new Vector3(1f, Mathf.Max(0.01f, 1f - k), 1f);
                Shine(1f + k, k);
                if (_close > Closing) Destroy(gameObject);
                return;
            }
            // Walk up to one and it switches itself on again.
            if (_beam == null && Game.Instance != null && Game.Instance.Player != null)
            {
                float d = (Game.Instance.Player.HeadPosition - transform.position).magnitude - _size.x * 0.5f;
                if (d > 16f) _far = true;
                else if (_far && d < 9f) { _far = false; _t = 0f; }
            }
            _t += dt;
            _jolt = Mathf.MoveTowards(_jolt, 0f, dt * 7f);
            if (_t < Opening)
            {
                float k = _t / Opening, w = Mathf.Clamp01(k * 3.5f), h = Mathf.Clamp01((k - 0.25f) / 0.6f) - 1f;
                float open = 1f + h * h * h * 2.4f + h * h * 1.4f; // a little too far, and back
                _body.localScale = new Vector3(Mathf.Lerp(0.3f, 1f, w), Mathf.Max(0.012f, open), 1f);
                Shine(Mathf.PerlinNoise(_t * 38f, 0.3f) > 0.42f ? 1.35f : 0.45f, 1f - k);
            }
            else if (_t < Opening + 0.2f || _jolt > 0f)
            {
                _body.localScale = Vector3.one;
                Shine(1f + _jolt * 0.25f, _jolt * 0.35f);
            }
            else if (_t < 1e6f) { _t = 1e7f; Shine(1f, 0f); }
            Aim();
        }

        void Shine(float power, float glitch)
        {
            Holo.Set(_panel, power, glitch);
            Holo.Set(_buttons, power, glitch);
            if (_beamMat != null) _beamMat.SetFloat("_Power", power);
        }

        void OnDestroy()
        {
            Destroy(_panel);
            Destroy(_buttons);
            if (_beamMat != null) Destroy(_beamMat);
            if (_beam != null) Destroy(_beam);
        }
    }
}
