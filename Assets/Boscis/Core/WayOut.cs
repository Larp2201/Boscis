using System;
using System.Collections.Generic;

namespace Boscis.Core
{
    /// <summary>What you have to do before the door opens.</summary>
    public enum WayTask { Reach, Collect, Levers, Swim, Run }

    /// <summary>One level of THE WAY OUT.</summary>
    public sealed class WayStop
    {
        public string Map { get; }
        /// <summary>What it says when you wake up there: "LEVEL 3".</summary>
        public string Level { get; }
        public string Name { get; }
        public WayTask Task { get; }
        /// <summary>What to look for (StoryItem) and how many of them.</summary>
        public byte Item { get; }
        public int Need { get; }
        public string Goal { get; }
        /// <summary>What's in there with you. The first one is there from the start, the others come when you're halfway.</summary>
        public MonsterKind[] Hunters { get; }
        /// <summary>So many seconds of peace first.</summary>
        public float Calm { get; }
        /// <summary>There's no door to see: only a wall that isn't there.</summary>
        public bool Hidden { get; private set; }
        /// <summary>The light keeps going off.</summary>
        public bool Cuts { get; private set; }

        public WayStop(string map, string level, string name, WayTask task, byte item, int need, string goal, float calm, params MonsterKind[] hunters)
        {
            Map = map; Level = level; Name = name; Task = task; Item = item; Need = need; Goal = goal; Calm = calm; Hunters = hunters;
        }
        public WayStop NoDoor() { Hidden = true; return this; }
        /// <summary>Day and night: at night something looks for you, and only houses are safe.</summary>
        public bool Nights { get; private set; }
        public WayStop Dreams() { Nights = true; return this; }
        public WayStop Flickers() { Cuts = true; return this; }
        /// <summary>Is the way out open from the start?</summary>
        public bool Open => Task != WayTask.Collect && Task != WayTask.Levers;
    }

    /// <summary>
    /// THE WAY OUT: the levels of the Backrooms in the order you go through them. You wake up in Level 0; every level has its own way out, and that's where the next one starts.
    /// How far you got is remembered (SaveData.WayOut).
    /// </summary>
    public static class WayOut
    {
        // The numbers StoryItem.Model knows.
        public const byte Battery = 3, Fuse = 5, Bottle = 4, Card = 9, HotelKey = 10, Invite = 11;

        public static readonly IReadOnlyList<WayStop> Stops = new[]
        {
            new WayStop("backrooms", "LEVEL 0", "The Lobby", WayTask.Reach, 0, 0, "One of the walls isn't there. Walk through it", 40f, MonsterKind.Statue).NoDoor(),
            new WayStop("backrooms_zone", "LEVEL 1", "The Habitable Zone", WayTask.Collect, Fuse, 3, "Find the fuses, then the door", 20f, MonsterKind.Crawler).Flickers(),
            new WayStop("backrooms_pipes", "LEVEL 2", "Pipe Dreams", WayTask.Reach, 0, 0, "Find the door. Don't stop walking", 25f, MonsterKind.Bacteria),
            new WayStop("backrooms_power", "LEVEL 3", "The Electrical Station", WayTask.Levers, 0, 4, "Pull the big switches, then find the door", 15f, MonsterKind.Gnash, MonsterKind.Crawler).Flickers(),
            new WayStop("backrooms_office", "LEVEL 4", "The Abandoned Office", WayTask.Collect, Card, 1, "Find a key card, then the door", 45f, MonsterKind.Hollow),
            new WayStop("backrooms_hotel", "LEVEL 5", "The Terror Hotel", WayTask.Collect, HotelKey, 2, "Two keys are still in the rooms. Then the door", 20f, MonsterKind.Longneck, MonsterKind.Lurch),
            new WayStop("backrooms_dark", "LEVEL 6", "Lights Out", WayTask.Collect, Fuse, 3, "Find the fuses in the dark, then the door", 12f, MonsterKind.Gnash),
            new WayStop("backrooms_ocean", "LEVEL 7", "Thalassophobia", WayTask.Swim, 0, 0, "Get to the lighthouse. Don't stay in the water", 8f),
            new WayStop("backrooms_suburbs", "LEVEL 9", "The Suburbs", WayTask.Reach, 0, 0, "One house has its door open", 25f, MonsterKind.Wendigo, MonsterKind.Hollow),
            new WayStop("backrooms_wheat", "LEVEL 10", "The Field of Wheat", WayTask.Reach, 0, 0, "Get to the barn. Mind the scarecrows", 14f, MonsterKind.Stitches),
            new WayStop("backrooms_dream", "LEVEL 94", "Dream Core", WayTask.Reach, 0, 0, "One of the houses has a cellar. Be indoors when it gets dark", 0f, MonsterKind.Clown).Dreams(),
            new WayStop("backrooms_garage", "LEVEL 98", "The Car Park", WayTask.Collect, Battery, 2, "Find two car batteries, then the door upstairs", 18f, MonsterKind.Lurch, MonsterKind.Cinder).Flickers(),
            new WayStop("backrooms_pool", "LEVEL 37", "The Poolrooms", WayTask.Reach, 0, 0, "Find the door. It hears you splashing", 30f, MonsterKind.Wyrm),
            new WayStop("backrooms_party", "LEVEL FUN", "The Party", WayTask.Collect, Invite, 3, "Find your invitations, then the door", 15f, MonsterKind.Partygoer, MonsterKind.Partygoer),
            new WayStop("backrooms_run", "THE LAST ONE", "Run", WayTask.Run, 0, 0, "The door's at the end. RUN", 0f, MonsterKind.Brute, MonsterKind.Crawler, MonsterKind.Hollow, MonsterKind.Bacteria, MonsterKind.Gnash, MonsterKind.Partygoer),
        };

