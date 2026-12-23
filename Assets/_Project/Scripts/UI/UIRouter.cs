#nullable enable

using System.Collections.Generic;
using Aurora.Core;
using UnityEngine;

namespace Aurora.UI
{
    /// <summary>
    /// The stack of open screens (F4-01, uispec.md §4). Only the top one reads input; closing it
    /// gives the one below its focus back. It owns the pause: the first screen over the game stops
    /// it, and closing the last one goes back to what it was — a chase stays a chase.
    /// </summary>
    public sealed class UIRouter
    {
        private readonly List<UIScreen> _stack = new();
        private GameState? _resumeState;

        /// <summary>The session's router, registered the first time a screen needs it.</summary>
        public static UIRouter Current
        {
            get
            {
                if (Services.TryGet<UIRouter>(out var router))
                    return router;
                router = new UIRouter();
                Services.Register(router);
                return router;
            }
        }

        public int Count => _stack.Count;
        public UIScreen? Top => _stack.Count > 0 ? _stack[^1] : null;

        /// <summary>The frame of the last opening or closing: a press that caused it must not do anything else.</summary>
        public int ChangedFrame { get; private set; } = -1;

        /// <summary>The development menu is over everything and takes the input.</summary>
        public bool InputBlocked { get; set; }

        /// <summary>False if the game cannot stop now (a conversation, a cutscene, a loading).</summary>
        public bool Push(UIScreen screen)
        {
            if (_stack.Contains(screen) || Services.TryGet<IGameFlowService>(out var flow) && flow.IsBusy)
                return false;
            if (!Services.TryGet<IGameStateService>(out var state))
                return false;

            var current = state.CurrentState;
            if (current is GameState.Playing or GameState.Chase)
            {
                state.SetState(GameState.Paused);
                if (state.CurrentState != GameState.Paused)
                    return false;
                _resumeState = current;
            }
            else if (current is not (GameState.Paused or GameState.MainMenu))
            {
                return false;
            }

            var covered = Top;
            _stack.Add(screen);
            ChangedFrame = Time.frameCount;
            if (covered != null)
                covered.Cover();
            return true;
        }

        public void Remove(UIScreen screen)
        {
            var wasTop = Top == screen;
            if (!_stack.Remove(screen))
                return;

            ChangedFrame = Time.frameCount;
            if (_stack.Count == 0)
                Resume();
            else if (wasTop)
                Top!.Uncover();
        }

        /// <summary>Closes every screen, top first. Without resuming, whoever asked decides the next state.</summary>
        public void CloseAll(bool resume)
        {
            if (!resume)
                _resumeState = null;
            while (Top is { } top)
            {
                top.Hide();
                _stack.Remove(top); // a screen destroyed mid-way must not keep the loop alive
            }
        }

        private void Resume()
        {
            var resumeState = _resumeState;
            _resumeState = null;
            if (resumeState != null && Services.TryGet<IGameStateService>(out var state) && state.CurrentState == GameState.Paused)
                state.SetState(resumeState.Value);
        }
    }
}
