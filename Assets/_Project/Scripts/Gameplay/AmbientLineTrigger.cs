#nullable enable

using Aurora.Core;
using Aurora.Narrative;
using UnityEngine;

namespace Aurora.Gameplay
{
    /// <summary>Walking into this area makes someone say a line without stopping the game.</summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class AmbientLineTrigger : MonoBehaviour
    {
        [SerializeField] private AmbientLine _line = new(string.Empty, string.Empty);

        [Tooltip("Set once the line is said, so it is only heard once per save. Empty = every visit.")]
        [SerializeField] private string _onceFlagKey = string.Empty;

        public void Configure(AmbientLine line, string onceFlagKey = "")
        {
            _line = line;
            _onceFlagKey = onceFlagKey;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponentInParent<PlayerController>() == null || !Services.TryGet<AmbientLineQueue>(out var queue))
                return;

            if (!string.IsNullOrEmpty(_onceFlagKey) && Services.TryGet<IWorldFlagsService>(out var flags))
            {
                if (flags.GetFlag(_onceFlagKey) > 0)
                    return;
                flags.SetFlag(_onceFlagKey, 1);
            }

            queue.Enqueue(_line);
        }
    }
}
