#nullable enable

using Aurora.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Aurora.UI
{
    /// <summary>
    /// Provisional F1-05 feedback: shows Tomás's comment (e.g. "Preciso de um alicate."), the
    /// item just picked up or the tool just equipped, for a couple of seconds. The real HUD (F1-11) and the thought
    /// balloon (F2) replace it. Text comes from the "Gameplay" String Table through UiText.
    /// Uses unscaled time so it still fades out if the game is paused meanwhile.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class ThoughtToastPanel : MonoBehaviour
    {
        private const string VisibleClass = "toast--visible";

        [SerializeField] private GameEventString? _thoughtEvent;
        [SerializeField] private StyleSheet? _styleSheet;
        [SerializeField] private float _duration = 2f;

        // F1-06: "Progresso guardado" for 1.5 s on each checkpoint (uispec.md §3.3).
        [SerializeField] private GameEvent? _checkpointEvent;
        [SerializeField] private float _checkpointDuration = 1.5f;

        private VisualElement _toast = null!;
        private Label _label = null!;
        private IInventoryService? _inventory;
        private float _remaining;

        // Keys of what is on screen, so it can be re-resolved if the String Table finishes
        // loading while the toast is visible (first frames after Boot).
        private string _prefixKey = string.Empty;
        private string _key = string.Empty;

        public string CurrentText => _label != null ? _label.text : string.Empty;
        public bool IsShowing => _remaining > 0f;

        private void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            root.pickingMode = PickingMode.Ignore;
            root.style.flexGrow = 1;
            if (_styleSheet != null)
                root.styleSheets.Add(_styleSheet);

            _toast = new VisualElement { pickingMode = PickingMode.Ignore };
            _toast.AddToClassList("toast");
            _label = new Label { pickingMode = PickingMode.Ignore };
            _label.AddToClassList("toast__label");
            _toast.Add(_label);
            root.Add(_toast);

            _thoughtEvent?.Register(ShowText);
            _checkpointEvent?.Register(ShowCheckpoint);
            UiText.Loaded += Redraw;
            UiText.Preload();
        }

        private void OnDisable()
        {
            _thoughtEvent?.Unregister(ShowText);
            _checkpointEvent?.Unregister(ShowCheckpoint);
            UiText.Loaded -= Redraw;
            if (_inventory != null)
            {
                _inventory.ItemAdded -= OnItemAdded;
                _inventory.ToolEquipped -= OnToolEquipped;
            }
            _inventory = null;
        }

        private void Update()
        {
            // The inventory is registered by the Boot scene, which may come up after this.
            if (_inventory == null && Services.TryGet<IInventoryService>(out var inventory))
            {
                _inventory = inventory;
                _inventory.ItemAdded += OnItemAdded;
                _inventory.ToolEquipped += OnToolEquipped;
            }

            if (_remaining <= 0f)
                return;

            _remaining -= Time.unscaledDeltaTime;
            if (_remaining <= 0f)
                _toast.RemoveFromClassList(VisibleClass);
        }

        private void OnItemAdded(ItemDefinition item) => Show(string.Empty, item.NameKey);

        private void OnToolEquipped(ItemDefinition? tool)
        {
            if (tool != null)
                Show("ui.tool.in_hand", tool.NameKey);
        }

        public void ShowText(string key)
        {
            if (string.IsNullOrEmpty(key))
                return;

            Show(string.Empty, key);
        }

        private void ShowCheckpoint() => Show(string.Empty, "ui.checkpoint.saved", _checkpointDuration);

        private void Show(string prefixKey, string key, float duration = -1f)
        {
            _prefixKey = prefixKey;
            _key = key;
            _remaining = duration > 0f ? duration : _duration;
            Redraw();
            _toast.AddToClassList(VisibleClass);
        }

        private void Redraw()
        {
            if (_label == null || string.IsNullOrEmpty(_key))
                return;

            _label.text = string.IsNullOrEmpty(_prefixKey)
                ? UiText.Get(_key)
                : UiText.Get(_prefixKey) + " " + UiText.Get(_key);
        }
    }
}
