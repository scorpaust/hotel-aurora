#nullable enable

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Playables;

namespace Aurora.Narrative
{
    /// <summary>
    /// Where a cutscene happens (F4-04): the director with its bindings, and the set (camera, scenery, actors),
    /// which exists only while the scene plays. The set's camera takes over by having the highest depth.
    /// </summary>
    [RequireComponent(typeof(PlayableDirector))]
    public sealed class CutsceneStage : MonoBehaviour
    {
        private static readonly List<CutsceneStage> Instances = new();

        [SerializeField] private CutsceneDefinition? _definition;
        [SerializeField] private GameObject? _set;

        [Tooltip("Once control is back, watched or skipped. What needs the game in Playing (a conversation, a chase, a change of room) goes here: a signal comes too early for it.")]
        [SerializeField] private UnityEvent _onEnded = new();

        public static IReadOnlyList<CutsceneStage> All => Instances;

        public CutsceneDefinition? Definition => _definition;
        public PlayableDirector Director { get; private set; } = null!;
        public UnityEvent OnEnded => _onEnded;

        private void Awake()
        {
            Director = GetComponent<PlayableDirector>();
            Director.playOnAwake = false;
            ShowSet(false);
        }

        private void OnEnable() => Instances.Add(this);

        private void OnDisable() => Instances.Remove(this);

        /// <summary>By id, not by reference: in a build the scene has its own copy of the asset (codespec.md §5.3).</summary>
        public static CutsceneStage? Find(string id)
        {
            foreach (var stage in Instances)
            {
                if (stage._definition != null && stage._definition.Id == id)
                    return stage;
            }

            return null;
        }

        public void ShowSet(bool shown)
        {
            if (_set != null)
                _set.SetActive(shown);
        }

        public void RaiseEnded() => _onEnded.Invoke();

        /// <summary>Editor tooling and tests only.</summary>
        public void Configure(CutsceneDefinition definition, GameObject? set)
        {
            _definition = definition;
            _set = set;
        }
    }
}
