using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace Boscis
{
    /// <summary>
    /// A board with text and buttons. VR: poke buttons with a hand. PC: aim and left-click (or E).
    /// Positions are as you read the board: x right, y up, in metres from the middle. The board looks at you (+Z is the front),
    /// so your right is its own left: that's why x is turned around in here, and only in here.
    /// </summary>
    public class WorldBoard : MonoBehaviour
    {
        static readonly Quaternion TextFacing = Quaternion.Euler(0, 180f, 0);
        readonly List<PokeButton> _buttons = new List<PokeButton>();
        Transform _content;
        public Vector2 Size { get; private set; }
        public TextMesh Title { get; private set; }

        public static WorldBoard Create(Pose spot, Vector2 size, string title, bool solid = true, Transform parent = null)
        {
            var go = new GameObject("Board_" + title);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(spot.position, spot.rotation);
            var b = go.AddComponent<WorldBoard>();
            b.Size = size;
            var back = Make.Box(go.transform, "Backing", new Vector3(0, 0, 0.03f), new Vector3(size.x, size.y, 0.06f), "Board", 0f, true, 0.025f);
            back.layer = solid ? Layers.World : Layers.Actor;
            var frame = Make.Box(go.transform, "Frame", new Vector3(0, size.y / 2 + 0.03f, 0.04f), new Vector3(size.x + 0.08f, 0.07f, 0.09f), "Trim", 0f, solid, 0.03f);
            frame.layer = back.layer;
            b.Title = b.Label(title, new Vector2(0, size.y / 2 - 0.13f), 0.12f, new Color(1f, 0.85f, 0.3f));
            b._content = new GameObject("Content").transform;
            b._content.SetParent(go.transform, false);
            return b;
        }

        /// <summary>Board writing is drawn this much bigger than the sizes in the layout code (it was too small to read).</summary>
        public const float TextScale = 1.25f;

        public TextMesh Label(string text, Vector2 pos, float size, Color color, Transform parent = null)
        {
            var t = Make.Text(parent != null ? parent : transform, text, new Vector3(-pos.x, pos.y, 0.068f), size * TextScale, color);
            t.transform.localRotation = TextFacing;
            return t;
        }

        public TextMesh ContentLabel(string text, Vector2 pos, float size, Color color) => Label(text, pos, size, color, _content);

        public PokeButton AddButton(string label, Vector2 pos, Vector2 size, Action onPress)
        {
            var go = Make.Box(_content, "Button", new Vector3(-pos.x, pos.y, 0.085f), new Vector3(size.x, size.y, 0.05f), "Button", 0f, false, 0.02f);
            go.layer = Layers.Actor;
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(size.x, size.y, 0.05f);
            col.isTrigger = true;
            var btn = go.AddComponent<PokeButton>();
            btn.Init(label, size, onPress);
            _buttons.Add(btn);
            return btn;
        }

        /// <summary>A picture on the board. No texture: a dark spot until there is one.</summary>
        public GameObject AddPicture(Texture pic, Vector2 pos, Vector2 size)
        {
            var q = Make.Shape(PrimitiveType.Quad, _content, "Picture", new Vector3(-pos.x, pos.y, 0.113f), new Vector3(size.x, size.y, 1f), "Screen");
            q.transform.localRotation = TextFacing;
            q.layer = Layers.Actor;
            if (pic == null) return q;
            Material m;
            if (!_pictures.TryGetValue(pic, out m) || m == null)
            {
                m = new Material(Palette.Mat("Screen"));
                m.SetTexture("_BaseMap", pic);
                m.SetColor("_BaseColor", Color.white);
                _pictures[pic] = m;
            }
            q.GetComponent<Renderer>().sharedMaterial = m;
            return q;
        }
        static readonly Dictionary<Texture, Material> _pictures = new Dictionary<Texture, Material>();

        /// <summary>Remove all buttons and content text (title and frame stay).</summary>
        public void Clear()
        {
            _buttons.Clear();
            foreach (Transform c in _content) Destroy(c.gameObject);
        }
    }

    public class PokeButton : MonoBehaviour
    {
        public TextMesh Text { get; private set; }
        public bool Interactable = true;
        public Action OnPress { get; set; }

        Renderer _renderer;
        float _cooldown;
        bool _wasInside = true; // a button that appears under your finger doesn't press itself
        string _mat = "Button";
        Vector2 _size;

        public void Init(string label, Vector2 size, Action onPress)
        {
            OnPress = onPress;
            _size = size;
            _renderer = GetComponent<Renderer>();
            Text = Make.Text(transform.parent, label, transform.localPosition + new Vector3(0, 0, 0.032f),
                             LabelSize(size), Color.white);
            Text.transform.localRotation = Quaternion.Euler(0, 180f, 0);
            FitText();
        }

        static float LabelSize(Vector2 size) => Mathf.Min(0.105f, size.y * 0.52f);

        void FitText()
        {
            // Shrink long labels so they fit on the button.
            if (Text == null) return;
            float approxWidth = Text.text.Length * Text.characterSize * 6.4f * 0.55f;
            float max = _size.x * 0.92f;
            if (approxWidth > max && approxWidth > 0f) Text.characterSize *= max / approxWidth;
        }

        public void SetStyle(string mat)
        {
            _mat = mat;
            if (_renderer != null) _renderer.sharedMaterial = Palette.Mat(mat);
        }

        public void SetLabel(string label)
        {
            if (Text == null) return;
            Text.characterSize = LabelSize(_size) / 6.4f;
            Text.text = label;
            FitText();
        }

        public void Press(XRNode hand)
        {
            if (!Interactable || _cooldown > 0f) return;
            _cooldown = 0.3f;
            XRInputs.Buzz(hand, 0.5f, 0.05f);
            Sfx.Play(Sfx.Click, transform.position, 0.5f);
            if (isActiveAndEnabled) StartCoroutine(Flash());
            OnPress?.Invoke();
        }

        void Update()
        {
            _cooldown -= Time.deltaTime;
            var player = Game.Instance != null ? Game.Instance.Player : null;
            if (player == null || !player.InVR) { _wasInside = false; return; }
            bool left = Touched(player.LeftHandVisual, player.LeftFist);
            bool right = Touched(player.RightHandVisual, player.RightFist);
            bool inside = left || right;
            if (inside && !_wasInside) Press(left ? XRNode.LeftHand : XRNode.RightHand);
            _wasInside = inside;
        }

        /// <summary>With your fingertips, or your knuckles when it's a fist.</summary>
        bool Touched(Transform hand, bool fist) => Inside(hand.position + hand.forward * (fist ? 0.045f : 0.1f));

        bool Inside(Vector3 world)
        {
            // The button mesh is built at real size (unscaled), so local space is metres (times any board scale).
            Vector3 p = transform.InverseTransformPoint(world);
            float hx = _size.x * 0.5f, hy = _size.y * 0.5f;
            float slack = 0.03f / Mathf.Max(0.001f, transform.lossyScale.z);
            return Mathf.Abs(p.x) <= hx && Mathf.Abs(p.y) <= hy && p.z >= -0.025f - slack && p.z <= 0.025f + slack;
        }

        System.Collections.IEnumerator Flash()
        {
            if (_renderer == null) yield break;
            _renderer.sharedMaterial = Palette.Mat("Highlight");
            yield return new WaitForSeconds(0.12f);
            if (_renderer != null) _renderer.sharedMaterial = Palette.Mat(_mat);
        }
    }
}
