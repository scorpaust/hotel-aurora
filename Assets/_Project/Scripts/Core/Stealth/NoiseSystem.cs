#nullable enable

using System.Collections.Generic;
using UnityEngine;

namespace Aurora.Core
{
    /// <summary>
    /// Carries noises to the enemies within reach (F3-01). Pure and allocation-free per noise;
    /// registered as a service by GameBootstrap. Each listener decides about walls (a wall in the
    /// way halves the reach).
    /// </summary>
    public sealed class NoiseSystem
    {
        private readonly List<INoiseListener> _listeners = new();

        public int ListenerCount => _listeners.Count;

        public void Register(INoiseListener listener)
        {
            if (!_listeners.Contains(listener))
                _listeners.Add(listener);
        }

        public void Unregister(INoiseListener listener) => _listeners.Remove(listener);

        public void Emit(in Noise noise)
        {
            for (var i = 0; i < _listeners.Count; i++)
            {
                var listener = _listeners[i];
                if ((listener.ListeningPosition - noise.Position).sqrMagnitude <= noise.Radius * noise.Radius)
                    listener.Hear(noise);
            }
        }

        /// <summary>Distance from <paramref name="position"/> to the nearest listener (infinity if none).</summary>
        public float NearestListenerDistance(Vector2 position)
        {
            var best = float.PositiveInfinity;
            for (var i = 0; i < _listeners.Count; i++)
                best = Mathf.Min(best, (_listeners[i].ListeningPosition - position).magnitude);
            return best;
        }
    }
}
