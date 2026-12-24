#nullable enable

using UnityEngine.Timeline;

namespace Aurora.Narrative
{
    /// <summary>Fades to and from black; read by CutscenePlayer (F4-04).</summary>
    [TrackClipType(typeof(CutsceneFadeClip))]
    public sealed class CutsceneFadeTrack : TrackAsset
    {
    }
}
