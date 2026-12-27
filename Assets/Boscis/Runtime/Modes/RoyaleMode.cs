using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>Banana Royale: out of the plane with nothing, find a chest, stay in the circle, be the last one.</summary>
    public class RoyaleMode : PartyMode
    {
        protected override int Needs => 4;
        protected override int Fill => 24;
        protected override bool Combat => true;
        protected override bool Finishes => true;
        protected override bool JoinMidRound => false;
        protected override float Length => Ring.Long + 60f;
        public const float Up = 74f;

        sealed class Lying { public string What; public Vector3 At; public float Until; }
        sealed class Drop { public int Id; public Vector3 At; public float Y; }
        readonly List<Lying> _loot = new List<Lying>();
        readonly List<Drop> _drops = new List<Drop>();
        readonly Dictionary<Actor, float> _heal = new Dictionary<Actor, float>();
        Ring _ring;
        float _sting, _next = 38f, _flown;
        int _id, _start;
        Vector3 _from, _way;
        static readonly WeaponId[] Plain = { WeaponId.Pistol, WeaponId.Revolver, WeaponId.Shotgun, WeaponId.Smg, WeaponId.DoubleBarrel, WeaponId.Crossbow, WeaponId.FryingPan, WeaponId.Rifle, WeaponId.Bow };
        static readonly WeaponId[] Good = { WeaponId.Rifle, WeaponId.Sniper, WeaponId.Smg, WeaponId.Shotgun, WeaponId.Katana, WeaponId.BoltRifle, WeaponId.Flamer };
        static readonly WeaponId[] Best = { WeaponId.Launcher, WeaponId.Minigun, WeaponId.Railgun, WeaponId.BlackHole, WeaponId.Sniper };

        protected override void Setup()
        {
            Info.Goal = "Get ready to jump";
            Vector3 lo = Map.RunnerSpawns[0], hi = lo;
            var spots = Map.RunnerSpawns.Concat(Map.HillSpots).Concat(Map.MonsterSpawns).ToList();
            foreach (var s in spots) { lo = Vector3.Min(lo, s); hi = Vector3.Max(hi, s); }
            Vector3 mid = (lo + hi) * 0.5f;
            float wide = 30f;
            foreach (var s in spots) wide = Mathf.Max(wide, new Vector2(s.x - mid.x, s.z - mid.z).magnitude + 10f);
            _ring = new Ring(mid.x, mid.z, wide, Rng);
            // Chests where there's always been something, and all over the place.
            foreach (var s in Shuffled(Map.ItemSpots.Concat(Map.HillSpots))) if (_loot.Count < 16) Lay("chest", s);
            for (int i = 0; i < 160 && _loot.Count < 46; i++)
            {
                Vector3 p;
                if (Land(lo, hi, out p)) Lay(i % 5 < 2 ? "chest" : i % 5 == 2 ? "med" : i % 5 == 3 ? "vest" : Gun(Plain), p);
            }
            foreach (var a in Actors)
            {
                a.Give(WeaponId.None, true);
                a.Freeze(true);
                a.Hud("BANANA ROYALE\nYou have nothing. Open chests, stay in the circle,\nbe the last one!", 5f);
                Vector3 p;
                if (a.IsBot && Land(lo, hi, out p)) Put(a, p);
            }
            float way = (float)Rng.NextDouble() * 360f;
            _way = Quaternion.Euler(0, way, 0) * Vector3.forward;
            _from = new Vector3(mid.x, mid.y + Up, mid.z) - _way * wide * 0.75f;
            _start = Actors.Count();
            Show();
        }

        bool Land(Vector3 lo, Vector3 hi, out Vector3 p)
        {
            p = lo;
            for (int k = 0; k < 6; k++)
                if (GameMap.NavPoint(new Vector3(Mathf.Lerp(lo.x, hi.x, (float)Rng.NextDouble()), Mathf.Lerp(lo.y, hi.y, (float)Rng.NextDouble()), Mathf.Lerp(lo.z, hi.z, (float)Rng.NextDouble())), 4f, out p) && Walkable.Joined(Map.Spawn.position, p)) return true;
            return false;
        }
        string Gun(WeaponId[] of) => "gun" + (int)of[Rng.Next(of.Length)];
        void Lay(string what, Vector3 at, float space = 9f)
        {
            foreach (var l in _loot) if ((l.At - at).sqrMagnitude < space) return;
            _loot.Add(new Lying { What = what, At = at });
        }

        protected override void OnStart()
        {
            int i = 0;
            float far = _ring.R * 1.1f;
            foreach (var a in Actors) a.Freeze(false);
            foreach (var a in Shuffled(People)) { a.Drop(_from + _way * (far * (0.35f + 0.6f * (i++ + 0.5f) / People.Count()) - 6f) + Vector3.down * 7f, _way); a.Hud("JUMP!\nLeft stick: where you want to go", 3f); }
        }

        protected override void Tick(float dt)
        {
            Falling();
            _flown += dt;
            if (_ring.Tick(dt)) All(_ring.Closing ? "THE CIRCLE IS CLOSING" : "", 2f);
            Info.Hazard = _ring.R;
            Info.Spot = Num.N(new Vector3(_ring.X, Map.Spawn.position.y, _ring.Z));
            _sting -= dt;
            if (_sting <= 0f)
            {
                _sting = 1f;
                foreach (var a in Actors.ToList())
                {
                    if (!a.Alive || a.InFilm || _ring.Inside(a.Body.x, a.Body.z)) continue;
                    if (a.Body.y > Map.Spawn.position.y + 30f) continue; // still on the way down
                    a.LastHitBy = null;
                    Hurt(null, a, _ring.Sting);
                    a.Hud("GET BACK IN THE CIRCLE!", 0.9f);
                    if (!Playing) return;
                }
            }
            // Something good hangs on a parachute
            _next -= dt;
            if (_next <= 0f && _ring.Step < 4)
            {
                _next = 52f;
                Vector3 p;
                float a = (float)Rng.NextDouble() * Mathf.PI * 2f, d = (float)Rng.NextDouble() * _ring.NextR * 0.7f;
                if (GameMap.NavPoint(new Vector3(_ring.NextX + Mathf.Cos(a) * d, Map.Spawn.position.y, _ring.NextZ + Mathf.Sin(a) * d), 9f, out p)) { _drops.Add(new Drop { Id = _id++, At = p, Y = 60f }); All("A CRATE IS COMING DOWN", 2f); }
            }
            foreach (var d in _drops.ToList()) if ((d.Y -= 3.6f * dt) <= 0f) { _drops.Remove(d); Lay("crate", d.At, 0.1f); Boomless(d.At); }

            bool taken = false;
            foreach (var a in Actors) if (a.Alive) taken |= Take(a);
            if (taken) Show();
            if (!Now(dt, 0.35f)) return;
            foreach (var b in Bots) Think(b);
            Show();
        }

        void Boomless(Vector3 at) => G.Emit(new NetAct { Kind = ActKind.Sound, A = 17, P = Num.N(at) });

        bool Take(Actor a)
        {
            for (int i = _loot.Count - 1; i >= 0; i--)
            {
                var l = _loot[i];
                if (l.Until > 0f) { if (Time.time < l.Until) continue; l.Until = 0f; }
                float far = l.What == "crate" ? 2.9f : l.What == "chest" ? 2.0f : 1.2f;
                if ((a.Body - l.At - Vector3.up * 0.4f).sqrMagnitude > far) continue;
                if (l.What == "chest" || l.What == "crate")
                {
                    _loot.RemoveAt(i);
                    bool big = l.What == "crate";
                    Spill(l.At, big ? Gun(Best) : Rng.Next(3) == 0 ? Gun(Good) : Gun(Plain), 0);
                    Spill(l.At, big || Rng.Next(2) == 0 ? "med" : "vest", 1);
                    if (big) { Spill(l.At, "vest", 2); Spill(l.At, Gun(Good), 3); }
                    a.Reward(big ? 10 : 2, "");
                    G.Emit(new NetAct { Kind = ActKind.Sound, A = big ? 13 : 4, P = Num.N(l.At) });
                    return true;
                }
                if (l.What == "med") { if (a.Hp >= a.MaxHp) continue; a.Hp = a.MaxHp; a.Hud("Patched up", 1.2f); }
                else if (l.What == "vest") { if (a.MaxHp > 100) continue; a.MaxHp = 150; a.Hp += 50; a.Hud("Armour on", 1.2f); }
                else
                {
                    var gun = (WeaponId)int.Parse(l.What.Substring(3));
                    if (a.IsBot && a.Weapon != WeaponId.None) continue;
                    if (a.Weapon == WeaponId.None) a.Give(gun, true); else a.Also(gun);
                    a.Hud(Weapons.Get(gun).Name, 1.2f);
                }
                _loot.RemoveAt(i);
                G.Emit(new NetAct { Kind = ActKind.Sound, A = 28, P = Num.N(a.Body) });
                return true;
            }
            return false;
        }

        void Spill(Vector3 from, string what, int n)
        {
            Vector3 p;
            if (!GameMap.NavPoint(from + Quaternion.Euler(0, n * 95f + Rng.Next(60), 0) * Vector3.forward * 1.5f, 1.2f, out p)) p = from;
            _loot.Add(new Lying { What = what, At = p, Until = Time.time + 0.7f });
        }

        void Think(RunnerBot b)
        {
            var me = b.Actor;
            if (!me.Alive) return;
            Vector3 p = me.Feet;
            bool out_ = !_ring.Inside(p.x, p.z, 3f), late = _ring.Closing && !Near(p, _ring.NextX, _ring.NextZ, _ring.NextR);
            var foe = Nearest(p, a => a != me && a.Body.y < p.y + 12f);
            bool armed = me.Weapon != WeaponId.None;
            Lying want = null;
            float best = armed ? 24f * 24f : 1e9f;
            foreach (var l in _loot)
            {
                if (armed && l.What.StartsWith("gun") || l.What == "med" && me.Hp > 60 || l.What == "vest" && me.MaxHp > 100 || !_ring.Inside(l.At.x, l.At.z)) continue;
                float d = (l.At - p).sqrMagnitude;
                if (d < best) { best = d; want = l; }
            }
            Vector3 mid;
            if (!GameMap.NavPoint(new Vector3(_ring.NextX, p.y, _ring.NextZ), 12f, out mid)) mid = Map.HillSpots.Count > 0 ? Map.HillSpots[0] : Map.Spawn.position;
            b.Foe = !out_ && foe != null && (foe.Body - p).sqrMagnitude < (!armed ? 6f : 20f * 20f) ? foe : null;
            if (out_ || late) b.Goal = mid;
            else if (want != null) b.Goal = want.At;
            else if (foe != null && _ring.Step > 0) b.Goal = foe.Feet;
            else if (!b.Goal.HasValue || (b.Goal.Value - p).sqrMagnitude < 9f) b.Goal = Round(p, 22f);
        }
        static bool Near(Vector3 p, float x, float z, float r) => (p.x - x) * (p.x - x) + (p.z - z) * (p.z - z) < r * r;

        protected override void OnKill(Actor by, Actor target)
        {
            int left = AliveCount;
            if (by != null && by != target) { by.Score++; by.Quest(QuestKind.KillInPvP); by.Hud($"{target.Name} is out\n{left} left", 1.4f); by.Reward(5, ""); }
            target.Hud($"You came {RaceMode.Nth(left + 1)} of {_start}", 4f);
            Vector3 p;
            if (target.Weapon != WeaponId.None && GameMap.NavPoint(target.Feet, 2f, out p)) _loot.Add(new Lying { What = "gun" + (int)target.Weapon, At = p, Until = Time.time + 1f });
            Done(left);
        }
        void Done(int left)
        {
            if (!Playing || left > 1) return;
            var w = Actors.FirstOrDefault(a => a.Alive);
            Finish(w != null ? $"{w.Name} WINS THE BANANA ROYALE!" : "NOBODY'S LEFT!", a => a == w, 200, 25);
        }
        protected override void OnLeave(Actor a) => Done(AliveCount);
        protected override void TimeUp() { var best = Actors.Where(a => a.Alive).OrderByDescending(a => a.Hp).FirstOrDefault(); Finish($"{(best != null ? best.Name : "Nobody")} WINS!", a => a == best, 150, 25); }

        /// <summary>For the automatic playtest.</summary>
        public void DevRoyale(string what)
        {
            var me = People.FirstOrDefault();
            if (me == null) return;
            if (what == "chest") _loot.Add(new Lying { What = "chest", At = Round(me.Feet, 2.6f) });
            if (what == "crate") _drops.Add(new Drop { Id = _id++, At = Round(me.Feet, 6f), Y = 14f });
            if (what == "close") for (int i = 0; i < 400 && !_ring.Closing; i++) _ring.Tick(0.5f);
            if (what == "last") foreach (var b in Bots.ToList()) if (Playing) Kill(me, b.Actor);
            Show();
        }
        public string State => $"{AliveCount} {_loot.Count} {_loot.Count(l => l.What == "chest")} {_drops.Count} {_ring.Step} {(_ring.Closing ? 1 : 0)} {Num.S(_ring.R)} {_start}";

        void Show()
        {
            var o = Info.Options;
            o.Clear();
            foreach (var l in _loot) o.Add(Mark(l.What.StartsWith("gun") ? l.What : "royale" + l.What, -1, l.At));
            foreach (var d in _drops) o.Add($"stat-drop {d.Id} {Num.S(d.At.x)} {Num.S(d.At.y)} {Num.S(d.At.z)} {Num.S(d.Y)}");
            o.Add($"stat-ring {Num.S(_ring.NextX)} {Num.S(_ring.NextZ)} {Num.S(_ring.NextR)}");
            if (_flown < 40f) o.Add($"stat-plane {Num.S(_from.x)} {Num.S(_from.y)} {Num.S(_from.z)} {Num.S(Mathf.Atan2(_way.x, _way.z) * Mathf.Rad2Deg)} {Num.S(_flown)}");
            if (Playing) Info.Goal = $"Left: {AliveCount}   {(_ring.Over ? "Last circle" : (_ring.Closing ? "Closing " : "Closes in ") + Clock(_ring.Left))}";
            Dirty();
        }
    }
}
