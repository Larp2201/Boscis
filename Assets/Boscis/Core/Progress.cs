using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Boscis.Core
{
    public enum Slot { Hat, Face }

    public sealed class ShopItem
    {
        public string Id { get; }
        public string Name { get; }
        public int Price { get; }
        public Slot Slot { get; }
        public bool VipOnly { get; }
        public ShopItem(string id, string name, int price, Slot slot, bool vipOnly = false)
        {
            Id = id; Name = name; Price = price; Slot = slot; VipOnly = vipOnly;
        }
    }

    public static class ShopCatalog
    {
        public static readonly IReadOnlyList<ShopItem> All = new[]
        {
            new ShopItem("HatParty", "Party Hat", 25, Slot.Hat),
            new ShopItem("HatBeanie", "Beanie", 40, Slot.Hat),
            new ShopItem("HatCowboy", "Cowboy Hat", 75, Slot.Hat),
            new ShopItem("HatPropeller", "Propeller Cap", 120, Slot.Hat),
            new ShopItem("Glasses", "Sunglasses", 60, Slot.Face),
            new ShopItem("HatCrown", "Gold Crown", 500, Slot.Hat, vipOnly: true),
        };

        public static ShopItem Get(string id) => All.FirstOrDefault(i => i.Id == id);
    }

    /// <summary>Everything that's saved between sessions.</summary>
    [Serializable]
    public class SaveData
    {
        public string Name = "MONKEY";
        public int R = 7, G = 3, B = 1;           // colour code digits 0-9
        public int Bananas = 50;
        public List<string> Owned = new List<string>();
        public string Hat = "";
        public string Face = "";
        public bool Vip;
        public bool Gore = true;
        public int StoryUnlocked = 1;            // highest story level you can play (1..3)
        public int StoryCompleted;               // highest finished
        public int MiningXp;
        public int Ability;                      // which PvP ability you use
        public int Monster;                      // which monster you play in Be the Monster
        public bool Shadows = true;
        public bool SnapTurn = true;
        public bool LongArms;                    // hands reach further than your real ones
        public bool SelfRip;                     // may you tear off your own arms and nose?
        public bool Voice;                       // microphone on in rooms
        public bool MimicVoice = true;           // the Mimic may replay what you said this match
        public int QuestDay = -1;
        public int[] QuestProgress = new int[3];
        public bool[] QuestClaimed = new bool[3];
    }

    public enum BuyResult { Bought, AlreadyOwned, NotEnoughBananas, VipOnly, Unknown }

    /// <summary>Bananas, shop, equipping and the colour code: rules only, no Unity.</summary>
    public sealed class Profile
    {
        public SaveData Data { get; }
        public event Action Changed;

        public Profile(SaveData data) { Data = data ?? new SaveData(); }

        public void AddBananas(int amount)
        {
            if (amount <= 0) return;
            Data.Bananas = Math.Min(999999, Data.Bananas + amount);
            Changed?.Invoke();
        }

        public bool Spend(int amount)
        {
            if (amount < 0 || Data.Bananas < amount) return false;
            Data.Bananas -= amount;
            Changed?.Invoke();
            return true;
        }

        public bool Owns(string id) => Data.Owned.Contains(id);

        public BuyResult Buy(string id)
        {
            var item = ShopCatalog.Get(id);
            if (item == null) return BuyResult.Unknown;
            if (Owns(id)) return BuyResult.AlreadyOwned;
            if (item.VipOnly && !Data.Vip) return BuyResult.VipOnly;
            if (!Spend(item.Price)) return BuyResult.NotEnoughBananas;
            Data.Owned.Add(id);
            Changed?.Invoke();
            return BuyResult.Bought;
        }

        /// <summary>Equip an owned item, or take it off if it's already on.</summary>
        public bool ToggleEquip(string id)
        {
            var item = ShopCatalog.Get(id);
            if (item == null || !Owns(id)) return false;
            if (item.Slot == Slot.Hat) Data.Hat = Data.Hat == id ? "" : id;
            else Data.Face = Data.Face == id ? "" : id;
            Changed?.Invoke();
            return true;
        }

        public void SetName(string name)
        {
            Data.Name = Names.Clean(name, "MONKEY");
            Changed?.Invoke();
        }

        public void SetColorDigit(int channel, int digit)
        {
            digit = Math.Max(0, Math.Min(9, digit));
            if (channel == 0) Data.R = digit;
            else if (channel == 1) Data.G = digit;
            else Data.B = digit;
            Changed?.Invoke();
        }

        /// <summary>Colour as 0..1 floats from the 0..9 code (like Gorilla Tag).</summary>
        public static void ColorFromCode(int r, int g, int b, out float fr, out float fg, out float fb)
        {
            fr = Math.Max(0, Math.Min(9, r)) / 9f;
            fg = Math.Max(0, Math.Min(9, g)) / 9f;
            fb = Math.Max(0, Math.Min(9, b)) / 9f;
        }

        public void SetVip(bool vip) { Data.Vip = vip; Changed?.Invoke(); }

        public void CompleteStory(int level)
        {
            Data.StoryCompleted = Math.Max(Data.StoryCompleted, level);
            Data.StoryUnlocked = Math.Max(Data.StoryUnlocked, Math.Min(3, level + 1));
            Changed?.Invoke();
        }

        public void UnlockAllStory() { Data.StoryUnlocked = 3; Changed?.Invoke(); }

        public void AddMiningXp(int xp) { if (xp > 0) { Data.MiningXp += xp; Changed?.Invoke(); } }

        /// <summary>For settings changed straight on Data.</summary>
        public void Touch() => Changed?.Invoke();

        // ---- daily quests

        /// <summary>Starts a fresh set of quests when the date changes.</summary>
        public List<Quest> TodaysQuests(int day)
        {
            if (Data.QuestDay != day || Data.QuestProgress == null || Data.QuestProgress.Length != 3 || Data.QuestClaimed == null || Data.QuestClaimed.Length != 3)
            {
                Data.QuestDay = day;
                Data.QuestProgress = new int[3];
                Data.QuestClaimed = new bool[3];
                Changed?.Invoke();
            }
            return Quests.ForDay(day);
        }

        /// <summary>Something happened that a quest might count. Returns quests finished by this.</summary>
        public List<Quest> QuestEvent(int day, QuestKind kind, int amount = 1)
        {
            var done = new List<Quest>();
            var quests = TodaysQuests(day);
            for (int i = 0; i < quests.Count; i++)
            {
                if (quests[i].Kind != kind || Data.QuestProgress[i] >= quests[i].Goal || amount <= 0) continue;
                Data.QuestProgress[i] = Math.Min(quests[i].Goal, Data.QuestProgress[i] + amount);
                if (Data.QuestProgress[i] >= quests[i].Goal) done.Add(quests[i]);
                Changed?.Invoke();
            }
            return done;
        }

        /// <summary>Collect the reward of a finished quest (once). Returns the bananas.</summary>
        public int ClaimQuest(int day, int index)
        {
            var quests = TodaysQuests(day);
            if (index < 0 || index >= quests.Count || Data.QuestClaimed[index] || Data.QuestProgress[index] < quests[index].Goal) return 0;
            Data.QuestClaimed[index] = true;
            AddBananas(quests[index].Reward);
            return quests[index].Reward;
        }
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

    /// <summary>The lab door keypad.</summary>
    public sealed class Keypad
    {
        readonly string _code;
        readonly StringBuilder _typed = new StringBuilder();
        public bool Unlocked { get; private set; }
        public string Display => Unlocked ? "OPEN" : new string('*', _typed.Length);

        public Keypad(string code) { _code = code; }

        /// <summary>Type one digit. Returns true if this digit opened the door.</summary>
        public bool Press(char digit)
        {
            if (Unlocked || digit < '0' || digit > '9') return false;
            _typed.Append(digit);
            if (_typed.ToString() == _code) { Unlocked = true; return true; }
            if (_typed.Length >= _code.Length) _typed.Clear(); // wrong: start again
            return false;
        }

        public void Clear() { if (!Unlocked) _typed.Clear(); }
    }

    /// <summary>Mining: what each ore is worth and what level your XP makes you.</summary>
    public static class Mining
    {
        public static readonly string[] Ores = { "Copper", "Iron", "Gold", "Crystal" };

        public static int Value(string ore)
        {
            switch (ore)
            {
                case "Copper": return 2;
                case "Iron": return 4;
                case "Gold": return 10;
                case "Crystal": return 25;
                default: return 0;
            }
        }

        public static int Xp(string ore) => Value(ore) * 3;

        /// <summary>Level 1 at 0 xp, each level needs 100 more xp than the last.</summary>
        public static int Level(int xp)
        {
            int level = 1, need = 100;
            while (xp >= need) { xp -= need; level++; need += 100; }
            return level;
        }

        /// <summary>Hits to break a rock: fewer as you level up, never below 1.</summary>
        public static int HitsToBreak(string ore, int level)
        {
            int baseHits = ore == "Crystal" ? 8 : ore == "Gold" ? 6 : ore == "Iron" ? 4 : 3;
            return Math.Max(1, baseHits - (level - 1) / 2);
        }

        /// <summary>Picks an ore for a rock; deeper rocks (0..1) are more likely to be rare.</summary>
        public static string Roll(Random rng, float depth)
        {
            double r = rng.NextDouble() - depth * 0.25;
            if (r < 0.05) return "Crystal";
            if (r < 0.2) return "Gold";
            if (r < 0.5) return "Iron";
            return "Copper";
        }
    }

    /// <summary>A story level's checklist.</summary>
    public sealed class Objectives
    {
        readonly List<string> _names = new List<string>();
        readonly HashSet<string> _done = new HashSet<string>();
        public event Action<string> Completed;
        public event Action AllDone;

        public Objectives(IEnumerable<string> names) { _names.AddRange(names); }

        public IReadOnlyList<string> Names => _names;
        public bool IsDone(string name) => _done.Contains(name);
        public int DoneCount => _done.Count;
        public bool Finished => _names.Count > 0 && _done.Count == _names.Count;

        /// <summary>The first objective not done yet (objectives can be done in any order).</summary>
        public string Current => _names.FirstOrDefault(n => !_done.Contains(n));

        public bool Complete(string name)
        {
            if (!_names.Contains(name) || !_done.Add(name)) return false;
            Completed?.Invoke(name);
            if (Finished) AllDone?.Invoke();
            return true;
        }
    }
}
