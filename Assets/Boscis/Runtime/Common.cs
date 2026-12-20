using UnityEngine;

namespace Boscis
{
    /// <summary>Built-in layers only (no TagManager edits needed).</summary>
    public static class Layers
    {
        public const int World = 0;          // Default: everything you can climb
        public const int Actor = 1;          // TransparentFX: bots, monsters, ripped parts, buttons
        public const int Player = 2;         // Ignore Raycast: the local player's body
        public const int WorldMask = 1 << World;
        public const int ActorMask = 1 << Actor;

        public static void Setup()
        {
            Physics.IgnoreLayerCollision(Player, Actor, true);
        }

        public static void SetRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform t in go.transform) SetRecursive(t.gameObject, layer);
        }
    }

    public static class Settings
    {
        const string GoreKey = "boscis.gore";
        public static bool Gore
        {
            get => PlayerPrefs.GetInt(GoreKey, 1) == 1;
            set { PlayerPrefs.SetInt(GoreKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public const string Credits = "By: Jay Mccue/Larpfx";
    }

    /// <summary>Little helpers for building things out of boxes.</summary>
    public static class Make
    {
        public static GameObject Box(Transform parent, string name, Vector3 center, Vector3 size, string mat,
                                     float yaw = 0f, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = Palette.Mat(mat);
            if (!collider) Object.Destroy(go.GetComponent<Collider>());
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
            tm.characterSize = size / 6.4f; // TextMesh: ~0.1 world units per font point per characterSize
            tm.anchor = anchor;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            tm.text = text;
            go.GetComponent<MeshRenderer>().sharedMaterial = Font.material;
            return tm;
        }

        /// <summary>Loads a model from Resources/Models and paints each part by the prefix of its name.</summary>
        public static GameObject Model(string resource, Transform parent, string furOverride = null)
        {
            var prefab = Resources.Load<GameObject>("Models/" + resource);
            if (prefab == null) return null;
            var go = Object.Instantiate(prefab, parent, false);
            go.name = resource;
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                string key = r.gameObject.name.Split('_')[0];
                if (key == "Fur" && furOverride != null) key = furOverride;
                if (r.gameObject.name == "Nose") key = "Nose";
                var mats = r.sharedMaterials;
                var m = Palette.Mat(key);
                for (int i = 0; i < mats.Length; i++) mats[i] = m;
                if (mats.Length == 0) mats = new[] { m };
                r.sharedMaterials = mats;
            }
            return go;
        }

        /// <summary>
        /// Puts a model's front (the side its 'frontPart' child is on) towards local +Z and its top towards +Y,
        /// whatever axis conversion the FBX import did.
        /// </summary>
        public static void FaceForward(GameObject model, string frontPart, string topPart, string bottomPart)
        {
            var front = Find(model.transform, frontPart);
            var top = Find(model.transform, topPart);
            var bottom = Find(model.transform, bottomPart);
            if (front == null || top == null || bottom == null) return;
            var root = model.transform;
            System.Func<Vector3, Vector3> toParent = w => root.parent != null ? root.parent.InverseTransformPoint(w) : w;
            Vector3 up = toParent(Center(top)) - toParent(Center(bottom));
            if (up.sqrMagnitude < 1e-6f) return;
            root.localRotation = Quaternion.FromToRotation(up.normalized, Vector3.up) * root.localRotation;
            Vector3 fwd = toParent(Center(front)) - toParent(root.position);
            fwd.y = 0;
            if (fwd.sqrMagnitude < 1e-6f) return;
            float yaw = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg;
            root.localRotation = Quaternion.Euler(0f, -yaw, 0f) * root.localRotation;
        }

        public static Vector3 Center(Transform t)
        {
            var r = t.GetComponent<Renderer>();
            return r != null ? r.bounds.center : t.position;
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
    }
}
