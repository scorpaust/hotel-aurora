#nullable enable

using UnityEngine;

namespace Aurora.Core
{
    /// <summary>Tells which room a point is in, so Aurora.Gameplay can ask without referencing Aurora.Hotel.</summary>
    public interface IRoomLocator
    {
        /// <summary>The room's id, or an empty string outside every room.</summary>
        string FindRoomId(Vector2 point);
    }
}
