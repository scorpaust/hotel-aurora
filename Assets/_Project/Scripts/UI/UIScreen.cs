#nullable enable

using UnityEngine;

namespace Aurora.UI
{
    /// <summary>
    /// Base for full screens/overlays (uispec.md §4). The UIRouter stack described there is
    /// not built yet — with a single overlay (the backpack) there is nothing to stack.
    /// </summary>
    public abstract class UIScreen : MonoBehaviour
    {
        public bool IsVisible { get; private set; }

        public void Show()
        {
            if (IsVisible || !OnShowing())
                return;

            IsVisible = true;
            OnShown();
            FocusFirst();
        }

        public void Hide()
        {
            if (!IsVisible)
                return;

            IsVisible = false;
            OnHidden();
        }

        /// <summary>Selects the element that should have focus when the screen opens.</summary>
        public abstract void FocusFirst();

        /// <summary>Returns false to refuse opening (e.g. the game state can't pause now). IsVisible is still false here.</summary>
        protected abstract bool OnShowing();

        /// <summary>Runs once IsVisible is true, before FocusFirst — apply visual state here.</summary>
        protected abstract void OnShown();

        protected abstract void OnHidden();
    }
}
