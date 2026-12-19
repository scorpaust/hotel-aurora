#nullable enable

using UnityEngine;

namespace Aurora.Core
{
    /// <summary>What the hotel plan needs from a room, so the UI can draw RoomDefinitions without referencing Aurora.Hotel.</summary>
    public interface IPlanRoom
    {
        string Id { get; }
        string NameKey { get; }
        int Floor { get; }

        /// <summary>Position and size on the sheet, 0..1, origin top left. Zero size = not on the plan.</summary>
        Rect PlanRect { get; }
    }
}
