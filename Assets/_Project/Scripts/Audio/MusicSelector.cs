#nullable enable

using Aurora.Core;
using UnityEngine;

namespace Aurora.Audio
{
    /// <summary>Which music plays now, and how much of the tension layer (F4-03). Pure.</summary>
    public static class MusicSelector
    {
        /// <summary>The tension layer starts here and is complete at FullTension (HotelDirector.Tension, 0–1).</summary>
        public const float FirstTension = 0.25f;
        public const float FullTension = 0.8f;

        public static MusicTrack Next(MusicTrack current, GameState state, bool menuOpen, bool inMemory, bool bossFight)
        {
            switch (state)
            {
                case GameState.Boot:
                case GameState.GameOver: // being caught is silence; the restart brings the music back
                    return MusicTrack.None;
                case GameState.MainMenu:
                    return menuOpen ? MusicTrack.Menu : MusicTrack.None;
            }

            if (bossFight)
                return MusicTrack.Boss;
            if (inMemory)
                return MusicTrack.Memory;
            if (state == GameState.Cutscene) // it brings its own sound (F4-04)
                return MusicTrack.None;
            if (state == GameState.Chase)
                return MusicTrack.Chase;

            // Pause, doors and dialogue hold what was playing: a door in a chase must not cut its music.
            return state != GameState.Playing && current == MusicTrack.Chase ? MusicTrack.Chase : MusicTrack.Room;
        }

        public static float TensionLayer(MusicTrack track, float tension) =>
            track == MusicTrack.Room ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(FirstTension, FullTension, tension)) : 0f;
    }
}
