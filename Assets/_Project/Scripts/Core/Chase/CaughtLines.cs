#nullable enable

using System.Collections.Generic;

namespace Aurora.Core
{
    /// <summary>
    /// Picks the hotel's line for the caught screen (F3-02), deterministically: the first time
    /// is always the first line, then the rest in order, never the same twice in a row. A line
    /// can be locked until a story flag (line 10 waits for Tomás's second memory).
    /// </summary>
    public static class CaughtLines
    {
        /// <param name="keys">All line keys, in order; keys[0] is the very first catch.</param>
        /// <param name="catchNumber">How many times Tomás has been caught, this one included (1 = first).</param>
        /// <param name="isUnlocked">Whether a key may be used now.</param>
        public static string Pick(IReadOnlyList<string> keys, int catchNumber, System.Func<string, bool> isUnlocked)
        {
            if (keys.Count == 0)
                return string.Empty;
            if (catchNumber <= 1 || keys.Count == 1)
                return keys[0];

            var pool = new List<string>(keys.Count - 1);
            for (var i = 1; i < keys.Count; i++)
            {
                if (isUnlocked(keys[i]))
                    pool.Add(keys[i]);
            }

            return pool.Count == 0 ? keys[0] : pool[(catchNumber - 2) % pool.Count];
        }
    }
}
