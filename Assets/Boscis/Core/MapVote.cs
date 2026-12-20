using System;
using System.Collections.Generic;
using System.Linq;

namespace Boscis.Core
{
    /// <summary>One vote per player; voting again moves your vote. Ties and no-votes pick randomly.</summary>
    public sealed class MapVote
    {
        readonly List<string> _candidates;
        readonly Dictionary<string, string> _votes = new Dictionary<string, string>();
        readonly Random _rng;

        public IReadOnlyList<string> Candidates => _candidates;

        public MapVote(IReadOnlyList<string> candidates, Random rng)
        {
            if (candidates == null || candidates.Count == 0)
                throw new ArgumentException("Need at least one map to vote on", nameof(candidates));
            _candidates = candidates.Distinct().ToList();
            _rng = rng;
        }

        public bool Cast(string voterId, string mapId)
        {
            if (!_candidates.Contains(mapId)) return false;
            _votes[voterId] = mapId;
            return true;
        }

        public int Count(string mapId) => _votes.Values.Count(v => v == mapId);

        public string Winner()
        {
            int best = _candidates.Max(Count);
            var top = _candidates.Where(c => Count(c) == best).ToList();
            return top[_rng.Next(top.Count)];
        }
    }
}
