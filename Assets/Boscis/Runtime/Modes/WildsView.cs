using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.XR;
using Boscis.Core;

namespace Boscis
{
    /// <summary>The Wilds as you see them: what's been chopped, what's been built, the bench with everything you can make, the gate, and your own hands at work.</summary>
    public class WildsView : MonoBehaviour
    {
        static Game G => Game.Instance;
        static WildsView _me;
        sealed class Piece { public Transform Root; public int What; public bool Seen; }
        readonly Dictionary<int, Piece> _pieces = new Dictionary<int, Piece>();
        readonly HashSet<int> _gone = new HashSet<int>();
        readonly HashSet<string> _made = new HashSet<string>();
        readonly int[] _have = new int[8];
        readonly Dictionary<int, float> _shake = new Dictionary<int, float>();
        readonly Vector3[] _was = new Vector3[2];
        bool _night, _lit, _first = true, _xWas, _aWas;
        int _best = -1, _build = -1;
        float _rest, _put;
        string _shown = "";
        WorldBoard _board;
        TextMesh _bag;
        Transform _ghost, _pick;
        int _ghostIs = -1, _pickIs = -1;
        readonly Transform[] _doors = new Transform[2];
        static readonly string[] Picks = { "", "PickWood", "PickWood", "PickIron", "PickCrystal" };
        static readonly int GlowId = Shader.PropertyToID("_Glow"), OpenId = Shader.PropertyToID("_Open");
        public static int Hits, Cuts;
        public static string Report => _me == null ? "-" : $"{Hits},{_me._pieces.Count},{_me._build},{(_me._lit ? 1 : 0)}";
        static WildsMap Map => WildsMap.Now;

        void Awake() { _me = this; Hits = Cuts = 0; }
        void OnDestroy() { if (_me == this) _me = null; if (_pick != null) Destroy(_pick.gameObject); }

        void Start()
        {
            if (Map == null) return;
            _board = WorldBoard.Create(new Pose(Map.Bench + new Vector3(0, 1.95f, 0.45f), Quaternion.Euler(0, 180f, 0)), new Vector2(2.5f, 1.55f), "WHAT YOU CAN MAKE", false, transform);
            Board();
        }

        static float N(string[] p, int i) { float f; return i < p.Length && float.TryParse(p[i], NumberStyles.Float, CultureInfo.InvariantCulture, out f) ? f : 0f; }

        public void Hear(RoundInfo r)
        {
            if (Map == null) return;
            foreach (var p in _pieces.Values) p.Seen = false;
            foreach (var o in r.Options)
            {
                if (!o.StartsWith("stat-")) continue;
                var p = o.Split(' ');
                if (p[0] == "stat-wild")
                {
                    bool night = N(p, 1) > 0.5f;
                    if (night != _night || _first) { _first = false; _night = night; G.Map.Lights.Set(night ? 0.16f : 1f, 1f, false, false); }
                    _best = (int)N(p, 3);
                    if (N(p, 4) > 0.5f && !_lit) Light();
                    for (int i = 0; i < 8; i++) _have[i] = (int)N(p, 5 + i);
                }
                else if (p[0] == "stat-made") { _made.Clear(); for (int i = 1; i < p.Length; i++) _made.Add(p[i]); }
                else if (p[0] == "stat-gone")
                {
                    _gone.Clear();
                    for (int i = 1; i < p.Length; i++) { int id; if (int.TryParse(p[i], out id)) _gone.Add(id); }
                    foreach (var n in Map.Nodes) { bool on = !_gone.Contains(n.Id); if (n.Go != null && n.Go.gameObject.activeSelf != on) { n.Go.gameObject.SetActive(on); if (!on) Fall(n); } }
                }
                else if (p[0] == "stat-piece") See((int)N(p, 1), (int)N(p, 2), new Vector3(N(p, 3), N(p, 4), N(p, 5)), N(p, 6));
            }
            foreach (int k in _pieces.Where(x => !x.Value.Seen).Select(x => x.Key).ToList()) { Gore.Dust(_pieces[k].Root.position + Vector3.up, Vector3.up, 14); Destroy(_pieces[k].Root.gameObject); _pieces.Remove(k); }
            Board();
        }

