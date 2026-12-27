using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>The Wilds: punch a tree, make a pickaxe, build a roof before it gets dark, light the gate, and wake what sleeps behind it.</summary>
    public class WildsMode : PartyMode
    {
        public const int Hit = 80, Craft = 81, Build = 82, Smash = 83;
        protected override int Fill => 0;
        protected override float Length => 7200f;
        protected override bool AskEnd => false;
        readonly Wilds _w = new Wilds();
        sealed class Piece { public int Id, What, Yaw, Hp = 8; public Vector3 At; }
        readonly List<Piece> _built = new List<Piece>();
        readonly Dictionary<int, int> _dents = new Dictionary<int, int>();
        readonly Dictionary<int, float> _gone = new Dictionary<int, float>();
        readonly Dictionary<Actor, float> _last = new Dictionary<Actor, float>(), _through = new Dictionary<Actor, float>(), _bitten = new Dictionary<Actor, float>();
        MonsterBot _boss;
        int _lives, _next = 1;
        float _tear, _wave, _look;
        bool _won;
        WildsMap Land => (WildsMap)Map;

        protected override void Setup()
        {
            foreach (var a in Actors) Kit(a);
            foreach (var a in People) a.Hud("THE WILDS\nYou've got nothing but your fists.\nPunch a tree!", 6f);
            Show();
        }

        void Kit(Actor a)
        {
            a.Team = 0;
            var gun = _w.Made.Contains("star") ? WeaponId.GoldCannon : _w.Made.Contains("sword") ? WeaponId.Sword : _w.Made.Contains("spear") ? WeaponId.Spear : WeaponId.None;
            a.Give(gun, true);
            if (_w.Made.Contains("bow")) a.Also(WeaponId.Bow);
            if (_w.Made.Contains("star") && _w.Made.Contains("sword")) a.Also(WeaponId.Sword);
            a.MaxHp = _w.Made.Contains("vest") ? 180 : 100;
            a.Hp = a.MaxHp;
        }
        protected override bool CanHurt(Actor by, Actor target) => false;
        protected override void OnJoin(Actor a) { Kit(a); Put(a, Map.RunnerSpawns[0]); }
        protected override void OnKill(Actor by, Actor target) { target.Hud("You wake up at the fire", 4f); Return(target, 5f, () => Map.RunnerSpawns[Rng.Next(Map.RunnerSpawns.Count)], Kit); }

        public override void Request(Actor who, NetAct a)
        {
            if (!Playing || a.Kind != ActKind.Perk || !who.Alive) return;
            if (a.A == Hit) Chop(who, a.B);
            else if (a.A == Craft && a.B >= 0 && a.B < Wilds.All.Length && (who.Body - Land.Bench).sqrMagnitude < 60f) Make(who, Wilds.All[a.B]);
            else if (a.A == Build) Raise(who, a.B, Num.U(a.P), a.F);
            else if (a.A == Smash) { var p = _built.Find(x => x.Id == a.B); if (p != null && (p.At - who.Body).sqrMagnitude < 25f) { _w.Have[0]++; _built.Remove(p); Sound(17, p.At); Show(); } }
        }

        void Sound(int what, Vector3 at) => G.Emit(new NetAct { Kind = ActKind.Sound, A = what, P = Num.N(at) });

        void Chop(Actor who, int id)
        {
            float t;
            if (id < 0 || id >= Land.Nodes.Count || _gone.ContainsKey(id) || _last.TryGetValue(who, out t) && Time.time - t < 0.2f) return;
            var n = Land.Nodes[id];
            if ((n.At - who.Body).sqrMagnitude > 20f + n.Size * n.Size * 4f) return;
            _last[who] = Time.time;
            int bite = _w.Bite(n.What);
            if (bite == 0) { who.Hud("Too hard. You need " + (Wilds.Needs(n.What) == Pick.Aether || Wilds.Needs(n.What) == Pick.Iron ? "an " : "a ") + Wilds.Needs(n.What).ToString().ToLowerInvariant() + " pickaxe", 1.6f); Sound(28, n.At + Vector3.up); return; }
            int had;
            _dents.TryGetValue(id, out had);
            _dents[id] = had + bite;
            G.Emit(new NetAct { Kind = ActKind.Fx, A = 65, B = id, P = Num.N(who.Body) });
            if (had + bite < Wilds.Tough(n.What)) return;
            _dents.Remove(id);
            _gone[id] = Time.time + (n.What == Growth.Heart ? 99999f : 150f);
            _w.Take(n.What);
            who.Score++;
            if (n.What == Growth.Heart) Wake();
            else { var s = Wilds.Gives(n.What); who.Hud($"+{Wilds.Much(n.What)} {s.ToString().ToLowerInvariant()} ({_w.Have[(int)s]})", 1.2f); who.Reward(1, ""); }
            Show();
        }

        void Make(Actor who, Recipe r)
        {
            if (!_w.Make(r)) { who.Hud(_w.Made.Contains(r.Id) && r.Once ? "You've got that" : "You need " + r.Price, 2f); return; }
            Sound(28, Land.Bench + Vector3.up);
            if (r.Id == "gate") { All("THE GATE IS OPEN", 3f); Sound(8, Land.Gate); }
            else if (r.Id == "stew") foreach (var a in People) { if (a.Alive) a.Hp = a.MaxHp; a.Hud("Good stew", 1.5f); }
            else
            {
                foreach (var a in People) { a.Hud($"{r.Name}\n{_w.Next}", 2.5f); a.Reward(4, ""); }
                if (r.Pick == Pick.Fists) foreach (var a in Actors) if (a.Alive) Kit(a);
            }
            Show();
        }

        void Raise(Actor who, int what, Vector3 at, float yaw)
        {
            if (what < 0 || what >= Wilds.Pieces.Length || (at - who.Body).sqrMagnitude > 49f || _built.Count >= 160) return;
            foreach (var p in _built) if (p.What == what && (p.At - at).sqrMagnitude < 0.09f && Mathf.Abs(Mathf.DeltaAngle(p.Yaw, yaw)) < 5f) return;
            if (!_w.Build(what)) { who.Hud($"You need {Wilds.Costs(what)} wood", 1.5f); return; }
            _built.Add(new Piece { Id = _next++, What = what, At = at, Yaw = Mathf.RoundToInt(yaw) });
            Sound(17, at);
            Show();
        }

        void Wake()
        {
            All("YOU WOKE THE WARDEN", 3.5f);
            Sound(12, Land.Heart);
            _lives = 3;
            StartCoroutine(Later(2.2f, () => Rise(Land.Heart + new Vector3(0, 0.1f, 0))));
        }
        void Rise(Vector3 at)
        {
            if (!Playing) return;
            _boss = SpawnMonster(MonsterKind.Warden, at, Bitten);
            _boss.Pace = 0.8f + 0.14f * (3 - _lives);
            _boss.gameObject.AddComponent<Giant>();
            _boss.OnDeath = (m, by) =>
            {
                Vector3 there = m.transform.position;
                Monsters.Remove(m);
                _boss = null;
                if (--_lives > 0) { All(_lives == 1 ? "IT GETS UP AGAIN. ANGRY" : "IT GETS UP AGAIN", 2.5f); StartCoroutine(Later(2.5f, () => Rise(there))); }
                else { _won = true; Finish("THE WARDEN FALLS. THE WILDS ARE YOURS!", a => !a.IsBot, 300, 50); }
                Show();
            };
        }

        void Bitten(MonsterBot m, Actor a)
        {
            float t;
            if (!a.Alive || Mods.Invincible && a is LocalActor || _bitten.TryGetValue(a, out t) && Time.time - t < 1.1f) return;
            _bitten[a] = Time.time;
            Hurt(null, a, m == _boss ? 40 : 30);
            a.Push((a.Body - m.transform.position).normalized * 6f + Vector3.up * 4f);
            m.Rest(m == _boss ? 1f : 1.7f);
        }

        protected override void Tick(float dt)
        {
            // Off the edge of the Aether you fall out of the sky over the camp, with a parachute.
            foreach (var a in People)
                if (a.Alive && WildsMap.InAether(a.Body) && a.Body.y < WildsMap.Up.y - 22f) a.Drop(Map.RunnerSpawns[0] + new Vector3(6f, 55f, 4f), Vector3.forward);
            Falling();
            if (_w.Tick(dt))
            {
                if (_w.Night) { All("IT'S GETTING DARK", 2.5f); _wave = 6f; Sound(12, Map.RunnerSpawns[0] + Vector3.right * 40f); }
                else
                {
                    All($"DAY {_w.Day}", 2.5f);
                    foreach (var m in Monsters.ToList()) if (m != _boss) Remove(m);
                    foreach (var a in People) { a.Reward(10, ""); }
                }
                Show();
            }
            if (_w.Night && (_wave -= dt) <= 0f)
            {
                _wave = 9f;
                var who = Shuffled(People.Where(a => a.Alive && !WildsMap.InAether(a.Body))).FirstOrDefault();
                if (who != null && Monsters.Count(m => m != _boss) < _w.Beasts(People.Count()))
                {
                    Vector3 p;
                    float w = (float)Rng.NextDouble() * 6.283f;
                    if (GameMap.NavPoint(Land.On(who.Feet + new Vector3(Mathf.Cos(w) * 26f, 0, Mathf.Sin(w) * 26f)), 6f, out p))
                        SpawnMonster(_w.Day > 2 && Rng.Next(3) == 0 ? MonsterKind.Hollow : Rng.Next(2) == 0 ? MonsterKind.Crawler : MonsterKind.Gnash, p, Bitten);
                }
            }
            // They tear down what's in their way.
            if ((_tear -= dt) <= 0f)
            {
                _tear = 0.7f;
                foreach (var m in Monsters)
                {
                    Vector3 at = m.transform.position;
                    var p = _built.Where(x => x.What < 2 && (x.At - at).sqrMagnitude < 4.4f).OrderBy(x => (x.At - at).sqrMagnitude).FirstOrDefault();
                    if (p == null) continue;
                    Sound(1, p.At + Vector3.up);
                    if (--p.Hp <= 0) { _built.Remove(p); Sound(17, p.At); }
                    Show();
                }
            }
            foreach (var id in _gone.Where(g => g.Value < Time.time).Select(g => g.Key).ToList()) if (!Actors.Any(a => (a.Body - Land.Nodes[id].At).sqrMagnitude < 36f)) { _gone.Remove(id); Show(); }
            if (_w.Made.Contains("gate")) foreach (var a in People) Walk(a);
            if ((_look -= dt) <= 0f) { _look = 1f; Show(); }
        }

        void Walk(Actor a)
        {
            float t;
            if (!a.Alive || _through.TryGetValue(a, out t) && Time.time - t < 2.5f) return;
            bool up = WildsMap.InAether(a.Body);
            Vector3 gate = up ? Land.FarGate : Land.Gate;
            Vector3 p = Quaternion.Inverse(Quaternion.Euler(0, up ? Land.FarYaw : Land.GateYaw, 0)) * (a.Body - gate);
            if (Mathf.Abs(p.z) > 0.6f || Mathf.Abs(p.x) > 1.25f || p.y < -0.5f || p.y > 3.2f) return;
            _through[a] = Time.time;
            Vector3 to = up ? Land.Gate : Land.FarGate;
            Quaternion q = Quaternion.Euler(0, up ? Land.GateYaw : Land.FarYaw, 0);
            Sound(8, a.Body);
            Put(a, to + q * new Vector3(0, 0.15f, 2.2f), to + q * new Vector3(0, 0, 10f));
        }

        void Show()
        {
            var o = Info.Options;
            o.Clear();
            o.Add($"stat-wild {(_w.Night ? 1 : 0)} {_w.Day} {(int)_w.Best} {(_w.Made.Contains("gate") ? 1 : 0)} " + string.Join(" ", _w.Have.Select(n => n.ToString()).ToArray()));
            o.Add("stat-made " + string.Join(" ", _w.Made.ToArray()));
            o.Add("stat-gone " + string.Join(" ", _gone.Keys.Select(k => k.ToString()).ToArray()));
            foreach (var p in _built) o.Add($"stat-piece {p.Id} {p.What} {Num.S(p.At.x)} {Num.S(p.At.y)} {Num.S(p.At.z)} {p.Yaw}");
            if (Playing) Info.Goal = _boss != null || _lives > 0 ? "Bring it down" : $"Day {_w.Day}{(_w.Night ? ", night" : "")}   {_w.Next}";
            Dirty();
        }

        public string State => $"{(_w.Night ? 1 : 0)} {_w.Day} {(int)_w.Best} {_built.Count} {_gone.Count} {(_w.Made.Contains("gate") ? 1 : 0)} {(_boss != null ? 1 : 0)} {_lives} {(_won ? 1 : 0)} " + string.Join(",", _w.Have.Select(n => n.ToString()).ToArray()) + $" {Num.S(Land.Gate.x)},{Num.S(Land.Gate.y)},{Num.S(Land.Gate.z)},{Num.S(Land.GateYaw)} {Num.S(Land.Heart.x)},{Num.S(Land.Heart.y)},{Num.S(Land.Heart.z)} {WildsView.Report}";

        /// <summary>For the automatic playtest.</summary>
        public void DevWilds(string what)
        {
            var me = People.FirstOrDefault();
            if (me == null) return;
            if (what == "rich") for (int i = 0; i < 8; i++) _w.Have[i] = 60;
            else if (what == "tree")
            {
                var n = Land.Nodes.Where(x => x.What == Growth.Tree && x.Model == "Tree").OrderBy(x => (x.At - me.Body).sqrMagnitude).First();
                Put(me, n.At + new Vector3(0, 0.1f, -0.75f - 0.24f * n.Size), n.At + new Vector3(0, 0.1f, 4f));
            }
            else if (what == "night") { _w.Left = 0.05f; }
            else if (what == "wake") { var h = Land.Nodes.Find(n => n.What == Growth.Heart); _gone[h.Id] = Time.time + 9999f; Wake(); }
            else if (what == "beat" && _boss != null) { _lives = 1; _boss.Hurt(99999, me); }
            else if (what.StartsWith("make-")) Make(me, Wilds.Get(what.Substring(5)));
            else if (what == "hut")
            {
                Vector3 c = Land.On(me.Feet + new Vector3(0, 0, 4f));
                for (int i = 0; i < 4; i++) { var q = Quaternion.Euler(0, i * 90f, 0); Raise(me, i == 2 ? 1 : 0, c + q * new Vector3(0, 0.1f, 1f), i * 90f); }
                Raise(me, 2, c, 0); Raise(me, 3, c + Vector3.up * 2.25f, 180f); Raise(me, 5, c + new Vector3(1.7f, 0, -1.7f), 0);
            }
            Show();
        }
    }
}
