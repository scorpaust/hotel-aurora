#nullable enable

using Aurora.Core;
using UnityEngine;

namespace Aurora.Hotel
{
    /// <summary>IRoomLocator over the loaded Rooms. Registered by RoomTransitionController.</summary>
    public sealed class RoomLocator : IRoomLocator
    {
        public string FindRoomId(Vector2 point) => Room.FindAt(point)?.Id ?? string.Empty;
    }
}
