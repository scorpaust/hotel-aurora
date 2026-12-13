#nullable enable

using System;
using System.Collections.Generic;

namespace Aurora.Core
{
    public sealed class WorldFlagsService : IWorldFlagsService
    {
        private readonly Dictionary<string, int> _flags = new();

        public event Action<string>? Changed;

        public int GetFlag(string key, int defaultValue = 0) =>
            _flags.TryGetValue(key, out var value) ? value : defaultValue;

        public void SetFlag(string key, int value)
        {
            if (_flags.TryGetValue(key, out var current) && current == value)
                return;

            _flags[key] = value;
            Changed?.Invoke(key);
        }

        public bool HasFlag(string key) => _flags.ContainsKey(key);

        public int Increment(string key, int amount = 1)
        {
            var next = GetFlag(key) + amount;
            SetFlag(key, next);
            return next;
        }

        public IReadOnlyDictionary<string, int> Snapshot() => new Dictionary<string, int>(_flags);

        public void ReplaceAll(IReadOnlyDictionary<string, int> flags)
        {
            var changed = new List<string>();

            foreach (var key in _flags.Keys)
            {
                if (!flags.ContainsKey(key))
                    changed.Add(key);
            }

            foreach (var pair in flags)
            {
                if (!_flags.TryGetValue(pair.Key, out var current) || current != pair.Value)
                    changed.Add(pair.Key);
            }

            _flags.Clear();
            foreach (var pair in flags)
                _flags[pair.Key] = pair.Value;

            foreach (var key in changed)
                Changed?.Invoke(key);
        }
    }
}
