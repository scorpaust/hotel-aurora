#nullable enable

using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace Aurora.Narrative
{
    /// <summary>A line at the bottom of the screen for as long as the clip lasts (F4-04). Drawn by CutscenePanel.</summary>
    public sealed class CutsceneSubtitleClip : PlayableAsset, ITimelineClipAsset
    {
        [Tooltip("Key in the String Tables, never the text itself.")]
        public string LineKey = string.Empty;

        [Tooltip("Who says it (SpeakerDefinition id). Empty = nobody in particular, no name shown.")]
        public string SpeakerId = string.Empty;

        public ClipCaps clipCaps => ClipCaps.Blending;

        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner) => Playable.Create(graph);
    }
}
