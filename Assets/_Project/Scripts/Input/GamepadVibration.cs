#nullable enable

using System;
using Aurora.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Aurora.Input
{
    /// <summary>
    /// IVibrationService (F4-02): one short, fading buzz at a time, only on the gamepad in use. Where the
    /// platform has no motors (most browsers) the command is simply ignored.
    /// </summary>
    public sealed class GamepadVibration : IVibrationService, IDisposable
    {
        private readonly IInputService _input;
        private int _current;
        private Gamepad? _pad;

        public GamepadVibration(IInputService input) => _input = input;

        public void Play(VibrationKind kind)
        {
            var strength = Services.TryGet<ISettingsService>(out var settings) ? settings.Vibration : SettingsRange.DefaultVibration;
            Stop();
            if (strength <= 0f || _input.CurrentDevice is InputDeviceKind.KeyboardMouse or InputDeviceKind.Touch || Gamepad.current is not { } pad)
                return;
            _pad = pad;
            var (low, high, seconds) = kind switch
            {
                VibrationKind.Caught => (0.9f, 0.5f, 0.45f),
                VibrationKind.FoldingStair => (0.5f, 0.25f, 0.6f),
                VibrationKind.LiftDoors => (0.6f, 0.15f, 0.8f),
                _ => (0.6f, 0.3f, 0.25f)
            };
            _ = RunAsync(++_current, pad, low * strength, high * strength, seconds, kind == VibrationKind.Sample);
        }

        /// <summary>Real time: the sample plays with the game paused, and anything else stops when it pauses.</summary>
        private async Awaitable RunAsync(int id, Gamepad pad, float low, float high, float seconds, bool whilePaused)
        {
            for (var t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                if (id != _current || !pad.added)
                    return;
                if (!whilePaused && Time.timeScale == 0f)
                    break;
                var fade = 1f - t / seconds;
                pad.SetMotorSpeeds(low * fade, high * fade);
                await Awaitable.NextFrameAsync();
            }

            if (id == _current)
                Stop();
        }

        private void Stop()
        {
            _current++;
            if (_pad is { added: true })
                _pad.SetMotorSpeeds(0f, 0f);
            _pad = null;
        }

        public void Dispose() => Stop();
    }
}
