using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Boscis.Core
{
    public enum Slot { Tank, Bag, Fins, Lamp, Monster }

    public sealed class ShopItem
    {
        public string Id { get; }
        public string Name { get; }
        public int Price { get; }
        public Slot Slot { get; }
        public string Tip { get; }
        /// <summary>Which monster this is, or how good the gear is.</summary>
        public int Index { get; }
        public ShopItem(string id, string name, int price, Slot slot, int index, string tip) { Id = id; Name = name; Price = price; Slot = slot; Index = index; Tip = tip; }
        /// <summary>Everybody starts with the free things.</summary>
        public bool Free => Price == 0;
    }

    /// <summary>What the submarine's locker sells: gear that lets you go deeper and come back with more, and monsters to be. Price 0 = you start with it.</summary>
    public static class ShopCatalog
    {
        public static readonly IReadOnlyList<ShopItem> All = new[]
        {
            new ShopItem("Tank1", "Old Tank", 0, Slot.Tank, 75, "75 seconds of air"),
            new ShopItem("Tank2", "Steel Tank", 300, Slot.Tank, 120, "Two minutes of air"),
            new ShopItem("Tank3", "Twin Tanks", 1100, Slot.Tank, 190, "Over three minutes of air"),
            new ShopItem("Bag1", "Net", 0, Slot.Bag, 2, "Holds 2 packages"),
            new ShopItem("Bag2", "Big Net", 250, Slot.Bag, 4, "Holds 4 packages"),
            new ShopItem("Bag3", "Haul Net", 900, Slot.Bag, 7, "Holds 7 packages"),
            new ShopItem("Fins1", "Bare Hands", 0, Slot.Fins, 100, "You swim as well as you swim"),
            new ShopItem("Fins2", "Hand Fins", 400, Slot.Fins, 130, "Every stroke takes you further"),
            new ShopItem("Lamp1", "Diving Lamp", 0, Slot.Lamp, 9, "You see what's right in front of you"),
            new ShopItem("Lamp2", "Deep Lamp", 500, Slot.Lamp, 16, "You see it coming"),
            Beast(MonsterKind.Brute, 0), Beast(MonsterKind.Crawler, 120), Beast(MonsterKind.Mimic, 200), Beast(MonsterKind.BunBun, 250),
            Beast(MonsterKind.Wilt, 320), Beast(MonsterKind.Swarm, 400), Beast(MonsterKind.Statue, 550), Beast(MonsterKind.Stitches, 600), Beast(MonsterKind.Partygoer, 650),
            Beast(MonsterKind.Gnash, 700), Beast(MonsterKind.Longneck, 750), Beast(MonsterKind.Sporeback, 800), Beast(MonsterKind.Clown, 850), Beast(MonsterKind.Diver, 900),
            Beast(MonsterKind.Shard, 950), Beast(MonsterKind.Conductor, 1000), Beast(MonsterKind.Bacteria, 1100), Beast(MonsterKind.Cinder, 1200), Beast(MonsterKind.Lurch, 1300),
            Beast(MonsterKind.Wyrm, 1600), Beast(MonsterKind.Umbra, 1800), Beast(MonsterKind.Krampus, 2000), Beast(MonsterKind.Wendigo, 2200), Beast(MonsterKind.Warden, 2600),
        };

        static ShopItem Beast(MonsterKind k, int price) { var m = Monsters.Get(k); return new ShopItem("Monster" + k, m.Name, price, Slot.Monster, (int)k, m.Tip); }

        public static ShopItem Get(string id) => All.FirstOrDefault(i => i.Id == id);
        public static IEnumerable<ShopItem> Of(Slot s) => All.Where(i => i.Slot == s);
        public static ShopItem For(MonsterKind k) => All.FirstOrDefault(i => i.Slot == Slot.Monster && i.Index == (int)k);
    }

    /// <summary>The yellow packages on the sea floor: the deeper and the heavier, the more they pay.</summary>
    public static class Packages
    {
        public enum Size { Small, Big, Black }
        /// <summary>Coins for one, from so many metres under the submarine.</summary>
        public static int Worth(Size size, float depth) => (int)Math.Round((size == Size.Black ? 120 : size == Size.Big ? 45 : 20) * (1f + Math.Max(0f, Math.Min(60f, depth)) / 30f));
        /// <summary>How much of a stroke is left with so many on your back.</summary>
        public static float Drag(int carried) => Math.Max(0.55f, 1f - carried * 0.07f);
        /// <summary>What lies there: nearly always a small one close by, and the good ones far down.</summary>
        public static Size Roll(Random rng, float depth)
        {
            double r = rng.NextDouble() + depth / 90.0;
            return r > 1.28 ? Size.Black : r > 0.8 ? Size.Big : Size.Small;
        }
    }

    /// <summary>Everything that's saved between sessions.</summary>
    [Serializable]
    public class SaveData
    {
        public string Name = "MONKEY";
        public int R = 7, G = 3, B = 1;           // colour code digits 0-9
        public int Coins = 0;
        public List<string> Owned = new List<string>();
        public bool Gore = true;
        public bool BotVoices = true;
        public bool Music = true;
        public bool Comfort = true;              // darker edges when you go really fast
        public int WayOut;                       // THE WAY OUT: the level you wake up in (Core.WayOut)
        public int WayOuts;                      // how often you got all the way out
        public int Monster;                      // which monster you play in Be the Monster
        public bool SnapTurn = true;
        public float Volume = 1f;
        public int Graphics;                     // Core.Style: 0 = by itself, 1 = fast, 2 = pretty, 3 = epic, 4 = what you put together yourself
        public int Headset;                      // Core.Headset: what you said you play on
        public int OwnLook;                      // Look.Pack
        public bool AskedHeadset;
        public bool ShowFps;
        /// <summary>0 off, 1 a bit, 2 lots.</summary>
        public int MotionBlur;
        public int HandTilt, HandRoll;           // VR: turn the hands on your controllers, in steps of 15 degrees
        public bool SelfRip;                     // may you tear off your own arms and nose?
        public bool Voice;                       // microphone on in rooms
        public bool MimicVoice = true;           // the Mimic may replay what you said this match
        public int Packages, Deepest, Taken;     // ever: brought home, how deep, and how often something got you out there
    }

    public enum BuyResult { Bought, AlreadyOwned, NotEnoughCoins, Unknown }

    /// <summary>Coins, the locker and the colour code: rules only, no Unity.</summary>
    public sealed class Profile
    {
        public SaveData Data { get; }
        public event Action Changed;

        public Profile(SaveData data)
        {
            Data = data ?? new SaveData();
            if (Data.Owned == null) Data.Owned = new List<string>();
            // Never point at a monster that isn't yours.
            if (!Has((MonsterKind)Data.Monster)) Data.Monster = (int)MonsterKind.Brute;
        }

        public bool Has(MonsterKind k) { var i = ShopCatalog.For(k); return i != null && Owns(i.Id); }

        /// <summary>The best one you own of this kind of gear.</summary>
        public int Best(Slot s) => ShopCatalog.Of(s).Where(i => Owns(i.Id)).Max(i => i.Index);
        public float Air => Best(Slot.Tank);
        public int Room => Best(Slot.Bag);
        public float Stroke => Best(Slot.Fins) / 100f;
        public float Light => Best(Slot.Lamp);

        public void AddCoins(int amount)
        {
            if (amount <= 0) return;
            Data.Coins = Math.Min(999999, Data.Coins + amount);
            Changed?.Invoke();
        }

        public bool Spend(int amount)
        {
            if (amount < 0 || Data.Coins < amount) return false;
            Data.Coins -= amount;
            Changed?.Invoke();
            return true;
        }

        public bool Owns(string id)
        {
            var i = ShopCatalog.Get(id);
            return i != null && (i.Free || Data.Owned.Contains(id));
        }

        public BuyResult Buy(string id)
        {
            var item = ShopCatalog.Get(id);
            if (item == null) return BuyResult.Unknown;
            if (Owns(id)) return BuyResult.AlreadyOwned;
            if (!Spend(item.Price)) return BuyResult.NotEnoughCoins;
            Data.Owned.Add(id);
            Changed?.Invoke();
            return BuyResult.Bought;
        }

        /// <summary>Be this monster from now on, if it's yours.</summary>
        public bool Pick(MonsterKind k)
        {
            if (!Has(k)) return false;
            Data.Monster = (int)k;
            Changed?.Invoke();
            return true;
        }

        /// <summary>For the automatic playtest.</summary>
        public void UnlockAll()
        {
            foreach (var i in ShopCatalog.All) if (!Owns(i.Id)) Data.Owned.Add(i.Id);
            Changed?.Invoke();
        }

        public void SetName(string name) { Data.Name = Names.Clean(name, "MONKEY"); Changed?.Invoke(); }

        /// <summary>How much red (0), green (1) or blue (2), from 1 to 10.</summary>
        public void SetColorLevel(int channel, int level)
        {
            int digit = Math.Max(0, Math.Min(9, level - 1));
            if (channel == 0) Data.R = digit;
            else if (channel == 1) Data.G = digit;
            else Data.B = digit;
            Changed?.Invoke();
        }
        public int ColorLevel(int channel) => (channel == 0 ? Data.R : channel == 1 ? Data.G : Data.B) + 1;

        /// <summary>Colour as 0..1 floats from the 0..9 code (like Gorilla Tag).</summary>
        public static void ColorFromCode(int r, int g, int b, out float fr, out float fg, out float fb)
        {
            fr = Math.Max(0, Math.Min(9, r)) / 9f;
            fg = Math.Max(0, Math.Min(9, g)) / 9f;
            fb = Math.Max(0, Math.Min(9, b)) / 9f;
        }

        /// <summary>You got out of a level of the Backrooms: this is where you wake up next time. Past the last one: out, and back to the start.</summary>
        public void WayTo(int level)
        {
            if (level >= WayOut.Stops.Count) { Data.WayOut = 0; Data.WayOuts++; }
            else Data.WayOut = Math.Max(WayOut.Clamp(Data.WayOut), WayOut.Clamp(level));
            Changed?.Invoke();
        }

        /// <summary>For settings changed straight on Data.</summary>
        public void Touch() => Changed?.Invoke();
    }

    public static class Names
    {
        public const int MaxLength = 12;

        /// <summary>Uppercase letters, digits and spaces only, trimmed and length-capped.</summary>
        public static string Clean(string s, string fallback)
        {
            if (string.IsNullOrEmpty(s)) return fallback;
            var sb = new StringBuilder();
            foreach (char c in s.ToUpperInvariant())
            {
                if ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == ' ') sb.Append(c);
                if (sb.Length >= MaxLength) break;
            }
            var r = sb.ToString().Trim();
            return r.Length == 0 ? fallback : r;
        }
    }

    public static class RoomCodes
    {
        public const int MaxLength = 10;

        /// <summary>A–Z and 0–9 only, 1–10 characters. Returns null when there's nothing usable.</summary>
        public static string Normalize(string code)
        {
            if (string.IsNullOrEmpty(code)) return null;
            var sb = new StringBuilder();
            foreach (char c in code.ToUpperInvariant())
                if ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9'))
                {
                    sb.Append(c);
                    if (sb.Length >= MaxLength) break;
                }
            return sb.Length == 0 ? null : sb.ToString();
        }
    }
}
