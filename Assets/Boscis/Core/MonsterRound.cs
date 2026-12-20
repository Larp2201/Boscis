using System;
using System.Collections.Generic;
using System.Linq;

namespace Boscis.Core
{
    public enum RoundState { Waiting, Playing, Ended }
    public enum RoundWinner { Monster, Runners }

    public sealed class RoundResult
    {
        public RoundWinner Winner { get; }
        public IReadOnlyList<string> Survivors { get; }
        public RoundResult(RoundWinner winner, IReadOnlyList<string> survivors)
        {
            Winner = winner; Survivors = survivors;
        }
    }

    /// <summary>Monster vs runners: monster wins by catching everyone, runners win by lasting until time runs out.</summary>
    public sealed class MonsterRound
    {
        readonly HashSet<string> _alive = new HashSet<string>();

        public RoundState State { get; private set; } = RoundState.Waiting;
        public float TimeLeft { get; private set; }
        public IReadOnlyCollection<string> Alive => _alive;
        public event Action<RoundResult> Ended;

        public void Start(IEnumerable<string> runners, float seconds)
        {
            var list = runners?.ToList() ?? new List<string>();
            if (list.Count == 0) throw new ArgumentException("A round needs at least one runner", nameof(runners));
            _alive.Clear();
            foreach (var r in list) _alive.Add(r);
            TimeLeft = seconds;
            State = RoundState.Playing;
        }

        public bool Catch(string runnerId)
        {
            if (State != RoundState.Playing || !_alive.Remove(runnerId)) return false;
            if (_alive.Count == 0) Finish(RoundWinner.Monster);
            return true;
        }

        public void Tick(float dt)
        {
            if (State != RoundState.Playing) return;
            TimeLeft = Math.Max(0f, TimeLeft - dt);
            if (TimeLeft <= 0f) Finish(RoundWinner.Runners);
        }

        void Finish(RoundWinner winner)
        {
            State = RoundState.Ended;
            Ended?.Invoke(new RoundResult(winner, _alive.ToList()));
        }
    }
}
