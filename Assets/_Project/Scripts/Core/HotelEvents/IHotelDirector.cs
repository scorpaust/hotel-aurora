#nullable enable

namespace Aurora.Core
{
    /// <summary>The living hotel's director as the rest of the game sees it (F3-03): the dev menu forces events.</summary>
    public interface IHotelDirector
    {
        float Tension { get; }

        /// <summary>Dev only: fires (or arms) the first event of this kind in Tomás's room, ignoring the tension.</summary>
        bool Force(HotelEventKind kind);

        /// <summary>A scripted event happened: it counts for the cooldowns, so the director never stacks another on it.</summary>
        void RecordScripted(HotelEventKind kind, HotelEventTuning tuning);

        /// <summary>A restart after being caught: low tension and a quiet moment.</summary>
        void Restarted();
    }
}
