using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Boscis.Core
{
    public enum WeaponId { None, Pistol, Revolver, Shotgun, Sniper, Minigun, Launcher, BananaGun, Smg, Rifle, Crossbow, Knife, Bat, Katana, Silenced, Taser,
        Bow, Spear, Sword, BoltRifle, Shuriken,
        Vape, Chainsaw, Flamer, FreezeGun, Railgun, BlackHole, Harpoon, Grenade, StickyBomb, WarHammer, Boomerang, DoubleBarrel, GoldCannon,
        FryingPan, BigFish, RubberChicken, PlungerGun, Firework, Beer, PyroBlue, PyroGreen, PyroRed, PyroYellow, FlagBlue, FlagGreen,
        GoldPistol, GoldSmg, GoldRifle,
        IceCream, Snowball,
        Flashlight,
        DrumGun, HandCannon, LeverGun, Cleaver }

    public sealed class Weapon
    {
        public WeaponId Id { get; }
        public string Name { get; }
        public string Model { get; }
        public int Damage { get; }
        public float Delay { get; }      // seconds between shots
        public int Pellets { get; }
        public float Spread { get; }     // degrees
        public float Range { get; }
        public bool Auto { get; }
        public float Splash { get; }     // explosion radius, 0 = bullet
        public float Reach { get; }      // a blade or a bat: how far it sticks out of your fist, 0 = it shoots
        public bool Melee => Reach > 0f;
        /// <summary>You only hold it up: a flare or a flag.</summary>
        public bool Show => Id >= WeaponId.PyroBlue && Id <= WeaponId.FlagGreen;
        /// <summary>It shines where you point it; the trigger switches it on and off.</summary>
        public bool Shines => Id == WeaponId.Flashlight;
        /// <summary>It flies: how fast it leaves, in metres per second (0 = it's there at once), and how much it falls.</summary>
        public float Flies => Id == WeaponId.Bow ? 46f : Id == WeaponId.Shuriken ? 30f : Id == WeaponId.PlungerGun ? 27f : Id == WeaponId.BlackHole ? 17f : Id == WeaponId.Snowball ? 19f : Thrown ? 14f : 0f;
        public float Falls => Id == WeaponId.Bow || Id == WeaponId.PlungerGun ? 8f : Id == WeaponId.Grenade || Id == WeaponId.StickyBomb || Messy ? 9.8f : 4f;
        /// <summary>You throw it: pull the trigger to get it ready, let go while your arm moves.</summary>
        public bool Thrown => Id == WeaponId.Grenade || Id == WeaponId.StickyBomb || Id == WeaponId.Boomerang || Messy;
        /// <summary>It ends up all over them, and stays there for a while.</summary>
        public bool Messy => Id == WeaponId.IceCream || Id == WeaponId.Snowball;
        public bool Blunt => Id == WeaponId.Bat || Id == WeaponId.WarHammer || Id == WeaponId.FryingPan || Id == WeaponId.BigFish || Id == WeaponId.RubberChicken;
        public bool Sharp => Melee && !Blunt || Id == WeaponId.Chainsaw;
        /// <summary>A real sword: swing it hard enough and it goes right through.</summary>
        public bool Slices => Id == WeaponId.Katana || Id == WeaponId.Sword;
        /// <summary>A bullet: one in the head is enough, and it leaves a hole.</summary>
        public bool Bullet => !Melee && Splash <= 0f && !Thrown && Id != WeaponId.Launcher && Id != WeaponId.Chainsaw && Id != WeaponId.Flamer && Id != WeaponId.FreezeGun && Id != WeaponId.PlungerGun
            && Id != WeaponId.BlackHole && Id != WeaponId.Harpoon && Id != WeaponId.Vape && Id != WeaponId.Beer && !Show && !Shines && Id != WeaponId.Taser;
        /// <summary>How hard somebody flies when this hits them, on top of the pain.</summary>
        public float Shove => Id == WeaponId.WarHammer ? 9f : Id == WeaponId.RubberChicken ? 13f : Id == WeaponId.BigFish ? 7f : Id == WeaponId.FryingPan ? 5f : Id == WeaponId.DoubleBarrel ? 4f : Id == WeaponId.Snowball ? 1.6f : 0f;
        public Weapon(WeaponId id, string name, int damage, float delay, float spread, float range, int pellets = 1, bool auto = false, float splash = 0f, float reach = 0f)
        { Id = id; Name = name; Model = id >= WeaponId.GoldPistol && id <= WeaponId.GoldRifle ? id.ToString().Replace("Gold", "Gold+") : id > WeaponId.GoldRifle ? id.ToString() : id >= WeaponId.FlagBlue ? "FlagPole" : id >= WeaponId.PyroBlue ? "Pyro" : id.ToString(); Damage = damage; Delay = delay; Spread = spread; Range = range; Pellets = pellets; Auto = auto; Splash = splash; Reach = reach; }
    }

    public static class Weapons
    {
        /// <summary>The gold plated ones are the plain ones with gold on: the same shape, the same noise.</summary>
        public static WeaponId Plain(WeaponId id) => id == WeaponId.GoldPistol ? WeaponId.Pistol : id == WeaponId.GoldSmg ? WeaponId.Smg : id == WeaponId.GoldRifle ? WeaponId.Rifle : id;
        public static bool Gold(WeaponId id) => id >= WeaponId.GoldPistol && id <= WeaponId.GoldRifle;
        public static readonly IReadOnlyList<Weapon> All = new[]
        {
            new Weapon(WeaponId.DrumGun, "Drum Gun", 13, 0.095f, 3f, 45f, auto: true),
            new Weapon(WeaponId.HandCannon, "Hand Cannon", 60, 0.75f, 0.8f, 75f),
            new Weapon(WeaponId.LeverGun, "Lever Rifle", 48, 0.7f, 0.35f, 120f),
            new Weapon(WeaponId.Cleaver, "Cleaver", 42, 0.42f, 0f, 2.1f, reach: 0.27f),
            new Weapon(WeaponId.Pistol, "Pistol", 20, 0.28f, 1.0f, 60f),
            new Weapon(WeaponId.Revolver, "Revolver", 45, 0.6f, 0.6f, 70f),
            new Weapon(WeaponId.Shotgun, "Shotgun", 12, 0.9f, 6f, 22f, pellets: 8),
            new Weapon(WeaponId.Sniper, "Sniper", 80, 1.4f, 0f, 200f),
            new Weapon(WeaponId.Minigun, "Minigun", 7, 0.06f, 3.2f, 50f, auto: true),
            new Weapon(WeaponId.Launcher, "Launcher", 70, 1.5f, 0.5f, 80f, splash: 3f),
            new Weapon(WeaponId.BananaGun, "Banana Gun", 14, 0.16f, 2.2f, 45f, auto: true),
            new Weapon(WeaponId.Smg, "SMG", 11, 0.085f, 2.4f, 40f, auto: true),
            new Weapon(WeaponId.Rifle, "Rifle", 17, 0.12f, 1.1f, 90f, auto: true),
            new Weapon(WeaponId.Crossbow, "Crossbow", 65, 1.1f, 0f, 60f),
            new Weapon(WeaponId.Knife, "Knife", 35, 0.32f, 0f, 2.1f, reach: 0.27f),
            new Weapon(WeaponId.Bat, "Bat", 30, 0.45f, 0f, 2.4f, reach: 0.72f),
            new Weapon(WeaponId.Katana, "Katana", 60, 0.5f, 0f, 2.6f, reach: 0.95f),
            new Weapon(WeaponId.Silenced, "Silenced Pistol", 34, 0.32f, 0.7f, 55f),
            new Weapon(WeaponId.Taser, "Taser", 1, 3.2f, 0f, 12f),
            new Weapon(WeaponId.Bow, "Bow", 62, 0.55f, 0f, 80f),
            new Weapon(WeaponId.Spear, "Spear", 55, 0.6f, 0f, 3.1f, reach: 1.42f),
            new Weapon(WeaponId.Sword, "Sword", 45, 0.42f, 0f, 2.4f, reach: 0.68f),
            new Weapon(WeaponId.BoltRifle, "Bolt Rifle", 72, 1.25f, 0.25f, 150f),
            new Weapon(WeaponId.Shuriken, "Throwing Stars", 26, 0.32f, 1.2f, 40f),
            new Weapon(WeaponId.Vape, "\"Weapon\" (not weapon)", 0, 0.5f, 0f, 1f),
            new Weapon(WeaponId.Chainsaw, "Chainsaw", 17, 0.14f, 0f, 1.6f, auto: true),
            new Weapon(WeaponId.Flamer, "Flamethrower", 6, 0.12f, 7f, 7.5f, auto: true),
            new Weapon(WeaponId.FreezeGun, "Freeze Gun", 9, 0.8f, 0.4f, 40f),
            new Weapon(WeaponId.Railgun, "Railgun", 95, 1.6f, 0f, 160f),
            new Weapon(WeaponId.BlackHole, "Black Hole Gun", 20, 6f, 0f, 30f),
            new Weapon(WeaponId.Harpoon, "Harpoon", 38, 1.3f, 0f, 32f),
            new Weapon(WeaponId.Grenade, "Grenade", 85, 1.1f, 0f, 30f, splash: 3.6f),
            new Weapon(WeaponId.StickyBomb, "Sticky Bomb", 95, 1.3f, 0f, 30f, splash: 3f),
            new Weapon(WeaponId.WarHammer, "War Hammer", 85, 0.95f, 0f, 2.7f, reach: 0.95f),
            new Weapon(WeaponId.Boomerang, "Boomerang Banana", 40, 0.3f, 0f, 14f),
            new Weapon(WeaponId.DoubleBarrel, "Double Barrel", 11, 0.18f, 7.5f, 18f, pellets: 10),
            new Weapon(WeaponId.GoldCannon, "Gold Cannon", 110, 2.1f, 0.4f, 90f, splash: 4.6f),
            new Weapon(WeaponId.GoldPistol, "Gold Pistol", 34, 0.24f, 0.7f, 70f), new Weapon(WeaponId.GoldSmg, "Gold SMG", 16, 0.08f, 1.9f, 50f, auto: true), new Weapon(WeaponId.GoldRifle, "Gold Rifle", 26, 0.11f, 0.9f, 100f, auto: true),
            new Weapon(WeaponId.FryingPan, "Frying Pan", 32, 0.45f, 0f, 2.2f, reach: 0.6f),
            new Weapon(WeaponId.BigFish, "Big Fish", 16, 0.4f, 0f, 2.3f, reach: 0.64f),
            new Weapon(WeaponId.RubberChicken, "Rubber Chicken", 1, 0.35f, 0f, 2.2f, reach: 0.6f),
            new Weapon(WeaponId.PlungerGun, "Plunger Gun", 6, 0.45f, 0.8f, 40f),
            new Weapon(WeaponId.Firework, "Firework Box", 45, 0.75f, 1.4f, 60f, splash: 2.6f),
            new Weapon(WeaponId.Beer, "Pint", 0, 0.5f, 0f, 1f),
            new Weapon(WeaponId.IceCream, "Ice Cream", 2, 0.7f, 0f, 24f),
            new Weapon(WeaponId.Snowball, "Snowballs", 18, 0.4f, 0f, 24f),
            new Weapon(WeaponId.Flashlight, "Flashlight", 0, 0.3f, 0f, 1f),
            new Weapon(WeaponId.PyroBlue, "Blue Pyro", 0, 0.5f, 0f, 1f), new Weapon(WeaponId.PyroGreen, "Green Pyro", 0, 0.5f, 0f, 1f),
            new Weapon(WeaponId.PyroRed, "Red Pyro", 0, 0.5f, 0f, 1f), new Weapon(WeaponId.PyroYellow, "Yellow Pyro", 0, 0.5f, 0f, 1f),
            new Weapon(WeaponId.FlagBlue, "Blue Flag", 0, 0.5f, 0f, 1f), new Weapon(WeaponId.FlagGreen, "Green Flag", 0, 0.5f, 0f, 1f),
        };
        public static Weapon Get(WeaponId id) => All.FirstOrDefault(w => w.Id == id);

        /// <summary>Damage at the edge of an explosion drops to a quarter.</summary>
        public static int SplashDamage(Weapon w, float distance)
        {
            if (w == null || w.Splash <= 0f || distance >= w.Splash) return 0;
            return (int)Math.Round(w.Damage * (1f - 0.75f * Math.Max(0f, distance) / w.Splash));
        }
    }

    public enum Ability { BananaGun, Parry, SuperSpeed, SuperStrength, Jet, Ghost, Shockwave, IronBoscis, Getaway, Grapple, Teleport, Clone, ForceGrab, Giant, Tiny, Wings, Bubble, Lightning, IceFloor, Magnet, Drone }

    public static class Abilities
    {
        public static readonly Ability[] All = (Ability[])Enum.GetValues(typeof(Ability));
        public static Ability Clamp(int a) => a >= 0 && a < All.Length ? (Ability)a : Ability.BananaGun;
        /// <summary>How long a monster stands there twitching after a laser hit.</summary>
        public const float LaserStun = 5f;

        public static float Duration(Ability a)
        {
            switch (a)
            {
                case Ability.Parry: return 0.8f;
                case Ability.BananaGun: return 6f;
                case Ability.Ghost: return 5f;
                case Ability.Shockwave: return 0.3f;
                case Ability.IronBoscis: return 30f;
                case Ability.Getaway: return 20f;
                case Ability.Teleport: case Ability.Lightning: return 0.3f;
                case Ability.Clone: case Ability.Bubble: case Ability.Magnet: return 5f;
                case Ability.Grapple: case Ability.Wings: case Ability.Tiny: return 12f;
                case Ability.Giant: return 10f;
                case Ability.Drone: return 30f;
                default: return 4f;
            }
        }
        public static float Cooldown(Ability a) => a == Ability.Parry ? 4f : a == Ability.Shockwave ? 9f : a == Ability.IronBoscis ? 40f : a == Ability.Getaway ? 25f : a == Ability.Teleport ? 6f : a == Ability.Grapple ? 8f : a == Ability.Giant || a == Ability.Drone ? 20f : 14f;
        public static string Name(Ability a)
        {
            switch (a)
            {
                case Ability.BananaGun: return "Banana Gun";
                case Ability.SuperSpeed: return "Super Speed";
                case Ability.SuperStrength: return "Super Strength";
                case Ability.Jet: return "Jet";
                case Ability.Ghost: return "Ghost";
                case Ability.Shockwave: return "Shockwave";
                case Ability.IronBoscis: return "Iron Boscis";
                case Ability.Getaway: return "Getaway";
                case Ability.Grapple: return "Grapple";
                case Ability.Teleport: return "Teleport";
                case Ability.Clone: return "Clone";
                case Ability.ForceGrab: return "Force Grab";
                case Ability.Giant: return "Giant";
                case Ability.Tiny: return "Tiny";
                case Ability.Wings: return "Wings";
                case Ability.Bubble: return "Bubble Shield";
                case Ability.Lightning: return "Lightning";
                case Ability.IceFloor: return "Ice Floor";
                case Ability.Magnet: return "Magnet";
                case Ability.Drone: return "Drone";
                default: return "Parry";
            }
        }
    }

    /// <summary>Ability timing: use it, it runs, then it cools down.</summary>
    public sealed class AbilityClock
    {
        public Ability Ability { get; set; }
        public float ActiveLeft { get; private set; }
        public float CooldownLeft { get; private set; }
        public bool Active => ActiveLeft > 0f;
        public AbilityClock(Ability a) { Ability = a; }
        public bool Use()
        {
            if (CooldownLeft > 0f || Active) return false;
            ActiveLeft = Abilities.Duration(Ability);
            CooldownLeft = ActiveLeft + Abilities.Cooldown(Ability);
            return true;
        }
        public void Tick(float dt)
        {
            ActiveLeft = Math.Max(0f, ActiveLeft - dt);
            CooldownLeft = Math.Max(0f, CooldownLeft - dt);
        }
        /// <summary>It's over early (the Jet hit something); you still have to wait for the next one.</summary>
        public void Stop() { CooldownLeft = Math.Max(0f, CooldownLeft - ActiveLeft); ActiveLeft = 0f; }
        public void Reset() { ActiveLeft = CooldownLeft = 0f; }
    }

    /// <summary>PvE: what comes out in each wave.</summary>
    public static class Waves
    {
        public const int Count = 6;
        public static List<MonsterKind> For(int wave, int players)
        {
            players = Math.Max(1, players);
            var list = new List<MonsterKind>();
            Action<MonsterKind, int> add = (k, n) => { for (int i = 0; i < n; i++) list.Add(k); };
            switch (wave)
            {
                case 1: add(MonsterKind.Crawler, 2 + players); break;
                case 2: add(MonsterKind.Swarm, 3 + players); add(MonsterKind.Crawler, 1); break;
                case 3: add(MonsterKind.Brute, 1 + players / 2); add(MonsterKind.Crawler, 2); break;
                case 4: add(MonsterKind.Wilt, 2); add(MonsterKind.Swarm, 2 + players); break;
                case 5: add(MonsterKind.Gnash, 1); add(MonsterKind.Brute, 1); add(MonsterKind.Crawler, 1 + players); break;
                default: add(MonsterKind.Hollow, 1 + players / 4); add(MonsterKind.Swarm, 3); add(MonsterKind.Brute, 1); break;
            }
            return list.Take(12).ToList(); // Quest 2 can't draw more than about a dozen monsters
        }
    }

    /// <summary>
    /// Russian Roulette. One revolver, six chambers, one bullet, everybody round a table. On your turn you point it at your own head or
    /// at somebody else. A blank on yourself and you go again; shoot at somebody else and your turn is over, whatever happens.
    /// </summary>
    public sealed class RouletteGame
    {
        public const int Chambers = 6;
        readonly Random _rng;
        readonly List<int> _seats;
        int _at, _bullet, _fired;

        public RouletteGame(Random rng, IEnumerable<int> seats)
        {
            _rng = rng;
            _seats = new List<int>(seats);
            Load();
        }

        void Load() { _bullet = _rng.Next(Chambers); _fired = 0; }

        /// <summary>This one starts.</summary>
        public void Begin(int who) { if (_seats.Contains(who)) _at = _seats.IndexOf(who); }

        /// <summary>Everybody who's still sitting, in the order they play.</summary>
        public IReadOnlyList<int> Alive => _seats;
        /// <summary>Whose turn it is (-1 = nobody's left).</summary>
        public int Turn => _seats.Count == 0 ? -1 : _seats[_at];
        /// <summary>Chambers that haven't been tried yet. One of them has the bullet.</summary>
        public int Left => Chambers - _fired;
        /// <summary>How many blanks in a row they've had on themselves this turn.</summary>
        public int Streak { get; private set; }
        public int Winner => _seats.Count == 1 ? _seats[0] : -1;

        /// <summary>Whoever's turn it is pulls the trigger at this one. True = BANG: they're out, and the gun is loaded and spun again.</summary>
        public bool Shoot(int target)
        {
            if (!_seats.Contains(target)) return false;
            bool self = target == Turn, bang = _fired++ == _bullet;
            if (bang) { Load(); Remove(target, self); }
            if (self && !bang) { Streak++; return false; }
            Streak = 0;
            if (!self) Next();
            return bang;
        }

        /// <summary>Somebody walked out.</summary>
        public void Leave(int who)
        {
            if (!_seats.Contains(who)) return;
            if (who == Turn) Streak = 0;
            Remove(who, who == Turn);
        }

        void Remove(int who, bool turn)
        {
            int i = _seats.IndexOf(who);
            _seats.RemoveAt(i);
            if (!turn && i < _at) _at--;
            if (_seats.Count > 0) _at %= _seats.Count; // on your own turn, the next one slides into your place
        }

        void Next() { if (_seats.Count > 0) _at = (_at + 1) % _seats.Count; }

        /// <summary>Who a bot points it at: itself while the odds are good, somebody else when they aren't.</summary>
        public static int BotPicks(Random rng, int me, IReadOnlyList<int> alive, int left)
        {
            double brave = left >= 6 ? 0.78 : left == 5 ? 0.66 : left == 4 ? 0.5 : left == 3 ? 0.32 : left == 2 ? 0.14 : 0;
            if (alive.Count < 2 || rng.NextDouble() < brave) return me;
            int i = rng.Next(alive.Count - 1);
            foreach (int id in alive) if (id != me && i-- == 0) return id;
            return me;
        }

        /// <summary>
        /// Who the gun points at: yourself (against your head, under your chin, at your chest), somebody at the table, or nobody (-1).
        /// <paramref name="head"/> is the middle of your own head, <paramref name="heads"/> are the others'.
        /// </summary>
        public static int AimedAt(Vector3 muzzle, Vector3 dir, Vector3 head, int me, IReadOnlyList<int> ids, IReadOnlyList<Vector3> heads)
        {
            if (dir.LengthSquared() < 1e-6f) return -1;
            dir = Vector3.Normalize(dir);
            if ((muzzle - head).Length() < 0.12f) return me; // pressed right into it
            for (float down = 0f; down < 0.55f; down += 0.09f)
            {
                Vector3 to = head - Vector3.UnitY * down - muzzle;
                float along = Vector3.Dot(to, dir);
                if (along > 0f && along < 1f && (to - dir * along).Length() < 0.15f) return me;
            }
            // Generous: from your stool the others sit eighteen degrees apart (ten stools), and nobody has to be a marksman here.
            int best = -1;
            double most = Math.Cos(17 * Math.PI / 180);
            for (int i = 0; i < ids.Count; i++)
                for (int part = 0; part < 2; part++)
                {
                    double near = Vector3.Dot(Vector3.Normalize(heads[i] - Vector3.UnitY * (part * 0.35f) - muzzle), dir);
                    if (ids[i] == me || near <= most) continue;
                    most = near;
                    best = ids[i];
                }
            return best;
        }
    }

    public enum Piece { Pawn, Knight, Bishop, Rook, Queen, King }

    public struct Square : IEquatable<Square>
    {
        public int X, Y;
        public Square(int x, int y) { X = x; Y = y; }
        public bool OnBoard => X >= 0 && Y >= 0 && X < 8 && Y < 8;
        public bool Equals(Square o) => X == o.X && Y == o.Y;
        public override bool Equals(object o) => o is Square && Equals((Square)o);
        public override int GetHashCode() => X * 31 + Y;
        public override string ToString() => (char)('A' + X) + (Y + 1).ToString();
    }

    /// <summary>Chess Battle: where each piece may go, how many of each piece a team gets, and its gun.</summary>
    public static class ChessRules
    {
        public const float TurnSeconds = 10f;

        public static WeaponId GunOf(Piece p)
        {
            switch (p)
            {
                case Piece.Bishop: return WeaponId.Sniper;
                case Piece.Queen: return WeaponId.Minigun;
                case Piece.Knight: return WeaponId.Shotgun;
                case Piece.Rook: return WeaponId.Launcher;
                case Piece.King: return WeaponId.Revolver;
                default: return WeaponId.Pistol;
            }
        }

        public static int HpOf(Piece p)
        {
            switch (p)
            {
                case Piece.King: return 150;
                case Piece.Queen: return 120;
                case Piece.Rook: return 130;
                case Piece.Pawn: return 100;
                default: return 110;
            }
        }

        /// <summary>How many of a piece each team may have.</summary>
        public static int Limit(Piece p) => p == Piece.Pawn ? 8 : p == Piece.King || p == Piece.Queen ? 1 : 2;

        /// <summary>Squares the piece may move to. Own pieces block; enemy squares can be captured. Pawns go forward and capture diagonally.</summary>
        public static List<Square> Moves(Piece p, Square from, bool white, ICollection<Square> own, ICollection<Square> enemy)
        {
            var result = new List<Square>();
            Func<Square, bool> tryAdd = s => // returns true if sliding may continue
            {
                if (!s.OnBoard || own.Contains(s)) return false;
                result.Add(s);
                return !enemy.Contains(s);
            };
            Action<int, int, int> slide = (dx, dy, max) =>
            {
                for (int i = 1; i <= max; i++) if (!tryAdd(new Square(from.X + dx * i, from.Y + dy * i))) break;
            };
            int[][] straight = { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } };
            int[][] diagonal = { new[] { 1, 1 }, new[] { -1, 1 }, new[] { 1, -1 }, new[] { -1, -1 } };
            switch (p)
            {
                case Piece.Pawn:
                    int f = white ? 1 : -1, home = white ? 1 : 6;
                    var one = new Square(from.X, from.Y + f);
                    if (one.OnBoard && !own.Contains(one) && !enemy.Contains(one))
                    {
                        result.Add(one);
                        var two = new Square(from.X, from.Y + 2 * f);
                        if (from.Y == home && !own.Contains(two) && !enemy.Contains(two)) result.Add(two);
                    }
                    foreach (int dx in new[] { -1, 1 })
                    {
                        var c = new Square(from.X + dx, from.Y + f);
                        if (c.OnBoard && enemy.Contains(c)) result.Add(c);
                    }
                    // A pawn at the far end turns round instead of getting stuck.
                    if (!one.OnBoard) { var back = new Square(from.X, from.Y - f); if (!own.Contains(back)) result.Add(back); }
                    break;
                case Piece.Knight:
                    foreach (int a in new[] { -2, -1, 1, 2 })
                        foreach (int b in new[] { -2, -1, 1, 2 })
                            if (Math.Abs(a) != Math.Abs(b)) tryAdd(new Square(from.X + a, from.Y + b));
                    break;
                case Piece.King:
                    foreach (var d in straight.Concat(diagonal)) slide(d[0], d[1], 1);
                    break;
                default:
                    if (p != Piece.Bishop) foreach (var d in straight) slide(d[0], d[1], 7);
                    if (p != Piece.Rook) foreach (var d in diagonal) slide(d[0], d[1], 7);
                    break;
            }
            return result;
        }

        /// <summary>Pieces for a team of n: the king first, then a spread of everything.</summary>
        public static List<Piece> Team(int n)
        {
            var order = new[] { Piece.King, Piece.Queen, Piece.Pawn, Piece.Bishop, Piece.Knight, Piece.Rook, Piece.Pawn, Piece.Pawn, Piece.Bishop, Piece.Knight };
            return order.Take(Math.Max(1, Math.Min(order.Length, n))).ToList();
        }

        /// <summary>Starting square for the i-th piece of a team (home row for pieces, second row for pawns).</summary>
        public static Square Home(Piece p, int index, bool white)
        {
            int x;
            switch (p)
            {
                case Piece.King: x = 4; break;
                case Piece.Queen: x = 3; break;
                case Piece.Bishop: x = index % 2 == 0 ? 2 : 5; break;
                case Piece.Knight: x = index % 2 == 0 ? 1 : 6; break;
                case Piece.Rook: x = index % 2 == 0 ? 0 : 7; break;
                default: x = new[] { 3, 4, 2, 5, 1, 6, 0, 7 }[index % 8]; break;
            }
            int row = p == Piece.Pawn ? 1 : 0;
            return new Square(x, white ? row : 7 - row);
        }
    }

    /// <summary>Infection: who's infected, who won.</summary>
    public sealed class InfectionRound
    {
        readonly HashSet<int> _clean = new HashSet<int>(), _sick = new HashSet<int>();
        public IReadOnlyCollection<int> Clean => _clean;
        public IReadOnlyCollection<int> Infected => _sick;
        public float TimeLeft { get; private set; }
        public bool Over => _clean.Count == 0 || TimeLeft <= 0f;
        public bool CleanWon => _clean.Count > 0 && TimeLeft <= 0f;
        /// <summary>The last monkey standing when everyone gets infected.</summary>
        public int LastClean { get; private set; } = -1;

        public InfectionRound(IEnumerable<int> everyone, int first, float seconds)
        {
            foreach (int id in everyone) _clean.Add(id);
            TimeLeft = seconds;
            Infect(first);
        }
        public bool IsInfected(int id) => _sick.Contains(id);
        public bool Infect(int id)
        {
            if (!_clean.Remove(id)) return false;
            if (_clean.Count == 0) LastClean = id;
            _sick.Add(id);
            return true;
        }
        public void Remove(int id) { _clean.Remove(id); _sick.Remove(id); }
        public void Tick(float dt) { TimeLeft = Math.Max(0f, TimeLeft - dt); }
    }
}