        public static int Clamp(int level) => Math.Max(0, Math.Min(Stops.Count - 1, level));
        public static WayStop At(int level) => Stops[Clamp(level)];
        public static bool Last(int level) => level >= Stops.Count - 1;

        /// <summary>After this level: the next one, and after the last one the first one again.</summary>
        public static int After(int level) => Last(level) ? 0 : Clamp(level) + 1;

        /// <summary>What a level is worth in bananas: the further you are, the more.</summary>
        public static int Pay(int level) => Last(level) ? 300 : 25 + 5 * Clamp(level);
    }

    /// <summary>Dream Core: how long the days and the nights are. The days get shorter.</summary>
    public sealed class DreamClock
    {
        public const float Morning = 65f, Warn = 9f, NightLong = 38f;
        public bool Night { get; private set; }
        /// <summary>The loudspeakers have started: a few seconds left.</summary>
        public bool Dusk => !Night && Left <= Warn;
        public float Left { get; private set; } = Morning;
        public int Nights { get; private set; }

        /// <summary>True when it just changed from day to night or back.</summary>
        public bool Tick(float dt)
        {
            Left -= dt;
            if (Left > 0f) return false;
            Turn();
            return true;
        }
        public void Turn()
        {
            Night = !Night;
            if (Night) Nights++;
            Left = Night ? NightLong : Math.Max(35f, Morning - 8f * Nights);
        }
    }

    /// <summary>
    /// What lives in the dark water (Level 7): the longer you're in there, the more it wants to know what you are. Out of the water it forgets you quickly.
    /// Rules only: it says who it's after and how fast it comes.
    /// </summary>
    public sealed class Depths
    {
        /// <summary>So many seconds in the water before it turns round, and so many until it's really coming.</summary>
        public const float Notices = 4f, Hurries = 11f;
        /// <summary>How fast it swims: circling, coming, and when you've been in there far too long.</summary>
        public const float Slow = 3f, Fast = 4.6f, Fury = 8f;
        readonly Dictionary<int, float> _wet = new Dictionary<int, float>();

        public void Tick(int who, bool inWater, float dt)
        {
            float t;
            _wet.TryGetValue(who, out t);
            _wet[who] = inWater ? Math.Min(30f, t + dt) : Math.Max(0f, t - dt * 4f);
        }
        public void Forget(int who) => _wet.Remove(who);
        public float Wet(int who) { float t; return _wet.TryGetValue(who, out t) ? t : 0f; }

        /// <summary>Who's been in there the longest, or -1.</summary>
        public int Prey()
        {
            int best = -1;
            float most = Notices;
            foreach (var w in _wet) if (w.Value > most) { most = w.Value; best = w.Key; }
            return best;
        }
        public float Speed(int prey) { float w = prey < 0 ? 0f : Wet(prey); return w < Notices ? Slow : w < Hurries ? Fast : Fury; }
    }
}
