#nullable enable

using System.Threading;
using UnityEngine;

namespace Aurora.Core
{
    public interface IRoomTransitionService
    {
        bool IsTransitioning { get; }

        Awaitable RequestTransitionAsync(RoomTransitionRequest request, CancellationToken cancellationToken = default);

        /// <summary>
        /// F3-02: puts Tomás at a point in whichever room holds it, at once — no fade, no state change
        /// (a chase restarting behind its own dark screen). Same scene only. False if no room holds it.
        /// </summary>
        bool PlaceInstantly(Vector2 position);
    }
}
