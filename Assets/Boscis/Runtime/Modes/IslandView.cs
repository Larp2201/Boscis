using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.XR;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// The Open World as you see it: the shopkeepers and what they sell, the people who have a job for you, the monkey who buys what you stole,
    /// the bag on your back, how wanted you are, and where you said you were going.
    /// </summary>
    public class IslandView : MonoBehaviour
    {
        static Game G => Game.Instance;
        public static IslandView Now { get; private set; }
        /// <summary>Where you said you're going (your watch's map).</summary>
        public static Vector3? Way { get; private set; }
        public static string WayName = "";

        sealed class Stand { public IslandMap.Shop Shop; public Keeper Keeper; public WorldBoard Board; public int Cash = -1; }
        readonly List<Stand> _shops = new List<Stand>();
        readonly List<Keeper> _givers = new List<Keeper>();
        readonly HashSet<int> _jobs = new HashSet<int>();
        readonly Dictionary<int, GameObject> _bags = new Dictionary<int, GameObject>();
        readonly Dictionary<int, Vector3> _carried = new Dictionary<int, Vector3>();
        readonly HashSet<int> _robbed = new HashSet<int>();
        WorldBoard _fence;
        string _fenceShows = "";
        Transform _beam, _flag;
        TextMesh _dist;
        float _aim, _press, _look, _swing, _hot, _drill;
        int _stars;
        bool _open;
        /// <summary>For the automatic playtest.</summary>
        public static int Stars => Now != null ? Now._stars : 0;
        public static int Carried { get { Vector3 v; return Now != null && Now._carried.TryGetValue(G.MyId, out v) ? (int)v.x : -1; } }

        void Awake() { Now = this; Way = null; }
        void OnDestroy() { if (Now == this) { Now = null; Way = null; } foreach (var b in _bags.Values) if (b != null) Destroy(b); }

        void Start()
        {
            int n = 0;
            foreach (var s in IslandMap.Shops) _shops.Add(new Stand { Shop = s, Keeper = Keeper.Create(transform, s.Keeper, 40 + n++ * 3, s.Hat, s.Face, s.Coat) });
            foreach (var f in IslandMap.Fences) Keeper.Create(transform, f, 90 + n++, n % 2 == 0 ? "HatBeanie" : "MafiaHat", "Glasses", "SuitGrey");
            string[] hats = { "HatChef", "CapRed", "HatSombrero", "HatCowboy", "", "HatFez", "BucketGreen", "HatBeanie", "HatPropeller", "HatCone" }, coats = { "", "Dungarees", "HawaiiRed", "HiVis", "", "SuitGrey" };
            for (int i = 0; i < IslandMap.Jobs.Count; i++)
            {
                Vector3 at = IslandMap.Jobs[i].From, p = Beside(at);
                Vector3 to = at - p; to.y = 0;
                _givers.Add(Keeper.Create(transform, new Pose(p, to.sqrMagnitude > 0.01f ? Quaternion.LookRotation(to) : Quaternion.identity), 7 + i * 5, hats[i % hats.Length], i % 4 == 1 ? "FaceMoustache" : "", coats[i % coats.Length]));
            }
        }

        /// <summary>Somewhere to stand next to a sign that isn't in a wall.</summary>
        static Vector3 Beside(Vector3 at)
        {
            for (int i = 0; i < 10; i++)
            {
                Vector3 p = at + Quaternion.Euler(0, i * 36f + 20f, 0) * Vector3.forward * 1.7f;
                RaycastHit hit;
                if (Physics.CheckCapsule(p + Vector3.up * 0.5f, p + Vector3.up * 1.1f, 0.3f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                if (Physics.Raycast(p + Vector3.up * 1f, Vector3.down, out hit, 2f, Layers.WorldMask, QueryTriggerInteraction.Ignore) && hit.normal.y > 0.8f) return hit.point;
            }
            return at + Vector3.forward * 1.7f;
        }

        // ---------------------------------------------------------------- news from the host

        public void Hear(RoundInfo r)
        {
            _jobs.Clear(); _carried.Clear(); _robbed.Clear();
            int stars = 0;
            _hot = _drill = 0f;
            bool open = false;
            foreach (var o in r.Options)
            {
                bool stat = o.StartsWith("stat-");
                if (!stat && !o.StartsWith("job")) continue;
                var p = o.Split(' ');
                int who, nr;
                float x, y;
                if (p.Length < 5 || !int.TryParse(p[1], out who) || !float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out x) || !float.TryParse(p[3], NumberStyles.Float, CultureInfo.InvariantCulture, out y)) continue;
                if (!stat) { if (int.TryParse(p[0].Substring(3), out nr)) _jobs.Add(nr); continue; }
                bool me = who == G.MyId;
                switch (p[0])
                {
                    case "stat-bag": _carried[who] = new Vector3(x, y, 0); break;
                    case "stat-star": if (me) { stars = Mathf.RoundToInt(x); _hot = y; } break;
                    case "stat-drill": if (x > _drill) _drill = x; break;
                    case "stat-rob": _robbed.Add(Mathf.RoundToInt(x)); break;
                    case "stat-vault": open = true; break;
                }
            }
            _stars = stars;
            _open = open;
            for (int i = 0; i < _givers.Count; i++) { bool on = _jobs.Contains(i); if (_givers[i].gameObject.activeSelf != on) _givers[i].gameObject.SetActive(on); }
            for (int i = 0; i < _shops.Count; i++) _shops[i].Keeper.Afraid = _robbed.Contains(i);
            foreach (var id in _bags.Keys.ToList()) if (!_carried.ContainsKey(id)) { if (_bags[id] != null) Destroy(_bags[id]); _bags.Remove(id); }
        }

        /// <summary>The top corner: your money, your bag, your stars.</summary>
        public void Say(StringBuilder sb)
        {
            sb.Append('$').Append(Save.Data.Cash);
            Vector3 v;
            if (_carried.TryGetValue(G.MyId, out v)) sb.Append("   BAG ").Append((int)v.x).Append('/').Append(Underworld.BagHolds);
            if (_stars > 0) sb.Append(_hot > 0.9f || Mathf.Repeat(Time.time, 1f) < 0.6f ? "   WANTED " + new string('*', _stars) : "   WANTED");
            sb.Append('\n');
            if (_drill > 0f && !_open) sb.Append("Drill ").Append((int)(_drill * 100f)).Append(" %\n");
            if (Way.HasValue) { Vector3 d = Way.Value - G.Player.HeadPosition; d.y = 0; sb.Append(WayName).Append("  ").Append((int)d.magnitude).Append(" m\n"); }
        }

        // ---------------------------------------------------------------- where you're going

        public static void Go(Vector3? at, string name)
        {
            Way = at;
            WayName = name;
            if (Now != null) Now.Beam();
        }

        void Beam()
        {
            if (_beam != null) Destroy(_beam.gameObject);
            _beam = null;
            if (!Way.HasValue) return;
            _beam = new GameObject("Waypoint").transform;
            _beam.SetParent(transform, false);
            _beam.position = Way.Value;
            var light = Make.Shape(PrimitiveType.Cylinder, _beam, "Beam", Vector3.up * 40f, new Vector3(0.9f, 40f, 0.9f), "Zone");
            light.layer = Layers.Actor;
            var r = light.GetComponent<Renderer>();
            r.sharedMaterial = Palette.Tinted("Zone", new Color(1f, 0.3f, 0.75f, 0.4f));
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _flag = Icon("flag", _beam, Vector3.up * 3f, 1f);
        }

        static readonly Dictionary<string, Material> Icons = new Dictionary<string, Material>();
        /// <summary>One of the round pictures from the map, standing in the world.</summary>
        public static Transform Icon(string name, Transform on, Vector3 at, float size)
        {
            Material m;
            if (!Icons.TryGetValue(name, out m) || m == null) Icons[name] = m = Holo.IconMat(Resources.Load<Texture2D>("Icons/" + name));
            var q = Make.Shape(PrimitiveType.Quad, on, "Icon", at, new Vector3(size, size, 1f), "Screen");
            q.GetComponent<Renderer>().sharedMaterial = m;
            q.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            q.layer = Layers.Actor;
            return q.transform;
        }

        /// <summary>What there is to steal, for PartyView. False: that isn't loot.</summary>
        public static bool Loot(string look, Transform root, Transform spin)
        {
            if (!look.StartsWith("loot")) return false;
            string what = look.Substring(4);
            int id;
            if (what.StartsWith("gun") && int.TryParse(what.Substring(3), out id))
            {
                var w = Weapons.Get((WeaponId)id);
                if (w == null) return true;
                var g = Make.Model(w.Model, spin);
                if (g != null) { g.transform.localScale *= 1.15f; g.transform.localRotation = Quaternion.Euler(0, 0, 90f); }
                spin.localPosition = Vector3.up * 0.12f;
            }
            else Make.Model(what == "gold" ? "GoldBars" : what == "blue" ? "BlueBananas" : "MoneyBag", spin);
            Layers.SetRecursive(root.gameObject, Layers.Actor);
            return true;
        }

        // ---------------------------------------------------------------- shops

        void Fill(Stand s)
        {
            s.Cash = Save.Data.Cash;
            if (s.Board == null)
            {
                s.Board = WorldBoard.Create(s.Shop.Board, new Vector2(3f, 2.1f), s.Shop.Name, false, transform);
            }
            s.Board.Clear();
            s.Board.ContentLabel("$" + Save.Data.Cash, new Vector2(1.15f, 0.72f), 0.1f, new Color(0.5f, 1f, 0.6f));
            var list = new List<Ware>();
            if (s.Shop.Sells == Goods.Guns) list.AddRange(Underworld.Guns);
            else if (s.Shop.Sells == Goods.Food) list.AddRange(Underworld.Snacks);
            else foreach (var r in Garage) list.Add(new Ware { Name = Rides.Get(r).Name, Item = (int)r, Cost = Price(r) });
            // People who respect you ask less.
            for (int i = 0; i < list.Count; i++) { var o = list[i]; list[i] = new Ware { Name = o.Name, Item = o.Item, Say = o.Say, Cost = Respect.Price(o.Cost, Save.Data.Respect) }; }
            float step = Mathf.Min(0.29f, 1.42f / Mathf.Max(1, (list.Count + 1) / 2 - 1));
            for (int i = 0; i < list.Count; i++)
            {
                var w = list[i];
                bool can = Save.Data.Cash >= w.Cost;
                s.Board.AddButton(w.Name + "   $" + w.Cost, new Vector2(i % 2 == 0 ? -0.74f : 0.74f, 0.47f - i / 2 * step), new Vector2(1.42f, Mathf.Min(0.25f, step - 0.03f)), () => Buy(s, w)).SetStyle(can ? "Button" : "ButtonOff");
            }
            Layers.SetRecursive(s.Board.gameObject, Layers.Actor);
        }
        static readonly SpawnItem[] Garage = { SpawnItem.Skateboard, SpawnItem.Escooter, SpawnItem.Horse, SpawnItem.Ebike, SpawnItem.GoKart, SpawnItem.Quad, SpawnItem.Car, SpawnItem.Jeep, SpawnItem.Supercar, SpawnItem.MonsterTruck, SpawnItem.Plane, SpawnItem.Bomber };
        public static int Price(SpawnItem r)
        {
            switch (r)
            {
                case SpawnItem.Skateboard: return 40; case SpawnItem.Escooter: return 70; case SpawnItem.Horse: return 120; case SpawnItem.Ebike: return 160; case SpawnItem.GoKart: return 180; case SpawnItem.Quad: return 270;
                case SpawnItem.Car: return 360; case SpawnItem.Jeep: return 510; case SpawnItem.Supercar: return 1320; case SpawnItem.MonsterTruck: return 1560; case SpawnItem.Plane: return 1800; default: return 3900;
            }
        }

        void Buy(Stand s, Ware w)
        {
            var me = G.Player;
            if (_stars > 0) { G.ShowHud("\"The police are outside!\nCome back when they've gone\"", 2.2f); return; }
            if (!Save.Profile.Cash(-w.Cost)) { G.ShowHud("Not enough cash", 1.6f); Sfx.Play(Sfx.ClickEmpty, me.HeadPosition, 0.6f); return; }
            Sfx.Play(Sfx.Coin, me.HeadPosition, 0.7f);
            if (s.Shop.Sells == Goods.Guns) { G.Do(new NetAct { Kind = ActKind.Deal, A = IslandMode.Gun, B = w.Item }); G.ShowHud(w.Name + "\nIt's in your slots", 2f); }
            else if (s.Shop.Sells == Goods.Food)
            {
                G.Do(new NetAct { Kind = ActKind.Deal, A = IslandMode.Eat, B = w.Item });
                Sfx.Play(Sfx.Munch, me.HeadPosition, 0.8f);
                if (w.Say == "beer") Woozy.Drink(0.35f);
                else if (w.Say == "fizz") { me.Boost(1.5f, 20f); G.ShowHud("MONKEREX\nYou can hear colours", 2f); }
                else if (w.Say == "pie") { bool bad = Random.value < 0.4f; if (bad) Woozy.Drink(0.6f); G.ShowHud(bad ? "It was the fish.\nIt's always the fish." : "Not bad, actually", 2.4f); }
                else G.ShowHud("Tasty", 1f);
            }
            else { G.Do(new NetAct { Kind = ActKind.Deal, A = IslandMode.Ride, B = w.Item, P = Num.N(s.Shop.Drop), F = s.Shop.DropYaw }); G.ShowHud(w.Name + "\nIt's outside, keys are in", 2.5f); }
            Fill(s);
        }

        /// <summary>Next to a fence: he buys gold plated guns too.</summary>
        void Fence(Pose at, bool near)
        {
            var gun = G.Player.Tools.Gun;
            Vector3 bag;
            bool has = _carried.TryGetValue(G.MyId, out bag) && bag.x > 0f;
            string show = !near ? "" : at.position.x + "|" + gun + "|" + has + bag.y;
            if (show == _fenceShows) return;
            _fenceShows = show;
            if (_fence != null) { _fence.Shut(); _fence = null; }
            if (!near) return;
            Vector3 p = at.position + at.rotation * new Vector3(1.05f, 1.35f, 0.15f);
            _fence = WorldBoard.Create(new Pose(p, at.rotation * Quaternion.Euler(0, -20f, 0)), new Vector2(1.7f, 1f), "NO NAMES", false, transform);
            _fence.transform.localScale = Vector3.one * 0.62f;
            _fence.ContentLabel(has ? "Closer. Give me the bag. $" + (int)bag.y : "Bring me gold, or bananas that glow", new Vector2(0, 0.1f), 0.075f, Color.white);
            int worth = Underworld.Worth(gun);
            if (worth > 0) _fence.AddButton($"SELL THE {Weapons.Get(gun).Name.ToUpperInvariant()}  ${worth}", new Vector2(0, -0.25f), new Vector2(1.55f, 0.28f), () =>
            {
                if (G.Player.Tools.Gun != gun || !G.Player.Tools.Drop(gun)) return;
                Save.Profile.Cash(worth);
                Sfx.Play(Sfx.Coin, G.Player.HeadPosition);
                G.ShowHud("+$" + worth, 2f);
                G.Do(new NetAct { Kind = ActKind.Deal, A = IslandMode.Gold });
            }).SetStyle("Yellow");
            Layers.SetRecursive(_fence.gameObject, Layers.Actor);
        }

        // ---------------------------------------------------------------- every frame

        void Update()
        {
            if (G == null || G.Player == null) return;
            var me = G.Player;
            Vector3 head = me.HeadPosition;
            float dt = Time.deltaTime;
            Bag(me, dt);
            Bags();
            // The vault
            _swing = Mathf.MoveTowards(_swing, _open ? 108f : 0f, dt * 32f);
            if (IslandMap.Vault != null) IslandMap.Vault.localRotation = Quaternion.Euler(0, _swing, 0);
            if (Way.HasValue && _flag != null)
            {
                Vector3 to = _flag.position - head;
                float far = new Vector2(to.x, to.z).magnitude;
                _flag.position = new Vector3(Way.Value.x, Mathf.Max(Way.Value.y + 3f, head.y + far * 0.06f), Way.Value.z);
                _flag.localScale = Vector3.one * Mathf.Clamp(far * 0.055f, 0.8f, 12f);
                if (to.sqrMagnitude > 0.1f) _flag.rotation = Quaternion.LookRotation(to);
                if (far < 6f) { G.ShowHud("You're there", 1.5f); Sfx.Play(Sfx.Bell, head, 0.5f); Go(null, ""); }
            }
            HoldUp(me, head, dt);
            _look -= dt;
            if (_look > 0f) return;
            _look = 0.25f;
            foreach (var s in _shops)
            {
                if (s.Shop.Sells == Goods.Rest || s.Shop.Sells == Goods.Bank) continue;
                bool near = (s.Shop.Board.position - head).sqrMagnitude < 14f * 14f;
                if (near && (s.Board == null || s.Cash != Save.Data.Cash)) Fill(s);
                if (s.Board != null && s.Board.gameObject.activeSelf != near) s.Board.gameObject.SetActive(near);
            }
            bool any = false;
            foreach (var f in IslandMap.Fences) if ((f.position - head).sqrMagnitude < 20f) { any = true; Fence(f, true); }
            if (!any) Fence(default(Pose), false);
        }

        /// <summary>X, only for a moment: the bag comes out, or goes away if it's empty. (Hold it and you go back to the hub.)</summary>
        void Bag(PlayerRig me, float dt)
        {
            bool now = me.InVR ? XRInputs.Primary(XRNode.LeftHand) && XRInputs.Grip(XRNode.LeftHand) < 0.3f && XRInputs.Trigger(XRNode.LeftHand) < 0.3f : Controls.Bag;
            if (now) { _press += dt; return; }
            float was = _press;
            _press = 0f;
            if (was <= 0f || was > 0.6f || me.Dead) return;
            Vector3 bag;
            bool on = _carried.TryGetValue(G.MyId, out bag);
            if (on && bag.x > 0f) { G.ShowHud($"Bag: {(int)bag.x} / {Underworld.BagHolds}, worth ${(int)bag.y}\nTake it to a fence", 2f); return; }
            G.Do(new NetAct { Kind = ActKind.Deal, A = IslandMode.Bag, B = on ? 0 : 1 });
            Sfx.Play(Sfx.Swish, me.HeadPosition, 0.6f);
            G.ShowHud(on ? "Bag away" : "Duffel bag\nTouch what you want to take", 1.8f);
        }

        void Bags()
        {
            foreach (var kv in _carried)
            {
                GameObject b;
                var av = kv.Key == G.MyId ? G.Player.Avatar : G.AvatarOf(kv.Key);
                if (av == null) continue;
                if (!_bags.TryGetValue(kv.Key, out b) || b == null)
                {
                    b = new GameObject("Bag");
                    b.transform.SetParent(av.Body, false);
                    Make.Model("Duffel", b.transform);
                    Layers.SetRecursive(b, av.Body.gameObject.layer);
                    _bags[kv.Key] = b;
                }
                // Across the back, and fatter the more there is in it.
                b.transform.localPosition = new Vector3(0, -0.36f, -0.24f);
                b.transform.localRotation = Quaternion.Euler(0, 0, 14f);
                float fat = 0.62f + 0.035f * kv.Value.x;
                b.transform.localScale = new Vector3(0.72f, fat, fat);
            }
        }

        /// <summary>A gun in somebody's face, for a second: that's a robbery.</summary>
        void HoldUp(PlayerRig me, Vector3 head, float dt)
        {
            var w = Weapons.Get(me.Tools.Gun);
            int at = -1;
            if (w != null && !w.Show && !w.Shines && !me.Dead)
                for (int i = 0; i < _shops.Count; i++)
                {
                    Vector3 to = _shops[i].Keeper.transform.position + Vector3.up * 0.95f - me.AimRay.origin;
                    if (to.sqrMagnitude < (w.Melee ? 10f : 42f) && Vector3.Dot(to.normalized, me.AimRay.direction) > 0.93f && !_robbed.Contains(i)) at = i;
                }
            _aim = at >= 0 ? _aim + dt : 0f;
            if (_aim < 0.9f) return;
            _aim = -4f;
            G.Do(new NetAct { Kind = ActKind.Deal, A = IslandMode.Rob, B = at });
        }

        // ---------------------------------------------------------------- the map in your watch

        static readonly Texture2D[] Drawn = new Texture2D[2];
        const int Wide = 384, High = 240;
        const float Metres = 1.5f;         // one dot of the map
        static Vector2 Middle(bool abroad) => abroad ? new Vector2(-48f, 345f) : new Vector2(-18f, -52f);
        /// <summary>Where on the picture (-0.5 to 0.5) something is.</summary>
        public static Vector2 OnMap(Vector3 p, bool abroad) { var m = Middle(abroad); return new Vector2((p.x - m.x) / (Wide * Metres), (p.z - m.y) / (High * Metres)); }
        public static Vector3 FromMap(Vector2 at, bool abroad) { var m = Middle(abroad); return new Vector3(m.x + at.x * Wide * Metres, 0, m.y + at.y * High * Metres); }

        /// <summary>The island from above: sea, sand, grass, roads and roofs.</summary>
        public static Texture2D Chart(bool abroad)
        {
            int k = abroad ? 1 : 0;
            if (Drawn[k] != null) return Drawn[k];
            var px = new Color32[Wide * High];
            for (int y = 0; y < High; y++)
                for (int x = 0; x < Wide; x++)
                {
                    Vector3 p = FromMap(new Vector2((x + 0.5f) / Wide - 0.5f, (y + 0.5f) / High - 0.5f), abroad);
                    float s = IslandMap.Coast(p.x, p.z);
                    Color c = s < -9f ? new Color(0.10f, 0.36f, 0.56f) : s < 0f ? Color.Lerp(new Color(0.42f, 0.78f, 0.82f), new Color(0.10f, 0.36f, 0.56f), -s / 9f) : s < 9f ? new Color(0.90f, 0.80f, 0.54f) : new Color(0.36f, 0.62f, 0.27f);
                    if (s >= 9f) { float n = Mathf.PerlinNoise(p.x * 0.06f + 9f, p.z * 0.06f + 40f); c = Color.Lerp(c, new Color(0.27f, 0.52f, 0.22f), Mathf.SmoothStep(0f, 1f, n * 1.6f - 0.4f)); }
                    px[y * Wide + x] = c;
                }
            foreach (var b in IslandMap.Built3) Dot(px, new Vector3(b.x, 0, b.z), b.y * 0.62f, new Color32(168, 112, 84, 255), abroad, true);
            foreach (var r in IslandMap.Paved) Dot(px, r, 5.2f, new Color32(245, 240, 225, 255), abroad, false);
            foreach (var r in IslandMap.Paved) Dot(px, r, 3.4f, new Color32(92, 96, 106, 255), abroad, false);
            var t = new Texture2D(Wide, High, TextureFormat.RGBA32, true) { name = "Island map", wrapMode = TextureWrapMode.Clamp };
            t.SetPixels32(px);
            t.Apply(true, true);
            return Drawn[k] = t;
        }

        static void Dot(Color32[] px, Vector3 at, float r, Color32 c, bool abroad, bool square)
        {
            Vector2 m = OnMap(at, abroad);
            int cx = (int)((m.x + 0.5f) * Wide), cy = (int)((m.y + 0.5f) * High), n = Mathf.CeilToInt(r / Metres);
            for (int y = -n; y <= n; y++)
                for (int x = -n; x <= n; x++)
                {
                    int X = cx + x, Y = cy + y;
                    if (X < 0 || Y < 0 || X >= Wide || Y >= High || !square && x * x + y * y > r * r / Metres / Metres) continue;
                    px[Y * Wide + X] = c;
                }
        }

        /// <summary>The MAP page: where you are, what's where, and a tap on something is where you're going.</summary>
        public void Page(WorldBoard menu, System.Action again)
        {
            bool abroad = IslandMap.Abroad(G.Player.HeadPosition);
            Vector2 mid = new Vector2(0, -0.04f), size = new Vector2(2.94f, 1.84f);
            var pic = menu.AddPicture(Chart(abroad), mid, size);
            var hit = pic.AddComponent<BoxCollider>();
            hit.isTrigger = true;
            hit.size = new Vector3(1f, 1f, 0.02f);
            // Anywhere on it: that spot.
            var any = menu.AddButton("", mid, size, () =>
            {
                Vector2 at;
                if (!Pointed(menu, mid, size, out at)) return;
                Vector3 to = FromMap(at, abroad);
                Pick(to, "Waypoint");
                again();
            });
            any.SetStyle("ButtonOff");
            Destroy(hit);
            var icons = new List<KeyValuePair<string, Vector3>>();
            foreach (var p in IslandMap.Places)
            {
                if (IslandMap.Abroad(p.At) != abroad) continue;
                var place = p;
                Put(menu, mid, size, abroad, p.Icon, p.At, 0.17f, 0.125f);
                Vector2 o = OnMap(p.At, abroad);
                menu.AddButton("", mid + Vector2.Scale(o, size), new Vector2(0.17f, 0.17f), () => { Pick(place.At, place.Name); again(); }).SetStyle("ButtonOff");
            }
            foreach (int j in _jobs) if (j < IslandMap.Jobs.Count && IslandMap.Abroad(IslandMap.Jobs[j].From) == abroad) Put(menu, mid, size, abroad, "job", IslandMap.Jobs[j].From, 0.095f, 0.121f);
            if (Way.HasValue && IslandMap.Abroad(Way.Value) == abroad) Put(menu, mid, size, abroad, "flag", Way.Value + Vector3.forward * 5f, 0.2f, 0.131f);
            _mine = Put(menu, mid, size, abroad, "me", G.Player.HeadPosition, 0.13f, 0.135f);
            _shownAbroad = abroad;
            _pageShows = Shows();
            Moved();
            if (TaleView.Now != null && TaleView.Now.To.HasValue && IslandMap.Abroad(TaleView.Now.To.Value) == abroad) Put(menu, mid, size, abroad, "flag", TaleView.Now.To.Value + Vector3.forward * 5f, 0.24f, 0.133f);
            menu.ContentLabel("$" + Save.Data.Cash + "   " + Respect.Names[Respect.Rank(Save.Data.Respect)] + (_stars > 0 ? "    WANTED " + new string('*', _stars) : ""), new Vector2(-1.05f, -1.06f), 0.075f, new Color(0.5f, 1f, 0.6f));
            menu.ContentLabel(Way.HasValue ? WayName : TaleView.Now != null && TaleView.Now.Title != "" ? TaleView.Now.Title : (abroad ? "COCONUT ISLAND" : "BANANA ISLAND") + ":  touch it to set a waypoint", new Vector2(0.05f, -1.06f), 0.066f, Color.white);
            if (Way.HasValue) menu.AddButton("CLEAR", new Vector2(1.18f, -1.05f), new Vector2(0.42f, 0.2f), () => { Go(null, ""); again(); }).SetStyle("Yellow");
        }

        Transform _mine;
        bool _shownAbroad;
        string _pageShows = "";
        string Shows() => _jobs.Count + "|" + _stars + "|" + Save.Data.Cash;

        /// <summary>You, on the map: the arrow goes along. True: something else changed, draw it again.</summary>
        public bool Moved()
        {
            if (_mine == null) return true;
            Vector3 head = G.Player.HeadPosition, f = G.Player.Camera.transform.forward;
            if (IslandMap.Abroad(head) != _shownAbroad || Shows() != _pageShows) return true;
            Vector2 o = OnMap(head, _shownAbroad);
            _mine.localPosition = new Vector3(-Mathf.Clamp(o.x, -0.49f, 0.49f) * 2.94f, -0.04f + Mathf.Clamp(o.y, -0.48f, 0.48f) * 1.84f, 0.135f);
            _mine.localRotation = Quaternion.Euler(0, 180f, 0) * Quaternion.Euler(0, 0, -Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg);
            return false;
        }

        static void Pick(Vector3 to, string name)
        {
            RaycastHit hit;
            if (Physics.Raycast(to + Vector3.up * 60f, Vector3.down, out hit, 80f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) to = hit.point;
            Go(to, name);
            G.ShowHud("Waypoint: " + name, 1.5f);
        }

        static Transform Put(WorldBoard menu, Vector2 mid, Vector2 size, bool abroad, string icon, Vector3 at, float big, float z)
        {
            Vector2 o = OnMap(at, abroad);
            o = new Vector2(Mathf.Clamp(o.x, -0.49f, 0.49f), Mathf.Clamp(o.y, -0.48f, 0.48f));
            var pic = Resources.Load<Texture2D>("Icons/" + icon);
            if (pic == null) pic = Resources.Load<Texture2D>("Icons/flag"); // one missing picture may not take the whole map away
            var q = menu.AddPicture(pic, mid + Vector2.Scale(o, size), new Vector2(big, big));
            q.GetComponent<Renderer>().sharedMaterial = menu.IconOf(pic);
            var l = q.transform.localPosition;
            q.transform.localPosition = new Vector3(l.x, l.y, z);
            return q.transform;
        }

        /// <summary>Where on the picture the finger or the pointer is.</summary>
        static bool Pointed(WorldBoard menu, Vector2 mid, Vector2 size, out Vector2 at)
        {
            var me = G.Player;
            var t = menu.transform;
            Vector3 best = Vector3.zero;
            float near = float.MaxValue;
            if (me.InVR)
                foreach (bool left in new[] { true, false })
                {
                    Vector3 q = t.InverseTransformPoint(PokeButton.Tip(left ? me.LeftHandVisual : me.RightHandVisual, left ? me.LeftFist : me.RightFist));
                    if (Mathf.Abs(q.z - 0.1f) < near && Mathf.Abs(q.x) < 1.7f && Mathf.Abs(q.y) < 1.2f) { near = Mathf.Abs(q.z - 0.1f); best = q; }
                }
            if (near * t.lossyScale.z > 0.07f)
            {
                Vector3 o = t.InverseTransformPoint(me.AimRay.origin), d = t.InverseTransformDirection(me.AimRay.direction);
                at = Vector2.zero;
                if (Mathf.Abs(d.z) < 0.01f) return false;
                best = o + d * ((0.113f - o.z) / d.z);
            }
            at = new Vector2((-best.x - mid.x) / size.x, (best.y - mid.y) / size.y);
            return Mathf.Abs(at.x) <= 0.5f && Mathf.Abs(at.y) <= 0.5f;
        }
    }
}
