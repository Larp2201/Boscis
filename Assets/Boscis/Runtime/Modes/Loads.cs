using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.XR;
using Boscis.Core;

namespace Boscis
{
    /// <summary>Things you carry in your hands from here to there: chests, barrels, wood, whatever the police shouldn't find. The host's side.</summary>
    public sealed class Loads
    {
        public const int Take = 40, Drop = 41, Knock = 42;
        public sealed class Load { public int Id; public string Look; public Vector3 At; public Actor By; }
        public readonly List<Load> All = new List<Load>();
        int _next = 1;

        public Load Add(string look, Vector3 at) { var l = new Load { Id = _next++, Look = look, At = at }; All.Add(l); return l; }
        public Load Of(Actor a) => All.Find(l => l.By == a);
        public Load Free(Vector3 near, System.Predicate<Load> which = null) => All.Where(l => l.By == null && (which == null || which(l))).OrderBy(l => (l.At - near).sqrMagnitude).FirstOrDefault();

        public bool Pick(Actor a, Load l)
        {
            if (l == null || l.By != null || !a.Alive || Of(a) != null || (l.At - a.Feet).sqrMagnitude > 12f) return false;
            l.By = a;
            a.Speed(LoadsView.Heavy(l.Look));
            return true;
        }

        public Load Put(Actor a)
        {
            var l = Of(a);
            if (l == null) return null;
            l.By = null;
            if (!a.Gone) a.Speed(1f);
            Vector3 f = a.HeadRot * Vector3.forward;
            f.y = 0;
            Vector3 from = l.At + Vector3.up * 0.7f + f.normalized * 0.45f;
            RaycastHit hit;
            if (Physics.Linecast(l.At + Vector3.up * 0.7f, from, Layers.WorldMask, QueryTriggerInteraction.Ignore)) from = l.At + Vector3.up * 0.7f;
            if (Physics.Raycast(from, Vector3.down, out hit, 40f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) l.At = hit.point;
            return l;
        }

        public void Remove(Load l) { if (l == null) return; if (l.By != null && !l.By.Gone) l.By.Speed(1f); All.Remove(l); }

        /// <summary>Keeps up with whoever carries it. True when somebody had to let go.</summary>
        public bool Follow()
        {
            bool fell = false;
            foreach (var l in All)
            {
                if (l.By == null) continue;
                if (l.By.Gone || !l.By.Alive) { var by = l.By; l.By = null; if (!by.Gone) by.Speed(1f); fell = true; continue; }
                l.At = l.By.Feet;
            }
            return fell;
        }

        public void Write(List<string> to)
        {
            foreach (var l in All) to.Add("load-" + l.Look + "-" + l.Id + " " + (l.By != null ? l.By.Id : -1) + " " + Num.S(l.At.x) + " " + Num.S(l.At.y) + " " + Num.S(l.At.z));
        }

        /// <summary>Somebody wants to pick something up or put it down. Gives back what it was about.</summary>
        public Load Ask(Actor who, NetAct a, out bool taken)
        {
            taken = false;
            if (a.Kind != ActKind.Perk) return null;
            if (a.A == Take) { var l = All.Find(x => x.Id == a.B); taken = true; return Pick(who, l) ? l : null; }
            return a.A == Drop ? Put(who) : null;
        }
    }

    /// <summary>Things you hammer with your fists until they're done: boards over a hole or a window. The host's side.</summary>
    public sealed class Knocks
    {
        public sealed class Spot { public int Id; public string Look; public Vector3 At; public float Yaw; public int Done, Need = 4; }
        public readonly List<Spot> All = new List<Spot>();
        readonly Dictionary<int, float> _last = new Dictionary<int, float>();
        int _next = 1;

        public Spot Add(string look, Vector3 at, float yaw = 0f, int need = 4) { var s = new Spot { Id = _next++, Look = look, At = at, Yaw = yaw, Need = need }; All.Add(s); return s; }
        public Spot Near(Vector3 p, float far) => All.Where(s => s.Done < s.Need && (s.At - p).sqrMagnitude < far * far).OrderBy(s => (s.At - p).sqrMagnitude).FirstOrDefault();

        public Spot Ask(Actor who, NetAct a)
        {
            if (a.Kind != ActKind.Perk || a.A != Loads.Knock || !who.Alive) return null;
            var s = All.Find(x => x.Id == a.B);
            return s != null && (s.At - who.Body).sqrMagnitude < 9f && Bang(who, s) ? s : null;
        }

