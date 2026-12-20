#nullable enable

using UnityEngine;
using UnityEngine.UIElements;

namespace Aurora.UI
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class MainMenuPlaceholder : MonoBehaviour
    {
        private Label _title = null!;

        private void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            root.style.flexGrow = 1;
            root.style.alignItems = Align.Center;
            root.style.justifyContent = Justify.Center;

            _title = new Label(UiText.Get("ui.game.title"))
            {
                style = { color = Color.white, fontSize = 48 }
            };
            root.Add(_title);
            UiText.Loaded += Redraw;
        }

        private void OnDisable() => UiText.Loaded -= Redraw;

        private void Redraw() => _title.text = UiText.Get("ui.game.title");
    }
}
