using System;
using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// A wheel of cards on a board. The one in the middle comes off the wall towards you, the others lean back beside it.
    /// Poke a card and it rolls to the middle; or wipe the whole row aside with your hand.
    /// </summary>
    public class Flow : MonoBehaviour
    {
        public struct Card { public string Name; public Texture Picture; }

        sealed class One { public Transform At; public PokeButton Button; public bool On = true; }

        const float Side = 2.45f; // cards you see on either side
        readonly List<One> _cards = new List<One>();
        Vector2 _middle, _size;
        Action<int> _pick;
        int _now;
        float _at, _t, _still;
        WorldBoard _board;
        readonly float[] _swipe = new float[2], _since = new float[2];
        readonly bool[] _over = new bool[2];

        public static Flow Create(WorldBoard board, Vector2 middle, Vector2 size, List<Card> cards, int now, Action<int> pick)
        {
            var go = new GameObject("Flow");
            var first = board.ContentLabel("", middle, 0.05f, Color.white);
            go.transform.SetParent(first.transform.parent, false); // with the rest of what's on the board: it goes when that goes
            Destroy(first.gameObject);
            var f = go.AddComponent<Flow>();
            f._board = board;
            f._middle = middle;
            f._size = size;
            f._pick = pick;
            f._now = Mathf.Max(0, now);
            f._at = f._now;
            for (int i = 0; i < cards.Count; i++)
            {
                int k = i;
                PokeButton b;
                var at = board.AddCard(cards[i].Name, cards[i].Picture, size, () => f.Go(k), out b);
                f._cards.Add(new One { At = at, Button = b });
            }
            if (cards.Count > 1)
                foreach (int s in new[] { -1, 1 })
                {
                    int d = s;
                    board.AddButton(s < 0 ? "<" : ">", middle + new Vector2(s * (size.x * 1.58f), 0), new Vector2(0.3f, size.y * 0.7f), () => f.Step(d));
                }
            f.Lay();
            return f;
        }

        int Count => _cards.Count;
        public void Step(int by) => Go(((_now + by) % Count + Count) % Count);

        public void Go(int i)
        {
            if (i == _now) return;
            _now = i;
            _still = 0f;
            _board.Light.Jolt();
            _pick(i);
        }

        /// <summary>How far card i is from the middle; with enough of them it's a ring.</summary>
        float From(int i, float at)
        {
            float k = i - at;
            if (Count > 5) k = Mathf.Repeat(k + Count * 0.5f, Count) - Count * 0.5f;
            return k;
        }

        void Lay()
        {
            for (int i = 0; i < Count; i++)
            {
                float k = From(i, _at), far = Mathf.Abs(k);
                var c = _cards[i];
                bool on = far < Side + 0.4f;
                if (on != c.On) { c.On = on; c.At.gameObject.SetActive(on); }
                if (!on) continue;
                float near = Mathf.Clamp01(1f - far), side = Mathf.Sign(k);
                float x = side * (Mathf.Min(far, 1f) * _size.x * 0.86f + Mathf.Max(0f, far - 1f) * _size.x * 0.42f);
                float size = Mathf.Lerp(0.66f, 1f, near) * Mathf.Clamp01((Side + 0.4f - far) * 2.5f) * Mathf.Lerp(1f, 0.86f, Mathf.Clamp01(far - 1f));
                float bob = near * Mathf.Sin(_t * 1.6f) * 0.012f;
                c.At.localPosition = new Vector3(-(_middle.x + x), _middle.y + bob, 0.1f + 0.2f * near * near - 0.03f * Mathf.Max(0f, far - 1f) + 0.012f * Mathf.Max(0f, 2f - far));
                c.At.localRotation = Quaternion.Euler(0, Mathf.Clamp(k, -1f, 1f) * 20f, 0);
                c.At.localScale = Vector3.one * Mathf.Max(0.01f, size);
                c.Button.SetStyle(near > 0.6f ? "ButtonOn" : "Button");
            }
        }

        void Update()
        {
            _t += Time.deltaTime;
            float to = _at + From(_now, _at);
            _at = Mathf.Lerp(_at, to, 1f - Mathf.Exp(-9f * Time.deltaTime));
            if (Count > 5) _at = Mathf.Repeat(_at, Count);
            Lay();
            _still += Time.deltaTime;
            var g = Game.Instance;
            if (g == null || !g.Player.InVR || Count < 2) return;
            Wipe(0, g.Player.LeftHandVisual);
            Wipe(1, g.Player.RightHandVisual);
        }

        /// <summary>A quick sideways wipe over the row turns the wheel by one.</summary>
        void Wipe(int hand, Transform h)
        {
            Vector3 p = transform.InverseTransformPoint(h.position + h.forward * 0.06f);
            float x = -p.x - _middle.x;
            bool over = p.z > -0.05f && p.z < 0.6f && Mathf.Abs(p.y - _middle.y) < _size.y * 0.55f && Mathf.Abs(x) < _size.x * 1.5f;
            if (!over) { _over[hand] = false; return; }
            if (!_over[hand]) { _over[hand] = true; _swipe[hand] = x; _since[hand] = 0f; return; }
            _since[hand] += Time.deltaTime;
            float d = x - _swipe[hand];
            if (Mathf.Abs(d) > 0.34f && _since[hand] < 0.35f && _still > 0.3f)
            {
                Step(d > 0f ? -1 : 1);
                Sfx.Play(Sfx.Click, h.position, 0.4f);
                _swipe[hand] = x; _since[hand] = 0f;
            }
            else if (_since[hand] > 0.35f) { _swipe[hand] = x; _since[hand] = 0f; }
        }
    }
}
