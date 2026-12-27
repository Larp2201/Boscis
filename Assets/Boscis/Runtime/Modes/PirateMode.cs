using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// Pirates: one ship, one crew. Every minute the sea has something else for you. Fill the hold, keep the ship afloat and the pantry full,
    /// and decide yourself when it's enough: in a harbour you can go home with everything, and the longer you were out, the more it's worth.
    /// </summary>
    public class PirateMode : PartyMode
    {
        public const int Fire = 50, Steer = 51, Home = 52, Buy = 53, Whack = 54;
        /// <summary>How long an island takes to get here and to go away, and how long you can shout for people.</summary>
        public const float Coming = 7f, Going = 6f, Shout = 15f, Reload = 4f;
        protected override int Fill => 4;
        protected override bool Combat => true;
        protected override float Length => 3600f;
        protected override bool AskEnd => false;

        sealed class Arm { public Vector3 At; public int Hp; public float Slam; }
        sealed class Drift { public int Id; public string Look; public float X, Z; }
        Voyage _v;
        readonly Loads _loads = new Loads();
        readonly Knocks _knocks = new Knocks();
        readonly List<Arm> _arms = new List<Arm>();
        readonly List<Drift> _drift = new List<Drift>();
        readonly Dictionary<Actor, Vector3> _posts = new Dictionary<Actor, Vector3>();
        readonly Dictionary<Actor, float> _wet = new Dictionary<Actor, float>();
        readonly HashSet<int> _home = new HashSet<int>();
        readonly float[] _loaded = new float[4];
        int _isle = -1, _foeHp, _nr, _threw, _step;
        float _t, _foeZ, _sink = -1f, _shot, _hungry = 5f, _next, _wave, _flood;
        bool _docked, _shouted;

        float At => _t;
        bool Ashore(Actor a) => a.Feet.x > 6f;
        IEnumerable<Actor> Crew => Actors.Where(a => a.Team == 0);

        protected override void Setup()
        {
            _v = new Voyage(Rng);
            Info.Goal = "Set sail";
            foreach (var a in Actors) Kit(a);
            foreach (var a in People) a.Hud("PIRATES\nFill the hold. Eat. Don't sink.\nThe longer you're out, the more it's worth", 6f);
            Show();
        }

        void Kit(Actor a)
        {
            a.Team = 0;
            Gun(a, a.IsBot ? Rng.Next(2) == 0 ? WeaponId.Pistol : WeaponId.DoubleBarrel : WeaponId.Sword);
            a.Also(WeaponId.DoubleBarrel);
        }
        Vector3 Deck() => Map.RunnerSpawns[Rng.Next(Map.RunnerSpawns.Count)];
        protected override bool CanHurt(Actor by, Actor target) => base.CanHurt(by, target) && by.Team != target.Team;
        protected override void OnJoin(Actor a) { Kit(a); Put(a, Deck()); }
        protected override void OnLeave(Actor a) { _loads.Put(a); _home.Remove(a.Id); }

        protected override void OnKill(Actor by, Actor target)
        {
            _loads.Put(target);
            if (target.Team == 1)
            {
                if (by != null && by.Team == 0) { by.Score++; by.Quest(QuestKind.KillInPvP); }
                var bot = target as BotActor;
                if (bot != null) Dismiss(bot.Bot, 9f);
                _posts.Remove(target);
                return;
            }
            Return(target, 7f, Deck, Kit);
        }

        // ---------------------------------------------------------------- what people do

        public override void Request(Actor who, NetAct a)
        {
            if (!Playing || a.Kind != ActKind.Perk || who.Team != 0) return;
            if (a.A <= Loads.Drop)
            {
                bool took;
                var l = _loads.Ask(who, a, out took);
                if (l != null) { if (!took) Stow(who, l); Show(); }
            }
            else if (a.A == Loads.Knock) { var s = _knocks.Ask(who, a); if (s != null) Banged(who, s); }
            else if (a.A == Fire && a.B >= 0 && a.B < 4 && (SeaMap.Cannons[a.B] - who.Feet).sqrMagnitude < 12f) Shoot(who, a.B);
            else if (a.A == Steer && (SeaMap.Wheel - who.Body).sqrMagnitude < 12f) { _v.Steer(a.B); Show(); }
            else if (a.A == Whack && a.B >= 0 && a.B < _arms.Count && (_arms[a.B].At - who.Body).sqrMagnitude < 40f) Chop(who, a.B, a.F > 0f ? 22 : 9);
            else if (_v.Now == Sea.Harbour && _docked && a.A == Home) Vote(who);
            else if (_v.Now == Sea.Harbour && _docked && a.A == Buy) Trade(who, a.B);
        }

        void Vote(Actor who)
        {
            if (!_home.Add(who.Id)) _home.Remove(who.Id);
            int need = People.Count(p => p.Alive) / 2 + 1;
            if (_home.Count >= need) { End(true); return; }
            All($"{who.Name} wants to go home  ({_home.Count}/{need})", 2.5f);
        }

        void Trade(Actor who, int what)
        {
            int costs = what == 0 ? 60 : 40;
            if (_v.Loot < costs) { who.Hud("Not enough in the hold", 1.6f); return; }
            _v.Loot -= costs;
            if (what == 0) { _v.Mend(35f); foreach (var s in _knocks.All.ToList()) _knocks.All.Remove(s); }
            else _v.Stow("food");
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 4, P = Num.N(who.Body) });
            Show();
        }

        void Banged(Actor who, Knocks.Spot s)
        {
            if (s.Done >= s.Need)
            {
                _v.Mend(4f);
                who.Hud("Fixed!", 1.2f);
                StartCoroutine(Later(6f, () => { _knocks.All.Remove(s); if (Playing) Show(); }));
            }
            Show();
        }

        void Shoot(Actor who, int gun)
        {
            if (Time.time < _loaded[gun]) return;
            _loaded[gun] = Time.time + Reload;
            Vector3 c = SeaMap.Cannons[gun];
            float side = Mathf.Sign(c.x);
            Vector3 from = c + new Vector3(side * 1.6f, 0.75f, 0), to = c + new Vector3(side * 45f, -3f, 0);
            bool hit = _v.Now == Sea.Raiders && _sink < 0f && side < 0f && Mathf.Abs(_foeZ - c.z) < 13f;
            if (hit) to = new Vector3(SeaMap.FoeX + 4.6f, 1.2f + Random.value * 3f, c.z + Random.Range(-1.5f, 1.5f));
            int arm = _arms.FindIndex(x => x.Hp > 0 && Mathf.Sign(x.At.x) == side && Mathf.Abs(x.At.z - c.z) < 4.5f);
            if (arm >= 0) to = _arms[arm].At + Vector3.up * 4f;
            float fly = Mathf.Max(0.12f, (to - from).magnitude / 40f);
            G.Emit(new NetAct { Kind = ActKind.Fx, A = 63, B = gun, P = Num.N(from), Q = Num.N(to), F = fly, S = hit || arm >= 0 ? "hit" : "sea" });
            if (arm >= 0) StartCoroutine(Later(fly, () => Chop(who, arm, 60)));
            if (!hit) return;
            StartCoroutine(Later(fly, () =>
            {
                if (!Playing || _sink >= 0f || _v.Now != Sea.Raiders) return;
                _foeHp--;
                if (_foeHp > 0) { Show(); return; }
                _sink = 0f;
                who.Score += 5;
                All("THEY'RE GOING DOWN!", 2.2f);
                foreach (var a in Actors.Where(x => x.Team == 1 && x.Alive).ToList()) Kill(who, a);
                for (int i = 0; i < 4; i++) _drift.Add(new Drift { Id = _nr++, Look = i == 0 ? "food" : "chest", X = -6.7f, Z = 16f + i * 6f });
                _v.Left = Mathf.Max(_v.Left, 20f);
                Show();
            }));
        }

        void Chop(Actor who, int arm, int damage)
        {
            if (!Playing || arm >= _arms.Count || _arms[arm].Hp <= 0) return;
            var a = _arms[arm];
            a.Hp -= damage;
            G.Emit(new NetAct { Kind = ActKind.Fx, A = 1, P = Num.N(a.At + new Vector3(-Mathf.Sign(a.At.x) * 0.9f, 4f, 0)) });
            if (a.Hp > 0) { Show(); return; }
            who.Score += 2;
            if (_arms.Any(x => x.Hp > 0)) { All($"{_arms.Count(x => x.Hp > 0)} arms left", 1.4f); Show(); return; }
            All("IT LETS GO!", 2.2f);
            _loads.Add("gold", new Vector3(0, 3.03f, 5f));
            _v.Left = Mathf.Min(_v.Left, 4f);
            Show();
        }

        /// <summary>Put down by the hatch: it's in the hold.</summary>
        void Stow(Actor who, Loads.Load l)
        {
            Vector3 d = l.At - SeaMap.Hold;
            if (d.y < -0.6f || d.y > 1.5f || d.x * d.x + d.z * d.z > 2.6f) return;
            _loads.Remove(l);
            _v.Stow(l.Look);
            who.Score += 2;
            who.Hud(l.Look == "food" ? "In the pantry" : $"+{(l.Look == "gold" ? Voyage.Chest * 3 : Voyage.Chest)}  x{_v.Multi:0.##}", 1.4f);
            G.Emit(new NetAct { Kind = ActKind.Sound, A = l.Look == "food" ? 5 : 4, P = Num.N(SeaMap.Hold) });
        }

        void Hole(Vector3 at)
        {
            if (_knocks.All.Count(s => s.Done < s.Need) >= 6 || _knocks.All.Any(s => (s.At - at).sqrMagnitude < 0.5f)) return;
            _knocks.Add("hole", at, Rng.Next(360));
        }

        void End(bool home)
        {
            int pay = _v.Pay(home);
            string how = home ? "HOME" : _v.Sunk ? "SHE'S GONE" : "NOBODY LEFT";
            Info.Extra = (int)_v.Time;
            Finish($"{how}\n{Clock(_v.Time)} at sea   {_v.Loot} x{_v.Multi:0.##} = {pay} coins", a => a.Team == 0, Mathf.Max(pay, 10), 10);
            Show();
        }

        // ---------------------------------------------------------------- the sea

        protected override void Tick(float dt)
        {
            _t += dt;
            if (_v.Tick(dt, Crew.Count(a => a.Alive))) Enter(_v.Now);
            if (_loads.Follow()) Dirty();
            foreach (var a in Crew.ToList())
            {
                if (!a.Alive) continue;
                var l = _loads.Of(a);
                if (l != null) { Vector3 d = a.Feet - SeaMap.Hold; if (Mathf.Abs(d.y) < 1.2f && d.x * d.x + d.z * d.z < 0.8f) { l.At = SeaMap.Hold; Stow(a, l); Show(); } }
                Swim(a, dt);
            }
            if (_v.Sunk) { End(false); return; }
            if (Crew.Any() && !Crew.Any(a => a.Alive)) { End(false); return; }
            if (_v.Starving && (_hungry -= dt) <= 0f)
            {
                _hungry = 6f;
                All("STARVING!  Find food", 1.5f);
                foreach (var a in Crew.ToList()) if (a.Alive) Hurt(null, a, 12);
            }
            switch (_v.Now)
            {
                case Sea.Island: case Sea.Harbour: Docking(); break;
                case Sea.Raiders: Raid(dt); break;
                case Sea.Storm: Storm(dt); break;
                case Sea.Kraken: Kraken(dt); break;
                case Sea.Whale: Breach(); break;
                case Sea.Flotsam: if (_threw < 8 && _t > _threw * 2.6f) { _drift.Add(new Drift { Id = _nr++, Look = _threw % 3 == 1 ? "chest" : "food", X = _threw % 2 == 0 ? -6.7f : 6.7f, Z = 34f }); _threw++; } break;
            }
            Haul(dt);
            if (!Now(dt, 0.3f)) return;
            Bots_();
            Show();
        }

        void Enter(Sea s)
        {
            _t = 0f;
            _step = _threw = 0;
            _next = 6f;
            _wave = 7f;
            _shouted = _docked = false;
            _home.Clear();
            // Whatever belonged to the last thing goes with it.
            foreach (var m in Monsters.ToList()) Remove(m);
            foreach (var a in Actors.Where(x => x.Team == 1).ToList()) { _posts.Remove(a); var b = a as BotActor; if (b != null) Dismiss(b.Bot, 0f); }
            _arms.Clear();
            _isle = -1;
            _sink = -1f;
            switch (s)
            {
                case Sea.Island: _isle = Rng.Next(SeaMap.Isles - 1); All("LAND!\n" + SeaMap.Names[_isle], 2.6f); break;
                case Sea.Harbour: _isle = SeaMap.Harbour; All("LAND!\n" + SeaMap.Names[_isle] + "\nTrade, or go home with it all", 3f); break;
                case Sea.Raiders: _foeHp = 5 + _v.Met / 3; _shot = 9f; All("BLACK SAILS!\nTo the cannons on the left", 2.6f); break;
                case Sea.Storm: All("STORM!\nSomebody hold the wheel", 2.6f); break;
                case Sea.Kraken:
                    foreach (var p in new[] { new Vector3(-6.4f, 0, 8.6f), new Vector3(6.4f, 0, 3.6f), new Vector3(-6.4f, 0, -2.5f), new Vector3(6.4f, 0, 10.5f) }) _arms.Add(new Arm { At = p, Hp = 110 + 12 * _v.Met, Slam = 5f + _arms.Count * 1.6f });
                    All("SOMETHING'S UNDER US", 2.4f);
                    break;
                case Sea.Ghost: All("...", 1.4f); break;
                case Sea.Flotsam: All("WRECKAGE\nStand at the rail and haul it in", 2.6f); break;
                case Sea.Sailing: foreach (var l in _loads.All.Where(l => l.By == null && l.At.x > 6f).ToList()) _loads.Remove(l); break;
            }
            Show();
        }

        void Docking()
        {
            if (!_docked && _t > Coming && _v.Left > Going) { _docked = true; Ashore(); Show(); }
            if (_docked && !_shouted && _v.Left < Shout) { _shouted = true; All("ALL ABOARD!", 2.5f); G.Emit(new NetAct { Kind = ActKind.Sound, A = 9, P = Num.N(SeaMap.Hold + Vector3.up * 3f) }); }
            if (_docked && _v.Left < Going)
            {
                _docked = false;
                foreach (var a in Crew.ToList()) if (a.Alive && Ashore(a)) { Put(a, Deck()); a.Hud("They pulled you aboard", 1.6f); }
                foreach (var a in Actors.Where(x => x.Team == 1).ToList()) { _posts.Remove(a); var b = a as BotActor; if (b != null) Dismiss(b.Bot, 0f); }
                foreach (var m in Monsters.ToList()) Remove(m);
                foreach (var l in _loads.All.Where(l => l.By == null && l.At.x > 6f).ToList()) _loads.Remove(l);
                Show();
            }
        }

        /// <summary>We're there. What's on the island, and who doesn't want you to have it?</summary>
        void Ashore()
        {
            var spots = Shuffled(SeaMap.Spots);
            int[] chests = { 3, 5, 4, 2, 0 }, food = { 3, 1, 2, 2, 2 };
            int n = 0;
            for (int i = 0; i < chests[_isle]; i++) _loads.Add("chest", SeaMap.On(spots[n++]));
            for (int i = 0; i < food[_isle]; i++) _loads.Add("food", SeaMap.On(spots[n++]));
            if (_isle == 3) _loads.Add("gold", SeaMap.On(SeaMap.Spots[8]));
            int guards = _isle == 0 ? 2 : _isle == 2 ? 3 + Mathf.Min(3, _v.Met / 4) : 0;
            for (int i = 0; i < guards; i++) Foe(SeaMap.On(SeaMap.Guards[i % SeaMap.Guards.Length] + new Vector3(i / 4 * 1.5f, 0, 0)), true);
            if (_isle == 1) SpawnMonster(Rng.Next(2) == 0 ? MonsterKind.Crawler : MonsterKind.Wilt, SeaMap.On(SeaMap.Guards[2]), Caught, false);
            if (_isle == 3) foreach (int i in new[] { 1, 2 }) SpawnMonster(MonsterKind.Statue, SeaMap.On(SeaMap.Guards[i]), Caught, false);
        }

        void Foe(Vector3 at, bool stays)
        {
            WeaponId[] arms = { WeaponId.Sword, WeaponId.Pistol, WeaponId.Sword, WeaponId.DoubleBarrel };
            var b = SpawnAs(at, BotLook.Police + 80 + Rng.Next(20), arms[Rng.Next(arms.Length)]);
            b.Actor.Team = 1;
            b.Actor.Hp = b.Actor.MaxHp = 60 + 6 * Mathf.Min(10, _v.Met);
            if (stays) _posts[b.Actor] = at;
        }

        void Caught(MonsterBot m, Actor a)
        {
            if (!a.Alive || Mods.Invincible && a is LocalActor) return;
            Hurt(null, a, 40);
            a.Push((a.Body - m.transform.position).normalized * 7f + Vector3.up * 4f);
            m.Rest(1.4f);
        }

        void Raid(float dt)
        {
            if (_sink >= 0f) { _sink += dt; return; }
            float k = Mathf.Clamp01(_t / 8f);
            _foeZ = Mathf.Lerp(-150f, 0f, 1f - (1f - k) * (1f - k)) + Mathf.Sin(_t * 0.31f) * 8f * k;
            if (_v.Left < 6f) { _foeZ += (6f - _v.Left) * (6f - _v.Left) * 4.5f; return; }
            _shot -= dt;
            if (_shot <= 0f)
            {
                _shot = Mathf.Max(3f, 5.5f - _v.Met * 0.15f);
                Vector3 to = SeaMap.Weak[Rng.Next(SeaMap.Weak.Length)], from = new Vector3(SeaMap.FoeX + 5.8f, 3.8f, _foeZ + new[] { -4.6f, 3.4f, 9f }[Rng.Next(3)]);
                const float fly = 1.25f;
                G.Emit(new NetAct { Kind = ActKind.Fx, A = 51, P = Num.N(to), F = fly });
                G.Emit(new NetAct { Kind = ActKind.Fx, A = 63, B = -1, P = Num.N(from), Q = Num.N(to), F = fly, S = "foe" });
                StartCoroutine(Later(fly, () => { if (!Playing) return; Boom(null, to + Vector3.up * 0.3f, 45, 2.1f); Hole(to); _v.Damage(5f); Show(); }));
            }
            if (_step == 0 && _t > 15f || _step == 1 && _t > 34f)
            {
                _step++;
                All("BOARDERS!", 1.8f);
                int n = 2 + Mathf.Min(3, _v.Met / 4);
                for (int i = 0; i < n; i++) Foe(new Vector3(-3.7f, 3.05f, 2.4f + i * 1.7f), false);
                G.Emit(new NetAct { Kind = ActKind.Sound, A = 17, P = Num.N(new Vector3(-4f, 3f, 4f)) });
            }
        }

        bool Steered => Crew.Any(a => a.Alive && (a.Body - SeaMap.Wheel).sqrMagnitude < 3.4f);
        static bool Below(Vector3 p) => p.z < -7f && p.y < 6f && Mathf.Abs(p.x) < 5f;

        void Storm(float dt)
        {
            _wave -= dt;
            if (_wave < 0f)
            {
                _wave = 7.5f;
                float side = Rng.Next(2) == 0 ? -1f : 1f;
                All(side < 0f ? "WAVE FROM THE LEFT!" : "WAVE FROM THE RIGHT!", 1.4f);
                G.Emit(new NetAct { Kind = ActKind.Fx, A = 63, B = -2, P = Num.N(new Vector3(side * 14f, 0, 2f)), F = 1.8f, S = "wave" });
                StartCoroutine(Later(1.8f, () =>
                {
                    if (!Playing || _v.Now != Sea.Storm) return;
                    bool held = Steered;
                    if (!held) { _v.Damage(7f); All("NOBODY AT THE WHEEL!", 1.3f); if (Rng.Next(2) == 0) Hole(SeaMap.Weak[Rng.Next(SeaMap.Weak.Length)]); }
                    foreach (var a in Crew.ToList())
                        if (a.Alive && !Below(a.Body) && !Ashore(a) && (a.Body - SeaMap.Wheel).sqrMagnitude > 3.4f) a.Push(new Vector3(-side * (held ? 4.5f : 7.5f), 2.6f, 0));
                    Show();
                }));
            }
            _next -= dt;
            if (_next > 0f) return;
            _next = Random.Range(3.2f, 6.5f);
            Vector3 at = SeaMap.Weak[Rng.Next(SeaMap.Weak.Length)] + new Vector3(Random.Range(-0.8f, 0.8f), 0, Random.Range(-0.8f, 0.8f));
            G.Emit(new NetAct { Kind = ActKind.Fx, A = 51, P = Num.N(at), F = 1.5f });
            StartCoroutine(Later(1.5f, () =>
            {
                if (!Playing) return;
                G.Emit(new NetAct { Kind = ActKind.Fx, A = 38, B = 0, P = Num.N(at + new Vector3(3f, 40f, 4f)), Q = Num.N(at) });
                Boom(null, at + Vector3.up * 0.3f, 40, 1.9f);
                if (Rng.Next(3) == 0) Hole(at);
            }));
        }

        void Kraken(float dt)
        {
            if (_t < 4f) return;
            foreach (var arm in _arms)
            {
                if (arm.Hp <= 0) continue;
                arm.Slam -= dt;
                if (arm.Slam > 0f) continue;
                arm.Slam = 6.5f + Random.value * 2f;
                var me = arm;
                int nr = _arms.IndexOf(arm);
                Vector3 to = new Vector3(Mathf.Sign(arm.At.x) * 2.4f, 3.03f, arm.At.z);
                var prey = Nearest(to, a => a.Team == 0 && Mathf.Abs(a.Body.z - me.At.z) < 4f && a.Body.x * me.At.x > -4f && a.Body.y < 6f);
                if (prey != null) to = new Vector3(Mathf.Clamp(prey.Body.x, -4f, 4f), 3.03f, prey.Body.z);
                G.Emit(new NetAct { Kind = ActKind.Fx, A = 51, P = Num.N(to), F = 1.3f });
                G.Emit(new NetAct { Kind = ActKind.Fx, A = 63, B = nr, P = Num.N(to), F = 1.3f, S = "slam" });
                StartCoroutine(Later(1.3f, () =>
                {
                    if (!Playing || me.Hp <= 0) return;
                    G.Emit(new NetAct { Kind = ActKind.Fx, A = 6, P = Num.N(to), F = 2.4f });
                    foreach (var a in Crew.ToList()) if (a.Alive && (a.Body - to).sqrMagnitude < 4.6f) { Hurt(null, a, 35); a.Push((a.Body - to).normalized * 5f + Vector3.up * 5f); }
                    _v.Damage(3f);
                    if (Rng.Next(3) == 0) Hole(to);
                    Show();
                }));
            }
        }

        void Breach()
        {
            if (_step == 0 && _t > 11.2f)
            {
                _step = 1;
                foreach (var a in Crew.ToList()) if (a.Alive) a.Push(Vector3.up * 7f);
                G.Emit(new NetAct { Kind = ActKind.Fx, A = 6, P = Num.N(new Vector3(0, 3.05f, 3f)), F = 5f });
                string[] fish = { "food", "chest", "food", "chest", "gold" };
                for (int i = 0; i < fish.Length; i++) _loads.Add(fish[i], SeaMap.Weak[i]);
                All("IT SPAT ALL THAT OUT?!", 2.4f);
                Show();
            }
        }

        /// <summary>What floats by gets pulled in by whoever stands at the rail there.</summary>
        void Haul(float dt)
        {
            for (int i = _drift.Count - 1; i >= 0; i--)
            {
                var d = _drift[i];
                d.Z -= 2.6f * dt;
                if (d.Z < -26f) { _drift.RemoveAt(i); continue; }
                foreach (var a in Crew)
                {
                    if (!a.Alive || _loads.Of(a) != null) continue;
                    Vector3 f = a.Feet;
                    if (Mathf.Abs(f.z - d.Z) > 1.3f || f.x * d.X < 0f || Mathf.Abs(f.x) < 3.2f || f.y < 2.5f || f.x > 6f) continue;
                    _drift.RemoveAt(i);
                    _loads.Pick(a, _loads.Add(d.Look, f));
                    a.Hud("Got it! Into the hold", 1.4f);
                    G.Emit(new NetAct { Kind = ActKind.Fx, A = 4, P = Num.N(new Vector3(d.X, 0.2f, d.Z)) });
                    break;
                }
            }
            if (_v.Now == Sea.Ghost && _step == 0 && _t > 6f)
            {
                _step = 1;
                SpawnMonster(Rng.Next(2) == 0 ? MonsterKind.Hollow : MonsterKind.Umbra, new Vector3(0, 3.05f, 14f), Caught, true);
            }
            if (_v.Now == Sea.Ghost && _step == 1 && _v.Left < 1.5f) { _step = 2; _loads.Add("gold", new Vector3(0, 3.03f, 12f)); }
        }

        void Swim(Actor a, float dt)
        {
            float t;
            _wet.TryGetValue(a, out t);
            if (a.Feet.y > (_docked ? 0.2f : 0.9f)) { if (t > 0f) _wet[a] = 0f; return; }
            if (t <= 0f) G.Emit(new NetAct { Kind = ActKind.Fx, A = 4, P = Num.N(a.Feet) });
            _wet[a] = t + dt;
            if (t < 1.6f) return;
            _wet[a] = 0f;
            Put(a, Deck());
            a.Hud("Man overboard!", 1.5f);
            Hurt(null, a, 15);
        }

        // ---------------------------------------------------------------- the ones that aren't really here

        void Bots_()
        {
            int nr = 0;
            foreach (var b in Bots.ToList())
            {
                var me = b.Actor;
                if (!me.Alive) continue;
                Vector3 p = me.Feet;
                if (me.Team == 1)
                {
                    Vector3 post;
                    bool stays = _posts.TryGetValue(me, out post);
                    var prey = Nearest(p, a => a.Team == 0);
                    b.Foe = prey != null && (!stays || (prey.Feet - p).sqrMagnitude < 150f) ? prey : null;
                    if (b.Foe == null && stays) b.Goal = post;
                    continue;
                }
                nr++;
                var foe = Nearest(p, a => a.Team == 1);
                b.Foe = foe != null && (foe.Feet - p).sqrMagnitude < 190f && _loads.Of(me) == null ? foe : null;
                bool away = Ashore(me);
                var has = _loads.Of(me);
                if (has != null) { b.Goal = SeaMap.Hold; continue; }
                if (away && _v.Left < Shout + 5f) { b.Goal = SeaMap.Hold; continue; }
                var hole = _knocks.All.Where(s => s.Done < s.Need).OrderBy(s => (s.At - p).sqrMagnitude).FirstOrDefault();
                if (hole != null && !away && (nr % 2 == 1 || _v.Now != Sea.Raiders))
                {
                    b.Goal = hole.At + new Vector3(0.6f, 0, 0);
                    if ((hole.At - p).sqrMagnitude < 3.2f && Rng.Next(3) == 0 && _knocks.Bang(me, hole)) Banged(me, hole);
                    continue;
                }
                var l = _loads.Free(p, x => x.At.x < 6f || _docked && _v.Left > 24f);
                if (l != null)
                {
                    b.Goal = l.At;
                    if ((l.At - p).sqrMagnitude < 3.2f) _loads.Pick(me, l);
                    continue;
                }
                if (_v.Now == Sea.Raiders)
                {
                    int gun = nr % 2 == 0 ? 0 : 2;
                    b.Goal = SeaMap.Cannons[gun] + new Vector3(1.5f, 0, 0.6f);
                    if ((SeaMap.Cannons[gun] - p).sqrMagnitude < 6f && _sink < 0f && Mathf.Abs(_foeZ - SeaMap.Cannons[gun].z) < 11f && Rng.Next(9) == 0) Shoot(me, gun);
                    continue;
                }
                if (_v.Now == Sea.Kraken)
                {
                    int arm = _arms.FindIndex(a => a.Hp > 0);
                    if (arm >= 0) { b.Goal = new Vector3(Mathf.Sign(_arms[arm].At.x) * -1.5f, 3.03f, _arms[arm].At.z - 3f); if (Rng.Next(5) == 0) { G.Emit(new NetAct { Kind = ActKind.Shot, A = (int)b.Weapon, B = me.Id, P = Num.N(me.RightHand), Q = Num.N(_arms[arm].At + Vector3.up * 4f) }); Chop(me, arm, 7); } }
                    continue;
                }
                if (_v.Now == Sea.Flotsam || _drift.Count > 0)
                {
                    var d = _drift.Where(x => x.Z > p.z - 3f && x.Z < 24f && (nr % 2 == 0) == x.X < 0f).OrderBy(x => x.Z).FirstOrDefault();
                    if (d != null) { b.Goal = new Vector3(Mathf.Sign(d.X) * 3.9f, 3.03f, Mathf.Clamp(d.Z - 4f, 3f, 11f)); continue; }
                }
                b.Goal = _v.Now == Sea.Storm && nr == 1 && !People.Any(x => x.Alive && (x.Body - SeaMap.Wheel).sqrMagnitude < 9f) ? new Vector3(0, 6.27f, -9f) : (Vector3?)null;
            }
        }

        /// <summary>For the automatic playtest: go straight to something.</summary>
        public void DevSea(string what)
        {
            Sea s;
            if (what == "sink") { _v.Hull = 0.01f; _v.Damage(1f); return; }
            if (what == "hungry") { _v.Food = 0f; return; }
            if (what == "over") { _v.Left = 0.01f; return; }
            if (what == "hole") { Hole(SeaMap.Weak[3]); Show(); return; }
            if (what == "load") { _loads.Add("chest", new Vector3(1.2f, 3.03f, 4.2f)); Show(); return; }
            var me = People.FirstOrDefault();
            if (what == "pick" && me != null) { var l = _loads.Free(me.Feet, x => (x.At - me.Feet).sqrMagnitude < 9f); if (l != null) _loads.Pick(me, l); Show(); return; }
            if (what == "fire" && me != null) { Shoot(me, 0); return; }
            if (what == "sinkfoe") { _foeHp = 1; _loaded[0] = 0f; _foeZ = SeaMap.Cannons[0].z; if (me != null) Shoot(me, 0); return; }
            int isle = -1;
            if (what.StartsWith("Island") && what.Length > 6) { isle = what[6] - '0'; what = "Island"; }
            if (!System.Enum.TryParse(what, true, out s)) return;
            _v.Meet(s);
            Enter(s);
            if (isle >= 0) _isle = isle;
            Show();
        }

        void Show()
        {
            _v.Holes = _knocks.All.Count(s => s.Done < s.Need);
            var o = Info.Options;
            o.Clear();
            o.Add($"stat-sea {(int)_v.Now} {Num.S(_v.Left)} {(int)_v.Port} {(int)_v.Starboard} {_v.Helm} {Num.S(_t)}");
            o.Add($"stat-ship {Num.S(_v.Hull)} {Num.S(_v.Food)} {_v.Loot} {Num.S(_v.Multi)} {_isle} {Num.S(_v.Time)}");
            o.Add($"stat-foe {Num.S(_foeZ)} {_foeHp} {Num.S(_sink)}");
            for (int i = 0; i < _arms.Count; i++) o.Add($"stat-arm {i} {_arms[i].Hp} {Num.S(_arms[i].At.x)} {Num.S(_arms[i].At.z)}");
            foreach (var d in _drift) o.Add($"stat-drift {d.Id} {d.Look} {Num.S(d.X)} {Num.S(d.Z)}");
            _loads.Write(o);
            _knocks.Write(o);
            if (Playing) Info.Goal = $"x{_v.Multi:0.##}   Hull {Mathf.CeilToInt(_v.Hull)}   Food {Mathf.CeilToInt(_v.Food)}   {_v.Loot} coins";
            Dirty();
        }
    }
}
