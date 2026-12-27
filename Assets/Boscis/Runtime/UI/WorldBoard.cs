using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace Boscis
{
    /// <summary>
    /// A board with text and buttons, made of light (UI/Holo.cs). VR: poke buttons with a hand. PC: aim and left-click (or E).
    /// Positions are as you read the board: x right, y up, in metres from the middle. The board looks at you (+Z is the front),
    /// so your right is its own left: that's why x is turned around in here, and only in here.
    /// </summary>
    public class WorldBoard : MonoBehaviour
    {
        static readonly Quaternion TextFacing = Quaternion.Euler(0, 180f, 0);
        readonly List<PokeButton> _buttons = new List<PokeButton>();
        Transform _content;
        Hologram _holo;
        /// <summary>Everything on it hangs from this: it's what folds open and shut.</summary>
        public Transform Body { get; private set; }
        public Hologram Light => _holo;
        public Vector2 Size { get; private set; }
        public TextMesh Title { get; private set; }

        /// <param name="solid">It hangs on a wall (and has a projector); otherwise it floats and you reach through it.</param>
        /// <param name="holo">Made of light. False: only a place for text and buttons, on something you build yourself.</param>
        public static WorldBoard Create(Pose spot, Vector2 size, string title, bool solid = true, Transform parent = null, bool holo = true)
        {
            var go = new GameObject("Board_" + title);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(spot.position, spot.rotation);
            var b = go.AddComponent<WorldBoard>();
            b.Size = size;
            b.Body = new GameObject("Body").transform;
            b.Body.SetParent(go.transform, false);
            if (holo)
            {
                var back = new GameObject("Backing") { layer = solid ? Layers.World : Layers.Actor };
                back.transform.SetParent(go.transform, false);
                back.transform.localPosition = new Vector3(0, 0, 0.03f);
                back.AddComponent<BoxCollider>().size = new Vector3(size.x, size.y, 0.06f);
            }
            b.Title = b.Label(title, new Vector2(0, size.y / 2 - 0.15f), 0.12f, new Color(1f, 0.85f, 0.3f));
            b._content = new GameObject("Content").transform;
            b._content.SetParent(b.Body, false);
            if (holo) b._holo = Hologram.Create(go, b.Body, size, solid);
            return b;
        }

        /// <summary>Board writing is drawn this much bigger than the sizes in the layout code (it was too small to read).</summary>
        public const float TextScale = 1.25f;

        public TextMesh Label(string text, Vector2 pos, float size, Color color, Transform parent = null)
        {
            var t = Make.Text(parent != null ? parent : Body, text, new Vector3(-pos.x, pos.y, 0.068f), size * TextScale, color);
            t.transform.localRotation = TextFacing;
            return t;
        }

        public TextMesh ContentLabel(string text, Vector2 pos, float size, Color color) => Label(text, pos, size, color, _content);

        public PokeButton AddButton(string label, Vector2 pos, Vector2 size, Action onPress)
        {
            GameObject go;
            if (_holo != null) go = Holo.Show(_content, "Button", new Vector3(-pos.x, pos.y, 0.085f), Holo.Plate(size, Mathf.Min(0.07f, size.y * 0.28f), 0.035f, Holo.Tint("Button")), _holo.Buttons).gameObject;
            else go = Make.Box(_content, "Button", new Vector3(-pos.x, pos.y, 0.085f), new Vector3(size.x, size.y, 0.05f), "Button", 0f, false, 0.02f);
            go.layer = Layers.Actor;
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(size.x, size.y, 0.05f);
            col.isTrigger = true;
            var btn = go.AddComponent<PokeButton>();
            btn.Init(label, size, onPress, _holo);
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
            q.GetComponent<Renderer>().sharedMaterial = PictureOf(pic);
            return q;
        }
        public Material PictureOf(Texture pic)
        {
            Material m;
            if (!_pictures.TryGetValue(pic, out m) || m == null)
            {
                if (_holo != null) m = Holo.PictureMat(pic);
                else
                {
                    m = new Material(Palette.Mat("Screen"));
                    m.SetTexture("_BaseMap", pic);
                    m.SetColor("_BaseColor", Color.white);
                }
                _pictures[pic] = m;
            }
            return m;
        }
        /// <summary>The same with the picture's own shape round it.</summary>
        public Material IconOf(Texture pic)
        {
            Material m;
            if (!_icons.TryGetValue(pic, out m) || m == null) _icons[pic] = m = Holo.IconMat(pic);
            return m;
        }
        readonly Dictionary<Texture, Material> _icons = new Dictionary<Texture, Material>();
        readonly Dictionary<Texture, Material> _pictures = new Dictionary<Texture, Material>();

        /// <summary>A card with a name and a picture that can go anywhere: it hangs from what this returns.</summary>
        public Transform AddCard(string name, Texture pic, Vector2 size, Action onPress, out PokeButton button)
        {
            var root = new GameObject("Card_" + name).transform;
            root.SetParent(_content, false);
            var go = Holo.Show(root, "Button", Vector3.zero, Holo.Plate(size, Mathf.Min(0.1f, size.y * 0.16f), 0.045f, Holo.Tint("Button")), _holo.Buttons).gameObject;
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(size.x, size.y, 0.05f);
            col.isTrigger = true;
            button = go.AddComponent<PokeButton>();
            button.Init(name, size, onPress, _holo);
            _buttons.Add(button);
            float bar = size.y * 0.2f;
            button.Text.transform.localPosition = new Vector3(0, size.y * 0.5f - bar * 0.56f, 0.04f);
            button.Text.characterSize = Mathf.Min(bar * 0.62f, size.x * 0.9f / (Mathf.Max(7, name.Length) * 0.56f)) / 6.4f * 1.12f;
            var q = Make.Shape(PrimitiveType.Quad, root, "Picture", new Vector3(0, -bar * 0.5f, 0.022f), new Vector3(size.x - 0.09f, size.y - bar - 0.08f, 1f), "Screen");
            q.transform.localRotation = TextFacing;
            q.layer = Layers.Actor;
            if (pic != null) q.GetComponent<Renderer>().sharedMaterial = PictureOf(pic);
            return root;
        }

        /// <summary>Behind everything, over the whole board: the place this is about.</summary>
        public void Backdrop(Texture pic)
        {
            if (pic == _behind || _holo == null) return;
            _behind = pic;
            if (_back == null)
            {
                _back = Holo.BackdropMat();
                var q = Make.Shape(PrimitiveType.Quad, Body, "Backdrop", new Vector3(0, 0, 0.034f), new Vector3(Size.x - 0.1f, Size.y - 0.1f, 1f), "Screen");
                q.transform.localRotation = TextFacing;
                q.layer = Layers.Actor;
                _backdrop = q.GetComponent<MeshRenderer>();
                _backdrop.sharedMaterial = _back;
            }
            _backdrop.enabled = pic != null;
            if (pic != null) { _back.SetTexture("_MainTex", pic); _fade = 0f; _holo.Jolt(); }
        }
        Texture _behind;
        Material _back;
        MeshRenderer _backdrop;
        float _fade = 1f;
        void Update()
        {
            if (_back == null || _fade >= 1f) return;
            _fade = Mathf.Min(1f, _fade + Time.deltaTime * 2.5f);
            _back.SetFloat("_Power", _fade);
        }

        /// <summary>Folds up and goes away.</summary>
        public void Shut()
        {
            var all = GetComponentsInChildren<Hologram>();
            if (all.Length == 0) { Destroy(gameObject); return; }
            foreach (var h in all) h.Shut();
        }

        /// <summary>Remove all buttons and content text (title and frame stay).</summary>
        public void Clear()
        {
            _buttons.Clear();
            foreach (Transform c in _content) Destroy(c.gameObject);
        }

        void OnDestroy() { foreach (var m in _pictures.Values) if (m != null) Destroy(m); if (_back != null) Destroy(_back); }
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
        Hologram _holo;
        Mesh _plate;
        float _near, _flash, _shown = -1f;
        static readonly Color[] Four = new Color[4];

        /// <summary>The button somebody points at from further away, and when.</summary>
        public static PokeButton Aimed;
        public static int AimedAt;

        public void Init(string label, Vector2 size, Action onPress, Hologram holo = null)
        {
            _holo = holo;
            if (holo != null) _plate = GetComponent<MeshFilter>().sharedMesh;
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
            _shown = -1f;
            if (_plate == null && _renderer != null) _renderer.sharedMaterial = Palette.Mat(mat);
        }

        /// <summary>Made of light: it lights up when your finger comes near, and blinks when you press it.</summary>
        void Glow()
        {
            float now = _near + _flash * 3f;
            if (Mathf.Abs(now - _shown) < 0.02f) return;
            _shown = now;
            var c = Holo.Tint(_mat);
            float heat = Mathf.Lerp(c.a, Mathf.Max(c.a, 0.55f) + 0.25f, _near);
            c = Color.Lerp(c, Color.white, _flash * 0.8f);
            c.a = Mathf.Lerp(heat, 1f, _flash);
            for (int i = 0; i < 4; i++) Four[i] = c;
            _plate.colors = Four;
            transform.localScale = Vector3.one * (1f + _near * 0.025f - _flash * 0.05f);
        }

        void OnDestroy() { if (_plate != null) Destroy(_plate); }

        /// <summary>Further out in front of the board, so nothing that sticks out of it is in the way.</summary>
        public PokeButton Forward(float by)
        {
            transform.localPosition += Vector3.forward * by;
            if (Text != null) Text.transform.localPosition += Vector3.forward * by;
            return this;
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
            if (_plate != null) { _flash = 1f; _holo.Jolt(); }
            else if (isActiveAndEnabled) StartCoroutine(Flash());
            OnPress?.Invoke();
        }

        void Update()
        {
            _cooldown -= Time.deltaTime;
            var player = Game.Instance != null ? Game.Instance.Player : null;
            if (_plate != null)
            {
                float want = Aimed == this && Time.frameCount - AimedAt < 3 ? 1f : 0f;
                if (want < 1f && player != null && player.InVR) want = Mathf.Max(Nearly(player.LeftHandVisual, player.LeftFist), Nearly(player.RightHandVisual, player.RightFist));
                _near = Mathf.MoveTowards(_near, Interactable ? want : 0f, Time.deltaTime * 8f);
                _flash = Mathf.MoveTowards(_flash, 0f, Time.deltaTime * 6f);
                Glow();
            }
            if (player == null || !player.InVR) { _wasInside = false; return; }
            bool left = Touched(player.LeftHandVisual, player.LeftFist);
            bool right = Touched(player.RightHandVisual, player.RightFist);
            bool inside = left || right;
            if (inside && !_wasInside) Press(left ? XRNode.LeftHand : XRNode.RightHand);
            _wasInside = inside;
        }

        /// <summary>With the end of your first finger, or your knuckles when it's a fist. (Grip closed and trigger open: you're pointing.)</summary>
        bool Touched(Transform hand, bool fist) => Inside(Tip(hand, fist));
        public static Vector3 Tip(Transform hand, bool fist)
        {
            var rig = Game.Instance != null ? Game.Instance.Player : null;
            if (rig != null && rig.InVR)
                foreach (bool left in new[] { true, false })
                    if (hand == (left ? rig.LeftHandVisual : rig.RightHandVisual) && (left ? rig.LeftCurl : rig.RightCurl).Index < 0.5f && rig.Dabs(left)) return rig.Fingertip(left, 0);
            return hand.position + hand.forward * (fist ? 0.045f : 0.1f);
        }

        /// <summary>1 = your finger is on it, 0 = more than a hand away, or beside it.</summary>
        float Nearly(Transform hand, bool fist)
        {
            Vector3 p = transform.InverseTransformPoint(Tip(hand, fist));
            if (Mathf.Abs(p.x) > _size.x * 0.5f || Mathf.Abs(p.y) > _size.y * 0.5f) return 0f;
            return Mathf.Clamp01(1f - Mathf.Abs(p.z) * transform.lossyScale.z / 0.14f);
        }

        bool Inside(Vector3 world)
        {
            // The button mesh is built at real size (unscaled), so local space is metres (times any board scale).
            Vector3 p = transform.InverseTransformPoint(world);
            float hx = _size.x * 0.5f, hy = _size.y * 0.5f;
            float size = Mathf.Max(0.001f, transform.lossyScale.z), slack = 0.03f / size;
            if (size < 0.3f) { hx += 0.008f / size; hy += 0.008f / size; } // the watch is smaller than your finger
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
