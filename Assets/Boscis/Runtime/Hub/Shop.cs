using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// The walk-in shop: every hat, mask, pickaxe, bag, ability and monster stands on its shelf with the price under it.
    /// Press the button to buy it, again to wear or use it. In the middle: your coins, your level, and the next level for sale.
    /// </summary>
    public class Shop : MonoBehaviour
    {
        const float Cell = 0.98f;
        sealed class Shelf { public WorldBoard Board; public List<ShopItem> Items; public Transform Models; public float See; }

        readonly List<Shelf> _shelves = new List<Shelf>();
        WorldBoard _desk;
        string _shown = "";
        float _wait;
        static readonly Color Gold = new Color(1f, 0.85f, 0.3f), Soft = new Color(0.85f, 0.9f, 1f);
        static Game G => Game.Instance;

        public static Shop Build(GameMap map, Transform parent)
        {
            var go = new GameObject("Shop");
            go.transform.SetParent(parent, false);
            var s = go.AddComponent<Shop>();
            s.Add(map, "hats", "HATS", Slot.Hat, 24f);
            s.Add(map, "masks", "MASKS + GLASSES", Slot.Face, 24f);
            s.Add(map, "pickaxes", "PICKAXES", Slot.Pickaxe, 20f);
            s.Add(map, "bags", "ORE BAGS", Slot.Bag, 20f);
            s.Add(map, "abilityshop", "ABILITIES", Slot.Ability, 20f);
            s.Add(map, "monstershop", "MONSTERS", Slot.Monster, 14f);
            s._desk = WorldBoard.Create(map.BoardSpots["desk"], new Vector2(3f, 1.7f), "YOUR COINS", true, go.transform);
            s.Refresh();
            return s;
        }

        void Add(GameMap map, string spot, string title, Slot slot, float see)
        {
            var items = ShopCatalog.Of(slot).ToList();
            var shelf = new Shelf { Items = items, See = see };
            shelf.Board = WorldBoard.Create(map.BoardSpots[spot], new Vector2(items.Count * Cell + 0.1f, 2.5f), title, true, transform);
            var at = shelf.Board.transform;
            Make.Box(at, "Shelf", new Vector3(0, -0.12f, 0.26f), new Vector3(items.Count * Cell, 0.05f, 0.42f), "Glass", 0f, false);
            Make.Box(at, "ShelfGlow", new Vector3(0, -0.16f, 0.46f), new Vector3(items.Count * Cell, 0.03f, 0.03f), "Glow", 0f, false);
            shelf.Models = new GameObject("Models").transform;
            shelf.Models.SetParent(at, false);
            for (int i = 0; i < items.Count; i++)
            {
                var m = Look(items[i]);
                if (m == null) continue;
                m.transform.SetParent(shelf.Models, false);
                m.transform.localPosition = new Vector3(-X(i, items.Count), 0.24f, 0.27f);
                m.transform.localRotation = Quaternion.Euler(0, slot == Slot.Hat || slot == Slot.Face || slot == Slot.Monster ? -14f : 60f, 0);
            }
            _shelves.Add(shelf);
        }

        static float X(int i, int count) => (i - (count - 1) * 0.5f) * Cell;

        /// <summary>A small copy of it to put on the shelf, about 55 cm big and with its middle at zero.</summary>
        static GameObject Look(ShopItem i)
        {
            var holder = new GameObject("Look_" + i.Id);
            GameObject go;
            float size = 0.56f;
            switch (i.Slot)
            {
                case Slot.Hat:
                case Slot.Face: go = Make.Model(i.Id, holder.transform); size = 0.42f; break;
                case Slot.Pickaxe: go = ToolBelt.BuildTool(ToolKind.Pickaxe, WeaponId.None, i); size = 0.62f; break;
                case Slot.Bag: go = Make.Model("OreBag", holder.transform); size = i.Index > 10 ? 0.5f : 0.36f; break;
                case Slot.Monster: go = MonsterVisual.Create(holder.transform, (MonsterKind)i.Index, i.Index).gameObject; break;
                default: go = AbilityLook((Ability)i.Index, holder.transform); break;
            }
            if (go == null) { Destroy(holder); return null; }
            go.transform.SetParent(holder.transform, false);
            // Name tags and the soft shadow on the floor don't belong on a shelf.
            foreach (var s in go.GetComponentsInChildren<BlobShadow>(true)) DestroyImmediate(s.gameObject);
            foreach (var t in go.GetComponentsInChildren<TextMesh>(true)) DestroyImmediate(t.gameObject);
            var look = go.GetComponent<MonsterVisual>();
            if (look != null) look.Animate(0f, false);
            var b = Make.RenderBounds(go.transform);
            float k = size / Mathf.Max(0.01f, Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)));
            go.transform.localScale *= k;
            go.transform.localPosition = (go.transform.position - b.center) * k;
            foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
            return holder;
        }

        static GameObject AbilityLook(Ability a, Transform parent)
        {
            if (a == Ability.BananaGun) return ToolBelt.BuildTool(ToolKind.Weapon, WeaponId.BananaGun, null);
            var go = new GameObject("Ability");
            go.transform.SetParent(parent, false);
            if (a == Ability.Parry)
            {
                Make.Shape(PrimitiveType.Sphere, go.transform, "Shield", Vector3.zero, new Vector3(0.5f, 0.6f, 0.1f), "NeonBlue");
                Make.Shape(PrimitiveType.Sphere, go.transform, "Boss", Vector3.forward * 0.03f, new Vector3(0.36f, 0.45f, 0.1f), "Hull");
                Make.Box(go.transform, "Bar", Vector3.forward * 0.07f, new Vector3(0.06f, 0.36f, 0.05f), "NeonBlue", 0f, false);
                Make.Box(go.transform, "Bar2", Vector3.forward * 0.07f, new Vector3(0.26f, 0.06f, 0.05f), "NeonBlue", 0f, false);
            }
            else if (a == Ability.SuperSpeed)
            {
                for (int i = 0; i < 3; i++)
                    foreach (int s in new[] { -1, 1 })
                    {
                        var bar = Make.Box(go.transform, "Arrow", new Vector3(i * 0.18f, s * 0.1f, 0), new Vector3(0.28f, 0.08f, 0.06f), "NeonGreen", 0f, false);
                        bar.transform.localRotation = Quaternion.Euler(0, 0, -s * 45f);
                    }
            }
            else
            {
                Make.Box(go.transform, "Bar", Vector3.zero, new Vector3(0.7f, 0.05f, 0.05f), "Metal", 0f, false);
                foreach (int s in new[] { -1, 1 })
                    for (int i = 0; i < 2; i++)
                    {
                        var disc = Make.Shape(PrimitiveType.Cylinder, go.transform, "Plate", new Vector3(s * (0.22f + i * 0.08f), 0, 0), new Vector3(0.44f - i * 0.12f, 0.03f, 0.44f - i * 0.12f), i == 0 ? "Red" : "HullDark");
                        disc.transform.localRotation = Quaternion.Euler(0, 0, 90f);
                    }
            }
            return go;
        }

        /// <summary>The buttons under the shelves, and the desk.</summary>
        void Refresh()
        {
            var p = Save.Profile;
            foreach (var s in _shelves)
            {
                s.Board.Clear();
                for (int i = 0; i < s.Items.Count; i++)
                {
                    var item = s.Items[i];
                    float x = X(i, s.Items.Count);
                    bool owned = p.Owns(item.Id), used = p.Using(item), wear = item.Slot == Slot.Hat || item.Slot == Slot.Face;
                    bool level = p.Level >= item.Level, vip = !item.VipOnly || p.Data.Vip;
                    s.Board.ContentLabel(item.Name, new Vector2(x, -0.34f), 0.06f, Color.white);
                    string label = owned ? used ? wear ? "TAKE OFF" : "USING" : wear ? "WEAR" : "USE" : !vip ? "VIP ONLY" : !level ? "LEVEL " + item.Level : item.Price + " COINS";
                    s.Board.AddButton(label, new Vector2(x, -0.6f), new Vector2(Cell - 0.12f, 0.27f), () => Press(item))
                        .SetStyle(owned ? used ? "ButtonOn" : "Button" : vip && level && p.Data.Bananas >= item.Price ? "Yellow" : "ButtonOff");
                    if (!string.IsNullOrEmpty(item.Tip)) s.Board.ContentLabel(Wrap(item.Tip, 17), new Vector2(x, -0.97f), 0.05f, Soft);
                }
            }
            _desk.Clear();
            _desk.Title.text = p.Data.Bananas + " COINS";
            int from = Levels.XpFor(p.Level), to = Levels.XpFor(p.Level + 1);
            bool top = p.Level >= Levels.Max;
            _desk.ContentLabel(top ? $"LEVEL {p.Level}: that's the top!" : $"LEVEL {p.Level}     {p.Data.Xp - from} / {to - from} XP", new Vector2(0, 0.33f), 0.1f, Color.white);
            if (!top) _desk.AddButton($"BUY LEVEL {p.Level + 1}:  {p.NextLevelPrice} COINS", new Vector2(0, -0.08f), new Vector2(2.6f, 0.36f), BuyLevel).SetStyle(p.Data.Bananas >= p.NextLevelPrice ? "Yellow" : "ButtonOff");
            _desk.ContentLabel("Coins: dig them up in the mine.\nLevels: daily quests, or buy them here.", new Vector2(0, -0.54f), 0.068f, Gold);
        }

        /// <summary>Break a line where it gets too long for its spot on the shelf.</summary>
        static string Wrap(string text, int most)
        {
            var b = new System.Text.StringBuilder();
            int line = 0;
            foreach (var w in text.Split(' '))
            {
                if (line > 0 && line + 1 + w.Length > most) { b.Append('\n'); line = 0; }
                else if (line > 0) { b.Append(' '); line++; }
                b.Append(w);
                line += w.Length;
            }
            return b.ToString();
        }

        void BuyLevel()
        {
            if (Save.Profile.BuyLevel() == BuyResult.Bought) { Sfx.Play(Sfx.Win, _desk.transform.position); G.ShowHud($"LEVEL {Save.Profile.Level}!", 2f); }
            else G.ShowHud("Not enough coins.\nDig some up in the mine!", 2f);
        }

        void Press(ShopItem item)
        {
            var p = Save.Profile;
            if (p.Owns(item.Id))
            {
                p.ToggleEquip(item.Id);
                if (item.Slot == Slot.Ability || item.Slot == Slot.Monster) G.SendPicks();
                if (item.Slot == Slot.Pickaxe) G.Player.Tools.Repaint();
                return;
            }
            switch (p.Buy(item.Id))
            {
                case BuyResult.Bought:
                    Sfx.Play(Sfx.Coin, transform.position);
                    p.ToggleEquip(item.Id);
                    if (item.Slot == Slot.Ability || item.Slot == Slot.Monster) G.SendPicks();
                    if (item.Slot == Slot.Pickaxe) G.Player.Tools.Repaint();
                    G.ShowHud("Bought: " + item.Name + "!", 2f);
                    break;
                case BuyResult.NotEnoughBananas: G.ShowHud($"You need {item.Price - p.Data.Bananas} more coins.\nDig some up in the mine!", 2f); break;
                case BuyResult.VipOnly: G.ShowHud("VIP only. There's a badge in a room\nyou're not supposed to get into...", 2.5f); break;
                case BuyResult.LevelTooLow: G.ShowHud($"You need level {item.Level}.\nDo quests, or buy levels at the desk", 2.5f); break;
            }
        }

        void Update()
        {
            _wait -= Time.deltaTime;
            if (_wait > 0f || G == null || G.Player == null) return;
            _wait = 0.2f;
            var d = Save.Data;
            string now = d.Bananas + "|" + d.Xp + "|" + d.Owned.Count + d.Hat + d.Face + d.Pickaxe + d.Bag + d.Ability + "," + d.Monster + d.Vip;
            if (now != _shown) { _shown = now; Refresh(); }
            // Only draw what's close enough to look at.
            foreach (var s in _shelves)
            {
                bool near = (s.Board.transform.position - G.Player.HeadPosition).sqrMagnitude < s.See * s.See;
                if (s.Models.gameObject.activeSelf != near) s.Models.gameObject.SetActive(near);
            }
        }
    }
}
