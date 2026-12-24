#nullable enable

using System;

namespace Aurora.Core
{
    public interface IInputService
    {
        IGameplayActions Gameplay { get; }
        IUiActions UI { get; }
        IDialogueActions Dialogue { get; }
        ICutsceneActions Cutscene { get; }
        IMechanismActions Mechanism { get; }

        /// <summary>The player's keys and buttons (F4-02).</summary>
        IInputBindings Bindings { get; }

        /// <summary>Run, crouch and focus as on/off, held or toggled (F4-02).</summary>
        IHeldControls Held { get; }

        /// <summary>What the on-screen pad writes to (F4-07).</summary>
        ITouchPad Touch { get; }

        InputContext CurrentContext { get; }
        void SetContext(InputContext context);

        InputDeviceKind CurrentDevice { get; }
        event Action<InputDeviceKind> DeviceChanged;
    }
}
