using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// Story: level 1 School, 2 Parking Lot, 3 Backrooms, alone or together. Find everything on the list, then get to the exit.
    /// Monsters hunt by sight and sound. If everybody gets caught the level starts over.
    /// </summary>
    public class StoryMode : ModeController
    {
        protected override int Fill => 0;
        protected override float CountdownTime => 3f;
        protected override float Length => 3600f;
        sealed class Job { public string Text; public int Need, Got; }
        readonly List<Job> _jobs = new List<Job>();
        readonly Dictionary<NetThing, Job> _items = new Dictionary<NetThing, Job>();
        string _exit;
        bool _open, _second;
        int _level;

        protected override void Setup()
        {
            _level = Mathf.Clamp(World.Level, 1, 3);
            var spots = Shuffled(Map.ItemSpots);
            switch (_level)
            {
                case 1:
                    Collect("Find the homework pages", StoryItem.Page, 3, spots);
                    Collect("Find the office key", StoryItem.Key, 1, spots);
                    _exit = "Escape through the front doors";
                    Hunt(MonsterKind.Brute, 0);
                    break;
                case 2:
                    Collect("Find the car keys", StoryItem.Key, 1, spots);
                    Collect("Find the gas can", StoryItem.GasCan, 1, spots);
                    Collect("Find the car battery", StoryItem.Battery, 1, spots);
                    _exit = "Get to the red getaway car";
                    Hunt(MonsterKind.Crawler, 0);
                    break;
                default:
                    Collect("Find the bottles of almond water", StoryItem.Bottle, 4, spots);
                    _exit = "Find the EXIT door";
                    Hunt(MonsterKind.Statue, 0);
                    Hunt(MonsterKind.Crawler, 1);
                    break;
            }
            foreach (var a in Actors) a.Teleport(Map.Spawn.position + new Vector3(Random.Range(-1f, 1f), 0, Random.Range(-0.5f, 0.5f)), Map.Spawn.rotation.eulerAngles.y);
            string[] names = { "THE SCHOOL", "THE PARKING LOT", "THE BACKROOMS" };
            foreach (var a in Actors) a.Hud($"STORY {_level}: {names[_level - 1]}\nDon't get caught!", 4f);
            List();
        }

        void Collect(string text, byte kind, int count, List<Vector3> spots)
        {
            var job = new Job { Text = text, Need = count };
            _jobs.Add(job);
            for (int i = 0; i < count && spots.Count > 0; i++)
            {
                Vector3 at = spots[0];
                spots.RemoveAt(0);
                var go = StoryItem.Model(kind);
                go.transform.position = at + Vector3.up * 0.35f;
                go.transform.SetParent(GameMap.Loose, true);
                _items[NetThing.Host(go, NetThing.Item, kind)] = job;
            }
        }

        void Hunt(MonsterKind kind, int spawn)
        {
            var m = SpawnMonster(kind, Map.MonsterSpawns[spawn % Map.MonsterSpawns.Count], (x, a) => { if (!Playing) return; Scare(a, x.Kind); Maul(x, a); }, knowsAll: false);
            m.Frozen = true;
            m.Undying = true;
        }

        protected override void OnStart() { foreach (var m in Monsters) m.Frozen = false; }

        void List()
        {
            var lines = _jobs.Select(j => (j.Got >= j.Need ? "[x] " : "[ ] ") + j.Text + (j.Need > 1 ? $" ({j.Got}/{j.Need})" : "")).ToList();
            if (_open) lines.Add("[ ] " + _exit);
            Info.Goal = string.Join("\n", lines);
            Dirty();
        }

        protected override void Tick(float dt)
        {
            foreach (var a in Actors)
            {
                if (!a.Alive) continue;
                foreach (var kv in _items.ToList())
                {
                    if (kv.Key == null) { _items.Remove(kv.Key); continue; }
                    Vector3 p = kv.Key.transform.position;
                    if ((p - a.Body).sqrMagnitude > 1.1f && (p - a.LeftHand).sqrMagnitude > 0.2f && (p - a.RightHand).sqrMagnitude > 0.2f) continue;
                    kv.Value.Got++;
                    _items.Remove(kv.Key);
                    Destroy(kv.Key.gameObject);
                    G.Emit(new NetAct { Kind = ActKind.Sound, A = 4, P = Num.N(p) });
                    a.Quest(QuestKind.CollectStoryItem);
                    foreach (var m in Monsters) m.Investigate(a.Body);
                    if (_level < 3 && !_second && !_open && _jobs.Sum(j => j.Got) * 2 >= _jobs.Sum(j => j.Need))
                    {
                        // Halfway: you're not alone with only one of them any more.
                        _second = true;
                        Hunt(_level == 1 ? MonsterKind.Hollow : MonsterKind.Gnash, 1);
                        foreach (var m in Monsters) m.Frozen = false;
                    }
                    if (!_open && _jobs.All(j => j.Got >= j.Need))
                    {
                        _open = true;
                        Info.Spot = Num.N(Map.Exit.position);
                        Info.Extra = 1; // light up the exit
                        foreach (var x in Actors) x.Hud("Everything found!\n" + _exit + "!", 3f);
                        foreach (var m in Monsters) m.Investigate(a.Body); // they heard you
                    }
                    List();
                }
                if (!_open) continue;
                Vector3 d = a.Body - Map.Exit.position;
                d.y = 0;
                if (d.magnitude < 1.8f) { Win(); return; }
            }
        }

        void Win()
        {
            foreach (var a in Actors) a.Command(new NetAct { Kind = ActKind.QuestTick, A = 100 + _level });
            Finish($"LEVEL {_level} COMPLETE!" + (_level < 3 ? $"\nLevel {_level + 1} unlocked" : "\nYou beat the story!"), a => true, _level == 1 ? 50 : _level == 2 ? 75 : 150);
        }

        protected override void OnKill(Actor by, Actor target)
        {
            bool all = !Actors.Any(a => a.Alive);
            target.Hud(all ? "You got caught!\nTrying again..." : "You got caught!\nYour friends can still make it.", 3f);
            if (!all) return;
            foreach (var m in Monsters) m.Frozen = true;
            StartCoroutine(Later(3f, () => G.StartStory(_level)));
        }

        protected override void OnJoin(Actor a) => a.Teleport(Map.Spawn.position, Map.Spawn.rotation.eulerAngles.y);
    }

    /// <summary>A glowing story item. You collect it by touching it or walking into it.</summary>
    public class StoryItem : MonoBehaviour
    {
        public const byte Page = 0, Key = 1, GasCan = 2, Battery = 3, Bottle = 4, Fuse = 5, BombA = 6, BombB = 7, BombOff = 8, Card = WayOut.Card, HotelKey = WayOut.HotelKey, Invite = WayOut.Invite;
        static readonly string[] Models = { "TornPage", "RoomKey", "GasCan", "CarBattery", "AlmondWater", "BigFuse", "RaidBomb", "RaidBomb", "RaidBomb", "KeyCard", "RoomKey", "Invitation" };
        static readonly float[] Sizes = { 1f, 1.7f, 0.9f, 1f, 1.35f, 1.25f, 1f, 1f, 1f, 2.2f, 1.7f, 1.5f };
        Transform _look;

        public static GameObject Model(byte kind)
        {
            var go = new GameObject("StoryItem");
            if (kind >= BombA && kind <= BombOff)
            {
                // What it's about in Siege: big, heavy, and it stays where it is.
                Make.Model("RaidBomb", go.transform);
                go.AddComponent<RaidLamp>();
                Layers.SetRecursive(go, Layers.Actor);
                return go;
            }
            var look = new GameObject("Look").transform;
            look.SetParent(go.transform, false);
            var what = Make.Model(Models[Mathf.Min(kind, Models.Length - 1)], look);
            if (what != null)
            {
                // The middle of it in the middle, and big enough to see from a few steps away.
                foreach (var c in what.GetComponentsInChildren<Collider>()) Destroy(c);
                what.transform.localScale *= Sizes[Mathf.Min(kind, Sizes.Length - 1)];
                Bounds box = new Bounds(look.position, Vector3.zero);
                bool any = false;
                foreach (var r in what.GetComponentsInChildren<Renderer>()) { if (any) box.Encapsulate(r.bounds); else { box = r.bounds; any = true; } }
                what.transform.position += look.position - box.center;
            }
            var ring = Make.Shape(PrimitiveType.Cylinder, go.transform, "Glow", new Vector3(0, -0.33f, 0), new Vector3(0.6f, 0.004f, 0.6f), "Zone");
            ring.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Layers.SetRecursive(go, Layers.Actor);
            go.AddComponent<StoryItem>()._look = look;
            return go;
        }

        void Update()
        {
            _look.localRotation = Quaternion.Euler(0, Time.time * 90f, 0);
            _look.localPosition = Vector3.up * Mathf.Sin(Time.time * 2f + transform.position.x) * 0.06f;
        }
    }
}
