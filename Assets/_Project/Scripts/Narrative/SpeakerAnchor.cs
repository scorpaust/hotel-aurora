#nullable enable

using System.Collections.Generic;
using UnityEngine;

namespace Aurora.Narrative
{
    /// <summary>Where a speaker's balloon hangs in the world (above the head). Registered by speaker id, like Room.</summary>
    public sealed class SpeakerAnchor : MonoBehaviour
    {
        private static readonly Dictionary<string, SpeakerAnchor> Registry = new();

        [SerializeField] private string _speakerId = string.Empty;
        [SerializeField] private Vector2 _offset = new(0f, 1f);

        public string SpeakerId => _speakerId;
        public Vector3 WorldPosition => transform.position + (Vector3)_offset;

        public static bool TryGet(string speakerId, out SpeakerAnchor anchor) => Registry.TryGetValue(speakerId, out anchor);

        public void Configure(string speakerId, Vector2 offset)
        {
            Unregister();
            _speakerId = speakerId;
            _offset = offset;
            if (isActiveAndEnabled)
                Register();
        }

        private void OnEnable() => Register();
        private void OnDisable() => Unregister();

        private void Register()
        {
            if (!string.IsNullOrEmpty(_speakerId))
                Registry[_speakerId] = this;
        }

        private void Unregister()
        {
            if (Registry.TryGetValue(_speakerId, out var current) && current == this)
                Registry.Remove(_speakerId);
        }

        // Domain reload is disabled in this project: statics survive between Play sessions.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Registry.Clear();
    }
}
