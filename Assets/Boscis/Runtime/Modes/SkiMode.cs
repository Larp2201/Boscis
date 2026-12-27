using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// Skiing: your hands are skis (Player/Skis.cs). First everybody votes: the mountain, or a run that makes itself and never ends.
    /// Points for gates, for big air, and for how far you get.
    /// </summary>
    public class SkiMode : ModeController
    {
        /// <summary>RoundInfo.Extra: people are voting. 1 = the run that never ends.</summary>
        public const int Voting = 10;
        const float Head = 5f;
        protected override int Fill => 6;
        protected override float CountdownTime => 9f + Head;
        protected override float Length => _forever ? 210f : 300f;

        sealed class Skier
        {
            public Actor Who;
            public float Best, Points, S, Speed, Side, Wave, Air, High, Skill, Wait;
            public int Run, Laps;
            public bool Down;
            public Vector3 Was;
            public readonly HashSet<int> Gates = new HashSet<int>();
        }
        readonly List<Skier> _all = new List<Skier>();
        readonly MonsterVote _votes = new MonsterVote();
        readonly Dictionary<int, Vector3[]> _gates = new Dictionary<int, Vector3[]>();
        bool _decided, _forever;
        float _tally, _snow = 38f;
        int _slides;

        protected override void Setup()
        {
            Info.Extra = Voting;
            Info.Votes = _votes.Text;
            Info.Goal = "Where are we going?";
            foreach (var a in Actors) _all.Add(new Skier { Who = a, Run = Rng.Next(3), Skill = 0.7f + (float)Rng.NextDouble() * 0.3f, Wave = (float)Rng.NextDouble() * 6f });
        }

        public override void Request(Actor who, NetAct a)
        {
            if (a.Kind == ActKind.Vote && !_decided) { _votes.Cast(who.Id.ToString(), a.S == "mountain"); Info.Votes = _votes.Text; Dirty(); return; }
            var s = _all.FirstOrDefault(x => x.Who == who);
            if (a.Kind != ActKind.Stunt || s == null || !Playing) return;
            if (a.A == 2) Give(s, Mathf.RoundToInt(Mathf.Clamp(a.F, 0f, 2500f)));
            else if (a.A == 3) Give(s, 10);
            else if (a.A == 4) Give(s, 200);
            if (a.A != 0) return;
            Give(s, Mathf.RoundToInt(Mathf.Clamp(a.F, 0f, 8f) * 40f));
        }

        protected override void Think()
        {
            if (_decided || Info.Phase != RoundPhase.Countdown) return;
            if (_votes.Count(true) + _votes.Count(false) >= People.Count() && Info.Time > Head + 0.7f) Info.Time = Head + 0.7f;
            if (Info.Time <= Head) Decide();
        }

        void Decide()
        {
            _decided = true;
            _forever = !_votes.Player(Rng) && (_votes.Count(false) > 0 || Rng.Next(2) == 0);
            Info.Extra = _forever ? 1 : 0;
            Info.Goal = _forever ? "How far can you get?" : "Gates and big air are points. B: back to the top";
            for (int i = 0; i < _all.Count; i++) AtTheTop(_all[i], i);
            foreach (var a in People) { a.Freeze(true); a.Hud((_forever ? "THE RUN THAT NEVER ENDS" : "MOUNT NOSE") + "\nTrigger: go   Turn your skis to steer\nToes together: brake   A: jump\nIn the air: cross your skis, spread them, grab them", 5f); }
            Dirty();
        }

        void AtTheTop(Skier s, int i)
        {
            Vector3 at;
            float side = (i % 6 - 2.5f) * 2f;
            if (_forever)
            {
                s.S = 8f - i / 6 * 3f;
                at = MountainMap.Forever.At(s.S, side);
                if (!s.Who.IsBot) MountainMap.Forever.Ready(s.S);
            }
            else { at = MountainMap.Top + new Vector3(side, 0, 0); at.y = MountainMap.Snowline(at.x, at.z); s.S = at.z; }
            s.Side = side;
            s.Speed = 0f; s.Air = 0f; s.High = 0f; s.Wait = 0f;
            s.Was = at;
            var bot = s.Who as BotActor;
            if (bot == null) { s.Who.Teleport(at + Vector3.up * 0.15f, 0f); return; }
            bot.Bot.Slide(true);
            bot.Bot.transform.SetPositionAndRotation(at, Quaternion.identity);
        }

        protected override void OnStart()
        {
            if (!_decided) Decide();
            foreach (var a in People) { a.Freeze(false); a.Hud("GO!", 1f); }
        }

        protected override void OnJoin(Actor a)
        {
            var s = new Skier { Who = a };
            _all.Add(s);
            if (_decided) AtTheTop(s, _all.Count);
        }
        protected override void OnLeave(Actor a) { _all.RemoveAll(x => x.Who == a); _votes.Forget(a.Id.ToString()); }

        void Give(Skier s, int points, string why = null)
        {
            s.Points += points;
            if (why != null) s.Who.Hud(why, 0.9f);
        }

        protected override void Tick(float dt)
        {
            if (!Playing) return;
            foreach (var s in _all)
            {
                if (s.Who.Gone) continue;
                var bot = s.Who as BotActor;
                if (bot != null) Slide(s, bot.Bot, dt);
                Vector3 now = bot != null ? bot.Bot.transform.position : s.Who.Feet;
                if ((now - s.Was).sqrMagnitude < 900f) Passed(s, s.Was, now);
                s.Was = now;
                if (_forever) s.Best = Mathf.Max(s.Best, now.x > Endless.X - 1200f ? now.z - 8f : 0f);
                else if (now.z > 340f && !s.Down) { s.Down = true; if (now.y < 60f && s.Gates.Count > 0) Give(s, 150, "DOWN IN ONE PIECE  +150"); }
                else if (now.z < -340f && s.Down) { s.Down = false; s.Gates.Clear(); s.Laps++; }
                s.Who.Score = Mathf.Min(60000, Mathf.RoundToInt(s.Points + (_forever ? s.Best : 0f)));
            }
            if (_forever)
            {
                _snow -= dt;
                var ahead = _all.Where(s => !s.Who.IsBot && !s.Who.Gone).ToList();
                if (_snow <= 0f && ahead.Count > 0)
                {
                    // Behind whoever is last, faster every time.
                    _snow = 52f;
                    G.Emit(new NetAct { Kind = ActKind.Fx, A = 43, B = _slides, F = Mathf.Max(0f, ahead.Min(s => s.Was.z) - 75f) });
                    _slides++;
                }
            }
            _tally -= dt;
            if (_tally <= 0f) { _tally = 0.7f; Dirty(); }
        }

        /// <summary>Did you go between the flags on the way here?</summary>
        void Passed(Skier s, Vector3 a, Vector3 b)
        {
            if (!_forever)
            {
                for (int i = 0; i < MountainMap.Gates.Count; i++)
                {
                    var g = MountainMap.Gates[i];
                    if (Mathf.Abs(g.At.z - b.z) > 40f || s.Gates.Contains(i) || !Through(a, b, g.At, g.Way, g.Half)) continue;
                    s.Gates.Add(i);
                    Gate(s, b);
                }
                return;
            }
            int from = Mathf.FloorToInt(a.z / Endless.Long), to = Mathf.FloorToInt(b.z / Endless.Long);
            for (int k = from; k <= to; k++)
            {
                Vector3[] g;
                if (!_gates.TryGetValue(k, out g))
                {
                    g = MountainMap.Forever.Things(k).Where(t => t.Kind == 3).Select(t => new[] { MountainMap.Forever.At(t.S, t.U), MountainMap.Forever.Way(t.S), new Vector3(t.R, 0, 0) }).FirstOrDefault();
                    _gates[k] = g;
                }
                if (g == null || s.Gates.Contains(k) || !Through(a, b, g[0], g[1], g[2].x)) continue;
                s.Gates.Add(k);
                Gate(s, b);
            }
        }

        void Gate(Skier s, Vector3 at)
        {
            Give(s, 25, "+25");
            if (!s.Who.IsBot) G.Emit(new NetAct { Kind = ActKind.Sound, A = 8, P = Num.N(at + Vector3.up * 0.6f) });
        }

        static bool Through(Vector3 a, Vector3 b, Vector3 at, Vector3 way, float half)
        {
            way.y = 0;
            way.Normalize();
            float da = Vector3.Dot(a - at, way), db = Vector3.Dot(b - at, way);
            if (da > 0f || db <= 0f) return false;
            Vector3 p = Vector3.Lerp(a, b, da / (da - db)), r = Vector3.Cross(Vector3.up, way);
            return Mathf.Abs(Vector3.Dot(p - at, r)) < half && p.y - at.y < 9f;
        }

        // ---------------------------------------------------------------- how bots ski

        /// <summary>Along the run in big turns, a bit slower than somebody who's really trying.</summary>
        void Slide(Skier s, RunnerBot bot, float dt)
        {
            if (bot.Limp || !bot.Sliding) return;
            s.Wait -= dt;
            if (s.Wait > 0f) return;
            bot.Act = Gesture.None;
            float top = Mathf.Lerp(20f, 33f, s.Skill), lead = 0f;
            var me = _all.FirstOrDefault(x => !x.Who.IsBot);
            if (me != null) lead = s.S - (_forever ? me.Was.z : me.Was.z);
            if (_forever) top *= lead > 90f ? 0.7f : lead < -90f ? 1.35f : 1f;
            s.Speed = Mathf.MoveTowards(s.Speed, top, 7f * dt);
            Vector3 was = bot.transform.position, at;
            s.S += s.Speed * dt * 0.93f;
            float turn = Mathf.Sin(s.S * 0.055f + s.Wave) * 6.5f;
            if (_forever)
            {
                turn += Dodge(s, turn);
                s.Side = Mathf.Lerp(s.Side, turn, 1f - Mathf.Exp(-2.5f * dt));
                at = MountainMap.Forever.At(s.S, s.Side);
            }
            else
            {
                if (s.S > 336f)
                {
                    // Down. A rest, a wave, and up again.
                    s.Wait = Random.Range(2f, 5f);
                    s.Speed = 0f;
                    bot.Act = Gesture.Cheer;
                    s.Run = Rng.Next(3);
                    StartCoroutine(Up(s));
                    return;
                }
                s.Side = Mathf.Lerp(s.Side, MountainMap.Run(s.Run, s.S) + turn, 1f - Mathf.Exp(-2.5f * dt));
                at = new Vector3(s.Side, MountainMap.Snowline(s.Side, s.S), s.S);
            }
            // A little hop now and then: it's on skis, after all.
            if (s.High <= 0f && s.Air <= 0f && Random.value < 0.22f * dt) s.Air = Random.Range(4f, 8f);
            if (s.High > 0f || s.Air > 0f) { s.High += s.Air * dt; s.Air -= 11f * dt; if (s.High <= 0f) { s.High = 0f; s.Air = 0f; } }
            at.y += s.High;
            Vector3 d = at - was;
            bot.transform.position = at;
            if (d.sqrMagnitude > 1e-5f) bot.transform.rotation = Quaternion.Slerp(bot.transform.rotation, Quaternion.LookRotation(d), 1f - Mathf.Exp(-6f * dt));
        }

        System.Collections.IEnumerator Up(Skier s)
        {
            yield return new WaitForSeconds(s.Wait);
            if (!s.Who.Gone && Playing) AtTheTop(s, Rng.Next(6));
        }

        readonly Dictionary<int, List<Endless.Thing>> _things = new Dictionary<int, List<Endless.Thing>>();
        /// <summary>Round whatever stands in the way.</summary>
        float Dodge(Skier s, float want)
        {
            float push = 0f;
            for (int i = 0; i < 2; i++)
            {
                int k = Mathf.FloorToInt((s.S + i * 30f) / Endless.Long);
                List<Endless.Thing> all;
                if (!_things.TryGetValue(k, out all)) _things[k] = all = MountainMap.Forever.Things(k);
                foreach (var t in all)
                {
                    if (t.Kind == 2 || t.Kind == 3) continue;
                    float ahead = t.S - s.S, off = s.Side - t.U;
                    if (ahead < -2f || ahead > 26f || Mathf.Abs(off) > 2.8f) continue;
                    push = (off >= 0f ? 1f : -1f) * 4.5f + t.U - want;
                }
            }
            return push;
        }

        protected override void TimeUp()
        {
            var best = _all.Where(x => !x.Who.Gone).OrderByDescending(x => x.Who.Score).FirstOrDefault();
            foreach (var s in _all) { var bot = s.Who as BotActor; if (bot != null && !bot.Gone) bot.Bot.Act = Gesture.Cheer; }
            Finish(best == null ? "THE END" : $"{best.Who.Name} WINS\n{best.Who.Score} points", a => best != null && a == best.Who, 60, 20);
        }
    }
}
