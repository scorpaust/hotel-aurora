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
        private Action? _onYes;

        protected override string ContainerName => "confirm";

        protected override void Build()
        {
            _question = Container.Q<Label>("confirm-question");
            _yes = Container.Q<Label>("confirm-yes-label");
            Add(new MenuEntry(Container.Q<VisualElement>("confirm-no"), Hide, isBack: true));
            Add(new MenuEntry(Container.Q<VisualElement>("confirm-yes"), Accept));
        }

        /// <summary>Asks; <paramref name="onYes"/> runs after this screen has closed.</summary>
        public void Ask(string questionKey, string yesKey, Action onYes)
        {
            _onYes = onYes;
            _question.userData = questionKey;
            _question.text = UiText.Get(questionKey);
            _yes.userData = yesKey;
            _yes.text = UiText.Get(yesKey);
            Show();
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
