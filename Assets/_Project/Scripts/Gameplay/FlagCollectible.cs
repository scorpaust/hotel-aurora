#nullable enable

using Aurora.Core;
using UnityEngine;

namespace Aurora.Gameplay
{
    /// <summary>
    /// Something picked up once, whose world flag decides whether it is still there — so loading
    /// a save hides or brings it back, as PickUp does for items.
    /// </summary>
    public abstract class FlagCollectible : MonoBehaviour, IInteractable
    {
        [SerializeField] private string _verbKey = "interact.pickup";
        [SerializeField] private int _priority;

        private WorldFlagBinding? _binding;
        private Collider2D[] _colliders = System.Array.Empty<Collider2D>();
        private Renderer[] _renderers = System.Array.Empty<Renderer>();

        public string VerbKey => _verbKey;
        public InteractionKind Kind => InteractionKind.Press;
        public float HoldDuration => 0f;
        public int Priority => _priority;
        public bool IsCollected { get; private set; }

        protected abstract string FlagKey { get; }

        public bool CanInteract(InteractionContext context) => !IsCollected && !string.IsNullOrEmpty(FlagKey);

        public void Interact(InteractionContext context)
        {
            if (!IsCollected)
                Collect();
        }

        /// <summary>Must set the flag; that is what hides the object.</summary>
        protected abstract void Collect();

        private void Awake()
        {
            _colliders = GetComponentsInChildren<Collider2D>(true);
            _renderers = GetComponentsInChildren<Renderer>(true);
            _binding = new WorldFlagBinding(() => FlagKey, value => SetCollected(value != 0));
        }

        private void Update() => _binding?.TryBind();
        private void OnDestroy() => _binding?.Unbind();

        private void SetCollected(bool collected)
        {
            IsCollected = collected;
            foreach (var c in _colliders)
                c.enabled = !collected;
            foreach (var r in _renderers)
                r.enabled = !collected;
        }
    }
}
