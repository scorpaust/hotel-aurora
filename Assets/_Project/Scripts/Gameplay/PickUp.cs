#nullable enable

using Aurora.Core;
using UnityEngine;

namespace Aurora.Gameplay
{
    /// <summary>
    /// Adds an item to the inventory (IInventoryService, F1-05) and records a WorldFlag so it
    /// doesn't come back — F1-03 spec item 6. If the inventory refuses it (tool slots full),
    /// the object stays in the world so the player can come back for it.
    /// </summary>
    public sealed class PickUp : MonoBehaviour, IInteractable
    {
        [SerializeField] private string _verbKey = "interact.pickup";
        [SerializeField] private ItemDefinition? _item;
        [SerializeField] private string _flagKey = string.Empty;
        [SerializeField] private int _priority;

        public string VerbKey => _verbKey;
        public InteractionKind Kind => InteractionKind.Press;
        public float HoldDuration => 0f;
        public int Priority => _priority;
        public ItemDefinition? Item => _item;

        public bool CanInteract(InteractionContext context) => _item != null;

        public void Interact(InteractionContext context)
        {
            if (_item == null)
                return;

            if (Services.TryGet<IInventoryService>(out var inventory) && !inventory.AddItem(_item))
                return;

            if (!string.IsNullOrEmpty(_flagKey) && Services.TryGet<IWorldFlagsService>(out var flags))
                flags.SetFlag(_flagKey, 1);

            gameObject.SetActive(false);
        }

        /// <summary>Editor tooling and tests only.</summary>
        public void Configure(ItemDefinition item, string flagKey)
        {
            _item = item;
            _flagKey = flagKey;
        }
    }
}
