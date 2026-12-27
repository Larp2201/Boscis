using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// Nothing To See Here: you've got something in your neighbourhood that shouldn't be there. Hide it before the police come,
    /// stand there looking innocent while they search, and get it out of the bin they're walking up to. Never, ever touch an officer.
    /// </summary>
    public class PoliceMode : PartyMode
    {
        public const int Pick = 71, Put_ = 72, Out = 73, Talk = 74;
        public static readonly string[] Boxes = { "WheelieBin", "ChestFreezer", "Dumpster", "Wardrobe", "WheelieBin", "Closet", "Fridge" };
        public static readonly string[] Names = { "BIN", "FREEZER", "SKIP", "WARDROBE", "BIN", "CLOSET", "FRIDGE" };
        protected override int Fill => 3;
        protected override bool Combat => true;
        protected override float Length => 1500f;
        protected override bool AskEnd => false;

        sealed class Box { public int Kind; public Vector3 At; public float Yaw, Done; public string In; }
        sealed class Cop { public BotActor A; public int Box = -1; public float Look, Chat, Bored; }
        enum Part { Choose, Hide, Search, Done }
        readonly Hunch _h = new Hunch();
        readonly Loads _loads = new Loads();
        readonly List<Box> _boxes = new List<Box>();
        readonly List<Cop> _cops = new List<Cop>();
        readonly Dictionary<int, int> _votes = new Dictionary<int, int>();
        readonly Dictionary<Actor, Vector3> _was = new Dictionary<Actor, Vector3>();
        Part _part;
        float _left = 12f;
        int _round = 1;
        bool _body, _over;
        Vector3 _mid, _car;
        float _carYaw;
        IEnumerable<Actor> Crew => Actors.Where(a => a.Team == 0);

        protected override void Setup()
        {
            Info.Goal = "What have you got?";
            foreach (var a in Actors) { a.Team = 0; a.Give(WeaponId.None, true); }
            var all = Map.RunnerSpawns.Concat(Map.HillSpots).Concat(Map.ItemSpots).ToList();
            // The street where most places are close together: that's your neighbourhood.
            _mid = all.OrderBy(p => all.OrderBy(q => (q - p).sqrMagnitude).Take(9).Sum(q => (q - p).magnitude)).First();
            int n = 0;
            foreach (var p in all.OrderBy(q => (q - _mid).sqrMagnitude))
            {
                if (_boxes.Count >= 9) break;
                if (_boxes.Any(b => (b.At - p).sqrMagnitude < 49f)) continue;
                Vector3 at;
                if (!GameMap.NavPoint(p + Quaternion.Euler(0, Rng.Next(360), 0) * Vector3.forward * 1.2f, 2f, out at) || Mathf.Abs(at.y - _mid.y) > 9f) continue;
                _boxes.Add(new Box { Kind = n++ % Boxes.Length, At = at, Yaw = Wall(at) });
            }
            int i = 0;
            foreach (var a in Actors) Put(a, Round(_mid, 3f + i++ * 0.4f));
            _car = Map.Parking.Count > 0 ? Map.Parking.OrderBy(p => (p.position - _mid).sqrMagnitude).First().position : Round(_mid, 12f);
            _carYaw = Rng.Next(360);
            Show();
        }

        /// <summary>With its back to the nearest wall.</summary>
        static float Wall(Vector3 at)
        {
            float best = 99f, yaw = 0f;
            for (int i = 0; i < 8; i++)
            {
                RaycastHit hit;
                if (Physics.Raycast(at + Vector3.up * 0.7f, Quaternion.Euler(0, i * 45f, 0) * Vector3.forward, out hit, 5f, Layers.WorldMask, QueryTriggerInteraction.Ignore) && hit.distance < best) { best = hit.distance; yaw = i * 45f + 180f; }
            }
            return yaw;
        }

        protected override void OnStart() { foreach (var a in People) a.Hud("NOTHING TO SEE HERE\nWhat did you bring home?", 5f); }
        protected override void OnJoin(Actor a) { a.Team = 0; a.Give(WeaponId.None, true); Put(a, Round(_mid, 4f)); }
        protected override void OnLeave(Actor a) { _loads.Put(a); _votes.Remove(a.Id); }
        protected override void OnKill(Actor by, Actor target) { _loads.Put(target); if (target.Team == 0) Return(target, 4f, () => Round(_mid, 5f), a => { }); }

        /// <summary>Officers don't hurt you, and if you hurt one of them it's over.</summary>
        protected override bool CanHurt(Actor by, Actor target)
        {
            if (by != null && target.Team == 1 && by.Team == 0 && !by.IsBot && Playing && !_over) { _over = true; StartCoroutine(Later(0f, () => Lose($"{by.Name} ATTACKED AN OFFICER"))); }
            return false;
        }

        public override void Request(Actor who, NetAct a)
        {
            if (!Playing || a.Kind != ActKind.Perk || who.Team != 0 || !who.Alive) return;
            if (a.A <= Loads.Drop) { bool took; var l = _loads.Ask(who, a, out took); if (l != null) { if (!took) Into(who, l, Near(who, 2.2f, b => b.In == null)); Show(); } }
            else if (a.A == Pick && _part == Part.Choose) { _votes[who.Id] = a.B; Show(); if (People.All(p => _votes.ContainsKey(p.Id))) _left = Mathf.Min(_left, 1f); }
            else if (a.A == Out && a.B >= 0 && a.B < _boxes.Count) Take(who, _boxes[a.B]);
            else if (a.A == Talk) Chat(who);
        }

        Box Near(Actor who, float far, System.Func<Box, bool> which) => _boxes.Where(b => which(b) && (b.At - who.Feet).sqrMagnitude < far * far).OrderBy(b => (b.At - who.Feet).sqrMagnitude).FirstOrDefault();

        void Into(Actor who, Loads.Load l, Box b)
        {
            if (b == null) return;
            _loads.Remove(l);
            b.In = l.Look;
            who.Score++;
            who.Hud($"In the {Names[b.Kind].ToLowerInvariant()}", 1.4f);
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 5, P = Num.N(b.At) });
        }

        void Take(Actor who, Box b)
        {
            if (b.In == null || _loads.Of(who) != null || (b.At - who.Feet).sqrMagnitude > 9f) return;
            string look = b.In;
            b.In = null;
            _loads.Pick(who, _loads.Add(look, who.Feet));
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 5, P = Num.N(b.At) });
            Show();
        }

        /// <summary>"Lovely evening, officer." Works for a moment, and every time he likes it less.</summary>
        void Chat(Actor who)
        {
            var c = _cops.Where(x => Time.time > x.Bored && (x.A.Body - who.Body).sqrMagnitude < 9f).OrderBy(x => (x.A.Body - who.Body).sqrMagnitude).FirstOrDefault();
            if (c == null) return;
            c.Chat = 6f;
            c.Bored = Time.time + 18f;
            _h.Chat();
            who.Hud("Evening, officer...", 1.6f);
            c.A.Bot.Watch = who.Head;
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 0, P = Num.N(c.A.Head) });
        }

        // ---------------------------------------------------------------- the rounds

        void Goods()
        {
            _loads.All.Clear();
            foreach (var b in _boxes) { b.In = null; b.Done = 0f; }
            int n = _h.Goods(_round, _body);
            for (int i = 0; i < n; i++) _loads.Add(_body ? "body" : "nanas", Round(_mid, 1.5f + i * 0.6f));
            _part = Part.Hide;
            _left = Hunch.Hiding;
            All((_body ? "GET RID OF " + (n == 1 ? "HIM" : "THEM") : "HIDE THE BANANAS") + $"\nPolice in {(int)_left} seconds", 4f);
        }

        void Police()
        {
            _part = Part.Search;
            _left = Hunch.Looking + 5f * _round;
            int n = _h.Officers(_round);
            for (int i = 0; i < n; i++)
            {
                var b = SpawnAs(Round(_car, 2f + i * 0.5f), BotLook.Police + Rng.Next(20), WeaponId.None);
                b.Actor.Team = 1;
                b.SpeedScale = 0.62f;
                _cops.Add(new Cop { A = b.Actor });
            }
            All("POLICE!\nAct normal", 2.6f);
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 33, P = Num.N(_car) });
        }

        void Off() { foreach (var c in _cops) if (!c.A.Gone) Dismiss(c.A.Bot, 0f); _cops.Clear(); }

        void Lose(string why)
        {
            if (!Playing) return;
            int pay = 0;
            for (int i = 1; i < _round; i++) pay += Hunch.Pay(i);
            Finish(why + $"\n{_round - 1} searches survived   {pay} coins", a => false, 10, Mathf.Max(10, pay));
        }

        protected override void Tick(float dt)
        {
            _left -= dt;
            if (_loads.Follow()) Dirty();
            foreach (var b in _boxes) b.Done = Mathf.Max(0f, b.Done - dt);
            if (_part == Part.Search) Search(dt);
            if (!Playing) return;
            if (_left <= 0f)
            {
                switch (_part)
                {
                    case Part.Choose:
                        int body = _votes.Values.Count(v => v == 1), nana = _votes.Values.Count(v => v == 0);
                        _body = body > nana || body == nana && Rng.Next(2) == 0;
                        Goods();
                        break;
                    case Part.Hide: Police(); break;
                    case Part.Search:
                        Off();
                        foreach (var a in People) a.Reward(Hunch.Pay(_round), "They left");
                        if (_round >= Hunch.Rounds) { Finish("CASE CLOSED\nThey never found a thing", a => a.Team == 0, 200, 10); return; }
                        All($"THEY'RE LEAVING\n+{Hunch.Pay(_round)} coins. They'll be back with more", 4f);
                        _round++;
                        Goods();
                        break;
                }
            }
            if (Now(dt, 0.25f)) { Friends(); Show(); }
        }

        /// <summary>Does he see this from where he stands?</summary>
        static bool Sees(Actor cop, Vector3 at, float far)
        {
            Vector3 d = at - cop.Head;
            return d.magnitude < far && Vector3.Dot(cop.Forward, d.normalized) > 0.35f && !Physics.Linecast(cop.Head, at, Layers.WorldMask, QueryTriggerInteraction.Ignore);
        }

        void Search(float dt)
        {
            int running = 0, hanging = 0;
            foreach (var a in People)
            {
                Vector3 was;
                float pace = _was.TryGetValue(a, out was) ? (a.Body - was).magnitude / Mathf.Max(dt, 0.001f) : 0f;
                _was[a] = Vector3.Lerp(was, a.Body, _was.ContainsKey(a) ? 1f : 1f);
                if (!a.Alive || !_cops.Any(c => (c.A.Body - a.Body).sqrMagnitude < 81f)) continue;
                if (pace > 4.5f && pace < 30f) running++;
                if (_boxes.Any(b => b.In != null && (b.At - a.Feet).sqrMagnitude < 5f) && _cops.Any(c => (c.A.Body - a.Body).sqrMagnitude < 49f)) hanging++;
            }
            _h.Tick(dt, running, hanging);
            bool snap = _h.Snaps();
            if (snap) All("THEY'RE ON TO YOU", 1.8f);
            foreach (var c in _cops.ToList())
            {
                if (c.A.Gone) { _cops.Remove(c); continue; }
                var l = _loads.All.FirstOrDefault(x => Sees(c.A, x.At + Vector3.up * (x.By != null ? 0.6f : 0.25f), x.By != null ? 9f : 11f));
                if (l != null) { Lose(l.By != null ? $"{l.By.Name} WAS CAUGHT RED-HANDED" : _body ? "THEY FOUND HIM" : "THEY FOUND THE BANANAS"); return; }
                if (c.Chat > 0f) { c.Chat -= dt; c.A.Bot.Goal = c.A.Feet; if (c.Chat <= 0f) c.A.Bot.Watch = null; continue; }
                if (snap && c == _cops[0]) { int f = _boxes.FindIndex(b => b.In != null); if (f >= 0) { c.Box = f; c.Look = 0f; } }
                if (c.Box < 0)
                {
                    c.Look -= dt;
                    if (c.Look > 0f) continue;
                    c.Box = _h.Next(Rng, _boxes.Count, b => _boxes[b].In != null, b => _boxes[b].Done <= 0f && !_cops.Any(o => o.Box == b), _round);
                    c.Look = 0f;
                    if (c.Box < 0) { c.Look = 3f; c.A.Bot.Goal = Round(_mid, 12f); continue; }
                }
                var box = _boxes[c.Box];
                Vector3 front = box.At + Quaternion.Euler(0, box.Yaw, 0) * Vector3.forward * 1.3f;
                if ((c.A.Feet - box.At).magnitude > 2.3f) { c.A.Bot.Goal = front; continue; }
                c.A.Bot.Goal = c.A.Feet;
                c.A.Bot.Watch = box.At + Vector3.up * 0.8f;
                if (c.Look == 0f) G.Emit(new NetAct { Kind = ActKind.Sound, A = 5, P = Num.N(box.At) });
                c.Look += dt;
                if (c.Look < Hunch.Look) continue;
                if (box.In != null) { Lose(_body ? $"HE WAS IN THE {Names[box.Kind]}" : $"THE BANANAS WERE IN THE {Names[box.Kind]}"); return; }
                box.Done = 40f; // been there
                c.Box = -1;
                c.Look = 2f;
                c.A.Bot.Watch = null;
            }
        }

        /// <summary>Bots that live here carry things to a box, and then hang about.</summary>
        void Friends()
        {
            foreach (var b in Bots.ToList())
            {
                if (b.Actor.Team != 0 || !b.Actor.Alive) continue;
                var me = b.Actor;
                var l = _loads.Of(me);
                if (_part == Part.Choose) continue;
                if (l != null)
                {
                    var box = _boxes.Where(x => x.In == null).OrderBy(x => (x.At - me.Feet).sqrMagnitude).FirstOrDefault();
                    if (box == null) continue;
                    b.Goal = box.At;
                    if ((box.At - me.Feet).sqrMagnitude < 5f) Into(me, l, box);
                    continue;
                }
                var free = _loads.Free(me.Feet);
                if (free != null && (_part == Part.Hide || !_cops.Any(c => (c.A.Body - free.At).sqrMagnitude < 200f)))
                {
                    b.Goal = free.At;
                    if ((free.At - me.Feet).sqrMagnitude < 4f) _loads.Pick(me, free);
                    continue;
                }
                if (!b.Goal.HasValue || Rng.Next(16) == 0) b.Goal = Round(_mid, 9f);
            }
        }

        /// <summary>For the automatic playtest.</summary>
        public void DevPolice(string what)
        {
            var me = People.FirstOrDefault();
            if (what == "next") _left = 0.01f;
            if (what == "body" && me != null) { _votes[me.Id] = 1; _left = 0.01f; }
            if (what == "bananas" && me != null) { _votes[me.Id] = 0; _left = 0.01f; }
            if (what == "hide") { foreach (var l in _loads.All.ToList()) { var b = _boxes.FirstOrDefault(x => x.In == null); if (b == null) break; if (l.By != null) _loads.Put(l.By); _loads.Remove(l); b.In = l.Look; } }
            if (what == "pick" && me != null) { var l = _loads.Free(me.Feet); if (l != null) { Put(me, l.At); l.At = me.Feet; _loads.Pick(me, l); } }
            Show();
        }
        public string State => $"{_part} {_round} {_boxes.Count} {_boxes.Count(b => b.In != null)} {_cops.Count} {Mathf.RoundToInt(_h.Nerves)} {(_body ? "body" : "bananas")} {Num.S(_boxes.Count > 0 ? _boxes[0].At.x : 0)},{Num.S(_boxes.Count > 0 ? _boxes[0].At.y : 0)},{Num.S(_boxes.Count > 0 ? _boxes[0].At.z : 0)}";

        void Show()
        {
            var o = Info.Options;
            o.Clear();
            int body = _votes.Values.Count(v => v == 1), nana = _votes.Values.Count(v => v == 0);
            o.Add($"stat-police {(int)_part} {Num.S(_left)} {_round} {Num.S(_h.Nerves)} {nana} {body} {Num.S(_mid.x)} {Num.S(_mid.y)} {Num.S(_mid.z)}");
            o.Add($"stat-car {Num.S(_car.x)} {Num.S(_car.y)} {Num.S(_car.z)} {Num.S(_carYaw)}");
            for (int i = 0; i < _boxes.Count; i++)
            {
                var b = _boxes[i];
                var c = _cops.FirstOrDefault(x => x.Box == i);
                int look = c == null ? 0 : (c.A.Feet - b.At).magnitude > 2.3f ? 1 : 2;
                o.Add($"stat-box {i} {b.Kind} {Num.S(b.At.x)} {Num.S(b.At.y)} {Num.S(b.At.z)} {Num.S(b.Yaw)} {(b.In != null ? 1 : 0)} {look}");
            }
            _loads.Write(o);
            if (Playing) Info.Goal = (_part == Part.Choose ? "What have you got?" : _part == Part.Hide ? "Hide it" : "Act normal") + $"   {Clock(Mathf.Max(0, _left))}   Search {_round}/{Hunch.Rounds}";
            Dirty();
        }
    }
}
