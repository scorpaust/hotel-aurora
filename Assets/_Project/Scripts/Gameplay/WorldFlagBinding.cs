#nullable enable

using System;
using Aurora.Core;

namespace Aurora.Gameplay
{
    /// <summary>
    /// Keeps a component in step with one world flag (F1-06: flags are the single source of
    /// narrative state). Calls back with the current value once bound and again on every change
    /// — including a save being loaded, which replaces all flags. Binding is retried until the
    /// flags service exists, because sandbox objects can start before the Boot scene does.
    /// </summary>
    public sealed class WorldFlagBinding
    {
        private readonly Func<string> _key;
        private readonly Action<int> _onValue;
        private IWorldFlagsService? _flags;

        public WorldFlagBinding(Func<string> key, Action<int> onValue)
        {
            _key = key;
            _onValue = onValue;
        }

        public bool IsBound => _flags != null;

        /// <summary>Safe to call every frame: returns true at once when already bound.</summary>
        public bool TryBind()
        {
            if (_flags != null)
                return true;

            if (string.IsNullOrEmpty(_key()) || !Services.TryGet<IWorldFlagsService>(out var flags))
                return false;

            _flags = flags;
            _flags.Changed += OnChanged;
            _onValue(_flags.GetFlag(_key()));
            return true;
        }

        public void Unbind()
        {
            if (_flags != null)
                _flags.Changed -= OnChanged;
            _flags = null;
        }

        private void OnChanged(string key)
        {
            if (_flags != null && key == _key())
                _onValue(_flags.GetFlag(key));
        }
    }
}
