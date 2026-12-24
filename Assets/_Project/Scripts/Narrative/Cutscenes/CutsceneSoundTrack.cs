#nullable enable

using UnityEngine;
using UnityEngine.Timeline;

namespace Aurora.Narrative
{
    /// <summary>
    /// The sound of a cutscene (F4-04), played by CutscenePlayer on the AudioSource bound to it. Not Timeline's own
    /// audio track: that one has a history of falling silent in browsers. One looping sound at a time per track.
    /// </summary>
    [TrackClipType(typeof(CutsceneSoundClip))]
    [TrackBindingType(typeof(AudioSource))]
    public sealed class CutsceneSoundTrack : TrackAsset
    {
    }
}
