using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// The talent show: one after the other you're on the stage, and the jury holds up what they think of it.
    /// Standing there 0, a speech 3, singing 7, a rabbit out of the hat 9 (Core/Recital.cs listens to your own microphone, on your own headset).
    /// </summary>
    public class TalentMode : PartyMode
    {
        protected override int Fill => 5;
        protected override float Length => 600f; // everybody has had a turn long before that
        public const float Turn = 26f, Verdict = 6.5f;
        /// <summary>For the automatic playtest.</summary>
        public static int LastAct = -1, Turns;

        readonly List<Actor> _queue = new List<Actor>();
        Actor _on;
        Act _act, _will;
        float _t;
        bool _judged;
        int _seat;

        protected override void Setup()
        {
            LastAct = -1; Turns = 0;
            Info.Goal = "Impress them";
            // People first: nobody wants to wait for four bots
            foreach (var a in Shuffled(People).Concat(Bots.Select(b => (Actor)b.Actor))) Sit(a);
            foreach (var b in Bots) { b.Frozen = true; b.Goal = null; }
            foreach (var a in People) a.Hud("TALENT SHOW\nWhen it's your turn: talk, sing, or see what's in the hat", 6f);
        }

        void Sit(Actor a)
        {
            a.Give(WeaponId.None, true);
            if (!_queue.Contains(a)) _queue.Add(a);
            var s = TheatreMap.Waiting[_seat++ % TheatreMap.Waiting.Length];
            Put(a, s + Vector3.up * 0.05f, s + Vector3.forward);
        }

        protected override void OnJoin(Actor a) { if (Playing) { a.Score = 0; Sit(a); } }
        protected override void OnStart() => Next();

        void Next()
        {
            if (_on != null && !_on.Gone) { var s = TheatreMap.Waiting[_seat++ % TheatreMap.Waiting.Length]; Put(_on, s + Vector3.up * 0.05f, s + Vector3.forward); if (_on.IsBot) ((BotActor)_on).Bot.Act = Gesture.Clap; }
            _queue.RemoveAll(a => a.Gone);
            if (_queue.Count == 0)
            {
                _on = null;
                var best = Actors.Count == 0 ? null : First;
                Finish(best == null ? "THE END" : $"{best.Name} WINS THE SHOW\n{best.Score} out of 10", a => best != null && a.Score == best.Score && a.Score > 0, 60);
                return;
            }
            _on = _queue[0];
            _queue.RemoveAt(0);
            _act = Act.Nothing;
            _judged = false;
            _t = Turn;
            Turns++;
            if (!_on.Alive) _on.Revive();
            Put(_on, TheatreMap.Mark + Vector3.up * 0.05f, TheatreMap.Mark + Vector3.back);
            _on.Hud("YOU'RE ON!", 2.5f);
            if (_on.IsBot) { int r = Random.Range(0, 10); _will = r == 0 ? Act.Nothing : r < 4 ? Act.Speech : r < 8 ? Act.Singing : Act.Magic; }
            Show();
        }

        /// <summary>What everybody sees: who's on, what it was so far, and if the jury has its cards up.</summary>
        void Show()
        {
            Info.Options.Clear();
            if (_on != null) Info.Options.Add("stage " + _on.Id + " " + (int)_act + " " + (_judged ? 1 : 0) + " " + Mathf.CeilToInt(_t));
            Info.Goal = _on == null ? "" : _judged ? $"{_on.Name}: {Recital.Marks(_act)}" : $"{_on.Name} is on";
            Dirty();
        }

        public override void Request(Actor who, NetAct a)
        {
            if (a.Kind != ActKind.Perk || !Playing || who != _on || _judged) return;
            Did((Act)Mathf.Clamp(a.A, 0, 3));
        }

        /// <summary>The best thing somebody does on the stage is what counts.</summary>
        void Did(Act what)
        {
            if (what <= _act) return;
            _act = what;
            // Nothing goes over a rabbit
            if (what == Act.Magic) _t = Mathf.Min(_t, 3.5f);
            Show();
        }

        protected override void Tick(float dt)
        {
            if (_on == null) return;
            if (_on.Gone) { Next(); return; }
            float was = _t;
            _t -= dt;
            if (!_judged && _on.IsBot)
            {
                var bot = ((BotActor)_on).Bot;
                if (_will == Act.Nothing) bot.Act = _t < 9f ? Gesture.Nose : Gesture.None;
                else if (_t < Turn - 3f)
                {
                    bot.Act = _will == Act.Singing ? Gesture.Dance : _will == Act.Speech ? Gesture.Wave : _t > Turn - 9f ? Gesture.Think : Gesture.Reach;
                    if (_will == Act.Magic) { if (_t < Turn - 12f) Did(Act.Magic); }
                    else { Did(_will); if (_t < 14f) _t = Mathf.Min(_t, 14f - dt); }
                }
            }
            if (_t <= 0f)
            {
                if (_judged) { Next(); return; }
                _judged = true;
                _t = Verdict;
                _on.Score = Recital.Marks(_act);
                LastAct = (int)_act;
                if (_on.IsBot) ((BotActor)_on).Bot.Act = _act >= Act.Singing ? Gesture.Cheer : Gesture.Beg;
                foreach (var b in Bots) if (b.Actor != _on) b.Act = _act >= Act.Singing ? Gesture.Cheer : _act == Act.Speech ? Gesture.Clap : Gesture.Laugh;
                Show();
            }
            else if (Mathf.CeilToInt(_t) != Mathf.CeilToInt(was)) Show();
        }

        /// <summary>For the automatic playtest: you're on, now.</summary>
        public void DevTurn() { var me = People.FirstOrDefault(a => a.Id == G.MyId); if (me == null || !Playing) return; _queue.Remove(me); _queue.Insert(0, me); Next(); }

        protected override void TimeUp() { _queue.Clear(); _on = null; Next(); }
    }
}