        public bool Bang(Actor who, Spot s)
        {
            float t;
            if (s.Done >= s.Need || _last.TryGetValue(who.Id, out t) && Time.time - t < 0.22f) return false;
            _last[who.Id] = Time.time;
            s.Done++;
            return true;
        }

        public void Write(List<string> to)
        {
            foreach (var s in All) to.Add("knock-" + s.Look + "-" + s.Id + " " + s.Done + " " + Num.S(s.At.x) + " " + Num.S(s.At.y) + " " + Num.S(s.At.z) + " " + Num.S(s.Yaw) + " " + s.Need);
        }
    }

    /// <summary>What everybody sees of all that, and your own hands doing it.</summary>
    public sealed class LoadsView : MonoBehaviour
    {
        sealed class Kind { public string Model; public float Scale = 1f, Up, Slow = 0.85f; public Vector3 Hold = new Vector3(0, -0.1f, 0.12f); }
        static readonly Dictionary<string, Kind> Kinds = new Dictionary<string, Kind>
        {
            { "chest", new Kind { Model = "LootChest", Up = 0.21f } },
            { "gold", new Kind { Model = "Treasure", Scale = 0.55f, Slow = 0.7f } },
            { "food", new Kind { Model = "RumBarrel", Scale = 0.62f, Hold = new Vector3(0, -0.42f, 0.15f) } },
            { "wood", new Kind { Model = "LogPile", Slow = 0.9f } },
            { "tin", new Kind { Model = "FoodTin", Slow = 1f, Hold = new Vector3(0, -0.05f, 0.06f) } },
            { "water", new Kind { Model = "WaterCan", Slow = 0.95f, Hold = new Vector3(0, -0.25f, 0.05f) } },
            { "meat", new Kind { Model = "MeatLeg", Slow = 0.95f, Hold = new Vector3(0, -0.08f, 0.08f) } },
            { "nanas", new Kind { Model = "BlueBananas", Slow = 0.9f } },
            { "body", new Kind { Model = "RolledRug", Slow = 0.6f, Hold = new Vector3(0, 0f, 0.05f) } },
        };
        public static float Heavy(string look) { Kind k; return Kinds.TryGetValue(look, out k) ? k.Slow : 0.85f; }

        sealed class Item { public int Id, Owner; public string Look; public Vector3 At; public Transform Root; public bool Seen; public Kind Kind; }
        sealed class Board { public int Id, Done = -1, Need; public string Look; public Vector3 At; public Transform Root; public bool Seen; public readonly List<GameObject> Planks = new List<GameObject>(); }
        readonly Dictionary<int, Item> _items = new Dictionary<int, Item>();
        readonly Dictionary<int, Board> _boards = new Dictionary<int, Board>();
        static Game G => Game.Instance;
        /// <summary>For the automatic playtest: how many there are, and which one you have.</summary>
        public static int Count, Mine, Bangs, Boards, Knocks;
        bool _hand, _asked;
        float _since, _rest;
        readonly Vector3[] _was = new Vector3[2];
        readonly bool[] _squeezed = new bool[2];

        void Awake() { Count = Mine = Bangs = Boards = Knocks = 0; }
        void OnDestroy() { foreach (var i in _items.Values) if (i.Root != null) Destroy(i.Root.gameObject); Mine = Count = 0; }

        static bool F(string s, out float f) => float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out f);

        public void Hear(RoundInfo r)
        {
            foreach (var i in _items.Values) i.Seen = false;
            foreach (var b in _boards.Values) b.Seen = false;
            foreach (var o in r.Options)
            {
                bool load = o.StartsWith("load-");
                if (!load && !o.StartsWith("knock-")) continue;
                var p = o.Split(' ');
                var n = p[0].Split('-');
                int id, who;
                float x, y, z;
                if (n.Length < 3 || p.Length < 5 || !int.TryParse(n[2], out id) || !int.TryParse(p[1], out who) || !F(p[2], out x) || !F(p[3], out y) || !F(p[4], out z)) continue;
                var at = new Vector3(x, y, z);
                if (load) See(id, n[1], who, at);
                else
                {
                    float yaw = 0f;
                    int need = 4;
                    if (p.Length > 5) F(p[5], out yaw);
                    if (p.Length > 6) int.TryParse(p[6], out need);
                    See(id, n[1], who, at, yaw, need);
                }
            }
            foreach (int k in _items.Where(i => !i.Value.Seen).Select(i => i.Key).ToList()) { Destroy(_items[k].Root.gameObject); _items.Remove(k); }
            foreach (int k in _boards.Where(i => !i.Value.Seen).Select(i => i.Key).ToList()) { Destroy(_boards[k].Root.gameObject); _boards.Remove(k); }
            Count = _items.Count;
            Knocks = _boards.Count;
            Boards = _boards.Values.Sum(b => Mathf.Max(0, b.Done));
        }

