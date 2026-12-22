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
            s.Add(map, "abilityshop", "ABILITIES", Slot.Ability, 20f, 0.97f);
            s.Add(map, "monstershop", "MONSTERS", Slot.Monster, 14f, 0.97f);
            s._desk = WorldBoard.Create(map.BoardSpots["desk"], new Vector2(3f, 1.7f), "YOUR COINS", true, go.transform);
            s.Refresh();
            return s;
        }

        void Add(GameMap map, string spot, string title, Slot slot, float see, float scale = 1f)
        {
            var items = ShopCatalog.Of(slot).Where(i => !i.Secret).ToList();
            var shelf = new Shelf { Items = items, See = see };
            shelf.Board = WorldBoard.Create(map.BoardSpots[spot], new Vector2(items.Count * Cell + 0.1f, 2.5f), title, true, transform);
            var at = shelf.Board.transform;
            Make.Box(at, "Shelf", new Vector3(0, -0.12f, 0.26f), new Vector3(items.Count * Cell, 0.05f, 0.42f), "Glass", 0f, false);
            Make.Box(at, "ShelfGlow", new Vector3(0, -0.16f, 0.46f), new Vector3(items.Count * Cell, 0.03f, 0.03f), "Glow", 0f, false);
            shelf.Models = new GameObject("Models").transform;
            shelf.Models.SetParent(at, false);
            for (int i = 0; i < items.Count; i++)
            {
                var m = Looks.Of(items[i]);
                if (m == null) continue;
                m.transform.SetParent(shelf.Models, false);
                m.transform.localPosition = new Vector3(-X(i, items.Count), 0.24f, 0.27f);
                m.transform.localRotation = Quaternion.Euler(0, slot == Slot.Hat || slot == Slot.Face || slot == Slot.Monster ? -14f : 60f, 0);
            }
            at.localScale = Vector3.one * scale; // the long shelves have to share a wall
            _shelves.Add(shelf);
        }

        static float X(int i, int count) => (i - (count - 1) * 0.5f) * Cell;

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
                    if (!string.IsNullOrEmpty(item.Tip)) s.Board.ContentLabel(SidePanel.Wrap(item.Tip, 17), new Vector2(x, -0.97f), 0.05f, Soft);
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
