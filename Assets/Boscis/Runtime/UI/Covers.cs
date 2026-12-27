using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace Boscis
{
    /// <summary>
    /// The big screen's shelf of covers: the one you're about to take stands in front in the light, the rest leans away on both sides, all of it mirrored in the floor.
    /// Poke a cover or point at it and pull the trigger; wipe the row, or push your left stick, and it rolls along.
    /// </summary>
    public class Covers : MonoBehaviour
    {
        public struct Card { public string Name; public Texture Picture; }

        sealed class One { public string Name; public Transform At; public PokeButton Button; public Material Face, Floor; public Texture Picture; public bool On = true; }

        const int Beside = 5; // that many on either side
        static readonly int LightId = Shader.PropertyToID("_Light"), GlowId = Shader.PropertyToID("_Glow"), CropId = Shader.PropertyToID("_Crop"), MainId = Shader.PropertyToID("_MainTex"), KindId = Shader.PropertyToID("_Kind");
        readonly List<One> _cards = new List<One>();
        Material _halo;
        Transform _haloAt;
        Vector2 _middle, _size;
        Action<int> _pick, _take;
        int _now;
        float _at, _t, _still, _stick;
        WorldBoard _board;
        Mesh _quad, _wide;
        readonly float[] _swipe = new float[2], _since = new float[2];
        readonly bool[] _over = new bool[2];

        /// <param name="pick">Another one came to the front.</param>
        /// <param name="take">They pressed the one that was in front already.</param>
        public static Covers Create(WorldBoard board, Vector2 middle, Vector2 size, List<Card> cards, int now, Action<int> pick, Action<int> take)
        {
            var go = new GameObject("Covers");
            var first = board.ContentLabel("", middle, 0.05f, Color.white);
            go.transform.SetParent(first.transform.parent, false); // with the rest of what's on the board: it goes when that goes
            Destroy(first.gameObject);
            var f = go.AddComponent<Covers>();
            f._board = board; f._middle = middle; f._size = size; f._pick = pick; f._take = take;
            f._now = Mathf.Clamp(now, 0, cards.Count - 1);
            f._at = f._now;
            f._quad = Plate(size); f._wide = Plate(size * 1.32f);
            var shader = Resources.Load<Shader>("Shaders/Cover");
            f._halo = new Material(shader) { name = "Halo", renderQueue = 2990 };
            f._halo.SetFloat(KindId, 2f); f._halo.SetFloat(GlowId, 1f); f._halo.SetFloat("_Dst", 1f); f._halo.SetFloat("_ZWrite", 0f);
            f._haloAt = f.Sheet("Halo", go.transform, f._wide, f._halo);
            for (int i = 0; i < cards.Count; i++) f.Add(shader, cards[i], i);
            if (cards.Count > 1)
                foreach (int s in new[] { -1, 1 })
                {
                    int d = s;
                    board.AddButton(s < 0 ? "<" : ">", middle + new Vector2(s * 4.86f, 0), new Vector2(0.42f, 0.9f), () => f.Step(d));
                }
            Shown = f.Count;
            f.Lay();
            return f;
        }

        void Add(Shader shader, Card card, int i)
        {
            var root = new GameObject("Cover_" + card.Name).transform;
            root.SetParent(transform, false);
            var c = new One { Name = card.Name, At = root, Picture = card.Picture };
            c.Face = new Material(shader) { name = "Cover" };
            c.Floor = new Material(shader) { name = "CoverFloor", renderQueue = 2021 };
            c.Floor.SetFloat(KindId, 1f); c.Floor.SetFloat("_Dst", 1f); c.Floor.SetFloat("_ZWrite", 0f);
            foreach (var m in new[] { c.Face, c.Floor })
            {
                if (card.Picture != null) { m.SetTexture(MainId, card.Picture); m.SetFloat(CropId, Mathf.Clamp01(_size.x / _size.y * card.Picture.height / card.Picture.width)); }
            }
            Sheet("Face", root, _quad, c.Face);
            Sheet("Floor", root, _quad, c.Floor).localPosition = new Vector3(0, -_size.y - 0.03f, 0);
            var hit = new GameObject("Cover") { layer = Layers.Actor };
            hit.transform.SetParent(root, false);
            var col = hit.AddComponent<BoxCollider>();
            col.size = new Vector3(_size.x, _size.y, 0.05f);
            col.isTrigger = true;
            c.Button = hit.AddComponent<PokeButton>();
            c.Button.Init(card.Name, _size, () => Go(i));
            c.Button.Text.text = Two(card.Name);
            int wide = 1;
            foreach (var line in c.Button.Text.text.Split('\n')) wide = Mathf.Max(wide, line.Length);
            c.Button.Text.characterSize = Mathf.Min(0.2f, _size.x * 0.86f / (Mathf.Max(6, wide) * 0.56f)) / 6.4f * 1.12f;
            c.Button.Text.anchor = TextAnchor.LowerCenter;
            c.Button.Text.lineSpacing = 0.85f;
            c.Button.Text.transform.localPosition = new Vector3(0, -_size.y * 0.5f + 0.10f, 0.02f);
            _cards.Add(c);
        }

        /// <summary>A long name goes on two lines.</summary>
        static string Two(string name)
        {
            if (name.Length < 12) return name;
            int best = -1;
            for (int i = 0; i < name.Length; i++) if (name[i] == ' ' && (best < 0 || Mathf.Abs(i - name.Length / 2) < Mathf.Abs(best - name.Length / 2))) best = i;
            return best < 0 ? name : name.Substring(0, best) + "\n" + name.Substring(best + 1);
        }

        Transform Sheet(string name, Transform parent, Mesh mesh, Material mat)
        {
            var go = new GameObject(name) { layer = Layers.Actor };
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go.transform;
        }

        /// <summary>Facing +z, like everything on a board: its left is at +x.</summary>
        static Mesh Plate(Vector2 s)
        {
            float x = s.x * 0.5f, y = s.y * 0.5f;
            return new Mesh
            {
                name = "Cover", vertices = new[] { new Vector3(x, -y, 0), new Vector3(-x, -y, 0), new Vector3(-x, y, 0), new Vector3(x, y, 0) },
                uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) }, uv2 = new[] { s, s, s, s }, triangles = new[] { 0, 2, 1, 0, 3, 2 },
            };
        }

        /// <summary>For the playtest: how many there are to choose from.</summary>
        public static int Shown;
        public static string Front = "";
        int Count => _cards.Count;
        bool Ring => Count > Beside * 2 + 1;
        public void Step(int by) { int i = _now + by; Turn(Ring ? (i % Count + Count) % Count : Mathf.Clamp(i, 0, Count - 1)); }

        void Go(int i) { if (i == _now) { if (_take != null) _take(i); } else Turn(i); }

        void Turn(int i)
        {
            if (i == _now) return;
            _now = i;
            _still = 0f;
            Sfx.Play(Sfx.Click, transform.TransformPoint(new Vector3(-_middle.x, _middle.y, 0.5f)), 0.35f);
            _pick(i);
        }

        /// <summary>How far card i is from the middle; with enough of them it's a ring.</summary>
        float From(int i, float at)
        {
            float k = i - at;
            if (Ring) k = Mathf.Repeat(k + Count * 0.5f, Count) - Count * 0.5f;
            return k;
        }

        void Lay()
        {
            for (int i = 0; i < Count; i++)
            {
                float k = From(i, _at), far = Mathf.Abs(k), side = Mathf.Sign(k);
                var c = _cards[i];
                bool on = far < Beside + 0.5f;
                if (on != c.On) { c.On = on; c.At.gameObject.SetActive(on); }
                if (!on) continue;
                float near = Mathf.Clamp01(1f - far), out_ = Mathf.Clamp01((Beside + 0.5f - far) * 2f);
                near = near * near * (3f - 2f * near);
                float x = side * (Mathf.Min(far, 1f) * _size.x * 0.90f + Mathf.Max(0f, far - 1f) * _size.x * 0.43f);
                float bob = near * Mathf.Sin(_t * 1.5f) * 0.012f;
                c.At.localPosition = new Vector3(-(_middle.x + x), _middle.y + bob - (1f - near) * _size.y * 0.06f, Mathf.Lerp(0.50f - 0.02f * Mathf.Max(0f, far - 1f), 0.82f, near));
                c.At.localRotation = Quaternion.Euler(0, Mathf.Clamp(k, -1f, 1f) * 37f, 0);
                c.At.localScale = Vector3.one * Mathf.Max(0.01f, Mathf.Lerp(0.86f, 1f, near) * Mathf.Lerp(0.8f, 1f, out_));
                float light = Mathf.Lerp(Mathf.Lerp(0.62f, 0.34f, Mathf.Clamp01((far - 1f) / (Beside - 1f))), 1.08f, near) * out_;
                c.Face.SetFloat(LightId, light); c.Floor.SetFloat(LightId, light);
                c.Face.SetFloat(GlowId, near); c.Floor.SetFloat(GlowId, near * 0.7f);
                // Its name only where you can read it.
                c.Button.Text.color = new Color(1f, 1f, 1f, Mathf.Clamp01(1.5f - far * 0.7f));
                if (far < 0.5f) { _haloAt.localPosition = c.At.localPosition - Vector3.forward * 0.04f; _halo.SetFloat(GlowId, near); }
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _t += dt;
            Front = _now >= 0 && _now < Count ? _cards[_now].Name : "";
            float to = _at + From(_now, _at);
            _at = Mathf.Lerp(_at, to, 1f - Mathf.Exp(-8f * dt));
            if (Ring) _at = Mathf.Repeat(_at, Count);
            Lay();
            _still += dt;
            var g = Game.Instance;
            if (g == null || g.Player == null || !g.Player.InVR || Count < 2) return;
            Wipe(0, g.Player.LeftHandVisual);
            Wipe(1, g.Player.RightHandVisual);
            // Standing in front of it: the left stick rolls it along.
            Vector3 head = transform.InverseTransformPoint(g.Player.HeadPosition);
            float push = head.z > 0f && head.z < 8f && Mathf.Abs(head.x) < 6f && !WristMenu.IsOpen && Vector3.Dot(g.Player.Camera.transform.forward, -transform.forward) > 0.5f ? XRInputs.Stick(XRNode.LeftHand).x : 0f;
            _stick -= dt;
            if (Mathf.Abs(push) < 0.4f) _stick = 0f;
            else if (_stick <= 0f) { _stick = _stick < -0.02f ? 0.3f : 0.3f; Step(push > 0f ? 1 : -1); XRInputs.Buzz(XRNode.LeftHand, 0.2f, 0.03f); }
        }

        /// <summary>A quick sideways wipe over the row turns the wheel by one.</summary>
        void Wipe(int hand, Transform h)
        {
            Vector3 p = transform.InverseTransformPoint(h.position + h.forward * 0.06f);
            float x = -p.x - _middle.x;
            bool over = p.z > 0.2f && p.z < 1.3f && Mathf.Abs(p.y - _middle.y) < _size.y * 0.55f && Mathf.Abs(x) < 4.4f;
            if (!over) { _over[hand] = false; return; }
            if (!_over[hand]) { _over[hand] = true; _swipe[hand] = x; _since[hand] = 0f; return; }
            _since[hand] += Time.deltaTime;
            float d = x - _swipe[hand];
            if (Mathf.Abs(d) > 0.34f && _since[hand] < 0.35f && _still > 0.25f) { Step(d > 0f ? -1 : 1); _swipe[hand] = x; _since[hand] = 0f; }
            else if (_since[hand] > 0.35f) { _swipe[hand] = x; _since[hand] = 0f; }
        }

        void OnDestroy()
        {
            foreach (var c in _cards) { Destroy(c.Face); Destroy(c.Floor); }
            Destroy(_halo); Destroy(_quad); Destroy(_wide);
        }
    }
}
