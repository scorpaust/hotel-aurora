#nullable enable

using Aurora.Core;
using UnityEngine;
using UnityEngine.Timeline;

namespace Aurora.Narrative
{
    /// <summary>One cutscene (F4-04): its Timeline, and whether it plays only once per save.</summary>
    [CreateAssetMenu(menuName = "Aurora/Content/Cutscene Definition", fileName = "SO_NewCutscene")]
    public sealed class CutsceneDefinition : ScriptableObject, IContentDefinition
    {
        [SerializeField] private string _id = string.Empty;
        [SerializeField] private TimelineAsset? _timeline;

        [Tooltip("Never again in the same save once seen or skipped.")]
        [SerializeField] private bool _playsOnce = true;

        public string Id => _id;
        public TimelineAsset? Timeline => _timeline;
        public bool PlaysOnce => _playsOnce;
        public string SeenFlag => $"cutscene.{_id}.vista";

        public bool IsSpent(IWorldFlagsService flags) => _playsOnce && flags.GetFlag(SeenFlag) > 0;

        /// <summary>Editor tooling and tests only.</summary>
        public void Configure(string id, TimelineAsset? timeline, bool playsOnce)
        {
            _id = id;
            _timeline = timeline;
            _playsOnce = playsOnce;
        }
    }
}
