#nullable enable

using Aurora.Core;
using UnityEngine;

namespace Aurora.Gameplay
{
    /// <summary>
    /// Adds an item to the inventory (IInventoryService, F1-05) and records a WorldFlag so it
    /// doesn't come back — F1-03 spec item 6. If the inventory refuses it (tool slots full),
    /// the object stays in the world so the player can come back for it.
    ///
    /// F1-06: the flag is what decides whether it is still lying there, so loading a save hides
    /// what was already picked up — and brings back what wasn't yet in an older save. It stays
    /// active (only its colliders and renderers switch) so it can keep listening to the flag.
    /// </summary>
    public sealed class PickUp : MonoBehaviour, IInteractable
    {
        [SerializeField] private string _verbKey = "interact.pickup";
        [SerializeField] private ItemDefinition? _item;
        [SerializeField] private string _flagKey = string.Empty;
        [SerializeField] private int _priority;

        private WorldFlagBinding? _binding;
        private Collider2D[] _colliders = System.Array.Empty<Collider2D>();
        private Renderer[] _renderers = System.Array.Empty<Renderer>();

        public string VerbKey => _verbKey;
        public InteractionKind Kind => InteractionKind.Press;
        public float HoldDuration => 0f;
        public int Priority => _priority;
        public ItemDefinition? Item => _item;
        public bool IsCollected { get; private set; }

        private void Awake()
        {
            _colliders = GetComponentsInChildren<Collider2D>(true);
            _renderers = GetComponentsInChildren<Renderer>(true);
            _binding = new WorldFlagBinding(() => _flagKey, value => SetCollected(value != 0));
        }

        private void Update()
        {
            if (_binding == null || _binding.IsBound)
                return;
            _binding.TryBind();
        }

        private void OnDestroy() => _binding?.Unbind();

        public bool CanInteract(InteractionContext context) => _item != null && !IsCollected;

        public void Interact(InteractionContext context)
        {
            if (_item == null || IsCollected)
                return;

            if (Services.TryGet<IInventoryService>(out var inventory) && !inventory.AddItem(_item))
                return;

            if (!string.IsNullOrEmpty(_flagKey) && Services.TryGet<IWorldFlagsService>(out var flags))
            {
                flags.SetFlag(_flagKey, 1);
                SetCollected(true);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }

        private void SetCollected(bool collected)
        {
            IsCollected = collected;
            foreach (var c in _colliders)
                c.enabled = !collected;
            foreach (var r in _renderers)
                r.enabled = !collected;
        }

        /// <summary>Editor tooling and tests only.</summary>
        public void Configure(ItemDefinition item, string flagKey)
        {
            _item = item;
            _flagKey = flagKey;
        }
    }
}
