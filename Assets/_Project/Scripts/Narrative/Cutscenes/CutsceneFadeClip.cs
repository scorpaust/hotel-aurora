#nullable enable

using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace Aurora.Narrative
{
    /// <summary>The screen in black (F4-04); the ease-in and ease-out of the clip are the fades.</summary>
    public sealed class CutsceneFadeClip : PlayableAsset, ITimelineClipAsset
    {
        public ClipCaps clipCaps => ClipCaps.Blending;

        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner) => Playable.Create(graph);
    }
}