        void See(int id, int what, Vector3 at, float yaw)
        {
            Piece p;
            if (!_pieces.TryGetValue(id, out p))
            {
                p = new Piece { What = what, Root = Shape(what, false) };
                p.Root.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
                _pieces[id] = p;
                Gore.Dust(at, Vector3.up, 6);
            }
            p.Seen = true;
        }

        Transform Shape(int what, bool ghost)
        {
            string name = Wilds.Pieces[Mathf.Clamp(what, 0, Wilds.Pieces.Length - 1)];
            var t = new GameObject("Built " + name).transform;
            t.SetParent(transform, false);
            Make.Model("Build" + name, t);
            if (ghost)
            {
                var m = Palette.Tinted("Zone", new Color(0.45f, 1f, 0.6f, 0.45f));
                foreach (var r in t.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(_ => m).ToArray();
                Layers.SetRecursive(t.gameObject, Layers.Player);
                return t;
            }
            Layers.SetRecursive(t.gameObject, Layers.World);
            if (what == 0) Solid(t, new Vector3(0, 1.14f, 0), new Vector3(2f, 2.28f, 0.26f), true);
            else if (what == 1) { foreach (int s in new[] { -1, 1 }) Solid(t, new Vector3(s * 0.79f, 1.14f, 0), new Vector3(0.42f, 2.28f, 0.28f), true); Solid(t, new Vector3(0, 2.05f, 0), new Vector3(2f, 0.45f, 0.28f), false); }
            else if (what == 2) Solid(t, new Vector3(0, 0.08f, 0), new Vector3(2f, 0.16f, 2f), false);
            else if (what == 3) Solid(t, new Vector3(0, 0.66f, 0), new Vector3(2.05f, 0.14f, 2.4f), false, Quaternion.Euler(29.8f, 0, 0));
            else if (what == 4) Solid(t, new Vector3(0, 1.08f, 0), new Vector3(1.9f, 0.14f, 3.1f), false, Quaternion.Euler(45f, 0, 0));
            else
            {
                Solid(t, new Vector3(0, 0.7f, 0), new Vector3(0.12f, 1.4f, 0.12f), false);
                var l = new GameObject("Light").AddComponent<Light>();
                l.transform.SetParent(t, false); l.transform.localPosition = new Vector3(0, 1.7f, 0);
                l.type = LightType.Point; l.range = 8f; l.intensity = 1.5f; l.color = new Color(1f, 0.66f, 0.3f);
            }
            return t;
        }

        static void Solid(Transform on, Vector3 at, Vector3 size, bool stops, Quaternion? turn = null)
        {
            var g = new GameObject("Solid") { layer = Layers.World }.transform;
            g.SetParent(on, false);
            g.localPosition = at; g.localRotation = turn ?? Quaternion.identity;
            g.gameObject.AddComponent<BoxCollider>().size = size;
            if (!stops) return;
            var o = g.gameObject.AddComponent<NavMeshObstacle>(); // whatever comes at night has to go round it, or through it
            o.shape = NavMeshObstacleShape.Box; o.size = size; o.carving = true;
        }

        void Light()
        {
            _lit = true;
            var shader = Resources.Load<Shader>("Shaders/Portal");
            for (int i = 0; i < 2 && shader != null; i++)
            {
                var q = Make.Shape(PrimitiveType.Quad, transform, "GateLight", Vector3.zero, Vector3.one * 2.7f, "Glow");
                q.transform.SetPositionAndRotation((i == 0 ? Map.Gate : Map.FarGate) + Vector3.up * 1.75f, Quaternion.Euler(0, i == 0 ? Map.GateYaw : Map.FarYaw, 0));
                var m = new Material(shader) { name = "GateLight" };
                m.SetTexture("_MainTex", Resources.Load<Texture2D>("Loading/surprise"));
                m.SetColor(GlowId, i == 0 ? new Color(0.62f, 0.42f, 1f) : new Color(0.45f, 0.85f, 1f));
                m.SetFloat(OpenId, 0f);
                q.GetComponent<Renderer>().sharedMaterial = m;
                q.layer = Layers.Actor;
                _doors[i] = q.transform;
            }
        }

        /// <summary>It's gone: splinters, or a tree that comes down.</summary>
        void Fall(WildsMap.Node n)
        {
            Cuts++;
            if (G.Player == null || (n.At - G.Player.HeadPosition).sqrMagnitude > 60f * 60f) return;
            bool tree = n.What == Growth.Tree || n.What == Growth.SkyTree;
            Sfx.Play(tree ? Sfx.Creak : Sfx.Slam, n.At + Vector3.up, 0.9f);
            Gore.Dust(n.At + Vector3.up * 0.5f, Vector3.up, 20);
            if (tree) Felled.Drop(n, G.Player.HeadPosition);
        }

        /// <summary>Somebody hit something (Fx 65).</summary>
        public static void Knock(int id, Vector3 from)
        {
            if (_me == null || Map == null || id < 0 || id >= Map.Nodes.Count) return;
            var n = Map.Nodes[id];
            _me._shake[id] = 0.3f;
            Vector3 way = from - n.At; way.y = 0; way = way.normalized;
            Vector3 at = n.At + way * 0.4f * n.Size + Vector3.up * 0.9f;
            bool wood = n.What == Growth.Tree || n.What == Growth.SkyTree || n.What == Growth.Bush;
            Sfx.Play(wood ? Sfx.Knock : Sfx.Clink, at, 0.9f);
            Gore.Dust(at, way + Vector3.up * 0.4f, 7);
        }

        // ------------------------------------------------------------ the bench

        void Board()
        {
            if (_board == null) return;
            string now = string.Join(",", _have.Select(n => n.ToString()).ToArray()) + string.Join(" ", _made.ToArray());
            if (now == _shown) return;
            _shown = now;
            _board.Clear();
            string bag = string.Join("   ", Enumerable.Range(0, 8).Where(i => _have[i] > 0).Select(i => _have[i] + " " + ((Stuff)i).ToString().ToLowerInvariant()).ToArray());
            _board.ContentLabel(bag == "" ? "Nothing yet. Punch a tree" : bag, new Vector2(0, 0.52f), 0.075f, new Color(1f, 0.85f, 0.4f));
            for (int i = 0; i < Wilds.All.Length; i++)
            {
                int k = i;
                var r = Wilds.All[i];
                bool has = r.Once && _made.Contains(r.Id), can = !has && Enumerable.Range(0, 8).All(s => _have[s] >= r.Cost[s]);
                var at = new Vector2(i % 2 == 0 ? -0.6f : 0.6f, 0.34f - (i / 2) * 0.185f);
                _board.AddButton(has ? r.Name + "  -  yours" : r.Name + "  " + r.Price, at, new Vector2(1.14f, 0.15f), () => { if (!has) G.Do(new NetAct { Kind = ActKind.Perk, A = WildsMode.Craft, B = k }); }).SetStyle(has ? "ButtonOn" : can ? "Yellow" : "Button");
            }
            _board.ContentLabel(G.Player != null && G.Player.InVR ? "X on your left hand: build. A: put it down" : "B: build. E: put it down", new Vector2(0, -0.69f), 0.055f, Color.white);
        }

        // ------------------------------------------------------------ your hands

        WildsMap.Node Reach(Vector3 p, float more)
        {
            WildsMap.Node best = null;
            float near = float.MaxValue;
            foreach (var n in Map.Nodes)
            {
                if (_gone.Contains(n.Id)) continue;
                bool tree = n.What == Growth.Tree || n.What == Growth.SkyTree;
                float dy = p.y - n.At.y, r = (tree ? 0.36f : 0.72f) * n.Size + more;
                if (dy < -0.6f || dy > (tree ? 3f : 1.1f * n.Size + more)) continue;
                float d = new Vector2(p.x - n.At.x, p.z - n.At.z).sqrMagnitude;
                if (d < r * r && d < near) { near = d; best = n; }
            }
            return best;
        }

        void Strike(WildsMap.Node n) { _rest = 0.24f; Hits++; G.Do(new NetAct { Kind = ActKind.Perk, A = WildsMode.Hit, B = n.Id }); }

        void LateUpdate()
        {
            var me = G != null ? G.Player : null;
            if (me == null || Map == null) return;
            float dt = Mathf.Max(0.001f, Time.deltaTime);
            foreach (int k in _shake.Keys.ToList())
            {
                float left = _shake[k] - dt;
                var n = Map.Nodes[k];
                if (n.Go != null) n.Go.localRotation = Quaternion.Euler(Mathf.Sin(left * 60f) * 2.4f * Mathf.Max(0f, left) / 0.3f, n.Yaw, Mathf.Cos(left * 52f) * 2.4f * Mathf.Max(0f, left) / 0.3f);
                if (left <= 0f) _shake.Remove(k); else _shake[k] = left;
            }
            foreach (var d in _doors)
                if (d != null) { var m = d.GetComponent<Renderer>().sharedMaterial; m.SetFloat(OpenId, Mathf.MoveTowards(m.GetFloat(OpenId), 1f, dt * 0.5f)); }
            _rest -= dt;
            _put -= dt;
            if (me.Dead || me.Watching) { Drop(ref _ghost, ref _ghostIs); return; }
            Hold(me);
            Placing(me);
            if (!me.InVR)
            {
                if (_build < 0 && Controls.Use && _rest <= 0f) { var n = Reach(me.HeadPosition + me.Camera.transform.forward * 0.9f + Vector3.down * 0.3f, 1.1f); if (n != null) Strike(n); }
                return;
            }
            foreach (bool left in new[] { true, false })
            {
                int h = left ? 0 : 1;
                var hand = left ? me.LeftHandVisual : me.RightHandVisual;
                Vector3 palm = hand.TransformPoint(Fist.Palm), local = me.transform.InverseTransformPoint(palm);
                float speed = (local - _was[h]).magnitude / dt;
                _was[h] = local;
                if (speed < 1.2f || _rest > 0f || _build >= 0 && !left) continue;
                bool pick = !left && _pick != null && _pick.gameObject.activeSelf;
                var n = Reach(palm, pick ? 0.55f : 0.24f);
                if (n == null) continue;
                XRInputs.Buzz(Digits.Node(left), 0.8f, 0.06f);
                Strike(n);
            }
        }

        static void Drop(ref Transform t, ref int what) { if (t != null) Destroy(t.gameObject); t = null; what = -1; }

        /// <summary>The best pickaxe you've made, in your right hand whenever there's nothing else in it.</summary>
        void Hold(PlayerRig me)
        {
            int want = _best > 0 && _build < 0 && me.InVR && !me.Tools.HandBusy(XRNode.RightHand) ? _best : -1;
            if (want != _pickIs)
            {
                Drop(ref _pick, ref _pickIs);
                _pickIs = want;
                if (want > 0)
                {
                    var go = ToolBelt.BuildTool(ToolKind.Pickaxe, WeaponId.None, ShopCatalog.Get(Picks[Mathf.Min(want, Picks.Length - 1)]));
                    if (go != null) { _pick = go.transform; Layers.SetRecursive(go, Layers.Player); }
                }
            }
            if (_pick == null) return;
            var hand = me.RightHandVisual;
            _pick.SetPositionAndRotation(hand.TransformPoint(Fist.Palm), Fist.Stick(hand.rotation, false));
        }

        // ------------------------------------------------------------ building

        void Placing(PlayerRig me)
        {
            bool x = me.InVR ? XRInputs.Primary(XRNode.LeftHand) : Controls.Bag, a = me.InVR ? XRInputs.Primary(XRNode.RightHand) : Controls.Use;
            bool turn = x && !_xWas && !WristMenu.IsOpen, put = a && !_aWas && _put <= 0f;
            _xWas = x; _aWas = a;
            if (turn)
            {
                _build = _build + 1 >= Wilds.Pieces.Length ? -1 : _build + 1;
                Sfx.Play(Sfx.Click, me.HeadPosition, 0.4f);
                G.ShowHud(_build < 0 ? "Done building" : $"{Wilds.Pieces[_build]}: {Wilds.Costs(_build)} wood  (you have {_have[0]})", 1.6f);
            }
            if (_build != _ghostIs) { Drop(ref _ghost, ref _ghostIs); _ghostIs = _build; if (_build >= 0) _ghost = Shape(_build, true); }
            if (_ghost == null) return;
            // Everything sits on a grid of two metres, turned to whichever wall of the square you're looking at.
            Vector3 f = me.Camera.transform.forward; f.y = 0; f = f.sqrMagnitude < 0.01f ? Vector3.forward : f.normalized;
            float yaw = Mathf.Round(Quaternion.LookRotation(f).eulerAngles.y / 90f) * 90f;
            Vector3 way = Quaternion.Euler(0, yaw, 0) * Vector3.forward, to = me.HeadPosition + f * (_build == 5 ? 1.4f : 2f);
            Vector3 mid = new Vector3(Mathf.Floor(to.x / 2f) * 2f + 1f, 0, Mathf.Floor(to.z / 2f) * 2f + 1f), at = _build < 2 ? mid + way : _build == 5 ? new Vector3(to.x, 0, to.z) : mid;
            float eye = me.HeadPosition.y, look = Mathf.Clamp(me.Camera.transform.forward.y, -1f, 1f);
            RaycastHit hit;
            float floor = Physics.Raycast(new Vector3(at.x, eye + (_build == 3 ? -0.2f : 0.6f), at.z), Vector3.down, out hit, 6f, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? hit.point.y : eye - 1f;
            // The same height as what stands next to it, so floors and walls meet.
            foreach (var p in _pieces.Values)
            {
                Vector3 d = p.Root.position - at;
                if (p.What == 5 || d.x * d.x + d.z * d.z > 6f) continue;
                float y = p.Root.position.y, top = y + 2.28f;
                if (_build == 3 && p.What < 2 && Mathf.Abs(top - eye) < 2.6f) { floor = top - 0.06f; break; }
                if ((_build == 2 || _build < 2) && look > 0.35f && p.What < 2 && Mathf.Abs(top - eye) < 2f) { floor = top; break; }
                if (_build != 3 && Mathf.Abs(y - floor) < 0.7f) floor = y;
            }
            at.y = floor;
            _ghost.SetPositionAndRotation(at, Quaternion.Euler(0, yaw + (_build == 4 ? 180f : 0f), 0));
            if (!put) return;
            _put = 0.3f;
            G.Do(new NetAct { Kind = ActKind.Perk, A = WildsMode.Build, B = _build, F = yaw + (_build == 4 ? 180f : 0f), P = Num.N(at) });
            if (me.InVR) XRInputs.Buzz(XRNode.RightHand, 0.7f, 0.08f);
        }

        /// <summary>For the automatic playtest.</summary>
        public static void DevBuild(int what) { if (_me != null) _me._build = Mathf.Clamp(what, -1, Wilds.Pieces.Length - 1); }
    }

    /// <summary>A tree on its way down: slowly at first, then all at once, and then it's gone.</summary>
    public class Felled : MonoBehaviour
    {
        Vector3 _axis;
        float _t, _angle, _fast;
        bool _down;

        public static void Drop(WildsMap.Node n, Vector3 from)
        {
            var go = new GameObject("Felled");
            go.transform.SetPositionAndRotation(n.At, Quaternion.Euler(0, n.Yaw, 0));
            go.transform.localScale = Vector3.one * n.Size;
            Make.Model(n.Model, go.transform);
            Layers.SetRecursive(go, Layers.Actor);
            Vector3 away = n.At - from; away.y = 0;
            var f = go.AddComponent<Felled>();
            f._axis = Vector3.Cross(Vector3.up, away.sqrMagnitude < 0.01f ? Vector3.forward : away.normalized);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _t += dt;
            if (!_down)
            {
                _fast += (6f + _angle * 2.6f) * dt;
                float step = Mathf.Min(_fast * dt * 3f, 86f - _angle);
                _angle += step;
                transform.RotateAround(transform.position, _axis, step);
                if (_angle >= 85.9f) { _down = true; _t = 0f; Sfx.Play(Sfx.Slam, transform.position, 1f); Gore.Dust(transform.position + transform.up * 2.5f, Vector3.up, 24); }
            }
            else if (_t > 1.2f) { transform.position += Vector3.down * dt * 0.8f; if (_t > 2.6f) Destroy(gameObject); }
        }
    }
}
