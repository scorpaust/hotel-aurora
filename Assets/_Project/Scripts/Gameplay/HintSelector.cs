#nullable enable

using System.Collections.Generic;

namespace Aurora.Gameplay
{
    /// <summary>Picks what Beatriz should point at: highest priority among the ones that apply, nearest on a tie.</summary>
    public static class HintSelector
    {
        public readonly struct Candidate
        {
            public Candidate(string roomId, int priority, bool applies, float distance)
            {
                RoomId = roomId;
                Priority = priority;
                Applies = applies;
                Distance = distance;
            }

            public string RoomId { get; }
            public int Priority { get; }
            public bool Applies { get; }
            public float Distance { get; }
        }

        /// <summary>Index of the best candidate in the given room, or -1.</summary>
        public static int SelectBest(IReadOnlyList<Candidate> candidates, string roomId)
        {
            var best = -1;
            for (var i = 0; i < candidates.Count; i++)
            {
                var candidate = candidates[i];
                if (!candidate.Applies || candidate.RoomId != roomId)
                    continue;

                if (best < 0 || candidate.Priority > candidates[best].Priority ||
                    (candidate.Priority == candidates[best].Priority && candidate.Distance < candidates[best].Distance))
                    best = i;
            }

            return best;
        }
    }
}
