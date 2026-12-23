#nullable enable

using System.Collections.Generic;
using Aurora.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Aurora.UI
{
    /// <summary>
    /// The backpack overlay (F1-05 spec item 7, uispec.md §3.5): pauses the game, shows the
    /// tool slots and the key-item pouch as one navigable grid, the selected item's
    /// description, and equips tools on Submit. Back/Cancel (or Backpack again) closes it.
    ///
    /// Navigation is driven by the project's own UI action map through IInputService rather
    /// than UI Toolkit's focus system, so it follows the input contexts exactly like the rest
    /// of the game (and cells are never focusable, so nothing double-moves). Text comes from the
    /// String Tables through UiText; the UXML labels carry their key as text.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class BackpackScreen : UIScreen
    {
        private const int Columns = 3;
        private const string HiddenClass = "backpack--hidden";
        private const string CellClass = "backpack__cell";
        private const string EmptyClass = "backpack__cell--empty";
        private const string SelectedClass = "backpack__cell--selected";
        private const string EquippedClass = "backpack__cell--equipped";
        private const string EquipActiveClass = "backpack__equip--active";

        private readonly DirectionEdgeDetector _navigateEdge = new();
        private readonly List<VisualElement> _cells = new();
        private readonly List<ItemDefinition?> _cellItems = new();
        private readonly List<Label?> _badges = new();

        private VisualElement _container = null!;
        private VisualElement _toolGrid = null!;
        private VisualElement _pouchGrid = null!;
        private Label _itemName = null!;
        private Label _itemDescription = null!;
        private Label _equipHint = null!;
        private Label _footer = null!;
        private int _drawnPrompts = -1;

        private IInputService? _input;
        private IGameStateService? _gameState;
        private IInventoryService? _inventory;
        private int _selected;

        /// <summary>The one backpack, so the guest book can turn back to it.</summary>
        public static BackpackScreen? Current { get; private set; }

        public int SelectedIndex => _selected;
        public ItemDefinition? SelectedItem => _selected >= 0 && _selected < _cellItems.Count ? _cellItems[_selected] : null;

        private void OnEnable()
        {
            Current = this;
            var root = GetComponent<UIDocument>().rootVisualElement;
            root.pickingMode = PickingMode.Ignore;
            root.style.flexGrow = 1;

            _container = root.Q<VisualElement>("backpack");
            _toolGrid = root.Q<VisualElement>("tool-grid");
            _pouchGrid = root.Q<VisualElement>("pouch-grid");
            _itemName = root.Q<Label>("item-name");
            _itemDescription = root.Q<Label>("item-description");
            _equipHint = root.Q<Label>("equip-hint");
            _footer = root.Q<Label>("footer");

            // Remember each static label's key (its UXML text) so it can be (re)translated.
            root.Query<Label>().ForEach(label => label.userData ??= label.text);
            UiText.Loaded += OnTextsChanged;
            UiText.Preload();
            ApplyVisibility();
        }

        private void OnDisable()
        {
            UiText.Loaded -= OnTextsChanged;
            if (_inventory != null)
                _inventory.ToolEquipped -= OnToolEquipped;
            Hide();
            if (Current == this)
                Current = null;
        }

        private void Update()
        {
            if (!TryResolveServices())
                return;

            var input = _input!;
            if (!IsVisible)
            {
                if (_gameState!.CurrentState == GameState.Playing && Time.frameCount != UIRouter.Current.ChangedFrame && input.Gameplay.Backpack.WasPressedThisFrame())
                    Show();
                return;
            }

            if (_drawnPrompts != InputPrompts.Version)
                RefreshCellStates();

            // The press that opened the backpack must not also close it.
            if (!ReadsInput)
                return;

            if (input.UI.Back.WasPressedThisFrame() || input.UI.Cancel.WasPressedThisFrame() ||
                input.Gameplay.Backpack.WasPressedThisFrame() && !input.UI.Submit.WasPressedThisFrame())
            {
                Hide();
                return;
            }

            // F2-03: the guest book follows the backpack, so a gamepad needs no button of its own for it.
            if (input.UI.TabRight.WasPressedThisFrame() && GuestBookScreen.Current is { } book)
            {
                Hide();
                book.Show();
                return;
            }

            var direction = _navigateEdge.Update(input.UI.Navigate.ReadValue<Vector2>());
            if (direction != CardinalDirection.None)
                Select(GridNavigator.Move(_selected, direction, Columns, _cells.Count));

            if (input.UI.Submit.WasPressedThisFrame())
                EquipSelected();
        }

        private bool TryResolveServices()
        {
            if (_input == null && Services.TryGet<IInputService>(out var input))
                _input = input;
            if (_gameState == null && Services.TryGet<IGameStateService>(out var gameState))
                _gameState = gameState;
            if (_inventory == null && Services.TryGet<IInventoryService>(out var inventory))
            {
                _inventory = inventory;
                _inventory.ToolEquipped += OnToolEquipped;
            }

            return _input != null && _gameState != null && _inventory != null;
        }

        protected override bool OnShowing()
        {
            if (_gameState == null || _inventory == null)
                return false;

            _navigateEdge.Reset();
            Rebuild();
            return true;
        }

        protected override void OnShown() => ApplyVisibility();

        protected override void OnHidden() => ApplyVisibility();

        public override void FocusFirst()
        {
            var activeIndex = -1;
            if (_inventory?.ActiveTool != null)
            {
                for (var i = 0; i < _cellItems.Count; i++)
                {
                    if (_cellItems[i] != null && _cellItems[i]!.Id == _inventory.ActiveTool.Id)
                        activeIndex = i;
                }
            }

            Select(activeIndex >= 0 ? activeIndex : 0);
        }

        private void ApplyVisibility()
        {
            if (_container == null)
                return;

            _container.EnableInClassList(HiddenClass, !IsVisible);
            _container.pickingMode = IsVisible ? PickingMode.Position : PickingMode.Ignore;
        }

        /// <summary>Built once per opening (never per frame): fixed tool slots, then the pouch.</summary>
        private void Rebuild()
        {
            _toolGrid.Clear();
            _pouchGrid.Clear();
            _cells.Clear();
            _cellItems.Clear();
            _badges.Clear();

            _container.Query<Label>().ForEach(label =>
            {
                if (label.userData is string key && !string.IsNullOrEmpty(key))
                    label.text = UiText.Get(key);
            });

            var inventory = _inventory!;
            for (var i = 0; i < inventory.MaxTools; i++)
                AddCell(_toolGrid, i < inventory.Tools.Count ? inventory.Tools[i] : null);

            foreach (var keyItem in inventory.KeyItems)
                AddCell(_pouchGrid, keyItem);

            RefreshCellStates();
        }

        private void AddCell(VisualElement grid, ItemDefinition? item)
        {
            var index = _cells.Count;
            var cell = new VisualElement { focusable = false };
            cell.AddToClassList(CellClass);
            Label? badge = null;

            if (item == null)
            {
                cell.AddToClassList(EmptyClass);
            }
            else
            {
                if (item.IsTool)
                {
                    badge = new Label(UiText.Get("ui.backpack.equipped")) { pickingMode = PickingMode.Ignore };
                    badge.AddToClassList("backpack__cell-badge");
                    cell.Add(badge);
                }

                if (item.Icon != null)
                {
                    var icon = new VisualElement();
                    icon.AddToClassList("backpack__cell-icon");
                    icon.style.backgroundImage = new StyleBackground(item.Icon);
                    cell.Add(icon);
                }

                var label = new Label(UiText.Get(item.NameKey));
                label.AddToClassList("backpack__cell-label");
                cell.Add(label);
            }

            // Mouse is a convenience on top of keyboard/gamepad: click selects and equips.
            cell.RegisterCallback<ClickEvent>(_ =>
            {
                Select(index);
                EquipSelected();
            });

            grid.Add(cell);
            _cells.Add(cell);
            _cellItems.Add(item);
            _badges.Add(badge);
        }

        private void Select(int index)
        {
            if (_cells.Count == 0)
                return;

            _selected = Mathf.Clamp(index, 0, _cells.Count - 1);
            RefreshCellStates();
        }

        private void OnTextsChanged()
        {
            if (IsVisible)
                Rebuild();
        }

        private void EquipSelected()
        {
            var item = SelectedItem;
            if (item != null && item.IsTool)
                _inventory?.Equip(item);
        }

        private void OnToolEquipped(ItemDefinition? tool)
        {
            if (IsVisible)
                RefreshCellStates();
        }

        private void RefreshCellStates()
        {
            _drawnPrompts = InputPrompts.Version;
            _footer.text = UiText.Format("ui.backpack.back", InputPrompts.MenuBack);
            var activeId = _inventory?.ActiveTool?.Id;
            for (var i = 0; i < _cells.Count; i++)
            {
                _cells[i].EnableInClassList(SelectedClass, i == _selected);
                var equipped = _cellItems[i] != null && _cellItems[i]!.Id == activeId;
                _cells[i].EnableInClassList(EquippedClass, equipped);
                if (_badges[i] != null)
                    _badges[i]!.style.display = equipped ? DisplayStyle.Flex : DisplayStyle.None;
            }

            var item = SelectedItem;
            _itemName.text = item != null ? UiText.Get(item.NameKey) : string.Empty;
            _itemDescription.text = item != null ? UiText.Get(item.DescriptionKey) : string.Empty;

            // Tools always show their state: "Equipar (Enter)" or, once in hand, "Na mão".
            var isTool = item != null && item.IsTool;
            var inHand = isTool && item!.Id == activeId;
            _equipHint.style.display = isTool ? DisplayStyle.Flex : DisplayStyle.None;
            _equipHint.text = inHand ? UiText.Get("ui.backpack.equipped") : UiText.Format("ui.backpack.equip", InputPrompts.MenuConfirm);
            _equipHint.EnableInClassList(EquipActiveClass, inHand);
        }

        /// <summary>Tests only: open/close without going through the Backpack action.</summary>
        public void ShowForTests()
        {
            TryResolveServices();
            Show();
        }
    }
}