        void See(int id, string look, int owner, Vector3 at)
        {
            Item i;
            if (!_items.TryGetValue(id, out i) || i.Look != look)
            {
                if (i != null) Destroy(i.Root.gameObject);
                Kind k;
                if (!Kinds.TryGetValue(look, out k)) k = Kinds["chest"];
                i = new Item { Id = id, Look = look, Kind = k, Root = new GameObject("Load " + look).transform, Owner = -1 };
                i.Root.SetParent(transform, false);
                var m = Make.Model(k.Model, i.Root);
                if (m != null) { m.transform.localScale *= k.Scale; m.transform.localPosition = Vector3.up * k.Up; }
                Layers.SetRecursive(i.Root.gameObject, Layers.Actor);
                i.Root.position = at;
                i.Root.rotation = Quaternion.Euler(0, id * 67f, 0);
                _items[id] = i;
            }
            if (i.Owner != owner && G.Player != null)
            {
                Sfx.Play(owner >= 0 ? Sfx.Swish : Sfx.Thud, at + Vector3.up * 0.4f, 0.6f);
                if (i.Owner == G.MyId) { _asked = false; if (owner < 0 && !i.Root.gameObject.activeSelf) i.Root.gameObject.SetActive(true); }
            }
            i.Seen = true;
            i.Owner = owner;
            i.At = at;
        }

        void See(int id, string look, int done, Vector3 at, float yaw, int need)
        {
            Board b;
            if (!_boards.TryGetValue(id, out b))
            {
                b = new Board { Id = id, Look = look, At = at, Root = new GameObject("Knock " + look).transform, Need = need };
                b.Root.SetParent(transform, false);
                b.Root.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
                if (look == "hole") Make.Model("DeckHole", b.Root);
                var on = new GameObject("Boards").transform;
                on.SetParent(b.Root, false);
                if (look == "window" || look == "door") { on.localRotation = Quaternion.Euler(90f, 0, 0); on.localScale = Vector3.one * (look == "door" ? 1.25f : 1.15f); }
                var m = Make.Model("PatchBoards", on);
                for (int i = 0; i < 4; i++)
                    foreach (var what in new[] { "Wood_Board" + i, "Gunmetal_Nails" + i }) { var t = m == null ? null : Make.Find(m.transform, what); if (t != null) { b.Planks.Add(t.gameObject); t.gameObject.SetActive(false); } }
                Layers.SetRecursive(b.Root.gameObject, Layers.Actor);
                _boards[id] = b;
                b.Done = done;
                Show(b);
            }
            else if (b.Done != done)
            {
                if (done > b.Done) { Sfx.Play(Sfx.Knock, at, 1f); Sfx.Play(Sfx.Thud, at, 0.5f); Gore.Dust(at, Vector3.up, 4); }
                b.Done = done;
                Show(b);
            }
            b.Seen = true;
        }

        static void Show(Board b) { int n = Mathf.RoundToInt(4f * b.Done / Mathf.Max(1, b.Need)); for (int i = 0; i < b.Planks.Count; i++) b.Planks[i].SetActive(i / 2 < n); }

