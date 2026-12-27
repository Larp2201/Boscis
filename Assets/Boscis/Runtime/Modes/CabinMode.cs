using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// Last Winter: no bots, only you and the cabin. Board it up before it gets dark. Krampus and the Wendigo take turns:
    /// one tries your windows, the other walks through the town. By day you fetch what you need for the next night.
    /// </summary>
    public class CabinMode : PartyMode
    {
        public const int Shot = 70;
        protected override int Fill => 0;
        protected override float Length => 3600f;
        protected override bool AskEnd => false;

        sealed class Stag { public int Id; public Vector3 At, To; public float Yaw, Wait, Pace; public bool Down; }
        readonly Winter _w = new Winter();
        readonly Loads _loads = new Loads();
        readonly Knocks _knocks = new Knocks();
        readonly List<Stag> _stags = new List<Stag>();
        readonly Dictionary<Actor, float> _under = new Dictionary<Actor, float>();
        readonly Dictionary<Actor, int> _hungry = new Dictionary<Actor, int>();
        MonsterBot _home, _town;
        int _at = -1, _hp;
        float _go, _tear, _in = -1f, _nudge, _walk, _warn;
        bool _robbed;

        static bool Home(Actor a) => CabinMap.Home(a.Feet);
        bool Intact(int i) => _knocks.All[i].Done > 0;

        protected override void Setup()
        {
            Info.Goal = "Get ready";
            foreach (var o in CabinMap.Openings) _knocks.Add(o.Door ? "door" : "window", o.At, o.Yaw, o.Door ? 6 : 5);
            foreach (var a in Actors) Kit(a);
            foreach (var a in People) a.Hud("LAST WINTER\nIt's getting dark. Hammer boards over the door\nand the windows, or hide under something.", 8f);
            _loads.Add("wood", CabinMap.On(CabinMap.Woods[0])); _loads.Add("wood", CabinMap.On(CabinMap.Woods[1])); _loads.Add("water", CabinMap.On(CabinMap.Well + new Vector3(-1.5f, 0, 0.4f)));
            Herd();
            Show();
        }

        void Kit(Actor a) { a.Team = 0; Gun(a, WeaponId.DoubleBarrel); }
        protected override bool CanHurt(Actor by, Actor target) => false; // it's cold enough already
        protected override void OnJoin(Actor a) { Kit(a); Put(a, Map.RunnerSpawns[0]); if (_w.Now == Hour.Night && _w.Night > 1) a.Hud("Quiet. It's night.", 3f); }
        protected override void OnLeave(Actor a) => _loads.Put(a);
        protected override void OnKill(Actor by, Actor target)
        {
            _loads.Put(target);
            if (People.Any(a => a.Alive)) target.Hud("If they make it to the morning, you're back", 5f);
        }

        public override void Request(Actor who, NetAct a)
        {
            if (!Playing || a.Kind != ActKind.Perk) return;
            if (a.A <= Loads.Drop) { bool took; var l = _loads.Ask(who, a, out took); if (l != null) { if (!took) Stow(who, l); Show(); } }
            else if (a.A == Loads.Knock) { if (_knocks.Ask(who, a) != null) Show(); }
            else if (a.A == Shot)
            {
                var s = _stags.Find(x => x.Id == a.B && !x.Down);
                if (s == null || (s.At - who.Body).sqrMagnitude > 70f * 70f) return;
                s.Down = true;
                _loads.Add("meat", s.At + new Vector3(0.5f, 0.05f, 0)); _loads.Add("meat", s.At + new Vector3(-0.5f, 0.05f, 0.3f));
                who.Score += 2;
                who.Hud("Dinner. Carry it home", 2f);
                foreach (var o in _stags) if (!o.Down && (o.At - s.At).sqrMagnitude < 40f * 40f) Flee(o, who.Body);
                Show();
            }
        }

        void Stow(Actor who, Loads.Load l)
        {
            if (!CabinMap.Home(l.At + Vector3.up * 0.3f) || !_w.Stow(l.Look)) return;
            _loads.Remove(l);
            who.Score++;
            who.Hud($"Food {_w.Food}   Water {_w.Water}   Wood {_w.Wood}", 1.6f);
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 5, P = Num.N(who.Body) });
        }

        // ---------------------------------------------------------------- day

        void Herd()
        {
            _stags.Clear();
            var at = Shuffled(CabinMap.Stags);
            for (int i = 0; i < 4; i++) _stags.Add(new Stag { Id = _w.Night * 10 + i, At = CabinMap.On(at[i]), To = CabinMap.On(at[i]), Yaw = Rng.Next(360) });
        }

        void Flee(Stag s, Vector3 from)
        {
            Vector3 way = s.At - from; way.y = 0;
            s.To = s.At + (way.normalized + Random.insideUnitSphere * 0.6f) * 26f;
            s.To = new Vector3(Mathf.Clamp(s.To.x, -46f, 46f), 0, Mathf.Clamp(s.To.z, -26f, 90f));
            s.Pace = 8.5f;
        }

        void Graze(float dt)
        {
            foreach (var s in _stags)
            {
                if (s.Down) continue;
                if (s.Pace < 5f) foreach (var a in People) if (a.Alive && (a.Body - s.At).sqrMagnitude < 13f * 13f) { Flee(s, a.Body); break; }
                Vector3 d = s.To - s.At; d.y = 0;
                if (d.magnitude < 0.6f)
                {
                    s.Pace = 0f;
                    s.Wait -= dt;
                    if (s.Wait > 0f) continue;
                    s.Wait = Random.Range(3f, 9f);
                    s.To = s.At + new Vector3(Random.Range(-7f, 7f), 0, Random.Range(-7f, 7f));
                    s.Pace = 1.2f;
                    continue;
                }
                float want = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                s.Yaw = Mathf.MoveTowardsAngle(s.Yaw, want, 260f * dt);
                s.At = CabinMap.On(s.At + Quaternion.Euler(0, s.Yaw, 0) * Vector3.forward * Mathf.Min(s.Pace * dt, d.magnitude));
            }
        }

        void Morning()
        {
            foreach (var m in new[] { _home, _town }) Remove(m);
            _home = _town = null;
            _in = -1f;
            foreach (var a in People.ToList()) if (!a.Alive) { a.Revive(); Put(a, Map.RunnerSpawns[Rng.Next(Map.RunnerSpawns.Count)]); Kit(a); }
            int hungry = _w.Breakfast(People.Count());
            foreach (var a in Shuffled(People))
            {
                if (hungry-- > 0)
                {
                    int n; _hungry.TryGetValue(a, out n); _hungry[a] = n + 1;
                    a.Hud(n == 0 ? "Nothing for you. You're weak" : "You're starving", 4f);
                    Hurt(null, a, n == 0 ? 50 : 100);
                }
                else _hungry[a] = 0;
                a.Reward(20, "Night survived");
            }
            foreach (var l in _loads.All.Where(l => l.By == null && !CabinMap.Home(l.At)).ToList()) _loads.Remove(l);
            int crowd = People.Count(), tins = Mathf.Min(CabinMap.Tins.Length, 4 + crowd), water = 2 + (crowd + 1) / 2, wood = Mathf.Min(CabinMap.Woods.Length, 3 + crowd / 2);
            var t = Shuffled(CabinMap.Tins);
            for (int i = 0; i < tins; i++) _loads.Add("tin", Ground(t[i]));
            for (int i = 0; i < water; i++) _loads.Add("water", CabinMap.On(CabinMap.Well + Quaternion.Euler(0, i * 47f + 200f, 0) * Vector3.forward * 1.7f));
            var w = Shuffled(CabinMap.Woods);
            for (int i = 0; i < wood; i++) _loads.Add("wood", CabinMap.On(w[i]));
            Herd();
            All($"DAY {_w.Night}\nWater from the well, wood from the trees,\ntins from the town, or go hunting", 6f);
        }

        /// <summary>The floor of the house, not its roof.</summary>
        static Vector3 Ground(Vector3 p)
        {
            RaycastHit hit;
            return Physics.Raycast(p + Vector3.up * 1.4f, Vector3.down, out hit, 6f, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? hit.point + Vector3.up * 0.02f : CabinMap.On(p);
        }

        // ---------------------------------------------------------------- night

        /// <summary>Under a table or a bed, sitting still, and nobody saw you get there.</summary>
        bool Hides(Actor a) { float t; return _under.TryGetValue(a, out t) && t > 1.2f; }

        void Night()
        {
            _robbed = false; _at = -1; _in = -1f; _go = 5f;
            var home = _w.KrampusAtHome ? MonsterKind.Krampus : MonsterKind.Wendigo;
            var town = _w.KrampusAtHome ? MonsterKind.Wendigo : MonsterKind.Krampus;
            _home = SpawnMonster(home, CabinMap.On(new Vector3(Rng.Next(2) == 0 ? -22f : 22f, 0, -14f)), Caught, false);
            _town = SpawnMonster(town, CabinMap.On(new Vector3(0, 0, 86f)), Caught, false);
            foreach (var m in new[] { _home, _town }) { m.Undying = true; m.Pace = 0.92f + 0.03f * _w.Night; m.Sight = 26f; }
            _home.Cares = a => !Hides(a) && (_in >= 0f || !Home(a));
            _town.Cares = a => !Hides(a) && !Home(a);
            _hp = _home.Hp;
            foreach (var a in People) a.Hud($"NIGHT {_w.Night}\n{Monsters_(home)} is coming to the cabin", 4f);
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 9, P = Num.N(CabinMap.Town + Vector3.up * 14f) });
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 12, P = Num.N(_home.transform.position) });
        }
        static string Monsters_(MonsterKind k) => Core.Monsters.Get(k).Name;

        void Caught(MonsterBot m, Actor a)
        {
            if (!a.Alive || Mods.Invincible && a is LocalActor) return;
            if (m == _home && _in < 0f && Home(a)) return; // not through the wall
            G.Emit(new NetAct { Kind = ActKind.Fx, A = 3, P = Num.N(a.Body) });
            Kill(null, a);
            m.Rest(3f);
        }

        void Prowl(float dt)
        {
            foreach (var a in People) { float t; _under.TryGetValue(a, out t); _under[a] = a.Alive && RunnerUnder(a) ? t + dt : 0f; }
            if (_home == null) return;
            // Enough lead in it and it goes for a walk.
            if (_home.Hp < _hp - 130) { _hp = _home.Hp; _home.Rest(5f); if (_in >= 0f) Leave(); _go = 12f; _at = -1; }
            Vector3 p = _home.transform.position;
            if (_in >= 0f)
            {
                _in += dt;
                if (_in > 2.5f && !_robbed && !People.Any(a => a.Alive && Home(a)))
                {
                    _robbed = true;
                    int n = _w.Robbed();
                    All("Something's in your cabin" + (n > 0 ? "" : "..."), 3f);
                    G.Emit(new NetAct { Kind = ActKind.Sound, A = 17, P = Num.N(CabinMap.Pantry) });
                }
                if (_in > 17f) { Leave(); _go = 14f; }
                else if (_home.Prey == null && (_nudge -= dt) <= 0f) { _nudge = 3f; _home.Investigate(Map.RunnerSpawns[Rng.Next(Map.RunnerSpawns.Count)]); }
                return;
            }
            if (CabinMap.Home(p)) Leave(); // came in through a door that's shut? No.
            if (_home.Prey != null) { _at = -1; return; }
            _go -= dt;
            if (_at < 0)
            {
                if (_go > 0f) return;
                _at = Rng.Next(CabinMap.Openings.Length);
                // It prefers what nobody boarded up.
                for (int i = 0; i < CabinMap.Openings.Length; i++) if (!Intact(i) && Rng.Next(3) > 0) _at = i;
                _nudge = 0f; _tear = 1.6f; _go = 22f;
            }
            var o = CabinMap.Openings[_at];
            Vector3 to = o.Out - p; to.y = 0;
            if (to.magnitude > 1.9f)
            {
                if ((_nudge -= dt) <= 0f) { _nudge = 1.5f; _home.Investigate(o.Out); }
                if (_go < 0f) { _at = -1; _go = 1f; }
                return;
            }
            _tear -= dt;
            if (_tear > 0f) return;
            _tear = Mathf.Max(1.7f, 3.1f - 0.25f * _w.Night);
            var s = _knocks.All[_at];
            if (s.Done > 0)
            {
                s.Done--;
                G.Emit(new NetAct { Kind = ActKind.Sound, A = 17, P = Num.N(o.At) });
                G.Emit(new NetAct { Kind = ActKind.Fx, A = 6, P = Num.N(o.At), F = 0.6f });
                foreach (var a in People) if (a.Alive && Home(a) && (a.Body - o.At).sqrMagnitude < 40f) a.Push((a.Body - o.At).normalized * 1.5f);
                if (s.Done == 1 && Time.time > _warn) { _warn = Time.time + 6f; All(o.Door ? "THE DOOR!" : "THE WINDOW!", 1.4f); }
                if (_go < 4f) _go = 4f;
                Show();
                return;
            }
            _in = 0f; _nudge = 0f;
            _home.Rest(0.9f);
            _home.Place(o.In);
            All("IT'S INSIDE", 1.8f);
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 12, P = Num.N(o.At) });
        }

        void Leave() { _in = -1f; _at = -1; _home.Place(CabinMap.On(new Vector3(Rng.Next(2) == 0 ? -13f : 13f, 0, Rng.Next(2) == 0 ? -9f : 11f))); _home.Rest(1.5f); }
        static bool RunnerUnder(Actor a) => a.Body.y < a.Feet.y + 1.4f && MonsterBot.UnderSomething(a);

        // ---------------------------------------------------------------- the clock

        protected override void Tick(float dt)
        {
            if (!People.Any()) return;
            var news = _w.Tick(dt);
            if (_loads.Follow()) Dirty();
            if (news == WinterNews.Nightfall) Night();
            if (news == WinterNews.Dawn)
            {
                if (!People.Any(a => a.Alive)) { End(false); return; }
                if (_w.Won) { End(true); return; }
                Morning();
            }
            if (news == WinterNews.FireOut) All("The fire's out", 2f);
            if (_w.Freezes(dt)) foreach (var a in People.ToList()) if (a.Alive) { Hurt(null, a, 6); a.Hud("Freezing", 1f); }
            if (_w.Now == Hour.Night) Prowl(dt); else Graze(dt);
            if (!People.Any(a => a.Alive)) { End(false); return; }
            // The one in the town looks into every house.
            if (_town != null && _town.Prey == null && (_walk -= dt) <= 0f) { _walk = 6f; _town.Investigate(CabinMap.Tins[Rng.Next(CabinMap.Tins.Length)]); }
            foreach (var a in People) { var l = _loads.Of(a); if (l != null && a.Alive && Home(a)) { l.At = a.Feet; Stow(a, l); Show(); break; } }
            if (Now(dt, 0.25f)) Show();
        }

        void End(bool made)
        {
            int pay = _w.Pay(made);
            Finish(made ? $"SPRING\nFive nights. {pay} coins" : $"NOBODY LEFT\nNight {Mathf.Min(_w.Night, Winter.Nights)}   {pay} coins", a => made, Mathf.Max(pay, 10), Mathf.Max(pay, 10));
        }

        /// <summary>For the automatic playtest.</summary>
        public void DevCabin(string what)
        {
            var me = People.FirstOrDefault();
            if (what == "next") { _w.Left = 0.01f; return; }
            if (what == "board") foreach (var s in _knocks.All) s.Done = s.Need;
            if (what == "open") foreach (var s in _knocks.All) s.Done = 0;
            if (what == "come") { _go = 0f; _at = -1; if (_home != null) { var o = CabinMap.Openings[1]; _at = 1; _go = 30f; _tear = 1f; _home.Place(o.Out + new Vector3(0.4f, 0, 0.6f)); } }
            if (what == "pick" && me != null) _loads.Pick(me, _loads.Free(me.Feet));
            if (what == "load") _loads.Add("tin", Ground(new Vector3(0.4f, 0.2f, 6.6f)));
            Show();
        }
        public string State => $"{_w.Now} {_w.Night} {_w.Food} {_w.Water} {_w.Wood} {(_in >= 0f ? 1 : 0)} {_knocks.All.Sum(s => s.Done)} {_stags.Count(s => !s.Down)}";

        void Show()
        {
            var o = Info.Options;
            o.Clear();
            o.Add($"stat-winter {(int)_w.Now} {_w.Night} {Num.S(_w.Left)} {_w.Food} {_w.Water} {_w.Wood} {(_w.Burns ? 1 : 0)}");
            foreach (var s in _stags) if (!s.Down) o.Add($"stat-stag {s.Id} {Num.S(s.At.x)} {Num.S(s.At.y)} {Num.S(s.At.z)} {Num.S(s.Yaw)} {Num.S(s.Pace)}");
            _loads.Write(o);
            _knocks.Write(o);
            if (Playing) Info.Goal = (_w.Now == Hour.Night ? $"Night {_w.Night}" : _w.Now == Hour.Dusk ? "Board it up" : $"Day {_w.Night}") + $"   {Clock(_w.Left)}   Food {_w.Food}  Water {_w.Water}  Wood {_w.Wood}";
            Dirty();
        }
    }
}
