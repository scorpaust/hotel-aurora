#nullable enable

using System.Collections.Generic;
using Aurora.Narrative;
using UnityEngine;

namespace Aurora.Gameplay
{
    /// <summary>A point of interest Beatriz can show when called (F2-02). It never solves anything by itself.</summary>
    public sealed class HintPoint : MonoBehaviour
    {
        private static readonly List<HintPoint> Registry = new();

        [SerializeField] private int _priority;
        [SerializeField] private string _lineKey = string.Empty;

        [Tooltip("Said from the third call in the same room on. Empty = always the normal line.")]
        [SerializeField] private string _explicitLineKey = string.Empty;

        [Tooltip("All must hold for this hint to make sense, e.g. the panel's flag is still 0.")]
        [SerializeField] private List<DialogueCondition> _conditions = new();

        public static IReadOnlyList<HintPoint> All => Registry;

        public int Priority => _priority;
        public IReadOnlyList<DialogueCondition> Conditions => _conditions;

        public string GetLineKey(bool isExplicit) =>
            isExplicit && !string.IsNullOrEmpty(_explicitLineKey) ? _explicitLineKey : _lineKey;

        public void Configure(int priority, string lineKey, string explicitLineKey, params DialogueCondition[] conditions)
        {
            _priority = priority;
            _lineKey = lineKey;
            _explicitLineKey = explicitLineKey;
            _conditions = new List<DialogueCondition>(conditions);
        }

        private void OnEnable() => Registry.Add(this);
        private void OnDisable() => Registry.Remove(this);

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.white;
            Gizmos.DrawWireSphere(transform.position, 0.15f);
        }

        // Domain reload is disabled in this project: statics survive between Play sessions.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Registry.Clear();
    }
}
