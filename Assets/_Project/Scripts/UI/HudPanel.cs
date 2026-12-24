#nullable enable

using Aurora.Core;
using Aurora.Narrative;
using UnityEngine;
using UnityEngine.UIElements;

namespace Aurora.UI
{
    /// <summary>
    /// The game HUD (F1-11, uispec.md §3.3): one UIDocument on the HUD panel, living in Boot so
    /// it exists in every scene. Its look ("rotting hotel stationery": luggage tag, polaroid, bell,
    /// torn notepaper, mould vignette) lives entirely in USS_Hud.uss and the Unity AI art in
    /// UI/HUD/Art; this class only toggles classes. Nothing is permanent — each element reacts to a discrete event
    /// and leaves on its own (unscaled time, so it also fades out while the game is paused):
    ///
    /// - tool in hand: IInventoryService.ToolEquipped, 2 s
    /// - lantern overheating: icon between the lantern's overheat started/ended events
    /// - danger vignette: while IGameStateService is in Chase (agreed with the user: the state
    ///   is the single source of truth), pulsing at ~1 Hz (uispec: nothing above 3 Hz)
    /// - memory recovered: card slides in, stays, slides out (event carries the title key)
    /// - checkpoint: "Progresso guardado", 1.5 s
    /// - item picked up: 2 s, unless it went straight into the hand, which the tag already says
    ///   (Tomás's comments moved to AmbientBubblePanel in F2-01)
    ///
    /// The interaction prompt (F1-03) stays its own UIDocument on the same SO_HUDPanelSettings,
    /// i.e. the same HUD panel; it follows a world position every frame, these do not.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class HudPanel : MonoBehaviour
    {
        public enum Element
        {
            Tool,
            Lantern,
            Danger,
            Memory,
            Checkpoint,
            Thought
        }

        private const string VisibleClass = "hud--visible";
        private const string VignetteVisibleClass = "hud__vignette--visible";
        private const string VignettePulseClass = "hud__vignette--pulse";
        private const string MemoryDevelopedClass = "hud__memory--developed";
        private const string TouchClass = "hud--touch";
        private const string MemorySwayClass = "hud__memory--sway";
        private const string LanternDimClass = "hud__lantern--dim";

        [Header("Events")]
        [SerializeField] private GameEvent? _checkpointEvent;
        [SerializeField] private GameEventString? _memoryEvent;
        [SerializeField] private GameEvent? _lanternOverheatStarted;
        [SerializeField] private GameEvent? _lanternOverheatEnded;

        [Header("Timing (seconds)")]
        [SerializeField] private float _toolDuration = 2f;
        [SerializeField] private float _checkpointDuration = 1.5f;
        [SerializeField] private float _memoryDuration = 4.5f; // the photo needs ~1.5 s to develop
        [SerializeField] private float _thoughtDuration = 2f;
        [SerializeField] private float _vignettePulseHalfPeriod = 0.5f;
        [Tooltip("Half period of the failing-lantern dim (0.4 s = 1.25 Hz; uispec: never above 3 Hz).")]
        [SerializeField] private float _lanternFlickerHalfPeriod = 0.4f;
        [Tooltip("Half period of the memory polaroid's uneasy sway.")]
        [SerializeField] private float _memorySwayHalfPeriod = 0.6f;

        private VisualElement _root = null!;
        private VisualElement _vignette = null!;
        private VisualElement _tool = null!;
        private VisualElement _toolIcon = null!;
        private Label _toolLabel = null!;
        private VisualElement _lantern = null!;
        private VisualElement _memory = null!;
        private VisualElement _memoryPhoto = null!;
        private Label _memoryHeading = null!;
        private Label _memoryTitle = null!;
        private VisualElement _checkpoint = null!;
        private Label _checkpointLabel = null!;
        private VisualElement _thought = null!;
        private Label _thoughtLabel = null!;

        private IInventoryService? _inventory;
        private IGameStateService? _gameState;
        private MemoryJournal? _journal;

        private float _toolRemaining;
        private float _checkpointRemaining;
        private float _memoryRemaining;
        private float _thoughtRemaining;
        private float _pulseTimer;
        private float _lanternFlickerTimer;
        private float _memorySwayTimer;
        private bool _danger;
        private bool _lanternOverheated;

        // Keys of what is on screen, so text is redrawn once the String Table has loaded.
        private string _toolNameKey = string.Empty;
        private string _memoryTitleKey = string.Empty;
        private string _thoughtKey = string.Empty;

        public bool IsShowing(Element element) => element switch
        {
            Element.Tool => _toolRemaining > 0f,
            Element.Lantern => _lanternOverheated,
            Element.Danger => _danger,
            Element.Memory => _memoryRemaining > 0f,
            Element.Checkpoint => _checkpointRemaining > 0f,
            Element.Thought => _thoughtRemaining > 0f,
            _ => false
        };

        public string ToolText => _toolLabel != null ? _toolLabel.text : string.Empty;

        private void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            root.pickingMode = PickingMode.Ignore;
            root.style.flexGrow = 1;

            _root = root.Q<VisualElement>(className: "hud");
            _vignette = root.Q<VisualElement>("vignette");
            _tool = root.Q<VisualElement>("tool");
            _toolIcon = root.Q<VisualElement>("tool-icon");
            _toolLabel = root.Q<Label>("tool-label");
            _lantern = root.Q<VisualElement>("lantern");
            _memory = root.Q<VisualElement>("memory");
            _memoryPhoto = root.Q<VisualElement>("memory-photo");
            _memoryHeading = root.Q<Label>("memory-heading");
            _memoryTitle = root.Q<Label>("memory-title");
            _checkpoint = root.Q<VisualElement>("checkpoint");
            _checkpointLabel = root.Q<Label>("checkpoint-label");
            _thought = root.Q<VisualElement>("thought");
            _thoughtLabel = root.Q<Label>("thought-label");

            _checkpointEvent?.Register(ShowCheckpoint);
            _memoryEvent?.Register(ShowMemory);
            _lanternOverheatStarted?.Register(OnOverheatStarted);
            _lanternOverheatEnded?.Register(OnOverheatEnded);
            UiText.Loaded += Redraw;
            UiText.Preload();
            Redraw();
        }

