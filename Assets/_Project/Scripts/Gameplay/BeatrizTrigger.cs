#nullable enable

using Aurora.Core;
using UnityEngine;

namespace Aurora.Gameplay
{
    /// <summary>
    /// Beatriz comments when Tomás walks in here. Unlike AmbientLineTrigger it goes through
    /// her, so jokes stay unsaid during a chase or once she is fading — and can still be said later.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class BeatrizTrigger : MonoBehaviour
    {
        [SerializeField] private string _lineKey = string.Empty;

        [Tooltip("Set once the line is said: heard once per save. Empty = every visit.")]
        [SerializeField] private string _onceFlagKey = string.Empty;

        [Tooltip("A shouted warning: allowed during chases, and goes before anything else.")]
        [SerializeField] private bool _isWarning;

        public void Configure(string lineKey, string onceFlagKey, bool isWarning = false)
        {
            _lineKey = lineKey;
            _onceFlagKey = onceFlagKey;
            _isWarning = isWarning;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            var beatriz = BeatrizController.Current;
            if (beatriz == null || other.GetComponentInParent<PlayerController>() == null)
                return;

            var hasFlag = !string.IsNullOrEmpty(_onceFlagKey);
            IWorldFlagsService? flags = null;
            if (hasFlag && Services.TryGet<IWorldFlagsService>(out var service))
                flags = service;

            if (flags != null && flags.GetFlag(_onceFlagKey) > 0)
                return;

            if (beatriz.Say(_lineKey, _isWarning))
                flags?.SetFlag(_onceFlagKey, 1);
        }
    }
}
