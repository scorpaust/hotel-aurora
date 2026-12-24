#nullable enable

using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace Aurora.Narrative
{
    /// <summary>A sound of a cutscene (F4-04): once from its start, or looping for the length of the clip, faded by its eases.</summary>
    public sealed class CutsceneSoundClip : PlayableAsset, ITimelineClipAsset
    {
        public AudioClip? Sound;
        [Range(0f, 1f)] public float Volume = 1f;
        public bool Loop;

        public ClipCaps clipCaps => ClipCaps.Blending;

        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner) => Playable.Create(graph);
    }
}