        void LateUpdate()
        {
            var me = G != null ? G.Player : null;
            if (me == null || me.Avatar == null) return;
            float dt = Mathf.Max(0.001f, Time.deltaTime);
            Mine = 0;
            foreach (var i in _items.Values)
            {
                if (i.Root == null) continue;
                if (i.Owner < 0)
                {
                    i.Root.position = Vector3.Lerp(i.Root.position, i.At, 1f - Mathf.Exp(-14f * dt));
                    Vector3 e = i.Root.eulerAngles;
                    if (e.x != 0f || e.z != 0f) i.Root.rotation = Quaternion.Euler(0, e.y, 0);
                    continue;
                }
                bool mine = i.Owner == G.MyId;
                if (mine) Mine = i.Id;
                var av = mine ? me.Avatar : G.AvatarOf(i.Owner);
                if (av == null) continue;
                if (mine && me.InVR)
                {
                    var palm = _hand ? me.LeftHandVisual : me.RightHandVisual;
                    Quaternion level = Quaternion.LookRotation(Vector3.ProjectOnPlane(palm.forward + palm.up * 0.001f, Vector3.up).normalized + Vector3.forward * 0.0001f);
                    i.Root.SetPositionAndRotation(palm.TransformPoint(Fist.Palm) + level * i.Kind.Hold, level);
                }
                else
                {
                    Vector3 f = av.Body.forward;
                    f.y = 0;
                    if (f.sqrMagnitude < 0.01f) f = Vector3.forward;
                    i.Root.SetPositionAndRotation(av.Body.position + Vector3.down * 0.42f + f.normalized * 0.36f, Quaternion.LookRotation(f));
                }
            }
            if (me.Dead) { _asked = false; return; }
            Hands(me, dt);
        }

        void Hands(PlayerRig me, float dt)
        {
            _since += dt;
            _rest -= dt;
            if (!me.InVR)
            {
                if (Controls.Grab && _since > 0.3f)
                {
                    _since = 0f;
                    if (Mine != 0) G.Do(new NetAct { Kind = ActKind.Perk, A = Loads.Drop });
                    else { var i = Closest(me.HeadPosition + Vector3.down * 0.7f, 2.3f); if (i != null) G.Do(new NetAct { Kind = ActKind.Perk, A = Loads.Take, B = i.Id }); }
                }
                if (Controls.Use && _rest <= 0f) { var b = Hammer(me.HeadPosition + Vector3.down * 0.6f, 2.4f); if (b != null) Bang(b, me.HeadPosition); }
                return;
            }
            foreach (bool left in new[] { true, false })
            {
                int h = left ? 0 : 1;
                var node = Digits.Node(left);
                var hand = left ? me.LeftHandVisual : me.RightHandVisual;
                Vector3 palm = hand.TransformPoint(Fist.Palm), local = me.transform.InverseTransformPoint(palm);
                float speed = (local - _was[h]).magnitude / dt;
                _was[h] = local;
                float grip = XRInputs.Grip(node);
                bool now = grip > (_squeezed[h] ? 0.35f : 0.6f), fresh = now && !_squeezed[h];
                _squeezed[h] = now;
                if (Mine != 0)
                {
                    if (left == _hand && !now && _since > 0.15f) { _since = 0f; G.Do(new NetAct { Kind = ActKind.Perk, A = Loads.Drop }); }
                    continue;
                }
                if (fresh && !_asked && !me.Tools.HandBusy(node))
                {
                    var i = Closest(palm, 0.62f);
                    if (i != null)
                    {
                        _hand = left;
                        _since = 0f;
                        _asked = true;
                        XRInputs.Buzz(node, 0.6f, 0.08f);
                        G.Do(new NetAct { Kind = ActKind.Perk, A = Loads.Take, B = i.Id });
                        continue;
                    }
                }
                if (_asked && _since > 1f) _asked = false;
                if (speed > 1.1f && _rest <= 0f)
                {
                    var b = Hammer(palm, 0.6f);
                    if (b != null) { XRInputs.Buzz(node, 0.8f, 0.06f); Bang(b, palm); }
                }
            }
        }

        void Bang(Board b, Vector3 at)
        {
            _rest = 0.24f;
            Bangs++;
            G.Do(new NetAct { Kind = ActKind.Perk, A = Loads.Knock, B = b.Id });
        }

        Item Closest(Vector3 p, float far)
        {
            Item best = null;
            foreach (var i in _items.Values)
            {
                if (i.Owner >= 0) continue;
                Vector3 d = i.At + Vector3.up * 0.25f - p;
                d.y *= 0.7f;
                if (d.magnitude < far) { far = d.magnitude; best = i; }
            }
            return best;
        }

        Board Hammer(Vector3 p, float far)
        {
            Board best = null;
            foreach (var b in _boards.Values) if (b.Done < b.Need && (b.At - p).magnitude < far) { far = (b.At - p).magnitude; best = b; }
            return best;
        }
    }
}
