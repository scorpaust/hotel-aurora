#nullable enable

using System.Collections.Generic;
using System.Linq;
using Aurora.Core;
using Aurora.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace Aurora.UI
{
    /// <summary>
    /// The hotel's guest book (F2-03, uispec.md §3.6): memories, guests, the father's notes and
    /// the plan of the hotel. Pauses the game. Like the backpack, it is driven by the UI action
    /// map through IInputService and not by UI Toolkit's focus. What it shows comes from
    /// GuestBook (flags only); this class only lays it out. Lives in Boot.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class GuestBookScreen : UIScreen
    {
        public enum Tab
        {
            Memories,
            Guests,
            Notes,
            Plan
        }

        private const string HiddenClass = "book--hidden";
        private const string TabSelectedClass = "book__tab--selected";
        private const string ThumbSelectedClass = "book__thumb--selected";
        private const string RowSelectedClass = "book__row--selected";
        private const string RoomHereClass = "book__room--here";
        private const int ThumbColumns = 3;
        private const int ThumbsPerPage = 12;
        private const int RowsPerPage = 10;

        private static readonly string[] TabKeys = { "ui.book.memories", "ui.book.guests", "ui.book.notes", "ui.book.plan" };
        private static readonly string[] EmptyKeys = { "ui.book.memories.empty", "ui.book.guests.empty", "ui.book.notes.empty", "ui.book.plan.empty" };

        [SerializeField] private GuestBookCatalog? _catalog;

        [Tooltip("Carries the id of the entry to open the book at.")]
        [SerializeField] private GameEventString? _openRequested;

        private readonly DirectionEdgeDetector _navigateEdge = new();
        private readonly List<Label> _tabs = new();
        private readonly List<VisualElement> _cells = new();

        private VisualElement _book = null!;
        private VisualElement _list = null!;
        private VisualElement _detail = null!;
        private VisualElement _photo = null!;
        private VisualElement _plan = null!;
        private Label _heading = null!;
        private Label _empty = null!;
        private Label _title = null!;
        private Label _text = null!;
        private Label _footer = null!;
        private VisualElement _turn = null!;
        private Label _turnBack = null!;
        private Label _turnOn = null!;
        private int _drawnPrompts = -1;

        private IInputService? _input;
        private IGameStateService? _gameState;
        private List<GuestBookPage> _pages = new();
        private List<IPlanRoom> _rooms = new();
        private List<int> _floors = new();
        private string _openAt = string.Empty;

        /// <summary>The one book, so the backpack can turn the page to it.</summary>
        public static GuestBookScreen? Current { get; private set; }

        public Tab CurrentTab { get; private set; }
        public int SelectedIndex { get; private set; }
        public IReadOnlyList<GuestBookPage> Pages => _pages;
        public int VisibleRoomCount => _plan.childCount;
        public string TitleText => _title.text;

        private bool IsPlan => CurrentTab == Tab.Plan;
        private int ItemCount => IsPlan ? _floors.Count : _pages.Count;
        private bool UsesThumbs => CurrentTab is Tab.Memories or Tab.Guests;
        private int PerSheet => UsesThumbs ? ThumbsPerPage : RowsPerPage;

        private void OnEnable()
        {
            Current = this;
            var root = GetComponent<UIDocument>().rootVisualElement;
            root.pickingMode = PickingMode.Ignore;
            root.style.flexGrow = 1;

            _book = root.Q<VisualElement>("book");
            _list = root.Q<VisualElement>("list");
            _detail = root.Q<VisualElement>("detail");
            _photo = root.Q<VisualElement>("photo");
            _plan = root.Q<VisualElement>("plan");
            _heading = root.Q<Label>("heading");
            _empty = root.Q<Label>("empty");
            _title = root.Q<Label>("title");
            _text = root.Q<Label>("text");
            _footer = root.Q<Label>("footer");
            _footer.RegisterCallback<ClickEvent>(_ => CloseByTouch());

            _turn = root.Q<VisualElement>("turn");
            _turnBack = root.Q<Label>("turn-back");
            _turnBack.RegisterCallback<ClickEvent>(_ => TurnSheet(-1));
            _turnOn = root.Q<Label>("turn-on");
            _turnOn.RegisterCallback<ClickEvent>(_ => TurnSheet(1));

            _tabs.Clear();
            for (var i = 0; i < TabKeys.Length; i++)
            {
                var tab = (Tab)i;
                var label = root.Q<Label>($"tab-{i}");
                label.RegisterCallback<ClickEvent>(_ => OpenTab(tab));
                _tabs.Add(label);
            }

            _openRequested?.Register(OpenAt);
            UiText.Loaded += OnTextsChanged;
            UiText.Preload();
            ApplyVisibility();
        }

        private void OnDisable()
        {
            _openRequested?.Unregister(OpenAt);
            UiText.Loaded -= OnTextsChanged;
            Hide();
            if (Current == this)
                Current = null;
        }

        private void Update()
        {
            if (!TryResolveServices())
                return;

            if (!IsVisible)
            {
                if (_gameState!.CurrentState == GameState.MainMenu)
                    _openAt = string.Empty; // asked for in a game that is over
                var requested = !string.IsNullOrEmpty(_openAt);
                if (_gameState!.CurrentState == GameState.Playing && Time.frameCount != UIRouter.Current.ChangedFrame && (requested || _input!.Gameplay.GuestBook.WasPressedThisFrame()))
                    Show();
                return;
            }

            if (_drawnPrompts != InputPrompts.Version)
                DrawFrame();

            // The press that opened the book must not also close it or turn its page.
            if (!ReadsInput)
                return;

            var ui = _input!.UI;
            if (ui.Back.WasPressedThisFrame() || ui.Cancel.WasPressedThisFrame() || _input.Gameplay.GuestBook.WasPressedThisFrame() && IsFreeOfMenu(ui))
            {
                Hide();
                return;
            }

            if (ui.TabRight.WasPressedThisFrame() && CurrentTab != Tab.Plan)
                OpenTab(CurrentTab + 1);
            else if (ui.TabLeft.WasPressedThisFrame())
                TurnBack();

            var direction = _navigateEdge.Update(ui.Navigate.ReadValue<Vector2>());
            if (direction != CardinalDirection.None)
                Select(GridNavigator.Move(SelectedIndex, direction, UsesThumbs ? ThumbColumns : 1, ItemCount));
        }

        /// <summary>Opens on the next frame the game allows it, at the page of this entry.</summary>
        public void OpenAt(string entryId) => _openAt = entryId;

        private void TurnBack()
        {
            if (CurrentTab != Tab.Memories)
            {
                OpenTab(CurrentTab - 1);
                return;
            }

            // Before the first page comes the backpack, when there is one.
            // Opened from the pause menu it stays a book: the backpack never opens in a chase.
            if (UIRouter.Current.Count == 1 && BackpackScreen.Current is { } backpack)
            {
                Hide();
                backpack.Show();
            }
        }

        private bool TryResolveServices()
        {
            if (_input == null && Services.TryGet<IInputService>(out var input))
                _input = input;
            if (_gameState == null && Services.TryGet<IGameStateService>(out var gameState))
                _gameState = gameState;
            return _input != null && _gameState != null && _catalog != null;
        }

        protected override bool OnShowing()
        {
            if (!TryResolveServices())
                return false;

            _navigateEdge.Reset();
            return true;
        }

        protected override void OnShown() => ApplyVisibility();

        protected override void OnHidden() => ApplyVisibility();

        public override void FocusFirst()
        {
            DrawFrame();

            var entryId = _openAt;
            _openAt = string.Empty;
            var entry = _catalog!.Entries.FirstOrDefault(e => e.Id == entryId);
            if (entry == null)
            {
                OpenTab(CurrentTab);
                return;
            }

            OpenTab(entry.Kind == GuestBookEntryKind.FatherNote ? Tab.Notes : Tab.Guests);
            var index = _pages.FindIndex(p => p.Id == entryId);
            if (index >= 0)
                Select(index);
        }

        private void DrawFrame()
        {
            _drawnPrompts = InputPrompts.Version;
            DrawFooter(_footer, UiText.Format("ui.book.footer", InputPrompts.MenuPrevious, InputPrompts.MenuNext, InputPrompts.MenuBack));
            for (var i = 0; i < _tabs.Count; i++)
                _tabs[i].text = UiText.Get(TabKeys[i]);
            _turnBack.text = UiText.Get("ui.touch.sheet.back");
            _turnOn.text = UiText.Get("ui.touch.sheet.on");
            DrawTurn();
        }

        /// <summary>Another language with the book open: same tab, same page.</summary>
        private void OnTextsChanged()
        {
            if (!IsVisible)
                return;

            var selected = SelectedIndex;
            DrawFrame();
            OpenTab(CurrentTab);
            Select(selected);
        }

        private void ApplyVisibility()
        {
            if (_book == null)
                return;

            _book.EnableInClassList(HiddenClass, !IsVisible);
            _book.pickingMode = IsVisible ? PickingMode.Position : PickingMode.Ignore;
        }

        private void OpenTab(Tab tab)
        {
            CurrentTab = tab;
            for (var i = 0; i < _tabs.Count; i++)
                _tabs[i].EnableInClassList(TabSelectedClass, i == (int)tab);

            _pages = new List<GuestBookPage>();
            _rooms = new List<IPlanRoom>();
            if (Services.TryGet<IWorldFlagsService>(out var flags))
            {
                switch (tab)
                {
                    case Tab.Memories:
                        _pages = GuestBook.Memories(_catalog!, flags);
                        break;
                    case Tab.Guests:
                        _pages = GuestBook.Entries(_catalog!, GuestBookEntryKind.Guest, flags);
                        break;
                    case Tab.Notes:
                        _pages = GuestBook.Entries(_catalog!, GuestBookEntryKind.FatherNote, flags);
                        break;
                    case Tab.Plan:
                        _rooms = GuestBook.VisitedRooms(_catalog!, flags);
                        break;
                }
            }

            _floors = _rooms.Select(r => r.Floor).Distinct().OrderByDescending(f => f).ToList();
            _heading.text = UiText.Get(TabKeys[(int)tab]);
            _empty.text = UiText.Get(EmptyKeys[(int)tab]);
            _empty.style.display = ItemCount == 0 ? DisplayStyle.Flex : DisplayStyle.None;
            _detail.style.display = IsPlan ? DisplayStyle.None : DisplayStyle.Flex;
            _plan.style.display = IsPlan ? DisplayStyle.Flex : DisplayStyle.None;

            var here = FindCurrentRoom();
            var floor = _floors.IndexOf(_rooms.FirstOrDefault(r => r.Id == here)?.Floor ?? int.MinValue);
            Select(IsPlan && floor >= 0 ? floor : 0);
        }

        private void Select(int index)
        {
            SelectedIndex = Mathf.Clamp(index, 0, Mathf.Max(0, ItemCount - 1));
            DrawList();
            if (IsPlan)
                DrawPlan();
            else
                DrawDetail();
        }

        /// <summary>Only the sheet that holds the selection: the book turns pages, it does not scroll.</summary>
        private void DrawList()
        {
            _list.Clear();
            _cells.Clear();
            DrawTurn();
            var perPage = PerSheet;
            var first = SelectedIndex / perPage * perPage;
            for (var i = first; i < Mathf.Min(ItemCount, first + perPage); i++)
            {
                var cell = UsesThumbs ? MakeThumb(_pages[i]) : MakeRow(IsPlan ? FloorName(_floors[i]) : UiText.Get(_pages[i].TitleKey));
                cell.EnableInClassList(UsesThumbs ? ThumbSelectedClass : RowSelectedClass, i == SelectedIndex);
                var index = i;
                cell.RegisterCallback<ClickEvent>(_ => Select(index));
                _list.Add(cell);
                _cells.Add(cell);
            }
        }

        /// <summary>A finger has no arrows to walk to the next sheet with.</summary>
        private void DrawTurn() => _turn.EnableInClassList("book__turn--shown", InputPrompts.IsTouch && ItemCount > PerSheet);

        public void TurnSheet(int direction)
        {
            var sheet = SelectedIndex / PerSheet + direction;
            if (sheet >= 0 && sheet * PerSheet < ItemCount)
                Select(sheet * PerSheet);
        }

        private static VisualElement MakeThumb(GuestBookPage page)
        {
            var thumb = new VisualElement { focusable = false };
            thumb.AddToClassList("book__thumb");
            var picture = new VisualElement { pickingMode = PickingMode.Ignore };
            picture.AddToClassList("book__thumb-photo");
            if (page.Photo != null)
                picture.style.backgroundImage = new StyleBackground(page.Photo);
            else
                picture.AddToClassList("book__thumb-photo--blank");
            thumb.Add(picture);
            return thumb;
        }

        private static VisualElement MakeRow(string text)
        {
            var row = new Label(text) { focusable = false };
            row.AddToClassList("book__row");
            return row;
        }

        private void DrawDetail()
        {
            var page = _pages.Count > 0 ? _pages[SelectedIndex] : default;
            _photo.style.display = page.Photo != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (page.Photo != null)
                _photo.style.backgroundImage = new StyleBackground(page.Photo);

            // A missing photograph says so. A blank guest page says nothing at all: that is the point.
            _title.text = page.IsUnlocked ? UiText.Get(page.TitleKey)
                : _pages.Count > 0 && CurrentTab == Tab.Memories ? UiText.Get("ui.book.photo_missing") : string.Empty;
            _text.text = page.IsUnlocked ? UiText.Get(page.TextKey) : string.Empty;
        }

        private void DrawPlan()
        {
            _plan.Clear();
            if (_floors.Count == 0)
                return;

            var here = FindCurrentRoom();
            foreach (var room in _rooms)
            {
                if (room.Floor != _floors[SelectedIndex])
                    continue;

                var element = new Label(UiText.Get(room.NameKey)) { pickingMode = PickingMode.Ignore };
                element.AddToClassList("book__room");
                element.EnableInClassList(RoomHereClass, room.Id == here);
                element.style.left = Length.Percent(room.PlanRect.x * 100f);
                element.style.top = Length.Percent(room.PlanRect.y * 100f);
                element.style.width = Length.Percent(room.PlanRect.width * 100f);
                element.style.height = Length.Percent(room.PlanRect.height * 100f);
                _plan.Add(element);
            }
        }

        private static string FloorName(int floor) => UiText.Get($"ui.book.floor.{floor}");

        private static string FindCurrentRoom() =>
            PlayerController.Current != null && Services.TryGet<IRoomLocator>(out var locator)
                ? locator.FindRoomId(PlayerController.Current.transform.position)
                : string.Empty;

        // Domain reload is disabled in this project: statics survive between Play sessions.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;
    }
}
