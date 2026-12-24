#nullable enable

using UnityEngine.Timeline;

namespace Aurora.Narrative
{
    /// <summary>Lines on screen; read by CutscenePlayer, which knows the time (F4-04).</summary>
    [TrackClipType(typeof(CutsceneSubtitleClip))]
    public sealed class CutsceneSubtitleTrack : TrackAsset
    {
    }
}
