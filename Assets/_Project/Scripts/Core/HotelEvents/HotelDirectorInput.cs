namespace Aurora.Core
{
    /// <summary>What the director sees each tick (F3-03). Gathered by the HotelDirector component.</summary>
    public struct HotelDirectorInput
    {
        /// <summary>The game is in Playing, with no memory scene: anything may happen.</summary>
        public bool CanFire;

        /// <summary>Nothing dangerous now: hidden, in a Mechanism, an enemy suspicious nearby.</summary>
        public bool DangerBlocked;

        /// <summary>Beatriz's bubbles have been quiet for a while: sounds may play.</summary>
        public bool BubblesQuiet;

        public bool Hidden;

        /// <summary>The lantern is focused and revealing the past.</summary>
        public bool RevealingPast;

        /// <summary>A calm room: tension never goes past 0.3.</summary>
        public bool CalmRoom;
    }
}
