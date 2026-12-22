#nullable enable

using Aurora.Core;
using UnityEngine;

namespace Aurora.Hotel
{
    /// <summary>The button panel inside the frightened lift (F3-03): calls for a floor; it refuses.</summary>
    public sealed class LiftPanel : MonoBehaviour, IInteractable
    {
        [SerializeField] private FearfulLiftEvent? _lift;

        public string VerbKey => "interact.lift.call";
        public InteractionKind Kind => InteractionKind.Press;
        public float HoldDuration => 0f;
        public int Priority => 2;

        public bool CanInteract(InteractionContext context) => _lift != null && !_lift.IsBusy && !_lift.IsHarmlessRunning;

        public void Interact(InteractionContext context) => _lift?.Ride();

        /// <summary>Editor tooling only.</summary>
        public void Configure(FearfulLiftEvent lift) => _lift = lift;
    }
}
