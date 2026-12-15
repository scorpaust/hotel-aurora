#nullable enable

using System;
using Aurora.Core;

namespace Aurora.Narrative
{
    /// <summary>
    /// Plays a DialogueGraph: puts the game in GameState.Dialogue (Dialogue action map) and
    /// returns it to Playing at the end. The UI listens to the events and reports the player's
    /// input back through Advance/Choose/Skip. Registered in Services by NarrativeBootstrap.
    /// </summary>
    public sealed class DialogueRunner
    {
        private DialogueSession? _session;
        private IGameStateService? _gameState;

        /// <summary>Raised for every line shown, including the first.</summary>
        public event Action? LineChanged;

        public event Action? Ended;

        public bool IsRunning => _session != null;
        public DialogueSession? Session => _session;

        /// <summary>False if it cannot start now: another conversation is running, or the game is not in Playing.</summary>
        public bool Start(DialogueGraph graph)
        {
            if (IsRunning ||
                !Services.TryGet<IGameStateService>(out var gameState) || gameState.CurrentState != GameState.Playing ||
                !Services.TryGet<IWorldFlagsService>(out var flags))
                return false;

            Services.TryGet<IInventoryService>(out var inventory);

            gameState.SetState(GameState.Dialogue);
            _gameState = gameState;
            _gameState.StateChanged += OnStateChanged;
            _session = new DialogueSession(graph, new DialogueRules(flags, inventory));
            Refresh();
            return true;
        }

        public void Advance()
        {
            if (_session == null || _session.Choices.Count > 0)
                return;

            _session.Advance();
            Refresh();
        }

        public void Choose(int index)
        {
            if (_session == null)
                return;

            _session.Choose(index);
            Refresh();
        }

        public void Skip()
        {
            if (_session == null || _session.Choices.Count > 0)
                return;

            _session.SkipToChoice();
            Refresh();
        }

        private void Refresh()
        {
            if (_session is { IsFinished: false })
                LineChanged?.Invoke();
            else
                Finish(restoreState: true);
        }

        /// <summary>Something else took the game out of the conversation (e.g. a load): drop it.</summary>
        private void OnStateChanged(GameState state)
        {
            if (state != GameState.Dialogue)
                Finish(restoreState: false);
        }

        private void Finish(bool restoreState)
        {
            if (_session == null)
                return;

            _session = null;
            var gameState = _gameState;
            _gameState = null;
            if (gameState != null)
            {
                gameState.StateChanged -= OnStateChanged;
                if (restoreState && gameState.CurrentState == GameState.Dialogue)
                    gameState.SetState(GameState.Playing);
            }

            Ended?.Invoke();
        }
    }
}
