using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.XR;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// Football, five a side. You have boots where your hands were: you push yourself along with them like always, and swing them to kick. The ball belongs to the host;
    /// everybody's own boots say when and how hard they hit it (<see cref="BootWork"/>).
    /// </summary>
    public class FootballMode : ModeController
    {
        public const int ToWin = 5;
        protected override int Fill => 10;
        protected override int Needs => 2;
        protected override float CountdownTime => 7f;
        protected override float Length => 300f;
        public static readonly Color[] Shirts = { new Color(0.86f, 0.13f, 0.11f), new Color(0.12f, 0.34f, 0.92f) };
        public static readonly string[] Teams = { "REDS", "BLUES" };

        NetThing _ball;
        readonly int[] _goals = new int[2];
        Actor _last, _before;
        float _dead, _think, _stuck;
        bool _golden;
        sealed class Player { public Actor Who; public int Spot; public float Kick; }
        readonly List<Player> _all = new List<Player>();

        protected override void Setup()
        {
            Info.Goal = $"First to {ToWin} goals.";
            var order = Shuffled(People.ToList()).Concat(Bots.Select(b => (Actor)b.Actor)).ToList();
            foreach (var a in order) Enter(a);
            Info.Extra = 0;
            KickOff(-1);
            foreach (var a in People) a.Hud($"You're in {(a.Team == 0 ? "RED" : "BLUE")}\nPush the grass with your boots to run\nSwing them at the ball to kick\nHold the trigger: harder", 6f);
        }

        void Enter(Actor a)
        {
            int r = _all.Count(p => p.Who.Team == 0), b = _all.Count - r;
            a.Team = (byte)(r <= b ? 0 : 1);
            a.Score = 0;
            // Somebody has to be the keeper, and that's a bot when there is one: number 0.
            int spot = 0;
            if (!a.IsBot && WithBots) spot = 1;
            while (_all.Any(p => p.Who.Team == a.Team && p.Spot == spot)) spot++;
            _all.Add(new Player { Who = a, Spot = spot });
            Dirty();
        }

        protected override void OnJoin(Actor a)
        {
            // A bot makes room.
            var team = _all.Count(p => p.Who.Team == 0) <= _all.Count(p => p.Who.Team == 1) ? 0 : 1;
            var bot = _all.LastOrDefault(p => p.Who.IsBot && p.Spot > 0 && p.Who.Team == team);
            if (bot != null) { _all.Remove(bot); Destroy(((BotActor)bot.Who).Bot.gameObject); }
            Enter(a);
            Put(a, Place(_all.Last(), Vector3.zero, true));
        }
        protected override void OnLeave(Actor a) => _all.RemoveAll(p => p.Who == a);

        /// <summary>Where the goal is that this team shoots at.</summary>
        static Vector3 Goal(int team) => new Vector3(team == 0 ? StadiumMap.HalfLong : -StadiumMap.HalfLong, 0, 0);

        /// <summary>Where this one belongs when the ball is there.</summary>
        static Vector3 Place(Player p, Vector3 ball, bool start)
        {
            float to = p.Who.Team == 0 ? 1f : -1f; // the way they play
            if (p.Spot == 0) return new Vector3(-to * (StadiumMap.HalfLong - 0.9f), 0.05f, start ? 0f : Mathf.Clamp(ball.z * 0.32f, -2.1f, 2.1f));
            float[] deep = { 0, 6f, 15f, 15f, 3.2f, 20f, 9f }, wide = { 0, 0, -8.5f, 8.5f, -11f, 0, 11f };
            int k = 1 + (p.Spot - 1) % 6;
            if (start) return new Vector3(-to * deep[k], 0.05f, wide[k]);
            float x = Mathf.Clamp(ball.x * 0.75f - to * (deep[k] - 6f), -StadiumMap.HalfLong + 4f, StadiumMap.HalfLong - 4f);
            return new Vector3(x, 0.05f, Mathf.Clamp(wide[k] + ball.z * 0.35f, -StadiumMap.HalfWide + 1.5f, StadiumMap.HalfWide - 1.5f));
        }

        /// <summary>The ball on the spot, everybody on their own half. Whoever let one in starts, a bit nearer.</summary>
        void KickOff(int first)
        {
            if (_ball != null) Destroy(_ball.gameObject);
            var go = Props.Build(SpawnItem.Football, new Vector3(0, 0.02f, 0), 0f);
            go.transform.SetParent(GameMap.Loose, true);
            _ball = NetThing.Host(go, NetThing.Prop, (ushort)SpawnItem.Football);
            _ball.Body = go.GetComponent<Rigidbody>();
            foreach (var p in _all)
            {
                if (p.Who.Gone) continue;
                Vector3 at = Place(p, Vector3.zero, true);
                if (p.Spot == 1) at.x *= first == p.Who.Team ? 0.3f : 0.75f;
                Put(p.Who, at, new Vector3(0, 0, at.z * 0.5f));
                p.Kick = Random.Range(0.3f, 0.9f);
            }
            _last = _before = null;
            _dead = 0f;
        }

        public override void Request(Actor who, NetAct a)
        {
            if (a.Kind != ActKind.Kick || !Playing || _dead > 0f || _ball == null || _ball.Body == null) return;
            // Not from the other side of the pitch.
            if ((who.Head - _ball.transform.position).sqrMagnitude > 16f) return;
            Hit(who, Vector3.ClampMagnitude(Num.U(a.Q), 30f), Num.U(a.P));
        }

        void Hit(Actor who, Vector3 v, Vector3 at)
        {
            _ball.Body.linearVelocity = v;
            _ball.Body.angularVelocity = Vector3.Cross(Vector3.up, v) / StadiumMap.Ball;
            if (_last != who) { _before = _last; _last = who; }
            _ball.Hurry();
            G.Emit(new NetAct { Kind = ActKind.Fx, A = 19, P = Num.N(at), F = v.magnitude });
        }

        protected override void Tick(float dt)
        {
            if (!Playing || _ball == null) return;
            if (_dead > 0f)
            {
                _dead -= dt;
                if (_dead <= 0f)
                {
                    if (_goals.Max() >= ToWin || _golden) { Done(); return; }
                    KickOff(_scoredOn);
                }
                return;
            }
            Vector3 b = _ball.transform.position;
            if (Mathf.Abs(b.x) > StadiumMap.HalfLong + StadiumMap.Ball && Mathf.Abs(b.z) < StadiumMap.GoalHalf + 0.2f && b.y < StadiumMap.GoalHigh + 0.2f) { Scored(b.x > 0 ? 0 : 1); return; }
            // Up in the crowd, or lying dead in a corner where nobody gets it out.
            bool gone = Mathf.Abs(b.x) > StadiumMap.HalfLong + 4f || Mathf.Abs(b.z) > StadiumMap.HalfWide + 2.5f || b.y < -3f;
            _stuck = gone || _ball.Body.linearVelocity.sqrMagnitude < 0.02f ? _stuck + dt : 0f;
            if (_stuck > (gone ? 1.2f : 9f)) { _stuck = 0f; _ball.Body.linearVelocity = Vector3.zero; _ball.Body.position = _ball.transform.position = gone ? new Vector3(Mathf.Clamp(b.x, -20f, 20f), 1.2f, Mathf.Clamp(b.z, -12f, 12f)) : new Vector3(0, 1.2f, 0); }
            _think -= dt;
            if (_think <= 0f) { _think = 0.12f; Minds(0.12f); }
        }

        int _scoredOn;
        void Scored(int team)
        {
            _goals[team]++;
            _scoredOn = 1 - team;
            _dead = 4.5f;
            Info.Extra = _goals[0] * 100 + _goals[1];
            string who = "GOAL!";
            if (_last != null && !_last.Gone)
            {
                bool own = _last.Team != team;
                who = own ? "OWN GOAL!\n" + _last.Name + "..." : "GOAL!\n" + _last.Name;
                if (!own) _last.Score++;
            }
            G.Emit(new NetAct { Kind = ActKind.HudAll, S = who + $"\n{_goals[0]} - {_goals[1]}", F = 3.5f });
            G.Emit(new NetAct { Kind = ActKind.Fx, A = 20, B = team, P = Num.N(_ball.transform.position) });
            foreach (var p in _all) { var bot = p.Who as BotActor; if (bot == null || bot.Gone) continue; bot.Bot.Dash = null; bot.Bot.Act = p.Who.Team == team ? Gesture.Cheer : Gesture.None; }
            Dirty();
        }

        // ---------------------------------------------------------------- how bots play

        void Minds(float dt)
        {
            Vector3 b = _ball.transform.position, v = _ball.Body.linearVelocity;
            // Where it will be when you get there.
            Vector3 soon = b + new Vector3(v.x, 0, v.z) * 0.45f;
            var near = new Player[2];
            for (int t = 0; t < 2; t++)
                near[t] = _all.Where(p => p.Who.Team == t && !p.Who.Gone && (p.Spot > 0 || Mathf.Abs(b.x + (t == 0 ? 1 : -1) * StadiumMap.HalfLong) < 6f && Mathf.Abs(b.z) < 6f)).OrderBy(p => Flat(p.Who.Body - soon) * (p.Who.IsBot ? 1f : 0.8f)).FirstOrDefault();
            foreach (var p in _all)
            {
                p.Kick -= dt;
                var bot = p.Who as BotActor;
                if (bot == null || bot.Gone || bot.Bot.Limp) continue;
                Vector3 goal = Goal(p.Who.Team), me = bot.Bot.transform.position;
                bot.Bot.Act = Gesture.None;
                bot.Bot.Watch = b;
                bool chase = near[p.Who.Team] == p;
                Vector3 aim = goal - b;
                aim.y = 0;
                // Round behind the ball, so you kick it the right way.
                bot.Bot.Dash = chase ? soon - aim.normalized * 0.55f : Place(p, b, false);
                float d = Flat(b - me);
                if (p.Spot == 0 && Save(p, bot, b, v, goal)) continue;
                if (d > 1.0f || b.y > 1.3f || p.Kick > 0f) continue;
                Shoot(p, bot, b, goal);
            }
        }

        static float Flat(Vector3 v) => Mathf.Sqrt(v.x * v.x + v.z * v.z);

        /// <summary>The keeper: a hand (well, a boot) in the way of a ball that's going in.</summary>
        bool Save(Player p, BotActor bot, Vector3 b, Vector3 v, Vector3 goal)
        {
            Vector3 own = -goal;
            bool coming = v.x * Mathf.Sign(own.x) > 5f && Mathf.Abs(b.x - own.x) < 3.5f;
            if (!coming || p.Kick > 0f || Flat(b - bot.Bot.transform.position) > 1.9f || b.y > 1.9f) return false;
            p.Kick = 1.1f;
            if (Rng.NextDouble() > 0.62 * Mathf.Clamp(bot.Bot.Skill, 0.6f, 1.1f)) return false; // straight past
            bot.Bot.Thing.Swing();
            Hit(bot, new Vector3(-v.x * 0.4f, 2.5f + Random.value * 2f, (Random.value < 0.5f ? -1f : 1f) * (4f + Random.value * 4f)), b);
            return true;
        }

        void Shoot(Player p, BotActor bot, Vector3 b, Vector3 goal)
        {
            float far = Flat(goal - b);
            Vector3 to = goal - b, v;
            float off = 2.6f / Mathf.Max(0.5f, bot.Bot.Skill);
            if (far < 15f && Rng.NextDouble() < 0.7)
            {
                to.z += (Rng.NextDouble() < 0.5 ? -1f : 1f) * StadiumMap.GoalHalf * 0.75f + Random.Range(-off, off) * 0.5f;
                v = to.normalized * Random.Range(11f, 16f);
                v.y = Random.Range(0.4f, 4.2f);
                p.Kick = 1.1f;
            }
            else
            {
                // Somebody free further on? Otherwise keep it at your feet.
                var mate = _all.Where(q => q != p && q.Spot > 0 && q.Who.Team == p.Who.Team && !q.Who.Gone && Flat(goal - q.Who.Body) < far - 2f && Flat(q.Who.Body - b) > 4f && Flat(q.Who.Body - b) < 17f
                    && !_all.Any(o => o.Who.Team != p.Who.Team && Flat(o.Who.Body - q.Who.Body) < 2.2f)).OrderBy(q => q.Who.IsBot ? 1 : 0).ThenBy(q => Flat(goal - q.Who.Body)).FirstOrDefault();
                if (mate != null && Rng.NextDouble() < 0.45)
                {
                    to = mate.Who.Body + mate.Who.Forward * 0.6f - b;
                    float d = Flat(to);
                    v = new Vector3(to.x, 0, to.z).normalized * Mathf.Clamp(d * 1.05f + 2.5f, 5f, 15f);
                    v.y = d > 9f ? 2.8f : 0.3f;
                    p.Kick = 0.9f;
                }
                else
                {
                    to.z += Mathf.Sin(Time.time * 1.3f + p.Spot * 2f) * 7f;
                    v = to.normalized * Random.Range(4.2f, 5.6f);
                    v.y = 0.2f;
                    p.Kick = Random.Range(0.35f, 0.6f);
                }
            }
            bot.Bot.Thing.Swing();
            Hit(bot, v, b);
        }

        // ---------------------------------------------------------------- the end

        void Done()
        {
            int won = _goals[0] == _goals[1] ? -1 : _goals[0] > _goals[1] ? 0 : 1;
            foreach (var p in _all) { var bot = p.Who as BotActor; if (bot != null && !bot.Gone) bot.Bot.Dash = null; }
            Finish(won < 0 ? $"{_goals[0]} - {_goals[1]}\nA DRAW" : $"{_goals[Mathf.Max(0, won)]} - {_goals[1 - won]}\nTHE {Teams[won]} WIN!", a => won >= 0 && a.Team == won, 60, 20);
        }

        protected override void TimeUp()
        {
            if (_dead > 0f) { Info.Time = 0.1f; if (_goals[0] != _goals[1]) Done(); return; }
            if (_goals[0] == _goals[1] && !_golden)
            {
                _golden = true;
                Info.Time = 90f;
                Info.Goal = "GOLDEN GOAL: the next one wins!";
                G.Emit(new NetAct { Kind = ActKind.HudAll, S = "GOLDEN GOAL\nThe next one wins!", F = 3f });
                Dirty();
                return;
            }
            Done();
        }
    }

    /// <summary>Your boots and the ball. Runs on everybody's own machine.</summary>
    public class BootWork : MonoBehaviour
    {
        readonly Vector3[] _was = new Vector3[2], _v = new Vector3[2];
        readonly float[] _wait = new float[2];
        bool _fresh = true;
        NetThing _ball;
        TextMesh[] _score;
        public static float LastKick { get; private set; }

        void LateUpdate()
        {
            var g = Game.Instance;
            var rig = g != null ? g.Player : null;
            if (rig == null || rig.Shoes != Footwear.Boots || rig.Dead) { _fresh = true; return; }
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            if (_ball == null) foreach (var t in NetThing.All.Values) if (t != null && t.Kind == NetThing.Prop && t.Variant == (ushort)SpawnItem.Football) { _ball = t; Layers.SetRecursive(t.gameObject, Layers.Actor); break; } // your boots push off the grass, not off the ball
            for (int i = 0; i < 2; i++)
            {
                var hand = i == 0 ? rig.LeftHandVisual : rig.RightHandVisual;
                Vector3 now = hand.position + hand.forward * 0.07f;
                if (_fresh) { _was[i] = now; _v[i] = Vector3.zero; }
                Vector3 step = now - _was[i];
                if (step.sqrMagnitude > 4f) step = Vector3.zero; // you were put somewhere else
                _v[i] = Vector3.Lerp(_v[i], step / dt, 1f - Mathf.Exp(-28f * dt));
                _wait[i] -= dt;
                if (_ball != null && _wait[i] <= 0f) Touch(g, rig, i, _was[i], now);
                _was[i] = now;
            }
            _fresh = false;
        }

        void Touch(Game g, PlayerRig rig, int i, Vector3 a, Vector3 b)
        {
            Vector3 c = _ball.transform.position, ab = b - a;
            float t = ab.sqrMagnitude < 1e-8f ? 1f : Mathf.Clamp01(Vector3.Dot(c - a, ab) / ab.sqrMagnitude);
            Vector3 near = a + ab * t, n = c - near;
            const float reach = StadiumMap.Ball + 0.11f;
            if (n.sqrMagnitude > reach * reach) return;
            Vector3 vb = _ball.Body != null && !_ball.Puppet ? _ball.Body.linearVelocity : Vector3.zero;
            // Most of a kick goes where your boot goes, not where the ball happens to be touched.
            n = n.sqrMagnitude > 1e-6f ? n.normalized : Vector3.up;
            Vector3 v = Vector3.ClampMagnitude(_v[i], 16f), rel = v - vb;
            float into = Vector3.Dot(rel, n);
            if (into < 0.25f) return;
            Vector3 way = v.magnitude > 2f ? Vector3.Slerp(n, v.normalized, 0.55f) : n;
            bool hard = XRInputs.Trigger(i == 0 ? XRNode.LeftHand : XRNode.RightHand) > 0.5f;
            Vector3 to = vb * 0.25f + way * Mathf.Max(into, rel.magnitude * 0.7f) * (hard ? 1.95f : 1.4f);
            if (to.y < 0f) to.y *= -0.35f;
            if (v.magnitude > 3f) to.y += to.magnitude * (hard ? 0.2f : 0.09f);
            to = Vector3.ClampMagnitude(to, 28f);
            LastKick = to.magnitude;
            _wait[i] = 0.12f;
            XRInputs.Buzz(i == 0 ? XRNode.LeftHand : XRNode.RightHand, Mathf.Clamp01(0.2f + to.magnitude * 0.05f), 0.07f);
            g.Do(new NetAct { Kind = ActKind.Kick, P = Num.N(near), Q = Num.N(to) });
        }

        // ---------------------------------------------------------------- the boards in the stadium

        RoundInfo _info;
        float _next;
        public void Hear(RoundInfo r) => _info = r;
        void Update()
        {
            _next -= Time.deltaTime;
            if (_info == null || _next > 0f) return;
            _next = 0.25f;
            if (_score == null) _score = StadiumMap.Score != null ? StadiumMap.Score.ToArray() : new TextMesh[0];
            _left = Mathf.Max(0f, _info.Time - (Time.time - _heard));
            string s = _info.Extra / 100 + " - " + _info.Extra % 100 + "\n" + (int)(_left / 60f) + ":" + ((int)_left % 60).ToString("00");
            foreach (var t in _score) if (t != null && t.text != s) t.text = s;
        }
        float _left, _heard;
        public void Heard() => _heard = Time.time;
    }
}
