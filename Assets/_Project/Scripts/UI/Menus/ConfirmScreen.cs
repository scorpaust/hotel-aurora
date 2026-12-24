#nullable enable

using System;
using UnityEngine.UIElements;

namespace Aurora.UI
{
    /// <summary>One question, two answers (F4-01). Focus always starts on the safe one.</summary>
    public sealed class ConfirmScreen : MenuScreen
    {
        private Label _question = null!;
        private Label _yes = null!;
        private Label _no = null!;
        private Action? _onYes;
        private bool _asks;

        protected override string ContainerName => "confirm";

        protected override void Build()
        {
            _question = Container.Q<Label>("confirm-question");
            _yes = Container.Q<Label>("confirm-yes-label");
            _no = Container.Q<Label>("confirm-no-label");
            Add(new MenuEntry(Container.Q<VisualElement>("confirm-no"), Hide, isBack: true));
            Add(new MenuEntry(Container.Q<VisualElement>("confirm-yes"), Accept, available: () => _asks));
        }

        /// <summary>Asks; <paramref name="onYes"/> runs after this screen has closed.</summary>
        public void Ask(string questionKey, string yesKey, Action onYes)
        {
            _onYes = onYes;
            _asks = true;
            SetText(_question, questionKey);
            SetText(_yes, yesKey);
            SetText(_no, "ui.common.no");
            Show();
        }

        /// <summary>The same, with a question already put together in the player's language.</summary>
        public void AskText(string question, string yesKey, Action onYes)
        {
            Ask(string.Empty, yesKey, onYes);
            _question.text = question;
        }

        /// <summary>Only tells something, with one way out.</summary>
        public void Tell(string messageKey)
        {
            _onYes = null;
            _asks = false;
            SetText(_question, messageKey);
            SetText(_no, "ui.common.ok");
            Show();
        }

        protected override void OnShown()
        {
            base.OnShown();
            WaitForRelease();
        }

        private static void SetText(Label label, string key)
        {
            label.userData = key;
            label.text = key.Length > 0 ? UiText.Get(key) : string.Empty;
        }

        private void Accept()
        {
            var action = _onYes;
            _onYes = null;
            Hide();
            action?.Invoke();
        }
    }
}
