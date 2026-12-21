#nullable enable

namespace Aurora.Core
{
    /// <summary>How much an enemy knows about Tomás (F3-01). Ordered: a later state knows more.</summary>
    public enum AwarenessState
    {
        Idle,
        Suspicious,
        Searching,
        Alert
    }
}
