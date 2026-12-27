using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.XR;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// The mine: take the pickaxe (and the bag) off the rack at the entrance, break ore rocks, put the chunks in your bag, empty it
    /// into the cart and push. The cart rolls into the dark, comes back empty and pays you coins.
    /// </summary>
    public class Mine : MonoBehaviour
    {
        TextMesh _stats;

        public void Init(HubMap map)
        {
            var rng = new System.Random();
            foreach (var o in MineCave.Ore) OreRock.Spawn(transform, new Vector3(o.x, o.y, o.z), Mining.Roll(rng, o.w), o.w, 0);
            MineCart.Spawn(transform, MineCave.Rail);
            foreach (var z in CaveZone.All)
            {
                foreach (var o in z.Ore) OreRock.Spawn(transform, new Vector3(o.x, o.y, o.z), Mining.At(z.Depth, o.w), o.w, z.Depth);
                MineCart.Spawn(transform, z.Rail);
            }
            PickRack.Spawn(transform, map.RackSpot);

            var b = WorldBoard.Create(map.BoardSpots["minestats"], new Vector2(2.7f, 1.7f), "THE MINE", true, transform);
            b.ContentLabel("1. Take the pickaxe\n2. Break the rocks\n3. Chunks go in your bag\n4. Empty it at the cart, push!", new Vector2(0, 0.2f), 0.075f, Color.white);
            _stats = b.ContentLabel("", new Vector2(0, -0.55f), 0.07f, new Color(1f, 0.85f, 0.3f));
        }

        float _wait;
        void Update()
        {
            _wait -= Time.deltaTime;
            if (_stats == null || _wait > 0f) return;
            _wait = 0.3f;
            var p = Save.Profile;
            _stats.text = $"Coins: {p.Data.Bananas}\n{ShopCatalog.Get(p.Data.Pickaxe).Name}, {ShopCatalog.Get(p.Data.Bag).Name}";
        }
    }

    /// <summary>The rack at the entrance: your pickaxe hangs on it, with the bag next to it.</summary>
    public class PickRack : MonoBehaviour
    {
        GameObject _pick, _bag;
        string _shown = "?";
        float _wait;

        public static PickRack Spawn(Transform parent, Pose spot)
        {
            var go = new GameObject("PickRack");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = spot.position;
            go.transform.localRotation = spot.rotation;
            go.layer = Layers.Actor;
            var r = go.AddComponent<PickRack>();
            Make.Model("MineRack", go.transform);
            // Five torches along the top: always there, take one.
            for (int i = 0; i < 5; i++)
            {
                var t = Make.Model("Flashlight", go.transform);
                if (t != null) { t.transform.localPosition = new Vector3(-0.54f + i * 0.27f, 1.29f, 0.055f); t.transform.localRotation = Quaternion.Euler(0, (i * 7 % 5 - 2) * 9f, 0) * t.transform.localRotation; }
            }
            var c = go.AddComponent<BoxCollider>();
            c.isTrigger = true;
            c.center = new Vector3(0, 0.75f, 0.2f);
            c.size = new Vector3(1.8f, 1.5f, 0.48f);
            return r;
        }

        /// <summary>You grabbed it: pickaxe in that hand, bag on your side.</summary>
        public void Take(bool left, Vector3? at = null)
        {
            var tools = Game.Instance.Player.Tools;
            // The top shelf: a torch.
            if (at.HasValue ? transform.InverseTransformPoint(at.Value).y > 1.12f : tools.HasPickaxe)
            {
                tools.TakeLamp(left);
                Sfx.Play(Sfx.Torch, transform.position, 0.8f);
                Game.Instance.ShowHud(Game.Instance.Player.InVR ? "Trigger: light on and off" : "Click: light on and off", 3f);
                return;
            }
            if (!tools.HasPickaxe) tools.TakePickaxe(left);
            if (!tools.HasPickaxe) return;
            OreSack.Wear();
            _wait = 0f;
            Sfx.Play(Sfx.Click, transform.position, 0.8f);
            Game.Instance.ShowHud(Game.Instance.Player.InVR ? "Swing it at the rocks!\nDrop chunks in the bag on your left side" : "Hold click (or E) on a rock to break it.\nF or right-click on a chunk: into your bag", 4.5f);
        }

        void Update()
        {
            _wait -= Time.deltaTime;
            if (_wait > 0f || Game.Instance == null || Game.Instance.Player == null) return;
            _wait = 0.25f;
            bool has = Game.Instance.Player.Tools.HasPickaxe, worn = OreSack.Mine != null;
            string want = has + "" + worn + Save.Data.Pickaxe + Save.Data.Bag;
            if (want == _shown) return;
            _shown = want;
            if (_pick != null) Destroy(_pick);
            if (_bag != null) Destroy(_bag);
            if (!has)
            {
                _pick = ToolBelt.BuildTool(ToolKind.Pickaxe, WeaponId.None, ShopCatalog.Get(Save.Data.Pickaxe));
                if (_pick != null)
                {
                    _pick.transform.SetParent(transform, false);
                    var b = Make.RenderBounds(_pick.transform);
                    _pick.transform.localPosition = new Vector3(0.39f, 1.03f - (b.max.y - _pick.transform.position.y) + 0.02f, 0.13f);
                }
            }
            if (!worn)
            {
                _bag = new GameObject("Bag");
                _bag.transform.SetParent(transform, false);
                _bag.transform.localPosition = new Vector3(-0.4f, 0.32f, 0.17f);
                _bag.transform.localScale = Vector3.one * OreSack.Scale * 1.15f;
                Make.Model("OreBag", _bag.transform);
            }
        }
    }

    /// <summary>
    /// The bag on your left side. Drop a chunk in (PC and phone: grabbing one puts it in). Next to the cart it empties itself.
    /// What's in it stays yours when you walk off to another map.
    /// </summary>
    public class OreSack : MonoBehaviour
    {
        /// <summary>The one you're wearing, or null.</summary>
        public static OreSack Mine { get; private set; }
        static readonly OreBag Kept = new OreBag(10);
        public OreBag Bag => Kept;
        /// <summary>A bigger bag looks bigger too.</summary>
        public static float Scale => Save.Profile.BagSize > 10 ? 0.98f : 0.78f;

        readonly List<GameObject> _heap = new List<GameObject>();
        TextMesh _label;
        Transform _look;
        float _pour, _told;
        static readonly Vector3 Side = new Vector3(-0.27f, -0.55f, 0.05f);

        public static void Wear()
        {
            if (Mine != null && Mine.transform.parent == GameMap.Loose) return;
            var go = new GameObject("OreSack");
            go.transform.SetParent(GameMap.Loose, false); // gone with the map; what's in it is kept
            Mine = go.AddComponent<OreSack>();
            Mine.Build();
        }

        void Build()
        {
            var rig = Game.Instance.Player;
            _look = new GameObject("Look").transform;
            _look.SetParent(transform, false);
            Make.Model("OreBag", _look);
            _label = Make.Text(rig.InVR ? transform : rig.Camera.transform, "", Vector3.zero, rig.InVR ? 0.05f : 0.024f, new Color(1f, 0.85f, 0.3f));
            if (rig.InVR) { _label.transform.localPosition = new Vector3(0, 0.36f, 0); _label.gameObject.AddComponent<FaceCamera>(); }
            else { _label.gameObject.layer = Layers.HudOnly; Make.AlwaysOnTop(_label); }
            Refresh();
            Place();
        }

        /// <summary>It got you, and your ore.</summary>
        public static void Lose(MonsterKind to)
        {
            int had = Kept.Count;
            Kept.Clear();
            if (Mine != null) Mine.Refresh();
            Game.Instance.ShowHud(Monsters.Get(to).Name.ToUpperInvariant() + " got you" + (had > 0 ? $"\nand ate your {had} pieces of ore" : ""), 3f);
        }

        void OnDestroy()
        {
            if (Mine == this) Mine = null;
            if (_label != null) Destroy(_label.gameObject);
        }

        Vector3 Mouth => transform.position + transform.up * 0.27f * Scale;

        /// <summary>After you moved: the bag stays at your side.</summary>
        public void Place()
        {
            var rig = Game.Instance.Player;
            var body = rig.Avatar.Body;
            transform.SetPositionAndRotation(body.TransformPoint(Side), body.rotation * Quaternion.Euler(0, 90f, 0));
            bool show = !rig.Dead;
            if (_look.gameObject.activeSelf != show) _look.gameObject.SetActive(show);
            if (rig.InVR) return;
            const float z = 0.9f;
            float h = Mathf.Tan(rig.Camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * z;
            _label.transform.localPosition = new Vector3(0, -h + 0.085f, z);
        }

        /// <summary>Into the bag. False: it's full (or that's no ore).</summary>
        public bool Put(OreChunk c)
        {
            if (Kept.Full)
            {
                if (Time.time > _told) { _told = Time.time + 4f; Game.Instance.ShowHud("Your bag is full!\nEmpty it at the cart", 2f); }
                return false;
            }
            if (!Kept.Add(c.Ore)) return false;
            Sfx.Play(Sfx.Click, Mouth, 0.6f);
            Destroy(c.gameObject);
            Refresh();
            if (Kept.Full) Game.Instance.ShowHud("Your bag is full!\nEmpty it at the cart", 2.5f);
            return true;
        }

        void Refresh()
        {
            Kept.Size = Mathf.Max(Save.Profile.BagSize, Kept.Count);
            _look.localScale = Vector3.one * Scale;
            foreach (var g in _heap) Destroy(g);
            _heap.Clear();
            // The last few on top of the pile; the pile rises as the bag fills up.
            int show = Mathf.Min(5, Kept.Count);
            float level = Mathf.Lerp(0.08f, 0.27f, Kept.Count / (float)Mathf.Max(1, Kept.Size));
            for (int i = 0; i < show; i++)
            {
                string ore = Kept.Ore[Kept.Count - 1 - i];
                float a = i * 1.57f;
                var at = i == 0 ? new Vector3(0, level + 0.03f, 0) : new Vector3(Mathf.Cos(a) * 0.065f, level, Mathf.Sin(a) * 0.065f);
                var g = OreRock.Bit(_look, at, ore, 0.12f);
                g.transform.localRotation = Quaternion.Euler(i * 37f, i * 81f, 0);
                _heap.Add(g);
            }
            Layers.SetRecursive(gameObject, Game.Instance.Player.InVR ? Layers.Player : Layers.MirrorOnly);
            _label.text = $"BAG {Kept.Count}/{Kept.Size}" + (Kept.Count > 0 ? $"   {Kept.Worth} coins" : "");
        }

        void Update()
        {
            var rig = Game.Instance.Player;
            if (rig.Dead) return;
            if (Kept.Size != Mathf.Max(Save.Profile.BagSize, Kept.Count)) Refresh();
            foreach (var c in OreChunk.All)
                if (c != null && c.Free && (c.transform.position - Mouth).sqrMagnitude < 0.045f) { Put(c); break; }
            _pour -= Time.deltaTime;
            if (Kept.Count == 0 || _pour > 0f) return;
            var cart = MineCart.Near(rig.BodyPosition, 1.9f);
            if (cart == null) return;
            _pour = 0.09f;
            foreach (var ore in Kept.Take(1)) cart.Load(ore, Mouth);
            Refresh();
            if (Kept.Count == 0) Game.Instance.ShowHud(rig.InVR ? "Bag's empty. Push the cart!" : "Bag's empty. Click the cart to push it!", 3f);
        }
    }

    public class OreRock : MonoBehaviour
    {
        public string Ore { get; private set; }
        int _hits;
        int _cave;
        float _shake, _depth;
        Transform _model, _parent;
        Vector3 _home;

        /// <summary>A loose bit of ore to look at: a small rock with the good stuff sticking out. About this big, middle at zero.</summary>
        public static GameObject Bit(Transform parent, Vector3 at, string ore, float size)
        {
            var go = new GameObject("Bit_" + ore);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            var m = Make.Model("OreRock", go.transform, new Dictionary<string, Material> { { "Glow", Palette.ModelMat(ore) }, { "Rock", Palette.ModelMat("CaveRock") } });
            if (m == null) m = Make.Shape(PrimitiveType.Sphere, go.transform, "Bit", Vector3.zero, Vector3.one, ore);
            m.transform.localScale *= size;
            m.transform.localPosition = Vector3.down * 0.35f * size;
            return go;
        }

        /// <param name="cave">0 = the mine, 1 to 4 = the deep ones: each has its own ores.</param>
        public static OreRock Spawn(Transform parent, Vector3 at, string ore, float depth, int cave)
        {
            var go = new GameObject("Ore_" + ore);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
            var rock = go.AddComponent<OreRock>();
            rock.Ore = ore;
            rock._home = at;
            rock._depth = depth;
            rock._cave = cave;
            rock._parent = parent;
            var ov = new Dictionary<string, Material> { { "Glow", Palette.ModelMat(ore) }, { "Rock", Palette.ModelMat("CaveRock") } };
            var m = Make.Model("OreRock", go.transform, ov);
            if (m == null) m = Make.Shape(PrimitiveType.Sphere, go.transform, "Rock", Vector3.up * 0.35f, new Vector3(1.1f, 0.8f, 0.9f), "CaveRock");
            rock._model = m.transform;
            float s = cave == 0 ? ore == "Crystal" ? 1.25f : ore == "Gold" ? 1.1f : 1f : Mathf.Lerp(1.05f, 1.5f, depth);
            go.transform.localScale = Vector3.one * s;
            var shell = Shapes.Shell("OreRock", go.transform);
            if (shell != null) go.AddComponent<MeshCollider>().sharedMesh = shell; else go.AddComponent<SphereCollider>().radius = 0.5f;
            go.layer = Layers.World;
            return rock;
        }

        public void Hit(Vector3 point, Vector3 normal)
        {
            _hits++;
            _shake = 0.25f;
            Sfx.Play(Sfx.Pick, point, 0.9f);
            Gore.Dust(point, normal, 14);
            Game.Instance.Do(new NetAct { Kind = ActKind.MinedNear, P = Num.N(point) }); // golems hear this
            if (_hits < Mining.HitsToBreak(Ore, Save.Profile.PickPower)) return;

            // Break: drop chunks, come back later.
            Sfx.Play(Sfx.RockBreak, transform.position, 0.9f);
            int chunks = Ore == "Copper" || _cave > 0 && _depth < 0.4f ? 3 : 2;
            for (int i = 0; i < chunks; i++) OreChunk.Spawn(Ore, transform.position + Vector3.up * 0.7f + Random.insideUnitSphere * 0.25f);
            if (OreSack.Mine == null) Game.Instance.ShowHud($"{Mining.Name(Ore)}! Put the chunks in the cart", 2.5f);
            else Game.Instance.ShowHud($"{Mining.Name(Ore)}! " + (Game.Instance.Player.InVR ? "Grab the chunks and drop them in your bag" : "Right-click or F on the chunks"), 2.5f);
            Game.Instance.Quest(QuestKind.MineOre);
            Game.Instance.StartCoroutine(Respawn(_parent, _home, _depth, _cave));
            Destroy(gameObject);
        }

        static IEnumerator Respawn(Transform parent, Vector3 home, float depth, int cave)
        {
            yield return new WaitForSeconds(25f);
            if (parent != null) Spawn(parent, home, cave == 0 ? Mining.Roll(new System.Random(), depth) : Mining.At(cave, Random.value * 0.55f + depth * 0.45f), depth, cave);
        }

        void Update()
        {
            if (_shake <= 0f || _model == null) return;
            _shake -= Time.deltaTime;
            _model.localPosition = Random.insideUnitSphere * 0.04f * (_shake / 0.25f);
        }
    }

    /// <summary>A chunk of ore for your bag.</summary>
    public class OreChunk : MonoBehaviour
    {
        public static readonly List<OreChunk> All = new List<OreChunk>();
        public string Ore { get; private set; }
        Grabbable _grab;
        float _born;
        /// <summary>Lying around: nobody holds it, and it isn't just flying out of the rock.</summary>
        public bool Free => _grab != null && _grab.HeldBy == null && Time.time > _born + 0.4f;

        void OnEnable() { All.Add(this); _born = Time.time; }
        void OnDisable() => All.Remove(this);

        public static OreChunk Spawn(string ore, Vector3 at)
        {
            var go = OreRock.Bit(null, at, ore, 0.24f);
            go.AddComponent<SphereCollider>().radius = 0.1f;
            go.transform.rotation = Random.rotation;
            Layers.SetRecursive(go, Layers.World);
            go.transform.SetParent(GameMap.Loose, true); // cleaned up when you leave the hub
            var g = Grabbable.MakeProp(go, 0.8f);
            g.despawnAfter = 240f;
            g.Body.angularDamping = 6f; // round things would roll to the other end of the mine
            g.Body.linearDamping = 0.5f;
            g.Body.linearVelocity = Random.insideUnitSphere * 1.6f + Vector3.up * 1.6f;
            var c = go.AddComponent<OreChunk>();
            c.Ore = ore;
            c._grab = g;
            return c;
        }
    }

    public class MineCart : MonoBehaviour
    {
        enum State { Waiting, Going, InDark, Returning }

        static readonly List<MineCart> All = new List<MineCart>();
        Vector3[] _track;
        State _state = State.Waiting;
        int _seg;
        float _t, _wait;
        sealed class Lump { public string Ore; public Transform Look; public Vector3 At; }
        readonly List<Lump> _load = new List<Lump>();
        TextMesh _label;
        Vector3 _lastL, _lastR;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        /// <summary>The cart you can load from here, or null.</summary>
        public static MineCart Near(Vector3 at, float reach)
            => All.Where(c => c._state == State.Waiting && Vector3.Scale(c.transform.position - at, new Vector3(1, 0.4f, 1)).magnitude < reach).OrderBy(c => (c.transform.position - at).sqrMagnitude).FirstOrDefault();

        public static MineCart Spawn(Transform parent, Vector3[] track)
        {
            var go = new GameObject("MineCart");
            go.transform.SetParent(parent, false);
            var cart = go.AddComponent<MineCart>();
            cart._track = track;
            cart.Roll();
            var m = Make.Model("MineCart", go.transform);
            if (m == null) Make.Box(go.transform, "Tub", new Vector3(0, 0.55f, 0), new Vector3(0.9f, 0.6f, 1.3f), "Metal");
            // Solid sides and a floor; what lands inside counts as loaded.
            var floor = go.AddComponent<BoxCollider>();
            floor.center = new Vector3(0, 0.3f, 0);
            floor.size = new Vector3(0.6f, 0.06f, 1.1f);
            var body = go.AddComponent<Rigidbody>();
            body.isKinematic = true;
            var tub = Shapes.Shell("MineCart", go.transform);
            if (tub != null) go.AddComponent<MeshCollider>().sharedMesh = tub;
            go.layer = Layers.World;
            cart._label = Make.Text(go.transform, "", new Vector3(0, 1.45f, 0), 0.16f, new Color(1f, 0.85f, 0.3f));
            cart._label.gameObject.AddComponent<FaceCamera>();
            return cart;
        }

        /// <summary>One piece drops in from there.</summary>
        public void Load(string ore, Vector3 from)
        {
            int i = _load.Count;
            Transform look = null;
            Vector3 at = Vector3.zero;
            if (i < 48)
            {
                int layer = i / 12, k = i % 12;
                at = new Vector3(-0.26f + k % 3 * 0.26f + (layer % 2) * 0.05f, 0.42f + layer * 0.14f, -0.4f + k / 3 * 0.265f);
                look = OreRock.Bit(transform, transform.InverseTransformPoint(from), ore, 0.27f).transform;
                look.localRotation = Quaternion.Euler(i * 40, i * 97, 0);
            }
            _load.Add(new Lump { Ore = ore, Look = look, At = at });
            Sfx.Play(Sfx.Step, transform.position + Vector3.up * 0.6f, 0.45f);
        }

        /// <summary>A chunk thrown or dropped at the cart.</summary>
        public bool Load(Grabbable g)
        {
            var c = g.GetComponent<OreChunk>();
            if (_state != State.Waiting || c == null) return false;
            Load(c.Ore, g.transform.position);
            Destroy(g.gameObject);
            return true;
        }

        public void Push()
        {
            if (_state != State.Waiting) return;
            if (_load.Count == 0) { Game.Instance.ShowHud("The cart is empty: bring it some ore first", 2f); return; }
            _state = State.Going;
            _seg = 0;
            _t = 0f;
            Sfx.Play(Sfx.Rumble, transform.position, 0.8f);
        }

        void Update()
        {
            foreach (var l in _load) if (l.Look != null) l.Look.localPosition = Vector3.MoveTowards(l.Look.localPosition, l.At, Time.deltaTime * 3.2f);
            string want = _state != State.Waiting ? "" : _load.Count == 0 ? "" : $"{_load.Sum(l => Mining.Value(l.Ore))} COINS\nPUSH ME!";
            if (_label.text != want) _label.text = want;
            if (_state == State.Waiting)
            {
                foreach (var c in OreChunk.All)
                {
                    if (c == null || !c.Free) continue;
                    Vector3 p = transform.InverseTransformPoint(c.transform.position);
                    if (Mathf.Abs(p.x) < 0.44f && Mathf.Abs(p.z) < 0.64f && p.y > 0.25f && p.y < 0.95f) { Load(c.GetComponent<Grabbable>()); break; }
                }
                VRPushCheck();
                return;
            }
            const float speed = 3.4f;
            if (_state == State.InDark)
            {
                _wait -= Time.deltaTime;
                if (_wait <= 0f) { Sell(); _state = State.Returning; _seg = _track.Length - 2; _t = 1f; }
                return;
            }
            float len = Mathf.Max(0.01f, (_track[_seg + 1] - _track[_seg]).magnitude);
            _t += (_state == State.Going ? 1f : -1f) * speed * Time.deltaTime / len;
            if (_state == State.Going && _t >= 1f)
            {
                if (_seg + 2 < _track.Length) { _seg++; _t = 0f; }
                else { _t = 1f; _state = State.InDark; _wait = 1.5f; }
            }
            else if (_state == State.Returning && _t <= 0f)
            {
                if (_seg > 0) { _seg--; _t = 1f; }
                else { _t = 0f; _state = State.Waiting; }
            }
            Roll();
        }

        Vector3 Way(int seg)
        {
            seg = Mathf.Clamp(seg, 0, _track.Length - 2);
            return (_track[seg + 1] - _track[seg]).normalized;
        }

        /// <summary>To where it is on the rails, turning smoothly through the bends.</summary>
        void Roll()
        {
            float t = Mathf.Clamp01(_t);
            transform.localPosition = Vector3.Lerp(_track[_seg], _track[_seg + 1], t);
            Vector3 here = Way(_seg), way = t < 0.5f ? Vector3.Lerp(Way(_seg - 1) + here, here * 2f, t * 2f) : Vector3.Lerp(here * 2f, here + Way(_seg + 1), t * 2f - 1f);
            transform.localRotation = Quaternion.LookRotation(way);
        }

        void VRPushCheck()
        {
            var p = Game.Instance != null ? Game.Instance.Player : null;
            if (p == null || !p.InVR || _load.Count == 0) return;
            for (int i = 0; i < 2; i++)
            {
                var hand = i == 0 ? p.LeftHandVisual : p.RightHandVisual;
                Vector3 v = (hand.position - (i == 0 ? _lastL : _lastR)) / Mathf.Max(Time.deltaTime, 1e-4f);
                if (i == 0) _lastL = hand.position; else _lastR = hand.position;
                Vector3 q = transform.InverseTransformPoint(hand.position);
                // A shove against the outside, from any side.
                if (Mathf.Abs(q.x) < 0.75f && Mathf.Abs(q.z) < 0.95f && q.y > 0.15f && q.y < 1.1f && v.magnitude > 1.1f && v.magnitude < 15f && Vector3.Dot(v, transform.position + Vector3.up * 0.5f - hand.position) > 0f)
                {
                    XRInputs.Buzz(i == 0 ? XRNode.LeftHand : XRNode.RightHand, 0.6f, 0.1f);
                    Push();
                    return;
                }
            }
        }

        void Sell()
        {
            int coins = 0;
            foreach (var l in _load)
            {
                coins += Mining.Value(l.Ore);
                if (l.Look != null) Destroy(l.Look.gameObject);
            }
            _load.Clear();
            if (coins <= 0) return;
            Save.Profile.AddBananas(coins);
            Game.Instance.Quest(QuestKind.SellCart);
            Sfx.Play(Sfx.Coin, Game.Instance.Player.HeadPosition, 1f);
            Game.Instance.ShowHud($"+{coins} coins", 3f);
        }
    }
}
