using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>What you see of Siege through the walls: the letters over the bombs, and where the hostage is once somebody has found them.</summary>
    public class SiegeView : MonoBehaviour
    {
        RoundInfo _info;
        readonly Dictionary<int, TextMesh> _signs = new Dictionary<int, TextMesh>();
        readonly List<int> _old = new List<int>();
        float _next;

        void Start() => WoodWall.Arrive();
        public void Hear(RoundInfo r) => _info = r;

        void LateUpdate()
        {
            var g = Game.Instance;
            if (_info == null || g == null) return;
            _next -= Time.deltaTime;
            if (_next <= 0f) { _next = 0.2f; Look(g); }
            Knock(g);
            foreach (var kv in _signs)
            {
                if (kv.Value == null) continue;
                Vector3 at;
                if (!Where(g, kv.Key, out at)) continue;
                kv.Value.transform.position = at;
                kv.Value.transform.localScale = Vector3.one * Mathf.Max(0.8f, (at - g.Player.HeadPosition).magnitude * 0.09f);
            }
        }

        Vector3 _wasL, _wasR;
        float _knock;

        /// <summary>A defender's hand hits a gap in the boards: up goes a board.</summary>
        void Knock(Game g)
        {
            _knock -= Time.deltaTime;
            var me = g.InfoOf(g.MyId);
            var rig = g.Player;
            if (!me.HasValue || me.Value.Team != SiegeMode.Defenders || rig.Dead || _info.Stage == SiegeMode.Between) { _wasL = _wasR = Vector3.zero; return; }
            foreach (bool left in new[] { true, false })
            {
                var hand = left ? rig.LeftHandVisual : rig.RightHandVisual;
                if (hand == null) continue;
                Vector3 now = hand.position, was = left ? _wasL : _wasR;
                if (left) _wasL = now; else _wasR = now;
                int wall, piece;
                if (_knock > 0f || was == Vector3.zero || (now - was).magnitude / Mathf.Max(0.002f, Time.deltaTime) < 0.7f || !WoodWall.Gap(now, 0.13f, out wall, out piece)) continue;
                _knock = 0.14f;
                XRInputs.Buzz(Digits.Node(left), 0.6f, 0.05f);
                g.Do(new NetAct { Kind = ActKind.Smash, A = wall, B = 2, F = piece });
            }
        }

        static bool Where(Game g, int id, out Vector3 at)
        {
            var t = NetThing.Get(id);
            at = Vector3.zero;
            if (t == null) return false;
            at = t.Kind == NetThing.Item ? t.transform.position + Vector3.up * 1.05f : t.Avatar != null ? t.Avatar.Body.position + Vector3.up * 0.62f : t.transform.position + Vector3.up * 1.3f;
            return true;
        }

        void Look(Game g)
        {
            var me = g.InfoOf(g.MyId);
            bool on = _info.Phase == RoundPhase.Playing && _info.Stage != SiegeMode.Between && _info.Extra != SiegeMode.Voting;
            _old.Clear();
            foreach (var id in _signs.Keys) _old.Add(id);
            if (on)
            {
                if (_info.Extra == SiegeMode.Bomb)
                {
                    foreach (var t in NetThing.All.Values)
                    {
                        if (t == null || t.Kind != NetThing.Item || t.Variant != StoryItem.BombA && t.Variant != StoryItem.BombB) continue;
                        Sign(t.Id, (t.Variant == StoryItem.BombA ? "A" : "B") + (_info.Hazard > 0.02f ? "\n" + Mathf.RoundToInt(_info.Hazard * 100f) + "%" : ""), new Color(1f, 0.75f, 0.2f));
                    }
                }
                else foreach (var a in _info.Actors)
                {
                    if (a.Team != SiegeMode.Held) continue;
                    bool known = (a.Flags & ActorFlags.Seeker) != 0 || me.HasValue && me.Value.Team == SiegeMode.Defenders;
                    if (known) Sign(a.Id, "HOSTAGE", new Color(1f, 0.92f, 0.4f));
                }
            }
            foreach (var id in _old) { if (_signs[id] != null) Destroy(_signs[id].gameObject); _signs.Remove(id); }
        }

        void Sign(int id, string text, Color colour)
        {
            _old.Remove(id);
            TextMesh t;
            if (!_signs.TryGetValue(id, out t) || t == null)
            {
                t = Make.Text(transform, text, Vector3.zero, 0.3f, colour);
                Make.AlwaysOnTop(t);
                t.gameObject.AddComponent<FaceCamera>();
                _signs[id] = t;
            }
            if (t.text != text) t.text = text;
        }
    }
}

namespace Boscis
{
    /// <summary>The lamp on a bomb: blinks red, and stays green once it's off.</summary>
    public class RaidLamp : MonoBehaviour
    {
        Renderer _lamp;
        string _was = "";

        void Update()
        {
            if (_lamp == null) { var t = Make.Find(transform, "Light_Lamp"); if (t == null) return; _lamp = t.GetComponent<Renderer>(); }
            var thing = GetComponent<NetThing>();
            string now = thing != null && thing.Variant == StoryItem.BombOff ? "NeonGreen" : Time.time % 1f < 0.5f ? "NeonRed" : "Black";
            if (now == _was) return;
            _was = now;
            _lamp.sharedMaterial = Palette.Mat(now);
        }
    }
}
