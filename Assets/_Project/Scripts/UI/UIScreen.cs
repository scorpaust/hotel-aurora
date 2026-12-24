#nullable enable

using Aurora.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Aurora.UI
{
    /// <summary>
    /// Base for full screens/overlays (uispec.md §4). Opening one puts it on top of the UIRouter's
    /// stack, which pauses the game; closing it takes it off.
    /// </summary>
    public abstract class UIScreen : MonoBehaviour
    {
        public bool IsVisible { get; private set; }

        /// <summary>Open, with another screen on top of it.</summary>
        public bool IsCovered { get; private set; }

        /// <summary>On top, and not in the frame that opened or uncovered it.</summary>
        protected bool ReadsInput
        {
            get
            {
                if (!IsVisible || IsCovered)
                    return false;
                var router = UIRouter.Current;
                return router.Top == this && !router.InputBlocked && Time.frameCount != router.ChangedFrame;
            }
        }

        /// <summary>
        /// The key that opened a screen also closes it, unless the menu itself is using it right now: with the
        /// backpack on W, W goes up (F4-02).
        /// </summary>
        protected static bool IsFreeOfMenu(IUiActions ui) =>
            !ui.Submit.WasPressedThisFrame() && !ui.TabLeft.WasPressedThisFrame() && !ui.TabRight.WasPressedThisFrame() &&
            CardinalDirections.FromVector(ui.Navigate.ReadValue<Vector2>(), CardinalDirections.DefaultThreshold) == CardinalDirection.None;

        /// <summary>The line that says which key closes the screen; for a finger it is a button that does (F4-07).</summary>
        protected static void DrawFooter(Label footer, string keys)
        {
            footer.EnableInClassList("touch-button", InputPrompts.IsTouch);
            footer.text = InputPrompts.IsTouch ? UiText.Get("ui.touch.close") : keys;
        }

        protected void CloseByTouch()
        {
            if (InputPrompts.IsTouch && ReadsInput)
                Hide();
        }

        public void Show()
        {
            if (IsVisible || !OnShowing() || !UIRouter.Current.Push(this))
                return;

            IsVisible = true;
            IsCovered = false;
            OnShown();
            FocusFirst();
        }

        public void Hide()
        {
            if (!IsVisible)
                return;

            IsVisible = false;
            IsCovered = false;
            OnHidden();
            UIRouter.Current.Remove(this);
        }

        internal void Cover()
        {
            IsCovered = true;
            OnCovered();
        }

        internal void Uncover()
        {
            IsCovered = false;
            OnUncovered();
        }

        /// <summary>Selects the element that should have focus when the screen opens.</summary>
        public abstract void FocusFirst();

        /// <summary>Returns false to refuse opening (e.g. a service is missing). IsVisible is still false here.</summary>
        protected abstract bool OnShowing();

        /// <summary>Runs once IsVisible is true, before FocusFirst — apply visual state here.</summary>
        protected abstract void OnShown();

        protected abstract void OnHidden();

        /// <summary>Another screen opened on top.</summary>
        protected virtual void OnCovered()
        {
        }

        /// <summary>Back on top: the selection it had must be shown again.</summary>
        protected virtual void OnUncovered()
        {
        }
    }
}
