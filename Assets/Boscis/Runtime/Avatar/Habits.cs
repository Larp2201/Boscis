using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// The little things that make a bot's monkey somebody instead of a puppet, on every machine: it mutters to itself, yells when it
    /// starts to show off, and has something in its hands when it eats or juggles.
    /// </summary>
    public sealed class Habits
    {
        readonly MonkeyAvatar _m;
        readonly Transform _feet;
        Gesture _was;
        float _say, _chew, _t;
        GameObject _snack;
        Transform[] _balls;

        public Habits(MonkeyAvatar m, Transform feet) { _m = m; _feet = feet; _say = Random.Range(3f, 25f); }

        /// <summary><paramref name="quiet"/>: not now (hiding, dead, scared out of its mind).</summary>
        public void Tick(Gesture act, bool quiet)
        {
            float dt = Time.deltaTime;
            _t += dt;
            if (act != _was)
            {
                _was = act;
                _t = 0f;
                Hold(act);
                if (!quiet && (act == Gesture.Wave || act == Gesture.Cheer || act == Gesture.ChestBeat || act == Gesture.Dance && Random.value < 0.5f)) { Say(0.9f); _say = Random.Range(8f, 25f); }
            }
            if (_balls != null) Juggle();
            if (quiet) return;
            Vector3 cam = Game.Instance.Player.HeadPosition;
            if ((cam - _m.Body.position).sqrMagnitude > 18f * 18f) return;
            _chew -= dt;
            if (act == Gesture.Eat && _chew <= 0f && Mathf.Sin(_t * 1.7f) * 1.6f + 0.4f > 0.9f) { _chew = 2.4f; Sfx.Play(Sfx.Munch, _m.Body.position, 0.5f); }
            if (act == Gesture.Sleep && _chew <= 0f) { _chew = 3.9f; Sfx.Play(Sfx.Snore, _m.Body.position, 0.4f); }
            _say -= dt;
            if (_say > 0f) return;
            _say = Random.Range(12f, 34f);
            if (act != Gesture.Sleep) Say(0.55f);
        }

        void Say(float loud) => Sfx.Play(Sfx.Monkey, _m.Body.position, loud);

        void Hold(Gesture act)
        {
            if (_snack != null) Object.Destroy(_snack);
            _snack = null;
            if (_balls != null) foreach (var b in _balls) if (b != null) Object.Destroy(b.gameObject);
            _balls = null;
            if (act == Gesture.Eat && _m.Has(BodyPart.RightHand))
            {
                _snack = new GameObject("Snack");
                _snack.transform.SetParent(_m.RightHand, false);
                _snack.transform.localPosition = Fist.Palm;
                _snack.transform.localRotation = Fist.Stick(Quaternion.identity, false);
                Make.Model("Banana", _snack.transform);
                Layers.SetRecursive(_snack, Layers.Actor);
            }
            if (act != Gesture.Juggle || _m.Arms < 2) return;
            _balls = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                var b = Make.Shape(PrimitiveType.Sphere, _feet, "Orange", Vector3.up * 0.5f, Vector3.one * 0.085f, i == 0 ? "Orange" : i == 1 ? "Yellow" : "Red");
                b.layer = Layers.Actor;
                _balls[i] = b.transform;
            }
        }

        /// <summary>Hand to hand, over the top, in time with the arms (Acting: 10 radians a second).</summary>
        void Juggle()
        {
            const float round = 2f * Mathf.PI / 10f; // every hand throws once in this time
            for (int i = 0; i < 3; i++)
            {
                if (_balls[i] == null) return;
                float k = _t / (round * 1.5f) + i / 3f;
                bool over = Mathf.FloorToInt(k) % 2 == 0;
                k %= 1f;
                float x = Mathf.Lerp(-0.17f, 0.17f, over ? k : 1f - k);
                _balls[i].localPosition = new Vector3(x, 0.47f + 4f * k * (1f - k) * 0.52f, 0.36f);
            }
        }

        public void Drop() { if (_was != Gesture.None) { _was = Gesture.None; Hold(Gesture.None); } }
    }
}