        private void OnDisable()
        {
            _checkpointEvent?.Unregister(ShowCheckpoint);
            _memoryEvent?.Unregister(ShowMemory);
            _lanternOverheatStarted?.Unregister(OnOverheatStarted);
            _lanternOverheatEnded?.Unregister(OnOverheatEnded);
            UiText.Loaded -= Redraw;

            if (_inventory != null)
            {
                _inventory.ItemAdded -= OnItemAdded;
                _inventory.ToolEquipped -= OnToolEquipped;
            }

            if (_gameState != null)
                _gameState.StateChanged -= OnStateChanged;

            if (_journal != null)
                _journal.FragmentRecovered -= OnFragmentRecovered;

            _inventory = null;
            _gameState = null;
            _journal = null;
        }

        private void Update()
        {
            BindServices();

            _root.EnableInClassList(TouchClass, InputPrompts.IsTouch);
            var dt = Time.unscaledDeltaTime;
            Tick(ref _toolRemaining, _tool, dt);
            Tick(ref _checkpointRemaining, _checkpoint, dt);
            Tick(ref _memoryRemaining, _memory, dt);
            Tick(ref _thoughtRemaining, _thought, dt);

            if (_danger)
                Oscillate(ref _pulseTimer, _vignettePulseHalfPeriod, _vignette, VignettePulseClass, dt);
            if (_lanternOverheated)
                Oscillate(ref _lanternFlickerTimer, _lanternFlickerHalfPeriod, _lantern, LanternDimClass, dt);
            if (_memoryRemaining > 0f)
                Oscillate(ref _memorySwayTimer, _memorySwayHalfPeriod, _memory, MemorySwayClass, dt);
            else if (_memory.ClassListContains(MemoryDevelopedClass))
                _memory.RemoveFromClassList(MemoryDevelopedClass); // fog back on for the next one
        }

        private static void Oscillate(ref float timer, float halfPeriod, VisualElement element, string className, float dt)
        {
            timer -= dt;
            if (timer > 0f)
                return;

            timer = halfPeriod;
            element.ToggleInClassList(className);
        }

        /// <summary>Services are registered by Boot, which can come up after this object.</summary>
        private void BindServices()
        {
            if (_inventory == null && Services.TryGet<IInventoryService>(out var inventory))
            {
                _inventory = inventory;
                _inventory.ItemAdded += OnItemAdded;
                _inventory.ToolEquipped += OnToolEquipped;
            }

            if (_gameState == null && Services.TryGet<IGameStateService>(out var gameState))
            {
                _gameState = gameState;
                _gameState.StateChanged += OnStateChanged;
                SetDanger(gameState.CurrentState == GameState.Chase);
            }

            if (_journal == null && Services.TryGet<MemoryJournal>(out var journal))
            {
                _journal = journal;
                _journal.FragmentRecovered += OnFragmentRecovered;
            }
        }

