#nullable enable

using System;
using System.Collections.Generic;

namespace Aurora.Core
{
    /// <summary>
    /// Pure inventory logic (F1-05 spec item 2): no MonoBehaviour, no Unity lifecycle, so it
    /// is covered by EditMode tests. Items are compared by Id, never by asset reference, so a
    /// save restored from Ids (F1-06) behaves exactly like one built by picking things up.
    /// </summary>
    public sealed class Inventory : IInventoryService
    {
        public const int DefaultMaxTools = 6;

        private readonly List<ItemDefinition> _tools = new();
        private readonly List<ItemDefinition> _keyItems = new();

        public Inventory(int maxTools = DefaultMaxTools)
        {
            if (maxTools < 1)
                throw new ArgumentOutOfRangeException(nameof(maxTools));
            MaxTools = maxTools;
        }

        public int MaxTools { get; }
        public IReadOnlyList<ItemDefinition> Tools => _tools;
        public IReadOnlyList<ItemDefinition> KeyItems => _keyItems;
        public ItemDefinition? ActiveTool { get; private set; }

        public event Action<ItemDefinition>? ItemAdded;
        public event Action<ItemDefinition?>? ToolEquipped;

        public bool AddItem(ItemDefinition item)
        {
            if (item == null)
                throw new ArgumentNullException(nameof(item));

            if (Has(item.Id))
                return false;

            if (item.IsTool)
            {
                if (_tools.Count >= MaxTools)
                    return false;
                _tools.Add(item);
            }
            else
            {
                _keyItems.Add(item);
            }

            ItemAdded?.Invoke(item);

            // The first tool picked up is equipped straight away — nothing to choose between yet.
            if (item.IsTool && ActiveTool == null)
                SetActive(item);

            return true;
        }

        public bool Has(string itemId)
        {
            return IndexOf(_tools, itemId) >= 0 || IndexOf(_keyItems, itemId) >= 0;
        }

        public bool Equip(ItemDefinition tool)
        {
            if (tool == null || IndexOf(_tools, tool.Id) < 0)
                return false;

            if (ActiveTool != null && ActiveTool.Id == tool.Id)
                return true;

            SetActive(tool);
            return true;
        }

        public void Clear()
        {
            var hadActive = ActiveTool != null;
            _tools.Clear();
            _keyItems.Clear();
            ActiveTool = null;
            if (hadActive)
                ToolEquipped?.Invoke(null);
        }

        public void CycleTool(int direction)
        {
            if (direction == 0 || _tools.Count == 0)
                return;

            var current = ActiveTool != null ? IndexOf(_tools, ActiveTool.Id) : -1;
            if (current < 0)
            {
                SetActive(_tools[0]);
                return;
            }

            if (_tools.Count == 1)
                return;

            var step = direction > 0 ? 1 : -1;
            var next = (current + step + _tools.Count) % _tools.Count;
            SetActive(_tools[next]);
        }

        private void SetActive(ItemDefinition tool)
        {
            ActiveTool = tool;
            ToolEquipped?.Invoke(tool);
        }

        private static int IndexOf(List<ItemDefinition> list, string itemId)
        {
            for (var i = 0; i < list.Count; i++)
            {
                if (list[i].Id == itemId)
                    return i;
            }

            return -1;
        }
    }
}
