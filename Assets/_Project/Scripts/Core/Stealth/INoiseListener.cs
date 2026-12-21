#nullable enable

using UnityEngine;

namespace Aurora.Core
{
    /// <summary>Something that hears (F3-01): an enemy.</summary>
    public interface INoiseListener
    {
        Vector2 ListeningPosition { get; }
        void Hear(in Noise noise);
    }
}
