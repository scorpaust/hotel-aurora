#nullable enable

using System;
using System.Collections.Generic;

namespace Aurora.Core
{
    /// <summary>
    /// Tools (max <see cref="MaxTools"/>) + key items (unlimited) and the active tool
    /// (F1-05). Implemented by <see cref="Inventory"/>; F1-06 persists it by item Id.
    /// </summary>
    public interface IInventoryService
    {
        int MaxTools { get; }
        IReadOnlyList<ItemDefinition> Tools { get; }
        IReadOnlyList<ItemDefinition> KeyItems { get; }
        ItemDefinition? ActiveTool { get; }

        event Action<ItemDefinition>? ItemAdded;
        event Action<ItemDefinition?>? ToolEquipped;

        /// <summary>False if already owned or the tool slots are full.</summary>
        bool AddItem(ItemDefinition item);

        bool Has(string itemId);

        /// <summary>False if the item is not an owned tool.</summary>
        bool Equip(ItemDefinition tool);

        /// <summary>Empties everything (loading a save). Raises ToolEquipped(null) if a tool was active.</summary>
        void Clear();

        /// <summary>Moves the active tool forwards (direction &gt; 0) or backwards (&lt; 0), wrapping around.</summary>
        void CycleTool(int direction);
    }
}
