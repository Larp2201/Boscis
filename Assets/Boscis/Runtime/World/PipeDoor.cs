using UnityEngine;
using UnityEngine.XR;
using Boscis.Core;

namespace Boscis
{
    public static class DoorState { public const int Open = 0, Shut = 1, Locked = 2, Shake = 3, Burst = 4; }

    /// <summary>
    /// A steel door in Pipe Dreams with a wheel on both sides. Hit the wheel inside the room: it slams and locks. Hit it again: it opens. From the outside it only shuts,
    /// and when somebody locked it the wheel doesn't give.
    /// </summary>
    public class PipeDoor : MonoBehaviour
    {
        public int Id { get; private set; }
        public int State { get; private set; }
        /// <summary>How long somebody has been standing against it.</summary>
        public float Tried;
        public Vector3 Middle { get; private set; }
        public Vector3 In { get; private set; }

        Transform _wheel, _bolts, _leaf;
        BoxCollider _block;
        GameObject _shown;
        float _open = 1f, _speed, _wait, _shake, _turn, _bolted, _far;
        bool _was;
        Quaternion _shut;

        public static PipeDoor Hang(Transform parent, PipesMap.Leaf l)
        {
            var go = new GameObject("PipeDoor");
            go.transform.SetParent(parent, false);
            Vector3 along = Vector3.Cross(Vector3.up, l.In);
            go.transform.localPosition = l.At - along * (l.Wide * 0.5f + 0.02f) + l.In * 0.225f;
            go.transform.localRotation = Quaternion.LookRotation(l.In, Vector3.up);
            var d = go.AddComponent<PipeDoor>();
            d.Id = l.Id;
            d.In = l.In;
            d.Middle = go.transform.parent.TransformPoint(l.At + Vector3.up * 1f);
            d.Build();
            return d;
        }

        void Build()
        {
            var turn = new GameObject("Leaf").transform;
            turn.SetParent(transform, false);
            _leaf = turn;
            var model = Make.Model("PipeDoor", turn);
            _shown = model;
            if (model != null) { _wheel = Make.Find(model.transform, "Red_Wheel"); _bolts = Make.Find(model.transform, "PipeSteel_Bolts"); }
            // It only stops you when it's shut: standing open it isn't in anybody's way.
            _block = turn.gameObject.AddComponent<BoxCollider>();
            _block.center = new Vector3(0.63f, 1.02f, 0f);
            _block.size = new Vector3(1.26f, 2.04f, 0.09f);
            _block.enabled = false;
            // For the tests: something to click.
            var knob = new GameObject("Knob") { layer = Layers.Actor };
            knob.transform.SetParent(turn, false);
            knob.transform.localPosition = new Vector3(0.63f, 1.05f, 0);
            var box = knob.AddComponent<BoxCollider>();
            box.size = new Vector3(0.42f, 0.42f, 0.4f);
            box.isTrigger = true;
            var b = knob.AddComponent<PokeButton>();
            b.enabled = false;
            b.OnPress = Touched;
            GameMap.Unseen(gameObject);
            Pose_();
        }

        /// <summary>Everybody sees a door move; whoever touches it says so.</summary>
        public static void Ask(int id, int state) => Game.Instance.Emit(new NetAct { Kind = ActKind.Fx, A = 52, B = id, F = state });

        public static void Take(NetAct a) { var m = Game.Instance.Map as PipesMap; if (m != null) m.SetDoor(a.B, Mathf.RoundToInt(a.F)); }

        public void Set(int state)
        {
            Vector3 at = Middle;
            if (state == DoorState.Shake) { _shake = 0.35f; Sfx.Play(Sfx.Bang, at, 1f); return; }
            if (state == DoorState.Burst)
            {
                // Kicked in: it hangs open, and nobody locks it again this round.
                Broken = true;
                Bursts++;
                State = DoorState.Open;
                Tried = 0f;
                _speed = 14f;
                Sfx.Play(Sfx.Bang, at, 1f); Sfx.Play(Sfx.Boom, at, 0.6f);
                Gore.Dust(at, -In * -2f, 30);
                Fx.Shake(at, 8f);
                return;
            }
            if (state == State || Broken) return;
            Sfx.Play(state == DoorState.Open ? Sfx.Creak : Sfx.Slam, at, state == DoorState.Open ? 0.5f : 0.8f);
            if (state == DoorState.Locked) Sfx.Play(Sfx.Bell, at, 0.12f);
            State = state;
            Tried = 0f;
        }

        /// <summary>For the playtest.</summary>
        public static int Bursts;
        public bool Broken { get; private set; }
        public Vector3 Wheel => _leaf.TransformPoint(new Vector3(0.63f, 1.05f, 0));

