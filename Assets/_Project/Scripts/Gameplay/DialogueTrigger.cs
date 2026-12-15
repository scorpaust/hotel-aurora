#nullable enable

using Aurora.Core;
using Aurora.Narrative;
using UnityEngine;

namespace Aurora.Gameplay
{
    /// <summary>Something or someone Tomás can talk to: starts a conversation.</summary>
    public sealed class DialogueTrigger : MonoBehaviour, IInteractable
    {
        [SerializeField] private string _verbKey = "interact.talk";
        [SerializeField] private DialogueGraph? _graph;
        [SerializeField] private int _priority;

        public string VerbKey => _verbKey;
        public InteractionKind Kind => InteractionKind.Press;
        public float HoldDuration => 0f;
        public int Priority => _priority;

        // Conversations only start from Playing: nobody stops to talk during a chase.
        public bool CanInteract(InteractionContext context) =>
            _graph != null && Services.TryGet<IGameStateService>(out var gameState) && gameState.CurrentState == GameState.Playing;

        public void Interact(InteractionContext context)
        {
            if (_graph != null && Services.TryGet<DialogueRunner>(out var runner))
                runner.Start(_graph);
        }

        public void Configure(DialogueGraph graph, string verbKey = "interact.talk")
        {
            _graph = graph;
            _verbKey = verbKey;
        }
    }
}
