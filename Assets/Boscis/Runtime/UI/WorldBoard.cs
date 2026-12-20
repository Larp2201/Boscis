using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace Boscis
{
    /// <summary>
    /// A board on a wall with text and buttons you press by poking them with a hand.
    /// Local space: +Z is the front (towards the player), x right, y up, metres.
    /// </summary>
    public class WorldBoard : MonoBehaviour
    {
        static readonly Quaternion TextFacing = Quaternion.Euler(0, 180f, 0);
        readonly List<PokeButton> _buttons = new List<PokeButton>();
        Transform _content;
        public Vector2 Size { get; private set; }

        public static WorldBoard Create(Pose spot, Vector2 size, string title)
        {
            var go = new GameObject("Board_" + title);
            go.transform.SetPositionAndRotation(spot.position, spot.rotation);
            var b = go.AddComponent<WorldBoard>();
            b.Size = size;
            // Backing you can lean on / climb (part of the world).
            var back = Make.Box(go.transform, "Backing", new Vector3(0, 0, 0.03f), new Vector3(size.x, size.y, 0.06f), "Board");
            back.layer = Layers.World;
            Make.Box(go.transform, "Frame", new Vector3(0, size.y / 2 + 0.03f, 0.05f), new Vector3(size.x + 0.06f, 0.06f, 0.1f), "Trim");
            Make.Box(go.transform, "Frame", new Vector3(0, -size.y / 2 - 0.03f, 0.05f), new Vector3(size.x + 0.06f, 0.06f, 0.1f), "Trim");
            b.Label(title, new Vector2(0, size.y / 2 - 0.12f), 0.11f, new Color(1f, 0.85f, 0.3f));
            b._content = new GameObject("Content").transform;
            b._content.SetParent(go.transform, false);
            return b;
        }

        public TextMesh Label(string text, Vector2 pos, float size, Color color, Transform parent = null)
        {
            var t = Make.Text(parent != null ? parent : transform, text, new Vector3(pos.x, pos.y, 0.065f), size, color);
            t.transform.localRotation = TextFacing;
            return t;
        }

        public TextMesh ContentLabel(string text, Vector2 pos, float size, Color color) => Label(text, pos, size, color, _content);

        public PokeButton AddButton(string label, Vector2 pos, Vector2 size, Action onPress)
        {
            var go = Make.Box(_content, "Button", new Vector3(pos.x, pos.y, 0.085f), new Vector3(size.x, size.y, 0.05f), "Button", 0f, false);
            go.layer = Layers.Actor;
            var btn = go.AddComponent<PokeButton>();
            btn.Init(this, label, size, onPress);
            _buttons.Add(btn);
            return btn;
        }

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
        bool _wasInside;
        string _mat = "Button";

        public void Init(WorldBoard board, string label, Vector2 size, Action onPress)
        {
            OnPress = onPress;
            _renderer = GetComponent<Renderer>();
            Text = Make.Text(transform.parent, label, transform.localPosition + new Vector3(0, 0, 0.03f),
                             Mathf.Min(0.07f, size.y * 0.5f), Color.white);
            Text.transform.localRotation = Quaternion.Euler(0, 180f, 0);
        }

        public void SetStyle(string mat)
        {
            _mat = mat;
            if (_renderer != null) _renderer.sharedMaterial = Palette.Mat(mat);
        }

        public void SetLabel(string label) { if (Text != null) Text.text = label; }

        void Update()
        {
            _cooldown -= Time.deltaTime;
            var player = Game.Instance != null ? Game.Instance.Player : null;
            if (player == null) return;
            bool left = Inside(player.LeftHandVisual.position);
            bool right = Inside(player.RightHandVisual.position);
            bool inside = left || right;
            if (inside && !_wasInside && _cooldown <= 0f && Interactable)
            {
                _cooldown = 0.35f;
                XRInputs.Buzz(left ? XRNode.LeftHand : XRNode.RightHand, 0.5f, 0.05f);
                StartCoroutine(Flash());
                OnPress?.Invoke();
            }
            _wasInside = inside;
        }

        bool Inside(Vector3 world)
        {
            // In the button's own (scaled) space the cube is -0.5..0.5. Allow a little slack in depth for the hand.
            Vector3 p = transform.InverseTransformPoint(world);
            float depthSlack = 0.08f / Mathf.Max(0.001f, transform.lossyScale.z);
            return Mathf.Abs(p.x) <= 0.5f && Mathf.Abs(p.y) <= 0.5f && p.z >= -0.5f - depthSlack && p.z <= 0.5f + depthSlack;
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
