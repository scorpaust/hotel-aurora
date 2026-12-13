#nullable enable

using System;
using System.Collections.Generic;

namespace Aurora.Core
{
    /// <summary>
    /// World flags (`ala.objeto.estado` -> int), see codespec.md §5.5 — the single source of
    /// narrative state. F1-06 added Increment/Changed and snapshot/restore for the save system;
    /// the original GetFlag/SetFlag/HasFlag callers are unchanged.
    /// </summary>
    public interface IWorldFlagsService
    {
        /// <summary>Raised with the key whenever a flag's value actually changes.</summary>
        event Action<string>? Changed;

        int GetFlag(string key, int defaultValue = 0);
        void SetFlag(string key, int value);
        bool HasFlag(string key);

        /// <summary>Adds <paramref name="amount"/> (default 1) to the flag, starting from 0.</summary>
        int Increment(string key, int amount = 1);

        /// <summary>A copy of every flag, for saving.</summary>
        IReadOnlyDictionary<string, int> Snapshot();

        /// <summary>Replaces every flag (loading a save). Raises Changed for each key that differs.</summary>
        void ReplaceAll(IReadOnlyDictionary<string, int> flags);
    }
}
