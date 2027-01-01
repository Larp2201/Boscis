using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Boscis.Core
{
    public enum WeaponId { None, Pistol, Silenced, Revolver, HandCannon, Smg, DrumGun, Rifle, BoltRifle, LeverGun, Sniper, Shotgun, DoubleBarrel, Minigun, Knife, Cleaver, Katana, Sword, Flashlight }

    /// <summary>Guns that are guns and blades that are blades. And a flashlight.</summary>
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
        public float Reach { get; }      // a blade: how far it sticks out of your fist, 0 = it shoots
        public bool Melee => Reach > 0f;
        /// <summary>It shines where you point it; the trigger switches it on and off.</summary>
        public bool Shines => Id == WeaponId.Flashlight;
        /// <summary>A real sword: swing it hard enough and it goes right through.</summary>
        public bool Slices => Id == WeaponId.Katana || Id == WeaponId.Sword;
        /// <summary>A bullet: one in the head is enough, and it leaves a hole.</summary>
        public bool Bullet => !Melee && !Shines;
        /// <summary>How hard somebody flies when this hits them, on top of the pain.</summary>
        public float Shove => Id == WeaponId.DoubleBarrel ? 4f : Id == WeaponId.HandCannon || Id == WeaponId.Shotgun ? 2f : 0f;
        public Weapon(WeaponId id, string name, int damage, float delay, float spread, float range, int pellets = 1, bool auto = false, float reach = 0f)
        { Id = id; Name = name; Model = id.ToString(); Damage = damage; Delay = delay; Spread = spread; Range = range; Pellets = pellets; Auto = auto; Reach = reach; }
    }

    public static class Weapons
    {
        public static readonly IReadOnlyList<Weapon> All = new[]
        {
            new Weapon(WeaponId.Pistol, "Pistol", 20, 0.28f, 1.0f, 60f),
            new Weapon(WeaponId.Silenced, "Silenced Pistol", 34, 0.32f, 0.7f, 55f),
            new Weapon(WeaponId.Revolver, "Revolver", 45, 0.6f, 0.6f, 70f),
            new Weapon(WeaponId.HandCannon, "Hand Cannon", 60, 0.75f, 0.8f, 75f),
            new Weapon(WeaponId.Smg, "SMG", 11, 0.085f, 2.4f, 40f, auto: true),
            new Weapon(WeaponId.DrumGun, "Drum Gun", 13, 0.095f, 3f, 45f, auto: true),
            new Weapon(WeaponId.Rifle, "Rifle", 17, 0.12f, 1.1f, 90f, auto: true),
            new Weapon(WeaponId.BoltRifle, "Bolt Rifle", 72, 1.25f, 0.25f, 150f),
            new Weapon(WeaponId.LeverGun, "Lever Rifle", 48, 0.7f, 0.35f, 120f),
            new Weapon(WeaponId.Sniper, "Sniper", 80, 1.4f, 0f, 200f),
            new Weapon(WeaponId.Shotgun, "Shotgun", 12, 0.9f, 6f, 22f, pellets: 8),
            new Weapon(WeaponId.DoubleBarrel, "Double Barrel", 11, 0.18f, 7.5f, 18f, pellets: 10),
            new Weapon(WeaponId.Minigun, "Minigun", 7, 0.06f, 3.2f, 50f, auto: true),
            new Weapon(WeaponId.Knife, "Knife", 35, 0.32f, 0f, 2.1f, reach: 0.27f),
            new Weapon(WeaponId.Cleaver, "Cleaver", 42, 0.42f, 0f, 2.1f, reach: 0.27f),
            new Weapon(WeaponId.Katana, "Katana", 60, 0.5f, 0f, 2.6f, reach: 0.95f),
            new Weapon(WeaponId.Sword, "Sword", 45, 0.42f, 0f, 2.4f, reach: 0.68f),
            new Weapon(WeaponId.Flashlight, "Flashlight", 0, 0.3f, 0f, 1f),
        };
        public static Weapon Get(WeaponId id) => All.FirstOrDefault(w => w.Id == id);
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
