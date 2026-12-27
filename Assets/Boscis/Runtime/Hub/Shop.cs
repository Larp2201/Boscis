using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// What's in the shops of the shopping centre: every hat, mask, jacket, gun, pickaxe, bag, ability and monster stands on its shelf with
    /// the price under it. Press the button to buy it, again to wear or use it. On the desk by the lift: your coins, your level, and the next level for sale.
    /// </summary>
    public class Shop : MonoBehaviour
    {
        const float Cell = 0.98f;
        sealed class Shelf { public WorldBoard Board; public List<ShopItem> All, Items; public Transform Models; public float See; public int Per, Page; public int Pages => (All.Count + Per - 1) / Per; }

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
            var guns = ShopCatalog.Of(Slot.Gun).Where(i => !ShopCatalog.Odd.Contains((WeaponId)i.Index) && !ShopCatalog.Heavy.Contains((WeaponId)i.Index)).ToList();
            s.Add(map, "hats", "HATS", ShopCatalog.Of(Slot.Hat).Where(i => i.Bundle == null && i.Price < 180 && !i.Hair).OrderBy(i => i.Price));
            s.Add(map, "hats2", "THE GOOD ONES", ShopCatalog.Of(Slot.Hat).Where(i => i.Bundle == null && i.Price >= 180 && !i.Hair).OrderBy(i => i.Price).Concat(ShopCatalog.Of(Slot.Hat).Where(i => i.Bundle != null)));
            s.Add(map, "barber", "WHAT'LL IT BE?", ShopCatalog.Of(Slot.Hat).Where(i => i.Hair).Take(8));
            s.Add(map, "barber2", "WITH COLOUR", ShopCatalog.Of(Slot.Hat).Where(i => i.Hair).Skip(8));
            s.Add(map, "masks", "MASKS + GLASSES", ShopCatalog.Of(Slot.Face));
            s.Add(map, "jackets", "JACKETS + SHIRTS", ShopCatalog.Of(Slot.Jacket));
            s.Add(map, "guns", "GUNS: YOURS IN THE LAB", guns.Skip(4));
            s.Add(map, "guns2", "SMALL STUFF", guns.Take(4));
            s.Add(map, "bundles", "ALL OF IT AT ONCE", ShopCatalog.Of(Slot.Bundle));
            s.Add(map, "odd", "NOTHING NORMAL", ShopCatalog.Odd.Select(ShopCatalog.For));
            s.Add(map, "heavy", "THINGS TO SWING AND THROW", ShopCatalog.Heavy.Select(ShopCatalog.For));
            s.Add(map, "pickaxes", "PICKAXES", ShopCatalog.Of(Slot.Pickaxe));
            s.Add(map, "pickaxes2", "ORE BAGS", ShopCatalog.Of(Slot.Bag));
            s.Add(map, "abilityshop", "ABILITIES", ShopCatalog.Of(Slot.Ability));
            s.Add(map, "monstershop", "MONSTERS", ShopCatalog.Of(Slot.Monster));
            s.Add(map, "finishers", "FINISHERS", ShopCatalog.Of(Slot.Finisher).Take(8));
            s.Add(map, "finishers2", "THE EXPENSIVE ONES", ShopCatalog.Of(Slot.Finisher).Skip(8));
            int n = 0;
            var hub = map as HubMap;
            if (hub != null)
            {
                string[] caps = { "HatCowboy", "HatSanta", "GoggleGrey", "HatBeanie", "HatPropeller", "HatWizard", "HatMiner" }, faces = { "", "MaskTiki", "", "Glasses", "", "", "" };
                foreach (var k in hub.Keepers) { Keeper.Create(go.transform, k.Value, n + 3, caps[n % 7], faces[n % 7], n == 2 ? "PufferBlack" : ""); n++; }
                Bundle.Build(hub, go.transform);
            }
            s._desk = WorldBoard.Create(map.BoardSpots["desk"], new Vector2(3f, 1.7f), "YOUR COINS", true, go.transform);
            s.Refresh();
            return s;
        }

        void Add(GameMap map, string spot, string title, IEnumerable<ShopItem> what, float see = 13f)
        {
            // The wall at the back is wide enough for eight things, the one at the side for five: more than that goes on the next page.
            var all = what.Where(i => !i.Secret).ToList();
            var shelf = new Shelf { All = all, See = see, Per = Mathf.Min(all.Count, spot.EndsWith("2") ? 5 : 8) };
            int cells = shelf.Per;
            shelf.Board = WorldBoard.Create(map.BoardSpots[spot], new Vector2(cells * Cell + 0.1f, 2.5f), title, true, transform);
            var at = shelf.Board.transform;
            Make.Box(at, "Shelf", new Vector3(0, -0.12f, 0.26f), new Vector3(cells * Cell, 0.05f, 0.42f), "Glass", 0f, false);
            Make.Box(at, "ShelfGlow", new Vector3(0, -0.16f, 0.46f), new Vector3(cells * Cell, 0.03f, 0.03f), "Glow", 0f, false);
            Fill(shelf);
            _shelves.Add(shelf);
        }

        void Turn(Shelf shelf, int by)
        {
            shelf.Page = (shelf.Page + by + shelf.Pages) % shelf.Pages;
            Sfx.Play(Sfx.Whirr, shelf.Board.transform.position, 0.4f);
            Fill(shelf);
            Refresh();
        }

        /// <summary>Puts this page's things on the shelf.</summary>
        void Fill(Shelf shelf)
        {
            if (shelf.Models != null) Destroy(shelf.Models.gameObject);
            var items = shelf.Items = shelf.All.Skip(shelf.Page * shelf.Per).Take(shelf.Per).ToList();
            shelf.Models = new GameObject("Models").transform;
            shelf.Models.SetParent(shelf.Board.transform, false);
            for (int i = 0; i < items.Count; i++)
            {
                var m = Looks.Of(items[i]);
                if (m == null) continue;
                m.transform.SetParent(shelf.Models, false);
                m.transform.localPosition = new Vector3(-X(i, items.Count), 0.24f, 0.27f);
                m.transform.localRotation = Quaternion.Euler(0, items[i].Slot == Slot.Hat || items[i].Slot == Slot.Face || items[i].Slot == Slot.Monster || items[i].Slot == Slot.Jacket ? -14f : items[i].Slot == Slot.Gun ? 82f : 60f, 0);
            }
        }

        static float X(int i, int count) => (i - (count - 1) * 0.5f) * Cell;

        /// <summary>The buttons under the shelves, and the desk.</summary>
        void Refresh()
        {
            var p = Save.Profile;
            foreach (var s in _shelves)
            {
                s.Board.Clear();
                if (s.Pages > 1)
                {
                    var shelf = s;
                    float side = s.Per * Cell * 0.5f - 0.3f;
                    s.Board.AddButton("<", new Vector2(-side, 0.98f), new Vector2(0.42f, 0.24f), () => Turn(shelf, -1)).SetStyle("Yellow");
                    s.Board.AddButton(">", new Vector2(side, 0.98f), new Vector2(0.42f, 0.24f), () => Turn(shelf, 1)).SetStyle("Yellow");
                    s.Board.ContentLabel($"{s.Page + 1} / {s.Pages}", new Vector2(side - 0.5f, 0.98f), 0.07f, Soft);
                }
                for (int i = 0; i < s.Items.Count; i++)
                {
                    var item = s.Items[i];
                    float x = X(i, s.Items.Count);
                    bool owned = p.Owns(item.Id), used = p.Using(item), wear = item.Slot == Slot.Hat || item.Slot == Slot.Face || item.Slot == Slot.Jacket, gun = item.Slot == Slot.Gun, all = item.Slot == Slot.Bundle, film = item.Slot == Slot.Finisher, bundle = item.Bundle != null && !owned;
                    bool level = p.Level >= item.Level, vip = !item.VipOnly || p.Data.Vip;
                    s.Board.ContentLabel(item.Name, new Vector2(x, -0.34f), 0.06f, Color.white);
                    string label = bundle ? "IN A BUNDLE" : all && owned ? used ? "TAKE OFF" : "PUT IT ON" : owned ? used ? wear ? "TAKE OFF" : film ? "TURN OFF" : gun ? "PUT AWAY" : "USING" : wear ? "WEAR" : gun ? "TAKE IT" : "USE" : !vip ? "VIP ONLY" : !level ? "LEVEL " + item.Level : item.Price + " COINS";
                    s.Board.AddButton(label, new Vector2(x, -0.6f), new Vector2(Cell - 0.12f, 0.27f), () => Press(item))
                        .SetStyle(bundle ? "ButtonOff" : owned ? used ? "ButtonOn" : "Button" : vip && level && p.Data.Bananas >= item.Price ? "Yellow" : "ButtonOff");
                    if (!string.IsNullOrEmpty(item.Tip)) s.Board.ContentLabel(SidePanel.Wrap(item.Tip, 17), new Vector2(x, -0.97f), 0.05f, Soft);
                }
            }
            _desk.Clear();
            _desk.Title.text = p.Data.Bananas + " COINS";
            int from = Levels.XpFor(p.Level), to = Levels.XpFor(p.Level + 1);
            bool top = p.Level >= Levels.Max;
            _desk.ContentLabel(top ? $"LEVEL {p.Level}: that's the top!" : $"LEVEL {p.Level}     {p.Data.Xp - from} / {to - from} XP", new Vector2(0, 0.33f), 0.1f, Color.white);
            if (!top) _desk.AddButton($"BUY LEVEL {p.Level + 1}:  {p.NextLevelPrice} COINS", new Vector2(0, -0.08f), new Vector2(2.6f, 0.36f), BuyLevel).SetStyle(p.Data.Bananas >= p.NextLevelPrice ? "Yellow" : "ButtonOff");
        }

        void BuyLevel()
        {
            if (Save.Profile.BuyLevel() == BuyResult.Bought) { Sfx.Play(Sfx.Win, _desk.transform.position); G.ShowHud($"LEVEL {Save.Profile.Level}!", 2f); }
            else G.ShowHud("Not enough coins.\nDig some up in the mine!", 2f);
        }

        void Press(ShopItem item)
        {
            var p = Save.Profile;
            bool all = item.Slot == Slot.Bundle;
            if (item.Bundle != null && !p.Owns(item.Id)) { G.ShowHud(item.Bundle == ShopCatalog.Roadman ? "That comes with the bundle on the stage.\nIt's free!" : "That comes with the " + item.Bundle + " bundle,\nupstairs in THE FULL SET", 2.5f); return; }
            if (p.Owns(item.Id))
            {
                p.ToggleEquip(item.Id);
                if (all) G.Player.Tools.LabGuns();
                if (all || item.Slot == Slot.Ability || item.Slot == Slot.Monster || item.Slot == Slot.Finisher) G.SendPicks();
                if (item.Slot == Slot.Finisher && p.Using(item)) G.ShowHud(item.Name + "\nyour next last hit in PvP", 2.5f);
                if (item.Slot == Slot.Pickaxe) G.Player.Tools.Repaint();
                if (item.Slot == Slot.Gun) { G.Player.Tools.LabGuns(); if (p.Using(item)) G.ShowHud(item.Name + " is on you now, as long as you're in the lab", 2.5f); }
                return;
            }
            switch (p.Buy(item.Id))
            {
                case BuyResult.Bought:
                    Sfx.Play(Sfx.Coin, transform.position);
                    if (!all) p.ToggleEquip(item.Id); // a bundle is yours, what you wear of it is up to you
                    if (all || item.Slot == Slot.Ability || item.Slot == Slot.Monster || item.Slot == Slot.Finisher) G.SendPicks();
                    if (item.Slot == Slot.Pickaxe) G.Player.Tools.Repaint();
                    if (item.Slot == Slot.Gun) G.Player.Tools.LabGuns();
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
            string now = d.Bananas + "|" + d.Xp + "|" + d.Owned.Count + d.Hat + d.Face + d.Jacket + string.Join(",", d.Guns.Select(g => g.ToString()).ToArray()) + d.Pickaxe + d.Bag + d.Ability + "," + d.Monster + "," + d.Finisher + d.Vip;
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
