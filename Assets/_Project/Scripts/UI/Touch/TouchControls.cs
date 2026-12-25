#nullable enable

using System;
using System.Collections.Generic;
using Aurora.Core;
using Aurora.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Screen = UnityEngine.Device.Screen; // follows the Device Simulator
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Aurora.UI
{
    /// <summary>
    /// The on-screen pad (F4-07, uispec.md §3.11), in Boot on its own panel between the HUD and the conversations.
    /// Reads the fingers straight from the Touchscreen, several at a time, and fills in ITouchPad: gameplay
    /// sees a gamepad. Shows while touch was the last input, and only what the moment needs (TouchLayout).
    /// Its looks live in USS_Touch.uss; here are only places and classes.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class TouchControls : MonoBehaviour
    {
        private enum Role
        {
            None,
            Stick,
            Button,
            Aim,
            Skip,
            Move
        }

        private struct Finger
        {
            public int Id;
            public bool Down;
            public Role Role;
            public TouchControl Control;
            public Vector2 Last;
            public Vector2 Grip; // from the finger to the middle of the piece it drags
        }

        private const string ShownClass = "touch__piece--shown";
        private const string PressedClass = "touch__piece--pressed";
        private const string RunClass = "touch__piece--run";
        private const string ChosenClass = "touch__piece--chosen";
        private const string DangerClass = "touch--danger";
        private const string CrackedClass = "touch--cracked";
        private const float Slack = 1.5f; // mm around a button that still count
        private const float StickSlack = 1.5f; // times its radius

        [SerializeField] private GameEvent? _lanternOverheatStarted;
        [SerializeField] private GameEvent? _lanternOverheatEnded;

        private readonly TouchAim _aim = new();
        private readonly TouchStick _stick = new();
        private readonly Finger[] _fingers = new Finger[10];
        private readonly VisualElement[] _pieces = new VisualElement[TouchLayout.Count];
        private readonly bool[] _shown = new bool[TouchLayout.Count];
        private readonly bool[] _pressed = new bool[TouchLayout.Count];
        private readonly bool[] _drawnPressed = new bool[TouchLayout.Count];
        private readonly string?[] _heldPaths = new string?[TouchLayout.Count];

        private VisualElement _root = null!;
        private VisualElement _knob = null!;
        private VisualElement _needle = null!;
        private Dictionary<TouchControl, TouchPlacement> _moved = new();
        private TouchSpot[] _spots = Array.Empty<TouchSpot>();
        private IInputService? _input;
        private IGameStateService? _state;
        private ISettingsService? _settings;
        private InputContext? _context;
        private bool _wantsRun;
        private bool _settlesRun;
        private string? _runPath;
        private string? _skipPath;
        private Rect _safe;
        private Vector2 _screen;
        private float _pixelsPerMm = 1f;
        private float _panelScale = 1f;
        private bool _layoutDirty = true;
        private bool _cracked;
        private bool _arranging;

        /// <summary>The one pad, for the screen that arranges it.</summary>
        public static TouchControls? Current { get; private set; }

        /// <summary>Phones only; in the Editor too, where the Device Simulator stands in for one.</summary>
        public static bool IsSupported => Application.isEditor || Application.platform == RuntimePlatform.Android;

        /// <summary>The piece the player is arranging.</summary>
        public TouchControl Chosen { get; private set; }

        /// <summary>Part of the screen, in pixels from the top left, whose touches belong to the arranging screen.</summary>
        public Func<Rect>? ArrangingFrame { get; set; }

        public bool Shows(TouchControl control) => _shown[(int)control];
        public TouchSpot SpotOf(TouchControl control) => _spots[(int)control];
        public bool IsDanger => _root.ClassListContains(DangerClass);
        public bool IsCracked => _root.ClassListContains(CrackedClass);

        private void OnEnable()
        {
            Current = this;
            var document = GetComponent<UIDocument>().rootVisualElement;
            document.pickingMode = PickingMode.Ignore;
            document.style.flexGrow = 1;
            _root = document.Q<VisualElement>("touch");
            _root.Clear();
            for (var i = 0; i < _pieces.Length; i++)
            {
                _pieces[i] = Part("touch__piece", _root);
                _pieces[i].AddToClassList($"touch__piece--{((TouchControl)i).ToString().ToLowerInvariant()}");
                Part("touch__face", _pieces[i]);
                if ((TouchControl)i == TouchControl.Stick)
                {
                    _needle = Part("touch__needle", _pieces[i]);
                    _knob = Part("touch__knob", _pieces[i]);
                }

                Part("touch__crack", _pieces[i]);
                Part("touch__mould", _pieces[i]);
            }

            Array.Clear(_shown, 0, _shown.Length);
            Array.Clear(_drawnPressed, 0, _drawnPressed.Length);
            _layoutDirty = true;
            _lanternOverheatStarted?.Register(OnOverheatStarted);
            _lanternOverheatEnded?.Register(OnOverheatEnded);
        }

        private void OnDisable()
        {
            _lanternOverheatStarted?.Unregister(OnOverheatStarted);
            _lanternOverheatEnded?.Unregister(OnOverheatEnded);
            if (_settings != null)
                _settings.Changed -= OnSettingsChanged;
            LetGo();
            _settings = null;
            _input = null;
            _state = null;
            if (Current == this)
                Current = null;
        }

        private static VisualElement Part(string className, VisualElement parent)
        {
            var element = new VisualElement { pickingMode = PickingMode.Ignore };
            element.AddToClassList(className);
            parent.Add(element);
            return element;
        }

        private void OnOverheatStarted() => _cracked = true;

        private void OnOverheatEnded() => _cracked = false;

        private void OnSettingsChanged()
        {
            _moved = TouchPlacements.Load(_settings!.TouchPlacements);
            _layoutDirty = true;
        }

        private void Update()
        {
            if (!IsSupported || !BindServices())
                return;

            Arrange();
            LetButtonsGoOnChange();
            ReadFingers();
            var context = CurrentContext();
            Feed(context);
            Draw(context);
        }

        private bool BindServices()
        {
            if (_input != null && _state != null && _settings != null)
                return true;
            if (!Services.TryGet<IInputService>(out var input) || !Services.TryGet<IGameStateService>(out var state) ||
                !Services.TryGet<ISettingsService>(out var settings))
                return false;
            _input = input;
            _state = state;
            _settings = settings;
            _settings.Changed += OnSettingsChanged;
            OnSettingsChanged();
            return true;
        }

        /// <summary>The kind of moment, or null when there is nothing to touch.</summary>
        private InputContext? CurrentContext()
        {
            if (_arranging)
                return InputContext.Gameplay;
            if (_input!.CurrentDevice != InputDeviceKind.Touch)
                return null;
            return _state!.CurrentState switch
            {
                GameState.Playing or GameState.Chase => _input.CurrentContext,
                GameState.Dialogue => InputContext.Dialogue,
                GameState.Cutscene => InputContext.Cutscene,
                _ => null
            };
        }

        /// <summary>A door, a menu, a conversation: a finger still down on a button pressed it for something that is over, so it must be lifted first.</summary>
        private void LetButtonsGoOnChange()
        {
            var context = CurrentContext();
            if (context == _context)
                return;
            _context = context;
            for (var i = 0; i < _fingers.Length; i++)
            {
                if (_fingers[i].Role is Role.Button or Role.Skip)
                    _fingers[i].Role = Role.None;
            }
        }

        // --- Places ---

        private void Arrange()
        {
            var screen = new Vector2(Screen.width, Screen.height);
            var safe = Screen.safeArea;
            safe.y = screen.y - safe.yMax; // from the top, like everything else here
            var panelScale = screen.x > 0f && _root.layout.width > 0f ? _root.layout.width / screen.x : 1f;
            if (!_layoutDirty && screen == _screen && safe == _safe && Mathf.Approximately(panelScale, _panelScale))
                return;
            _layoutDirty = false;
            _screen = screen;
            _safe = safe;
            _panelScale = panelScale;
            // A monitor is no phone: in the Editor the window stands for one held sideways.
            var knowsSize = Screen.dpi > 0f && UnityEngine.Device.Application.isMobilePlatform;
            _pixelsPerMm = knowsSize ? Screen.dpi / 25.4f : screen.y / TouchLayout.UsualHeight;

            _spots = TouchLayout.Build(safe, _pixelsPerMm, _settings!.TouchSize, _settings.TouchMirrored, _moved);
            for (var i = 0; i < _pieces.Length; i++)
                Place(i);
            _root.style.opacity = 1f;
        }

        private void Place(int index)
        {
            var spot = _spots[index];
            var style = _pieces[index].style;
            style.left = (spot.Center.x - spot.Radius) * _panelScale;
            style.top = (spot.Center.y - spot.Radius) * _panelScale;
            style.width = spot.Radius * 2f * _panelScale;
            style.height = spot.Radius * 2f * _panelScale;
            style.opacity = _drawnPressed[index] ? 1f : _settings!.TouchOpacity;
        }

        // --- Fingers ---

        private void ReadFingers()
        {
            Array.Clear(_pressed, 0, _pressed.Length);
            if (Touchscreen.current is not { } touchscreen)
            {
                Array.Clear(_fingers, 0, _fingers.Length);
                _stick.Release();
                return;
            }

            for (var i = 0; i < _fingers.Length && i < touchscreen.touches.Count; i++)
            {
                var touch = touchscreen.touches[i];
                var id = touch.touchId.ReadValue();
                var phase = touch.phase.ReadValue();
                var isDown = phase is TouchPhase.Began or TouchPhase.Moved or TouchPhase.Stationary;
                ref var finger = ref _fingers[i];
                // A tap may be over before anyone looked: it still counts, for one frame.
                var began = isDown && !finger.Down || id != 0 && id != finger.Id && phase != TouchPhase.None;
                if (began)
                {
                    finger = new Finger { Id = id, Last = FromTop(touch.startPosition.ReadValue()) };
                    Begin(ref finger);
                }

                if (began || isDown)
                    Follow(ref finger, FromTop(touch.position.ReadValue()));
                if (!isDown && finger.Role == Role.Stick)
                    _stick.Release();
                if (!isDown)
                    finger.Role = Role.None;
                finger.Down = isDown;
            }
        }

        private Vector2 FromTop(Vector2 position) => new(position.x, _screen.y - position.y);

        private void Begin(ref Finger finger)
        {
            // What was on screen when it came down: the touch that brings the pad up does nothing else.
            var context = CurrentContext();
            _input!.Touch.Wake();
            if (context == InputContext.Cutscene)
            {
                finger.Role = Role.Skip;
                return;
            }

            if (_arranging && ArrangingFrame != null && ArrangingFrame().Contains(finger.Last))
                return;

            if (Pick(finger.Last) is { } control)
            {
                finger.Control = control;
                finger.Role = _arranging ? Role.Move : control == TouchControl.Stick ? Role.Stick : Role.Button;
                if (_arranging)
                {
                    finger.Grip = _spots[(int)control].Center - finger.Last;
                    Choose(control);
                }

                return;
            }

            if (context == InputContext.Gameplay && !_arranging && finger.Last.x > _screen.x * 0.5f != _settings!.TouchMirrored)
                finger.Role = Role.Aim;
        }

        private TouchControl? Pick(Vector2 point)
        {
            TouchControl? best = null;
            var nearest = 1f;
            for (var i = 0; i < _spots.Length; i++)
            {
                if (!_shown[i])
                    continue;
                var reach = (TouchControl)i == TouchControl.Stick && !_arranging ? _spots[i].Radius * StickSlack : _spots[i].Radius + Slack * _pixelsPerMm;
                var distance = Vector2.Distance(point, _spots[i].Center) / reach;
                if (distance > nearest)
                    continue;
                nearest = distance;
                best = (TouchControl)i;
            }

            return best;
        }

        private void Follow(ref Finger finger, Vector2 position)
        {
            var moved = position - finger.Last;
            finger.Last = position;
            switch (finger.Role)
            {
                case Role.Stick:
                    var spot = _spots[(int)TouchControl.Stick];
                    _stick.Move((position - spot.Center) / spot.Radius);
                    break;
                case Role.Button:
                    _pressed[(int)finger.Control] = true;
                    // The thumb that holds the focus also aims it.
                    if (finger.Control == TouchControl.Focus)
                        DragAim(moved);
                    break;
                case Role.Aim:
                    DragAim(moved);
                    break;
                case Role.Skip:
                    _pressed[(int)TouchControl.Skip] = true;
                    break;
                case Role.Move when moved != Vector2.zero:
                    MovePiece(finger.Control, position + finger.Grip);
                    break;
            }
        }

        private void DragAim(Vector2 moved) => _aim.Drag(-moved.y / _pixelsPerMm, _settings!.LanternSensitivity);

        // --- The gamepad ---

        private void Feed(InputContext? context)
        {
            if (context == null || _arranging)
            {
                LetGo();
                return;
            }

            var pad = _input!.Touch;
            var bindings = _input.Bindings;
            var walks = Shown(TouchControl.Stick, context.Value);
            pad.SetMove(walks ? _stick.Value : Vector2.zero);
            Hold(ref _runPath, PressesRun(walks && context == InputContext.Gameplay && _stick.Runs) ? bindings.PathOf(RebindControl.Run, true) : null);
            pad.SetAim(context == InputContext.Gameplay ? _aim.Direction(FacesRight()) : Vector2.zero);
            for (var i = 1; i < TouchLayout.Count; i++)
            {
                var control = (TouchControl)i;
                Hold(ref _heldPaths[i], _pressed[i] && Shown(control, context.Value) ? PathOf(control) : null);
            }

            Hold(ref _skipPath, context == InputContext.Cutscene && _pressed[(int)TouchControl.Skip] ? InputPrompts.GamepadPath(_input.Cutscene.Skip) : null);
            pad.Send();

            void Hold(ref string? held, string? path)
            {
                if (held == path)
                    return;
                if (held != null)
                    pad.SetPressed(held, false);
                if (path != null)
                    pad.SetPressed(path, true);
                held = path;
            }
        }

        /// <summary>The rim always means run. With a run that toggles, a press goes out only until the state is the wanted one,
        /// repeated because the first may fall in the moment after a door when presses are ignored.</summary>
        private bool PressesRun(bool wants)
        {
            if (!_settings!.ToggleRun)
                return wants;
            if (wants != _wantsRun)
            {
                _wantsRun = wants;
                _settlesRun = true;
            }

            if (_settlesRun && _input!.Held.Run == wants)
                _settlesRun = false;
            return _settlesRun && Time.frameCount % 4 < 2;
        }

        private static bool Shown(TouchControl control, InputContext context) => TouchLayout.Shows(control, context);

        /// <summary>The stick already says which way he is about to turn, one frame before he does.</summary>
        private bool FacesRight() => Mathf.Abs(_stick.Value.x) > 0.2f
            ? _stick.Value.x > 0f
            : PlayerController.Current == null || PlayerController.Current.FacingRight;

        private string PathOf(TouchControl control)
        {
            var bindings = _input!.Bindings;
            return control switch
            {
                TouchControl.Interact => bindings.PathOf(RebindControl.Interact, true),
                TouchControl.Focus => bindings.PathOf(RebindControl.Focus, true),
                TouchControl.Lantern => bindings.PathOf(RebindControl.Lantern, true),
                TouchControl.Crouch => bindings.PathOf(RebindControl.Crouch, true),
                TouchControl.Tool => bindings.PathOf(RebindControl.ToolNext, true),
                TouchControl.Beatriz => bindings.PathOf(RebindControl.Beatriz, true),
                TouchControl.Pause => bindings.PathOf(RebindControl.Pause, true),
                TouchControl.Backpack => bindings.PathOf(RebindControl.Backpack, true),
                _ => InputPrompts.GamepadPath(control == TouchControl.Cancel ? _input.Mechanism.Cancel : _input.Dialogue.Skip)
            };
        }

        private void LetGo()
        {
            if (_input == null)
                return;
            _wantsRun = false;
            _settlesRun = false;
            _runPath = null;
            _skipPath = null;
            Array.Clear(_heldPaths, 0, _heldPaths.Length);
            _input.Touch.Release();
            _input.Touch.Send();
        }

        // --- Looks ---

        private void Draw(InputContext? context)
        {
            for (var i = 0; i < _pieces.Length; i++)
            {
                var shown = context != null && Shown((TouchControl)i, context.Value);
                if (shown != _shown[i])
                {
                    _shown[i] = shown;
                    _pieces[i].EnableInClassList(ShownClass, shown);
                }

                var pressed = shown && ((TouchControl)i == TouchControl.Stick ? _stick.Value != Vector2.zero : _pressed[i]);
                if (pressed == _drawnPressed[i])
                    continue;
                _drawnPressed[i] = pressed;
                _pieces[i].EnableInClassList(PressedClass, pressed);
                _pieces[i].style.opacity = pressed ? 1f : _settings!.TouchOpacity;
            }

            Toggle(_pieces[(int)TouchControl.Stick], RunClass, _stick.Runs);
            Toggle(_root, DangerClass, _settings!.TouchEffects && _state!.CurrentState == GameState.Chase);
            Toggle(_root, CrackedClass, _settings.TouchEffects && _cracked);
            if (!_shown[(int)TouchControl.Stick])
                return;

            var value = _stick.Value;
            var reach = _spots[(int)TouchControl.Stick].Radius * 0.45f * _panelScale;
            _knob.style.translate = new Translate(value.x * reach, -value.y * reach);
            if (value != Vector2.zero)
                _needle.style.rotate = new Rotate(Mathf.Atan2(value.x, value.y) * Mathf.Rad2Deg);
        }

        private static void Toggle(VisualElement element, string className, bool on)
        {
            if (element.ClassListContains(className) != on)
                element.EnableInClassList(className, on);
        }

        // --- Arranging (TouchLayoutScreen) ---

        /// <summary>Every piece on show, to be dragged about instead of used.</summary>
        public void SetArranging(bool on)
        {
            _arranging = on;
            for (var i = 0; i < _fingers.Length; i++)
                _fingers[i].Role = Role.None;
            _stick.Release();
            foreach (var piece in _pieces)
                piece.RemoveFromClassList(ChosenClass);
            if (on)
                Choose(TouchControl.Interact);
        }

        private void Choose(TouchControl control)
        {
            _pieces[(int)Chosen].RemoveFromClassList(ChosenClass);
            Chosen = control;
            _pieces[(int)control].AddToClassList(ChosenClass);
        }

        /// <summary>Saved as it moves; the settings write to disk one at a time.</summary>
        private void MovePiece(TouchControl control, Vector2 center)
        {
            // Never under the card: from there it could not be picked up again.
            if (ArrangingFrame == null || !ArrangingFrame().Contains(center))
                Keep(control, TouchLayout.PlacementAt(center, _safe, _settings!.TouchMirrored, SizeOf(control)));
        }

        public void ResizeChosen(float step)
        {
            var center = _spots[(int)Chosen].Center;
            Keep(Chosen, TouchLayout.PlacementAt(center, _safe, _settings!.TouchMirrored, SizeOf(Chosen) + step));
        }

        private float SizeOf(TouchControl control) => _moved.TryGetValue(control, out var placement) ? placement.Size : 1f;

        private void Keep(TouchControl control, TouchPlacement placement)
        {
            _moved[control] = placement;
            _settings!.SetTouchPlacements(TouchPlacements.Save(_moved));
        }

        public void ResetPlaces() => _settings?.SetTouchPlacements(string.Empty);

        /// <summary>Editor tooling and tests only.</summary>
        public void Configure(GameEvent? overheatStarted, GameEvent? overheatEnded)
        {
            _lanternOverheatStarted = overheatStarted;
            _lanternOverheatEnded = overheatEnded;
        }
    }
}
