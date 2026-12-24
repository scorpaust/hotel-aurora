#nullable enable

using Aurora.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Aurora.Input
{
    /// <summary>
    /// IHeldControls over the Gameplay map (F4-02). Toggled, run and crouch switch each other off, and
    /// run ends once Tomás has stood still a moment (long enough to turn around in a chase).
    /// </summary>
    internal sealed class HeldControls : IHeldControls
    {
        private const float StandStillSeconds = 0.3f;
        private const float MoveDeadzone = 0.2f;

        private readonly IGameplayActions _actions;
        private readonly HoldOrToggle _run = new();
        private readonly HoldOrToggle _crouch = new();
        private readonly HoldOrToggle _focus = new();
        private float _lastMoved;
        private bool _paused;

        public HeldControls(IGameplayActions actions) => _actions = actions;

        public bool Run
        {
            get
            {
                var toggles = Settings is { ToggleRun: true };
                var wasOn = _run.IsOn;
                var isOn = Read(_run, _actions.Run, toggles);
                if (!toggles)
                    return isOn;
                if (isOn && !wasOn)
                {
                    _lastMoved = Time.time;
                    if (Settings is { ToggleCrouch: true })
                        _crouch.Release();
                }

                if (Mathf.Abs(_actions.Move.ReadValue<Vector2>().x) > MoveDeadzone)
                    _lastMoved = Time.time;
                else if (Time.time - _lastMoved > StandStillSeconds)
                    _run.Release();
                return _run.IsOn;
            }
        }

        public bool Crouch
        {
            get
            {
                var wasOn = _crouch.IsOn;
                var isOn = Read(_crouch, _actions.Crouch, Settings is { ToggleCrouch: true });
                if (isOn && !wasOn && Settings is { ToggleRun: true })
                    _run.Release();
                return isOn;
            }
        }

        public bool LanternFocus => Read(_focus, _actions.LanternFocus, Settings is { ToggleFocus: true });

        public void ReleaseLanternFocus() => _focus.Release();

        public void OnContextChanged(InputContext context)
        {
            _paused = context == InputContext.Pause;
            _lastMoved = Time.time; // time with the controls off (a door) is not standing still
            _run.IgnoreUntilReleased(Time.frameCount);
            _crouch.IgnoreUntilReleased(Time.frameCount);
            _focus.IgnoreUntilReleased(Time.frameCount);
        }

        public void ReleaseAll()
        {
            _run.Release();
            _crouch.Release();
            _focus.Release();
        }

        private static ISettingsService? Settings => Services.TryGet<ISettingsService>(out var settings) ? settings : null;

        /// <summary>The pause keeps the map on, and its menus use the same buttons: nothing toggles there.</summary>
        private bool Read(HoldOrToggle control, InputAction action, bool toggles) => toggles && _paused
            ? control.IsOn
            : control.Read(toggles, action.IsPressed(), action.WasPressedThisFrame(), Time.frameCount);
    }
}
