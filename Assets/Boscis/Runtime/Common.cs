using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>Built-in layers only (no TagManager edits needed).</summary>
    public static class Layers
    {
        public const int World = 0;          // Default: everything you can climb, incl. props you can grab
        public const int Actor = 1;          // TransparentFX: bots, monsters, buttons, held items
        public const int Player = 2;         // Ignore Raycast: the local player's hands and colliders
        public const int MirrorOnly = 3;     // your own body: hidden from your eyes, drawn only in mirrors
        public const int HudOnly = 5;        // UI: on-screen text, never drawn in mirrors
        public const int Small = 6;          // little things nobody misses from far away: not drawn there
        public const int Still = 7;          // the map as it's drawn: big merged meshes without colliders (Stills.cs)
        public const int StillSmall = 8;     // the same for the little things: not drawn far away
        public const int WorldMask = 1 << World;
        public const int ActorMask = 1 << Actor;
        public const int AllButPlayer = WorldMask | ActorMask;

        public static void Setup()
        {
            // Bots and monsters walk through you (catching is done by distance), and buttons never block hands.
            Physics.IgnoreLayerCollision(Player, Actor, true);
        }

        public static void SetRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform t in go.transform) SetRecursive(t.gameObject, layer);
        }
    }

    /// <summary>Saved progress (bananas, cosmetics, name, colour, VIP, story...) in PlayerPrefs as JSON.</summary>
    public static class Save
    {
        const string Key = "boscis.save.v2";
        static Profile _profile;
        static float _dirtyAt = -1f;

        public static Profile Profile
        {
            get
            {
                if (_profile == null) Load();
                return _profile;
            }
        }

        public static SaveData Data => Profile.Data;

        static void Load()
        {
            SaveData data = null;
            try
            {
                string json = PlayerPrefs.GetString(Key, "");
                if (!string.IsNullOrEmpty(json)) data = JsonUtility.FromJson<SaveData>(json);
            }
            catch (System.Exception e) { Debug.LogWarning("[Boscis] save unreadable, starting fresh: " + e.Message); }
            _profile = new Profile(data ?? new SaveData());
            if (_profile.Data.Owned == null) _profile.Data.Owned = new List<string>();
            _profile.Changed += () => _dirtyAt = Time.unscaledTime;
        }

        /// <summary>Writes soon after a change (batched), called from Game.Update.</summary>
        public static void Tick()
        {
            if (_dirtyAt >= 0f && Time.unscaledTime - _dirtyAt > 0.5f) Flush();
        }

        public static void Flush()
        {
            if (_profile == null) return;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(_profile.Data));
            PlayerPrefs.Save();
            _dirtyAt = -1f;
        }

        public static Color PlayerColor
        {
            get
            {
                float r, g, b;
                Profile.ColorFromCode(Data.R, Data.G, Data.B, out r, out g, out b);
                return new Color(Mathf.Lerp(0.08f, 1f, r), Mathf.Lerp(0.08f, 1f, g), Mathf.Lerp(0.08f, 1f, b));
            }
        }

        public static bool Gore
        {
            get => Data.Gore;
            set { Data.Gore = value; _dirtyAt = Time.unscaledTime; }
        }

        /// <summary>Gore, only it's all cheese.</summary>
        public static bool Cheese => Data.Gore && Data.Cheese;

        public const string Credits = "By: Larpfx";
        public const string LabCode = "888213";
    }

    /// <summary>Little helpers for building things.</summary>
    public static class Make
    {
        /// <summary>Rounded, textured box with a collider. size in metres.</summary>
        public static GameObject Box(Transform parent, string name, Vector3 center, Vector3 size, string mat,
                                     float yaw = 0f, bool collider = true, float round = -1f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            float r = round >= 0f ? round : Mathf.Min(0.04f, Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * 0.2f);
            go.AddComponent<MeshFilter>().sharedMesh = MeshGen.RoundedBox(size, r);
            go.AddComponent<MeshRenderer>().sharedMaterial = Palette.Mat(mat);
            if (collider) go.AddComponent<BoxCollider>().size = size;
            return go;
        }

        /// <summary>A picture a camera can draw into, smoothed as much as this machine really can.</summary>
        public static RenderTexture Picture(string name, int width, int height)
        {
            var d = new RenderTextureDescriptor(width, height, RenderTextureFormat.ARGB32, 24) { msaaSamples = 4, sRGB = true };
            int can = SystemInfo.GetRenderTextureSupportedMSAASampleCount(d);
            d.msaaSamples = can >= 4 ? 4 : 1; // some browsers say yes to 2 and then don't do it
            return new RenderTexture(d) { name = name };
        }

        public static GameObject Shape(PrimitiveType type, Transform parent, string name, Vector3 pos, Vector3 scale,
                                       string mat, bool collider = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = MeshGen.Primitive(type);
            go.AddComponent<MeshRenderer>().sharedMaterial = Palette.ModelMat(mat);
            if (collider)
            {
                bool round = Mathf.Abs(scale.x - scale.y) + Mathf.Abs(scale.y - scale.z) < 0.02f;
                if (type == PrimitiveType.Sphere && round) go.AddComponent<SphereCollider>();
                else if (type == PrimitiveType.Sphere) { var egg = go.AddComponent<MeshCollider>(); egg.convex = true; egg.sharedMesh = Shapes.Egg(); }
                else if (type == PrimitiveType.Cube) go.AddComponent<BoxCollider>();
                else if (type == PrimitiveType.Capsule) go.AddComponent<CapsuleCollider>().height = 2f;
                else { var mc = go.AddComponent<MeshCollider>(); mc.convex = true; mc.sharedMesh = MeshGen.Primitive(type); }
            }
            return go;
        }

        /// <summary>A soft dark spot on the floor under something: cheap and makes it feel like it's standing there.</summary>
        public static BlobShadow Shadow(Transform follow, float radius)
        {
            var go = new GameObject("BlobShadow");
            go.transform.SetParent(follow, false);
            go.AddComponent<MeshFilter>().sharedMesh = MeshGen.Disc();
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Palette.Mat("Shade");
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var b = go.AddComponent<BlobShadow>();
            b.Follow = follow;
            b.Radius = radius;
            return b;
        }

        static Font _font;
        public static Font Font => _font != null ? _font : (_font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        public static TextMesh Text(Transform parent, string text, Vector3 localPos, float size, Color color,
                                    TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var tm = go.AddComponent<TextMesh>();
            tm.font = Font;
            tm.fontSize = 64;
            tm.characterSize = size / 6.4f;
            tm.anchor = anchor;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            tm.text = text;
            go.GetComponent<MeshRenderer>().sharedMaterial = TextMaterial;
            return tm;
        }

        static Material _textMat;
        /// <summary>
        /// Unity's font material draws text on top of everything (that's why you could read boards through walls).
        /// Our own WorldText shader is depth-tested, so walls hide it.
        /// </summary>
        public static Material TextMaterial
        {
            get
            {
                if (_textMat != null) return _textMat;
                var shader = Resources.Load<Shader>("Shaders/WorldText");
                if (shader == null || !shader.isSupported)
                {
                    Debug.LogWarning("[Boscis] WorldText shader missing, falling back to Unity's font material");
                    return _textMat = Font.material;
                }
                _textMat = new Material(shader) { name = "WorldText" };
                _textMat.mainTexture = Font.material.mainTexture;
                // The font's texture is rebuilt when new letters are needed: keep pointing at the current one.
                UnityEngine.Font.textureRebuilt += f => { if (f == Font && _textMat != null) _textMat.mainTexture = Font.material.mainTexture; };
                return _textMat;
            }
        }

        /// <summary>A see-through dark rectangle, drawn just before the on-screen text.</summary>
        public static Transform HudPlate(Transform parent, Color? tint = null)
        {
            var go = new GameObject("Plate") { layer = Layers.HudOnly };
            go.transform.SetParent(parent, false);
            var c = tint ?? new Color(0.02f, 0.03f, 0.06f, 0.88f);
            var m = new Mesh { name = "Plate" };
            m.vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f), new Vector3(0.5f, -0.5f) };
            m.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            m.colors = new[] { c, c, c, c };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mat = new Material(TextMaterial) { name = "HudPlate", renderQueue = 3990, mainTexture = Texture2D.whiteTexture };
            mat.SetFloat("_ZTest", 8f);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        static Material _hudMat;
        /// <summary>On-screen text (HUD, crosshair) stays on top of everything.</summary>
        public static void AlwaysOnTop(TextMesh t)
        {
            if (t == null) return;
            if (_hudMat == null)
            {
                _hudMat = new Material(TextMaterial) { name = "HudText", renderQueue = 4000 };
                _hudMat.SetFloat("_ZTest", 8f);
                _hudMat.mainTexture = Font.material.mainTexture;
                UnityEngine.Font.textureRebuilt += f => { if (f == Font && _hudMat != null) _hudMat.mainTexture = Font.material.mainTexture; };
            }
            t.GetComponent<MeshRenderer>().sharedMaterial = _hudMat;
        }

        /// <summary>Loads a model from Resources/Models and paints each part by the prefix of its name.</summary>
        public static GameObject Model(string resource, Transform parent, Dictionary<string, Material> overrides = null)
        {
            // "Gold+Pistol": a pistol made of gold
            bool gold = resource.StartsWith("Gold+");
            if (gold) resource = resource.Substring(5);
            var prefab = Resources.Load<GameObject>("Models/" + resource);
            if (prefab == null) { Debug.LogWarning("[Boscis] no model called " + resource); return null; }
            var go = Object.Instantiate(prefab, parent, false);
            go.name = resource;
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                string key = PartKey(r);
                Material m;
                if (gold) m = Palette.ModelMat(key == "Black" || key == "Rubber" ? key : "Gold");
                else if (overrides == null || !overrides.TryGetValue(key, out m)) m = Palette.ModelMat(key);
                var mats = r.sharedMaterials;
                if (mats.Length == 0) mats = new Material[1];
                for (int i = 0; i < mats.Length; i++) mats[i] = m;
                r.sharedMaterials = mats;
            }
            return go;
        }

        /// <summary>"Fur_Body" is painted with Fur. If Unity merged a one-part model into its root, the mesh still knows the part's name.</summary>
        static string PartKey(Renderer r)
        {
            string key = r.gameObject.name.Split('_')[0];
            if (Palette.Entries.ContainsKey(key)) return key;
            var mf = r.GetComponent<MeshFilter>();
            return mf != null && mf.sharedMesh != null ? mf.sharedMesh.name.Split('_')[0] : key;
        }

        public static Transform Find(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform c in root)
            {
                var f = Find(c, name);
                if (f != null) return f;
            }
            return null;
        }

        /// <summary>World-space bounds of everything rendered under a transform.</summary>
        public static Bounds RenderBounds(Transform root)
        {
            var rs = root.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(root.position, Vector3.zero);
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }
    }

    /// <summary>Keeps a soft shadow on the floor below something.</summary>
    public class BlobShadow : MonoBehaviour
    {
        public Transform Follow;
        public float Radius = 0.3f;
        Renderer _r;
        void Awake() => _r = GetComponent<Renderer>();
        void LateUpdate()
        {
            if (Follow == null) { Destroy(gameObject); return; }
            RaycastHit hit;
            Vector3 p = Follow.position + Vector3.up * 0.15f;
            bool on = Physics.Raycast(p, Vector3.down, out hit, 6f, Layers.WorldMask, QueryTriggerInteraction.Ignore);
            _r.enabled = on;
            if (!on) return;
            float k = 1f - Mathf.Clamp01((hit.distance - 1f) / 5f);
            transform.position = hit.point + hit.normal * 0.012f;
            transform.rotation = Quaternion.FromToRotation(Vector3.up, hit.normal);
            Vector3 ls = Follow.lossyScale;
            float s = Radius * (0.6f + 0.4f * k);
            transform.localScale = new Vector3(s / Mathf.Max(0.01f, Mathf.Abs(ls.x)), 1f, s / Mathf.Max(0.01f, Mathf.Abs(ls.z)));
        }
    }

    /// <summary>Spins a part (propeller hats, badges).</summary>
    public class Spinner : MonoBehaviour
    {
        public Transform Target;
        public Vector3 Axis = Vector3.up;
        public float Speed = 720f;
        void Update() { if (Target != null) Target.Rotate(Axis, Speed * Time.deltaTime, Space.Self); }
    }

    /// <summary>Keeps a label turned towards the player.</summary>
    public class FaceCamera : MonoBehaviour
    {
        void LateUpdate()
        {
            var g = Game.Instance;
            if (g == null || g.Player == null) return;
            Vector3 d = transform.position - g.Player.HeadPosition;
            d.y = 0;
            if (d.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(d);
        }
    }

    /// <summary>Unity numbers &lt;-&gt; System.Numerics (what the network code uses).</summary>
    public static class Num
    {
        public static string S(float f) => f.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        public static bool Read(string s, out float f) => float.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f);
        public static System.Numerics.Vector3 N(Vector3 v) => new System.Numerics.Vector3(v.x, v.y, v.z);
        public static Vector3 U(System.Numerics.Vector3 v) => new Vector3(v.X, v.Y, v.Z);
        public static System.Numerics.Quaternion N(Quaternion q) => new System.Numerics.Quaternion(q.x, q.y, q.z, q.w);
        public static Quaternion U(System.Numerics.Quaternion q) => new Quaternion(q.X, q.Y, q.Z, q.W);
    }
}
