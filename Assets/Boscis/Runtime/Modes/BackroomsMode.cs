using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// THE WAY OUT: you wake up in Level 0 and have to get out, one level after the other (which ones, and what to do there: Core/WayOut.cs).
    /// Whoever finds the way out takes everybody along, also the dead ones. When all of you are dead you wake up in the same level again.
    /// Bots stay close to you. Almond water saves you once. RoundInfo.Extra: 1 = the door's open, 2 = and it shows itself through the walls.
    /// </summary>
    public class BackroomsMode : PartyMode
    {
        WayStop _stop;
        protected override int Fill => WayOut.At(World.Level).Task == WayTask.Swim ? 1 : 4;
        protected override float CountdownTime => 4f;
        protected override float Length => 900f;
        protected override bool AskEnd => false;
        /// <summary>After so long the door shows where it is, so nobody's ever stuck.</summary>
        const float Shows = 120f;

        readonly List<NetThing> _items = new List<NetThing>(), _drinks = new List<NetThing>();
        readonly Dictionary<int, int> _has = new Dictionary<int, int>();
        bool[] _pulled = new bool[0];
        int _got, _need;
        float _clock, _cut = 45f, _stir = 20f, _told;
        bool _going, _called, _warned;
        readonly DreamClock _day = new DreamClock();
        float _visit, _knock;
        Vector3 _exit;

        // The sea.
        readonly Depths _depths = new Depths();
        readonly Dictionary<int, int> _stone = new Dictionary<int, int>();
        Vector3 _deep;
        float _turn, _bite;

        protected override void Setup()
        {
            _stop = WayOut.At(World.Level);
            _exit = Map.Exit.position;
            Info.Spot = Num.N(_exit);
            foreach (var a in Actors) a.Give(WeaponId.None);
            foreach (var a in Actors) if (_stop.Task != WayTask.Run) Put(a, a.IsBot || People.Count() > 1 ? Round(Map.Spawn.position, 2.2f) : Map.Spawn.position, Map.Spawn.position + Map.Spawn.rotation * Vector3.forward * 5f);
            foreach (var a in People) a.Hud(_stop.Level + "\n" + _stop.Name, 5f);

            // What you need is far from where you start, and never two of them together.
            var spots = Shuffled(Map.ItemSpots).OrderByDescending(p => (p - Map.Spawn.position).sqrMagnitude > 200f).ToList();
            if (_stop.Task == WayTask.Collect)
            {
                _need = Mathf.Min(_stop.Need, spots.Count);
                for (int i = 0; i < _need; i++) _items.Add(Lay(_stop.Item, spots[i]));
                spots.RemoveRange(0, _need);
            }
            if (_stop.Task == WayTask.Levers) { _need = Mathf.Min(_stop.Need, Map.Levers.Count); _pulled = new bool[Map.Levers.Count]; }
            if (_stop.Task != WayTask.Run) for (int i = 0; i < 2 && i < spots.Count; i++) _drinks.Add(Lay(WayOut.Bottle, spots[spots.Count - 1 - i]));
            if (_stop.Open) Info.Extra = 1;
            _deep = Map.MonsterSpawns.Count > 0 ? Map.MonsterSpawns[0] : Vector3.zero;

            if (_stop.Task == WayTask.Run) for (int i = 0; i < _stop.Hunters.Length; i++) Hunter(i, Map.MonsterSpawns[i % Map.MonsterSpawns.Count], true);
            else if (_stop.Hunters.Length > 0 && !_stop.Nights) Hunter(0, Far(), false);
            Goal();
            Marks();
        }

        NetThing Lay(byte kind, Vector3 at)
        {
            var go = Pickup.Model(kind);
            go.transform.position = at + Vector3.up * 0.35f;
            go.transform.SetParent(GameMap.Loose, true);
            return NetThing.Host(go, NetThing.Item, kind);
        }

        /// <summary>The place for a monster that's furthest from everybody.</summary>
        Vector3 Far() => Map.MonsterSpawns.OrderByDescending(s => Actors.Where(a => a.Alive).Select(a => (a.Body - s).sqrMagnitude).DefaultIfEmpty(0f).Min()).First();

        MonsterBot Hunter(int i, Vector3 at, bool knows)
        {
            var m = SpawnMonster(_stop.Hunters[i], at, Caught, knows);
            m.Undying = true;
            m.Frozen = true;
            if (!knows) m.Sight = _stop.Map == "backrooms_dark" ? 9f : 15f;
            return m;
        }

        void Caught(MonsterBot m, Actor a)
        {
            if (!Playing || _going || !a.Alive || m.Stunned || _stop.Nights && DreamMap.Inside(a.Body)) return;
            if (Saved(a)) { m.Stun(6f); return; }
            Scare(a, m.Kind);
            Maul(m, a);
        }

        /// <summary>A bottle of almond water: it's gone, and you aren't.</summary>
        bool Saved(Actor a)
        {
            int n;
            if (!_has.TryGetValue(a.Id, out n) || n <= 0) return false;
            _has[a.Id] = n - 1;
            a.Hp = a.MaxHp;
            a.Boost(1.35f, 5f);
            a.Hud("The almond water saved you. RUN!", 2.5f);
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 28, P = Num.N(a.Body) });
            G.Emit(new NetAct { Kind = ActKind.Fx, A = 4, P = Num.N(a.Body) });
            return true;
        }

        void Goal()
        {
            Info.Goal = _need > 0 && _got < _need ? $"{_stop.Goal}\n{_got}/{_need}" : _need > 0 ? "It's open somewhere. Find the door" : _stop.Goal;
            Dirty();
        }

        /// <summary>For WayView: the switches, and what swims below.</summary>
        void Marks()
        {
            Info.Options.Clear();
            for (int i = 0; i < _pulled.Length; i++) Info.Options.Add("way-lever " + i + " " + (_pulled[i] ? 1 : 0));
            if (_stop.Nights) Info.Options.Add("way-night " + (_day.Night ? 2 : _day.Dusk ? 1 : 0));
            if (_stop.Task == WayTask.Swim) Info.Options.Add("way-deep " + Num.S(_deep.x) + " " + Num.S(_deep.y) + " " + Num.S(_deep.z));
            Dirty();
        }

        protected override void OnStart()
        {
            if (_stop.Task == WayTask.Run) { foreach (var m in Monsters) m.Frozen = false; foreach (var a in People) a.Hud("RUN", 1.5f); }
        }

        protected override void Tick(float dt)
        {
            if (_going) return;
            _clock += dt;
            _told -= dt;
            if (!_called && _clock > 2f) { _called = true; if (_stop.Task != WayTask.Run) foreach (var a in People) a.Hud(_stop.Goal, 4.5f); }
            if (_stop.Task == WayTask.Swim) Sea(dt); else Falling();
            Pick();
            Pull();
            Hunt(dt);
            if (Info.Extra == 1 && _clock > Shows && _stop.Task != WayTask.Run) { Info.Extra = 2; Dirty(); }
            foreach (var a in People) if (a.Alive && Out(a)) { Through(a); return; }
            if (Now(dt)) Company();
        }

        bool Out(Actor a)
        {
            if (Info.Extra == 0) return false;
            Vector3 d = a.Body - _exit;
            float far = _stop.Task == WayTask.Run ? 2.6f : 1.15f;
            return d.y > -1f && d.y < 3f && d.x * d.x + d.z * d.z < far * far;
        }

        void Pick()
        {
            foreach (var a in Actors)
            {
                if (!a.Alive || a.IsBot) continue;
                var got = Reached(a, _items);
                if (got != null)
                {
                    _got++;
                    G.Emit(new NetAct { Kind = ActKind.Sound, A = 8, P = Num.N(a.Body) });
                    Noise(a.Feet);
                    if (_got >= _need) Opens(); else All($"{_got}/{_need}", 1.5f);
                    Goal();
                }
                got = Reached(a, _drinks);
                if (got == null) continue;
                int n;
                _has.TryGetValue(a.Id, out n);
                _has[a.Id] = n + 1;
                a.Hp = a.MaxHp;
                G.Emit(new NetAct { Kind = ActKind.Sound, A = 39, P = Num.N(a.Body) });
                a.Hud("Almond water. It'll save you once", 3f);
            }
        }

        /// <summary>One of these that somebody has in their hands now. It's gone from the world.</summary>
        NetThing Reached(Actor a, List<NetThing> from)
        {
            for (int i = from.Count - 1; i >= 0; i--)
            {
                var t = from[i];
                if (t == null) { from.RemoveAt(i); continue; }
                Vector3 p = t.transform.position;
                if ((p - a.Body).sqrMagnitude > 0.9f && (p - a.LeftHand).sqrMagnitude > 0.16f && (p - a.RightHand).sqrMagnitude > 0.16f) continue;
                from.RemoveAt(i);
                Destroy(t.gameObject);
                return t;
            }
            return null;
        }

        void Pull()
        {
            for (int i = 0; i < _pulled.Length; i++)
            {
                if (_pulled[i]) continue;
                var l = Map.Levers[i];
                Vector3 p = l.position + l.rotation * new Vector3(0, 0, 0.16f);
                foreach (var a in People)
                {
                    if (!a.Alive || (a.LeftHand - p).sqrMagnitude > 0.09f && (a.RightHand - p).sqrMagnitude > 0.09f) continue;
                    _pulled[i] = true;
                    _got++;
                    G.Emit(new NetAct { Kind = ActKind.Sound, A = 19, P = Num.N(p) });
                    G.Emit(new NetAct { Kind = ActKind.Fx, A = 55, F = 0.8f, P = Num.N(p) });
                    Noise(a.Feet);
                    if (_got >= _need) Opens(); else All($"{_got}/{_need}", 1.5f);
                    Goal();
                    Marks();
                    break;
                }
            }
        }

        /// <summary>That could be heard.</summary>
        void Noise(Vector3 at)
        {
            foreach (var m in Monsters) if (m != null && !m.Dead && !m.Frozen && (m.transform.position - at).sqrMagnitude < 45f * 45f) m.Investigate(at);
            if (_got * 2 >= _need) More();
        }

        void Opens()
        {
            Info.Extra = 1;
            _clock = Mathf.Max(_clock, Shows - 70f);
            All("Something opened", 3f);
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 5, P = Num.N(_exit) });
        }

        /// <summary>The others wake up.</summary>
        void More()
        {
            if (_stop.Task == WayTask.Run) return;
            for (int i = Monsters.Count; i < _stop.Hunters.Length; i++) Hunter(i, Far(), false).Frozen = false;
        }

        void Hunt(float dt)
        {
            if (_stop.Task == WayTask.Run) { Horde(); return; }
            if (_stop.Nights) { Dream(dt); return; }
            if (_clock > _stop.Calm && Monsters.Count > 0 && Monsters[0].Frozen)
            {
                Monsters[0].Frozen = false;
                G.Emit(new NetAct { Kind = ActKind.Sound, A = 3, P = Num.N(Monsters[0].transform.position + Vector3.up) });
            }
            if (_clock > 110f) More();
            // It never loses you completely: every now and then it goes to have a look where somebody is.
            _stir -= dt;
            if (_stir <= 0f && _clock > _stop.Calm)
            {
                _stir = Random.Range(22f, 38f);
                var who = People.Where(a => a.Alive).OrderBy(_ => Rng.Next()).FirstOrDefault();
                if (who != null) foreach (var m in Monsters) if (m != null && !m.Dead && m.Prey == null && (m.transform.position - who.Body).sqrMagnitude > 24f * 24f) m.Investigate(Round(who.Feet, 11f));
            }
            if (!_stop.Cuts) return;
            _cut -= dt;
            if (_cut > 0f) return;
            _cut = Random.Range(38f, 65f);
            G.Emit(new NetAct { Kind = ActKind.LightsOut, A = Random.Range(5, 9), F = 500f, P = Num.N(Map.Spawn.position) });
        }

        // ---------------------------------------------------------------- Dream Core

        /// <summary>By day there's nobody. The loudspeakers say when it's time to go in; then somebody walks from house to house.</summary>
        void Dream(float dt)
        {
            bool turned = _day.Tick(dt);
            if (_day.Dusk && !_warned)
            {
                _warned = true;
                foreach (var h in DreamMap.Horns) G.Emit(new NetAct { Kind = ActKind.Sound, A = 33, P = Num.N(h) });
                All("It's getting dark. Get in a house", 3.5f);
                Marks();
            }
            if (turned) Turned();
            if (!_day.Night) return;
            _visit -= dt;
            _knock -= dt;
            foreach (var m in Monsters)
            {
                if (m == null || m.Dead) continue;
                if (_knock <= 0f)
                    foreach (var p in People)
                    {
                        // You're in there, and it's at the door.
                        int h = p.Alive ? DreamMap.HomeOf(p.Body) : -1;
                        if (h < 0 || (DreamMap.Doorstep(h) - m.transform.position).sqrMagnitude > 25f) continue;
                        _knock = Random.Range(3.5f, 6f);
                        G.Emit(new NetAct { Kind = ActKind.Sound, A = 17, P = Num.N(DreamMap.Doorstep(h) + Vector3.up) });
                        break;
                    }
                if (_visit > 0f || m.Prey != null) continue;
                _visit = Random.Range(7f, 11f);
                var near = Nearest(m.transform.position, a => !a.IsBot);
                Vector3 from = near != null && Rng.Next(3) != 0 ? near.Body : m.transform.position;
                int to = Enumerable.Range(0, DreamMap.Homes.Count).OrderBy(i => (DreamMap.Homes[i].position - from).sqrMagnitude).Skip(Rng.Next(3)).First();
                m.Investigate(DreamMap.Doorstep(to));
            }
        }

        void Turned()
        {
            _warned = false;
            Marks();
            if (!_day.Night) { foreach (var m in Monsters.ToArray()) Remove(m); All("It's gone", 2f); return; }
            _visit = 4f; _knock = 6f;
            var it = Hunter(0, Far(), false);
            it.Frozen = false;
            it.Sight = 24f;
            it.Cares = a => !DreamMap.Inside(a.Body);
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 25, P = Num.N(it.transform.position + Vector3.up) });
        }

        /// <summary>The last hallway: all of them behind you, and never far.</summary>
        void Horde()
        {
            float pack = 3.3f + 0.012f * _clock;
            int i = 0;
            foreach (var m in Monsters)
            {
                if (m == null || m.Dead) continue;
                float near = Actors.Where(a => a.Alive).Select(a => (a.Body - m.transform.position).magnitude).DefaultIfEmpty(20f).Min();
                m.Pace = pack * (near > 40f ? 2.4f : near > 22f ? 1.5f : near > 12f ? 1.12f : 1f) * (0.94f + 0.025f * (i++ % 6)) / (Core.Monsters.Get(m.Kind).Speed * 1.2f);
            }
        }

        /// <summary>The bots don't want to be alone in here. They run ahead when it's time to run.</summary>
        void Company()
        {
            foreach (var b in Bots)
            {
                Vector3 me = b.transform.position;
                MonsterBot close = null;
                foreach (var m in Monsters) if (m != null && !m.Frozen && (m.transform.position - me).sqrMagnitude < 81f) close = m;
                b.Threat = close != null ? close.transform.position : (Vector3?)null;
                if (_stop.Task == WayTask.Run) { b.Goal = CheatedMap.Along(CheatedMap.Metres(me) + 14f); continue; }
                var with = Nearest(me, p => !p.IsBot);
                if (with == null) { b.Goal = null; continue; }
                if ((with.Feet - me).sqrMagnitude > 25f || Rng.Next(12) == 0) b.Goal = Round(with.Feet, 3.5f);
            }
        }

        // ---------------------------------------------------------------- the sea

        void Sea(float dt)
        {
            float top = Map.OpenSea ?? 0f;
            foreach (var a in People)
            {
                if (!a.Alive) continue;
                bool wet = a.Body.y < top - 0.02f;
                _depths.Tick(a.Id, wet, dt);
                if (wet) continue;
                // The last dry place you were on is where you wake up if it gets you.
                for (int i = 0; i < DarkSeaMap.Stones.Count; i++) if ((DarkSeaMap.Stones[i] - a.Feet).sqrMagnitude < 12f) _stone[a.Id] = i;
            }
            int prey = _depths.Prey();
            var who = prey < 0 ? null : Actors.FirstOrDefault(a => a.Id == prey && a.Alive);
            _turn += dt * 0.22f;
            var near = who ?? People.FirstOrDefault(a => a.Alive);
            Vector3 to = who != null ? new Vector3(who.Body.x, Mathf.Min(top - 1.1f, who.Body.y - 0.5f), who.Body.z)
                : (near != null ? near.Body : _deep) + new Vector3(Mathf.Cos(_turn) * 19f, 0f, Mathf.Sin(_turn) * 19f);
            if (who == null) to.y = top - 5.5f;
            _deep = Vector3.MoveTowards(_deep, to, _depths.Speed(who != null ? prey : -1) * dt);
            if (who != null && _told <= 0f && (_deep - who.Body).magnitude < 14f) { _told = 6f; G.Emit(new NetAct { Kind = ActKind.Sound, A = 3, P = Num.N(_deep) }); who.Ouch(); }
            if (who != null && (_deep - to).magnitude < 1.3f)
            {
                _depths.Forget(who.Id);
                G.Emit(new NetAct { Kind = ActKind.Fx, A = 4, P = Num.N(new Vector3(who.Body.x, top, who.Body.z)) });
                G.Emit(new NetAct { Kind = ActKind.Sound, A = 7, P = Num.N(who.Body) });
                if (Saved(who)) { Put(who, Dry(who)); _deep += Vector3.down * 6f; }
                else { Blood(who.Body, Vector3.up); Kill(null, who); _deep += Vector3.down * 9f; }
            }
            _bite -= dt;
            if (_bite <= 0f) { _bite = 0.25f; Marks(); }
        }

        Vector3 Dry(Actor a) { int i; return _stone.TryGetValue(a.Id, out i) && i < DarkSeaMap.Stones.Count ? DarkSeaMap.Stones[i] : Map.Spawn.position; }

        // ---------------------------------------------------------------- on, or once more

        protected override void OnKill(Actor by, Actor target)
        {
            if (target.IsBot || _going) return;
            if (_stop.Task == WayTask.Swim) { Return(target, 3f, () => Dry(target), a => { }); return; }
            if (People.Any(p => p.Alive)) { target.Hud("They have to find the way out without you now", 4f); return; }
            Leave(World.Level, "You wake up in the same place", 3.5f);
        }

        protected override void TimeUp() => Leave(World.Level, "The lights went out for good", 3f);

        void Through(Actor first)
        {
            foreach (var p in People)
            {
                p.Command(new NetAct { Kind = ActKind.WayTo, A = WayOut.Last(World.Level) ? WayOut.Stops.Count : WayOut.After(World.Level) });
            }
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 13, P = Num.N(first.Head) });
            if (WayOut.Last(World.Level)) { _going = true; Finish("YOU'RE OUT"); return; }
            foreach (var p in People) p.Reward(WayOut.Pay(World.Level), "");
            Leave(WayOut.After(World.Level), null, 0.4f);
        }

        void Leave(int level, string text, float after)
        {
            if (_going) return;
            _going = true;
            foreach (var m in Monsters) if (m != null) m.Frozen = true;
            if (text != null) All(text, after);
            StartCoroutine(Later(after, () => G.Deeper(level)));
        }

        /// <summary>For the automatic playtest.</summary>
        public void DevWay(string what)
        {
            if (what == "out") { Info.Extra = 1; Put(People.First(), _exit); }
            else if (what == "all") { _got = _need; for (int i = 0; i < _pulled.Length; i++) _pulled[i] = true; Opens(); Goal(); Marks(); }
            else if (what == "item" && _items.Count > 0 && _items[0] != null) Put(People.First(), _items[0].transform.position);
            else if (what == "drink" && _drinks.Count > 0 && _drinks[0] != null) Put(People.First(), _drinks[0].transform.position);
            else if (what == "dusk" && _stop.Nights) { _day.Turn(); Turned(); }
            else if (what == "calm") foreach (var m in Monsters) m.Frozen = true;
        }
        public string DevState => $"way {World.Level} got {_got}/{_need} open {Info.Extra} drinks {_has.Values.Sum()} monsters {Monsters.Count}" + (_stop.Nights ? _day.Night ? " night" : " day" : "");
    }

    /// <summary>What everybody sees of it: the door and what's behind it, the switches, and something big in the water.</summary>
    public class WayView : MonoBehaviour
    {
        /// <summary>For the automatic playtest.</summary>
        public static int Doors, Levers;
        WayStop _stop;
        GameMap _map;
        Transform _leaf, _far, _deep;
        Light _glow;
        float _open;
        int _state, _hour;
        Vector3 _to, _way = Vector3.forward;
        readonly List<Transform> _handles = new List<Transform>();
        readonly List<Renderer> _lamps = new List<Renderer>();
        readonly List<bool> _on = new List<bool>();

        public static WayView On(ModeView v, WorldInfo w)
        {
            var me = v.gameObject.AddComponent<WayView>();
            me._stop = WayOut.At(w.Level);
            me._map = Game.Instance.Map;
            me.Build();
            return me;
        }

        void Build()
        {
            Doors = Levers = 0;
            var at = _map.Exit;
            var way = ExitSigns.Way(_map.Spawn.position, at.position);
            ExitSigns.Put(transform, way);
            // A door that stands in the open looks at whoever comes along that way.
            if (way != null && way.Count > 1 && Quaternion.Angle(at.rotation, Quaternion.identity) < 1f)
            {
                Vector3 back = way[way.Count - 2] - at.position;
                at.rotation = Quaternion.Euler(0, Mathf.Round(Mathf.Atan2(back.x, back.z) * Mathf.Rad2Deg / 90f) * 90f, 0);
            }
            var root = new GameObject("WayOut").transform;
            root.SetParent(transform, false);
            root.SetPositionAndRotation(at.position, at.rotation);
            // You hear it humming before you see it.
            var hum = Sfx.Looped(root.gameObject, Sfx.Hum, 1f, false);
            hum.rolloffMode = AudioRolloffMode.Linear; hum.minDistance = 1.5f; hum.maxDistance = 20f;
            {
                var door = Make.Model("WayDoor", root);
                if (door != null)
                {
                    foreach (var t in door.GetComponentsInChildren<Transform>()) if (t.name == "Door_Leaf") _leaf = t;
                    foreach (var t in door.GetComponentsInChildren<Transform>()) if (t.name == "Brass_LeafKnob" && _leaf != null) t.SetParent(_leaf, true);
                    Doors = 1;
                }
                var l = new GameObject("Glow").AddComponent<Light>();
                l.transform.SetParent(root, false);
                l.transform.localPosition = new Vector3(0, 1.3f, 0.7f);
                l.color = new Color(1f, 0.95f, 0.8f); l.range = 7f; l.intensity = 0f; l.shadows = LightShadows.None;
                _glow = l;
            }
            // Through every wall, once you've been looking for long enough.
            _far = Make.Shape(PrimitiveType.Sphere, root, "Beacon", new Vector3(0, 1.2f, 0), Vector3.one * 0.35f, "Ghost").transform;
            _far.GetComponent<Renderer>().sharedMaterial = EchoMark.Blue; // it shows through walls
            _far.gameObject.SetActive(false);
            if (_stop.Task == WayTask.Levers)
                foreach (var p in _map.Levers)
                {
                    var b = Make.Model("Breaker", transform);
                    if (b == null) continue;
                    b.transform.SetPositionAndRotation(p.position, p.rotation);
                    foreach (var t in b.GetComponentsInChildren<Transform>()) if (t.name == "Red_Lever") _handles.Add(t);
                    foreach (var r in b.GetComponentsInChildren<Renderer>()) if (r.name == "NeonRed_Lamp") _lamps.Add(r);
                    _on.Add(false);
                    Levers++;
                }
            if (_stop.Task != WayTask.Swim) return;
            var w = Make.Model("Whale", transform);
            if (w == null) return;
            foreach (var r in w.GetComponentsInChildren<Renderer>()) r.sharedMaterial = Palette.Mat("HullDark");
            foreach (var c in w.GetComponentsInChildren<Collider>()) Destroy(c);
            _deep = w.transform;
            foreach (int s in new[] { -1, 1 }) Make.Shape(PrimitiveType.Sphere, _deep, "Eye", new Vector3(s * 1.9f, 0.6f, 4.6f), Vector3.one * 0.34f, "MonsterEye", false);
            _deep.position = _to = new Vector3(0, -14f, 60f);
        }

        public void Hear(RoundInfo r)
        {
            if (r.Extra > 0 && _state == 0 && _leaf != null) Sfx.Play(Sfx.Door, _leaf.position, 1f);
            _state = r.Extra;
            _far.gameObject.SetActive(_state == 2);
            foreach (var o in r.Options)
            {
                if (!o.StartsWith("way-")) continue;
                var p = o.Split(' ');
                int i;
                if (p[0] == "way-lever" && p.Length == 3 && int.TryParse(p[1], out i) && i >= 0 && i < _on.Count) _on[i] = p[2] == "1";
                if (p[0] == "way-night" && p.Length == 2 && int.TryParse(p[1], out i) && i != _hour) { _hour = i; Game.Instance.Map.Lights.Set(i == 2 ? 0.085f : i == 1 ? 0.42f : 1f, i == 0 ? 0.8f : 1.2f, i == 2, i == 2); }
                float x, y, z;
                if (p[0] == "way-deep" && p.Length == 4 && Num.Read(p[1], out x) && Num.Read(p[2], out y) && Num.Read(p[3], out z)) _to = new Vector3(x, y, z);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _open = Mathf.MoveTowards(_open, _state > 0 ? 1f : 0f, dt * 0.7f);
            if (_leaf != null) _leaf.localRotation = Quaternion.Euler(0, -104f * Mathf.SmoothStep(0f, 1f, _open), 0);
            if (_glow != null) _glow.intensity = _open * (1.9f + 0.25f * Mathf.Sin(Time.time * 7f));
            if (_state == 2) _far.localScale = Vector3.one * (0.28f + 0.09f * Mathf.Sin(Time.time * 4f)) * Mathf.Clamp((_far.position - Game.Instance.Player.HeadPosition).magnitude * 0.09f, 1f, 6f);
            for (int i = 0; i < _handles.Count && i < _on.Count; i++)
            {
                _handles[i].localRotation = Quaternion.Slerp(_handles[i].localRotation, Quaternion.Euler(_on[i] ? 130f : 0f, 0, 0), dt * 9f);
                if (i < _lamps.Count) { var want = Palette.Mat(_on[i] ? "NeonGreen" : "NeonRed"); if (_lamps[i].sharedMaterial != want) _lamps[i].sharedMaterial = want; }
            }
            if (_deep == null) return;
            Vector3 was = _deep.position, now = Vector3.Lerp(was, _to, 1f - Mathf.Exp(-dt * 3.5f));
            if ((now - was).sqrMagnitude > 0.00001f) _way = Vector3.Slerp(_way, (now - was).normalized, dt * 2f);
            _deep.position = now;
            if (_way.sqrMagnitude > 0.01f) _deep.rotation = Quaternion.LookRotation(_way) * Quaternion.Euler(0, Mathf.Sin(Time.time * 2.2f) * 6f, 0);
        }
    }
}
