#nullable enable

using System;
using UnityEngine.UIElements;

namespace Aurora.UI
{
    /// <summary>One thing that can be selected in a MenuScreen: chosen (Submit) and/or adjusted (left/right).</summary>
    public sealed class MenuEntry
    {
        public MenuEntry(VisualElement element, Action? submit = null, Action<int>? adjust = null, Func<bool>? available = null, bool isBack = false)
        {
            Element = element;
            Submit = submit;
            Adjust = adjust;
            _available = available;
            IsBack = isBack;
        }

        private readonly Func<bool>? _available;

        public VisualElement Element { get; }
        public Action? Submit { get; }
        public Action<int>? Adjust { get; }

        /// <summary>Choosing it goes back, so it sounds like it.</summary>
        public bool IsBack { get; }

        public bool IsAvailable => _available == null || _available();
    }
}
