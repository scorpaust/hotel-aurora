#nullable enable

using System;
using Aurora.Core;
using Aurora.Input;

namespace Aurora.Tests.PlayMode
{
    /// <summary>
    /// Registers a fresh InputService for one test and, on Dispose, disposes it and puts the
    /// previous one (normally Boot's) back. Without this, every replaced InputService was left
    /// for the garbage collector, whose finalizer asserts "AuroraInputActions.Gameplay.Disable()
    /// has not been called" — failing whichever unrelated test happened to be running.
    /// </summary>
    internal sealed class TestInputScope : IDisposable
    {
        private readonly IInputService? _previous;

        private TestInputScope()
        {
            Services.TryGet<IInputService>(out var previous);
            _previous = previous;
            Service = new InputService();
            Services.Register<IInputService>(Service);
        }

        public InputService Service { get; }

        public static TestInputScope Push() => new();

        public void Dispose()
        {
            Service.Dispose();
            if (_previous != null)
                Services.Register(_previous);
        }
    }
}
