#nullable enable

using System.Collections.Generic;
using UnityEngine;

namespace Aurora.Core
{
    /// <summary>
    /// Every ItemDefinition that can end up in a save, so a save written as item ids can be
    /// turned back into items (codespec.md §5.4: saves never store asset references).
    /// </summary>
    [CreateAssetMenu(menuName = "Aurora/Content/Item Catalog", fileName = "SO_ItemCatalog")]
    public sealed class ItemCatalog : ScriptableObject
    {
        [SerializeField] private List<ItemDefinition> _items = new();

        public IReadOnlyList<ItemDefinition> Items => _items;

        public bool TryGet(string id, out ItemDefinition item)
        {
            foreach (var candidate in _items)
            {
                if (candidate != null && candidate.Id == id)
                {
                    item = candidate;
                    return true;
                }
            }

            item = null!;
            return false;
        }

        /// <summary>Editor tooling and tests only.</summary>
        public void SetItems(IEnumerable<ItemDefinition> items)
        {
            _items = new List<ItemDefinition>(items);
        }
    }
}
