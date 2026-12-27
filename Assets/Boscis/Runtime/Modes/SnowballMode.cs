using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>Snowball Fight: red against blue, each with a fort. Three hits and you're a snowman for a moment, and the others have a point. Nobody bleeds.</summary>
    public class SnowballMode : PartyMode
    {
        protected override int Needs => 2;
        protected override int Fill => 10;
        protected override bool Combat => true;
        protected override float Length => 360f;
        public const int Goal = 20, Hits = 3;
        const float Cold = 4f;
        /// <summary>For the automatic playtest.</summary>
        public static int Snowmen;
        static readonly string[] Names = { "RED", "BLUE" };
        readonly Vector3[] _home = new Vector3[2];
        readonly int[] _won = new int[2];
        readonly Dictionary<Actor, int> _hits = new Dictionary<Actor, int>();
        readonly Dictionary<Actor, float> _out = new Dictionary<Actor, float>(), _warm = new Dictionary<Actor, float>();

        protected override void Setup()
        {
            Ends(out _home[0], out _home[1]);
            int i = 0;
            foreach (var a in Shuffled(People).Concat(Bots.Select(b => (Actor)b.Actor))) Join(a, i++ % 2);
            foreach (var a in People) a.Hud($"SNOWBALL FIGHT\nYou're {Names[a.Team]}. Grab snow and throw it!", 5f);
            Show();
        }

        void Join(Actor a, int team)
        {
            a.Team = (byte)team;
            Put(a, Round(_home[team], 3.5f), _home[1 - team]);
            Arm(a);
        }

        /// <summary>A bot has snowballs in its hand; you take yours off the ground.</summary>
        void Arm(Actor a) { a.Give(WeaponId.None, true); if (a.IsBot || !Map.Snowy) a.Give(WeaponId.Snowball, true); }

        void Show() { Info.Goal = $"RED {_won[0]} : {_won[1]} BLUE"; Dirty(); }

        protected override bool CanHurt(Actor by, Actor target) => base.CanHurt(by, target) && by.Team != target.Team && !_out.ContainsKey(target);
        protected override bool CanShove(Actor by, Actor target) => by.Team != target.Team;

        protected override bool Messed(Actor by, NetThing thing, Actor target, Vector3 at, Vector3 way, WeaponId with)
        {
            if (target == null || by == null || !Playing || !CanHurt(by, target)) return true;
            base.Messed(by, thing, target, at, way, with);
            int n;
            _hits.TryGetValue(target, out n);
            _hits[target] = ++n;
            _warm[target] = 9f;
            way.y = 0;
            target.Push(way.normalized * 1.8f + Vector3.up * 0.8f);
            if (n < Hits) { target.Hud(n == Hits - 1 ? "ONE MORE AND YOU'RE A SNOWMAN" : "HIT!", 1f); if (!by.IsBot) by.Hud($"{n} / {Hits}", 0.7f); return true; }
            Freezes(by, target);
            return true;
        }

        void Freezes(Actor by, Actor target)
        {
            Snowmen++;
            _hits.Remove(target);
            _out[target] = Cold;
            target.Freeze(true);
            target.Hud("YOU'RE A SNOWMAN", Cold - 0.5f);
            G.Emit(new NetAct { Kind = ActKind.Fx, A = 105, B = target.Id, F = Cold });
            by.Score++;
            by.Hud($"{target.Name} IS A SNOWMAN!", 1.5f);
            if (!by.IsBot) by.Quest(QuestKind.KillInPvP);
            _won[by.Team & 1]++;
            Show();
            if (_won[by.Team & 1] >= Goal) { int w = by.Team & 1; Finish($"{Names[w]} WINS {Mathf.Max(_won[0], _won[1])} : {Mathf.Min(_won[0], _won[1])}!", a => a.Team == w, 60, 20); }
        }

        void Thaw(Actor a)
        {
            _out.Remove(a);
            if (a.Gone) return;
            a.Freeze(false);
            Put(a, Round(_home[a.Team & 1], 3.5f), _home[1 - (a.Team & 1)]);
        }

        protected override void Tick(float dt)
        {
            foreach (var a in _out.Keys.ToList()) if ((_out[a] -= dt) <= 0f) Thaw(a);
            // Nine seconds without a hit and it has melted.
            foreach (var a in _warm.Keys.ToList()) if ((_warm[a] -= dt) <= 0f) { _warm.Remove(a); _hits.Remove(a); }
            Falling();
            if (!Now(dt)) return;
            int n = 0;
            foreach (var b in Bots)
            {
                var me = b.Actor;
                int mine = me.Team & 1;
                if (_out.ContainsKey(me)) { b.Foe = null; b.Goal = null; continue; }
                var foe = Nearest(b.transform.position, a => (a.Team & 1) != mine && !_out.ContainsKey(a) && Bots.Count(o => o != b && o.Foe == a) < 3);
                // Some stay behind their walls, the others come and get you.
                bool guard = n++ % 3 == 0;
                b.Foe = foe != null && (foe.Body - b.transform.position).sqrMagnitude < (guard ? 120f : 260f) ? foe : null;
                b.Goal = guard ? _home[mine] + new Vector3(Mathf.Sin(n * 2f), 0, Mathf.Cos(n * 2f)) * 4f : foe != null ? foe.Feet : _home[1 - mine];
            }
        }

        protected override void OnKill(Actor by, Actor target) => Return(target, 3f, () => Round(_home[target.Team & 1], 3.5f), Arm);
        protected override void OnJoin(Actor a) => Join(a, Actors.Count(x => x != a && x.Team == 0) <= Actors.Count(x => x != a && x.Team == 1) ? 0 : 1);
        protected override void OnLeave(Actor a) { _hits.Remove(a); _out.Remove(a); _warm.Remove(a); }
        protected override void TimeUp()
        {
            int w = _won[0] == _won[1] ? -1 : _won[0] > _won[1] ? 0 : 1;
            Finish(w < 0 ? "A DRAW!" : $"{Names[w]} WINS!", a => a.Team == w, 50, 20);
        }
    }
}