        void Touched()
        {
            if (_wait > 0f || Game.Instance.Player.Dead) return;
            _wait = 0.7f;
            bool inside = Vector3.Dot(Game.Instance.Player.HeadPosition - Middle, In) > 0.1f;
            if (Broken) { _shake = 0.2f; Sfx.Play(Sfx.Knock, Middle, 0.6f); return; }
            if (State == DoorState.Locked && !inside) { Sonar.Made(Middle, 1.6f); _shake = 0.2f; Sfx.Play(Sfx.Knock, Middle, 0.8f); return; }
            Ask(Id, State != DoorState.Open ? DoorState.Open : inside ? DoorState.Locked : DoorState.Shut);
        }

        void Update()
        {
            var g = Game.Instance;
            if (g == null || g.Player == null) return;
            float dt = Time.deltaTime;
            _wait -= dt;
            _far -= dt;
            if (_far <= 0f)
            {
                _far = 0.3f + Random.value * 0.2f;
                bool near = (g.Player.HeadPosition - Middle).sqrMagnitude < 23f * 23f;
                if (_shown != null && _shown.activeSelf != near) _shown.SetActive(near);
            }
            if (g.Player.InVR && _wheel != null)
            {
                Vector3 c = _leaf.TransformPoint(new Vector3(0.63f, 1.05f, 0));
                bool now = false;
                for (int i = 0; i < 2; i++)
                {
                    var hand = i == 0 ? g.Player.LeftHandVisual : g.Player.RightHandVisual;
                    if ((hand.position - c).sqrMagnitude > 0.29f * 0.29f) continue;
                    now = true;
                    if (!_was && _wait <= 0f) XRInputs.Buzz(i == 0 ? XRNode.LeftHand : XRNode.RightHand, 0.8f, 0.12f);
                }
                if (now && !_was) Touched();
                _was = now;
            }
            float to = State == DoorState.Open ? 1f : 0f, bolt = State == DoorState.Locked ? 1f : 0f;
            _shake -= dt;
            if (Mathf.Abs(_open - to) < 0.001f && Mathf.Abs(_bolted - bolt) < 0.001f && _shake < -0.1f) return;
            _open = Mathf.SmoothDamp(_open, to, ref _speed, to > 0f ? 0.22f : 0.09f);
            if (Mathf.Abs(_open - to) < 0.004f) _open = to;
            _bolted = Mathf.MoveTowards(_bolted, _open < 0.1f ? bolt : 0f, dt * 3.5f);
            Pose_();
            // It never shuts on somebody: whoever's in the way gets pushed into the room by the wall that's suddenly there.
            bool shut = _open < 0.04f;
            if (_block.enabled != shut) _block.enabled = shut;
        }

        void Pose_()
        {
            float rattle = _shake > 0f ? Mathf.Sin(Time.time * 75f) * 1.3f * _shake / 0.35f : 0f;
            _leaf.localRotation = Quaternion.Euler(0, -104f * _open + rattle, 0);
            if (_wheel != null) _wheel.localRotation = Quaternion.Euler(0, 0, _bolted * 280f) ;
            if (_bolts != null) _bolts.localPosition = new Vector3(Mathf.Lerp(-0.09f, 0f, _bolted), 0, 0);
        }
    }

    /// <summary>Long fingers round a corner, at the edge of what you can see. Look at them and they're gone.</summary>
    public class PeekHand : MonoBehaviour
    {
        /// <summary>For the playtest.</summary>
        public static int Shown;
        float _t, _left, _gone = -1f;
        Vector3 _at, _from, _seen;

        public static void Show(Vector3 corner, Vector3 seen, Vector3 from, float seconds)
        {
            var go = new GameObject("PeekHand");
            go.transform.SetParent(GameMap.Loose, false);
            go.transform.rotation = Quaternion.LookRotation(seen, Vector3.up);
            if (Make.Model("WireHand", go.transform) == null) { Destroy(go); return; }
            // It's a left hand or a right hand, depending on the side it comes from.
            if (Vector3.Dot(go.transform.right, from) > 0f) go.transform.localScale = new Vector3(-1f, 1f, 1f);
            var h = go.AddComponent<PeekHand>();
            h._at = corner; h._from = from; h._seen = seen; h._left = seconds;
            h.Update();
            Shown++;
        }

        void Update()
        {
            _t += Time.deltaTime;
            var head = Game.Instance.Player.Camera.transform;
            Vector3 to = _at - head.position;
            bool caught = Vector3.Dot(to.normalized, head.forward) > 0.93f && _t > 0.15f || to.sqrMagnitude < 1.3f;
            if (_gone < 0f && (caught || _t > _left)) { _gone = 0f; if (caught) Sfx.Play(Sfx.Swish, _at, 0.35f); }
            if (_gone >= 0f) _gone += Time.deltaTime;
            // Finger by finger round the edge, and back in a blink.
            float k = Mathf.SmoothStep(0f, 1f, _t / 1.3f);
            if (_gone >= 0f) k *= 1f - Mathf.Clamp01(_gone / 0.13f);
            transform.position = _at + _from * (0.42f * (1f - k)) - _seen * (0.10f * (1f - k)) + _seen * 0.012f + Vector3.up * (Mathf.Sin(_t * 2.1f) * 0.006f);
            if (_gone > 0.15f) Destroy(gameObject);
        }
    }
}
