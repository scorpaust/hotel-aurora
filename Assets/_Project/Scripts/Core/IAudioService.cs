#nullable enable

namespace Aurora.Core
{
    /// <summary>
    /// What the rest of the game tells the sound (F4-03). Tension and the game state are read from
    /// their own services; these are the things only their owners know.
    /// </summary>
    public interface IAudioService
    {
        /// <summary>The main menu is showing (after the splash: a browser allows no sound before that press).</summary>
        bool MenuOpen { get; set; }

        /// <summary>Tomás is inside a hiding spot: the world is muffled.</summary>
        bool Hidden { get; set; }

        /// <summary>A memory of the past is playing.</summary>
        bool InMemory { get; set; }

        /// <summary>A confrontation is going on: its theme replaces everything else, chases included.</summary>
        bool BossFight { get; set; }
    }
}
