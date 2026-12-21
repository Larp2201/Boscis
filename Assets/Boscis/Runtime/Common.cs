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

        public const string Credits = "By: Jay Mccue/Larpfx";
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

        public static GameObject Shape(PrimitiveType type, Transform parent, string name, Vector3 pos, Vector3 scale,
                                       string mat, bool collider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = Palette.Mat(mat);
            if (!collider) Object.Destroy(go.GetComponent<Collider>());
            return go;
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

        /// <summary>On-screen text (HUD, crosshair) stays on top of everything.</summary>
        public static void AlwaysOnTop(TextMesh t)
        {
            if (t != null) t.GetComponent<MeshRenderer>().sharedMaterial = Font.material;
        }

        /// <summary>Loads a model from Resources/Models and paints each part by the prefix of its name.</summary>
        public static GameObject Model(string resource, Transform parent, Dictionary<string, Material> overrides = null)
        {
            var prefab = Resources.Load<GameObject>("Models/" + resource);
            if (prefab == null) return null;
            var go = Object.Instantiate(prefab, parent, false);
            go.name = resource;
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                string key = r.gameObject.name == "Nose" ? "Nose" : r.gameObject.name.Split('_')[0];
                Material m;
                if (overrides == null || !overrides.TryGetValue(key, out m)) m = Palette.Mat(key);
                var mats = r.sharedMaterials;
                if (mats.Length == 0) mats = new Material[1];
                for (int i = 0; i < mats.Length; i++) mats[i] = m;
                r.sharedMaterials = mats;
            }
            return go;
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
}
