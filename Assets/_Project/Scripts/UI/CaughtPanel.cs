#nullable enable

using Aurora.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Aurora.UI
{
    /// <summary>
    /// The caught screen (F3-02, uispec.md §3.9): the screen sinks into ink, a guest registration
    /// card settles in the middle with one line from the hotel, then everything lifts as the
    /// chase restarts. No menu, no picture of what happened, under 3 s in all. Listens to
    /// SO_ChaseCaught (the line's key) and SO_ChaseRestarted; the look lives in USS_Caught.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class CaughtPanel : MonoBehaviour
    {
        [SerializeField] private GameEventString? _caughtEvent;
        [SerializeField] private GameEvent? _restartedEvent;

        private VisualElement? _root;
        private Label? _line;
        private string _lineKey = string.Empty;

        public bool IsShowing { get; private set; }

        private void OnEnable()
        {
            var document = GetComponent<UIDocument>();
            _root = document.rootVisualElement.Q<VisualElement>("caught");
            _line = document.rootVisualElement.Q<Label>("caught-line");
            _caughtEvent?.Register(Show);
            _restartedEvent?.Register(Hide);
            UiText.Loaded += Redraw;
        }

        private void OnDisable()
        {
            _caughtEvent?.Unregister(Show);
            _restartedEvent?.Unregister(Hide);
            UiText.Loaded -= Redraw;
        }

        private void Show(string lineKey)
        {
            _lineKey = lineKey;
            IsShowing = true;
            Redraw();
            _root?.AddToClassList("caught--visible");
        }

        private void Hide()
        {
            IsShowing = false;
            _root?.RemoveFromClassList("caught--visible");
        }

        private void Redraw()
        {
            if (_line != null)
                _line.text = string.IsNullOrEmpty(_lineKey) ? string.Empty : UiText.Get(_lineKey);
        }

        /// <summary>Editor tooling only.</summary>
        public void Configure(GameEventString caught, GameEvent restarted)
        {
            _caughtEvent = caught;
            _restartedEvent = restarted;
        }
    }
}