        private static void Tick(ref float remaining, VisualElement element, float dt)
        {
            if (remaining <= 0f)
                return;

            remaining -= dt;
            if (remaining <= 0f)
                element.RemoveFromClassList(VisibleClass);
        }

        private static void Show(VisualElement element, ref float remaining, float duration)
        {
            remaining = duration;
            element.AddToClassList(VisibleClass);
        }

        private void OnToolEquipped(ItemDefinition? tool)
        {
            if (tool == null)
                return;

            _toolNameKey = tool.NameKey;
            _toolIcon.style.display = tool.Icon != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (tool.Icon != null)
                _toolIcon.style.backgroundImage = new StyleBackground(tool.Icon);

            RedrawTool();
            Show(_tool, ref _toolRemaining, _toolDuration);

            // Picked up straight into the hand (ItemAdded comes first): the tag already says so.
            if (_thoughtRemaining > 0f && _thoughtKey == tool.NameKey)
            {
                _thoughtRemaining = 0f;
                _thought.RemoveFromClassList(VisibleClass);
            }
        }

        private void OnItemAdded(ItemDefinition item) => ShowThought(item.NameKey);

        public void ShowThought(string key)
        {
            if (string.IsNullOrEmpty(key))
                return;

            _thoughtKey = key;
            _thoughtLabel.text = UiText.Get(key);
            Show(_thought, ref _thoughtRemaining, _thoughtDuration);
        }

        private void ShowCheckpoint()
        {
            _checkpointLabel.text = UiText.Get("ui.checkpoint.saved");
            Show(_checkpoint, ref _checkpointRemaining, _checkpointDuration);
        }

        private void OnFragmentRecovered(MemoryDefinition memory, int index)
        {
            var fragment = memory.Fragments[index];
            ShowMemory(fragment.TitleKey, fragment.Photo);
        }

        /// <summary>From the event alone (the dev menu): the USS stand-in photograph.</summary>
        private void ShowMemory(string titleKey) => ShowMemory(titleKey, null);

        private void ShowMemory(string titleKey, Sprite? photo)
        {
            _memoryPhoto.style.backgroundImage = photo != null ? new StyleBackground(photo) : StyleKeyword.Null;
            _memoryTitleKey = titleKey;
            _memoryHeading.text = UiText.Get("ui.hud.memory.heading");
            _memoryTitle.text = UiText.Get(titleKey);
            Show(_memory, ref _memoryRemaining, _memoryDuration);

            // The photo develops once the polaroid has slid in: fog on now, clear it a moment later
            // (a separate frame, or the USS transition would not run).
            _memory.RemoveFromClassList(MemoryDevelopedClass);
            _memory.schedule.Execute(() =>
            {
                if (_memoryRemaining > 0f)
                    _memory.AddToClassList(MemoryDevelopedClass);
            }).StartingIn(200);
        }

        private void OnOverheatStarted() => SetLantern(true);
        private void OnOverheatEnded() => SetLantern(false);

        private void SetLantern(bool overheated)
        {
            _lanternOverheated = overheated;
            _lanternFlickerTimer = _lanternFlickerHalfPeriod;
            _lantern.EnableInClassList(VisibleClass, overheated);
            if (!overheated)
                _lantern.RemoveFromClassList(LanternDimClass);
        }

        private void OnStateChanged(GameState state) => SetDanger(state == GameState.Chase);

        private void SetDanger(bool danger)
        {
            if (danger == _danger)
                return;

            _danger = danger;
            _pulseTimer = _vignettePulseHalfPeriod;
            _vignette.EnableInClassList(VignetteVisibleClass, danger);
            if (!danger)
                _vignette.RemoveFromClassList(VignettePulseClass);
        }

        private void Redraw()
        {
            RedrawTool();
            _checkpointLabel.text = UiText.Get("ui.checkpoint.saved");
            _memoryHeading.text = UiText.Get("ui.hud.memory.heading");
            if (!string.IsNullOrEmpty(_memoryTitleKey))
                _memoryTitle.text = UiText.Get(_memoryTitleKey);
            if (!string.IsNullOrEmpty(_thoughtKey))
                _thoughtLabel.text = UiText.Get(_thoughtKey);
        }

        private void RedrawTool()
        {
            if (!string.IsNullOrEmpty(_toolNameKey))
                _toolLabel.text = UiText.Format("ui.tool.in_hand", UiText.Get(_toolNameKey));
        }
    }
}
